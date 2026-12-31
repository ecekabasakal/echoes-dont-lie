using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // PLAY AGAIN / TITLE after a finished run (decision 2026-12-30), through the real Game setup: after either
    // ending's summary (and on the end-of-demo screen) the menu opens on PLAY AGAIN, up/down move between the two,
    // and Enter, a gamepad's south button or a click chooses. PLAY AGAIN = the title's NEW TEST (the saved run and
    // its lie record cleared, a new run from the first room); TITLE = the Boot scene. The exits found stay.
    // Scene loads go to SceneFlow.LoadSceneOverride; the new run is then started as the Game scene would start it.
    // Test keyboard, gamepad and mouse (a real click: pointer moved over the entry, through the UI module's
    // raycast). Two choices in one frame run only the first. A test save slot, never the player's.
    public class PlayAgainRunTests : InputTestFixture
    {
        const string SaveKey = "echoes.tests.playAgain";
        const string FoundExit = "1-3X";
        const float TimeoutSeconds = 40f;

        const string FirstRoom = @"id: pa
title: First
loop: 15
maxEchoes: 0
---
########
#......#
#......#
#P....X#
########
---
legend:
# wall
P spawn
X exit
";

        public enum EndingKind { Obey, Disobey }
        public enum Via { Keyboard, Mouse, Gamepad }

        readonly List<string> loaded = new List<string>();
        GameObject go;
        GameManager game;
        SaveData save;
        Keyboard keyboard;
        Gamepad pad;
        Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            DestroyEventSystems();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            mouse = InputSystem.AddDevice<Mouse>();
            loaded.Clear();
            SceneFlow.LoadSceneOverride = loaded.Add;
            save = new SaveData(SaveKey);
            save.ResetAll();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            DestroyGame();
            SceneFlow.Continue(); // back to the default start mode (still into the override)
            SceneFlow.LoadSceneOverride = null;
            save.ResetAll();
            DestroyEventSystems();
            base.TearDown();
        }

        void DestroyGame()
        {
            if (go == null) return;
            go.SetActive(false);
            Object.Destroy(go);
            go = null;
        }

        static void DestroyEventSystems()
        {
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                es.gameObject.SetActive(false);
                Object.DestroyImmediate(es.gameObject);
            }
        }

        static RoomSource FileSource(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        static List<RoomSource> Rooms(bool withFinal)
        {
            var list = new List<RoomSource> { new RoomSource("pa", FirstRoom) };
            if (withFinal) list.Add(FileSource("3-4"));
            return list;
        }

        // A run in progress: lies told and caught, and an exit found in an earlier run.
        void SeedRun()
        {
            var lies = new LieLedger();
            lies.MarkTold("Narrator_1_4#0");
            lies.MarkCaught("Narrator_2_1#0");
            save.SaveLies(lies.Serialize());
            save.Exits.MarkFound(FoundExit);
        }

        IEnumerator StartGame(bool withFinal, bool autoStart)
        {
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(Rooms(withFinal), save, autoStart);
            go.SetActive(true);
            yield return null; // Start
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        // From 3-4 to the summary by the given ending (the sequence shortened, as in FinalRoomRunTests).
        IEnumerator PlayToTheSummary(EndingKind ending)
        {
            SeedRun();
            yield return StartGame(true, false);
            game.LoadRoom(1);
            var final = game.Final;
            Assert.IsNotNull(final, "3-4 runs as the final room");
            final.Sequence.FillSeconds = 1f;
            final.Sequence.TextSeconds = 0.5f;
            final.Sequence.CreditsSeconds = 0.5f;

            if (ending == EndingKind.Obey)
            {
                Time.timeScale = 4f; // 15 s of countdown in about 4 s
                yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Obeyed, "the countdown to end");
            }
            else
            {
                yield return WaitUntil(() => final.Choice.Armed, "the move detector to arm");
                game.Player.ResetTo(game.Player.Position + new Vector2(1f, 0f)); // the player moves
                yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Disobeyed, "the move");
                game.Player.ResetTo(final.CorridorEnds[0].transform.position);
                yield return WaitUntil(() => final.View.EndingTextVisible, "the corridor's end");
                Assert.AreEqual("You chose.", final.View.EndingText);
            }
            yield return WaitUntil(() => final.View.Summary.IsShown, "the summary");
            Time.timeScale = 1f;
            yield return null;
            yield return null;
            Assert.IsFalse(save.HasSave, "the finished game cleared the save");
        }

        IEnumerator PlayToTheEndOfDemo()
        {
            SeedRun();
            yield return StartGame(false, false);
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");
            game.Player.ResetTo(game.CurrentRoom.Exits[0].transform.position);
            yield return WaitUntil(() => game.IsEndOfDemo, "the end-of-demo screen");
            yield return null;
            yield return null;
            Assert.IsTrue(save.HasSave, "the end of the demo keeps the run");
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

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        static MenuEntry Entry(MenuView menu, string label)
        {
            foreach (var e in menu.Items) if (e.Label == label) return e;
            return null;
        }

        // The two choices, PLAY AGAIN selected; down to TITLE and back up (keyboard or gamepad); then the chosen
        // entry by the given input.
        IEnumerator Choose(OverlayScreen screen, string label, Via via)
        {
            Assert.IsTrue(screen.IsShown);
            CollectionAssert.AreEqual(new[] { GameManager.PlayAgainLabel, GameManager.TitleLabel },
                new[] { screen.Menu.Items[0].Label, screen.Menu.Items[1].Label });
            Assert.AreEqual(2, screen.Menu.Items.Count);
            Assert.AreEqual(GameManager.PlayAgainLabel, Selected, "PLAY AGAIN is selected first");

            var down = via == Via.Gamepad ? pad.dpad.down : keyboard.downArrowKey;
            var up = via == Via.Gamepad ? pad.dpad.up : keyboard.upArrowKey;
            yield return Tap(down);
            Assert.AreEqual(GameManager.TitleLabel, Selected);
            yield return Tap(down);
            Assert.AreEqual(GameManager.TitleLabel, Selected, "TITLE is the last entry");
            yield return Tap(up);
            Assert.AreEqual(GameManager.PlayAgainLabel, Selected);
            Assert.IsEmpty(loaded, "moving chooses nothing");

            if (via == Via.Mouse)
            {
                yield return PointAt(Entry(screen.Menu, label));
                yield return Tap(mouse.leftButton);
                yield break;
            }
            if (label == GameManager.TitleLabel) yield return Tap(down);
            Assert.AreEqual(label, Selected);
            yield return Tap(via == Via.Gamepad ? pad.buttonSouth : keyboard.enterKey);
        }

        // Moves the test mouse over the entry's centre; the UI raycast there must hit the entry first (nothing
        // drawn over it blocks the click).
        IEnumerator PointAt(MenuEntry entry)
        {
            var rt = (RectTransform)entry.transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            Set(mouse.position, point);
            yield return null;
            yield return null;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.IsNotEmpty(hits, "the UI raycast finds something at " + point);
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(entry.transform),
                "the pointer is on " + entry.Label + ", not on " + hits[0].gameObject.name);
        }

        // What the Game scene does when PLAY AGAIN loads it: a new GameManager on the same save, started by itself.
        IEnumerator AssertANewRunStarts()
        {
            CollectionAssert.AreEqual(new[] { SceneFlow.GameScene }, loaded, "PLAY AGAIN loads the Game scene once");
            Assert.AreEqual(SceneFlow.StartMode.NewGame, SceneFlow.PendingStart, "as a new run, like NEW TEST");
            Assert.IsFalse(save.HasSave, "no run to continue");
            Assert.AreEqual("", save.Lies, "the lie record is cleared");
            Assert.AreEqual(1, save.Exits.CountFound(new[] { FoundExit }), "the exits found stay");

            DestroyGame();
            yield return null;
            yield return StartGame(true, true);
            Assert.AreEqual(0, game.RoomIndex, "the first room");
            Assert.AreEqual("pa", game.CurrentDefinition.Id);
            Assert.IsNull(game.Final);
            Assert.AreEqual(0, game.Ledger.ToldCount, "no lies told yet");
            Assert.AreEqual(0, game.Ledger.CaughtCount);
            Assert.AreEqual("pa", save.CurrentRoomId, "the new run is saved at its first room");
            Assert.AreEqual(1, save.Exits.CountFound(new[] { FoundExit }));
        }

        void AssertTitleLoaded()
        {
            CollectionAssert.AreEqual(new[] { SceneFlow.BootScene }, loaded, "TITLE loads the title once");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, save.Exits.CountFound(new[] { FoundExit }), "the exits found stay");
        }

        [UnityTest]
        public IEnumerator Ending_PlayAgain_StartsAFreshRunFromTheFirstRoom([Values] EndingKind ending, [Values] Via via)
        {
            yield return PlayToTheSummary(ending);
            yield return Choose(game.Final.View.Summary, GameManager.PlayAgainLabel, via);
            yield return AssertANewRunStarts();
        }

        [UnityTest]
        public IEnumerator Ending_Title_GoesBackToTheTitle([Values] EndingKind ending, [Values] Via via)
        {
            yield return PlayToTheSummary(ending);
            yield return Choose(game.Final.View.Summary, GameManager.TitleLabel, via);
            AssertTitleLoaded();
            Assert.IsFalse(save.HasSave, "the title offers no CONTINUE after a finished game");
        }

        [UnityTest]
        public IEnumerator EndOfDemo_PlayAgain_ClearsTheRun_AndStartsAFreshOne([Values] Via via)
        {
            yield return PlayToTheEndOfDemo();
            yield return Choose(game.EndScreen, GameManager.PlayAgainLabel, via);
            yield return AssertANewRunStarts();
        }

        [UnityTest]
        public IEnumerator EndOfDemo_Title_KeepsTheRunToContinue([Values] Via via)
        {
            yield return PlayToTheEndOfDemo();
            yield return Choose(game.EndScreen, GameManager.TitleLabel, via);
            AssertTitleLoaded();
            Assert.IsTrue(save.HasSave, "CONTINUE still resumes the last room");
            Assert.AreNotEqual("", save.Lies);
        }
    
        // Two choices in one frame (e.g. a double input): the first wins, the second does nothing, so PLAY AGAIN
        // after TITLE does not clear the run CONTINUE would resume.
        [UnityTest]
        public IEnumerator TwoChoicesInOneFrame_OnlyTheFirstRuns([Values] bool titleFirst)
        {
            yield return PlayToTheEndOfDemo();
            var title = Entry(game.EndScreen.Menu, GameManager.TitleLabel);
            var again = Entry(game.EndScreen.Menu, GameManager.PlayAgainLabel);
            (titleFirst ? title : again).Button.onClick.Invoke();
            (titleFirst ? again : title).Button.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { titleFirst ? SceneFlow.BootScene : SceneFlow.GameScene }, loaded);
            Assert.AreEqual(titleFirst, save.HasSave, titleFirst ? "TITLE keeps the run" : "PLAY AGAIN cleared it");
            yield return null;
            Assert.AreEqual(1, loaded.Count);
        }

        // A mouse click and Enter in the same frame (the button pressed on TITLE, which selects it; then released
        // together with Enter): one scene load.
        [UnityTest]
        public IEnumerator ClickAndEnterInOneFrame_ChooseOnce([Values] EndingKind ending)
        {
            yield return PlayToTheSummary(ending);
            var title = Entry(game.Final.View.Summary.Menu, GameManager.TitleLabel);
            int submits = 0;
            title.Button.onClick.AddListener(() => submits++);
            yield return PointAt(title);
            Press(mouse.leftButton);
            yield return null;
            yield return null;
            Assert.AreEqual(GameManager.TitleLabel, Selected, "the press selects TITLE");
            Assert.IsEmpty(loaded, "a click needs the release");
            Release(mouse.leftButton);
            Press(keyboard.enterKey);
            yield return null;
            yield return null;
            Release(keyboard.enterKey);
            yield return null;
            yield return null;
            Assert.AreEqual(2, submits, "the click and Enter both chose TITLE");
            CollectionAssert.AreEqual(new[] { SceneFlow.BootScene }, loaded, "the title loads once");
        }
    }
}
