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
    // Challenge mode (decision 2026-12-30, Q41-Q45) through the real Game setup with a test keyboard and gamepad:
    // the run clock (real time minus pauses; fast-forward counts as real time; restart room, R and C don't stop
    // it; per-room splits), rooms that don't wait for lines, the skip key in both modes (never while a menu is
    // open), the challenge pause menu, the summary (times, best, NEW RECORD and its line), unlocking after a
    // normal finish, PLAY AGAIN / TITLE from both endings, no room jump, and the normal run's save left alone.
    // Scene loads go to SceneFlow.LoadSceneOverride. A test save slot, never the player's.
    public class ChallengeRunTests : InputTestFixture
    {
        const string SaveKey = "echoes.tests.challengeRun";
        const float TimeoutSeconds = 40f;
        const string RecordLine = "A new record. Your past self is slower than you now.";

        const string RoomA = @"id: ca
title: Challenge A
loop: 15
maxEchoes: 1
narrator: Narrator_CA
---
##############
#............#
#............#
#P..........X#
##############
---
legend:
# wall
P spawn
X exit
";

        const string RoomB = @"id: cb
title: Challenge B
loop: 15
maxEchoes: 1
narrator: Narrator_CB
---
##############
#............#
#............#
#P..........X#
##############
---
legend:
# wall
P spawn
X exit
";

        const string CompletedLine = "Room A is done, and this line takes a while to type out completely.";
        const string Narrator = "[Narrator_CA]\nsay: Normal first.\nsay: Second line of room A.\n"
            + "on challenge-start: Challenge first.\non room-completed: " + CompletedLine + "\n"
            + "[Narrator_CB]\nsay: B.\n";

        public enum EndingKind { Obey, Disobey }

        readonly List<string> loaded = new List<string>();
        GameObject go;
        GameManager game;
        SaveData save;
        Keyboard keyboard;
        Gamepad pad;

        public override void Setup()
        {
            base.Setup();
            DestroyEventSystems();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            loaded.Clear();
            SceneFlow.LoadSceneOverride = loaded.Add;
            save = new SaveData(SaveKey);
            save.ResetAll();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null)
            {
                go.SetActive(false);
                Object.Destroy(go);
            }
            SceneFlow.Continue(); // back to the default start mode (into the override)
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

        static RoomSource FileSource(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        static List<RoomSource> AB() => new List<RoomSource> { new RoomSource("ca", RoomA), new RoomSource("cb", RoomB) };
        static List<RoomSource> Final() => new List<RoomSource> { FileSource("3-4") };

        // narrator: null = the game's data (Resources).
        IEnumerator StartGame(List<RoomSource> sources, bool challenge, string narrator = Narrator)
        {
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            if (narrator != null) game.ConfigureNarrator(narrator);
            yield return null; // Start
            if (challenge) game.StartChallengeRun();
            else game.LoadRoom(0);
            if (game.Final == null) yield return WaitUntil(() => !game.Bridge.InputBlocked && game.Player.IsGrounded, "input and the ground");
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what, float timeout = TimeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        static IEnumerator RealSeconds(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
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

        static string Selected
        {
            get
            {
                var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                var entry = selected != null ? selected.GetComponent<MenuEntry>() : null;
                return entry != null ? entry.Label : null;
            }
        }

        static MenuEntry Entry(MenuView menu, string label)
        {
            foreach (var e in menu.Items) if (e.Label == label) return e;
            Assert.Fail("no entry " + label);
            return null;
        }

        static string[] Labels(MenuView menu)
        {
            var labels = new string[menu.Items.Count];
            for (int i = 0; i < labels.Length; i++) labels[i] = menu.Items[i].Label;
            return labels;
        }

        void CompleteRoom() => game.Player.ResetTo(game.CurrentRoom.Exits[0].transform.position);

        // A saved normal run the challenge must never touch.
        string normalLies;

        void SeedNormalRun()
        {
            var lies = new LieLedger();
            lies.MarkTold("Narrator_1_4#0");
            lies.MarkTold("Narrator_2_1#0");
            lies.MarkCaught("Narrator_2_1#0");
            normalLies = lies.Serialize();
            save.SaveRoom("2-1");
            save.SaveLies(normalLies);
        }

        void AssertNormalRunUntouched()
        {
            Assert.AreEqual("2-1", save.CurrentRoomId, "the normal run's room");
            Assert.AreEqual(normalLies, save.Lies, "the normal run's lies");
        }

        // 3-4 to the summary by the given ending (the sequence shortened).
        IEnumerator PlayToTheSummary(EndingKind ending)
        {
            var final = game.Final;
            Assert.IsNotNull(final, "3-4 runs as the final room");
            final.Sequence.FillSeconds = 1f;
            final.Sequence.TextSeconds = 0.5f;
            final.Sequence.CreditsSeconds = 0.5f;
            if (ending == EndingKind.Obey)
            {
                Time.timeScale = 4f;
                yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Obeyed, "the countdown to end");
            }
            else
            {
                yield return WaitUntil(() => final.Choice.Armed, "the move detector to arm");
                game.Player.ResetTo(game.Player.Position + new Vector2(1f, 0f));
                yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Disobeyed, "the move");
                game.Player.ResetTo(final.CorridorEnds[0].transform.position);
            }
            yield return WaitUntil(() => final.EndingStarted, "the ending to start");
            yield return WaitUntil(() => final.View.Summary.IsShown, "the summary");
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        // ---------- the run clock ----------

        [UnityTest]
        public IEnumerator Clock_RunsFromTheFirstRoom_AndStopsWhilePaused()
        {
            yield return StartGame(AB(), true);
            var clock = game.Clock;
            Assert.IsTrue(clock.Running);
            Assert.AreEqual(0, clock.CurrentRoom);
            Assert.IsNotNull(game.RunSeconds, "the HUD shows the run time");
            yield return RealSeconds(0.3f);
            Assert.Greater(clock.TotalSeconds, 0.2f);

            yield return Tap(keyboard.escapeKey);
            Assert.IsTrue(game.IsPaused);
            float atPause = clock.TotalSeconds;
            yield return RealSeconds(0.4f);
            Assert.AreEqual(atPause, clock.TotalSeconds, 1e-4f, "nothing counts while paused");

            yield return Tap(keyboard.escapeKey);
            Assert.IsFalse(game.IsPaused);
            float atResume = clock.TotalSeconds;
            yield return RealSeconds(0.3f);
            Assert.Greater(clock.TotalSeconds, atResume + 0.2f, "counting again");
        }

        [UnityTest]
        public IEnumerator Clock_CountsRealTime_SoFastForwardMakesARunFaster()
        {
            yield return StartGame(AB(), true);
            Press(keyboard.fKey);
            yield return WaitUntil(() => game.FastForward.IsActive, "fast-forward");
            double real0 = Time.realtimeSinceStartupAsDouble;
            float clock0 = game.Clock.TotalSeconds, game0 = Time.time;
            yield return RealSeconds(0.6f);
            float real = (float)(Time.realtimeSinceStartupAsDouble - real0);
            float counted = game.Clock.TotalSeconds - clock0, played = Time.time - game0;
            Assert.IsTrue(game.FastForward.IsActive);
            Assert.AreEqual(real, counted, 0.1f, "the clock counts real time");
            Assert.Greater(played, 2f * counted, "while the game runs about 3x");
            Release(keyboard.fKey);
        }

        [UnityTest]
        public IEnumerator Clock_KeepsRunning_ThroughRestartRoom_R_AndC()
        {
            yield return StartGame(AB(), true);
            var clock = game.Clock;
            yield return RealSeconds(0.2f);

            float before = clock.TotalSeconds;
            game.RestartRoom(); // the pause menu's RESTART ROOM
            yield return null;
            Assert.IsTrue(clock.Running);
            Assert.GreaterOrEqual(clock.TotalSeconds, before, "not reset");
            Assert.AreEqual(0, clock.CurrentRoom);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input after the restart");

            yield return WaitUntil(() => game.Loop.Controller.Step >= game.Loop.Controller.MinLoopSteps, "the minimum loop length");
            int loop = game.Loop.LoopNumber;
            before = clock.TotalSeconds;
            yield return Tap(keyboard.rKey);
            yield return WaitUntil(() => game.Loop.LoopNumber == loop + 1, "R to end the loop");
            Assert.IsTrue(clock.Running);
            Assert.GreaterOrEqual(clock.TotalSeconds, before);

            before = clock.TotalSeconds;
            Press(keyboard.cKey); // hold C 1 s: clear the echoes, restart the room's loops
            yield return RealSeconds(1.3f);
            Release(keyboard.cKey);
            yield return null;
            Assert.IsTrue(clock.Running);
            Assert.Greater(clock.TotalSeconds, before + 1f, "C did not stop or reset it");
            Assert.AreEqual(clock.TotalSeconds, clock.SplitSeconds(0), 1e-4f, "all of it in the first room");
        }

        [UnityTest]
        public IEnumerator CompletingARoom_LoadsTheNextAtOnce_WithItsLineStillPlaying_AndASplitPerRoom()
        {
            yield return StartGame(AB(), true);
            yield return RealSeconds(0.2f);
            bool exited = false;
            game.CurrentRoom.Exits[0].PlayerExited += _ => exited = true;
            CompleteRoom();
            yield return WaitUntil(() => exited, "the player at the exit");
            int frames = 0;
            while (game.RoomIndex == 0 && frames < 10) { frames++; yield return null; }
            Assert.AreEqual(1, game.RoomIndex, "no wait for the room-completed line");
            Assert.LessOrEqual(frames, 3);
            Assert.AreEqual(CompletedLine, game.Narrator.Queue.Current?.Text, "the line plays on into the next room");
            Assert.IsTrue(game.Narrator.Queue.IsTyping);
            var clock = game.Clock;
            Assert.AreEqual(1, clock.CurrentRoom);
            float first = clock.SplitSeconds(0);
            Assert.Greater(first, 0.15f);
            yield return RealSeconds(0.2f);
            Assert.AreEqual(first, clock.SplitSeconds(0), 1e-4f, "room A's time is final");
            Assert.Greater(clock.SplitSeconds(1), 0.1f, "room B's time runs");
            Assert.AreEqual(clock.TotalSeconds, clock.SplitSeconds(0) + clock.SplitSeconds(1), 1e-3f);
        }

        // Ece (2026-12-30): in challenge mode losing focus pauses the game (pause menu up, the clock stops); it stays
        // paused when focus comes back, until the player resumes.
        [UnityTest]
        public IEnumerator FocusLoss_PausesAChallengeRun_AndTheClockStops()
        {
            yield return StartGame(AB(), true);
            yield return RealSeconds(0.2f);
            go.SendMessage("OnApplicationFocus", false);
            Assert.IsTrue(game.IsPaused);
            Assert.IsTrue(game.PauseScreen.IsShown, "the pause menu shows");
            Assert.AreEqual(GameManager.RestartRunLabel, game.PauseScreen.Menu.Items[2].Label, "the challenge pause menu");
            float atPause = game.Clock.TotalSeconds;
            yield return RealSeconds(0.3f);
            go.SendMessage("OnApplicationFocus", true);
            yield return null;
            Assert.IsTrue(game.IsPaused, "still paused with focus back");
            Assert.AreEqual(atPause, game.Clock.TotalSeconds, 1e-4f, "no time counted");
            game.Resume();
            yield return RealSeconds(0.2f);
            Assert.Greater(game.Clock.TotalSeconds, atPause + 0.1f);
        }

        [UnityTest]
        public IEnumerator FocusLoss_PausesANormalRunToo()
        {
            // Ece (2026-12-31): normal mode pauses on focus loss as well, with the normal pause menu.
            yield return StartGame(AB(), false);
            go.SendMessage("OnApplicationFocus", false);
            yield return null;
            Assert.IsTrue(game.IsPaused);
            Assert.IsTrue(game.PauseScreen.IsShown);
            foreach (var item in game.PauseScreen.Menu.Items)
                Assert.AreNotEqual(GameManager.RestartRunLabel, item.Label, "the normal pause menu");
            go.SendMessage("OnApplicationFocus", true);
            yield return null;
            Assert.IsTrue(game.IsPaused, "still paused with focus back");
            game.Resume();
            yield return null;
            Assert.IsFalse(game.IsPaused);
        }

        [UnityTest]
        public IEnumerator FocusLoss_BetweenRooms_PausesOnceTheNextRoomIsUp()
        {
            yield return StartGame(AB(), false);
            CompleteRoom();
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "waiting for the room-completed line");
            go.SendMessage("OnApplicationFocus", false);
            Assert.IsFalse(game.IsPaused, "no pause while the room changes");
            yield return WaitUntil(() => game.IsPaused, "paused once the next room is up");
            Assert.AreEqual(1, game.RoomIndex);
            Assert.IsTrue(game.PauseScreen.IsShown);
            go.SendMessage("OnApplicationFocus", true);
            game.Resume();
            yield return null;
            Assert.IsFalse(game.IsPaused, "focus back: no new pause");
        }

        [UnityTest]
        public IEnumerator Hud_ShowsTheRunTime_OnlyInAChallengeRun([Values(false, true)] bool challenge)
        {
            yield return StartGame(AB(), challenge);
            yield return null;
            var timer = go.GetComponent<RunTimerView>();
            Assert.IsNotNull(timer, "the run timer sits on the HUD's host");
            Assert.AreEqual(challenge, timer.Visible);
            if (challenge)
            {
                yield return RealSeconds(0.2f);
                yield return null;
                Assert.AreNotEqual("0:00.00", timer.TimeText, "it follows the clock");
            }
        }

        // ---------- the narrator ----------

        [UnityTest]
        public IEnumerator ChallengeRun_OpensWithTheChallengeLine_ARestartLeavesOutTheFirstLine()
        {
            yield return StartGame(AB(), true);
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the first line");
            Assert.AreEqual("Challenge first.", game.Narrator.Queue.Current.Text);
            game.RestartRoom();
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the first line after the restart");
            Assert.AreEqual("Second line of room A.", game.Narrator.Queue.Current.Text, "neither first line again");
        }

        [UnityTest]
        public IEnumerator NormalRun_OpensWithTheRoomsFirstLine()
        {
            yield return StartGame(AB(), false);
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the first line");
            Assert.AreEqual("Normal first.", game.Narrator.Queue.Current.Text);
            Assert.IsNull(game.RunSeconds, "no run time in a normal run");
            Assert.IsNull(game.Clock);
        }

        [UnityTest]
        public IEnumerator NormalRun_SkippingTheCompletedLine_StartsTheNextRoomAtOnce([Values(false, true)] bool gamepad)
        {
            yield return StartGame(AB(), false);
            CompleteRoom();
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the wait for the completed line");
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(0, game.RoomIndex, "normal run: the next room waits for the line");
            Assert.AreEqual(CompletedLine, game.Narrator.Queue.Current?.Text);
            yield return Tap(gamepad ? pad.buttonEast : keyboard.enterKey);
            Assert.AreEqual(1, game.RoomIndex, "skipped: the next room starts at once");
            Assert.IsFalse(game.IsWaitingForCompletedLine);
        }

        [UnityTest]
        public IEnumerator Skip_RemovesTheLineOnScreen_InAChallengeRun([Values(false, true)] bool numpad)
        {
            yield return StartGame(AB(), true);
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the first line");
            var first = game.Narrator.Queue.Current;
            yield return Tap(numpad ? keyboard.numpadEnterKey : keyboard.enterKey);
            Assert.AreNotSame(first, game.Narrator.Queue.Current, "the line went away");
            Assert.AreEqual("Second line of room A.", game.Narrator.Queue.Current?.Text, "the next one started");
            Assert.IsFalse(game.IsPaused, "Enter does nothing else in a room");
        }

        [UnityTest]
        public IEnumerator Enter_WhilePaused_ChoosesTheMenuEntry_AndSkipsNothing()
        {
            yield return StartGame(AB(), false);
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the first line");
            yield return Tap(keyboard.escapeKey);
            Assert.IsTrue(game.IsPaused);
            var line = game.Narrator.Queue.Current;
            Assert.AreEqual(GameManager.ResumeLabel, Selected);
            yield return Tap(keyboard.enterKey);
            Assert.IsFalse(game.IsPaused, "Enter chose RESUME");
            Assert.AreSame(line, game.Narrator.Queue.Current, "and did not skip the line");
            Assert.AreEqual(0, game.RoomIndex);
        }

        // ---------- the pause menu ----------

        [UnityTest]
        public IEnumerator PauseMenu_Challenge_HasRestartRunAndQuitToTitle_NormalIsUnchanged()
        {
            yield return StartGame(AB(), false);
            CollectionAssert.AreEqual(new[] { GameManager.ResumeLabel, GameManager.RestartRoomLabel, GameManager.QuitLabel },
                Labels(game.PauseScreen.Menu));
            go.SetActive(false);
            Object.Destroy(go);
            yield return null;

            yield return StartGame(AB(), true);
            CollectionAssert.AreEqual(new[] { "RESUME", "RESTART ROOM", "RESTART RUN", "QUIT TO TITLE" }, Labels(game.PauseScreen.Menu));
        }

        [UnityTest]
        public IEnumerator PauseMenu_RestartRoom_KeepsTheClock()
        {
            SeedNormalRun();
            yield return StartGame(AB(), true);
            yield return RealSeconds(0.2f);
            yield return Tap(keyboard.escapeKey);
            float before = game.Clock.TotalSeconds;
            Entry(game.PauseScreen.Menu, GameManager.RestartRoomLabel).Button.onClick.Invoke();
            yield return null;
            Assert.IsFalse(game.IsPaused);
            Assert.IsTrue(game.Clock.Running);
            Assert.GreaterOrEqual(game.Clock.TotalSeconds, before);
            yield return RealSeconds(0.2f);
            Assert.Greater(game.Clock.TotalSeconds, before + 0.1f);
            Assert.IsEmpty(loaded);
            AssertNormalRunUntouched();
        }

        [UnityTest]
        public IEnumerator PauseMenu_RestartRun_StartsANewChallengeRun_QuitToTitle_GoesBack([Values(false, true)] bool restartRun)
        {
            SeedNormalRun();
            yield return StartGame(AB(), true);
            yield return Tap(keyboard.escapeKey);
            Entry(game.PauseScreen.Menu, restartRun ? GameManager.RestartRunLabel : GameManager.QuitToTitleLabel).Button.onClick.Invoke();
            yield return null;
            if (restartRun)
            {
                CollectionAssert.AreEqual(new[] { SceneFlow.GameScene }, loaded);
                Assert.AreEqual(SceneFlow.StartMode.Challenge, SceneFlow.PendingStart, "a new challenge run (clock from 0)");
            }
            else CollectionAssert.AreEqual(new[] { SceneFlow.BootScene }, loaded);
            AssertNormalRunUntouched();
        }

        [UnityTest]
        public IEnumerator NoRoomJump_InAChallengeRun()
        {
            yield return StartGame(AB(), true);
            Assert.IsNotNull(game.DevJump, "the dev room jump exists in the editor");
            Assert.IsFalse(game.DevJump.Jump(1));
            yield return null;
            Assert.AreEqual(0, game.RoomIndex);
            Assert.IsFalse(game.DevJump.LabelShown);
        }

        // ---------- the summary ----------

        [UnityTest]
        public IEnumerator ChallengeEnding_Summary_PlayAgainRepeatsTheChallenge_TitleGoesBack(
            [Values] EndingKind ending, [Values(false, true)] bool playAgain)
        {
            SeedNormalRun();
            save.Exits.MarkFound("1-3X");
            yield return StartGame(Final(), true, null);
            yield return PlayToTheSummary(ending);
            var view = game.Final.View;
            Assert.IsTrue(game.Clock.Stopped);
            Assert.IsTrue(view.RunTimesVisible);
            Assert.AreEqual(ChallengeSummary.TimeText(game.Clock.TotalSeconds), view.RunTimeText);
            Assert.AreEqual(1, view.SplitsShown, "one room in this run");
            Assert.IsFalse(view.ChallengeUnlockedVisible);
            Assert.AreEqual(RunClock.Centiseconds(game.Clock.TotalSeconds), save.Challenge.BestCentiseconds, "the best is saved");
            Assert.AreEqual(GameManager.PlayAgainLabel, Selected);
            AssertNormalRunUntouched();

            if (!playAgain) yield return Tap(keyboard.downArrowKey);
            yield return Tap(keyboard.enterKey);
            if (playAgain)
            {
                CollectionAssert.AreEqual(new[] { SceneFlow.GameScene }, loaded);
                Assert.AreEqual(SceneFlow.StartMode.Challenge, SceneFlow.PendingStart, "PLAY AGAIN repeats the challenge");
            }
            else CollectionAssert.AreEqual(new[] { SceneFlow.BootScene }, loaded);
            AssertNormalRunUntouched();
            Assert.IsTrue(save.Exits.IsFound("1-3X"));
        }

        [UnityTest]
        public IEnumerator NewRecord_OnlyWhenFasterThanTheBest_WithTheNarratorsLine([Values(false, true)] bool beatIt)
        {
            save.Challenge.Submit(beatIt ? 99 * 6000 : 1); // a best of 99 minutes, or of 0.01 s
            yield return StartGame(Final(), true, null);
            yield return PlayToTheSummary(EndingKind.Disobey);
            var view = game.Final.View;
            Assert.AreEqual(beatIt, game.NewRecord);
            if (beatIt)
            {
                Assert.AreEqual(RunClock.Centiseconds(game.Clock.TotalSeconds), save.Challenge.BestCentiseconds);
                Assert.IsTrue(view.NewRecordVisible, "NEW RECORD");
                Assert.AreEqual(ChallengeSummary.BestText(save.Challenge.BestCentiseconds), view.BestText);
                yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the new-record line");
                Assert.AreEqual(RecordLine, game.Narrator.Queue.Current.Text);
                Assert.AreEqual(NarratorBox.Layout.Box, game.Narrator.Box.CurrentLayout, "in the bottom box");
                Assert.IsFalse(game.Narrator.Box.Glitch);
            }
            else
            {
                Assert.AreEqual(1, save.Challenge.BestCentiseconds, "the best stays");
                Assert.AreEqual(ChallengeSummary.BestText(1), view.BestText);
                Assert.IsFalse(view.NewRecordVisible);
                for (int i = 0; i < 10; i++) yield return null;
                Assert.IsTrue(game.Narrator.Queue.IsIdle, "no line");
            }
        }

        [UnityTest]
        public IEnumerator NormalEnding_UnlocksChallenge_ShowingItOnlyTheFirstTime([Values] EndingKind ending)
        {
            yield return StartGame(Final(), false, null);
            yield return PlayToTheSummary(ending);
            Assert.IsTrue(save.Challenge.Unlocked);
            Assert.IsTrue(game.ChallengeUnlockedNow);
            Assert.IsTrue(game.Final.View.ChallengeUnlockedVisible, "CHALLENGE UNLOCKED");
            Assert.IsFalse(game.Final.View.RunTimesVisible, "no times in a normal run");
            Assert.IsFalse(save.Challenge.HasBest);

            go.SetActive(false);
            Object.Destroy(go);
            yield return null;
            yield return StartGame(Final(), false, null);
            yield return PlayToTheSummary(ending);
            Assert.IsFalse(game.ChallengeUnlockedNow);
            Assert.IsFalse(game.Final.View.ChallengeUnlockedVisible, "only the first time");
        }

        [UnityTest]
        public IEnumerator ChallengeEnding_DoesNotUnlockOrClear()
        {
            SeedNormalRun();
            yield return StartGame(Final(), true, null);
            yield return PlayToTheSummary(EndingKind.Disobey);
            Assert.IsFalse(save.Challenge.Unlocked, "unlocking is for normal runs (a locked slot here: the test started the run)");
            AssertNormalRunUntouched();
        }
    }
}
