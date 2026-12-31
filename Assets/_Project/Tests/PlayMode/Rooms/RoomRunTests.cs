using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Smoke tests through the real Game setup (GameManager builds loop, player, HUD and menus) for the rooms
    // in the play order. Any exception or error log fails the test (Unity Test Framework default).
    // Time runs 10x faster so a 15 s loop takes about 1.5 s.
    public class RoomRunTests
    {
        const string SaveKey = "echoes.tests.roomRun";
        const float TimeScale = 10f;
        const float TimeoutSeconds = 30f; // real time: batchmode frames are uncapped, so a frame count isn't a time

        GameObject go;
        GameManager game;
        SaveData save;

        // Every room in the play order (Data/RoomOrder.txt), so a new room is never skipped.
        static IEnumerable<string> RoomOrderIds() =>
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));

        static RoomSource Source(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        IEnumerator StartGame(params string[] ids)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            var sources = new List<RoomSource>();
            foreach (var id in ids) sources.Add(Source(id));

            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            yield return null; // Start
            Assert.AreEqual(ids.Length, game.RoomCount, "every room parsed");
            game.LoadRoom(0);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            var eventSystem = GameObject.Find("EventSystem"); // created by the UI (UIFactory.EnsureEventSystem)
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

        // A loop shorter than LoopController.MinLoopSteps (0.5 s) makes no echo, so play at least that long.
        IEnumerator PlayMinLoop()
        {
            yield return WaitUntil(() => !game.Bridge.InputBlocked
                && game.Loop.Controller.Step >= game.Loop.Controller.MinLoopSteps, "the minimum loop length");
        }

        [UnityTest]
        public IEnumerator FullLoopWithNoInput_ResetsAndCreatesAnEcho(
            [ValueSource(nameof(RoomOrderIds))] string id)
        {
            yield return StartGame(id);
            var def = game.CurrentDefinition;
            if (def.IsFinalRoom)
            {
                // 3-4 has no loop (Ending.FinalRoom runs it; FinalRoomRunTests).
                Assert.IsNotNull(game.Final);
                Assert.IsFalse(game.Loop.IsRunning);
                Assert.AreEqual(id, save.CurrentRoomId, "progress saved");
                yield break;
            }
            Vector2 spawn = LevelLoader.SpawnPosition(def);
            Assert.AreEqual(1, game.Loop.LoopNumber);
            Assert.AreEqual(def.MaxEchoes > 0, game.Hud.EchoesVisible, "echo counter hidden only when the room allows none");
            Assert.AreEqual(def.Hints.Count > 0, game.Hud.HintVisible);
            if (def.Hints.Count > 0)
            {
                // HintLayout maps tiles to the HUD frame assuming the camera is centred on the room.
                Assert.AreEqual(game.Hud.HintPlacement.Rect.position, game.Hud.HintRect.anchoredPosition, "hint where HintLayout put it");
                var cam = game.GameCamera;
                if (cam != null)
                    Assert.AreEqual(Echoes.UI.RoomFraming.CameraCenter(def), (Vector2)cam.transform.position, "camera framed as RoomFraming says");
            }

            Time.timeScale = TimeScale;
            yield return WaitUntil(() => game.Loop.LoopNumber >= 2, "the loop to time out");
            Time.timeScale = 1f;

            int expectedEchoes = def.MaxEchoes > 0 ? 1 : 0;
            Assert.AreEqual(expectedEchoes, game.Loop.EchoesUsed);
            Assert.AreEqual(expectedEchoes, game.Loop.EchoSpawner.ActiveCount);
            Assert.IsFalse(game.Player.IsDead);
            Assert.AreEqual(spawn.x, game.Player.Position.x, 0.1f, "player back at the spawn");
            Assert.AreEqual(spawn.y, game.Player.Position.y, 0.1f, "player back at the spawn");
            Assert.AreEqual(id, save.CurrentRoomId, "progress saved");
        }

        [Test]
        public void RoomOrder_IsNotEmpty() =>
            Assert.Greater(new List<string>(RoomOrderIds()).Count, 0, "no rooms in Data/RoomOrder.txt: the room smoke test ran nothing");

        // The camera is placed as RoomFraming says (HintLayout relies on it), and the hint hides while paused
        // (the PAUSED heading would draw over it) and comes back on resume.
        [UnityTest]
        public IEnumerator Hint_FollowsTheCamera_AndHidesWhilePaused()
        {
            var camGo = new GameObject("TestCamera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>().orthographic = true;
            try
            {
                yield return StartGame("1-2");
                var def = game.CurrentDefinition;
                Assert.AreEqual(Echoes.UI.RoomFraming.CameraCenter(def), (Vector2)game.GameCamera.transform.position);
                Assert.IsTrue(game.Hud.HintVisible);

                var setPaused = typeof(GameManager).GetMethod("SetPaused", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                setPaused.Invoke(game, new object[] { true });
                Assert.IsTrue(game.IsPaused);
                Assert.IsFalse(game.Hud.HintVisible, "hint hidden under the pause screen");
                game.Resume();
                Assert.IsTrue(game.Hud.HintVisible, "hint back after resume");
                yield return null;
            }
            finally
            {
                Object.Destroy(camGo);
            }
        }

        [UnityTest]
        public IEnumerator EndLoopKey_EndsTheLoopAndRecordsAnEcho()
        {
            yield return StartGame("1-2");
            yield return PlayMinLoop(); // input comes back a few frames after loading

            game.Bridge.RequestEndLoop();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(2, game.Loop.LoopNumber);
            Assert.AreEqual(1, game.Loop.EchoesUsed);
        }

        [UnityTest]
        public IEnumerator PlayerDeath_EndsTheLoop_AndThePlayerRespawns()
        {
            yield return StartGame("1-2");
            yield return PlayMinLoop();

            game.Player.Kill();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(2, game.Loop.LoopNumber);
            Assert.AreEqual(1, game.Loop.EchoesUsed);
            Assert.IsFalse(game.Player.IsDead);
        }

        [UnityTest]
        public IEnumerator ClearEchoes_AndRestartRoom_GoBackToLoopOne()
        {
            yield return StartGame("1-2");
            yield return PlayMinLoop();
            game.Bridge.RequestEndLoop();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, game.Loop.EchoesUsed);

            game.Bridge.RequestClearEchoes();
            Assert.AreEqual(1, game.Loop.LoopNumber);
            Assert.AreEqual(0, game.Loop.EchoesUsed);

            yield return PlayMinLoop();
            game.Bridge.RequestEndLoop();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, game.Loop.EchoesUsed);

            game.RestartRoom();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, game.Loop.LoopNumber);
            Assert.AreEqual(0, game.Loop.EchoesUsed);
            Assert.AreEqual(0, game.RoomIndex);
        }

        [UnityTest]
        public IEnumerator ReachingTheExit_LoadsTheNextRoom_ThenEndOfDemo()
        {
            yield return StartGame("1-2", "1-4");

            yield return EnterExit();
            yield return WaitUntil(() => game.RoomIndex == 1, "room 1-4 to load");
            Assert.AreEqual("1-4", game.CurrentDefinition.Id);
            Assert.AreEqual(1, game.Loop.LoopNumber);
            Assert.AreEqual(0, game.Loop.EchoesUsed, "echoes don't carry over between rooms");
            Assert.AreEqual("1-4", save.CurrentRoomId);

            yield return EnterExit();
            yield return WaitUntil(() => game.IsEndOfDemo, "the end-of-demo screen");
            Assert.IsNull(game.CurrentRoom);
            Assert.IsFalse(game.Loop.IsRunning);
            Assert.AreEqual("1-4", save.CurrentRoomId, "the save keeps the last room after the demo ends");
        }

        [UnityTest]
        public IEnumerator DevRoomJump_LoadsTheNextAndPreviousRoom_InTheEditor()
        {
            yield return StartGame("1-2", "1-4");
            Assert.IsNotNull(game.DevJump, "the dev room jump exists in the editor");
            int told = game.Ledger.ToldCount;

            Assert.IsTrue(game.DevJump.Jump(1)); // PageDown
            Assert.AreEqual(1, game.RoomIndex);
            Assert.AreEqual("1-4", game.CurrentDefinition.Id);
            Assert.AreEqual(1, game.Loop.LoopNumber, "loaded fresh");
            int toldIn14 = game.Ledger.ToldCount;
            Assert.IsFalse(game.DevJump.Jump(1), "no room after the last one");

            Assert.IsTrue(game.DevJump.Jump(-1)); // PageUp
            Assert.AreEqual("1-2", game.CurrentDefinition.Id);
            Assert.IsTrue(game.DevJump.Jump(1));
            Assert.AreEqual(toldIn14, game.Ledger.ToldCount, "re-entering a room does not count its lies twice");
            Assert.GreaterOrEqual(toldIn14, told);
            yield return null;
        }

        IEnumerator EnterExit()
        {
            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            Assert.IsNotNull(exit);
            game.Player.ResetTo(exit.transform.position);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
        }
    }
}
