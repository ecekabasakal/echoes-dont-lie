using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Solution B of 1-3 and 1-4 with the jump real players try first: straight up from the floor inside the stack
    // of two echoes (not a running jump from the side). It must land on echo 2's head (feet 3). It used to be
    // blocked or fall through both heads: the heads' PlatformEffector2D kept the one-way decision it made when the
    // contact began, while the player stood inside the echoes (docs/LEVELS.md 1-3).
    public class StackStraightJumpTests : SolutionTestBase
    {
        [UnityTest]
        public IEnumerator Room_1_3_B_StraightJumpFromInsideTheStack_LandsOnTheTopHead()
        {
            yield return StartRoom("1-3");

            yield return RunUntil(-1, () => X <= 4.5f, "against the tower (x 4)");
            yield return EndLoopWithR("loop 1: echo 1 at the tower");

            yield return RunUntil(-1, () => X <= 4.5f, "echo 1 at the tower");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the tower");
            yield return Jump(0, "jump straight up onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            // Loop 3: run with the echoes into the stack at the tower and jump straight up from the floor.
            yield return RunUntil(-1, () => X <= 4.5f, "inside the stack at the tower");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            yield return Jump(0, "straight up from inside the stack onto echo 2's head (top 3)", 3f);
            yield return Jump(-1, "full-jump left onto the tower (top 5)", float.NaN);
            Hold(-1);
            yield return UntilCompleted("the tower's exit (x 2)", 2f);

            AssertCompleted(3, 2);
            Assert.Less(X, 4f, "completed at the tower's exit, not the ledge's");
        }

        [UnityTest]
        public IEnumerator Room_1_4_B_StraightJumpFromInsideTheStack_LandsOnTheTopHead()
        {
            yield return StartRoom("1-4");
            var door = VerticalDoor();

            yield return RunUntil(1, () => X >= 21.5f, "against door A (x 21)");
            yield return EndLoopWithR("loop 1: echo 1 at the door");

            yield return RunUntil(1, () => X >= 21.5f, "echo 1 at the door");
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the door");
            yield return Jump(0, "jump straight up onto echo 1's head", 2f);
            yield return EndLoopWithR("loop 2: echo 2 on echo 1's head");

            // Loop 3: run with the echoes into the stack at the door and jump straight up from the floor.
            yield return RunUntil(1, () => X >= 21.5f, "inside the stack at the door");
            yield return UntilEchoFrozen(1, "echo 2 to freeze on echo 1's head");
            yield return Jump(0, "straight up from inside the stack onto echo 2's head (top 3)", 3f);
            Assert.IsFalse(door.IsOpen, "A is still closed: B uses no plate");
            yield return Jump(1, "full-jump right onto the gallery over the tunnel (top 5)", 5f);
            Hold(-1);
            yield return Until(() => X <= 22.6f, "run back to the gallery's left end (x 22)", 2f);
            yield return Jump(-1, "full-jump left up onto the shelf (top 7)", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 2 on the shelf (x 17)", 3f);

            AssertCompleted(3, 2);
        }
    }
}
