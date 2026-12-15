using UnityEngine;

namespace Echoes.Style
{
    // Drives the camera background like the concept CSS:
    //   @keyframes edlShift { 0% #1E1650, 33% #0E3D45, 66% #3A1347, 100% #1E1650 }  18s ease-in-out infinite
    // ease-in-out applies per keyframe segment; colors interpolate in sRGB (gamma) space, like CSS and like
    // Camera.backgroundColor expects. Unscaled time, so it keeps moving while the game is paused.
    [RequireComponent(typeof(Camera))]
    public sealed class BackgroundCycler : MonoBehaviour
    {
        public const float CycleSeconds = 18f;

        public static readonly Color32 Indigo = new Color32(0x1E, 0x16, 0x50, 0xFF);
        public static readonly Color32 Teal = new Color32(0x0E, 0x3D, 0x45, 0xFF);
        public static readonly Color32 Plum = new Color32(0x3A, 0x13, 0x47, 0xFF);
        public static readonly Color32 Crimson = new Color32(0x4A, 0x10, 0x20, 0xFF);

        static readonly float[] KeyTimes = { 0f, 0.33f, 0.66f, 1f };
        static readonly Color32[] KeyColors = { Indigo, Teal, Plum, Indigo };

        [SerializeField] PaletteLock paletteLock = PaletteLock.Shifting;
        [SerializeField] float timeOffset;

        Camera cam;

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

        void OnValidate()
        {
            if (cam == null) cam = GetComponent<Camera>();
            Apply();
        }

        void Apply()
        {
            if (cam == null) return;
            float t = Application.isPlaying ? Time.unscaledTime + timeOffset : timeOffset;
            var c = Evaluate(paletteLock, t);
            cam.backgroundColor = c;
            Current = c;
        }
    }
}
