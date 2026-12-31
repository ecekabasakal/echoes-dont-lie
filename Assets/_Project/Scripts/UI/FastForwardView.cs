using System;
using Echoes.Style;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // The look of fast-forward (hold F, DECISIONS 2026-12-30): a VHS tape running fast, in 1-bit.
    //   ">>"            Silkscreen, top centre of the HUD band (between the timer and MEMORIES), blinking at 2 Hz.
    //   tracking lines  three thin dithered white strips (50% checker, partial alpha) rolling down over the room
    //                   view (the band between the HUD and the narrator box), wrapping round; never over HUD text.
    //   jitter          now and then the room view slips 1-2 px sideways for a few frames (CameraShake.JitterPx,
    //                   applied only while URP renders, like the death shake). The overlay UI stays still.
    // Polls isActive every frame; all motion runs on unscaled time (timeScale is 3 while shown, 0 when paused).
    // Off (isActive false, timeScale 0, disabled, destroyed): everything hidden and the jitter zeroed at once.
    public sealed class FastForwardView : MonoBehaviour
    {
        public const int SortingOrder = 9;            // under the HUD (10) and the narrator box (12)
        public const string ArrowsText = ">>";
        public const int ArrowsFontSize = 32;         // Silkscreen is crisp at multiples of 8
        public static readonly Vector2 ArrowsSize = new Vector2(56f, 40f);
        public const float ArrowsTop = 18f;           // from the frame's top; bottom at 58, above the room band (70)
        public const float BlinkHz = 2f;              // on half the period, off half

        public const float LineSpeed = 150f;          // reference px per second, downwards
        public const float LineAlpha = 0.45f;
        static readonly float[] LinePhases = { 0f, 0.38f, 0.71f };  // spread over the band, irregular
        static readonly float[] LineHeights = { 2f, 4f, 2f };

        public const float JitterGapMin = 0.35f, JitterGapMax = 1.2f; // seconds between slips
        public const int JitterFramesMin = 2, JitterFramesMax = 4;

        Func<bool> isActive;
        Canvas canvas;
        RectTransform frame;
        Text arrows;
        readonly RectTransform[] lines = new RectTransform[3];
        float elapsed;
        float nextJitter;
        int jitterFramesLeft;
        Vector2Int jitter;
        CameraShake shake;
        System.Random rng = new System.Random(0x0FF);

        public bool Visible { get; private set; }
        public bool ArrowsLit => Visible && arrows.enabled;
        public Vector2Int JitterPx => jitter;
        public RectTransform Frame => frame;
        public RectTransform ArrowsRect => arrows.rectTransform;
        public Text ArrowsLabel => arrows;
        public int LineCount => lines.Length;
        public RectTransform Line(int i) => lines[i];

        // The camera the jitter moves; Camera.main unless set (tests).
        public Camera TargetCamera { get; set; }

        public static FastForwardView Attach(GameObject host, Func<bool> isActive) => Attach(host, isActive, null);

        // camera: the one the jitter moves (null = Camera.main).
        public static FastForwardView Attach(GameObject host, Func<bool> isActive, Camera camera)
        {
            var view = host.AddComponent<FastForwardView>();
            view.TargetCamera = camera;
            view.isActive = isActive;
            view.Build(host.transform);
            return view;
        }

        void Build(Transform parent)
        {
            canvas = UIFactory.CreateCanvas("FastForward", SortingOrder, parent);
            frame = UIFactory.CreateFrame(canvas.transform);

            arrows = UIFactory.CreateText("Arrows", frame, ArrowsText, ArrowsFontSize, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.Place(arrows.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -ArrowsTop), ArrowsSize);

            var pattern = StyleSprites.UiPattern(DitherMode.Checker2);
            for (int i = 0; i < lines.Length; i++)
            {
                var rt = UIFactory.CreateRect("TrackingLine " + i, frame);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(0f, LineHeights[i]);
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = pattern;
                image.type = Image.Type.Tiled;
                image.color = new Color(1f, 1f, 1f, LineAlpha);
                image.raycastTarget = false;
                lines[i] = rt;
            }
            canvas.gameObject.SetActive(false);
            Visible = false;
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        // One frame (public for EditMode tests, where Update doesn't run).
        public void Tick(float unscaledDt)
        {
            bool on = isActive != null && isActive() && Time.timeScale > 0f;
            if (!on)
            {
                Hide();
                return;
            }
            if (!Visible)
            {
                Visible = true;
                elapsed = 0f;
                nextJitter = NextGap();
                jitterFramesLeft = 0;
                canvas.gameObject.SetActive(true);
            }
            elapsed += Mathf.Max(0f, unscaledDt);

            arrows.enabled = Mathf.Repeat(elapsed * BlinkHz, 1f) < 0.5f;

            float top = RoomFraming.BandTop, band = RoomFraming.BandBottom - RoomFraming.BandTop;
            for (int i = 0; i < lines.Length; i++)
            {
                float y = Mathf.Repeat(elapsed * LineSpeed + LinePhases[i] * band, band - LineHeights[i]);
                lines[i].anchoredPosition = new Vector2(0f, -Mathf.Round(top + y));
            }

            if (jitterFramesLeft > 0)
            {
                if (--jitterFramesLeft == 0) jitter = Vector2Int.zero;
            }
            else if (elapsed >= nextJitter)
            {
                jitterFramesLeft = rng.Next(JitterFramesMin, JitterFramesMax + 1);
                jitter = new Vector2Int((rng.Next(2) == 0 ? -1 : 1) * rng.Next(1, 3), 0);
                nextJitter = elapsed + NextGap();
            }
            SetCameraJitter(jitter);
        }

        float NextGap() => JitterGapMin + (float)rng.NextDouble() * (JitterGapMax - JitterGapMin);

        void SetCameraJitter(Vector2Int px)
        {
            if (shake == null)
            {
                if (px == Vector2Int.zero) return;
                var cam = TargetCamera != null ? TargetCamera : Camera.main;
                shake = CameraShake.For(cam);
                if (shake == null) return;
            }
            shake.JitterPx = px;
        }

        void Hide()
        {
            jitter = Vector2Int.zero;
            jitterFramesLeft = 0;
            if (shake != null) shake.JitterPx = Vector2Int.zero;
            if (!Visible) return;
            Visible = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            Hide();
            if (canvas != null && Application.isPlaying) Destroy(canvas.gameObject); // the component alone removed
        }
    }
}
