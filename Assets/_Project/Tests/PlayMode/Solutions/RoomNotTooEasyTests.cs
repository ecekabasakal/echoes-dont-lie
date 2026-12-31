using System.Collections;
using Echoes.Loop;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // "Not too easy" checks for the rooms changed for two solutions (DECISIONS 2026-12-27): with fewer echoes than
    // a room's minimum, the best attempt at each key spot falls short. Minimum 1: solo. Minimum 2 (3-2): solo
    // and one echo, including the mid-air echo trick (ending a loop mid-jump freezes the echo in the air,
    // spec 4.3). Also checks that B's stack is really needed where one standing echo looks enough.
    // Played with real input and physics like RoomSolutionTests; heights are feet (row tops).
    public class RoomNotTooEasyTests : SolutionTestBase
    {
        static int StepAt(float seconds) => Mathf.RoundToInt(seconds * Hz);

        // ---------- 1-3 (minimum 1; B needs 2) ----------

        [UnityTest]
        public IEnumerator Room_1_3_Solo_ReachesNeitherTheLedgeNorTheTower()
        {
            yield return StartRoom("1-3");

            yield return RunUntil(-1, () => X <= 4.5f, "against the tower (x 4)");
            yield return JumpTracked(-1, "solo jump at the tower (top 5)");
            Assert.Less(jumpMaxFeet, 4f, "a full jump from the floor is far below the tower");
            Assert.AreEqual(1f, Feet, 0.1f, "back on the floor");

            yield return RunUntil(1, () => X >= 15.5f, "the foot of the 3-tile wall (x 15)");
            yield return JumpTracked(1, "solo jump at the wall (top 4)");
            Assert.Less(jumpMaxFeet, 4f);
            Assert.AreEqual(1f, Feet, 0.1f, "back on the floor");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_1_3_OneStandingEcho_DoesNotReachTheTower()
        {
            yield return StartRoom("1-3");
            yield return RunUntil(-1, () => X <= 4.5f, "against the tower (x 4)");
            yield return EndLoopWithR("loop 1: echo 1 at the tower");

            yield return RunUntil(-1, () => X <= 4.5f, "echo 1 at the tower");
            yield return UntilEchoFrozen(0, "echo 1 to freeze");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return JumpTracked(-1, "full-jump left from one echo's head at the tower (top 5)");
            Assert.Less(jumpMaxFeet, 5f, "2 + 2.5 < 5: B needs the stack");
            Assert.Less(Feet, 4.9f, "did not land on the tower");
            Assert.IsFalse(completed, "the tower's exit is out of reach");
        }

        // ---------- 1-4 (minimum 1; B needs 2) ----------

        [UnityTest]
        public IEnumerator Room_1_4_Solo_CannotGetOverTheDoor()
        {
            yield return StartRoom("1-4");
            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            yield return JumpTracked(1, "solo jump at the wall above the door (top 5)");
            Assert.Less(jumpMaxFeet, 5f);
            Assert.Less(X, 22f, "still left of the door");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_1_4_OneStandingEcho_CannotGetOverTheDoor()
        {
            yield return StartRoom("1-4");
            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            yield return EndLoopWithR("loop 1: echo 1 at the door");

            yield return RunUntil(1, () => X >= 21.5f, "echo 1 at the door");
            yield return UntilEchoFrozen(0, "echo 1 to freeze");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return JumpTracked(1, "full-jump right from one echo's head (top 5)");
            Assert.Less(jumpMaxFeet, 5f, "2 + 2.5 < 5: B needs the stack");
            Assert.Less(X, 22f, "still left of the door");
            Assert.IsFalse(completed);
        }

        // ---------- 2-1 (minimum 1) ----------

        [UnityTest]
        public IEnumerator Room_2_1_Solo_CannotBoardThePlatform_OrClimbThePillar()
        {
            yield return StartRoom("2-1");
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();

            yield return RunTo(5.5f, "x 5 on the left floor");
            yield return Until(() => platform.position.x <= 9.4f, "the platform nearing its left end", 5f);
            yield return JumpTracked(1, "solo jump at the platform (top 4)");
            Assert.Less(jumpMaxFeet, 4f);
            Assert.AreEqual(1f, Feet, 0.1f, "back on the floor, not on the platform");

            yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar (x 18)");
            yield return JumpTracked(1, "solo jump at the pillar (top 4)");
            Assert.Less(jumpMaxFeet, 4f);
            Assert.AreEqual(1f, Feet, 0.1f, "back on the stripes");
            Assert.IsFalse(completed);
        }

        // ---------- 2-1 exclusivity (review 2026-12-29: strongest attempts, full echo budget 1, mid-air echoes) ----------

        // A hop toward `dir`: jump held for `holdSteps` fixed steps after take-off (0 = a full jump). Ends on landing,
        // completion or death; records the highest feet in jumpMaxFeet.
        IEnumerator Hop(int dir, int holdSteps, string what)
        {
            Hold(dir);
            JumpKey(true);
            jumpMaxFeet = Feet;
            yield return Until(() => !P.IsGrounded || P.IsDead, what + " (take-off)", 0.3f);
            int n = 0;
            yield return Until(() =>
            {
                jumpMaxFeet = Mathf.Max(jumpMaxFeet, Feet);
                if (holdSteps > 0 && ++n >= holdSteps) JumpKey(false);
                return P.IsGrounded || completed || P.IsDead;
            }, what + " (landing)", 3f);
            JumpKey(false);
        }

        // R pressed at the echo limit: the loop ends, no echo is made.
        IEnumerator PressR_NoEchoMade(string what)
        {
            int loop = LoopNumber, echoes = game.Loop.EchoesUsed;
            ReleaseAll();
            var kb = Keyboard.current;
            InputSystem.Update();
            Press(kb.rKey);
            InputSystem.Update();
            Release(kb.rKey);
            InputSystem.Update();
            expectedLoop = loop + 1;
            yield return Until(() => LoopNumber == loop + 1, what + " (R ends the loop)", 0.2f);
            Assert.AreEqual(echoes, game.Loop.EchoesUsed, what + ": no echo is made, the limit (1) is reached");
            yield return AlignLoopStart(what);
        }

        bool died;

        void WatchDeath()
        {
            died = false;
            Ctrl.LoopEnded += (r, created) => { if (r == LoopEndReason.Death) died = true; };
        }

        // Route B's loops up to riding the platform: L1 step echo at x 5; then onto its head, onto the platform at its
        // left end, ride it right until it comes close to its right end (x 11-13, 8 s), standing at its right edge.
        IEnumerator Room2_1_B_RideToTheRightEdge(bool makeStepEcho)
        {
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();
            if (makeStepEcho)
            {
                yield return RunTo(5.5f, "x 5 on the left floor");
                yield return EndLoopWithR("loop 1: step echo at x 5");
            }
            yield return RunTo(5.5f, "the step echo at x 5");
            yield return UntilEchoFrozen(0, "the step echo to freeze at x 5");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Until(() => platform.position.x <= 9.4f, "the platform nearing its left end", 5f);
            yield return Jump(1, "full-jump right onto the platform", float.NaN);
            Hold(0);
            Assert.AreEqual(4f, Feet, 0.1f, "on the platform");
            yield return Until(() => platform.position.x >= 12.2f, "ride toward the platform's right end", 6f);
            Hold(1);
            yield return Until(() => X >= platform.position.x + 1.0f, "run to the platform's right edge", 2f);
        }

        // Route A's loops up to the pillar's left edge: L1 echo at the pillar foot; then onto its head, the pillar,
        // and (when the platform comes right, about 7.5 s) a run left to the pillar's left edge.
        IEnumerator Room2_1_A_ToThePillarsLeftEdge(bool makeEcho)
        {
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();
            if (makeEcho)
            {
                yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar across the stripes (x 18)");
                yield return EndLoopWithR("loop 1 on the stripes");
            }
            yield return RunUntil(1, () => X >= 18.5f, "follow echo 1 to the pillar");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the pillar");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Jump(1, "full-jump onto the pillar", 4f);
            yield return RunTo(22f, "a run-up spot on the pillar");
            yield return Until(() => platform.position.x >= 11.8f && Ctrl.Step < StepAt(8f), "the platform coming right", 8f);
            Hold(-1);
            yield return Until(() => X <= 19.5f, "run to the pillar's left edge", 2f);
        }

        // B's plan can't reach exit 1: from the platform's right edge (the highest point B gives near the pillar), a
        // hop of any length toward the pillar 5 tiles away falls onto the stripes or, if high, dies on the spikes.
        [UnityTest]
        public IEnumerator Room_2_1_B_Plan_CannotReachExit1BehindThePillar([Values(0, 3, 6, 9, 14)] int holdSteps)
        {
            yield return StartRoom("2-1");
            Assert.AreEqual(1, def.MaxEchoes, "2-1's echo limit is 1");
            yield return Room2_1_B_RideToTheRightEdge(true);
            WatchDeath();
            failOnDeath = false;
            expectedLoop = 0;
            yield return Hop(1, holdSteps, $"hop right toward the pillar (jump held {holdSteps} steps)");
            Assert.IsTrue(died || P.IsDead || Feet < 1.1f, $"killed by the spikes or fell onto the stripes (x {X:F2}, feet {Feet:F2})");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
        }

        // A's plan can't reach exit 2: from the pillar's left edge (feet 4, A's highest point near the platform), a hop
        // of any length toward the platform's right end 5 tiles away falls onto the stripes or dies on the spikes.
        [UnityTest]
        public IEnumerator Room_2_1_A_Plan_CannotReachExit2OnTheLedge([Values(0, 3, 6, 9, 14)] int holdSteps)
        {
            yield return StartRoom("2-1");
            yield return Room2_1_A_ToThePillarsLeftEdge(true);
            WatchDeath();
            failOnDeath = false;
            expectedLoop = 0;
            yield return Hop(-1, holdSteps, $"hop left toward the platform (jump held {holdSteps} steps)");
            Assert.IsTrue(died || P.IsDead || Feet < 1.1f, $"killed by the spikes or fell onto the stripes (x {X:F2}, feet {Feet:F2})");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
        }

        // The review's bridge (B -> exit 1): a second echo frozen mid-air over the gap. At limit 1 it is never made:
        // R pressed mid-hop ends the loop without an echo, and the next loop's hop has nothing to land on.
        [UnityTest]
        public IEnumerator Room_2_1_B_Plan_MidAirBridgeEcho_IsNotMade_CannotReachExit1()
        {
            yield return StartRoom("2-1");
            yield return Room2_1_B_RideToTheRightEdge(true);
            Hold(1);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded, "hop right off the platform", 0.3f);
            yield return Steps(5);
            JumpKey(false);
            yield return Until(() => P.Velocity.y < 0f, "on the way down over the gap", 1f);
            yield return PressR_NoEchoMade("loop 2: R mid-air over the gap");
            Assert.IsNull(EchoAt(1), "no second echo");

            yield return Room2_1_B_RideToTheRightEdge(false);
            WatchDeath();
            failOnDeath = false;
            expectedLoop = 0;
            yield return Hop(1, 5, "the same hop: no bridge echo to land on");
            Assert.IsTrue(died || P.IsDead || Feet < 1.1f, $"fell onto the stripes (x {X:F2}, feet {Feet:F2})");
            Assert.IsFalse(completed, "exit 1 is out of reach");
        }

        // The review's bridge (A -> exit 2), the same way round: R mid-hop off the pillar makes no echo at limit 1.
        [UnityTest]
        public IEnumerator Room_2_1_A_Plan_MidAirBridgeEcho_IsNotMade_CannotReachExit2()
        {
            yield return StartRoom("2-1");
            yield return Room2_1_A_ToThePillarsLeftEdge(true);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded, "hop left off the pillar", 0.3f);
            yield return Steps(5);
            JumpKey(false);
            yield return Until(() => P.Velocity.y < 0f, "on the way down over the gap", 1f);
            yield return PressR_NoEchoMade("loop 2: R mid-air over the gap");
            Assert.IsNull(EchoAt(1), "no second echo");

            yield return Room2_1_A_ToThePillarsLeftEdge(false);
            WatchDeath();
            failOnDeath = false;
            expectedLoop = 0;
            yield return Hop(-1, 5, "the same hop: no bridge echo to land on");
            Assert.IsTrue(died || P.IsDead || Feet < 1.1f, $"fell onto the stripes (x {X:F2}, feet {Feet:F2})");
            Assert.IsFalse(completed, "exit 2 is out of reach");
        }

        // Exit 2: the step echo at x 5 alone (no platform) is far below the upper-left ledge (top 6).
        [UnityTest]
        public IEnumerator Room_2_1_StepEchoWithoutThePlatform_DoesNotReachTheLedge()
        {
            yield return StartRoom("2-1");
            yield return RunTo(5.5f, "x 5 on the left floor");
            yield return JumpTracked(-1, "solo jump at the ledge (top 6)");
            Assert.Less(jumpMaxFeet, 6f);
            yield return RunTo(5.5f, "back to x 5");
            yield return EndLoopWithR("loop 1: step echo at x 5");

            yield return RunTo(5.5f, "the step echo at x 5");
            yield return UntilEchoFrozen(0, "the step echo to freeze at x 5");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return JumpTracked(-1, "full-jump left from the echo's head at the ledge (top 6)");
            Assert.Less(jumpMaxFeet, 6f, "2 + 2.5 < 6: the ledge needs the platform");
            Assert.Less(Feet, 5.9f, "did not land on the ledge");
            Assert.IsFalse(completed, "exit 2 is out of reach");
        }

        // ---------- 2-3 (minimum 1) ----------

        [UnityTest]
        public IEnumerator Room_2_3_Solo_PlateA_CannotKeepDoorDOpen()
        {
            yield return StartRoom("2-3");
            var plate = PlateNear(24.5f);
            var door = VerticalDoor();

            yield return ClimbRoom2_3("solo");
            yield return RunTo(24.5f, "plate a (x 24)");
            Assert.IsTrue(door.IsOpen, "D opens while the player holds a");

            // Step off a (toward the fake EXIT, not into it): D shuts at once. Nobody else can hold a, and D is
            // 20 tiles, a 6-tile drop and the spike pit away, so a solo player never gets through it.
            yield return RunTo(25.9f, "off plate a, short of the fake EXIT");
            Assert.IsFalse(plate.IsActive);
            yield return Steps(2);
            Assert.IsFalse(door.IsOpen, "D shuts the moment the player leaves a");

            // Run back down to the floor and to D: off the ledge onto step 2, wait for the shuttle at step 2, drop
            // onto it, ride it to step 1, run on. D is still closed.
            yield return RunTo(21f, "run off the ledge onto step 2 (x 19-23, top 5)");
            Assert.AreEqual(5f, Feet, 0.1f, "landed on step 2");
            var shuttle = PlatformMoving(vertical: false).GetComponent<Rigidbody2D>();
            yield return Until(() => shuttle.position.x >= 17.95f, "the shuttle touching step 2", 4f);
            Hold(-1);
            yield return Until(() => X <= 17.6f, "off step 2 toward the shuttle", 2f);
            Hold(0);
            yield return Until(() => P.IsGrounded, "landed", 2f);
            Assert.AreEqual(3f, Feet, 0.1f, "landed on the shuttle");
            yield return Until(() => shuttle.position.x <= 17.05f, "the shuttle touching step 1", 3f);
            yield return RunUntil(-1, () => X <= 5.5f && Feet < 1.1f, "door D (x 4)", 6f);
            Assert.IsFalse(door.IsOpen, "D is closed when the player arrives");
            yield return Steps(25);
            Assert.Greater(X, 5f, "blocked by D");
            Assert.IsFalse(completed);
        }

        // ---------- 2-3 exclusivity (full budget 3, mid-air echoes: header) ----------

        // A's plan (the step echo by the lift) can't reach exit 2: from its highest point (the lift's top and wall x 4,
        // feet 8) the pocket is closed by the block; back on the floor door D is shut (nothing holds a).
        [UnityTest]
        public IEnumerator Room_2_3_A_Plan_CannotReachExit2InThePocket()
        {
            yield return StartRoom("2-3");
            var lift = PlatformMoving(vertical: true);
            var door = VerticalDoor();
            yield return RunTo(8.5f, "x 8.5, just right of the lift");
            yield return EndLoopWithR("loop 1: step echo at x 8.5");

            yield return RunTo(8.5f, "the step echo at x 8.5");
            yield return UntilEchoFrozen(0, "the step echo to freeze");
            yield return Jump(0, "jump onto the step echo's head", 2f);
            yield return Until(() => LiftTop(lift) <= 4.2f, "the lift's low point (top 4)", 5f);
            yield return Jump(-1, "full-jump left onto the lift", float.NaN);
            Hold(0);
            yield return Until(() => LiftTop(lift) >= 7.95f, "ride the lift to its top (top 8)", 5f);
            yield return RunTo(4.6f, "step left onto wall x 4 (top 8), short of exit 1");
            Assert.AreEqual(8f, Feet, 0.1f, "on wall x 4: the block closes the pocket below");
            Assert.IsFalse(completed);

            yield return RunUntil(1, () => Feet < 1.1f, "back right, down to the floor", 6f);
            yield return RunUntil(-1, () => X <= 5.5f && Feet < 1.1f, "door D (x 4)", 6f);
            yield return Steps(25);
            Assert.IsFalse(door.IsOpen, "D is shut: nothing holds a");
            Assert.Greater(X, 5f, "blocked by D");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
        }

        // B's plan (an echo on plate a) can't reach exit 1: the best floor jump at the lift's low point falls short of
        // it (top 4), and inside the open pocket the roof (the block, bottom 4) keeps every jump under exit 1.
        [UnityTest]
        public IEnumerator Room_2_3_B_Plan_CannotReachExit1OnTheBlock()
        {
            yield return StartRoom("2-3");
            var lift = PlatformMoving(vertical: true);
            var door = VerticalDoor();
            yield return ClimbRoom2_3("loop 1");
            yield return RunTo(24.5f, "plate a (x 24)");
            yield return EndLoopWithR("loop 1 on plate a");

            yield return RunTo(7.6f, "the floor right of the lift (x 7.6)");
            yield return Until(() => LiftTop(lift) <= 4.2f, "the lift's low point (top 4)", 5f);
            yield return JumpTracked(-1, "full jump left at the lift from the floor");
            Assert.Less(Feet, 3.9f, "not on the lift: its low point is 3 above the floor");
            yield return Until(() => door.IsOpen, "echo 1 on a opens D", 6f);
            yield return RunTo(3.6f, "through D into the pocket, short of exit 2");
            yield return JumpTracked(0, "jump in the pocket");
            Assert.Less(jumpMaxFeet, 3.1f, "the block (bottom 4) keeps the jump low");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
        }

        // Step 1's left end (x 13, top 3) is the closest the climb gets to the lift (x 5-6, top 4 at its low point,
        // 4 s and 12 s). A full jump left run off the end, inside coyote time, falls short of the lift: the player
        // ends on the floor. Tried at both low points.
        [UnityTest]
        public IEnumerator Room_2_3_Solo_Step1ToLift_FallsShort()
        {
            yield return StartRoom("2-3");
            var lift = PlatformMoving(vertical: true);

            foreach (float low in new[] { 4f, 12f })
            {
                yield return JumpAt(1, 12f, 1f, 3f, $"onto step 1 (x 13-15, top 3) for the {low} s low point");
                yield return RunTo(14.5f, "the middle of step 1");
                yield return Until(() => Ctrl.Step >= Mathf.RoundToInt((low - 1f) * Hz), $"{low - 1f} s", 12f);

                // Run left off step 1's end, press jump 3 steps later: the press is read on the 4th-5th airborne
                // step, the latest coyote time allows (0.1 s; a press on the 5th airborne step still jumps).
                Hold(-1);
                yield return Until(() => !P.IsGrounded, "running off step 1's left end", 2f);
                yield return Steps(3);
                JumpKey(true);
                float maxFeet = Feet, liftTopNear = float.NaN;
                bool onLift = false;
                yield return Steps(2);
                yield return Until(() =>
                {
                    maxFeet = Mathf.Max(maxFeet, Feet);
                    if (float.IsNaN(liftTopNear) && X <= 9f) liftTopNear = LiftTop(lift);
                    if (P.IsGrounded && Feet > 3.5f) onLift = true;
                    return P.IsGrounded;
                }, $"landing after the jump at the {low} s low point", 3f);
                JumpKey(false);
                Hold(0);

                Assert.Greater(maxFeet, 4.5f, "it was a full jump (from top 3), not a fall");
                Assert.LessOrEqual(liftTopNear, 4.6f, $"the lift was near its low point when the player got close ({low} s)");
                Assert.IsFalse(onLift, $"did not land on the lift (x {X:F2}, feet {Feet:F2})");
                Assert.AreEqual(1f, Feet, 0.1f, $"fell short onto the floor (x {X:F2})");
            }
            Assert.IsFalse(completed);
        }

        // ---------- 3-1 (minimum 1) ----------

        [UnityTest]
        public IEnumerator Room_3_1_Solo_CannotReachTheHighShelf()
        {
            yield return StartRoom("3-1");
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge");

            // From the ledge's right end: 7 + 2.5 < 10.
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            yield return JumpTracked(1, "solo jump from the ledge at the shelf (top 10)");
            Assert.Less(jumpMaxFeet, 10f);
            Assert.Less(Feet, 9.9f, "did not land on the shelf");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_3_1_Solo_RunningJumpFromTheTitleBar_FallsShortOfTheShelf()
        {
            yield return StartRoom("3-1");
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge");
            yield return JumpAt(-1, 26f, 7f, 8f, "step left onto the title bar (top 8)");
            yield return RunTo(18f, "back along the title bar for a run-up", 3f);

            // A full-speed running jump off the title bar's right end (x 23) toward the shelf (x 29-30, top 10).
            Hold(1);
            yield return Until(() => X >= 23.5f, "the title bar's right end", 3f);
            Assert.AreEqual(8f, Feet, 0.1f, "still on the title bar");
            yield return JumpTracked(1, "running jump from the title bar at the shelf");
            Assert.Less(Feet, 9.9f, "did not land on the shelf");
            Assert.IsFalse(completed);
        }

        // ---------- 3-1: each route's plan reaches only its own exit (full budget: 3) ----------
        // Exit 1 (ledge, top 11) needs a step at the title bar's left end (A: an echo on the error); exit 2 (shelf,
        // top 10) needs a step near the ledge's right end (B). A spare echo only repeats one of these steps, so each
        // plan is tried with its own echo and its strongest attempt at the other exit, with three jump lengths.

        IEnumerator Room3_1ToTheLedge()
        {
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge");
        }

        // A's echo on the title bar's left end; from its head down the title bar and a running jump off the bar's
        // right end (x 23, feet 8) at the shelf (x 29-30, top 10): about 3.5 tiles short.
        [UnityTest]
        public IEnumerator Room_3_1_A_Plan_CannotReachExit2OnTheShelf([Values(0, 6, 12)] int holdSteps)
        {
            yield return StartRoom("3-1");
            var exit = new ExitHit(game);
            yield return Room3_1ToTheLedge();
            yield return JumpAt(-1, 26f, 7f, 8f, "step left onto the title bar (top 8)");
            yield return RunTo(9.6f, "the title bar's left end (x 9)", 4f);
            yield return EndLoopWithR("loop 1 on the title bar's left end");

            yield return Room3_1ToTheLedge();
            yield return JumpAt(-1, 26f, 7f, 8f, "step left onto the title bar (top 8)");
            yield return RunTo(9.6f, "the title bar's left end (x 9)", 4f);
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the title bar's left end");
            yield return Jump(0, "onto echo 1's head (feet 9)", 9f);
            yield return Jump(1, "off echo 1 onto the title bar", 8f);
            Hold(1);
            yield return Until(() => X >= 23.5f, "the title bar's right end at full speed", 4f);
            Assert.AreEqual(8f, Feet, 0.1f, "still on the title bar");
            yield return Hop(1, holdSteps, $"running jump at the shelf (hold {holdSteps})");
            // A full jump peaks at 2.50-2.78 above the take-off (PlayerMotorTests), so at most 8 + 2.78; the shelf
            // starts 5+ tiles to the right, so the landing check below is what proves exit 2 is out of reach.
            Assert.Less(jumpMaxFeet, 10.8f);
            Assert.Less(Feet, 9.9f, "did not land on the shelf");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        // B's echo at the ledge's right end; from its head onto the title bar and a running jump off the bar's
        // left end (x 9, feet 8) at the exit-1 ledge (top 11): the apex is about 10.5.
        [UnityTest]
        public IEnumerator Room_3_1_B_Plan_CannotReachExit1OnTheLedge([Values(0, 6, 12)] int holdSteps)
        {
            yield return StartRoom("3-1");
            var exit = new ExitHit(game);
            yield return Room3_1ToTheLedge();
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            yield return EndLoopWithR("loop 1 at the ledge's right end");

            yield return Room3_1ToTheLedge();
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the ledge's right end");
            yield return Jump(0, "onto echo 1's head (feet 8)", 8f);
            yield return Jump(-1, "off echo 1 onto the title bar", 8f);
            Hold(-1);
            yield return Until(() => X <= 9.5f, "the title bar's left end at full speed", 4f);
            Assert.AreEqual(8f, Feet, 0.1f, "still on the title bar");
            yield return Hop(-1, holdSteps, $"running jump at the exit-1 ledge (hold {holdSteps})");
            Assert.Less(jumpMaxFeet, 10.9f);
            Assert.Less(Feet, 10.9f, "did not land on the exit-1 ledge");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        // ---------- 3-2 (minimum 2, limit 2): solo, one echo, and each route's plan with the full budget ----------

        [UnityTest]
        public IEnumerator Room_3_2_Solo_DoorAndTrapdoorCloseWhenThePlayerLeavesA()
        {
            yield return StartRoom("3-2");
            var plate = PlateNear(1.5f);
            var trapdoor = Trapdoor();
            var door = VerticalDoor();

            yield return RunTo(1.5f, "plate a (x 1)");
            Assert.IsTrue(trapdoor.IsOpen && door.IsOpen, "the player on a opens A and T");
            yield return RunTo(12.5f, "under the trapdoor (x 8-17)");
            Assert.IsFalse(plate.IsActive);
            Assert.IsFalse(trapdoor.IsOpen, "T shut when the player left a");
            yield return JumpTracked(0, "solo jump into the closed trapdoor");
            Assert.Less(jumpMaxFeet, 4.1f, "the closed trapdoor is a ceiling at 5");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_3_2_OneEcho_FrozenHolder_TheOpenTrapdoorIsTooWideToJump([Values(0, 6, 12)] int holdSteps)
        {
            yield return StartRoom("3-2");
            var exit = new ExitHit(game);
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");

            // Loop 2: A is open for good; climb to the upper floor and take a running jump over T (x 8-17, 10 wide).
            // Under the ceiling (bottom 9) a full jump bumps it; shorter jumps are tried too.
            yield return Room3_2Up("loop 2");
            Hold(-1);
            yield return Until(() => X <= 18.45f, "the trapdoor's right edge (x 18) at full speed", 4f);
            Assert.AreEqual(6f, Feet, 0.1f, "running on the upper floor");
            yield return Hop(-1, holdSteps, $"running jump over the open trapdoor (hold {holdSteps})");
            Assert.Less(Feet, 5.5f, "fell through T into the lower corridor");
            Assert.IsFalse(completed);
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        [UnityTest]
        public IEnumerator Room_3_2_OneEcho_MidAirEcho_LeavesDoorAndTrapdoorShut()
        {
            yield return StartRoom("3-2");
            var trapdoor = Trapdoor();
            var door = VerticalDoor();

            // Loop 1: under T, jump and end the loop at the top of the jump: echo 1 freezes in the air.
            yield return RunTo(12.5f, "under the trapdoor");
            Hold(0);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded, "take-off", 0.3f);
            yield return Until(() => P.Velocity.y <= 0f, "the top of the jump", 1f);
            yield return EndLoopWithR("loop 1 ended mid-jump");
            var echo = EchoAt(0);
            yield return UntilEchoFrozen(0, "echo 1 to freeze in the air");
            float echoFeet = echo.Body.position.y - echo.BodySize.y * 0.5f;
            Assert.Greater(echoFeet, 3f, "echo 1 is frozen in the air under the trapdoor");

            // Loop 2: nobody holds a, so A and T stay shut; the mid-air echo's head is out of reach under the closed T.
            yield return RunTo(12.5f, "loop 2: under the mid-air echo");
            yield return JumpTracked(0, "jump at the mid-air echo's head");
            Assert.Less(jumpMaxFeet, 4.1f, "the jump stays below the echo's head and the closed trapdoor");
            Assert.IsFalse(door.IsOpen, "A shut");
            Assert.IsFalse(trapdoor.IsOpen, "T shut");
            yield return Until(() => Ctrl.Step > StepAt(6f), "6 s into loop 2", 6f);
            Assert.IsFalse(door.IsOpen || trapdoor.IsOpen, "A and T stay shut with no holder");
            Assert.IsFalse(completed);
        }

        // Full budget (2): a frozen holder keeps T open; echo 2 is frozen mid-air under T's left end, as high as a
        // player can still climb onto (head about 3.5). From its head the climb up through T toward the raised floor
        // (top 7) by exit 1 reaches about 6.1: short.
        [UnityTest]
        public IEnumerator Room_3_2_FullBudget_FrozenHolder_MidAirEchoUnderT_CannotReachTheRaisedFloor()
        {
            yield return StartRoom("3-2");
            var exit = new ExitHit(game);
            var trapdoor = Trapdoor();
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");

            // Loop 2: under T's left end (x 8), jump and end the loop on the way up at feet 2.35 or more.
            yield return RunTo(8.6f, "under T's left end (x 8)");
            Assert.IsTrue(trapdoor.IsOpen, "T open: echo 1 holds a");
            Hold(0);
            JumpKey(true);
            yield return Until(() => Feet >= 2.35f, "feet 2.35 on the way up", 1f);
            yield return EndLoopWithR("loop 2 ended mid-jump");
            var echo = EchoAt(1);
            yield return UntilEchoFrozen(1, "echo 2 to freeze in the air");
            float head = echo.Body.position.y + echo.BodySize.y * 0.5f;
            Assert.That(head, Is.InRange(3.3f, 3.62f), "echo 2's head is just within a floor jump's reach");

            // Loop 3: onto echo 2's head, then straight up through the open T and steer left toward the raised floor.
            yield return RunTo(8.6f, "loop 3: under echo 2");
            yield return UntilEchoFrozen(1, "loop 3: echo 2 frozen again");
            yield return Jump(0, "onto echo 2's head", float.NaN);
            Assert.AreEqual(head, Feet, 0.1f, "standing on echo 2's head");
            yield return JumpSteer(0, 5f, -1, "up through the open T, then left toward the raised floor (top 7)");
            Assert.Less(jumpMaxFeet, 7f, $"the climb reaches {jumpMaxFeet:F2} < 7");
            Assert.Less(Feet, 6.9f, "not on the raised floor");
            Assert.IsFalse(completed);
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        // A's plan (forged echo 1, honest holder echo 2; no echo left): from the upper floor's right end a running
        // jump at the shelf (top 9) peaks at about 8.64.
        [UnityTest]
        public IEnumerator Room_3_2_A_Plan_CannotReachExit2OnTheShelf([Values(0, 6, 12)] int holdSteps)
        {
            yield return StartRoom("3-2");
            var exit = new ExitHit(game);
            var plate = PlateNear(1.5f);
            yield return Room3_2Holder(plate, "loop 1 (forged echo 1)");
            yield return Room3_2Holder(plate, "loop 2 (honest holder, echo 2)");

            yield return Room3_2Up("loop 3");
            yield return RunTo(22f, "back along the upper floor for a run-up", 2f);
            Hold(1);
            yield return Until(() => X >= 27.4f, "the upper floor's right end at full speed", 2f);
            Assert.AreEqual(6f, Feet, 0.1f, "still on the upper floor");
            yield return Hop(1, holdSteps, $"running jump at the shelf (hold {holdSteps})");
            Assert.Less(jumpMaxFeet, 9f, $"peak {jumpMaxFeet:F2} < 9");
            Assert.Less(Feet, 8.9f, "did not land on the shelf");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        // B's plan (frozen holder, step echo at the upper floor's right end; no echo left): T is open for good, and a
        // running jump off its right edge toward the raised floor and exit 1 falls through.
        [UnityTest]
        public IEnumerator Room_3_2_B_Plan_CannotReachExit1([Values(0, 6, 12)] int holdSteps)
        {
            yield return StartRoom("3-2");
            var exit = new ExitHit(game);
            var trapdoor = Trapdoor();
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");
            yield return Room3_2Up("loop 2");
            yield return RunTo(27.5f, "loop 2: the upper floor's right end", 2f);
            yield return EndLoopWithR("loop 2: echo 2 at the upper floor's right end");

            yield return Room3_2Up("loop 3");
            Hold(-1);
            yield return Until(() => X <= 18.45f, "the trapdoor's right edge (x 18) at full speed", 4f);
            Assert.IsTrue(trapdoor.IsOpen, "T open for good: echo 1 holds a");
            yield return Hop(-1, holdSteps, $"running jump over the open trapdoor (hold {holdSteps})");
            Assert.Less(Feet, 5.5f, "fell through T into the lower corridor");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
            Assert.IsNull(exit.Symbol, "no real exit was used");
        }

        IEnumerator Room3_2Up(string who)
        {
            yield return JumpAt(1, 15.6f, 1f, float.NaN, who + ": hop the corridor bump (x 18-19, top 2)");
            yield return JumpAt(1, 26.4f, 1f, 3f, who + ": through door A onto the step (x 28, top 3)");
            yield return JumpAt(1, 28.45f, 3f, 5f, who + ": up onto the pillar (x 29-30, top 5)");
            yield return JumpAt(-1, 29.6f, 5f, 6f, who + ": left onto the upper floor's right end (x 27, top 6)");
        }

        IEnumerator Room3_2Holder(PressurePlate plate, string what)
        {
            yield return RunTo(1.5f, what + ": plate a (x 1)");
            Assert.IsTrue(plate.IsActive, what + ": standing on plate a");
            yield return Until(() => Ctrl.Step >= Mathf.RoundToInt(5f * Hz), what + ": hold a until 5 s", 5f);
            yield return RunTo(3f, what + ": step right off a");
            yield return EndLoopWithR(what);
        }

        Door Trapdoor()
        {
            foreach (var d in game.CurrentRoom.Doors)
            {
                var size = d.GetComponent<BoxCollider2D>().size;
                if (size.x > size.y) return d;
            }
            Assert.Fail("no trapdoor");
            return null;
        }
    }
}
