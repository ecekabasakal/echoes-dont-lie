using UnityEngine;

namespace Echoes.Style
{
    // Shape masks for the dither shader, drawn in code (no external art). Only alpha matters.
    public static class StyleSprites
    {
        // Lamp cone in the concept: 220 x 240 px, clip-path polygon(45% 0, 55% 0, 100% 100%, 0 100%).
        public const int ConeWidthPx = 220, ConeHeightPx = 240;

        // UI pattern tiles: 36 px repeats every dither period (2, 4, 6, 9, 12).
        public const int UiPatternPx = 36;

        // uGUI maps sprite pixels to canvas units through the canvas' referencePixelsPerUnit (default 100), so
        // a UI sprite at 100 px per unit draws 1 texel per reference pixel.
        public const float UiPixelsPerUnit = 100f;

        static Sprite square, lampCone, pipeBand;
        static readonly Sprite[] uiPatterns = new Sprite[6];

        // A tile of the dither pattern for uGUI Images (Image.Type.Tiled): HUD memory slots, title figures,
        // title floor. Baked from DitherPattern, the C# mirror of the shader. Overlay canvases can't use the
        // screen-anchored shader, so the UI uses these instead.
        public static Sprite UiPattern(DitherMode mode)
        {
            int i = (int)mode;
            if (uiPatterns[i] != null) return uiPatterns[i];
            // DitherPattern counts y bottom-up from a 720 px screen; flip so row 0 of the tile is the CSS top row.
            var sprite = Create("StyleUi" + mode, UiPatternPx, UiPatternPx,
                (x, y) => DitherPattern.IsLit(mode, x, 719 - (UiPatternPx - 1 - y)), new Vector2(0.5f, 0.5f),
                UiPixelsPerUnit, TextureWrapMode.Repeat);
            return uiPatterns[i] = sprite;
        }

        // One tile (40 x 26 px, 40 px per unit) of the ceiling pipe band (concept: border-top/bottom 4px, a 4 px
        // rib every 40 px). Full-rect so SpriteRenderer's Tiled draw mode repeats it along the ceiling.
        public const int PipeTilePx = 40, PipeHeightPx = 26, PipeLinePx = 4;
        public static Sprite PipeBand => pipeBand != null ? pipeBand : pipeBand = Create("StylePipeBand", PipeTilePx, PipeHeightPx,
            (x, y) => y < PipeLinePx || y >= PipeHeightPx - PipeLinePx || x < PipeLinePx, new Vector2(0.5f, 0.5f), PipeTilePx,
            TextureWrapMode.Clamp);

        // 1 x 1 unit white square, full-rect, uv 0..1 (needed by the shader's top edge).
        public static Sprite Square => square != null ? square : square = Create("StyleSquare", 4, 4, (x, y) => true, new Vector2(0.5f, 0.5f), 4f, TextureWrapMode.Clamp);

        // Trapezoid cone, 1 unit wide at the bottom, pivot at the top center (hangs from the lamp).
        public static Sprite LampCone => lampCone != null ? lampCone : lampCone = Create("StyleLampCone",
            ConeWidthPx, ConeHeightPx, InCone, new Vector2(0.5f, 1f), ConeWidthPx, TextureWrapMode.Clamp);

        public static bool InCone(int x, int y)
        {
            float v = 1f - (y + 0.5f) / ConeHeightPx; // 0 at top, 1 at bottom
            float cx = x + 0.5f;
            return cx >= 0.45f * ConeWidthPx * (1f - v) && cx <= ConeWidthPx * (0.55f + 0.45f * v);
        }

        static Sprite Create(string name, int w, int h, System.Func<int, int, bool> on, Vector2 pivot,
            float pixelsPerUnit, TextureWrapMode wrap)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = wrap,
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
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
