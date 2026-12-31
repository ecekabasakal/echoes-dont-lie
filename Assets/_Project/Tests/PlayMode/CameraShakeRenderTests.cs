using System.Collections;
using System.Collections.Generic;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // The shake must reach the view matrix the camera renders with, on a camera set up like the Game scene's
    // (PixelPerfectCamera enabled before the shake, so its beginCameraRendering handler runs first and sets an
    // explicit worldToCameraMatrix). Regression: QA 2026-12-28, the shake never rendered in the build.
    // Batchmode -nographics renders nothing, so the frame's begin callbacks are raised in URP's order (context
    // begin, camera begin) through RenderPipeline's own static raisers: every real subscriber runs, in its real
    // order. The end-of-context event is not raised (engine subscribers there need a real context); the shake's
    // handler for it only calls Restore, which the test calls instead.
    public class CameraShakeRenderTests
    {
        const float Ppu = 40f;

        sealed class FrameEvents : RenderPipeline
        {
            protected override void Render(ScriptableRenderContext context, List<Camera> cameras) { }

            // Raises one frame's callbacks; `during` runs where URP draws (after every camera-begin handler).
            public static void Frame(Camera cam, CameraShake shake, System.Action during)
            {
                var ctx = default(ScriptableRenderContext);
                BeginContextRendering(ctx, new List<Camera> { cam });
                BeginCameraRendering(ctx, cam);
                during();
                EndCameraRendering(ctx, cam);
                if (shake != null) shake.Restore(); // = its endContextRendering handler
            }
        }

        GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.Destroy(go);
        }

        Camera MakeGameCamera(Vector3 rest)
        {
            go = new GameObject("ShakeRenderCamera");
            go.transform.position = rest;
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            var ppc = go.AddComponent<PixelPerfectCamera>(); // as SceneGenerator: enabled first
            ppc.assetsPPU = (int)Ppu;
            ppc.refResolutionX = 1280;
            ppc.refResolutionY = 720;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            return cam;
        }

        // Camera position the view matrix renders from (no rotation: view = Scale(1,1,-1) * Translate(-pos)).
        static Vector2 RenderedPosition(Camera cam)
        {
            var m = cam.worldToCameraMatrix;
            return new Vector2(-m.m03, -m.m13);
        }

        [UnityTest]
        public IEnumerator Shake_MovesTheRenderedView_ThroughPixelPerfectCamera()
        {
            var rest = new Vector3(16f, 9f, -10f);
            var cam = MakeGameCamera(rest);
            yield return null; // Awake/OnEnable of both components
            var shake = CameraShake.For(cam);
            yield return null;

            Vector2 rendered = Vector2.zero;
            FrameEvents.Frame(cam, shake, () => rendered = RenderedPosition(cam));
            Assert.AreEqual(rest.x, rendered.x, 1e-4f, "no shake: renders from rest");
            Assert.AreEqual(rest.y, rendered.y, 1e-4f);

            shake.Kick(GameJuice.PlayerDeathShakePx, GameJuice.PlayerDeathShakeSeconds);
            var offset = shake.OffsetPx;
            Assert.AreNotEqual(Vector2Int.zero, offset);
            FrameEvents.Frame(cam, shake, () => rendered = RenderedPosition(cam));
            Assert.AreEqual(rest.x + offset.x / Ppu, rendered.x, 1e-4f, "the shaken view is what renders");
            Assert.AreEqual(rest.y + offset.y / Ppu, rendered.y, 1e-4f);
            Assert.AreEqual(rest, cam.transform.position, "transform back at rest after the frame");

            // Every frame of the shake renders offset by the shake's current offset, then rest again.
            int shakenFrames = 0;
            while (shake.IsShaking)
            {
                yield return null;
                var o = shake.OffsetPx;
                FrameEvents.Frame(cam, shake, () => rendered = RenderedPosition(cam));
                Assert.AreEqual(rest.x + o.x / Ppu, rendered.x, 1e-4f);
                Assert.AreEqual(rest.y + o.y / Ppu, rendered.y, 1e-4f);
                if (o != Vector2Int.zero) shakenFrames++;
            }
            Assert.Greater(shakenFrames, 0);
            FrameEvents.Frame(cam, shake, () => rendered = RenderedPosition(cam));
            Assert.AreEqual(rest.x, rendered.x, 1e-4f, "back to rest when it ends");
            Assert.AreEqual(rest.y, rendered.y, 1e-4f);
        }
    }
}
