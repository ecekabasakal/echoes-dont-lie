using System.Collections;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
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

        // ---------- 3-2 (minimum 2): solo and one echo ----------

        [UnityTest]
        public IEnumerator Room_3_2_Solo_DoorAndTrapdoorCloseWhenThePlayerLeavesA()
        {
            yield return StartRoom("3-2");
            var plate = PlateNear(1.5f);
            var trapdoor = Trapdoor();
            var door = VerticalDoor();

            yield return RunTo(1.5f, "plate a (x 1)");
            Assert.IsTrue(trapdoor.IsOpen && door.IsOpen, "the player on a opens A and T");
            yield return JumpAt(1, 8f, 1f, 3f, "jump onto the block under T");
            Assert.IsFalse(plate.IsActive);
            Assert.IsFalse(trapdoor.IsOpen, "T shut when the player left a");
            yield return JumpTracked(0, "solo jump from the block into the closed trapdoor");
            Assert.Less(jumpMaxFeet, 4.1f, "the closed trapdoor is a ceiling at 5");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_3_2_OneEcho_FrozenHolder_TheBlockAloneFallsShort()
        {
            yield return StartRoom("3-2");
            var trapdoor = Trapdoor();
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");

            yield return JumpAt(1, 8f, 1f, 3f, "jump onto the block");
            yield return RunTo(10.7f, "the block's left half");
            Assert.IsTrue(trapdoor.IsOpen, "T open: echo 1 holds a");
            yield return JumpSteer(0, 5.4f, -1, "straight up into the open trapdoor, then left");
            Assert.Less(jumpMaxFeet, 6f, "3 + 2.5 < 6: the block alone does not reach the upper floor");
            Assert.Less(Feet, 5.9f, "did not land on the upper floor");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_3_2_OneEcho_FrozenHolder_TheOpenTrapdoorIsTooWideToJump()
        {
            yield return StartRoom("3-2");
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");

            // Loop 2: A is open for good; climb to the upper floor and take a full running jump over T (x 10-15).
            yield return JumpAt(1, 8f, 1f, 3f, "hop onto the block");
            yield return JumpAt(1, 15.6f, 1f, float.NaN, "hop the corridor bump (x 18-19, top 2)");
            yield return JumpAt(1, 26.4f, 1f, 3f, "through door A onto the step");
            yield return JumpAt(1, 28f, 3f, 5f, "up onto the pillar");
            yield return JumpAt(-1, 30.2f, 5f, 6f, "jump left onto the upper floor");
            Hold(-1);
            yield return Until(() => X <= 16.5f, "the trapdoor's right edge (x 16)", 4f);
            Assert.AreEqual(6f, Feet, 0.1f, "running on the upper floor");
            yield return JumpTracked(-1, "running jump over the open trapdoor (6 wide)");
            Assert.Less(Feet, 5f, "fell through T into the lower corridor");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_3_2_OneEcho_MidAirEcho_LeavesDoorAndTrapdoorShut()
        {
            yield return StartRoom("3-2");
            var trapdoor = Trapdoor();
            var door = VerticalDoor();

            // Loop 1: on the block, jump and end the loop at the top of the jump: echo 1 freezes in the air.
            yield return JumpAt(1, 8f, 1f, 3f, "jump onto the block");
            yield return RunTo(10.7f, "the block's left half");
            Hold(0);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded, "take-off", 0.3f);
            yield return Until(() => P.Velocity.y <= 0f, "the top of the jump", 1f);
            yield return EndLoopWithR("loop 1 ended mid-jump");
            var echo = EchoAt(0);
            yield return UntilEchoFrozen(0, "echo 1 to freeze in the air");
            float echoFeet = echo.Body.position.y - echo.BodySize.y * 0.5f;
            Assert.Greater(echoFeet, 3.5f, "echo 1 is frozen in the air above the block");

            // Loop 2: nobody holds a, so A and T stay shut; the mid-air echo's head is up against the closed T.
            yield return JumpAt(1, 8f, 1f, 3f, "loop 2: jump onto the block");
            yield return RunTo(10.7f, "loop 2: under the mid-air echo");
            yield return JumpTracked(0, "jump at the mid-air echo's head");
            Assert.Less(jumpMaxFeet, 4.1f, "the closed trapdoor stops the jump below the echo's head");
            Assert.IsFalse(door.IsOpen, "A shut");
            Assert.IsFalse(trapdoor.IsOpen, "T shut");
            yield return Until(() => Ctrl.Step > StepAt(6f), "6 s into loop 2", 6f);
            Assert.IsFalse(door.IsOpen || trapdoor.IsOpen, "A and T stay shut with no holder");
            Assert.IsFalse(completed);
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
