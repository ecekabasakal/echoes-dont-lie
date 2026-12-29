using System.Collections;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // QA (temporary) checks for rooms 3-1 and 3-2 through the real GameManager. Any error log fails a test.
    public class QaChapter3RoomTests
    {
        const string SaveKey = "echoes.tests.qaCh3";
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
            save?.Exits.ClearAll(); // exits found survive Clear by design
        }

        IEnumerator Start(string id)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new[] { new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path)) }, save, false);
            go.SetActive(true);
            yield return null;
            game.LoadRoom(0);
            yield return new WaitForFixedUpdate();
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return new WaitForFixedUpdate();
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        LoopController Ctrl => game.Loop.Controller;
        int StepAt(float seconds) => Mathf.RoundToInt(seconds * Ctrl.StepsPerSecond);

        // Records a loop standing on plate a (x 1) for `seconds`, then ends it (one echo).
        IEnumerator RecordHolderLoop(float seconds)
        {
            int loop = game.Loop.LoopNumber;
            game.Player.ResetTo(new Vector2(1.5f, 1.5f));
            yield return WaitUntil(() => !game.Bridge.InputBlocked && Ctrl.Step >= StepAt(seconds), "holder time");
            game.Bridge.RequestEndLoop();
            yield return WaitUntil(() => game.Loop.LoopNumber == loop + 1, "next loop");
        }

        Door Trapdoor()
        {
            foreach (var d in game.CurrentRoom.Doors)
                if (d.GetComponent<BoxCollider2D>().size.x > 3f) return d;
            Assert.Fail("no horizontal door in 3-2");
            return null;
        }

        // (a) 3-2 trapdoor T (x 10-15, y 5-6) opens with plate a; bodies fall through while it is open and
        // stand on it while closed.
        [UnityTest]
        public IEnumerator Room3_2_Trapdoor_OpensWithPlateA_FallThroughWhenOpen_StandWhenClosed()
        {
            yield return Start("3-2");
            var t = Trapdoor();
            Assert.AreEqual(new Vector2(6f, 1f), t.GetComponent<BoxCollider2D>().size, "trapdoor size");
            Assert.IsFalse(t.IsOpen, "closed at loop start");

            // Loop 1: record echo 1 holding a for 4 s (forged: it steps off at 2.5 s in the next loop).
            yield return RecordHolderLoop(4f);

            // Loop 2: echo 1 holds a until 2.5 s, so T is open: a player dropped on it falls through.
            yield return WaitUntil(() => t.IsOpen, "T open (echo 1 on a)");
            game.Player.ResetTo(new Vector2(12.5f, 7.5f));
            yield return WaitUntil(() => game.Player.Position.y < 2f && game.Player.IsGrounded, "player to fall through T to the lower floor");
            Assert.Less(Ctrl.Step, StepAt(2.5f), "fell before echo 1 stepped off");
            Assert.AreEqual(1.5f, game.Player.Position.y, 0.05f);

            // After 2.5 s echo 1 steps off a: T closes and holds the player.
            yield return WaitUntil(() => Ctrl.Step > StepAt(2.6f) && !t.IsOpen, "T to close after the forged step-off");
            game.Player.ResetTo(new Vector2(12.5f, 7.5f));
            for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(6.5f, game.Player.Position.y, 0.05f, "player stands on the closed trapdoor");
            Assert.IsTrue(game.Player.IsGrounded);

            // The player on a opens T again; leaving a closes it.
            game.Player.ResetTo(new Vector2(1.5f, 1.5f));
            yield return WaitUntil(() => t.IsOpen, "T to open with the player on a");
            game.Player.ResetTo(new Vector2(6.5f, 1.5f));
            yield return WaitUntil(() => !t.IsOpen, "T to close when a is released");
            Assert.AreEqual(2, game.Loop.LoopNumber, "no unexpected loop end");
        }

        // (b) 3-2: echo 1 is forged and steps off a at 2.5 s (SteppedOff); an honest echo on a afterwards
        // raises LeftPlateCovered.
        [UnityTest]
        public IEnumerator Room3_2_ForgedEcho_StepsOffAt2_5_AndAnotherEchoOnA_RaisesLeftPlateCovered()
        {
            yield return Start("3-2");
            var forged = game.CurrentRoom.ForgedEchoes;
            Assert.IsNotNull(forged, "3-2 has a ForgedEchoModifier");
            int steppedOff = 0, covered = 0, steppedOffStep = -1, coveredStep = -1, coveredLoop = -1;
            Echo steppedEcho = null, coverer = null;
            PressurePlate steppedPlate = null;
            forged.SteppedOff += (e, p) => { steppedOff++; steppedOffStep = Ctrl.Step; steppedEcho = e; steppedPlate = p; };
            forged.LeftPlateCovered += (f, p, other) => { covered++; coveredStep = Ctrl.Step; coveredLoop = game.Loop.LoopNumber; coverer = other; };

            Time.timeScale = 4f;
            yield return RecordHolderLoop(4f);           // echo 1 (forged)
            yield return RecordHolderLoop(4f);           // echo 2 (honest), loop 2: echo 1 steps off
            Assert.AreEqual(1, steppedOff, "SteppedOff in loop 2");
            Assert.AreEqual(game.Loop.EchoSpawner.GetActive(0), steppedEcho, "the forged echo is echo 1");
            Assert.IsNotNull(steppedPlate, "it was on plate a");
            Assert.AreEqual(0, covered, "no other echo on a in loop 2 (only the player)");

            // Loop 3: echo 1 steps off again; echo 2 is on a, so the lie is caught.
            game.Player.ResetTo(new Vector2(6.5f, 1.5f));
            yield return WaitUntil(() => Ctrl.Step > StepAt(3f), "3 s into loop 3");
            Time.timeScale = 1f;
            Debug.Log($"[QA] SteppedOff count {steppedOff} (last at step {steppedOffStep}), LeftPlateCovered count {covered} at step {coveredStep} loop {coveredLoop}, caught {game.Ledger.CaughtCount}/{game.Ledger.ToldCount}");
            Assert.AreEqual(2, steppedOff, "SteppedOff once per loop");
            Assert.AreEqual(StepAt(2.5f), steppedOffStep, "steps off at 2.5 s");
            Assert.AreEqual(1, covered, "LeftPlateCovered once");
            Assert.AreEqual(3, coveredLoop);
            Assert.AreEqual(game.Loop.EchoSpawner.GetActive(1), coverer, "echo 2 covered the plate");
            // The forged echo walks 2 tiles; it leaves the plate a few steps after the step-off starts (0.2 s seen).
            Assert.That(coveredStep, Is.InRange(StepAt(2.5f) + 1, StepAt(3f)), "soon after the forged echo is off a");
        }

        // (c) 3-1: a player jumping into CLOSE GAME (x 19-22, bottom y 3) from below ends the loop as a death;
        // the application never quits.
        [UnityTest]
        public IEnumerator Room3_1_PlayerJumpingIntoCloseGameFromBelow_EndsTheLoop_NoQuit()
        {
            bool quitRequested = false;
            System.Func<bool> veto = () => { quitRequested = true; return false; };
            Application.wantsToQuit += veto;
            try
            {
                yield return Start("3-1");
                Assert.AreEqual(1, game.CurrentRoom.CloseButtons.Count);
                var button = game.CurrentRoom.CloseButtons[0];
                int touches = 0;
                button.PlayerTouched += () => touches++;
                LoopEndReason? reason = null;
                Ctrl.LoopEnded += (r, created) => reason = r;

                yield return WaitUntil(() => !game.Bridge.InputBlocked && Ctrl.Step >= Ctrl.MinLoopSteps + 5, "min loop");
                // Under CLOSE GAME on the floor, then a jump-strength upward velocity (body only, no input).
                game.Player.ResetTo(new Vector2(21f, 1.5f));
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(game.Player.IsGrounded);
                game.Player.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(0f, 10f);
                yield return WaitUntil(() => game.Loop.LoopNumber == 2, "the loop to end after touching CLOSE GAME");

                Assert.AreEqual(1, touches, "PlayerTouched once");
                Assert.AreEqual(LoopEndReason.Death, reason);
                Assert.AreEqual(1, game.Loop.EchoesUsed, "the loop became an echo");
                Assert.IsFalse(quitRequested, "Application.Quit was requested");
                Assert.IsNotNull(game.CurrentRoom, "still in the room");
            }
            finally
            {
                Application.wantsToQuit -= veto;
            }
        }
    }
}
