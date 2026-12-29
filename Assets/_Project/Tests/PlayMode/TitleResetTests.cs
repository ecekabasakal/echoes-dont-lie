using System.Collections;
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
    // RESET PROGRESS on the title screen (decision 2026-12-29): shown only when there is something to reset; a
    // second step "RESET PROGRESS?" with YES / NO, NO selected; NO, Esc or a click on NO goes back and keeps
    // everything; YES (Enter, Numpad Enter or a click) clears the run and the exits found, and the title then
    // shows no CONTINUE and no RESET PROGRESS. Real key presses on a test keyboard; clicks as UI pointer clicks.
    // The title uses a test save slot, never the player's.
    public class TitleResetTests : InputTestFixture
    {
        const string Key = "echoes.tests.titleReset";
        static readonly string[] ExitIds = { "1-3X", "2-1O" };

        Keyboard keyboard;
        SaveData save;
        GameObject go;
        TitleMenu title;

        public override void Setup()
        {
            base.Setup();
            DestroyEventSystems();
            keyboard = InputSystem.AddDevice<Keyboard>();
            save = new SaveData(Key);
            save.ResetAll();
        }

        public override void TearDown()
        {
            if (go != null) Object.Destroy(go);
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

        void SeedRun()
        {
            save.SaveRoom("2-1");
            save.SaveLies("told:2;caught:1");
            foreach (var id in ExitIds) save.Exits.MarkFound(id);
        }

        IEnumerator OpenTitle()
        {
            go = new GameObject("Title");
            go.SetActive(false); // Awake waits until the test save is set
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

        static void Click(MenuEntry entry)
        {
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(entry.gameObject, click, ExecuteEvents.pointerClickHandler);
        }

        static MenuEntry Entry(MenuView menu, string label)
        {
            foreach (var e in menu.Items) if (e.Label == label) return e;
            return null;
        }

        static bool ContinueEnabled(TitleMenu t) => Entry(t.Menu, TitleMenu.ContinueLabel).Button.interactable;

        void AssertNothingCleared()
        {
            Assert.IsTrue(save.HasSave, "the run is kept");
            Assert.AreEqual("told:2;caught:1", save.Lies, "the lie record is kept");
            Assert.AreEqual(ExitIds.Length, save.Exits.CountFound(ExitIds), "the exits found are kept");
        }

        // From NEW TEST to RESET PROGRESS with the arrows, then Enter: the confirmation opens on NO.
        IEnumerator AskResetByKeyboard()
        {
            Assert.AreEqual(TitleMenu.NewTestLabel, Selected);
            yield return Tap(keyboard.downArrowKey);
            Assert.AreEqual(TitleMenu.ContinueLabel, Selected);
            yield return Tap(keyboard.downArrowKey);
            Assert.AreEqual(TitleMenu.ResetLabel, Selected);
            yield return Tap(keyboard.enterKey);
            Assert.IsTrue(title.IsConfirmingReset, "the second step is shown");
            Assert.IsFalse(title.Menu.gameObject.activeInHierarchy, "in the menu's place");
            Assert.AreEqual(TitleMenu.NoLabel, Selected, "NO is selected by default");
            AssertNothingCleared();
        }

        [UnityTest]
        public IEnumerator NothingToReset_NoResetEntry()
        {
            yield return OpenTitle();
            Assert.IsNull(title.ResetEntry);
            Assert.IsNull(Entry(title.Menu, TitleMenu.ResetLabel));
            Assert.IsFalse(ContinueEnabled(title));
        }

        [UnityTest]
        public IEnumerator OnlyExitsFound_ResetIsOffered()
        {
            save.Exits.MarkFound("1-3X"); // a finished game: no run to continue, but exits found
            yield return OpenTitle();
            Assert.IsFalse(ContinueEnabled(title));
            Assert.IsNotNull(title.ResetEntry);
            yield return Tap(keyboard.downArrowKey); // CONTINUE is disabled and skipped
            Assert.AreEqual(TitleMenu.ResetLabel, Selected);
        }

        [UnityTest]
        public IEnumerator ConfirmationText_AndOrder()
        {
            SeedRun();
            yield return OpenTitle();
            CollectionAssert.AreEqual(new[] { TitleMenu.NewTestLabel, TitleMenu.ContinueLabel, TitleMenu.ResetLabel },
                new[] { title.Menu.Items[0].Label, title.Menu.Items[1].Label, title.Menu.Items[2].Label });
            Assert.AreEqual(2, title.ConfirmMenu.Items.Count);
            Assert.AreEqual(TitleMenu.YesLabel, title.ConfirmMenu.Items[0].Label);
            Assert.AreEqual(TitleMenu.NoLabel, title.ConfirmMenu.Items[1].Label);
            Assert.AreEqual("RESET PROGRESS?", TitleMenu.ResetPrompt);
        }

        [UnityTest]
        public IEnumerator EnterOnDefaultNo_KeepsEverything()
        {
            SeedRun();
            yield return OpenTitle();
            yield return AskResetByKeyboard();
            yield return Tap(keyboard.enterKey);
            Assert.IsFalse(title.IsConfirmingReset);
            Assert.IsTrue(title.Menu.gameObject.activeInHierarchy);
            Assert.AreEqual(TitleMenu.ResetLabel, Selected, "back on RESET PROGRESS");
            AssertNothingCleared();
            Assert.IsTrue(ContinueEnabled(title));
        }

        [UnityTest]
        public IEnumerator Escape_Cancels()
        {
            SeedRun();
            yield return OpenTitle();
            yield return AskResetByKeyboard();
            yield return Tap(keyboard.upArrowKey);
            Assert.AreEqual(TitleMenu.YesLabel, Selected, "even with YES selected");
            yield return Tap(keyboard.escapeKey);
            Assert.IsFalse(title.IsConfirmingReset);
            Assert.AreEqual(TitleMenu.ResetLabel, Selected);
            AssertNothingCleared();
        }

        [UnityTest]
        public IEnumerator EscapeOnTheMainMenu_DoesNothing()
        {
            SeedRun();
            yield return OpenTitle();
            yield return Tap(keyboard.escapeKey);
            Assert.IsFalse(title.IsConfirmingReset);
            Assert.AreEqual(TitleMenu.NewTestLabel, Selected);
            AssertNothingCleared();
        }

        [UnityTest]
        public IEnumerator Yes_ClearsEverything_AndContinueDisappears([Values(false, true)] bool numpad)
        {
            SeedRun();
            yield return OpenTitle();
            yield return AskResetByKeyboard();
            yield return Tap(keyboard.upArrowKey);
            Assert.AreEqual(TitleMenu.YesLabel, Selected);
            yield return Tap(numpad ? keyboard.numpadEnterKey : keyboard.enterKey);

            Assert.IsFalse(save.HasSave, "no run to continue");
            Assert.AreEqual("", save.Lies, "no lie record");
            Assert.AreEqual(0, save.Exits.CountFound(ExitIds), "exits found back to 0");
            Assert.IsFalse(save.HasProgress);

            Assert.IsFalse(title.IsConfirmingReset);
            Assert.IsTrue(title.Menu.gameObject.activeInHierarchy);
            Assert.IsFalse(ContinueEnabled(title), "CONTINUE is no longer offered");
            Assert.IsNull(title.ResetEntry, "nothing left to reset");
            Assert.AreEqual(TitleMenu.NewTestLabel, Selected);
        }

        [UnityTest]
        public IEnumerator Mouse_ClickNoKeeps_ClickYesClears()
        {
            SeedRun();
            yield return OpenTitle();
            Click(title.ResetEntry);
            yield return null;
            Assert.IsTrue(title.IsConfirmingReset);
            Click(Entry(title.ConfirmMenu, TitleMenu.NoLabel));
            yield return null;
            Assert.IsFalse(title.IsConfirmingReset);
            AssertNothingCleared();

            Click(title.ResetEntry);
            yield return null;
            Click(Entry(title.ConfirmMenu, TitleMenu.YesLabel));
            yield return null;
            yield return null;
            Assert.IsFalse(save.HasProgress);
            Assert.IsFalse(ContinueEnabled(title));
        }
    }
}
