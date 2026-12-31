using Echoes.Loop;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    // Challenge mode's run time in the HUD (UI/RunTimerView): m:ss.cc, hidden in normal mode (null) and whenever
    // the HUD is, styled like the loop timer and baseline-aligned with its seconds. Overlaps: HintLayoutTests.
    public class RunTimerViewTests
    {
        GameObject root;
        float? seconds;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("RunTimerViewTests");
            seconds = null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static bool CanvasShown(RunTimerView v) => v.Frame.parent.gameObject.activeInHierarchy;

        [TestCase(0f, "0:00.00")]
        [TestCase(0.29f, "0:00.29")]
        [TestCase(59.99f, "0:59.99")]
        [TestCase(59.999f, "0:59.99")]
        [TestCase(60f, "1:00.00")]
        [TestCase(187.42f, "3:07.42")]
        [TestCase(599.99f, "9:59.99")]
        [TestCase(600f, "10:00.00")]
        [TestCase(754.5f, "12:34.50")]
        [TestCase(5999.99f, "99:59.99")]
        [TestCase(7200f, "99:59.99")]
        [TestCase(-1f, "0:00.00")]
        [TestCase(float.NaN, "0:00.00")]
        [TestCase(float.PositiveInfinity, "99:59.99")]
        public void Format_MinutesSecondsHundredths(float value, string expected) =>
            Assert.AreEqual(expected, RunTimerView.Format(value));

        [Test]
        public void HiddenWhileNull_ShownWithTheTime()
        {
            var v = RunTimerView.Attach(root, () => seconds);
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
            v.Tick();
            Assert.IsFalse(v.Visible, "normal mode");
            Assert.IsFalse(CanvasShown(v));

            seconds = 187.42f;
            v.Tick();
            Assert.IsTrue(v.Visible);
            Assert.IsTrue(CanvasShown(v));
            Assert.AreEqual("3:07.42", v.TimeText);
            Assert.AreEqual(RunTimerView.LabelText, v.Label.text);

            seconds = 188f;
            v.Tick();
            Assert.AreEqual("3:08.00", v.TimeText);

            seconds = null;
            v.Tick();
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
        }

        [Test]
        public void HiddenWhileTheHudIs()
        {
            var loop = root.AddComponent<LoopManager>();
            loop.StartRoom(new RoomState(15f, 2, Vector2.zero));
            var hud = HudView.Create(root.transform, loop);
            seconds = 12f;
            var v = RunTimerView.Attach(root, () => seconds);
            v.Tick();
            Assert.IsTrue(v.Visible);
            hud.gameObject.SetActive(false); // final room, ending
            v.Tick();
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
            hud.gameObject.SetActive(true);
            v.Tick();
            Assert.IsTrue(v.Visible);
        }

        [Test]
        public void StyledLikeTheLoopTimer()
        {
            var v = RunTimerView.Attach(root, () => seconds);
            Assert.AreSame(UIFactory.HeadingFont, v.TimeLabel.font);
            Assert.AreEqual(RunTimerView.TimeFontSize, v.TimeLabel.fontSize);
            Assert.AreEqual(0, RunTimerView.TimeFontSize % 8, "Silkscreen is crisp at multiples of 8");
            Assert.AreEqual(TextAnchor.LowerRight, v.TimeLabel.alignment, "hundredths stay put");
            Assert.AreSame(UIFactory.BodyFont, v.Label.font);
            Assert.AreEqual(25, v.Label.fontSize, "like SECONDS / LOOP");
            Assert.AreEqual(UIFactory.TextColor, v.TimeLabel.color);
            Assert.AreEqual(UIFactory.TextColor, v.Label.color);
        }

        // The digits' bottoms line up with the loop seconds' (and the label's with SECONDS / LOOP), measured from
        // the generated glyphs, so the HUD row reads as one baseline.
        [Test]
        public void BaselineAlignedWithTheLoopTimer()
        {
            var loop = root.AddComponent<LoopManager>();
            loop.StartRoom(new RoomState(15f, 2, Vector2.zero));
            var hud = HudView.Create(root.transform, loop);
            hud.Refresh();
            seconds = 10f;
            var v = RunTimerView.Attach(root, () => seconds);
            v.Tick();
            var hudSeconds = hud.Frame.Find("Seconds").GetComponent<UnityEngine.UI.Text>();
            var hudLoop = hud.Frame.Find("Loop").GetComponent<UnityEngine.UI.Text>();
            hudSeconds.text = "10";
            float a = GlyphBottomFromTop(hudSeconds), b = GlyphBottomFromTop(v.TimeLabel);
            TestContext.Out.WriteLine($"loop seconds digits bottom {a}, run time digits bottom {b}");
            Assert.AreEqual(a, b, 0.01f, "digits share a baseline");
            Assert.AreEqual(GlyphBottomFromTop(hudLoop), GlyphBottomFromTop(v.Label), 0.01f, "labels share a baseline");
        }

        // Lowest glyph vertex of a text, in frame pixels from the top (the rect's own layout, no canvas needed).
        static float GlyphBottomFromTop(UnityEngine.UI.Text text)
        {
            var rt = text.rectTransform;
            var gen = new TextGenerator();
            Assert.IsTrue(gen.Populate(text.text, text.GetGenerationSettings(rt.rect.size)));
            float min = float.MaxValue;
            foreach (var vert in gen.verts) min = Mathf.Min(min, vert.position.y);
            Assert.Less(min, float.MaxValue, text.name + " has glyphs");
            // Generator space: the rect's pivot is the origin. Rect top in the frame = -anchoredPosition.y (top-left anchors).
            float topFromFrameTop = -rt.anchoredPosition.y;
            float pivotFromTop = topFromFrameTop + rt.rect.height * (1f - rt.pivot.y);
            return pivotFromTop - min / text.pixelsPerUnit;
        }
    }
}
