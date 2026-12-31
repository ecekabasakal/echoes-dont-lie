using System.Collections;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Enter and Numpad Enter both choose the selected menu entry (decision 2026-12-29). Every menu (title, pause,
    // end of demo, the ending summary's PLAY AGAIN / TITLE) is a MenuView/OverlayScreen driven by the UI module that
    // UIFactory.EnsureEventSystem sets up, so one menu here covers them all. Real key presses on a test keyboard.
    public class MenuSubmitKeyTests : InputTestFixture
    {
        GameObject root;

        // An event system left by another test would keep its actions bound to the real input devices, and
        // EnsureEventSystem would reuse it: start from none.
        public override void Setup()
        {
            base.Setup();
            DestroyEventSystems();
        }

        public override void TearDown()
        {
            if (root != null) Object.Destroy(root);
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

        [UnityTest]
        public IEnumerator EnterAndNumpadEnter_ChooseTheSelectedEntry([Values(false, true)] bool numpad)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            root = new GameObject("Root");
            var screen = OverlayScreen.Create(root.transform, "Menu", "TEST", UIFactory.OverlayColor, 10);
            int chosen = 0;
            screen.Add("CHOOSE", () => chosen++);
            screen.Show();
            yield return null;
            yield return null;
            Assert.IsNotNull(EventSystem.current, "the UI's event system");
            Assert.IsNotNull(EventSystem.current.currentSelectedGameObject, "the first entry is selected");

            var key = numpad ? keyboard.numpadEnterKey : keyboard.enterKey;
            Press(key);
            yield return null;
            yield return null;
            Release(key);
            yield return null;
            Assert.AreEqual(1, chosen, (numpad ? "Numpad Enter" : "Enter") + " chooses the entry once");
        }

        [Test]
        public void TheModulesSubmitAction_IsBoundToEnterAndNumpadEnter()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            UIFactory.EnsureEventSystem();
            var module = Object.FindAnyObjectByType<InputSystemUIInputModule>();
            Assert.IsNotNull(module);
            var submit = module.submit.action;
            Assert.IsTrue(submit.enabled);
            CollectionAssert.Contains(submit.controls, keyboard.enterKey);
            CollectionAssert.Contains(submit.controls, keyboard.numpadEnterKey);
            Assert.AreEqual(module.actionsAsset, module.move.action.actionMap.asset, "navigation uses the same actions");
        }

        // Each event system owns its copy of the UI actions and frees it when it goes (no asset per scene leaked).
        [UnityTest]
        public IEnumerator DestroyingTheEventSystem_FreesItsActions()
        {
            UIFactory.EnsureEventSystem();
            var module = Object.FindAnyObjectByType<InputSystemUIInputModule>();
            var asset = module.actionsAsset;
            Assert.IsTrue(asset != null);
            Object.Destroy(module.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(asset == null, "the actions asset is destroyed with its event system");
        }
    }
}
