using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Audio;
using Echoes.Core;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Sounds through the real Game setup (GameManager binds the persistent GameSfx). The player persists between
    // tests (it survives scene loads), so counts are compared before and after.
    public class SfxRunTests
    {
        const string SaveKey = "echoes.tests.sfxRun";
        const float TimeoutSeconds = 30f;

        GameObject go;
        GameManager game;
        SaveData save;

        static RoomSource Source(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        IEnumerator StartGame(string id)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new List<RoomSource> { Source(id) }, save, false);
            go.SetActive(true);
            yield return null; // Start
            game.LoadRoom(0);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            var eventSystem = GameObject.Find("EventSystem");
            if (eventSystem != null) Object.Destroy(eventSystem);
            save?.Clear();
            save?.Exits.ClearAll(); // exits found survive Clear by design
            save?.Challenge.ClearAll(); // finishing a normal run unlocks challenge mode
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        IEnumerator PlayMinLoop()
        {
            yield return WaitUntil(() => !game.Bridge.InputBlocked
                && game.Loop.Controller.Step >= game.Loop.Controller.MinLoopSteps, "the minimum loop length");
        }

        [UnityTest]
        public IEnumerator GameUsesThePersistentPlayer_AndAListener()
        {
            yield return StartGame("1-2");
            Assert.IsNotNull(game.Sfx);
            Assert.AreSame(GameSfx.Current, game.Sfx);
            Assert.AreNotSame(go, game.Sfx.gameObject, "not destroyed with the Game scene");
            Assert.GreaterOrEqual(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, 1, "something hears the sounds");
        }

        [UnityTest]
        public IEnumerator PlayerDeath_PlaysTheWahWah_ThenOnlyTheChime()
        {
            yield return StartGame("1-2");
            yield return PlayMinLoop();
            var sfx = game.Sfx;
            int death = sfx.PlayCount(SfxSound.Death), chime = sfx.PlayCount(SfxSound.EchoCreated);
            int rewind = sfx.PlayCount(SfxSound.LoopEnd) + sfx.PlayCount(SfxSound.LoopEndEcho);

            game.Player.Kill();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(2, game.Loop.LoopNumber);
            Assert.AreEqual(death + 1, sfx.PlayCount(SfxSound.Death));
            Assert.AreEqual(chime + 1, sfx.PlayCount(SfxSound.EchoCreated));
            Assert.AreEqual(rewind, sfx.PlayCount(SfxSound.LoopEnd) + sfx.PlayCount(SfxSound.LoopEndEcho), "no rewind on a death");
        }

        [UnityTest]
        public IEnumerator EndLoopKey_PlaysRewindAndChime_AndTheRespawnIsSilent()
        {
            yield return StartGame("1-2");
            yield return PlayMinLoop();
            var sfx = game.Sfx;
            int both = sfx.PlayCount(SfxSound.LoopEndEcho);
            int falls = sfx.PlayCount(SfxSound.Fall), lands = sfx.PlayCount(SfxSound.Land);

            game.Bridge.RequestEndLoop();
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, game.Loop.EchoesUsed);
            Assert.AreEqual(both + 1, sfx.PlayCount(SfxSound.LoopEndEcho));
            Assert.AreEqual(falls, sfx.PlayCount(SfxSound.Fall), "back at the spawn: no whoops");
            Assert.AreEqual(lands, sfx.PlayCount(SfxSound.Land), "back at the spawn: no landing");
        }
    }
}
