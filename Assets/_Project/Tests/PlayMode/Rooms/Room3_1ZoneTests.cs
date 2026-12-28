using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Room 3-1's narrator zones with real input and physics (docs/LEVELS.md 3-1):
    //   Z (x 9-22, y 8), the row right above the title bar: route A fires it when it walks onto the error.
    //   Y (x 27-28, y 9), the air right of the ledge's right end at the head height of a player on an echo there:
    //     B's loop-2 stand on echo 1 at the ledge's right end fires it; route A never does.
    public class Room3_1ZoneTests : SolutionTestBase
    {
        bool Fired(char zone) => game.Narrator.Room.HasFiredZone(zone);

        IEnumerator ToTheLedge()
        {
            yield return JumpAt(1, 24.6f, 1f, 3f, "hop onto the step (x 26-27, top 3)");
            yield return JumpAt(1, 26.4f, 3f, 5f, "up onto the pillar (x 28-30, top 5)");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "jump left onto the ledge (x 24-26, top 7)");
        }

        [UnityTest]
        public IEnumerator RouteA_FiresZoneZ_OnTheTitleBar_NeverY()
        {
            yield return StartRoom("3-1");
            for (int loop = 1; loop <= 2; loop++)
            {
                yield return ToTheLedge();
                Assert.IsFalse(Fired('Y'), $"loop {loop}: landing on the ledge never fires Y");
                yield return JumpAt(-1, 26f, 7f, 8f, "step left onto the title bar (top 8)");
                yield return RunTo(9.6f, "the title bar's left end (x 9)", 4f);
                Assert.IsTrue(Fired('Z'), $"loop {loop}: walking onto the title bar fires Z");
                Assert.IsFalse(Fired('Y'), $"loop {loop}: route A never fires Y");
                if (loop == 1) yield return EndLoopWithR("loop 1 on the title bar");
            }
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the title bar's left end");
            yield return Jump(0, "jump onto echo 1's head (feet 9)", 9f);
            yield return Jump(-1, "full-jump left onto the exit ledge (top 11)", 11f);
            Assert.IsFalse(Fired('Y'), "route A never fires Y, up to the exit");
        }

        [UnityTest]
        public IEnumerator RouteB_StandingOnEcho1AtTheLedgeEnd_FiresY_NeverZ()
        {
            yield return StartRoom("3-1");
            yield return ToTheLedge();
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            yield return Steps(20);
            Assert.IsFalse(Fired('Y'), "standing on the ledge's right end (no echo) does not fire Y");
            yield return EndLoopWithR("loop 1 at the ledge's right end");

            yield return ToTheLedge();
            yield return RunTo(26.6f, "the ledge's right end (x 26)", 2f);
            yield return UntilEchoFrozen(0, "echo 1 to freeze at the ledge's right end");
            yield return Jump(0, "jump onto echo 1's head (feet 8)", 8f);
            yield return Steps(20);
            Assert.IsTrue(Fired('Y'), "standing on echo 1 at the ledge's right end fires Y");
            Assert.IsFalse(Fired('Z'), "B never touches the title bar");
        }
    }
}
