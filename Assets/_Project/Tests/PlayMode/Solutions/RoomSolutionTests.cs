using System.Collections;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Loop;
using Echoes.Player;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Which real exit the player left through (DECISIONS 2026-12-29: two real exits per room, route A -> exit 1 `X`,
    // route B -> exit 2 `O`): the symbol of the first exit whose PlayerExited fired.
    public sealed class ExitHit
    {
        public char? Symbol { get; private set; }

        public ExitHit(GameManager game)
        {
            foreach (var exit in game.CurrentRoom.Exits)
                if (!exit.IsFake) exit.PlayerExited += e => { if (Symbol == null) Symbol = e.Symbol; };
        }

        public override string ToString() => Symbol == null ? "no exit" : $"exit '{Symbol}'";
    }

    public class RoomSolutionTests : SolutionTestBase
    {
        // ---------- Chapter 1 ----------

        [UnityTest]
        public IEnumerator Room_1_1_IntendedSolution_Completes()
        {
            yield return StartRoom("1-1");

            yield return JumpAt(1, 6.6f, 1f, 2f, "hop the 1-tile step (x 8)");
            yield return JumpAt(1, 10.4f, 2f, 4f, "full-jump the 2-tile step (x 13)");
            yield return JumpAt(1, 15.3f, 4f, 4f, "jump the 3-wide pit (x 16-18)");
            Assert.IsTrue(game.Narrator.Room.HasFiredZone('Z'), "the pit edge (zone Z, x 15) fires on the way over");
            yield return UntilCompleted("the exit (x 25)", 3f);

            AssertCompleted(1, 0);
        }

        [UnityTest]
        public IEnumerator Room_1_2_IntendedSolution_Completes()
        {
            yield return StartRoom("1-2");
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

            AssertCompleted(2, 1);
        }

        // QA round 6 (2026-12-28): a first-timer holds Left until the wall stops them. Plate a is against the wall
        // (x 1), so "run into the wall" is "stand on the plate"; before, it was at x 2 and the wall stop (x ~1.4)
        // was off it, which wasted an echo on R.
        [UnityTest]
        public IEnumerator Room_1_2_HoldingLeftIntoTheWall_StandsOnThePlate()
        {
            yield return StartRoom("1-2");
            var plate = PlateNear(1.5f);
            yield return JumpAt(-1, 10.6f, 1f, float.NaN, "hop the 1-high bump (x 8-9)");
            yield return RunUntil(-1, () => X < 1.6f, "hold Left into the left wall");
            Hold(-1);
            yield return Steps(25);
            Hold(0);
            Assert.AreEqual(1f, Feet, 0.1f, "on the floor");
            Assert.IsTrue(plate.IsActive, "pressed against the wall = standing on plate a");
        }

        [UnityTest]
        public IEnumerator Room_1_3_IntendedSolution_Completes()
        {
            yield return StartRoom("1-3");
            var exit = new ExitHit(game);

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

            AssertCompleted(2, 1);
            Assert.AreEqual('X', exit.Symbol, "route A ends at exit 1 (X) on the ledge");
        }

        // Route A's plan (one echo at the wall foot) can't reach exit 2 on the tower: from the ledge, run back left
        // to the tower and jump at it.
        [UnityTest]
        public IEnumerator Room_1_3_A_Plan_CannotReachExit2OnTheTower()
        {
            yield return StartRoom("1-3");
            yield return RunUntil(1, () => X >= 15.5f, "the foot of the 3-tile wall (x 15)");
            yield return EndLoopWithR("loop 1 at the wall");

            yield return RunUntil(1, () => X >= 15.5f, "follow echo 1 to the wall");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the wall");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Jump(1, "full-jump onto the ledge", 4f);
            yield return RunUntil(-1, () => X <= 4.5f, "back left, against the tower (x 4)");
            yield return JumpTracked(-1, "jump at the tower (top 5)");
            Assert.Less(jumpMaxFeet, 4f, "far below the tower");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
        }

        [UnityTest]
        public IEnumerator Room_1_4_IntendedSolution_CatchesTheLie_AndCompletes()
        {
            yield return StartRoom("1-4");
            var exit = new ExitHit(game);
            var plateA = PlateNear(13.5f);
            var plateB = PlateNear(1.5f);
            var door = VerticalDoor();
            Assert.AreEqual(1, game.Ledger.ToldCount, "1-4 tells one lie");

            // Loop 1: run right onto plate a (x 13); A opens with one body on a (the tell). Press R.
            yield return RunTo(13.5f, "plate a (x 13)");
            Assert.IsTrue(plateA.IsActive, "standing on plate a");
            Assert.IsFalse(plateB.IsActive, "plate b is empty");
            Assert.IsTrue(door.IsOpen, "tell: door A opens with ONE body on a");
            yield return EndLoopWithR("loop 1 on plate a");

            // Loop 2: echo 1 holds a; run right through A along the tunnel to exit 1.
            Hold(1);
            yield return UntilCompleted("through door A (echo 1 on a) along the tunnel to exit 1 (x 26)", 6f);

            AssertCompleted(2, 1);
            Assert.AreEqual(1, game.Ledger.CaughtCount, "lie caught: echo 1 stood on a plate");
            Assert.AreEqual('X', exit.Symbol, "route A ends at exit 1 (X) in the tunnel");
        }

        // Route A's plan (one echo holding a) can't reach exit 2 on the shelf: the echo's head on a is the best step
        // (2 + 2.5 < 5: below the gallery, far below the shelf, top 7), and inside the open tunnel the roof keeps
        // every jump low.
        [UnityTest]
        public IEnumerator Room_1_4_A_Plan_CannotReachExit2OnTheShelf()
        {
            yield return StartRoom("1-4");
            yield return RunTo(13.5f, "plate a (x 13)");
            yield return EndLoopWithR("loop 1 on plate a");

            yield return RunTo(13.5f, "echo 1 on plate a");
            yield return UntilEchoFrozen(0, "echo 1 to freeze on a");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return JumpTracked(1, "full-jump right from echo 1's head");
            Assert.Less(jumpMaxFeet, 5f, "below the gallery (top 5)");
            yield return RunUntil(1, () => X >= 21.5f, "the floor left of the wall above door A (x 21)");
            yield return JumpTracked(0, "jump at the wall above the door (top 5)");
            Assert.Less(jumpMaxFeet, 5f, "the gallery is out of reach");
            yield return RunTo(24f, "into the tunnel through the open door (x 24)");
            yield return JumpTracked(0, "jump in the tunnel");
            Assert.Less(jumpMaxFeet, 3.1f, "the tunnel roof (bottom 4) keeps the jump low");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
        }

        // QA round 6 (2026-12-28): plate b sits against the alcove's back wall (x 1), so a believer who climbs to b
        // and holds Left into the wall stands on it. The believer path (echo on a, echo on b, walk through) still
        // completes with 2/2 echoes.
        [UnityTest]
        public IEnumerator Room_1_4_Believer_HoldingLeftIntoTheAlcoveWall_StandsOnB_AndStillCompletes()
        {
            yield return StartRoom("1-4");
            var exit = new ExitHit(game);
            var plateA = PlateNear(13.5f);
            var plateB = PlateNear(1.5f);

            // Loop 1: echo 1 on a.
            yield return RunTo(13.5f, "plate a (x 13)");
            Assert.IsTrue(plateA.IsActive, "standing on plate a");
            yield return EndLoopWithR("loop 1 on plate a");

            // Loop 2: climb onto b's ledge (x 1-4, top 3), hold Left into the alcove's back wall: on b. Press R.
            yield return JumpAt(-1, 6.6f, 1f, 3f, "jump onto b's ledge (top 3)");
            yield return RunUntil(-1, () => X < 1.6f, "hold Left into the alcove's back wall");
            Hold(-1);
            yield return Steps(25);
            Hold(0);
            Assert.AreEqual(3f, Feet, 0.1f, "on b's ledge");
            Assert.IsTrue(plateB.IsActive, "pressed against the wall = standing on plate b");
            yield return EndLoopWithR("loop 2 on plate b");

            // Loop 3: echoes on a and b; walk through A to exit 1.
            Hold(1);
            yield return UntilCompleted("through door A (echo 1 on a) to exit 1 (x 26)", 8f);
            AssertCompleted(3, 2);
            Assert.AreEqual('X', exit.Symbol, "the believer ends at exit 1 (X)");
        }

        // ---------- Chapter 2 ----------

        [UnityTest]
        public IEnumerator Room_2_1_IntendedSolution_CatchesTheLie_AndCompletes()
        {
            yield return StartRoom("2-1");
            var exit = new ExitHit(game);
            Assert.AreEqual(1, game.Ledger.ToldCount, "2-1 tells one lie");

            // Loop 1: run right across the striped floor to the foot of the pillar (x 18), press R.
            yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar across the stripes (x 18)");
            yield return EndLoopWithR("loop 1 on the stripes");

            // Loop 2: follow echo 1 (it survives the stripes), jump on its head, full-jump onto the pillar,
            // run right, drop, enter the exit.
            yield return RunUntil(1, () => X >= 18.5f, "follow echo 1 to the pillar");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the pillar, on the stripes");
            Assert.AreEqual(18.6f, EchoAt(0).Body.position.x, 0.1f, "echo 1 stands at the foot of the pillar");
            Assert.AreEqual(1, game.Ledger.CaughtCount, "lie caught: echo 1 walked over the stripes");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Jump(1, "full-jump from the head onto the pillar (3 tiles)", 4f);
            Hold(1);
            yield return UntilCompleted("run right, drop, exit 1 (x 28)", 3f);

            AssertCompleted(2, 1);
            Assert.AreEqual('X', exit.Symbol, "route A ends at exit 1 (X) behind the pillar");
        }

        // Route A's plan (one echo at the pillar foot) can't reach exit 2 on the upper-left ledge: from the echo's head
        // the platform's nearest point (its right end, x 11-13) is out of reach, and from the floor the ledge (top 6)
        // is far too high.
        [UnityTest]
        public IEnumerator Room_2_1_A_Plan_CannotReachExit2OnTheLedge()
        {
            yield return StartRoom("2-1");
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();
            yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar across the stripes (x 18)");
            yield return EndLoopWithR("loop 1 on the stripes");

            yield return RunUntil(1, () => X >= 18.5f, "follow echo 1 to the pillar");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the pillar");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Until(() => platform.position.x >= 12.45f, "the platform back at its right end (x 11-13, 8 s)", 8f);
            yield return JumpTracked(-1, "full-jump left from echo 1's head toward the platform");
            Assert.AreEqual(1f, Feet, 0.1f, "fell short of the platform, back on the stripes");
            yield return RunUntil(-1, () => X <= 5.6f, "left, under the upper-left ledge's edge (x 5)");
            yield return JumpTracked(-1, "jump at the ledge (top 6)");
            Assert.Less(jumpMaxFeet, 6f, "the ledge is out of reach from the floor");
            Assert.IsFalse(completed, "exit 2 is out of reach on route A's plan");
        }

        [UnityTest]
        public IEnumerator Room_2_1_Believer_StandingOnThePlatformIsSafe_AFullJumpIntoTheSpikesKills()
        {
            yield return StartRoom("2-1");
            var platform = game.CurrentRoom.Platforms[0];
            LoopEndReason? reason = null;
            Ctrl.LoopEnded += (r, created) => reason = r;
            yield return Until(() => Ctrl.Step >= Ctrl.MinLoopSteps, "the minimum loop length", 2f);

            // Setup, not input: put the player on the platform (the believer's echo step is not the point here).
            var top = platform.GetComponent<Rigidbody2D>().position + new Vector2(0f, platform.Size.y * 0.5f);
            P.ResetTo(top + new Vector2(0f, PlayerController.BodySize.y * 0.5f + 0.02f));
            yield return Until(() => P.IsGrounded, "landing on the platform", 0.5f);

            // Standing under the spikes is safe (head at 5, spikes from 7), also while the platform moves.
            yield return Steps(50);
            Assert.IsFalse(P.IsDead, "standing on the platform under the spikes");
            Assert.AreEqual(4f, Feet, 0.1f, "riding the platform (top 4)");
            Assert.IsNull(reason, "no loop end while standing");

            // A full jump from the platform reaches the spikes (head 5 + 2.5 = 7.5 > 7).
            failOnDeath = false;
            expectedLoop = 2;
            JumpKey(true);
            yield return Until(() => reason != null, "the full jump into the ceiling spikes to kill", 1.5f);
            Assert.AreEqual(LoopEndReason.Death, reason, "the spikes kill");
        }

        [UnityTest]
        public IEnumerator Room_2_3_IntendedSolution_Completes()
        {
            yield return StartRoom("2-3");
            yield return PlayRoom2_3Solution(echoIndex: 0, loop: 1);

            AssertCompleted(2, 1);
            // The skeptic never sends an echo into the fake EXIT, so the 2-3 lie is not caught on this path.
            Assert.AreEqual(0, game.Ledger.CaughtCount, "the intended (skeptic) path does not catch the fake-exit lie");
        }

        // A first-timer stops the step echo next to the lift, typically by the rail (x 8-9). The working range is echo
        // centre x 7.6-9.8 (lift's right edge x 7; a standing full jump to top 4 travels 2.54 tiles): both edges and
        // the middle are tried. QA 2026-12-28: x 8.1 (under the old 3-wide lift's edge) and x 7.4 (touching the 2-wide
        // lift's edge) failed.
        [UnityTest]
        public IEnumerator Room_2_3_A_AnyNaturalStepEchoStop_Works([Values(7.6f, 8.1f, 8.5f, 9.5f, 9.8f)] float stopX)
        {
            yield return StartRoom("2-3");
            yield return PlayRoom2_3Solution(echoIndex: 0, loop: 1, stopX: stopX);
            AssertCompleted(2, 1);
        }

        // Zone Z (x 26, y 7-8) starts 1 tile right of plate a (x 24): standing anywhere on a, even its right half,
        // never fires it; walking on toward the fake EXIT (x 27-28) does (QA 2026-12-28).
        [UnityTest]
        public IEnumerator Room_2_3_ZoneZ_NotOnPlateA_ButOnTheWayToTheFakeExit()
        {
            yield return StartRoom("2-3");
            var room = game.Narrator.Room;
            var plate = PlateNear(24.5f);
            game.Player.ResetTo(new Vector2(24.9f, 7.5f));
            yield return Steps(25);
            Assert.IsTrue(plate.IsActive, "standing on plate a's right half");
            Assert.AreEqual(7f, Feet, 0.1f, "on the ledge");
            Assert.IsFalse(room.HasFiredZone('Z'), "standing on plate a never fires zone Z");
            yield return RunTo(26.2f, "walk on toward the fake EXIT, short of it", 2f);
            Assert.IsTrue(room.HasFiredZone('Z'), "walking on toward the fake EXIT fires zone Z");
            Assert.IsFalse(completed);
        }

        [UnityTest]
        public IEnumerator Room_2_3_BelieverPath_FakeExitFirst_CatchesTheLie_AndCompletes()
        {
            yield return StartRoom("2-3");
            Assert.AreEqual(1, game.Ledger.ToldCount, "2-3 tells one lie");

            // Loop 1: the climb (step 1, the shuttle over the spike pit, step 2, the ledge), then walk on into the
            // fake EXIT (x 27-28): the player vanishes and the loop ends without completing the room.
            yield return ClimbRoom2_3("loop 1");
            Hold(1);
            expectedLoop = 2;
            yield return Until(() => LoopNumber == 2, "the fake EXIT to end the loop", 3f);
            ReleaseAll();
            Assert.IsFalse(completed, "the fake EXIT does not complete the room");
            Assert.AreEqual(1, game.Loop.EchoesUsed);

            // Loops 2 and 3: the intended solution with the step echo as echo 2. Echo 1 climbs into the fake
            // EXIT in loop 3 and vanishes: lie caught.
            yield return PlayRoom2_3Solution(echoIndex: 1, loop: 2);

            AssertCompleted(3, 2);
            Assert.AreEqual(1, game.Ledger.CaughtCount, "lie caught: echo 1 vanished in the fake EXIT");
        }

        // Loop `loop`: record the step echo just right of the lift (centre stopX); next loop: echo head, lift at its
        // low point, ride, over wall x 4.
        IEnumerator PlayRoom2_3Solution(int echoIndex, int loop, float stopX = 8.5f)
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

            // Ride it up; from lift top >= 6 a full jump left clears wall x 4 (top 8); drop into the pocket, X.
            yield return Until(() => Ctrl.Step > lowStep && LiftTop(lift) >= 6.5f, "the lift to rise to top 6.5", 4f);
            Assert.AreEqual(LiftTop(lift), Feet, 0.1f, "rode the lift up");
            yield return Jump(-1, "full-jump left from the rising lift over wall x 4", float.NaN);
            Hold(-1);
            yield return UntilCompleted("the real exit X in the pocket (x 1-2)", 3f);
        }

        // ---------- Chapter 3 ----------

        [UnityTest]
        public IEnumerator Room_3_1_IntendedSolution_CatchesTheDialogLie_AndCompletes()
        {
            yield return StartRoom("3-1");
            var exit = new ExitHit(game);
            Assert.AreEqual(1, game.CurrentRoom.CloseButtons.Count);
            int closeTouches = 0;
            game.CurrentRoom.CloseButtons[0].PlayerTouched += () => closeTouches++;

            // Loop 1: the route to the title bar's left end (x 9), press R.
            yield return Room3_1Route();
            yield return EndLoopWithR("loop 1 on the title bar");

            // Loop 2: same route; echo 1 freezes at the left end. Jump on its head (feet 9), full-jump left onto
            // the exit ledge (top 11), enter X.
            yield return Room3_1Route();
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the title bar's left end");
            yield return Jump(0, "jump onto echo 1's head (feet 9)", 9f);
            yield return Jump(-1, "full-jump left onto the exit ledge (top 11)", 11f);
            Hold(-1);
            yield return UntilCompleted("the exit (x 2-3)", 3f);

            AssertCompleted(2, 1);
            Assert.AreEqual('X', exit.Symbol, "route A ends at exit 1 (X) on the upper-left ledge");
            Assert.AreEqual(0, closeTouches, "the solution never touches CLOSE GAME");
            Assert.AreEqual(1, game.Ledger.CaughtCount, "the crash-dialog lie is caught (echo 1 on the title bar)");
        }

        IEnumerator Room3_1Route()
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

        [UnityTest]
        public IEnumerator Room_3_2_IntendedSolution_CatchesTheForgery_AndCompletes()
        {
            yield return StartRoom("3-2");
            Assert.AreEqual(1, game.Ledger.ToldCount, "3-2 tells one lie");
            var plate = PlateNear(1.5f);

            // Loop 1: the naive holder (becomes the forged echo 1).
            yield return Room3_2Holder(plate, "loop 1 (naive holder, forged echo 1)");
            // Loop 2: the same holder again: echo 2 is honest. Echo 1 steps off a at 2.5 s (the player holds a).
            yield return Room3_2Holder(plate, "loop 2 (honest holder, echo 2)");

            // Loop 3: run to A (open: echo 2 on a), climb step and pillar, run left on the upper floor; echo 2 left
            // a at about 5 s, so T is closed. Echo 1 left a at 2.5 s while echo 2 was on it: lie caught.
            yield return JumpAt(1, 8f, 1f, 3f, "hop onto the block under the trapdoor (x 10-11, top 3)");
            yield return JumpAt(1, 15.6f, 1f, float.NaN, "hop the corridor bump (x 18-19, top 2)");
            yield return JumpAt(1, 26.4f, 1f, 3f, "through door A onto the step (x 28, top 3)");
            yield return JumpAt(1, 28f, 3f, 5f, "up onto the pillar (x 29-30, top 5)");
            yield return JumpAt(-1, 30.2f, 5f, 6f, "jump left onto the upper floor (top 6)");
            yield return JumpAt(-1, 7.6f, 6f, float.NaN, "across the closed trapdoor T, hop the upper bump (x 5-6, top 7)");
            Hold(-1);
            yield return Until(() => completed || Feet < 5.5f, "the exit (x 2-3)", 3f);
            Assert.IsTrue(completed, $"fell through the trapdoor T at x {X:F2} (step {Ctrl.Step})");

            AssertCompleted(3, 2);
            Assert.AreEqual(1, game.Ledger.CaughtCount, "lie caught: echo 2 was on a when forged echo 1 left it");
        }

        // Stand on plate a (x 1) from about 0.5 s to 5 s, step right off it, press R.
        IEnumerator Room3_2Holder(PressurePlate plate, string what)
        {
            yield return RunTo(1.5f, what + ": plate a (x 1)");
            Assert.IsTrue(plate.IsActive, what + ": standing on plate a");
            yield return Until(() => Ctrl.Step >= Mathf.RoundToInt(5f * Hz), what + ": hold a until 5 s", 5f);
            yield return RunTo(3f, what + ": step right off a");
            Assert.IsFalse(plate.IsActive, what + ": nobody on plate a after the holder left");
            yield return EndLoopWithR(what);
        }

        // Not the intended stance but the natural one: the holder runs left into the wall (x 1, centre 1.4).
        // The forgery moves echo 1 two tiles right (centre about 3.4, well clear of the plate's right edge 2.0); it must
        // still count as off plate a, or a forged echo 1 holds A and T open forever.
        [UnityTest]
        public IEnumerator Room_3_2_HolderAgainstTheWall_ForgedEcho1StillLeavesPlateA()
        {
            yield return StartRoom("3-2");
            var plate = PlateNear(1.5f);

            yield return RunUntil(-1, () => X <= 1.45f, "plate a, pressed against the left wall");
            Assert.IsTrue(plate.IsActive, "standing on plate a");
            yield return Until(() => Ctrl.Step >= Mathf.RoundToInt(5f * Hz), "hold a until 5 s", 5f);
            yield return RunTo(4f, "step right off a");
            yield return EndLoopWithR("loop 1 (holder against the wall)");

            // Loop 2: stay away from a; after the step-off (2.5 s + a 1-tile walk) echo 1 must be off a.
            var echo = EchoAt(0);
            yield return Until(() => Ctrl.Step >= Mathf.RoundToInt(3.5f * Hz), "3.5 s into loop 2", 4f);
            Debug.Log($"[Solutions] 3-2 forged echo 1 at x {echo.Body.position.x:F3} after the step-off");
            Assert.IsFalse(plate.State.Contains(echo.Body), $"forged echo 1 (x {echo.Body.position.x:F3}) still counts as on plate a");
            Assert.IsFalse(plate.IsActive, "plate a released");
        }

        [UnityTest]
        public IEnumerator Room_3_4_Disobey_MoveRight_WallOpens_WalkTheCorridor_YouChose()
        {
            yield return StartRoom("3-4");
            var final = game.Final;
            Assert.IsNotNull(final, "3-4 runs as the final room");
            var wall = game.CurrentRoom.CrackedWalls[0];
            Assert.IsFalse(wall.IsPassable);

            // Hold right: input only moves the player once the move detector has armed; the first move disobeys.
            Hold(1);
            yield return Until(() => final.Choice.Current != FinalChoice.State.Countdown, "the move to count", 3f);
            Assert.AreEqual(FinalChoice.State.Disobeyed, final.Choice.Current);
            Assert.IsTrue(wall.IsPassable, "the cracked wall opens");

            // Keep walking right: through the wall and the white corridor to its end.
            yield return Until(() => X >= final.CorridorStartX + 0.5f, "walking through the cracked wall", 5f);
            yield return Until(() => final.View.EndingTextVisible, "the corridor's end (x 46)", 5f);
            Hold(0);
            Assert.AreEqual("You chose.", final.View.EndingText);
            Assert.AreEqual(FinalChoice.State.Disobeyed, final.Choice.Current, "still the disobey ending");
        }
    }
}
