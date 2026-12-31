using System.Collections;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // The wait for the room-completed line (decision 2026-12-29; RoomTransitionRunTests covers every real
    // transition): the player is frozen, input and pause are off, the save already points at the next room, and
    // a dev jump or restart during the wait cancels it without carrying the line along. Test rooms and narrator
    // data; a test keyboard for Esc.
    public class CompletedLineWaitRunTests : InputTestFixture
    {
        const string SaveKey = "echoes.tests.completedLineWait";
        const float TimeoutSeconds = 20f; // real time

        // The exit hangs over spikes: touching it mid-air, the player would fall onto them during the wait.
        const string RoomA = @"id: wa
title: Wait A
loop: 15
maxEchoes: 0
narrator: Narrator_WA
---
########
#......#
#....X.#
#....X.#
#......#
#P...^^#
########
---
legend:
# wall
P spawn
X exit
^ hazard visual=spikes lethal=true
";

        const string RoomB = @"id: wb
title: Wait B
loop: 15
maxEchoes: 0
narrator: Narrator_WB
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

        const string CompletedLine = "You left. I will remember the way you left, and so will the door.";
        const string IntroB = "Room B.";

        const string Narrator = "[Narrator_WA]\nsay: Room A.\non room-completed: " + CompletedLine
            + "\n[Narrator_WB]\nsay: " + IntroB + "\n";

        // A two-line exit reaction: the next room must wait for the second line too.
        const string ExitFirst = "Out through there. Noted.";
        const string ExitSecond = "And this second line still has to be read before you go on.";
        const string TwoLineNarrator = "[Narrator_WA]\nsay: Room A.\non exit-X: " + ExitFirst + "\non exit-X: " + ExitSecond
            + "\n[Narrator_WB]\nsay: " + IntroB + "\n";

        GameObject go;
        GameManager game;
        SaveData save;
        Keyboard keyboard;

        public override void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null)
            {
                go.SetActive(false);
                Object.Destroy(go);
            }
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                es.gameObject.SetActive(false);
                Object.Destroy(es.gameObject);
            }
            save?.Clear();
            save?.Exits.ClearAll(); // exits found survive Clear by design
            base.TearDown();
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        IEnumerator StartAndComplete(string narrator = Narrator, string firstLine = CompletedLine)
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new List<RoomSource> { new RoomSource("wa", RoomA), new RoomSource("wb", RoomB) }, save, false);
            go.SetActive(true);
            game.ConfigureNarrator(narrator);
            yield return null; // Start
            Assert.AreEqual(2, game.RoomCount, "both test rooms parsed");
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");

            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            game.Player.ResetTo(exit.transform.position); // mid-air, over the spikes
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the room to be completed");
            Assert.AreEqual(firstLine, game.Narrator.Queue.Current.Text);
        }

        [UnityTest]
        public IEnumerator TwoLineExitReaction_TheNextRoomWaitsForTheSecondLine()
        {
            yield return StartAndComplete(TwoLineNarrator, ExitFirst);
            bool secondTyped = false;
            float completedAt = Time.time;
            while (game.RoomIndex == 0)
            {
                var q = game.Narrator.Queue;
                if (q.Current != null && q.Current.Text == ExitSecond && q.VisibleChars == ExitSecond.Length) secondTyped = true;
                Assert.Less(Time.time - completedAt, LineReadWait.MaxSeconds + 1f, "the cap still holds");
                yield return null;
            }
            Assert.IsTrue(secondTyped, "the second exit line was fully typed before the next room loaded");
            Assert.Greater(Time.time - completedAt,
                (ExitFirst.Length + ExitSecond.Length) / NarratorQueue.DefaultCharsPerSecond, "both lines were typed out");
        }

        [UnityTest]
        public IEnumerator CompletedMidAirOverAHazard_ThePlayerIsFrozen_AndDoesNotDie()
        {
            yield return StartAndComplete();
            int deaths = 0;
            game.Player.Died += () => deaths++;
            Vector2 at = game.Player.Position;
            Assert.IsTrue(game.Player.IsFrozen);

            while (game.RoomIndex == 0)
            {
                Assert.IsFalse(game.Player.IsDead, "no death during the wait");
                Assert.AreEqual(at.y, game.Player.Position.y, 1e-4f, "held where it touched the exit");
                Assert.IsFalse(game.Player.InputEnabled, "input off");
                Assert.IsTrue(game.Bridge.InputBlocked, "loop input off");
                yield return null;
            }
            Assert.AreEqual(0, deaths);
            Assert.IsFalse(game.Player.IsFrozen, "the next room's loop releases the player");
            Assert.IsTrue(game.Player.GetComponent<Rigidbody2D>().simulated);
            Assert.IsTrue(game.Loop.IsRunning);
        }

        [UnityTest]
        public IEnumerator TheSave_PointsAtTheNextRoom_AsSoonAsTheRoomIsCompleted()
        {
            yield return StartAndComplete();
            Assert.AreEqual(0, game.RoomIndex, "still waiting in the completed room");
            Assert.AreEqual("wb", save.CurrentRoomId, "CONTINUE after closing the game now resumes the next room");
        }

        [UnityTest]
        public IEnumerator Esc_DuringTheWait_DoesNotPause()
        {
            yield return StartAndComplete();
            Press(keyboard.escapeKey);
            yield return null;
            yield return null;
            Release(keyboard.escapeKey);
            yield return null;
            Assert.IsTrue(game.IsWaitingForCompletedLine, "the test ran during the wait");
            Assert.IsFalse(game.IsPaused);
            Assert.IsFalse(game.PauseScreen.IsShown);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator DevJump_DuringTheWait_CancelsIt_WithoutCarryingTheLine()
        {
            yield return StartAndComplete();
            var line = game.Narrator.Queue.Current;
            Assert.IsTrue(game.DevJump.Jump(1));
            Assert.AreEqual(1, game.RoomIndex);
            Assert.IsFalse(game.IsWaitingForCompletedLine);
            Assert.AreNotSame(line, game.Narrator.Queue.Current, "the completed line does not carry into a jumped-to room");
            yield return WaitUntil(() => game.Narrator.Queue.Current != null && game.Narrator.Queue.Current.Text == IntroB, "B's intro");
            yield return null;
            Assert.AreEqual(1, game.RoomIndex, "no second switch from the cancelled wait");
            Assert.IsTrue(game.Loop.IsRunning);
        }

        [UnityTest]
        public IEnumerator Restart_DuringTheWait_ReloadsTheRoomFresh()
        {
            yield return StartAndComplete();
            game.RestartRoom();
            Assert.AreEqual(0, game.RoomIndex);
            Assert.IsFalse(game.IsWaitingForCompletedLine);
            Assert.IsTrue(game.Narrator.Queue.Current == null || game.Narrator.Queue.Current.Text != CompletedLine);
            Assert.IsTrue(game.Loop.IsRunning);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0, game.RoomIndex, "the cancelled wait does not switch rooms later");
        }
    }
}
