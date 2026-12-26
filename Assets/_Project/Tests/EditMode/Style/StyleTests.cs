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

    // One fixed background per room (approved change 2026-12-26). Expected values (0..255, sRGB) computed
    // independently: anchors #1E1650, #0E3D45, #3A1347, #4A1020 at t = 0, 1/3, 2/3, 1, t = index / 8.
    public class RoomPaletteTests
    {
        const int Rooms = 9; // Data/RoomOrder.txt: 1-1 1-2 1-3 1-4 2-1 2-3 3-1 3-2 3-4

        [Test]
        public void FirstRoom_IsIndigo_LastRoom_IsCrimson()
        {
            Assert.AreEqual(new Color32(0x1E, 0x16, 0x50, 0xFF), (Color32)RoomPalette.ColorFor(0, Rooms));
            Assert.AreEqual(new Color32(0x4A, 0x10, 0x20, 0xFF), (Color32)RoomPalette.ColorFor(Rooms - 1, Rooms));
        }

        [TestCase(1, 24f, 36.625f, 75.875f)]
        [TestCase(2, 18f, 51.25f, 71.75f)]   // just before teal (t = 1/3)
        [TestCase(3, 19.5f, 55.75f, 69.25f)] // just after teal
        [TestCase(4, 36f, 40f, 70f)]
        [TestCase(5, 52.5f, 24.25f, 70.75f)] // just before plum (t = 2/3)
        [TestCase(6, 62f, 18.25f, 61.25f)]   // just after plum
        [TestCase(7, 68f, 17.125f, 46.625f)]
        public void MiddleRooms_InterpolateBetweenAnchors(int index, float r, float g, float b)
        {
            Color c = RoomPalette.ColorFor(index, Rooms);
            Assert.AreEqual(r, c.r * 255f, 0.01f, "red");
            Assert.AreEqual(g, c.g * 255f, 0.01f, "green");
            Assert.AreEqual(b, c.b * 255f, 0.01f, "blue");
            Assert.AreEqual(1f, c.a, 1e-6f);
        }

        [Test]
        public void AnchorRooms_AreNearTealAndPlum()
        {
            // Teal sits between rooms 2 and 3, plum between rooms 5 and 6: each is within 8/255 of its anchor.
            AssertNear(BackgroundCycler.Teal, RoomPalette.ColorFor(3, Rooms), 8f);
            AssertNear(BackgroundCycler.Plum, RoomPalette.ColorFor(5, Rooms), 8f);
            // With 4 rooms the anchors land exactly on rooms.
            for (int i = 0; i < 4; i++)
            {
                Color32 expected = new[] { BackgroundCycler.Indigo, BackgroundCycler.Teal, BackgroundCycler.Plum, BackgroundCycler.Crimson }[i];
                Assert.AreEqual(expected, (Color32)RoomPalette.ColorFor(i, 4), $"room {i} of 4");
            }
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
        public void SingleRoom_IsIndigo()
        {
            Assert.AreEqual(BackgroundCycler.Indigo, (Color32)RoomPalette.ColorFor(0, 1));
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

        static void AssertNear(Color32 expected, Color actual, float tolerance255)
        {
            Assert.AreEqual(expected.r, actual.r * 255f, tolerance255, "red");
            Assert.AreEqual(expected.g, actual.g * 255f, tolerance255, "green");
            Assert.AreEqual(expected.b, actual.b * 255f, tolerance255, "blue");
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
