using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Room 2-1's narrator zones with real input and physics (docs/LEVELS.md 2-1):
    //   Z (x 11-18, y 2), the row right above the striped floor: walking flat onto the stripes fires it.
    //   Y (x 7-13, y 5), the row a platform rider's head touches under the ceiling spikes: route B boarding the
    //     platform fires it, and B never fires Z (it never touches the stripes; since 2026-12-29 B ends on the
    //     upper-left ledge at exit 2, not on the pillar).
    public class Room2_1ZoneTests : SolutionTestBase
    {
        [UnityTest]
        public IEnumerator WalkingOntoTheStripes_FiresZoneZ_NotY()
        {
            yield return StartRoom("2-1");
            var room = game.Narrator.Room;

            yield return RunTo(10.3f, "the left floor's right end, just short of the stripes (x 11)");
            Assert.IsFalse(room.HasFiredZone('Z'), "not yet on the stripes");
            yield return RunTo(13.5f, "walk flat onto the stripes");
            Assert.AreEqual(1f, Feet, 0.1f, "walked, did not jump");
            Assert.IsTrue(room.HasFiredZone('Z'), "zone Z fires when the player steps onto the stripes");
            Assert.IsFalse(room.HasFiredZone('Y'), "zone Y is out of reach from the floor");

            // A full jump from the stripes (head 4.5) stays below zone Y (bottom 5).
            yield return JumpTracked(0, "full jump straight up from the stripes");
            Assert.IsFalse(room.HasFiredZone('Y'), "a jump from the floor never reaches zone Y");
        }

        [UnityTest]
        public IEnumerator RouteB_PlatformRide_FiresZoneY_NeverZ()
        {
            yield return StartRoom("2-1");
            var room = game.Narrator.Room;
            var platform = game.CurrentRoom.Platforms[0].GetComponent<Rigidbody2D>();

            // Loop 1: step echo at x 5 on the left floor.
            yield return RunTo(5.5f, "x 5 on the left floor");
            yield return EndLoopWithR("loop 1: step echo at x 5");

            // Loop 2: onto its head, onto the platform at its left end (under the spikes' row), up to the ledge.
            yield return RunTo(5.5f, "the step echo at x 5");
            yield return UntilEchoFrozen(0, "the step echo to freeze at x 5");
            yield return Jump(0, "jump onto echo 1's head", 2f);
            Assert.IsFalse(room.HasFiredZone('Y'), "standing on the step echo (head 3) is below zone Y");
            yield return Until(() => platform.position.x <= 9.4f, "the platform nearing its left end", 5f);
            yield return Jump(1, "full-jump right onto the platform", float.NaN);
            Hold(0);
            Assert.AreEqual(4f, Feet, 0.1f, "landed on the platform");
            yield return Steps(10);
            Assert.AreEqual(4f, Feet, 0.1f, "riding, not jumping");
            Assert.IsTrue(room.HasFiredZone('Y'), "zone Y fires on the platform under the spikes' row");

            Hold(-1);
            yield return Until(() => X <= platform.position.x - 0.9f, "run to the platform's left edge", 2f);
            yield return Jump(-1, "full-jump left onto the upper-left ledge (top 6)", 6f);
            Assert.IsFalse(room.HasFiredZone('Z'), "route B never touches the stripes, so zone Z never fires");
            Hold(-1);
            yield return UntilCompleted("walk left into exit 2", 3f);

            AssertCompleted(2, 1);
        }
    }
}
