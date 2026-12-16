using UnityEngine;

namespace Echoes.Style
{
    // Light leaking through the final room's cracked wall (docs/concept/concept-final.html): a 150x180 px cone of
    // 2 px checker, narrow at the wall (40%-60% of its height) and wide to the left, whose opacity steps through
    //   @keyframes edlFlicker { 0%,100% .35; 45% .2; 50% .5; 53% .15; 58% .4 }  4s steps(1) infinite
    // (the concept-final keyframes; the room lamp's are fainter, LampFlicker). Deterministic from unscaled time.
    // Place this GameObject at the middle of the cone's narrow end (the wall face); it extends to the left.
    public sealed class CrackLight : MonoBehaviour
    {
        public const int WidthPx = 150, HeightPx = 180;
        public const float PixelsPerUnit = 40f; // reference px per tile
        public const int SortingOrder = -100;

        static readonly float[] KeyTimes = { 0f, 1.8f, 2.0f, 2.12f, 2.32f };
        static readonly float[] KeyOpacity = { 0.35f, 0.2f, 0.5f, 0.15f, 0.4f };

        static Sprite cone;
        SpriteRenderer coneRenderer;
        float lastOpacity = -1f;

        public static float Opacity(float seconds)
        {
            float t = Mathf.Repeat(seconds, LampFlicker.PeriodSeconds);
            int i = KeyTimes.Length - 1;
            while (i > 0 && t < KeyTimes[i]) i--;
            return KeyOpacity[i];
        }

        // Concept clip-path polygon(100% 40%, 100% 60%, 0 100%, 0 0): full height at the left, 20% at the right.
        public static bool InCone(int x, int y)
        {
            float u = (x + 0.5f) / WidthPx;          // 0 left .. 1 right
            float half = 0.5f - 0.4f * u;            // half height as a fraction of HeightPx
            float v = (y + 0.5f) / HeightPx - 0.5f;  // -0.5 bottom .. 0.5 top
            return Mathf.Abs(v) <= half;
        }

        static Sprite Cone
        {
            get
            {
                if (cone != null) return cone;
                var tex = new Texture2D(WidthPx, HeightPx, TextureFormat.RGBA32, false)
                {
                    name = "CrackLightCone",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                var pixels = new Color32[WidthPx * HeightPx];
                for (int y = 0; y < HeightPx; y++)
                    for (int x = 0; x < WidthPx; x++)
                        pixels[y * WidthPx + x] = InCone(x, y) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                cone = Sprite.Create(tex, new Rect(0, 0, WidthPx, HeightPx), new Vector2(1f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                cone.name = tex.name;
                cone.hideFlags = HideFlags.HideAndDontSave;
                return cone;
            }
        }

        void Awake()
        {
            coneRenderer = gameObject.AddComponent<SpriteRenderer>();
            coneRenderer.sprite = Cone;
            coneRenderer.sharedMaterial = DitherMaterials.For(DitherMode.Checker2);
            coneRenderer.sortingOrder = SortingOrder;
            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            float a = Opacity(Time.unscaledTime);
            if (a == lastOpacity) return;
            lastOpacity = a;
            coneRenderer.color = new Color(1f, 1f, 1f, a);
        }
    }
}
