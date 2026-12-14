using Echoes.UI;
using NUnit.Framework;

namespace Echoes.Tests.Flow
{
    public class HudFormatTests
    {
        [TestCase(15f, 15)]
        [TestCase(14.98f, 15)]
        [TestCase(14.0f, 14)]
        [TestCase(0.02f, 1)]
        [TestCase(0f, 0)]
        [TestCase(-1f, 0)]
        public void WholeSecondsLeft_CountsDownFromTheLoopLength(float secondsLeft, int shown)
        {
            Assert.AreEqual(shown, HudView.WholeSecondsLeft(secondsLeft));
        }

        [Test]
        public void EchoesLabel()
        {
            Assert.AreEqual("MEMORIES 2/4", HudView.EchoesLabel(2, 4));
            Assert.AreEqual("MEMORIES 0/3", HudView.EchoesLabel(0, 3));
        }
    }
}
