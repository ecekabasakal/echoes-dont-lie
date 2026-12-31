using System.Collections;
using System.Collections.Generic;
using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Fast-forward's look in the real player loop: runs on unscaled time at timeScale 3, the tape jitter reaches
    // the view the pixel-perfect camera renders (frame callbacks raised as in CameraShakeRenderTests), and when
    // it ends (isActive false, pause, disable, destroy) nothing is left: hidden, camera renders from rest.
    public class FastForwardViewRunTests
    {
        const float Ppu = 40f;

        sealed class FrameEvents : RenderPipeline
        {
            protected override void Render(ScriptableRenderContext context, List<Camera> cameras) { }

            public static Vector2 Rendered(Camera cam, CameraShake shake)
            {
                var ctx = default(ScriptableRenderContext);
                BeginContextRendering(ctx, new List<Camera> { cam });
                BeginCameraRendering(ctx, cam);
                var m = cam.worldToCameraMatrix;
                var rendered = new Vector2(-m.m03, -m.m13);
                EndCameraRendering(ctx, cam);
                if (shake != null) shake.Restore(); // = its endContextRendering handler
                return rendered;
            }
        }

        GameObject camGo, host;
        bool active;
        float savedTimeScale;

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            active = false;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            if (host != null) Object.Destroy(host);
            if (camGo != null) Object.Destroy(camGo);
        }

        Camera MakeGameCamera(Vector3 rest)
        {
            camGo = new GameObject("FastForwardCamera");
            camGo.transform.position = rest;
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = (int)Ppu;
            ppc.refResolutionX = 1280;
            ppc.refResolutionY = 720;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            return cam;
        }

        FastForwardView Make(Camera cam)
        {
            host = new GameObject("FastForwardHost");
            var view = FastForwardView.Attach(host, () => active);
            view.TargetCamera = cam;
            return view;
        }

        static bool Shown(FastForwardView v) => v.Frame.parent.gameObject.activeInHierarchy;

        [UnityTest]
        public IEnumerator Jitter_Renders_ThenEndsAtRest()
        {
            var rest = new Vector3(16f, 9f, -10f);
            var cam = MakeGameCamera(rest);
            var view = Make(cam);
            yield return null;
            Assert.IsFalse(view.Visible, "hidden by default");

            active = true;
            Time.timeScale = 3f;
            yield return null;
            Assert.IsTrue(view.Visible);
            Assert.IsTrue(Shown(view));

            int jittered = 0;
            for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until && jittered < 3;)
            {
                yield return null;
                var shake = cam.GetComponent<CameraShake>();
                if (shake == null || view.JitterPx == Vector2Int.zero) continue;
                var r = FrameEvents.Rendered(cam, shake);
                Assert.AreEqual(rest.x + view.JitterPx.x / Ppu, r.x, 1e-4f, "the jittered view is what renders");
                Assert.AreEqual(rest.y, r.y, 1e-4f);
                Assert.AreEqual(rest, cam.transform.position, "transform at rest after the frame");
                jittered++;
            }
            Assert.Greater(jittered, 0, "jitter seen within 5 s");

            active = false;
            yield return null;
            Assert.IsFalse(view.Visible);
            Assert.IsFalse(Shown(view));
            var s = cam.GetComponent<CameraShake>();
            Assert.AreEqual(Vector2Int.zero, s.JitterPx);
            var end = FrameEvents.Rendered(cam, s);
            Assert.AreEqual(rest.x, end.x, 1e-4f, "renders from rest once off");
            Assert.AreEqual(rest.y, end.y, 1e-4f);
            Assert.AreEqual(rest, cam.transform.position);
        }

        [UnityTest]
        public IEnumerator Animates_OnUnscaledTime_AndHidesWhilePaused()
        {
            var cam = MakeGameCamera(Vector3.back * 10f);
            var view = Make(cam);
            active = true;
            Time.timeScale = 3f;
            yield return null;
            yield return null;
            float y = view.Line(0).anchoredPosition.y;
            yield return new WaitForSecondsRealtime(0.1f); // unscaled: 15 px at 150 px/s
            Assert.AreNotEqual(y, view.Line(0).anchoredPosition.y, "lines roll");

            Time.timeScale = 0f; // pause
            yield return null;
            Assert.IsFalse(view.Visible);
            Assert.IsFalse(Shown(view));
            Assert.AreEqual(Vector2Int.zero, view.JitterPx);
        }

        [UnityTest]
        public IEnumerator DisableAndDestroy_LeaveNothing()
        {
            var rest = new Vector3(3f, 4f, -10f);
            var cam = MakeGameCamera(rest);
            var view = Make(cam);
            active = true;
            for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until && view.JitterPx == Vector2Int.zero;) yield return null;
            var shake = cam.GetComponent<CameraShake>();
            Assert.IsNotNull(shake);
            Assert.AreNotEqual(Vector2Int.zero, shake.JitterPx);

            view.enabled = false;
            Assert.IsFalse(view.Visible);
            Assert.IsFalse(Shown(view));
            Assert.AreEqual(Vector2Int.zero, shake.JitterPx);

            view.enabled = true;
            for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until && view.JitterPx == Vector2Int.zero;) yield return null;
            Assert.AreNotEqual(Vector2Int.zero, shake.JitterPx);
            var canvas = view.Frame.parent.gameObject;
            Object.Destroy(view);
            yield return null;
            Assert.AreEqual(Vector2Int.zero, shake.JitterPx);
            Assert.IsTrue(canvas == null, "its canvas goes with it");
            Assert.AreEqual(rest.x, FrameEvents.Rendered(cam, shake).x, 1e-4f);
        }
    }
}
