using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;

namespace Echoes.Tests.Style
{
    public class FinalRoomJuiceTests
    {
        [Test]
        public void Pop_IsABriefCrispFontSize_CentredOnWholePixels()
        {
            Assert.IsTrue(FinalRoomJuice.PoppedAt(0f));
            Assert.IsTrue(FinalRoomJuice.PoppedAt(FinalRoomJuice.PopSeconds * 0.9f));
            Assert.IsFalse(FinalRoomJuice.PoppedAt(FinalRoomJuice.PopSeconds));
            Assert.IsFalse(FinalRoomJuice.PoppedAt(float.MaxValue), "no pulse yet");
            Assert.AreEqual(0, FinalRoomJuice.PopFontSize % 8, "Silkscreen's 8 px grid");
            Assert.AreEqual(0, EndingView.CountdownFontSize % 8);
            Assert.AreEqual(EndingView.CountdownFontSize + 8, FinalRoomJuice.PopFontSize, "the next crisp size");
            Assert.AreEqual(0, (FinalRoomJuice.PopFontSize - EndingView.CountdownFontSize) % 2, "the lift is whole px");
        }
    }
}
