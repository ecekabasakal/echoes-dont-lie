#if UNITY_EDITOR || ECHOES_DEMO
using System.Collections;
using System.IO;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // The demo autoplayer (AutoplayDriver, URL flag "autoplay"): from the title it selects CHALLENGE and plays every
    // room of Data/RoomOrder.txt with simulated keys to the ending's summary, without fast-forward and with it
    // ("autoplay=fast": F held while it stands waiting). A test keyboard (Keyboard.current) and a test save slot
    // with challenge mode unlocked; the Game scene load goes to SceneFlow.LoadSceneOverride, which builds a
    // GameManager on these rooms (it starts the challenge run itself, as in the Game scene).
    public class AutoplayDriverTests : InputTestFixture
    {
        const string SaveKey = "echoes.tests.autoplay";
        const float SlowTimeScale = 4f; // the run without fast-forward plays at 4x (nothing else sets timeScale then)

        SaveData save;
        GameObject titleGo, gameGo;
        GameManager game;
        AutoplayDriver driver;

        public override void Setup()
        {
            base.Setup();
            game = null;
            driver = null;
            titleGo = gameGo = null;
            DestroyEventSystems();
            InputSystem.AddDevice<Keyboard>();
            save = new SaveData(SaveKey);
            save.ResetAll();
            SceneFlow.LoadSceneOverride = LoadScene;
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            if (driver != null) Object.Destroy(driver.gameObject);
            foreach (var g in new[] { titleGo, gameGo })
            {
                if (g == null) continue;
                g.SetActive(false);
                Object.Destroy(g);
            }
            SceneFlow.LoadSceneOverride = _ => { };
            SceneFlow.Continue(); // back to the default start mode
            SceneFlow.LoadSceneOverride = null;
            save.ResetAll();
            DestroyEventSystems();
            base.TearDown();
        }

        static void DestroyEventSystems()
        {
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                es.gameObject.SetActive(false);
                Object.DestroyImmediate(es.gameObject);
            }
        }

        void LoadScene(string scene)
        {
            Assert.AreEqual(SceneFlow.GameScene, scene);
            Assert.AreEqual(SceneFlow.StartMode.Challenge, SceneFlow.PendingStart);
            titleGo.SetActive(false);
            Object.Destroy(titleGo);
            titleGo = null;

            var ids = RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));
            var sources = new RoomSource[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", ids[i] + ".txt");
                sources[i] = new RoomSource("Levels/" + ids[i] + ".txt", File.ReadAllText(path));
            }
            gameGo = new GameObject("Game");
            gameGo.SetActive(false);
            game = gameGo.AddComponent<GameManager>();
            game.Configure(sources, save, true); // Start: SceneFlow.PendingStart is Challenge
            gameGo.SetActive(true);
        }

        IEnumerator OpenTitle()
        {
            titleGo = new GameObject("Title");
            titleGo.SetActive(false);
            titleGo.AddComponent<TitleMenu>().Save = save;
            titleGo.SetActive(true);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Locked_LogsAndStops()
        {
            yield return OpenTitle();
            driver = AutoplayDriver.Launch(false);
            LogAssert.Expect(LogType.Warning, $"{AutoplayDriver.LogPrefix} stopped: CHALLENGE is locked (finish an ending first)");
            for (float t = 0f; driver.Stopped == null && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(driver.Stopped);
            Assert.IsTrue(game == null, "no run started");
            yield return null;
            Assert.IsTrue(driver == null, "the driver removes itself");
            Assert.IsFalse(AutoplayDriver.IsOn, "off again (the DEV label comes back)");
        }

        [UnityTest]
        public IEnumerator FullChallengeRun_ToTheSummary() => PlayRun(false);

        [UnityTest]
        public IEnumerator FullChallengeRun_Fast_HoldsFastForward_ToTheSummary() => PlayRun(true);

        IEnumerator PlayRun(bool fast)
        {
            save.Challenge.Unlock();
            yield return OpenTitle();
            driver = AutoplayDriver.Launch(fast);

            bool sawFastForward = false, sawDevLabel = false, sawTimer = false, shortened = false;
            double start = Time.realtimeSinceStartupAsDouble;
            const double limit = 300.0; // real seconds
            while (!driver.Done && driver.Stopped == null && Time.realtimeSinceStartupAsDouble - start < limit)
            {
                if (game != null)
                {
                    if (!fast && Time.timeScale == 1f) Time.timeScale = SlowTimeScale;
                    sawFastForward |= game.FastForward.IsActive;
                    sawDevLabel |= game.DevJump != null && game.DevJump.LabelShown; // from the game's first frame
                    sawTimer |= game.RunSeconds.HasValue;
                    if (game.Final != null && !shortened)
                    {
                        // Short ending text and credits, as in ChallengePlaythroughTests.
                        game.Final.Sequence.TextSeconds = 0.5f;
                        game.Final.Sequence.CreditsSeconds = 0.5f;
                        shortened = true;
                    }
                }
                yield return null;
            }
            double seconds = Time.realtimeSinceStartupAsDouble - start;
            Debug.Log($"[Autoplay test] fast {fast}: {seconds:F1} s real, run time {(game != null && game.Clock != null ? RunClock.Format(game.Clock.TotalSeconds) : "-")}, retries {driver.Retries}");

            Assert.IsNull(driver.Stopped, "the driver gave up");
            Assert.IsTrue(driver.Done, $"finished within {limit} s");
            Assert.IsTrue(game.IsChallenge);
            Assert.AreEqual(EndingPhase.Summary, game.Final.Sequence.Phase, "the summary shows");
            Assert.AreEqual(EndingKind.Disobey, game.Final.Sequence.Kind);
            Assert.IsTrue(game.Clock.Stopped);
            Assert.IsTrue(save.Challenge.HasBest, "the run's time is saved as the best");
            Assert.IsTrue(sawTimer, "the HUD run timer is on");
            Assert.IsFalse(sawDevLabel, "no DEV label during the run");
            Assert.AreEqual(fast, sawFastForward, fast ? "fast-forward ran while waiting" : "no fast-forward without the flag");
            Assert.AreEqual(0, driver.Retries, "every room first time");

            // Nothing more after the summary: no input, the summary stays.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(EndingPhase.Summary, game.Final.Sequence.Phase);
        }
    }
}
#endif
