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
    // The narrator and the lie bookkeeping through the real Game setup (GameManager), with real physics.
    public class NarratorRunTests
    {
        const string SaveKey = "echoes.tests.narratorRun";
        const float TimeoutSeconds = 30f;

        const string FakeExitRoom = @"id: nt
title: Narrator Fake Exit
loop: 15
maxEchoes: 2
narrator: Narrator_NT
---
############
#..........#
#..........#
#.P....E..X#
############
---
legend:
# wall
P spawn
X exit
E fake-exit
";

        const string FakeExitScript = @"
[Narrator_NT]
say: There is the exit.
claim false fake-exit: That is the exit.
on fake-exit-player: You left.
on fake-exit-echo: Your echo left.
";

        GameObject go;
        GameManager game;
        SaveData save;

        static RoomSource FileSource(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        IEnumerator StartGame(List<RoomSource> sources, string narratorText = null)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            if (narratorText != null) game.ConfigureNarrator(narratorText);
            yield return null; // Start
            Assert.AreEqual(sources.Count, game.RoomCount);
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
        public IEnumerator Room1_4_UsesTheGameData_ShowsTheBox_AndTellsItsLie()
        {
            yield return StartGame(new List<RoomSource> { FileSource("1-4") });
            Assert.IsNotNull(game.Narrator.Room, "1-4 has a script in Resources/EchoesNarrator.txt");
            Assert.AreEqual(1, game.Ledger.ToldCount);
            yield return WaitUntil(() => game.Narrator.Box.IsVisible && game.Narrator.Box.LineText.Length > 0, "the first line to type");
        }

        [UnityTest]
        public IEnumerator EchoOnThePlate_CatchesThe1_4Lie_AndTheEndScreenCountsIt()
        {
            yield return StartGame(new List<RoomSource> { FileSource("1-4") });
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");

            // Stand on plate a (the door's plate), end the loop there: echo 1 replays it and door A opens with
            // only that plate held.
            game.Player.ResetTo(Plate1_4(linked: true).transform.position);
            yield return PlayMinLoop();
            Assert.AreEqual(0, game.Ledger.CaughtCount, "the player alone on a does not catch it (an echo must)");
            game.Bridge.RequestEndLoop();
            yield return WaitUntil(() => game.Ledger.CaughtCount == 1, "echo 1 to stand on plate a");
            Assert.AreEqual(2, game.Loop.LoopNumber);
            Assert.IsTrue(game.CurrentRoom.Doors[0].IsOpen, "the door really opened");
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.LieCaught), "\"Hm. It opened.\"");
            Assert.AreEqual(1, LieLedger.Deserialize(save.Lies).CaughtCount, "saved for CONTINUE");

            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            game.Player.ResetTo(exit.transform.position);
            yield return WaitUntil(() => game.IsEndOfDemo, "the end-of-demo screen");
            StringAssert.StartsWith("You caught 1 of 1 lie.", game.EndScreen.NoteText);
            StringAssert.StartsWith("EXITS FOUND 1/", game.ExitsSummary, "the exit just used");
            StringAssert.EndsWith(game.ExitsSummary, game.EndScreen.NoteText, "the end of the demo shows EXITS FOUND too");
            Assert.AreEqual(game.EndSummary, game.EndScreen.NoteText);
            Assert.IsTrue(game.EndScreen.NoteVisible);
        }

        // 1-4's plates: a is linked to door A, b is the decoy (left of the spawn).
        PressurePlate Plate1_4(bool linked)
        {
            var plates = game.CurrentRoom.Plates;
            Assert.AreEqual(2, plates.Count);
            bool firstIsA = plates[0].transform.position.x > plates[1].transform.position.x;
            return linked == firstIsA ? plates[0] : plates[1];
        }

        [UnityTest]
        public IEnumerator EchoOnlyOnTheDecoyPlate_DoesNotCatchThe1_4Lie_AndSaysNothing()
        {
            yield return StartGame(new List<RoomSource> { FileSource("1-4") });
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");

            var decoy = Plate1_4(linked: false);
            game.Player.ResetTo(decoy.transform.position);
            yield return PlayMinLoop();
            game.Bridge.RequestEndLoop();
            yield return WaitUntil(() => game.Loop.LoopNumber == 2, "loop 2");
            yield return WaitUntil(() => decoy.IsActive && game.Loop.Controller.Step > game.Loop.Controller.MinLoopSteps + 25,
                "echo 1 to stand on plate b for a while");

            Assert.IsFalse(game.CurrentRoom.Doors[0].IsOpen, "b opens nothing");
            Assert.AreEqual(0, game.Ledger.CaughtCount);
            Assert.IsFalse(game.Narrator.Room.HasFired(NarratorEvent.LieCaught), "no \"Hm. It opened.\"");
        }

        [UnityTest]
        public IEnumerator FakeExit_PlayerLoopEnds_ItsEchoVanishes_AndCatchesTheLie()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("nt", FakeExitRoom) }, FakeExitScript);
            yield return PlayMinLoop();

            Exit fake = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (e.IsFake) fake = e;
            game.Player.ResetTo(fake.transform.position);
            yield return WaitUntil(() => game.Loop.LoopNumber == 2, "the loop to end");
            Assert.AreEqual(0, game.RoomIndex, "the room is not completed");
            Assert.IsFalse(game.IsEndOfDemo);
            Assert.AreEqual(1, game.Loop.EchoesUsed);
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.FakeExitPlayer));
            Assert.IsFalse(game.Narrator.Room.HasFired(NarratorEvent.FirstDeath), "vanishing is not a death");
            Assert.AreEqual(0, game.Ledger.CaughtCount, "the player entering does not catch it");

            yield return WaitUntil(() => game.Ledger.CaughtCount == 1, "echo 1 to replay into the fake exit");
            Assert.IsTrue(game.Loop.EchoSpawner.GetActive(0).IsDead, "the echo vanished");
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.FakeExitEcho));
        }

        [UnityTest]
        public IEnumerator RoomWithoutNarratorData_StillPlays()
        {
            yield return StartGame(new List<RoomSource> { FileSource("1-2") }, "");
            Assert.IsNull(game.Narrator.Room);
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(game.Narrator.Box.IsVisible);
            Assert.IsTrue(game.Loop.IsRunning);
        }
    }
}
