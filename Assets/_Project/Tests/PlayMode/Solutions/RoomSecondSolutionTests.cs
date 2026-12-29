using System.Collections;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Solution B of every room that has one (DECISIONS 2026-12-27, Q31; docs/LEVELS.md and the room files'
    // comment blocks), the 1-1 spike pit and 3-4's second ending, played with real keyboard input and physics like
    // RoomSolutionTests (solution A). Coordinates are world units: tile column x spans x..x+1, feet = row top.
    public class RoomSecondSolutionTests : SolutionTestBase
    {
        static int StepAt(float seconds) => Mathf.RoundToInt(seconds * Hz);

        // ---------- 1-1: learn "this kills" ----------

        [UnityTest]
        public IEnumerator Room_1_1_FallingIntoTheSpikePit_Kills_AndRestartsTheLoop()
        {
            yield return StartRoom("1-1");
            Assert.AreEqual(1, game.CurrentRoom.Hazards.Count, "the pit spikes");
            Assert.IsTrue(game.CurrentRoom.Hazards[0].IsLethal, "the pit spikes are real");
            Assert.AreEqual(0, game.Ledger.ToldCount, "the spikes warning is a true claim, not a lie");
            LoopEndReason? reason = null;
            Ctrl.LoopEnded += (r, created) => reason = r;

            yield return JumpAt(1, 6.6f, 1f, 2f, "hop the 1-tile step (x 8)");
            yield return JumpAt(1, 10.4f, 2f, 4f, "full-jump the 2-tile step (x 13)");

            // Walk off the rim into the pit without jumping.
            failOnDeath = false;
            expectedLoop = 2;
            Hold(1);
            yield return Until(() => reason != null, "falling onto the pit spikes (x 16-18) to kill", 3f);
            Hold(0);
            Assert.AreEqual(LoopEndReason.Death, reason, "the spikes kill");
            Assert.IsTrue(game.Narrator.Room.HasFiredZone('Z'), "walking in crosses the pit edge (zone Z, x 15)");
            yield return Until(() => LoopNumber == 2, "the loop to restart", 3f);
            yield return Steps(2);

            Assert.AreEqual(0, game.Loop.EchoesUsed, "1-1 makes no echoes (maxEchoes 0)");
            Assert.IsFalse(P.IsDead, "alive again in the new loop");
            Assert.AreEqual(LevelLoader.SpawnPosition(def).x, X, 0.1f, "back at the spawn");
            Assert.IsFalse(completed);
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.FirstDeath), "the narrator reacts to the first death");

            // The room is still solvable in the new loop (solution A).
            failOnDeath = true;
            yield return JumpAt(1, 6.6f, 1f, 2f, "loop 2: hop the 1-tile step");
            yield return JumpAt(1, 10.4f, 2f, 4f, "loop 2: full-jump the 2-tile step");
            yield return JumpAt(1, 15.3f, 4f, 4f, "loop 2: jump over the spike pit");
            yield return UntilCompleted("the exit (x 25)", 3f);
            AssertCompleted(2, 0);
        }

        // ---------- 1-3: B, the tower (a stack of 2 echoes) ----------

        [UnityTest]
        public IEnumerator Room_1_3_B_StackTwoEchoes_ToTheTowerExit()
        {
            yield return StartRoom("1-3");
            var exit = new ExitHit(game);

            // Loop 1: echo 1 against the tower (x 1-3, top 5).
            yield return RunUntil(-1, () => X <= 4.5f, "against the tower (x 4)");
            yield return EndLoopWithR("loop 1: echo 1 at the tower");

            // Loop 2: onto echo 1's head; echo 2 is recorded standing on it.
            yield return RunUntil(-1, () => X <= 4.5f, "echo 1 at the tower");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the tower");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            // Loop 3: wait right of the stack, running jump left at it: the tower stops you over the stack and you
            // land on echo 2's head (top 3). Full-jump left onto the tower (top 5) into the exit.
            yield return RunTo(8.5f, "a run-up spot right of the stack");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            Assert.AreEqual(3f, EchoAt(1).Body.position.y + EchoAt(1).BodySize.y * 0.5f, 0.1f, "echo 2's head is at 3");
            yield return JumpAt(-1, 7f, 1f, 3f, "running jump left onto echo 2's head (top 3)");
            yield return Jump(-1, "full-jump left onto the tower (top 5)", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 2 on the tower (x 2)", 2f);

            AssertCompleted(3, 2);
            Assert.AreEqual('O', exit.Symbol, "route B ends at exit 2 (O) on the tower");
        }

        // Route B's plan (a stack of 2 at the tower) can't reach exit 1 on the ledge: from the top of the stack run
        // right to the 3-tile wall and jump at it.
        [UnityTest]
        public IEnumerator Room_1_3_B_Plan_CannotReachExit1OnTheLedge()
        {
            yield return StartRoom("1-3");
            yield return RunUntil(-1, () => X <= 4.5f, "against the tower (x 4)");
            yield return EndLoopWithR("loop 1: echo 1 at the tower");
            yield return RunUntil(-1, () => X <= 4.5f, "echo 1 at the tower");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the tower");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            yield return RunUntil(-1, () => X <= 4.5f, "inside the stack at the tower");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            yield return Jump(0, "onto echo 2's head (top 3)", 3f);
            yield return JumpTracked(1, "full-jump right off the stack");
            yield return RunUntil(1, () => X >= 15.5f, "the foot of the 3-tile wall (x 15)");
            yield return JumpTracked(1, "jump at the wall (top 4)");
            Assert.Less(jumpMaxFeet, 4f, "the ledge is out of reach from the floor");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
        }

        // ---------- 1-4: B, climb over the door (a stack of 2 echoes, no plate) ----------

        [UnityTest]
        public IEnumerator Room_1_4_B_StackTwoEchoesAtTheDoor_ClimbOverIt()
        {
            yield return StartRoom("1-4");
            var exit = new ExitHit(game);
            var door = VerticalDoor();

            // Loop 1: run right against door A, press R.
            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            Assert.IsFalse(door.IsOpen, "A is closed");
            yield return EndLoopWithR("loop 1: echo 1 at the door");

            // Loop 2: onto echo 1's head, press R: echo 2 stands on echo 1.
            yield return RunUntil(1, () => X >= 21.5f, "echo 1 at the door");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the door");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            // Loop 3: wait left of the stack, running jump right at it: the door stops you over the stack and you
            // land on echo 2's head (top 3). Full-jump right onto the gallery (top 5), back to its left end, full-jump
            // left up onto the shelf (top 7) into exit 2.
            yield return RunTo(17.5f, "a run-up spot left of the stack");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            yield return JumpAt(1, 19f, 1f, 3f, "running jump right onto echo 2's head (top 3)");
            Assert.IsFalse(door.IsOpen, "A is still closed: B uses no plate");
            yield return Jump(1, "full-jump right onto the gallery over the tunnel (top 5)", 5f);
            Hold(-1);
            yield return Until(() => X <= 22.6f, "run back to the gallery's left end (x 22)", 2f);
            yield return Jump(-1, "full-jump left up onto the shelf (top 7)", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 2 on the shelf (x 17)", 3f);

            AssertCompleted(3, 2);
            Assert.AreEqual('O', exit.Symbol, "route B ends at exit 2 (O) on the shelf");
        }

        // Review 2026-12-29 (accepted by the lead): exit 2 also works with ONE echo frozen mid-air at the door. Loop 1:
        // a short hop at door A and R near its top; loop 2: onto that echo's head from the floor, the gallery, the
        // shelf. Still route B (steps at the door, nothing on a).
        [UnityTest]
        public IEnumerator Room_1_4_B_OneMidAirEcho_ReachesO()
        {
            yield return StartRoom("1-4");
            var exit = new ExitHit(game);

            // Loop 1: against the door, a short hop (jump released right after take-off), R near its top.
            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            yield return Until(() => Ctrl.Step >= Ctrl.MinLoopSteps, "the minimum loop length", 2f);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded, "hop take-off", 0.3f);
            yield return Steps(1);
            JumpKey(false); // jump cut: the hop tops out at about feet 2, head 3 (reachable from the floor: 3.5)
            yield return Until(() => P.Velocity.y <= 0.5f, "near the hop's top", 1f);
            yield return EndLoopWithR("loop 1: echo 1 frozen mid-air at the door");

            // Loop 2: under the frozen echo, jump straight up onto its head, then the gallery and the shelf.
            yield return RunUntil(1, () => X >= 21.5f, "under echo 1 at the door");
            yield return UntilEchoFrozen(0, "echo 1 to freeze mid-air");
            yield return Jump(0, "jump onto the mid-air echo's head", float.NaN);
            Assert.That(Feet, Is.InRange(2.6f, 3.5f), "standing on the mid-air echo's head");
            yield return Jump(1, "full-jump right onto the gallery (top 5)", 5f);
            Hold(-1);
            yield return Until(() => X <= 22.6f, "run back to the gallery's left end (x 22)", 2f);
            yield return Jump(-1, "full-jump left up onto the shelf (top 7)", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 2 on the shelf (x 17)", 3f);

            AssertCompleted(2, 1);
            Assert.AreEqual('O', exit.Symbol, "one mid-air echo reaches exit 2 (O)");
        }

        // Route B's plan (a stack of 2 at the door, nothing on a) can't reach exit 1 in the tunnel: from the gallery
        // (the highest point near it) the roof and the right wall close the tunnel, and back on the floor door A is
        // shut.
        [UnityTest]
        public IEnumerator Room_1_4_B_Plan_CannotReachExit1InTheTunnel()
        {
            yield return StartRoom("1-4");
            var door = VerticalDoor();
            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            yield return EndLoopWithR("loop 1: echo 1 at the door");
            yield return RunUntil(1, () => X >= 21.5f, "echo 1 at the door");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the door");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            yield return RunUntil(1, () => X >= 21.5f, "inside the stack at the door");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            yield return Jump(0, "onto echo 2's head (top 3)", 3f);
            yield return Jump(1, "full-jump right onto the gallery (top 5)", 5f);
            yield return RunUntil(1, () => X >= 28.5f, "the gallery's right end (x 28)");
            Assert.AreEqual(5f, Feet, 0.1f, "still on the gallery: the roof and the right wall close the tunnel");
            yield return RunUntil(-1, () => Feet < 1.1f, "back left, off the gallery onto the floor");
            yield return RunUntil(1, () => X >= 21.5f, "against door A again (x 21)");
            Assert.IsFalse(door.IsOpen, "A is shut: nothing holds a");
            Assert.Less(X, 22f, "still left of the door");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
        }

        // ---------- 2-1: B, the believer's route: the platform up to the upper-left ledge (never touches the stripes) ----------

        [UnityTest]
        public IEnumerator Room_2_1_B_FromThePlatformsLeftEnd_ToTheUpperLeftLedge()
        {
            yield return StartRoom("2-1");
            var exit = new ExitHit(game);
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();
            Assert.AreEqual(12.5f, game.CurrentRoom.Platforms[0].Path.Start.x, 0.05f, "the platform starts at x 11-13");

            // Loop 1: step echo at x 5 on the left floor.
            yield return RunTo(5.5f, "x 5 on the left floor");
            yield return EndLoopWithR("loop 1: step echo at x 5");

            // Loop 2: on its head, wait for the platform's left end (x 7-9 at 4 s), full-jump right onto it.
            yield return RunTo(5.5f, "the step echo at x 5");
            yield return UntilEchoFrozen(0, "the step echo to freeze at x 5");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Until(() => platform.position.x <= 9.4f, "the platform nearing its left end", 5f);
            Assert.Less(Ctrl.Step, StepAt(4f), "jumping while the platform still comes left");
            yield return Jump(1, "full-jump right onto the platform", float.NaN);
            Hold(0);
            Assert.AreEqual(4f, Feet, 0.1f, $"landed on the platform (x {X:F2}, platform x {platform.position.x:F2})");

            // Walk to its left edge (x 7, clear of the spikes from x 8) and full-jump left into the niche.
            Hold(-1);
            yield return Until(() => X <= platform.position.x - 0.9f, "run to the platform's left edge", 2f);
            Assert.AreEqual(4f, Feet, 0.1f, "still on the platform");
            yield return Jump(-1, "full-jump left onto the upper-left ledge (top 6)", 6f);
            Hold(-1);
            yield return UntilCompleted("walk left into exit 2 (x 1-2)", 3f);

            AssertCompleted(2, 1);
            Assert.AreEqual('O', exit.Symbol, "route B ends at exit 2 (O) on the upper-left ledge");
            Assert.AreEqual(0, game.Ledger.CaughtCount, "B never touches the stripes: the lie is not caught");
        }

        // Route B's plan (the step echo at x 5 and the platform) can't reach exit 1. The highest point B gives near the
        // pillar is the platform's right end (x 11-13, top 4): a full jump right from its edge toward the pillar
        // (5 tiles away) runs into the ceiling spikes or falls short onto the stripes.
        [UnityTest]
        public IEnumerator Room_2_1_B_Plan_CannotReachExit1BehindThePillar()
        {
            yield return StartRoom("2-1");
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();
            yield return RunTo(5.5f, "x 5 on the left floor");
            yield return EndLoopWithR("loop 1: step echo at x 5");

            yield return RunTo(5.5f, "the step echo at x 5");
            yield return UntilEchoFrozen(0, "the step echo to freeze at x 5");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            yield return Until(() => platform.position.x <= 9.4f, "the platform nearing its left end", 5f);
            yield return Jump(1, "full-jump right onto the platform", float.NaN);
            Hold(0);
            Assert.AreEqual(4f, Feet, 0.1f, "on the platform");
            yield return Until(() => platform.position.x >= 12.4f, "ride to the platform's right end (x 11-13)", 5f);
            Assert.AreEqual(4f, Feet, 0.1f, "rode the platform");

            bool died = false;
            Ctrl.LoopEnded += (r, created) => { if (r == LoopEndReason.Death) died = true; };
            failOnDeath = false;
            expectedLoop = 0;
            Hold(1);
            yield return Until(() => X >= platform.position.x + 1.0f, "run to the platform's right edge", 2f);
            yield return JumpTracked(1, "full-jump right from the platform's edge toward the pillar (top 4)");
            Assert.IsTrue(died || Feet < 1.1f, $"killed by the spikes or fell short onto the stripes ({X:F2}, feet {Feet:F2})");
            Assert.IsFalse(completed, "exit 1 is out of reach on route B's plan");
        }

        // ---------- 2-3: B, the plate by the fake EXIT opens door D ----------

        [UnityTest]
        public IEnumerator Room_2_3_B_EchoOnThePlateByTheFakeExit_OpensDoorD()
        {
            yield return StartRoom("2-3");
            var plate = PlateNear(24.5f);
            var door = VerticalDoor();

            // Loop 1: the climb (step 1, the shuttle over the spike pit, step 2, the ledge), onto plate a (x 24), R.
            yield return ClimbRoom2_3("loop 1");
            yield return RunTo(24.5f, "plate a (x 24)");
            Assert.IsTrue(plate.IsActive, "standing on plate a");
            Assert.IsTrue(door.IsOpen, "door D opens while a is held");
            yield return EndLoopWithR("loop 1 on plate a");

            // Loop 2: echo 1 repeats the climb onto a (about 5 s); run left to D, wait, through it into the pocket.
            Assert.IsFalse(door.IsOpen, "D closed at loop start");
            Hold(-1);
            yield return UntilCompleted("door D (echo 1 on a) and the real exit X (x 1-2)", 10f);

            AssertCompleted(2, 1);
            Assert.AreEqual(0, game.Ledger.CaughtCount, "B never sends an echo into the fake EXIT");
        }

        // ---------- 2-3: route C, the believer's echo opens door D ----------
        // Kept on purpose (lead, 2026-12-28; it was possible before the rebuild too), pending Ece: the believer's
        // echo crosses plate a on its way into the fake EXIT, D opens for a moment, and a player pressing against D
        // gets into the doorway, where an open door stays open. If this test starts failing, the room changed.

        [UnityTest]
        public IEnumerator Room_2_3_C_BelieverEchoCrossesPlateA_PlayerWaitingAtD_GetsThrough()
        {
            yield return StartRoom("2-3");
            var plate = PlateNear(24.5f);
            var door = VerticalDoor();

            // Loop 1: the climb, over plate a, into the fake EXIT: the loop ends, echo 1 is made.
            yield return ClimbRoom2_3("loop 1");
            yield return RunTo(24.5f, "over plate a (x 24)");
            Assert.IsTrue(plate.IsActive, "the believer crosses plate a");
            Hold(1);
            expectedLoop = 2;
            yield return Until(() => LoopNumber == 2, "the fake EXIT to end the loop", 3f);
            ReleaseAll();
            Assert.IsFalse(completed, "the fake EXIT does not complete the room");
            Assert.AreEqual(1, game.Loop.EchoesUsed);
            Assert.IsTrue(game.Narrator.Room.HasFiredZone('Z'), "walking on from plate a into the fake EXIT fires zone Z");

            // Loop 2: run left to D and keep pressing; echo 1 crosses a (D opens), get into the doorway, through.
            Assert.IsFalse(door.IsOpen, "D closed at loop start");
            Hold(-1);
            yield return UntilCompleted("door D (opened by echo 1 crossing a) and the real exit X (x 1-2)", 10f);

            AssertCompleted(2, 1);
            // The room completes (about 5.5 s) before echo 1 reaches the fake EXIT, so the lie is not caught on this
            // route (the player saw the tell in loop 1, but no echo tested it yet).
            Assert.AreEqual(0, game.Ledger.CaughtCount, "route C completes before echo 1 enters the fake EXIT");
        }

        // ---------- 3-1: B, around the error to the high shelf ----------

        [UnityTest]
        public IEnumerator Room_3_1_B_EchoOnTheLedge_ToTheHighShelfExit()
        {
            yield return StartRoom("3-1");
            var exit = new ExitHit(game);
            int closeTouches = 0;
            game.CurrentRoom.CloseButtons[0].PlayerTouched += () => closeTouches++;

            // Loop 1: under the dialog, step, pillar, ledge; walk to the ledge's right end (x 26), press R.
            yield return Room3_1RouteToTheLedgeEnd();
            yield return EndLoopWithR("loop 1 at the ledge's right end");

            // Loop 2: same route; on echo 1's head (feet 8), full-jump right onto the shelf (top 10) into X.
            yield return Room3_1RouteToTheLedgeEnd();
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the ledge's right end");
            yield return Jump(0, "jump onto echo 1's head (feet 8)", 8f);
            yield return Jump(1, "full-jump right onto the high shelf (top 10)", float.NaN);
            Hold(1);
            yield return UntilCompleted("the shelf's exit (x 30)", 2f);

            AssertCompleted(2, 1);
            Assert.AreEqual('O', exit.Symbol, "route B ends at exit 2 (O) on the high shelf");
            Assert.AreEqual(0, closeTouches, "B never touches CLOSE GAME");
            Assert.AreEqual(0, game.Ledger.CaughtCount, "B never stands on the error: no lie caught");
        }

        IEnumerator Room3_1RouteToTheLedgeEnd()
        {
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step (x 26-27, top 3)");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar (x 28-30, top 5)");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge (x 24-26, top 7)");
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            Assert.AreEqual(7f, Feet, 0.1f, "standing on the ledge");
        }

        // ---------- 3-2: B, a frozen holder and a step echo, up through the open trapdoor ----------

        [UnityTest]
        public IEnumerator Room_3_2_B_FrozenHolder_AndAStepEcho_UpThroughTheTrapdoor()
        {
            yield return StartRoom("3-2");
            var plate = PlateNear(1.5f);
            var trapdoor = Trapdoor();

            // Loop 1: onto a and R at once: echo 1's recording ends on a before 2.5 s, so it never steps off.
            yield return RunTo(1.5f, "plate a (x 1)");
            yield return EndLoopWithR("loop 1: echo 1 frozen on a");
            Assert.Less(EchoAt(0).Recording.Count, StepAt(2.5f), "echo 1's recording ends before the forgery");

            // Loop 2: onto the block (top 3) under the trapdoor, press R: echo 2 is the step.
            yield return JumpAt(1, 8f, 1f, 3f, "jump onto the block (x 10-11, top 3)");
            yield return RunTo(10.7f, "the block's left half");
            Assert.AreEqual(3f, Feet, 0.1f, "standing on the block");
            Assert.IsTrue(trapdoor.IsOpen, "T open: echo 1 holds a");
            yield return EndLoopWithR("loop 2: echo 2 on the block");

            // Loop 3: block, echo 2's head (feet 4), straight up through the open T, steer left onto the upper floor.
            yield return JumpAt(1, 8f, 1f, 3f, "loop 3: jump onto the block");
            yield return RunTo(10.7f, "loop 3: the block's left half");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on the block");
            yield return Until(() => Ctrl.Step > StepAt(2.8f), "past the forged step-off time", 3f);
            Assert.IsTrue(plate.IsActive, "frozen echo 1 still holds a after 2.5 s");
            Assert.IsTrue(trapdoor.IsOpen, "T stays open");
            yield return Jump(0, "jump onto echo 2's head (feet 4)", 4f);
            yield return JumpSteer(0, 6.02f, -1, "straight up through T, then left");
            Assert.AreEqual(6f, Feet, 0.1f, $"landed on the upper floor (x {X:F2}, highest feet {jumpMaxFeet:F2})");
            yield return JumpAt(-1, 7.6f, 6f, float.NaN, "hop the upper bump (x 5-6, top 7)");
            Hold(-1);
            yield return UntilCompleted("run left to the exit (x 2-3)", 4f);

            AssertCompleted(3, 2);
            Assert.AreEqual(0, game.Ledger.CaughtCount, "B dodges the forgery: the lie is not caught");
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

        // ---------- 3-4: obey (the other ending; disobey is in RoomSolutionTests) ----------

        [UnityTest]
        public IEnumerator Room_3_4_Obey_WaitWithoutMoving_YouStayed()
        {
            yield return StartRoom("3-4");
            var final = game.Final;
            Assert.IsNotNull(final, "3-4 runs as the final room");

            yield return Until(() => final.Choice.Current != FinalChoice.State.Countdown, "the 15 s countdown", 17f);
            Assert.AreEqual(FinalChoice.State.Obeyed, final.Choice.Current);
            Assert.IsFalse(game.CurrentRoom.CrackedWalls[0].IsPassable, "the wall stays shut");
            yield return Until(() => final.View.EndingTextVisible, "the ending text", 12f);
            Assert.AreEqual("You stayed. Someone else will use you.", final.View.EndingText);
        }
    }
}
