using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Audio;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Fast-forward (decision 2026-12-30) through the real Game setup and a test keyboard: hold F while standing
    // still = 3x; move or jump input ends it before that input is simulated; pause, R, a death, C, the
    // room-completed wait, a room change and leaving the scene all bring Time.timeScale back to 1 (or 0 for
    // pause); never in the final room; a 15 s loop takes about 5 s; echoes record and replay the same at 1x and
    // 3x. Keys are queued and reach the game at the next frame's input update, exactly as in the game, except in
    // the determinism test, which presses them between two fixed steps (Key) to act at exact loop steps.
    public class FastForwardRunTests : InputTestFixture
    {
        const string SaveKey = "echoes.tests.fastForward";
        const float TimeoutSeconds = 10f; // real time

        const string RoomA = @"id: fa
title: FF A
loop: 15
maxEchoes: 1
narrator: Narrator_FA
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

        const string RoomB = @"id: fb
title: FF B
loop: 15
maxEchoes: 1
narrator: Narrator_FB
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

        const string Narrator = "[Narrator_FA]\nsay: A.\non room-completed: Room A is done, and this line is read at normal speed.\n"
            + "[Narrator_FB]\nsay: B.\n";

        GameObject go;
        GameManager game;
        SaveData save;
        Keyboard keyboard;
        GameObject probeGo;

        FastForward FF => game.FastForward;

        public override void TearDown()
        {
            Time.timeScale = 1f;
            if (probeGo != null) Object.Destroy(probeGo);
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
            save?.Exits.ClearAll();
            base.TearDown();
        }

        static RoomSource FileSource(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        IEnumerator StartGame(List<RoomSource> sources, string narrator = Narrator)
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            if (narrator != null) game.ConfigureNarrator(narrator);
            yield return null; // Start
            game.LoadRoom(0);
            if (game.Final == null) yield return WaitUntil(() => !game.Bridge.InputBlocked && game.Player.IsGrounded, "input and the ground");
        }

        IEnumerator StartA() => StartGame(new List<RoomSource> { new RoomSource("fa", RoomA), new RoomSource("fb", RoomB) });

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        // Holds F (queued, as in the game) and waits until fast-forward is on.
        IEnumerator HoldF()
        {
            Press(keyboard.fKey);
            yield return WaitUntil(() => FF.IsActive, "fast-forward");
            Assert.AreEqual(FastForward.Speed, Time.timeScale);
            Assert.AreEqual(1f / BuildInfo.PhysicsHz, Time.fixedDeltaTime, 1e-7f, "fixed step unchanged");
        }

        // Stays off with F held for a while (latched or not allowed).
        IEnumerator AssertStaysOff(string what, float expectedScale = 1f)
        {
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.IsFalse(FF.IsActive, what);
                Assert.AreEqual(expectedScale, Time.timeScale, what);
            }
        }

        // Calls Sample after every fixed step's scripts (the echo has been moved for the step).
        [DefaultExecutionOrder(1000)]
        sealed class StepSampler : MonoBehaviour
        {
            public System.Action Sample;
            void FixedUpdate() => Sample?.Invoke();
        }

        // Counts fixed steps that simulated move or jump input while time ran fast.
        [DefaultExecutionOrder(1000)]
        sealed class FastInputProbe : MonoBehaviour
        {
            public GameManager Game;
            public int FastInputSteps;
            public int InputSteps;

            void FixedUpdate()
            {
                if (Game == null) return;
                bool input = Game.InputReader.MoveX != 0f || Game.Player.JumpedThisStep;
                if (!input) return;
                InputSteps++;
                if (Time.timeScale > 1f) FastInputSteps++;
            }
        }

        FastInputProbe Probe()
        {
            probeGo = new GameObject("FastInputProbe");
            var probe = probeGo.AddComponent<FastInputProbe>();
            probe.Game = game;
            return probe;
        }

        // ---------- on and off ----------

        [UnityTest]
        public IEnumerator HoldF_StandingStill_Runs3x_ReleasingF_Returns1x()
        {
            yield return StartA();
            Assert.AreEqual(1f, Time.timeScale);
            yield return HoldF();
            Assert.AreEqual(FastForward.SfxPitch, GameSfx.Current.Pitch, "sounds faster and higher");
            yield return Frames(10);
            Assert.IsTrue(FF.IsActive);

            Release(keyboard.fKey);
            yield return WaitUntil(() => !FF.IsActive, "F released");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, GameSfx.Current.Pitch);
        }

        [UnityTest]
        public IEnumerator Move_EndsIt_BeforeTheMoveIsSimulated_StandingStillAgainResumes()
        {
            yield return StartA();
            yield return HoldF();
            var probe = Probe();

            Press(keyboard.dKey);
            yield return WaitUntil(() => game.Player.Position.x > 3f, "the player to walk");
            Assert.IsFalse(FF.IsActive);
            Assert.AreEqual(1f, Time.timeScale);
            Release(keyboard.dKey);
            Assert.Greater(probe.InputSteps, 0);
            Assert.AreEqual(0, probe.FastInputSteps, "no step simulated the move at 3x");

            // F still held: standing still again brings it back (moving does not latch).
            yield return WaitUntil(() => FF.IsActive, "stopped with F held");
            Assert.AreEqual(FastForward.Speed, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator GamepadRightShoulder_HoldsItToo()
        {
            yield return StartA();
            var pad = InputSystem.AddDevice<Gamepad>();
            Press(pad.rightShoulder);
            yield return WaitUntil(() => FF.IsActive, "fast-forward on the right shoulder");
            Assert.AreEqual(FastForward.Speed, Time.timeScale);
            Release(pad.rightShoulder);
            yield return WaitUntil(() => !FF.IsActive, "the shoulder released");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator FocusLoss_EndsIt_AndFMustBePressedAgain()
        {
            yield return StartA();
            yield return HoldF();
            FF.SendMessage("OnApplicationFocus", false);
            Assert.IsFalse(FF.IsActive);
            // Focus loss also pauses the game (Ece, 2026-12-31: normal mode too), so time stands still.
            Assert.IsTrue(game.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            yield return AssertStaysOff("unfocused", 0f);
            FF.SendMessage("OnApplicationFocus", true);
            game.Resume();
            Assert.AreEqual(1f, Time.timeScale);
            yield return AssertStaysOff("focus back and resumed, F still held: latched");
            Release(keyboard.fKey);
            yield return Frames(2);
            yield return HoldF();
        }

        [UnityTest]
        public IEnumerator Jump_EndsIt_BeforeTheJumpIsSimulated()
        {
            yield return StartA();
            yield return HoldF();
            var probe = Probe();
            int jumps = 0;
            game.Player.Jumped += () => jumps++;

            Press(keyboard.spaceKey);
            yield return null;
            yield return null;
            Release(keyboard.spaceKey);
            yield return WaitUntil(() => jumps > 0, "the jump");
            Assert.AreEqual(0, probe.FastInputSteps, "the jump step ran at 1x");
            Assert.IsFalse(FF.IsActive, "airborne");
            Assert.AreEqual(1f, Time.timeScale);
            yield return WaitUntil(() => FF.IsActive, "landed with F held");
        }

        [UnityTest]
        public IEnumerator Pause_Wins_AndResumeComesBackAt1x_UntilFIsPressedAgain()
        {
            yield return StartA();
            yield return HoldF();
            Press(keyboard.escapeKey);
            yield return null;
            yield return null;
            Release(keyboard.escapeKey);
            Assert.IsTrue(game.IsPaused);
            yield return AssertStaysOff("paused", 0f);

            game.Resume();
            yield return AssertStaysOff("resumed with F still held: latched");
            Release(keyboard.fKey);
            yield return Frames(2);
            yield return HoldF();
        }

        [UnityTest]
        public IEnumerator R_EndsIt_AndTheNewLoopStaysAt1x_WhileFIsStillHeld()
        {
            yield return StartA();
            yield return HoldF();
            int loop = game.Loop.LoopNumber;
            Press(keyboard.rKey);
            yield return null;
            yield return null;
            Release(keyboard.rKey);
            yield return WaitUntil(() => game.Loop.LoopNumber == loop + 1, "R to end the loop");
            yield return WaitUntil(() => game.Player.IsGrounded, "the player at the spawn");
            yield return AssertStaysOff("new loop, F still held");
            Assert.IsTrue(FF.Latched);
        }

        [UnityTest]
        public IEnumerator Death_EndsIt()
        {
            yield return StartA();
            yield return HoldF();
            int loop = game.Loop.LoopNumber;
            game.Player.Kill();
            yield return null;
            Assert.IsFalse(FF.IsActive);
            Assert.AreEqual(1f, Time.timeScale);
            yield return WaitUntil(() => game.Loop.LoopNumber == loop + 1 && game.Player.IsGrounded, "the next loop");
            yield return AssertStaysOff("after a death, F still held");
        }

        [UnityTest]
        public IEnumerator ClearEchoes_EndsIt()
        {
            yield return StartA();
            yield return HoldF();
            game.Bridge.RequestClearEchoes(); // what holding C for 1 s does
            Assert.IsFalse(FF.IsActive);
            Assert.AreEqual(1f, Time.timeScale);
            yield return WaitUntil(() => game.Player.IsGrounded, "the player at the spawn");
            yield return AssertStaysOff("after C, F still held");
        }

        [UnityTest]
        public IEnumerator RoomCompleted_TheLineWaitAndTheNextRoom_RunAt1x()
        {
            yield return StartA();
            yield return HoldF();
            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            game.Player.ResetTo(exit.transform.position);
            yield return WaitUntil(() => game.IsWaitingForCompletedLine, "the room to be completed");
            Assert.AreEqual(1f, Time.timeScale);
            while (game.RoomIndex == 0)
            {
                Assert.IsFalse(FF.IsActive, "never during the line wait");
                Assert.AreEqual(1f, Time.timeScale);
                yield return null;
            }
            yield return WaitUntil(() => !game.Bridge.InputBlocked && game.Player.IsGrounded, "room B");
            yield return AssertStaysOff("room B, F still held since room A");
        }

        [UnityTest]
        public IEnumerator LoadingARoom_EndsIt()
        {
            yield return StartA();
            yield return HoldF();
            game.RestartRoom();
            Assert.IsFalse(FF.IsActive);
            Assert.AreEqual(1f, Time.timeScale);
            yield return WaitUntil(() => !game.Bridge.InputBlocked && game.Player.IsGrounded, "the restarted room");
            yield return AssertStaysOff("restarted room, F still held");
        }

        [UnityTest]
        public IEnumerator LeavingTheScene_Resets1x_AndThePitch()
        {
            yield return StartA();
            yield return HoldF();
            go.SetActive(false);
            Object.Destroy(go);
            go = null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, GameSfx.Current.Pitch);
        }

        [UnityTest]
        public IEnumerator FinalRoom_NeverFastForwards()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") }, null);
            Assert.IsNotNull(game.Final, "3-4 runs as the final room");
            Press(keyboard.fKey);
            float until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until)
            {
                Assert.IsFalse(FF.IsActive);
                Assert.AreEqual(1f, Time.timeScale);
                yield return null;
            }
        }

        // ---------- speed ----------

        [UnityTest]
        public IEnumerator A15SecondLoop_PassesInAbout5RealSeconds()
        {
            yield return StartA();
            var ctrl = game.Loop.Controller;
            yield return HoldF();
            int loop = game.Loop.LoopNumber;
            int fromStep = ctrl.Step;
            float start = Time.realtimeSinceStartup;
            yield return WaitUntil(() => game.Loop.LoopNumber == loop + 1, "the loop to time out");
            float real = Time.realtimeSinceStartup - start;
            float expected = (ctrl.StepsPerLoop - fromStep) / BuildInfo.PhysicsHz / FastForward.Speed;
            Assert.AreEqual(15f, ctrl.LoopSeconds);
            Assert.GreaterOrEqual(real, expected * 0.9f, "not faster than 3x");
            Assert.LessOrEqual(real, expected * 2f, "about 3x (generous: a slow machine drops frames)");
            Debug.Log($"[FastForward] {(ctrl.StepsPerLoop - fromStep) / BuildInfo.PhysicsHz:F2} game s in {real:F2} real s");

            // The timeout restarted the loop: F must be pressed again.
            yield return WaitUntil(() => game.Player.IsGrounded, "the player at the spawn");
            yield return AssertStaysOff("after the timeout, F still held");
            Assert.IsTrue(FF.Latched);
        }

        // ---------- narrator ----------

        // Decision 2026-12-30: lines type (and hold) at normal speed while time runs 3x.
        [UnityTest]
        public IEnumerator ALine_TypesAtNormalSpeed_WhileFastForwarding()
        {
            yield return StartA();
            var queue = game.Narrator.Queue;
            queue.ClearAll();
            var line = new Echoes.Narrator.NarratorLine(new string('a', 400)); // about 9 s of typing
            queue.Interrupt(line);
            yield return WaitUntil(() => queue.Current == line && queue.VisibleChars > 0, "the line to start");

            float plain = 0f;
            yield return TypingRate(queue, r => plain = r);
            yield return HoldF();
            float fast = 0f;
            yield return TypingRate(queue, r => fast = r);
            Assert.IsTrue(FF.IsActive, "still fast-forwarding");
            Assert.AreEqual(queue.CharsPerSecond, plain, queue.CharsPerSecond * 0.25f, "1x: chars per real second");
            Assert.AreEqual(plain, fast, queue.CharsPerSecond * 0.25f, "3x: the same real typing speed");
            Assert.IsTrue(queue.IsTyping, "the line was still typing throughout");
        }

        // Characters typed per real second over about one real second.
        static IEnumerator TypingRate(Echoes.Narrator.NarratorQueue queue, System.Action<float> result)
        {
            int chars0 = queue.VisibleChars;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1f) yield return null;
            result((queue.VisibleChars - chars0) / (Time.realtimeSinceStartup - t0));
        }

        // ---------- moving platforms ----------

        // Standing still on a moving platform (2-1's slides sideways, 2-3's lift goes down and up) with F held:
        // fast-forward stays on for a whole period.
        [UnityTest]
        public IEnumerator Riding2_1sPlatform_FastForwardNeverFlickersOff() => Ride("2-1", vertical: false);

        [UnityTest]
        public IEnumerator Riding2_3sLift_DownAndUp_FastForwardNeverFlickersOff() => Ride("2-3", vertical: true);

        IEnumerator Ride(string id, bool vertical)
        {
            yield return StartGame(new List<RoomSource> { FileSource(id) }, null);
            MovingPlatform platform = null;
            foreach (var p in game.CurrentRoom.Platforms)
                if (vertical ? p.Path.Offset.y != 0f : p.Path.Offset.x != 0f) platform = p;
            Assert.IsNotNull(platform, "the room's platform");
            var body = platform.GetComponent<Rigidbody2D>();
            game.Player.ResetTo(body.position + new Vector2(0f, (platform.Size.y + PlayerController.BodySize.y) * 0.5f + 0.02f));
            yield return HoldF();

            var ctrl = game.Loop.Controller;
            int loop = game.Loop.LoopNumber;
            int endStep = ctrl.Step + Mathf.CeilToInt(8f * BuildInfo.PhysicsHz) + 25; // a whole period (8 s)
            Vector2 min = body.position, max = body.position;
            int off = 0;
            while (ctrl.Step < endStep)
            {
                yield return null;
                Assert.AreEqual(loop, game.Loop.LoopNumber, "same loop");
                if (!FF.IsActive) off++;
                min = Vector2.Min(min, body.position);
                max = Vector2.Max(max, body.position);
            }
            Assert.AreEqual(0, off, "frames with fast-forward off");
            Assert.GreaterOrEqual(vertical ? max.y - min.y : max.x - min.x, 3.5f, "the platform went all the way and back");
            float feet = game.Player.Position.y - PlayerController.BodySize.y * 0.5f;
            Assert.AreEqual(body.position.y + platform.Size.y * 0.5f, feet, 0.1f, "still standing on it");
        }

        // ---------- determinism ----------

        // Same keys at the same loop steps, once at 1x and once with F held while standing: the recorded echo and its
        // replay in the next loop (watched at 3x in the second run) are identical.
        [UnityTest]
        public IEnumerator AnEcho_RecordsAndReplaysTheSame_WithAndWithoutFastForward()
        {
            var plain = new Run();
            var fast = new Run();
            yield return StartA();
            yield return RecordAndReplay(plain, false);
            yield return RecordAndReplay(fast, true);

            Assert.AreEqual(0, plain.FastSteps);
            Assert.Greater(fast.FastSteps, 50, "the second run really stood still at 3x");
            Assert.Greater(fast.FastReplaySteps, 50, "and watched the replay at 3x");
            Assert.AreEqual(plain.Frames.Count, fast.Frames.Count, "recorded frames");
            for (int i = 0; i < plain.Frames.Count; i++)
                Assert.AreEqual(plain.Frames[i], fast.Frames[i], $"recorded frame {i}");
            Assert.AreEqual(plain.Replay.Count, fast.Replay.Count, "replayed steps");
            for (int i = 0; i < plain.Replay.Count; i++)
                Assert.AreEqual(plain.Replay[i], fast.Replay[i], $"loop 2 sample {i} (step, echo x, y)");
            Assert.Greater(plain.Frames[plain.Frames.Count - 1].Position.x, plain.Frames[0].Position.x + 1f, "the echo walked");
        }

        sealed class Run
        {
            public readonly List<EchoFrame> Frames = new List<EchoFrame>();
            public readonly List<Vector3> Replay = new List<Vector3>(); // (loop step, echo x, echo y)
            public int FastSteps;
            public int FastReplaySteps;
        }

        const int MoveAtStep = 60, StopAtStep = 80, EndAtStep = 120, ReplaySteps = 200;

        void Key(ButtonControl key, bool down)
        {
            InputSystem.Update(); // see SolutionTestBase.Key
            if (down) Press(key);
            else Release(key);
            InputSystem.Update();
        }

        IEnumerator UntilStep(int step, Run run)
        {
            var ctrl = game.Loop.Controller;
            int guard = 0;
            while (ctrl.Step < step)
            {
                Assert.Less(++guard, 2000, "step wait");
                yield return new WaitForFixedUpdate();
                if (Time.timeScale > 1f) run.FastSteps++;
            }
        }

        IEnumerator RecordAndReplay(Run run, bool withF)
        {
            Time.timeScale = 0f; // no steps until the room is loaded and the keys are set
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");
            Time.timeScale = 1f;
            var ctrl = game.Loop.Controller;
            Assert.LessOrEqual(ctrl.Step, 1);
            if (withF) Key(keyboard.fKey, true);

            yield return UntilStep(MoveAtStep, run);
            Key(keyboard.dKey, true);
            yield return UntilStep(StopAtStep, run);
            Key(keyboard.dKey, false);
            yield return UntilStep(EndAtStep, run);
            if (withF) Key(keyboard.fKey, false);
            Key(keyboard.rKey, true);
            Key(keyboard.rKey, false);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(2, game.Loop.LoopNumber, "R ended loop 1");
            Assert.AreEqual(1, game.Loop.EchoesUsed);

            var rec = ctrl.Echoes[0];
            for (int i = 0; i < rec.Count; i++) run.Frames.Add(rec[i]);

            if (withF) Key(keyboard.fKey, true); // pressed again for loop 2
            var echoBody = game.Loop.EchoSpawner.GetActive(0).GetComponent<Rigidbody2D>();
            var sampler = new GameObject("ReplaySampler").AddComponent<StepSampler>();
            sampler.Sample = () =>
            {
                if (game.Loop.LoopNumber != 2 || ctrl.Step > ReplaySteps) return;
                run.Replay.Add(new Vector3(ctrl.Step, echoBody.position.x, echoBody.position.y));
                if (Time.timeScale > 1f) run.FastReplaySteps++;
            };
            yield return WaitUntil(() => ctrl.Step >= ReplaySteps, "the replay");
            Object.Destroy(sampler.gameObject);
            Assert.AreEqual(2, game.Loop.LoopNumber);
            if (withF) Key(keyboard.fKey, false);
            yield return null;
        }
    }
}
