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
        SaveData save;
        Keyboard keyboard;
        int held;
        bool jumpDown;

        protected bool completed;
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
            save?.Clear();
            save?.Exits.ClearAll();
            base.TearDown();
        }

        // Loads one room (the game's narrator data) and waits until the player's input is on.
        protected IEnumerator StartRoom(string id)
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            held = 0;
            jumpDown = false;
            completed = false;

            save = new SaveData(SaveKey);
            save.Clear();
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new[] { new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path)) }, save, false);
            go.SetActive(true);
            yield return null; // Start
            Assert.AreEqual(1, game.RoomCount, $"room {id} parsed");
            // No physics steps until the player's input is on: GameManager enables input a fixed number of frames
            // after the load, and a slow (cold) first frame could run many fixed steps before that (up to the
            // maximum allowed timestep), so control came back after LoopStartStep. Time stands still meanwhile
            // (frames still run), so control always comes back at loop step 0.
            Time.timeScale = 0f;
            game.LoadRoom(0);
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
