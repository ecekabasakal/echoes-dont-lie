using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Every room transition in the play order (Data/RoomOrder.txt), through the real Game setup and the game's
    // narrator data: the next room, and its loop timer, starts only after the room-completed line has finished
    // typing plus LineReadWait.BeatSeconds (decision 2026-12-29), and the next room's intro still plays.
    public class RoomTransitionRunTests
    {
        const string SaveKey = "echoes.tests.transitions";
        const float TimeScale = 2f;
        const float TimeoutSeconds = 30f; // real time

        GameObject go;
        GameManager game;
        SaveData save;

        static List<string> RoomOrderIds() =>
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));

        // "a>b" for every pair of neighbours in the play order.
        static IEnumerable<string> Transitions()
        {
            var ids = RoomOrderIds();
            for (int i = 0; i + 1 < ids.Count; i++) yield return ids[i] + ">" + ids[i + 1];
        }

        static RoomSource Source(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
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
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        [Test]
        public void EveryRoomButTheLast_HasATransition()
        {
            var ids = RoomOrderIds();
            Assert.Greater(ids.Count, 1);
            Assert.AreEqual(ids.Count - 1, new List<string>(Transitions()).Count);
        }

        [UnityTest]
        public IEnumerator NextRoomAndItsTimer_StartOnlyAfterTheCompletedLineIsRead(
            [ValueSource(nameof(Transitions))] string transition)
        {
            var pair = transition.Split('>');
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new List<RoomSource> { Source(pair[0]), Source(pair[1]) }, save, false);
            go.SetActive(true);
            yield return null; // Start (the game's narrator data)
            Assert.AreEqual(2, game.RoomCount, "both rooms parsed");
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");

            Assert.IsNotNull(game.Narrator.Room, $"{pair[0]} has a narrator script");
            var completedLines = game.Narrator.Room.Script.Reactive(NarratorEvent.RoomCompleted);
            Assert.Greater(completedLines.Count, 0, $"{pair[0]} has a room-completed line");

            Time.timeScale = TimeScale;
            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            Assert.IsNotNull(exit, "a real exit");
            // That exit's own `on exit-<symbol>` lines replace room-completed when the room has them.
            var exitLines = game.Narrator.Room.Script.ExitReactive(exit.Symbol);
            var expectedLine = exitLines.Count > 0 ? exitLines[0] : completedLines[0];
            game.Player.ResetTo(exit.transform.position);
            yield return WaitUntil(() => !game.Loop.IsRunning, "the room to be completed");

            var line = game.Narrator.Queue.Current;
            Assert.AreSame(expectedLine, line, "the exit's line (or the room-completed line) is on screen");
            Assert.IsTrue(game.IsWaitingForCompletedLine);

            float typedAt = -1f;
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (game.RoomIndex == 0)
            {
                Assert.IsFalse(game.Loop.IsRunning, "no loop timer runs while the line is read");
                Assert.IsFalse(game.Player.InputEnabled, "no player input while the line is read");
                Assert.IsTrue(game.Bridge.InputBlocked, "no loop input (R, C) while the line is read");
                Assert.IsTrue(game.Player.IsFrozen, "the player is held still");
                if (typedAt < 0f && game.Narrator.Queue.VisibleChars == line.Text.Length) typedAt = Time.time;
                Assert.Less(Time.realtimeSinceStartup, deadline, "timed out waiting for the next room");
                yield return null;
            }

            // The next room has just loaded (this frame).
            Assert.AreEqual(pair[1], game.CurrentDefinition.Id);
            Assert.GreaterOrEqual(typedAt, 0f, "the line finished typing before the next room loaded");
            Assert.GreaterOrEqual(Time.time - typedAt, LineReadWait.BeatSeconds - 0.1f, "and stayed a beat");
            Assert.AreSame(line, game.Narrator.Queue.Current, "it holds on into the next room, not cut");
            Assert.IsFalse(game.IsWaitingForCompletedLine);

            if (game.CurrentDefinition.IsFinalRoom)
            {
                Assert.IsNotNull(game.Final, "3-4 runs as the final room");
                Assert.IsFalse(game.Player.IsFrozen, "3-4 releases the player (it must be able to move)");
                yield break;
            }
            Assert.IsTrue(game.Loop.IsRunning, "the next room's timer starts now");
            Assert.AreEqual(1, game.Loop.LoopNumber);
            var next = game.Narrator.Room;
            Assert.IsNotNull(next, $"{pair[1]} has a narrator script");
            Assert.GreaterOrEqual(game.Narrator.Queue.PendingCount, next.Script.Lines.Count, "the next room's intro is queued after it");
            if (next.Script.Lines.Count > 0)
                yield return WaitUntil(() => game.Narrator.Queue.Current == next.Script.Lines[0], "the next room's intro");
        }
    }
}
