using Echoes.Core;
using Echoes.Ending;
using Echoes.Style;
using NUnit.Framework;

namespace Echoes.Tests.Flow
{
    public class DevRoomJumpTests
    {
        [Test]
        public void Next_AndPrevious_InThePlayOrder()
        {
            Assert.AreEqual(1, DevRoomJump.TargetIndex(0, 1, 9));
            Assert.AreEqual(8, DevRoomJump.TargetIndex(7, 1, 9));
            Assert.AreEqual(3, DevRoomJump.TargetIndex(4, -1, 9));
        }

        [Test]
        public void NoWrap_AtEitherEnd()
        {
            Assert.AreEqual(-1, DevRoomJump.TargetIndex(8, 1, 9), "from the last room (3-4)");
            Assert.AreEqual(-1, DevRoomJump.TargetIndex(0, -1, 9));
        }

        [Test]
        public void NoRoomYet_GoesToTheFirst_NoRooms_GoesNowhere()
        {
            Assert.AreEqual(0, DevRoomJump.TargetIndex(-1, 1, 9));
            Assert.AreEqual(0, DevRoomJump.TargetIndex(-1, -1, 9));
            Assert.AreEqual(-1, DevRoomJump.TargetIndex(0, 1, 0));
            Assert.AreEqual(-1, DevRoomJump.TargetIndex(3, 0, 9));
        }

        [Test]
        public void AvailableInTheEditor()
        {
            // Release builds compile IsAvailable to false (UNITY_EDITOR / DEVELOPMENT_BUILD); tests run in the editor.
            Assert.IsTrue(DevRoomJump.IsAvailable);
        }
    }

    public class FinalFigureBatchingTests
    {
        static readonly DitherMode[] EchoLooks = { DitherMode.Checker2, DitherMode.Checker4, DitherMode.Dots6, DitherMode.Dots9 };

        // One sorting order per echo material, between the crack light (-100) and the player (0), so the obey
        // fill's same-material figures draw consecutively and batch.
        [Test]
        public void EachEchoLook_HasItsOwnSortingOrder_BetweenLightAndPlayer()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (var mode in EchoLooks)
            {
                int order = FinalRoom.FigureSortingOrderFor(mode);
                Assert.IsTrue(seen.Add(order), mode.ToString());
                Assert.Less(order, 0);
                Assert.Greater(order, CrackLight.SortingOrder);
            }
        }
    }
}
