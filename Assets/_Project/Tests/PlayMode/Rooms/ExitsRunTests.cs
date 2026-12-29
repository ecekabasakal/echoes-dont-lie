using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Two visible exits (decision 2026-12-29) through the real Game setup, with a test-only room that has two
    // real exits with their own symbols (X exit 1, O exit 2): the narrator speaks the exit's own line instead of
    // room-completed (or room-completed when the room has none for it), the exit used is saved as found, the
    // found exits survive finishing the game, and the end summary shows "EXITS FOUND x/y".
    public class ExitsRunTests
    {
        const string SaveKey = "echoes.tests.exitsRun";
        const float TimeoutSeconds = 30f; // real time

        const string TwoWays = @"id: tw
title: Two Ways
loop: 15
maxEchoes: 0
narrator: Narrator_TW
---
##########
#........#
#O......X#
#O..P...X#
##########
---
legend:
# wall
P spawn
X exit
O exit
";

        const string ExitOLine = "The other way. I saw that.";
        const string CompletedLine = "Done. The usual way.";

        static string NarratorData() =>
            File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Narrator/Resources/EchoesNarrator.txt"))
            + "\n[Narrator_TW]\nsay: Two ways.\non exit-O: " + ExitOLine + "\non room-completed: " + CompletedLine + "\n";

        GameObject go;
        GameManager game;
        SaveData save;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            var eventSystem = GameObject.Find("EventSystem");
            if (eventSystem != null) Object.Destroy(eventSystem);
            save?.Clear();
            save?.Exits.ClearAll();
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        // keepFound: a later run of the game (the exits found so far stay).
        IEnumerator StartGame(List<RoomSource> sources, bool keepFound = false)
        {
            if (go != null)
            {
                Object.Destroy(go);
                yield return null;
            }
            save = new SaveData(SaveKey);
            save.Clear();
            if (!keepFound) save.Exits.ClearAll();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            game.ConfigureNarrator(NarratorData());
            yield return null; // Start
            Assert.AreEqual(sources.Count, game.RoomCount, "every room parsed");
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");
        }

        static RoomSource FileSource(string id) =>
            new RoomSource("Levels/" + id + ".txt", File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt")));

        Exit ExitWithSymbol(char symbol)
        {
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake && e.Symbol == symbol) return e;
            Assert.Fail("no real exit " + symbol);
            return null;
        }

        [Test]
        public void TheTestRoom_HasTwoRealExits_WithTheirOwnSymbols()
        {
            var r = LevelParser.Parse(TwoWays, "tw");
            Assert.IsTrue(r.Success, r.ToString());
            CollectionAssert.AreEquivalent(new[] { "twX", "twO" }, ExitsFound.RealExitIds(new[] { r.Definition }));
        }

        [UnityTest]
        public IEnumerator ExitO_SpeaksItsOwnLine_InsteadOfRoomCompleted_AndIsFound()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("tw", TwoWays) });
            Assert.AreEqual("EXITS FOUND 0/2", game.ExitsSummary);
            var o = ExitWithSymbol('O');
            Assert.IsTrue(o.TellLit, "a real exit's light is on");
            game.Player.ResetTo(o.transform.position);
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the room to be completed");

            Assert.AreEqual(ExitOLine, game.Narrator.Queue.Current.Text, "exit O's line");
            Assert.IsTrue(save.Exits.IsFound("twO"));
            Assert.IsFalse(save.Exits.IsFound("twX"), "only the exit used");
            Assert.AreEqual("EXITS FOUND 1/2", game.ExitsSummary);

            // The wait for the room-completed line covers the exit line too.
            float typedAt = -1f;
            var line = game.Narrator.Queue.Current;
            while (!game.IsEndOfDemo)
            {
                Assert.IsFalse(game.Loop.IsRunning);
                if (typedAt < 0f && game.Narrator.Queue.VisibleChars == line.Text.Length) typedAt = Time.time;
                yield return null;
            }
            Assert.GreaterOrEqual(typedAt, 0f, "the exit line finished typing before the room switched");
        }

        [UnityTest]
        public IEnumerator ExitX_WithoutItsOwnLine_SpeaksRoomCompleted()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("tw", TwoWays) });
            game.Player.ResetTo(ExitWithSymbol('X').transform.position);
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the room to be completed");
            Assert.AreEqual(CompletedLine, game.Narrator.Queue.Current.Text);
            Assert.IsTrue(save.Exits.IsFound("twX"));
            Assert.IsFalse(save.Exits.IsFound("twO"));
        }

        // Found exits add up across runs, survive the finished game (its save is cleared), and the ending's summary
        // shows them next to the lie count (none told here: 3-4 counts no lie).
        [UnityTest]
        public IEnumerator FoundExits_SurviveFinishingTheGame_AndShowOnTheEndSummary()
        {
            var sources = new List<RoomSource> { new RoomSource("tw", TwoWays), FileSource("3-4") };
            yield return StartGame(sources);
            game.Player.ResetTo(ExitWithSymbol('O').transform.position);
            yield return WaitUntil(() => game.Final != null, "3-4 to load");

            var s = game.Final.Sequence; // short ending, as in FinalRoomRunTests
            s.FillSeconds = 1f;
            s.TextSeconds = 0.5f;
            s.CreditsSeconds = 0.5f;
            Time.timeScale = 4f;
            yield return WaitUntil(() => game.Final.View.Summary.IsShown, "the end summary");
            Assert.AreEqual("EXITS FOUND 1/2", game.Final.View.Summary.NoteText, "y: the real exits of every room but 3-4");
            Assert.IsFalse(save.HasSave, "the finished game clears the progress save");
            Assert.IsTrue(save.Exits.IsFound("twO"), "but not the exits found");

            // A new run: exit X this time. Both are now found.
            Time.timeScale = 1f;
            yield return StartGame(sources, keepFound: true);
            Assert.AreEqual("EXITS FOUND 1/2", game.ExitsSummary, "remembered from the last run");
            game.Player.ResetTo(ExitWithSymbol('X').transform.position);
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the room to be completed");
            Assert.AreEqual("EXITS FOUND 2/2", game.ExitsSummary);
        }
    }
}
