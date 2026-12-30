using System.Collections;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // The title's CHALLENGE entry (decision 2026-12-30): only once challenge mode is unlocked, after CONTINUE;
    // choosing it starts a challenge run (its own start mode) and leaves the saved normal run alone; RESET
    // PROGRESS locks it again (and clears the best time). Test keyboard; a test save slot; scene loads go to
    // SceneFlow.LoadSceneOverride.
    public class TitleChallengeTests : InputTestFixture
    {
        const string Key = "echoes.tests.titleChallenge";

        readonly List<string> loaded = new List<string>();
        Keyboard keyboard;
        SaveData save;
        GameObject go;
        TitleMenu title;

        public override void Setup()
        {
            base.Setup();
            DestroyEventSystems();
            keyboard = InputSystem.AddDevice<Keyboard>();
            loaded.Clear();
            SceneFlow.LoadSceneOverride = loaded.Add;
            save = new SaveData(Key);
            save.ResetAll();
        }

        public override void TearDown()
        {
            if (go != null) Object.Destroy(go);
            SceneFlow.Continue();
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

        IEnumerator OpenTitle()
        {
            go = new GameObject("Title");
            go.SetActive(false);
            title = go.AddComponent<TitleMenu>();
            title.Save = save;
            go.SetActive(true);
            yield return null;
            yield return null;
        }

        static string Selected
        {
            get
            {
                var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                var entry = selected != null ? selected.GetComponent<MenuEntry>() : null;
                return entry != null ? entry.Label : null;
            }
        }

        IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            yield return null;
            Release(key);
            yield return null;
            yield return null;
        }

        static List<string> Labels(MenuView menu)
        {
            var labels = new List<string>();
            foreach (var e in menu.Items) labels.Add(e.Label);
            return labels;
        }

        [UnityTest]
        public IEnumerator Locked_NoChallengeEntry()
        {
            save.Exits.MarkFound("1-3X");
            yield return OpenTitle();
            Assert.IsNull(title.ChallengeEntry);
            CollectionAssert.DoesNotContain(Labels(title.Menu), TitleMenu.ChallengeLabel);
        }

        [UnityTest]
        public IEnumerator Unlocked_ChallengeAfterContinue_StartsAChallengeRun_TheSavedRunStays()
        {
            save.SaveRoom("2-1");
            save.Challenge.Unlock();
            yield return OpenTitle();
            Assert.IsNotNull(title.ChallengeEntry);
            var labels = Labels(title.Menu);
            CollectionAssert.AreEqual(new[] { TitleMenu.NewTestLabel, TitleMenu.ContinueLabel, TitleMenu.ChallengeLabel, TitleMenu.ResetLabel },
                labels.GetRange(0, 4));

            yield return Tap(keyboard.downArrowKey);
            yield return Tap(keyboard.downArrowKey);
            Assert.AreEqual(TitleMenu.ChallengeLabel, Selected);
            yield return Tap(keyboard.enterKey);
            CollectionAssert.AreEqual(new[] { SceneFlow.GameScene }, loaded);
            Assert.AreEqual(SceneFlow.StartMode.Challenge, SceneFlow.PendingStart);
            Assert.AreEqual("2-1", save.CurrentRoomId, "CONTINUE still resumes the normal run");
        }

        [UnityTest]
        public IEnumerator ResetProgress_LocksChallengeAgain_AndClearsTheBest()
        {
            save.Challenge.Unlock();
            save.Challenge.Submit(12345);
            yield return OpenTitle();
            Assert.IsNotNull(title.ChallengeEntry);
            title.ResetEntry.Button.onClick.Invoke();
            yield return null;
            Assert.IsTrue(title.IsConfirmingReset);
            title.ConfirmMenu.Items[0].Button.onClick.Invoke(); // YES
            yield return null;
            Assert.IsFalse(save.Challenge.Unlocked);
            Assert.IsFalse(save.Challenge.HasBest);
            Assert.IsNull(title.ChallengeEntry, "no CHALLENGE after the reset");
            CollectionAssert.DoesNotContain(Labels(title.Menu), TitleMenu.ChallengeLabel);
        }
    }
}
