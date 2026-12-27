using UnityEngine;

namespace Echoes.Style
{
    // Drives the camera background. Two modes:
    // - Cycle (title screen), like the concept CSS:
    //     @keyframes edlShift { 0% #1E1650, 33% #0E3D45, 66% #3A1347, 100% #1E1650 }  18s ease-in-out infinite
    //   ease-in-out applies per keyframe segment.
    // - Room (in game, approved change 2026-12-26): ShowRoom holds one fixed color (RoomPalette) and fades to
    //   it from the color on screen in FadeSeconds when the room changes; nothing moves while a room is played.
    // Colors interpolate in sRGB (gamma) space, like CSS and like Camera.backgroundColor expects. Unscaled time,
    // so the cycle and the fade keep moving while the game is paused. A PaletteLock other than Shifting wins.
    [RequireComponent(typeof(Camera))]
    public sealed class BackgroundCycler : MonoBehaviour
    {
        public const float CycleSeconds = 18f;
        public const float FadeSeconds = 0.5f;

        public static readonly Color32 Indigo = new Color32(0x1E, 0x16, 0x50, 0xFF);
        public static readonly Color32 Teal = new Color32(0x0E, 0x3D, 0x45, 0xFF);
        public static readonly Color32 Plum = new Color32(0x3A, 0x13, 0x47, 0xFF);
        public static readonly Color32 Crimson = new Color32(0x4A, 0x10, 0x20, 0xFF);

        static readonly float[] KeyTimes = { 0f, 0.33f, 0.66f, 1f };
        static readonly Color32[] KeyColors = { Indigo, Teal, Plum, Indigo };

        [SerializeField] PaletteLock paletteLock = PaletteLock.Shifting;
        [SerializeField] float timeOffset;

        Camera cam;
        bool roomMode;
        Color fadeFrom, roomColor;
        float fadeStart;

        // The color the background shows now (last applied by any cycler; indigo before the first). UI that
        // draws "background-colored" text (the selected menu entry) reads it.
        public static Color Current { get; private set; } = Indigo;

        // Adds a cycler to the camera unless it has one. Null camera: nothing.
        public static BackgroundCycler Ensure(Camera camera)
        {
            if (camera == null) return null;
            var cycler = camera.GetComponent<BackgroundCycler>();
            return cycler != null ? cycler : camera.gameObject.AddComponent<BackgroundCycler>();
        }

        public PaletteLock Lock
        {
            get => paletteLock;
            set { paletteLock = value; Apply(); }
        }

        // Room mode: hold `color` from now on, fading from the color on screen. The same color again (restart,
        // loop reset) changes nothing.
        public void ShowRoom(Color color)
        {
            if (roomMode && color == roomColor) return;
            fadeFrom = Current;
            roomColor = color;
            fadeStart = Time.unscaledTime;
            roomMode = true;
            Apply();
        }

        // The room fade `elapsed` seconds after it started: linear from `from` to `to`, then `to` for good.
        public static Color EvaluateFade(Color from, Color to, float elapsed) =>
            elapsed >= FadeSeconds ? to : Color.Lerp(from, to, elapsed / FadeSeconds);

        public static Color Evaluate(PaletteLock palette, float seconds)
        {
            switch (palette)
            {
                case PaletteLock.Indigo: return Indigo;
                case PaletteLock.Teal: return Teal;
                case PaletteLock.Plum: return Plum;
                case PaletteLock.Crimson: return Crimson;
                default: return EvaluateShifting(seconds);
            }
        }

        public static Color EvaluateShifting(float seconds)
        {
            float p = Mathf.Repeat(seconds, CycleSeconds) / CycleSeconds;
            for (int i = 1; i < KeyTimes.Length; i++)
            {
                if (p > KeyTimes[i]) continue;
                float k = (p - KeyTimes[i - 1]) / (KeyTimes[i] - KeyTimes[i - 1]);
                return Color.LerpUnclamped(KeyColors[i - 1], KeyColors[i], CssEase.EaseInOut(k));
            }
            return KeyColors[KeyColors.Length - 1];
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            Apply();
        }

        void Update() => Apply();

        void OnValidate() => Apply();

        void Apply()
        {
            if (cam == null && !TryGetComponent(out cam)) return; // edit mode: Awake has not run
            Color c;
            if (roomMode && paletteLock == PaletteLock.Shifting)
                c = EvaluateFade(fadeFrom, roomColor, Application.isPlaying ? Time.unscaledTime - fadeStart : FadeSeconds);
            else
                c = Evaluate(paletteLock, Application.isPlaying ? Time.unscaledTime + timeOffset : timeOffset);
            cam.backgroundColor = c;
            Current = c;
        }
    }
}
