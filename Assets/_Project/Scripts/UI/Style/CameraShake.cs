using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoes.Style
{
    // Small death shake (juice, approved 2026-12-17). Lives on the game camera. The offset is applied only
    // while URP renders the frame (beginContextRendering) and removed right after (endContextRendering), so
    // the camera's transform always holds its rest position for everything else (room framing, the final
    // room's pan): the camera can never drift.
    // Context, not camera, events on purpose: the Game camera's PixelPerfectCamera sets an explicit
    // worldToCameraMatrix from the transform in ITS beginCameraRendering handler, which runs before ours (it was
    // enabled first), so moving the transform per camera came too late and the shake never rendered. Applied
    // before any camera begins, the pixel-perfect snap reads the shaken position (whole reference px, so the
    // snap keeps it). Whole reference pixels; a new kick replaces a weaker one and
    // never adds to it. Screen-space overlay canvases are not moved. Scaled time: frozen while paused, and the
    // owner's Blocked check (pause, ending) cancels it outright.
    // JitterPx is a second, independent offset (fast-forward's tape jitter, UI/FastForwardView), added to the
    // shake in the same Apply/Restore pair so the two never fight over the transform. Its owner sets it and
    // zeroes it; Stop() leaves it alone.
    [RequireComponent(typeof(Camera))]
    public sealed class CameraShake : MonoBehaviour
    {
        public const float PixelsPerUnit = 40f;
        public const float StepSeconds = 1f / 30f; // a new direction 30 times a second

        // Fixed direction pattern (no randomness, no allocation).
        static readonly Vector2Int[] Pattern =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, -1), new Vector2Int(1, 1),
            new Vector2Int(-1, 0), new Vector2Int(1, -1), new Vector2Int(0, 1), new Vector2Int(-1, -1),
        };

        int amplitudePx;
        float duration;
        float elapsed;
        Camera cam;
        Vector3 restPosition;
        bool applied;

        public System.Func<bool> Blocked;

        public bool IsShaking => amplitudePx > 0 && elapsed < duration;
        public Vector2Int OffsetPx { get; private set; }
        public Vector2Int JitterPx { get; set; }

        public static CameraShake For(Camera camera)
        {
            if (camera == null) return null;
            return camera.TryGetComponent(out CameraShake s) ? s : camera.gameObject.AddComponent<CameraShake>();
        }

        public void Kick(int px, float seconds)
        {
            if (px <= 0 || seconds <= 0f || (Blocked != null && Blocked())) return;
            int now = CurrentAmplitude();
            if (now >= px) return; // a stronger shake is running: keep it, never stack
            amplitudePx = px;
            duration = seconds;
            elapsed = 0f;
            OffsetPx = ComputeOffset();
        }

        public void Stop()
        {
            amplitudePx = 0;
            elapsed = duration;
            OffsetPx = Vector2Int.zero;
        }

        void Awake() => cam = GetComponent<Camera>();

        void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += OnBeginContext;
            RenderPipelineManager.endContextRendering += OnEndContext;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= OnBeginContext;
            RenderPipelineManager.endContextRendering -= OnEndContext;
            Restore();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (!IsShaking) { OffsetPx = Vector2Int.zero; return; }
            if (Blocked != null && Blocked()) { Stop(); return; }
            elapsed += dt;
            OffsetPx = IsShaking ? ComputeOffset() : Vector2Int.zero;
            if (!IsShaking) amplitudePx = 0;
        }

        int CurrentAmplitude() => IsShaking ? Mathf.CeilToInt(amplitudePx * (1f - elapsed / duration)) : 0;

        Vector2Int ComputeOffset()
        {
            int a = CurrentAmplitude();
            var dir = Pattern[Mathf.FloorToInt(elapsed / StepSeconds) % Pattern.Length];
            return new Vector2Int(dir.x * a, dir.y * a);
        }

        void OnBeginContext(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (cameras != null && cameras.Contains(cam)) Apply();
        }

        // If a frame throws before this runs, the next completed frame restores (Apply never stacks while applied).
        void OnEndContext(ScriptableRenderContext context, List<Camera> cameras) => Restore();

        // Public for EditMode tests (no rendering there): Apply before drawing, Restore after.
        public void Apply()
        {
            var total = OffsetPx + JitterPx;
            if (applied || total == Vector2Int.zero) return;
            restPosition = transform.position;
            transform.position = restPosition + new Vector3(total.x / PixelsPerUnit, total.y / PixelsPerUnit, 0f);
            applied = true;
        }

        public void Restore()
        {
            if (!applied) return;
            transform.position = restPosition;
            applied = false;
        }
    }
}
