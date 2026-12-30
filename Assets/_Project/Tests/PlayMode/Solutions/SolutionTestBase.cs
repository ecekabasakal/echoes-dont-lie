using System;
using System.Collections;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Object = UnityEngine.Object;

namespace Echoes.Tests
{
    // Plays rooms through the real Game setup (GameManager) with real input: a test keyboard from the Input
    // System test framework (InputTestFixture), so PlayerInputReader's actions run exactly as in the game
    // (A/D move, Space jump, R end loop). In a [UnityTest] the fixture only queues key events (they would be
    // processed at the next frame's input update, after a frame-rate-dependent number of fixed steps), so
    // every key change is followed by InputSystem.Update(): it takes effect between two fixed steps and the
    // next FixedUpdate sees it.
    //
    // Everything waits in fixed steps (WaitForFixedUpdate) and steers closed-loop on the player's position
    // ("hold right until x >= 18.5, then jump"), so the runs are deterministic and don't depend on frame
    // rate or time scale. Waits are bounded in game seconds; a test fails with the player's position.
    public abstract class SolutionTestBase : InputTestFixture
    {
        const string SaveKey = "echoes.tests.solutions";
        protected const float Hz = BuildInfo.PhysicsHz;
        protected const float TimeScale = 4f;

        // Every loop hands control to the test at this loop step (StartRoom, EndLoopWithR), so the player's route in
        // a later loop starts at the same step as the route its echoes recorded. Input comes on at step 0 after a room
        // loads (StartRoom stops time until then) but at step 1 after R; without this the player led its echoes by a
        // few steps and could land on a rising echo head (3-1 flake, 2026-12-28).
        protected const int LoopStartStep = 5;

        // Ground deceleration 90 from run speed 6: a released run slides 36 / 180 = 0.2 tiles.
        const float StopLead = 0.2f;
        const float FeetTolerance = 0.1f;

        protected GameObject go;
        protected GameManager game;
        protected LevelDefinition def;
        protected SaveData save;
        Keyboard keyboard;
        int held;
        bool jumpDown;

        protected bool completed;
        int completedRoomIndex;
        bool freezeOnComplete; // challenge run: time stops when a room is completed, until the next one is ready
        protected int completedLoop;
        protected int completedStep;
        protected int completedEchoes;

        // The loop the test expects to be in; a loop that ends without the test asking for it (death,
        // timeout) fails the wait. 0 = don't check (final room: no loop).
        protected int expectedLoop;
        protected bool failOnDeath = true;

        protected PlayerController P => game.Player;
        protected LoopController Ctrl => game.Loop.Controller;
        protected int LoopNumber => game.Loop.LoopNumber;
        protected float X => P.Position.x;
        protected float Feet => P.Position.y - PlayerController.BodySize.y * 0.5f;
        protected Echo EchoAt(int index) => game.Loop.EchoSpawner.GetActive(index);

        public override void TearDown()
        {
            Time.timeScale = 1f;
            // Disable first: the input actions are disabled while the test input system is still active.
            if (go != null)
            {
                go.SetActive(false);
                Object.Destroy(go);
            }
            var eventSystem = GameObject.Find("EventSystem"); // created by the UI (UIFactory.EnsureEventSystem)
            if (eventSystem != null)
            {
                eventSystem.SetActive(false);
                Object.Destroy(eventSystem);
            }
            save?.ResetAll(); // also the exits found and the challenge record
            base.TearDown();
        }

        // Loads one room (the game's narrator data) and waits until the player's input is on.
        protected IEnumerator StartRoom(string id)
        {
            yield return CreateGame(new[] { id });
            Assert.AreEqual(1, game.RoomCount, $"room {id} parsed");
            // No physics steps until the player's input is on: GameManager enables input a fixed number of frames
            // after the load, and a slow (cold) first frame could run many fixed steps before that (up to the
            // maximum allowed timestep), so control came back after LoopStartStep. Time stands still meanwhile
            // (frames still run), so control always comes back at loop step 0.
            Time.timeScale = 0f;
            game.LoadRoom(0);
            yield return EnterLoadedRoom();
        }

        // A challenge run (GameManager.StartChallengeRun) through these rooms, in this order; waits in the first
        // room like StartRoom. NextRoom moves on after each completed room.
        protected IEnumerator StartChallengeRun(string[] ids)
        {
            yield return CreateGame(ids);
            Assert.AreEqual(ids.Length, game.RoomCount, "every room parsed");
            Time.timeScale = 0f;
            freezeOnComplete = true;
            game.StartChallengeRun();
            Assert.IsTrue(game.IsChallenge);
            yield return EnterLoadedRoom();
        }

        // After a completed room in a challenge run (no wait for lines): time stands still until the next room has
        // loaded and the player's input is on, then plays on as after StartRoom.
        protected IEnumerator NextRoom()
        {
            Assert.IsTrue(completed, $"room {def.Id} completed");
            ReleaseAll();
            int next = completedRoomIndex + 1;
            for (int frames = 0; game.RoomIndex != next && frames < 30; frames++) yield return null;
            Assert.AreEqual(next, game.RoomIndex, $"the room after {def.Id} loads at once (challenge: no wait for lines)");
            yield return EnterLoadedRoom();
        }

        IEnumerator CreateGame(string[] ids)
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            save = new SaveData(SaveKey);
            save.Clear();
            var sources = new RoomSource[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", ids[i] + ".txt");
                sources[i] = new RoomSource("Levels/" + ids[i] + ".txt", File.ReadAllText(path));
            }
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            yield return null; // Start
        }

        // The room just loaded (time stopped): hook its exits, wait for input, then play at TimeScale.
        IEnumerator EnterLoadedRoom()
        {
            held = 0;
            jumpDown = false;
            completed = false;
            def = game.CurrentDefinition;
            foreach (var exit in game.CurrentRoom.Exits)
                if (!exit.IsFake) exit.RoomCompleted += OnRoomCompleted;
            expectedLoop = def.IsFinalRoom ? 0 : 1;

            for (int frames = 0; game.Bridge.InputBlocked && frames < 30; frames++) yield return null;
            Assert.IsFalse(game.Bridge.InputBlocked, "input is enabled a few frames after loading");
            Time.timeScale = TimeScale;
            if (!def.IsFinalRoom) yield return AlignLoopStart("room start");
        }

        void OnRoomCompleted()
        {
            if (completed) return;
            completed = true;
            completedRoomIndex = game.RoomIndex;
            // Stopped in the physics step that completed the room: the next room (loaded in the next frame) must not
            // run steps before the test hands control back at its loop start (EnterLoadedRoom).
            if (freezeOnComplete && !def.IsFinalRoom) Time.timeScale = 0f;
            completedLoop = game.Loop.LoopNumber;
            completedStep = Ctrl.Step;
            completedEchoes = game.Loop.EchoesUsed;
        }

        // ---------- keys ----------

        void Key(ButtonControl key, bool down)
        {
            // When the coroutine resumes after WaitForFixedUpdate, the Input System's current state buffers are not
            // the ones the test keyboard was set up in, and Press/Release throw "Control '...' does not have an
            // associated state" (Input System 1.20; after a plain frame it works). An input update first switches
            // them back; no events are queued at this point, so it changes nothing else.
            InputSystem.Update();
            if (down) Press(key);
            else Release(key);
            InputSystem.Update();
        }

        // -1 holds A (left), 1 holds D (right), 0 releases both.
        protected void Hold(int dir)
        {
            if (dir == held) return;
            if (held < 0) Key(keyboard.aKey, false);
            else if (held > 0) Key(keyboard.dKey, false);
            if (dir < 0) Key(keyboard.aKey, true);
            else if (dir > 0) Key(keyboard.dKey, true);
            held = dir;
        }

        protected void JumpKey(bool down)
        {
            if (down == jumpDown) return;
            Key(keyboard.spaceKey, down);
            jumpDown = down;
        }

        protected void ReleaseAll()
        {
            Hold(0);
            JumpKey(false);
        }

        // ---------- waits ----------

        string Where() =>
            $"player x {X:F2}, feet {Feet:F2}, grounded {P.IsGrounded}, dead {P.IsDead}; loop {LoopNumber} step {Ctrl.Step} ({Ctrl.Step / Hz:F2} s)";

        // Waits fixed steps until `condition`, at most `maxSeconds` of game time.
        protected IEnumerator Until(Func<bool> condition, string what, float maxSeconds)
        {
            int maxSteps = Mathf.CeilToInt(maxSeconds * Hz);
            for (int i = 0; !condition(); i++)
            {
                if (failOnDeath && P.IsDead) Assert.Fail($"the player died while waiting for {what}: {Where()}");
                if (expectedLoop > 0 && !completed && LoopNumber > expectedLoop)
                    Assert.Fail($"loop {expectedLoop} ended unexpectedly while waiting for {what}: {Where()}");
                if (i >= maxSteps) Assert.Fail($"timed out ({maxSeconds} s) waiting for {what}: {Where()}");
                yield return new WaitForFixedUpdate();
            }
        }

        protected IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        protected IEnumerator UntilStopped(string what) =>
            Until(() => P.IsGrounded && Mathf.Abs(P.Velocity.x) < 0.01f, what + " (stopped)", 1f);

        // Runs toward `targetX`, releases just before it and waits until the player stands still near it.
        protected IEnumerator RunTo(float targetX, string what, float maxSeconds = 6f)
        {
            int dir = targetX > X ? 1 : -1;
            Hold(dir);
            yield return Until(() => dir > 0 ? X >= targetX - StopLead : X <= targetX + StopLead, what, maxSeconds);
            Hold(0);
            yield return UntilStopped(what);
        }

        // Runs in `dir` until `reached` (e.g. pressed against a wall), then lets go and waits until still.
        protected IEnumerator RunUntil(int dir, Func<bool> reached, string what, float maxSeconds = 6f)
        {
            Hold(dir);
            yield return Until(() => P.IsGrounded && reached(), what, maxSeconds);
            Hold(0);
            yield return UntilStopped(what);
        }

        // A full jump: presses Space with `dir` held, keeps it down until the player lands (or the room is
        // completed in the air), then releases it. expectFeet: the surface it must land on (NaN = any).
        protected IEnumerator Jump(int dir, string what, float expectFeet)
        {
            Hold(dir);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded || completed, what + " (take-off)", 0.3f);
            yield return Until(() => P.IsGrounded || completed, what + " (landing)", 3f);
            JumpKey(false);
            if (!completed && !float.IsNaN(expectFeet))
                Assert.AreEqual(expectFeet, Feet, FeetTolerance, $"{what}: landed on the wrong surface ({Where()})");
        }

        // Highest feet reached during the last JumpSteer / JumpTracked.
        protected float jumpMaxFeet;

        // A full jump with `dir` held; once the feet are above `steerAboveFeet` it holds `steerDir` instead (e.g.
        // straight up through a hole, then sideways). Lands anywhere (or completes the room in the air) and
        // records the highest feet in jumpMaxFeet. Used by solutions and by the "not too easy" checks.
        protected IEnumerator JumpSteer(int dir, float steerAboveFeet, int steerDir, string what)
        {
            Hold(dir);
            JumpKey(true);
            jumpMaxFeet = Feet;
            yield return Until(() => !P.IsGrounded || completed, what + " (take-off)", 0.3f);
            yield return Until(() =>
            {
                jumpMaxFeet = Mathf.Max(jumpMaxFeet, Feet);
                if (Feet > steerAboveFeet) Hold(steerDir);
                return P.IsGrounded || completed;
            }, what + " (landing)", 3f);
            JumpKey(false);
        }

        protected IEnumerator JumpTracked(int dir, string what) => JumpSteer(dir, float.PositiveInfinity, dir, what);

        // Holds `dir`, waits until the player stands on the surface at `fromFeet` at or past `x` (in `dir`) and
        // is not moving against `dir`, then makes a full jump that must land at `toFeet`.
        protected IEnumerator JumpAt(int dir, float x, float fromFeet, float toFeet, string what, float maxSeconds = 6f)
        {
            Hold(dir);
            yield return Until(() => P.IsGrounded && Mathf.Abs(Feet - fromFeet) < FeetTolerance
                && (dir > 0 ? X >= x : X <= x) && dir * P.Velocity.x >= 0f, what + " (take-off point)", maxSeconds);
            yield return Jump(dir, what, toFeet);
        }

        // Waits until the echo has played its whole recording and stands frozen at its last frame.
        protected IEnumerator UntilEchoFrozen(int index, string what)
        {
            var echo = EchoAt(index);
            Assert.IsNotNull(echo, $"echo {index + 1} exists");
            yield return Until(() => echo.FrameIndex >= echo.Recording.Count - 1, what, 15f);
            Assert.IsFalse(echo.IsDead, $"{what}: echo {index + 1} is alive");
        }

        // Presses R (after the minimum loop length, so the loop becomes an echo) and waits for the next loop.
        protected IEnumerator EndLoopWithR(string what)
        {
            yield return Until(() => Ctrl.Step >= Ctrl.MinLoopSteps, "the minimum loop length", 15f);
            int loop = LoopNumber;
            int echoes = game.Loop.EchoesUsed;
            ReleaseAll();
            Key(keyboard.rKey, true);
            Key(keyboard.rKey, false);
            expectedLoop = loop + 1;
            yield return Until(() => LoopNumber == loop + 1, what + " (R ends the loop)", 0.2f);
            Assert.AreEqual(echoes + 1, game.Loop.EchoesUsed, what + ": the loop became an echo");
            yield return AlignLoopStart(what);
        }

        // Waits until the current loop reaches LoopStartStep (see there).
        protected IEnumerator AlignLoopStart(string what)
        {
            Assert.LessOrEqual(Ctrl.Step, LoopStartStep, $"{what}: control came back after loop step {LoopStartStep}");
            yield return Until(() => Ctrl.Step >= LoopStartStep, what + " (loop start step)", 1f);
        }

        protected IEnumerator UntilCompleted(string what, float maxSeconds) => Until(() => completed, what, maxSeconds);

        protected void AssertCompleted(int loop, int echoes)
        {
            Assert.IsTrue(completed, $"room {def.Id} completed");
            Debug.Log($"[Solutions] {def.Id} completed in loop {completedLoop} at {completedStep / Hz:F2} s " +
                      $"with {completedEchoes}/{def.MaxEchoes} echoes; lies caught {game.Ledger.CaughtCount}/{game.Ledger.ToldCount}");
            Assert.AreEqual(loop, completedLoop, "completed in loop");
            Assert.AreEqual(echoes, completedEchoes, "echoes used");
            Assert.LessOrEqual(completedEchoes, def.MaxEchoes, "within the room's echo limit");
            Assert.LessOrEqual(completedStep, Ctrl.StepsPerLoop, "within the loop length");
        }

        // ---------- the intended solutions (route A), shared by RoomSolutionTests and the challenge playthrough ----------
        // Inputs and the checks that hold in any run; the per-room tests add their own (lie counts, narrator).

        protected IEnumerator Solve1_1()
        {
            yield return JumpAt(1, 6.6f, 1f, 2f, "hop the 1-tile step (x 8)");
            yield return JumpAt(1, 10.4f, 2f, 4f, "full-jump the 2-tile step (x 13)");
            yield return JumpAt(1, 15.3f, 4f, 4f, "jump the 3-wide pit (x 16-18)");
            Assert.IsTrue(game.Narrator.Room.HasFiredZone('Z'), "the pit edge (zone Z, x 15) fires on the way over");
            yield return UntilCompleted("the exit (x 25)", 3f);
        }

        protected IEnumerator Solve1_2()
        {
            var plate = PlateNear(1.5f);
            var door = VerticalDoor();

            // Loop 1: run left, hop the bump (x 8-9, top 2), onto plate a (x 1, against the wall), press R.
            yield return JumpAt(-1, 10.6f, 1f, float.NaN, "hop the 1-high bump (x 8-9)");
            yield return RunTo(1.6f, "plate a (x 1)");
            Assert.IsTrue(plate.IsActive, "standing on plate a");
            Assert.IsTrue(door.IsOpen, "door A opens while a is held");
            yield return EndLoopWithR("loop 1 on plate a");

            // Loop 2: echo 1 replays the hop and holds a; run right to the closed door A (zone Z in front of it),
            // then through A to the exit.
            Assert.IsFalse(game.Narrator.Room.HasFiredZone('Z'), "loop 1 never went right of the spawn");
            yield return RunTo(20.4f, "the closed door A (x 21)", 2f);
            Assert.IsFalse(door.IsOpen, "A is still closed: echo 1 is not on a yet");
            Assert.IsTrue(game.Narrator.Room.HasFiredZone('Z'), "standing at the closed door fires zone Z");
            Hold(1);
            yield return UntilCompleted("door A to open (echo 1 on a) and the exit (x 27)", 8f);
        }

        protected IEnumerator Solve1_3()
        {
            // Loop 1: run right to the foot of the 3-tile wall (x 15), press R.
            yield return RunUntil(1, () => X >= 15.5f, "the foot of the 3-tile wall (x 15)");
            yield return EndLoopWithR("loop 1 at the wall");

            // Loop 2: follow echo 1, jump onto its head, full-jump onto the ledge, run to the exit.
            yield return RunUntil(1, () => X >= 15.5f, "follow echo 1 to the wall");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the wall");
            Assert.AreEqual(15.6f, EchoAt(0).Body.position.x, 0.1f, "echo 1 stands at the foot of the wall");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Jump(1, "full-jump from the head onto the ledge (3 tiles)", 4f);
            Hold(1);
            yield return UntilCompleted("exit 1 (x 23)", 3f);
        }

        protected IEnumerator Solve1_4()
        {
            var plateA = PlateNear(13.5f);
            var plateB = PlateNear(1.5f);
            var door = VerticalDoor();

            // Loop 1: run right onto plate a (x 13); A opens with one body on a (the tell). Press R.
            yield return RunTo(13.5f, "plate a (x 13)");
            Assert.IsTrue(plateA.IsActive, "standing on plate a");
            Assert.IsFalse(plateB.IsActive, "plate b is empty");
            Assert.IsTrue(door.IsOpen, "tell: door A opens with ONE body on a");
            yield return EndLoopWithR("loop 1 on plate a");

            // Loop 2: echo 1 holds a; run right through A along the tunnel to exit 1.
            Hold(1);
            yield return UntilCompleted("through door A (echo 1 on a) along the tunnel to exit 1 (x 26)", 6f);
        }

        protected IEnumerator Solve2_1()
        {
            // Loop 1: run right across the striped floor to the foot of the pillar (x 18), press R.
            yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar across the stripes (x 18)");
            yield return EndLoopWithR("loop 1 on the stripes");

            // Loop 2: follow echo 1 (it survives the stripes), jump on its head, full-jump onto the pillar,
            // run right, drop, enter the exit.
            yield return RunUntil(1, () => X >= 18.5f, "follow echo 1 to the pillar");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the pillar, on the stripes");
            Assert.AreEqual(18.6f, EchoAt(0).Body.position.x, 0.1f, "echo 1 stands at the foot of the pillar");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Jump(1, "full-jump from the head onto the pillar (3 tiles)", 4f);
            Hold(1);
            yield return UntilCompleted("run right, drop, exit 1 (x 28)", 3f);
        }

        protected IEnumerator Solve2_3() => Route2_3(echoIndex: 0, loop: 1);

        protected IEnumerator Solve3_1()
        {
            // Loop 1: the route to the title bar's left end (x 9), press R.
            yield return Route3_1();
            yield return EndLoopWithR("loop 1 on the title bar");

            // Loop 2: same route; echo 1 freezes at the left end. Jump on its head (feet 9), full-jump left onto
            // the exit ledge (top 11), enter X.
            yield return Route3_1();
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the title bar's left end");
            yield return Jump(0, "jump onto echo 1's head (feet 9)", 9f);
            yield return Jump(-1, "full-jump left onto the exit ledge (top 11)", 11f);
            Hold(-1);
            yield return UntilCompleted("the exit (x 2-3)", 3f);
        }

        protected IEnumerator Solve3_2()
        {
            var plate = PlateNear(1.5f);

            // Loop 1: the naive holder (becomes the forged echo 1).
            yield return Route3_2Holder(plate, "loop 1 (naive holder, forged echo 1)");
            // Loop 2: the same holder again: echo 2 is honest. Echo 1 steps off a at 2.5 s (the player holds a).
            yield return Route3_2Holder(plate, "loop 2 (honest holder, echo 2)");

            // Loop 3: run to A (open: echo 2 on a), climb step and pillar, run left on the upper floor; echo 2 left
            // a at about 5 s, so T is closed. Echo 1 left a at 2.5 s while echo 2 was on it: lie caught.
            yield return Route3_2Up("loop 3");
            yield return JumpAt(-1, 9f, 6f, 7f, "across the closed trapdoor T, hop up onto the raised floor (top 7)");
            Hold(-1);
            yield return UntilCompleted("the exit (x 2-3)", 3f);
        }

        // Loop `loop`: record the step echo just right of the lift (centre stopX); next loop: echo head, lift at its
        // low point, ride, over wall x 4.
        protected IEnumerator Route2_3(int echoIndex, int loop, float stopX = 8.5f)
        {
            var lift = PlatformMoving(vertical: true);
            int lowStep = Mathf.RoundToInt(4f * Hz);

            // Loop 1: run left to x 8 (just right of the lift), press R (after 0.5 s).
            Assert.AreEqual(loop, LoopNumber);
            yield return RunTo(stopX, $"x {stopX}, just right of the lift");
            Assert.AreEqual(stopX, X, 0.15f, "stopped where intended");
            yield return EndLoopWithR($"loop with the step echo at x {stopX}");

            // Loop 2: onto the echo's head, wait for the lift's low point (top 4 at 4 s), full-jump left onto it.
            yield return RunTo(stopX, $"the step echo at x {stopX}");
            yield return UntilEchoFrozen(echoIndex, $"the step echo to freeze at x {stopX}");
            yield return Jump(0, "jump onto the step echo's head", 2f);
            yield return Until(() => LiftTop(lift) <= 4.2f, "the lift's low point (top 4)", 5f);
            Assert.Less(Ctrl.Step, lowStep, "jumping on the way down to the low point (about 3.8 s)");
            yield return Jump(-1, "full-jump left onto the lift at its low point", float.NaN);
            Hold(0);
            Assert.AreEqual(LiftTop(lift), Feet, 0.1f, $"landed on the lift (lift top {LiftTop(lift):F2}, x {X:F2})");
            Assert.That(X, Is.InRange(4.6f, 7.4f), "on the lift (x 5-6)");

            // Ride it up; from lift top >= 6 a full jump left clears wall x 4 (top 8) onto the block, exit 1.
            yield return Until(() => Ctrl.Step > lowStep && LiftTop(lift) >= 6.5f, "the lift to rise to top 6.5", 4f);
            Assert.AreEqual(LiftTop(lift), Feet, 0.1f, "rode the lift up");
            yield return Jump(-1, "full-jump left from the rising lift over wall x 4", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 1 (X) on the block over the pocket (x 1-2)", 3f);
        }

        IEnumerator Route3_1()
        {
            // Under the dialog without jumping (2 tiles of headroom), then the step, pillar, ledge, title bar.
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step (x 26-27, top 3)");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar (x 28-30, top 5)");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge (x 24-26, top 7)");
            yield return JumpAt(-1, 26f, 7f, 8f, "step left onto the title bar (top 8)");
            yield return RunTo(9.6f, "the title bar's left end (x 9)", 4f);
            Assert.AreEqual(8f, Feet, 0.1f, "standing on the title bar");
            Assert.That(X, Is.InRange(9.3f, 10f), "at the title bar's left end");
        }

        // From the lower corridor: hop the bump, through door A onto the step (x 28), the pillar (x 29-30), then left
        // onto the upper floor's right end (x 27, top 6). The step is clear of the ceiling over x 27 (bottom 5) only
        // from centre x 28.4 on, so the pillar jump starts there; the pillar jump leaves the shelf (bottom 8) at once.
        IEnumerator Route3_2Up(string who)
        {
            yield return JumpAt(1, 15.6f, 1f, float.NaN, who + ": hop the corridor bump (x 18-19, top 2)");
            yield return JumpAt(1, 26.4f, 1f, 3f, who + ": through door A onto the step (x 28, top 3)");
            yield return JumpAt(1, 28.45f, 3f, 5f, who + ": up onto the pillar (x 29-30, top 5)");
            yield return JumpAt(-1, 29.6f, 5f, 6f, who + ": left onto the upper floor's right end (x 27, top 6)");
        }

        // Stand on plate a (x 1) from about 0.5 s to 5 s, step right off it, press R.
        IEnumerator Route3_2Holder(PressurePlate plate, string what)
        {
            yield return RunTo(1.5f, what + ": plate a (x 1)");
            Assert.IsTrue(plate.IsActive, what + ": standing on plate a");
            yield return Until(() => Ctrl.Step >= Mathf.RoundToInt(5f * Hz), what + ": hold a until 5 s", 5f);
            yield return RunTo(3f, what + ": step right off a");
            Assert.IsFalse(plate.IsActive, what + ": nobody on plate a after the holder left");
            yield return EndLoopWithR(what);
        }

        protected float LiftTop(MovingPlatform lift) =>
            lift.GetComponent<Rigidbody2D>().position.y + lift.Size.y * 0.5f;

        // The room's moving platform that moves vertically (a lift) or horizontally (a shuttle).
        protected MovingPlatform PlatformMoving(bool vertical)
        {
            foreach (var p in game.CurrentRoom.Platforms)
                if (vertical ? p.Path.Offset.y != 0f : p.Path.Offset.x != 0f) return p;
            Assert.Fail($"no {(vertical ? "vertical" : "horizontal")} moving platform");
            return null;
        }

        // Room 2-3's climb from the spawn: step 1 (x 13-15, top 3), onto the shuttle when it touches step 1 (x 16-17
        // at 2 s), hop onto step 2 (x 19-23, top 5) when it touches step 2 (x 17-18 at 4 s), the upper ledge (top 7).
        // Ends just after landing on the ledge (about x 25), still holding right.
        protected IEnumerator ClimbRoom2_3(string who)
        {
            var shuttle = PlatformMoving(vertical: false).GetComponent<Rigidbody2D>();
            yield return JumpAt(1, 12f, 1f, 3f, who + ": step 1 (x 13-15, top 3)");
            Hold(0);
            yield return Until(() => shuttle.position.x <= 17.05f, who + ": the shuttle touching step 1 (x 16-17)", 4f);
            Hold(1);
            yield return Until(() => X >= 16.9f, who + ": walk onto the shuttle", 2f);
            Hold(0);
            yield return Until(() => shuttle.position.x >= 17.95f, who + ": the shuttle touching step 2 (x 17-18)", 3f);
            Assert.AreEqual(3f, Feet, 0.1f, $"{who}: rode the shuttle ({Where()})");
            yield return Jump(1, who + ": hop onto step 2 (x 19-23, top 5)", 5f);
            yield return JumpAt(1, 22.4f, 5f, 7f, who + ": hop onto the upper ledge (x 24-30, top 7)");
        }

        protected PressurePlate PlateNear(float x)
        {
            foreach (var p in game.CurrentRoom.Plates)
                if (Mathf.Abs(p.transform.position.x - x) < 1f) return p;
            Assert.Fail($"no plate near x {x}");
            return null;
        }

        // Vertical door (the trapdoor in 3-2 is wider than tall).
        protected Door VerticalDoor()
        {
            foreach (var d in game.CurrentRoom.Doors)
            {
                var size = d.GetComponent<BoxCollider2D>().size;
                if (size.y > size.x) return d;
            }
            Assert.Fail("no vertical door");
            return null;
        }
    }
}
