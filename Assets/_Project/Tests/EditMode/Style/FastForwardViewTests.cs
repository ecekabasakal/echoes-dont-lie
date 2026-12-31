using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    // Fast-forward's look (UI/FastForwardView): hidden until isActive, shown at once, gone at once (no camera
    // offset left), arrows blinking at 2 Hz, tracking lines rolling inside the room band, jitter 1-2 px sideways.
    public class FastForwardViewTests
    {
        GameObject root;
        Camera cam;
        bool active;
        float savedTimeScale;

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            root = new GameObject("FastForwardViewTests");
            cam = new GameObject("Cam").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.position = new Vector3(16f, 9f, -10f);
            active = false;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            Object.DestroyImmediate(root);
        }

        FastForwardView Make()
        {
            var view = FastForwardView.Attach(root, () => active);
            view.TargetCamera = cam;
            return view;
        }

        static bool CanvasShown(FastForwardView v) => v.Frame.parent.gameObject.activeInHierarchy;

        [Test]
        public void HiddenByDefault()
        {
            var v = Make();
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
            v.Tick(0.1f);
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
            Assert.IsNull(cam.GetComponent<CameraShake>(), "nothing touches the camera while off");
        }

        [Test]
        public void ShownWhenActive_HiddenTheFrameItEnds()
        {
            var v = Make();
            active = true;
            v.Tick(0.016f);
            Assert.IsTrue(v.Visible);
            Assert.IsTrue(CanvasShown(v));
            Assert.IsTrue(v.ArrowsLit, "arrows lit on the first frame");
            active = false;
            v.Tick(0.016f);
            Assert.IsFalse(v.Visible);
            Assert.IsFalse(CanvasShown(v));
        }

        [Test]
        public void HiddenWhilePaused_EvenIfStillActive()
        {
            var v = Make();
            active = true;
            v.Tick(0.016f);
            Time.timeScale = 0f;
            v.Tick(0.016f);
            Assert.IsFalse(v.Visible);
        }

        [Test]
        public void Arrows_BlinkAtTwoHertz()
        {
            var v = Make();
            active = true;
            v.Tick(0f);
            Assert.IsTrue(v.ArrowsLit);
            v.Tick(0.3f); // 0.3 s: second half of the first 0.5 s period
            Assert.IsFalse(v.ArrowsLit);
            v.Tick(0.25f); // 0.55 s
            Assert.IsTrue(v.ArrowsLit);
        }

        [Test]
        public void TrackingLines_RollDown_InsideTheRoomBand()
        {
            var v = Make();
            active = true;
            v.Tick(0f);
            float first = v.Line(0).anchoredPosition.y;
            for (int f = 0; f < 600; f++)
            {
                v.Tick(1f / 60f);
                for (int i = 0; i < v.LineCount; i++)
                {
                    var rt = v.Line(i);
                    float top = -rt.anchoredPosition.y, bottom = top + rt.sizeDelta.y;
                    Assert.GreaterOrEqual(top, RoomFraming.BandTop, "below the HUD");
                    Assert.LessOrEqual(bottom, RoomFraming.BandBottom, "above the narrator box");
                    Assert.LessOrEqual(rt.sizeDelta.y, 4f, "thin");
                    Assert.AreEqual(Mathf.Round(top), top, "whole pixels");
                }
                if (f == 5) Assert.Less(v.Line(0).anchoredPosition.y, first, "moves down");
            }
        }

        [Test]
        public void Jitter_IsSmallAndSideways_AndRendersThroughTheCamera()
        {
            var v = Make();
            active = true;
            var rest = cam.transform.position;
            int jitterFrames = 0;
            for (int f = 0; f < 600; f++)
            {
                v.Tick(1f / 60f);
                var j = v.JitterPx;
                Assert.AreEqual(0, j.y, "sideways only");
                Assert.LessOrEqual(Mathf.Abs(j.x), 2);
                if (j == Vector2Int.zero) continue;
                jitterFrames++;
                var shake = cam.GetComponent<CameraShake>();
                Assert.AreEqual(j, shake.JitterPx);
                shake.Apply();
                Assert.AreEqual(rest.x + j.x / CameraShake.PixelsPerUnit, cam.transform.position.x, 1e-5f);
                shake.Restore();
                Assert.AreEqual(rest, cam.transform.position);
            }
            Assert.Greater(jitterFrames, 0, "some frames jitter");
            Assert.Less(jitterFrames, 300, "only now and then");
        }

        [Test]
        public void TurningOff_LeavesNoCameraOffset()
        {
            var v = Make();
            active = true;
            var rest = cam.transform.position;
            for (int f = 0; f < 600 && v.JitterPx == Vector2Int.zero; f++) v.Tick(1f / 60f);
            Assert.AreNotEqual(Vector2Int.zero, v.JitterPx);
            active = false;
            v.Tick(1f / 60f);
            var shake = cam.GetComponent<CameraShake>();
            Assert.AreEqual(Vector2Int.zero, shake.JitterPx);
            shake.Apply();
            Assert.AreEqual(rest, cam.transform.position, "renders from rest");
            shake.Restore();
            Assert.AreEqual(rest, cam.transform.position);
        }

        [Test]
        public void Jitter_AddsToTheDeathShake_InOneApply()
        {
            var shake = CameraShake.For(cam);
            var rest = cam.transform.position;
            shake.Kick(2, 1f);
            shake.JitterPx = new Vector2Int(1, 0);
            var total = shake.OffsetPx + shake.JitterPx;
            shake.Apply();
            Assert.AreEqual(rest.x + total.x / CameraShake.PixelsPerUnit, cam.transform.position.x, 1e-5f);
            Assert.AreEqual(rest.y + total.y / CameraShake.PixelsPerUnit, cam.transform.position.y, 1e-5f);
            shake.Restore();
            Assert.AreEqual(rest, cam.transform.position);
            shake.Stop();
            Assert.AreEqual(new Vector2Int(1, 0), shake.JitterPx, "Stop leaves the jitter to its owner");
        }

        // The bottom controls line names fast-forward and still fits on one line in its rect.
        [Test]
        public void ControlsLine_NamesFastForward_AndFits()
        {
            StringAssert.Contains("HOLD F FAST", HudView.ControlsLine);
            var hud = HudView.Create(root.transform, null);
            var label = hud.ControlsRect.GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual(HudView.ControlsLine, label.text);
            Assert.LessOrEqual(label.preferredWidth, hud.ControlsRect.rect.width, "one line, inside its rect");
        }
    }
}
