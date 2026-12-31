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

    // One fixed background per room (approved change 2026-12-26; brighter palette 2026-12-27, docs/DECISIONS.md).
    // The expected hex values and the 4-room HSV interpolation were computed independently (Python colorsys).
    public class RoomPaletteTests
    {
        const int Rooms = 9; // Data/RoomOrder.txt: 1-1 1-2 1-3 1-4 2-1 2-3 3-1 3-2 3-4

        [TestCase(0, 0x255CCC)] // 1-1 blue
        [TestCase(1, 0x2542CC)] // 1-2
        [TestCase(2, 0x5725CC)] // 1-3
        [TestCase(3, 0x9B24C9)] // 1-4
        [TestCase(4, 0xAB1FA7)] // 2-1 magenta, the middle
        [TestCase(5, 0xB42086)] // 2-3
        [TestCase(6, 0xBA2165)] // 3-1
        [TestCase(7, 0xBD2244)] // 3-2
        [TestCase(8, 0xC02222)] // 3-4 red
        public void NineRooms_HitTheAnchorsExactly(int index, int rgb)
        {
            var expected = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
            Assert.AreEqual(expected, (Color32)RoomPalette.ColorFor(index, Rooms));
            Assert.AreEqual(1f, RoomPalette.ColorFor(index, Rooms).a, 1e-6f);
        }

        [Test]
        public void RoomColors_AreNotTheTitleCycleColors()
        {
            var title = new[] { BackgroundCycler.Indigo, BackgroundCycler.Teal, BackgroundCycler.Plum, BackgroundCycler.Crimson };
            for (int i = 0; i < Rooms; i++)
                CollectionAssert.DoesNotContain(title, (Color32)RoomPalette.ColorFor(i, Rooms), $"room {i}");
        }

        // White text and figures stay readable on every room: WCAG 2 contrast >= 4.5:1 (AA, normal text). The
        // concept's dim text #DCDCDC keeps >= 3:1 (AA, large text; the pixel fonts are drawn large).
        [Test]
        public void WhiteOnEveryRoom_HasContrastAtLeast4_5()
        {
            for (int i = 0; i < Rooms; i++)
            {
                Color c = RoomPalette.ColorFor(i, Rooms);
                Assert.GreaterOrEqual(Contrast(Color.white, c), 4.5f, $"white on room {i}");
                Assert.GreaterOrEqual(Contrast(new Color32(0xDC, 0xDC, 0xDC, 0xFF), c), 3f, $"#DCDCDC on room {i}");
            }
        }

        // Neighboring rooms differ clearly: CIE76 deltaE >= 15 (2.3 is a just-noticeable difference; >= 10 reads
        // as a different color at a glance). The first and last rooms are far apart (>= 60).
        [Test]
        public void AdjacentRooms_DifferClearly()
        {
            for (int i = 1; i < Rooms; i++)
                Assert.GreaterOrEqual(DeltaE76(RoomPalette.ColorFor(i - 1, Rooms), RoomPalette.ColorFor(i, Rooms)), 15f, $"rooms {i - 1} -> {i}");
            Assert.GreaterOrEqual(DeltaE76(RoomPalette.ColorFor(0, Rooms), RoomPalette.ColorFor(Rooms - 1, Rooms)), 60f, "first -> last");
        }

        [Test]
        public void FirstRoom_IsBlue_LastRoom_IsRed_AllSaturated()
        {
            Color.RGBToHSV(RoomPalette.ColorFor(0, Rooms), out float h, out _, out _);
            Assert.That(h * 360f, Is.InRange(210f, 250f), "first room hue is blue");
            Color.RGBToHSV(RoomPalette.ColorFor(Rooms - 1, Rooms), out h, out _, out _);
            float red = h * 360f > 180f ? h * 360f - 360f : h * 360f;
            Assert.That(red, Is.InRange(-15f, 10f), "last room hue is red");
            float previousHue = -1f;
            for (int i = 0; i < Rooms; i++)
            {
                Color.RGBToHSV(RoomPalette.ColorFor(i, Rooms), out h, out float s, out _);
                Assert.GreaterOrEqual(s, 0.55f, $"room {i} saturation");
                float hue = i > 0 && h < 0.5f ? h + 1f : h; // red (0°) counts as 360°
                Assert.Greater(hue, previousHue, $"room {i}: hue climbs blue -> violet -> magenta -> red");
                previousHue = hue;
            }
        }

        [TestCase(4, 1, 132.52f, 36.332f, 202f)]  // t = 2.667: between indigo violet and violet
        [TestCase(4, 2, 182f, 32.334f, 123.272f)] // t = 5.333: between fuchsia and raspberry
        [TestCase(5, 1, 87f, 37f, 204f)]          // t = 2: an anchor
        public void OtherRoomCounts_InterpolateInHsv(int count, int index, float r, float g, float b)
        {
            Color c = RoomPalette.ColorFor(index, count);
            Assert.AreEqual(r, c.r * 255f, 0.05f, "red");
            Assert.AreEqual(g, c.g * 255f, 0.05f, "green");
            Assert.AreEqual(b, c.b * 255f, 0.05f, "blue");
            Color.RGBToHSV(c, out _, out float s, out _);
            Assert.GreaterOrEqual(s, 0.55f, "no grey midpoint");
        }

        [Test]
        public void Order_MovesMonotonicallyAlongTheGradient()
        {
            float previous = -1f;
            for (int i = 0; i < Rooms; i++)
            {
                float t = RoomPalette.PositionOf(i, Rooms);
                Assert.Greater(t, previous, $"room {i}");
                previous = t;
            }
            Assert.AreEqual(1f, previous, 1e-6f);
            // Warmer: red grows from the first to the last room, blue shrinks.
            Color first = RoomPalette.ColorFor(0, Rooms), last = RoomPalette.ColorFor(Rooms - 1, Rooms);
            Assert.Greater(last.r, first.r);
            Assert.Less(last.b, first.b);
        }

        [Test]
        public void SingleRoom_IsTheFirstAnchor()
        {
            Assert.AreEqual(RoomPalette.Anchors[0], (Color32)RoomPalette.ColorFor(0, 1));
        }

        [Test]
        public void Fade_StartsAtPrevious_EndsAtTarget_ThenHolds()
        {
            Color from = BackgroundCycler.Indigo, to = BackgroundCycler.Crimson;
            Assert.AreEqual((Color32)from, (Color32)BackgroundCycler.EvaluateFade(from, to, 0f));
            Color half = BackgroundCycler.EvaluateFade(from, to, BackgroundCycler.FadeSeconds * 0.5f);
            Assert.AreEqual((from.r + to.r) * 0.5f, half.r, 1e-4f);
            Assert.AreEqual((from.b + to.b) * 0.5f, half.b, 1e-4f);
            foreach (float t in new[] { BackgroundCycler.FadeSeconds, 1f, 7.3f, 18f, 60f, 600f })
                Assert.AreEqual((Color32)to, (Color32)BackgroundCycler.EvaluateFade(from, to, t), $"t = {t}");
            Assert.LessOrEqual(BackgroundCycler.FadeSeconds, 0.5f, "a short fade");
        }

        // WCAG 2 relative luminance of an sRGB color.
        static float Luminance(Color c) => 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        static float Linear(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);

        static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        // CIE76: Euclidean distance in CIELAB (D65).
        static float DeltaE76(Color a, Color b)
        {
            Vector3 la = Lab(a), lb = Lab(b);
            return Vector3.Distance(la, lb);
        }

        static Vector3 Lab(Color c)
        {
            float r = Linear(c.r), g = Linear(c.g), b = Linear(c.b);
            float x = (0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.95047f;
            float y = 0.2126f * r + 0.7152f * g + 0.0722f * b;
            float z = (0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.08883f;
            float fx = F(x), fy = F(y), fz = F(z);
            return new Vector3(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
        }

        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;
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
