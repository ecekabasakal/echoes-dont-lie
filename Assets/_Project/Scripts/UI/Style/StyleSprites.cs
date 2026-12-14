using UnityEngine;

namespace Echoes.Style
{
    // Shape masks for the dither shader, drawn in code (no external art). Only alpha matters.
    public static class StyleSprites
    {
        // Lamp cone in the concept: 220 x 240 px, clip-path polygon(45% 0, 55% 0, 100% 100%, 0 100%).
        public const int ConeWidthPx = 220, ConeHeightPx = 240;

        static Sprite square, lampCone;

        // 1 x 1 unit white square, full-rect, uv 0..1 (needed by the shader's top edge).
        public static Sprite Square => square != null ? square : square = Create("StyleSquare", 4, 4, (x, y) => true, new Vector2(0.5f, 0.5f));

        // Trapezoid cone, 1 unit wide at the bottom, pivot at the top center (hangs from the lamp).
        public static Sprite LampCone => lampCone != null ? lampCone : lampCone = Create("StyleLampCone",
            ConeWidthPx, ConeHeightPx, InCone, new Vector2(0.5f, 1f));

        public static bool InCone(int x, int y)
        {
            float v = 1f - (y + 0.5f) / ConeHeightPx; // 0 at top, 1 at bottom
            float cx = x + 0.5f;
            return cx >= 0.45f * ConeWidthPx * (1f - v) && cx <= ConeWidthPx * (0.55f + 0.45f * v);
        }

        static Sprite Create(string name, int w, int h, System.Func<int, int, bool> on, Vector2 pivot)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[w * h];
            var white = new Color32(255, 255, 255, 255);
            var clear = new Color32(255, 255, 255, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = on(x, y) ? white : clear;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, w, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
