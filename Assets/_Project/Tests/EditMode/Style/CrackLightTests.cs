using Echoes.Style;
using NUnit.Framework;

namespace Echoes.Tests.Style
{
    public class CrackLightTests
    {
        // concept-final.html: edlFlicker 0%,100% .35; 45% .2; 50% .5; 53% .15; 58% .4 over 4 s, steps(1).
        [TestCase(0f, 0.35f)]
        [TestCase(1.79f, 0.35f)]
        [TestCase(1.8f, 0.2f)]
        [TestCase(2.05f, 0.5f)]
        [TestCase(2.2f, 0.15f)]
        [TestCase(3.9f, 0.4f)]
        [TestCase(4.0f, 0.35f)]
        public void Opacity_FollowsTheConceptKeyframes(float seconds, float expected) =>
            Assert.AreEqual(expected, CrackLight.Opacity(seconds), 1e-6f);

        [Test]
        public void Cone_IsFullHeightLeft_NarrowAtTheWall()
        {
            int h = CrackLight.HeightPx, w = CrackLight.WidthPx;
            Assert.IsTrue(CrackLight.InCone(0, 0));
            Assert.IsTrue(CrackLight.InCone(0, h - 1));
            Assert.IsTrue(CrackLight.InCone(w - 1, h / 2));
            Assert.IsFalse(CrackLight.InCone(w - 1, (int)(h * 0.35f)), "below 40% at the wall");
            Assert.IsFalse(CrackLight.InCone(w - 1, (int)(h * 0.65f)), "above 60% at the wall");
        }
    }
}
