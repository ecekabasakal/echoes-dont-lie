using Echoes.Style;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    public class BackgroundCyclerTests
    {
        // Expected values (0..255, sRGB) from an independent bisection solver of the concept CSS:
        // edlShift 18s ease-in-out, keys 0% #1E1650, 33% #0E3D45, 66% #3A1347, 100% #1E1650.
        [TestCase(0f, 30f, 22f, 80f)]
        [TestCase(3f, 21.861f, 41.840f, 74.404f)]
        [TestCase(5.94f, 14f, 61f, 69f)]   // 33% key: teal
        [TestCase(6f, 14.009f, 60.992f, 69f)]
        [TestCase(9f, 37.149f, 38.903f, 70.052f)]
        [TestCase(11.88f, 58f, 19f, 71f)]  // 66% key: plum
        [TestCase(12f, 57.979f, 19.002f, 71.007f)]
        [TestCase(15f, 43.527f, 20.551f, 75.652f)]
        [TestCase(18f, 30f, 22f, 80f)]     // wraps to indigo
        [TestCase(36f + 9f, 37.149f, 38.903f, 70.052f)] // later cycles repeat
        public void Shifting_MatchesCss(float seconds, float r, float g, float b)
        {
            Color c = BackgroundCycler.Evaluate(PaletteLock.Shifting, seconds);
            Assert.AreEqual(r, c.r * 255f, 1f, "red");
            Assert.AreEqual(g, c.g * 255f, 1f, "green");
            Assert.AreEqual(b, c.b * 255f, 1f, "blue");
            Assert.AreEqual(1f, c.a, 1e-6f);
        }

        [TestCase(PaletteLock.Indigo, 0x1E, 0x16, 0x50)]
        [TestCase(PaletteLock.Teal, 0x0E, 0x3D, 0x45)]
        [TestCase(PaletteLock.Plum, 0x3A, 0x13, 0x47)]
        [TestCase(PaletteLock.Crimson, 0x4A, 0x10, 0x20)]
        public void Locked_IgnoresTime(PaletteLock palette, int r, int g, int b)
        {
            foreach (float t in new[] { 0f, 4.5f, 12f, 100f })
            {
                Color32 c = BackgroundCycler.Evaluate(palette, t);
                Assert.AreEqual(new Color32((byte)r, (byte)g, (byte)b, 255), c, $"t = {t}");
            }
        }

        [Test]
        public void EaseInOut_IsCssCurve()
        {
            Assert.AreEqual(0f, CssEase.EaseInOut(0f), 1e-6f);
            Assert.AreEqual(0.5f, CssEase.EaseInOut(0.5f), 1e-4f);
            Assert.AreEqual(1f, CssEase.EaseInOut(1f), 1e-6f);
            Assert.AreEqual(1f - CssEase.EaseInOut(0.8f), CssEase.EaseInOut(0.2f), 1e-4f); // symmetric
        }
    }

    public class LampFlickerTests
    {
        // edlFlicker 4s steps(1): 0% .25, 45% .18, 50% .32, 53% .12, 58% .28, (100% .25).
        [TestCase(0f, 0.25f)]
        [TestCase(1.0f, 0.25f)]
        [TestCase(1.79f, 0.25f)]
        [TestCase(1.8f, 0.18f)]
        [TestCase(1.99f, 0.18f)]
        [TestCase(2.0f, 0.32f)]
        [TestCase(2.11f, 0.32f)]
        [TestCase(2.12f, 0.12f)]
        [TestCase(2.31f, 0.12f)]
        [TestCase(2.32f, 0.28f)]
        [TestCase(3.99f, 0.28f)]
        [TestCase(4.0f, 0.25f)]  // next cycle
        [TestCase(5.9f, 0.18f)]
        [TestCase(10.05f, 0.32f)]
        public void Opacity_FollowsKeyframes(float seconds, float expected)
        {
            Assert.AreEqual(expected, LampFlicker.Opacity(seconds), 1e-6f);
        }

        [Test]
        public void ConeShape_IsConceptTrapezoid()
        {
            int top = StyleSprites.ConeHeightPx - 1;
            Assert.IsTrue(StyleSprites.InCone(110, top));
            Assert.IsFalse(StyleSprites.InCone(95, top));
            Assert.IsFalse(StyleSprites.InCone(125, top));
            Assert.IsTrue(StyleSprites.InCone(0, 0));
            Assert.IsTrue(StyleSprites.InCone(StyleSprites.ConeWidthPx - 1, 0));
        }
    }

    public class EchoLookTests
    {
        [TestCase(0, DitherMode.Checker2)] // LAST LOOP
        [TestCase(1, DitherMode.Checker4)] // 2 LOOPS AGO
        [TestCase(2, DitherMode.Dots6)]    // 3 LOOPS AGO
        [TestCase(3, DitherMode.Dots6)]    // 3+ loops ago: clamped, no fainter look
        [TestCase(9, DitherMode.Dots6)]
        public void ModeForAge(int age, DitherMode expected)
        {
            Assert.AreEqual(expected, EchoLook.ModeForAge(age));
        }

        [Test]
        public void EveryAgeLooksDifferentFromThePlayer()
        {
            for (int age = 0; age < 4; age++)
                Assert.AreNotEqual(DitherMode.Solid, EchoLook.ModeForAge(age));
        }
    }

    public class DitherPatternTests
    {
        // Fill ratio over one full period block.
        [TestCase(DitherMode.Solid, 12, 1f)]
        [TestCase(DitherMode.Checker2, 12, 0.5f)]
        [TestCase(DitherMode.Checker4, 12, 0.5f)]
        [TestCase(DitherMode.Dots6, 12, 4f / 36f)]
        [TestCase(DitherMode.Dots9, 18, 4f / 81f)]
        [TestCase(DitherMode.Stripes, 12, 1f / 3f)]
        public void FillRatio(DitherMode mode, int size, float expected)
        {
            int lit = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (DitherPattern.IsLit(mode, x, y)) lit++;
            Assert.AreEqual(expected, lit / (float)(size * size), 1e-6f);
        }

        // Concept phase on a 720 px tall screen: CSS row r (top-down) is y = 719 - r (bottom-up).
        [Test]
        public void Phase_MatchesConceptCss()
        {
            // repeating-conic-gradient 4px: white 2x2 at the tile's top-right and bottom-left.
            Assert.IsTrue(DitherPattern.IsLit(DitherMode.Checker4, 2, 719));
            Assert.IsFalse(DitherPattern.IsLit(DitherMode.Checker4, 0, 719));
            // 2px: top-right pixel of each 2x2 tile.
            Assert.IsTrue(DitherPattern.IsLit(DitherMode.Checker2, 1, 719));
            Assert.IsFalse(DitherPattern.IsLit(DitherMode.Checker2, 0, 719));
            // radial-gradient 1px in 6px: pixels 2..3 of each tile, both axes.
            Assert.IsTrue(DitherPattern.IsLit(DitherMode.Dots6, 2, 719 - 2));
            Assert.IsTrue(DitherPattern.IsLit(DitherMode.Dots6, 3, 719 - 3));
            Assert.IsFalse(DitherPattern.IsLit(DitherMode.Dots6, 1, 719 - 2));
        }

        [Test]
        public void NegativeCoordinatesWrap()
        {
            foreach (DitherMode mode in System.Enum.GetValues(typeof(DitherMode)))
                for (int x = -40; x < 0; x++)
                    Assert.AreEqual(DitherPattern.IsLit(mode, x + 36, 5), DitherPattern.IsLit(mode, x, 5), $"{mode} x={x}");
        }
    }

    public class DitherMaterialsTests
    {
        [Test]
        public void ShaderIsInResources()
        {
            Assert.IsNotNull(Resources.Load<Shader>(DitherMaterials.ShaderResource));
        }
    }
}
