using UnityEngine;

namespace Echoes.Style
{
    // Sprites of the human figure (FigureFrames), built once in code: white shape masks. The player draws them
    // solid; echoes put the Echoes/Dither material on top, so the age pattern (Section 7.3), the forged echo's
    // pattern offset and its glitch work exactly as on the old block.
    public static class FigureSprites
    {
        // 2 reference px per figure pixel at 40 px per tile.
        public const float PixelsPerUnit = 20f;

        // 0.8 x 1 tile = PlayerController.BodySize. Pivot at the center, like the collider.
        public static readonly Vector2 Size = new Vector2(FigureFrames.Width / PixelsPerUnit, FigureFrames.Height / PixelsPerUnit);

        // Title screen figures: 6 reference px per figure pixel (96 x 120, close to the concept's 122 px tall).
        public const int UiScale = 6;

        const int Gutter = 1; // empty column between frames in the atlas

        static Sprite[] world;
        static readonly Sprite[] ui = new Sprite[6];

        public static Sprite For(FigurePose pose)
        {
            if (world == null) world = BuildWorld();
            return world[(int)pose];
        }

        public static Sprite Idle => For(FigurePose.Idle);

        // Scale for a renderer that should cover `bodySize` (world units) with the figure.
        public static Vector3 ScaleFor(Vector2 bodySize) => new Vector3(bodySize.x / Size.x, bodySize.y / Size.y, 1f);

        // One atlas texture for all poses so every figure can batch.
        static Sprite[] BuildWorld()
        {
            int stride = FigureFrames.Width + Gutter;
            int w = stride * FigureFrames.PoseCount, h = FigureFrames.Height;
            var tex = NewTexture("FigureAtlas", w, h);
            var pixels = new Color32[w * h];
            for (int p = 0; p < FigureFrames.PoseCount; p++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < FigureFrames.Width; x++)
                        pixels[y * w + p * stride + x] = FigureFrames.IsOn((FigurePose)p, x, h - 1 - y) ? White : Clear;
            tex.SetPixels32(pixels);
            tex.Apply(false, false); // stays readable (tiny; tests read it)

            var sprites = new Sprite[FigureFrames.PoseCount];
            for (int p = 0; p < sprites.Length; p++)
            {
                var sprite = Sprite.Create(tex, new Rect(p * stride, 0, FigureFrames.Width, h), new Vector2(0.5f, 0.5f),
                    PixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprite.name = "Figure" + (FigurePose)p;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                sprites[p] = sprite;
            }
            return sprites;
        }

        // Idle figure for uGUI (title lineup): the figure at UiScale with the dither pattern baked in (overlay
        // canvases can't use the screen-anchored shader, same as StyleSprites.UiPattern). 1 texel per reference px.
        public static Sprite Ui(DitherMode mode)
        {
            int i = (int)mode;
            if (ui[i] != null) return ui[i];
            int w = FigureFrames.Width * UiScale, h = FigureFrames.Height * UiScale;
            var tex = NewTexture("FigureUi" + mode, w, h);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool on = FigureFrames.IsOn(FigurePose.Idle, x / UiScale, FigureFrames.Height - 1 - y / UiScale);
                    // Pattern phase as in UiPattern: row 0 of the texture's top counts as the screen's top row.
                    pixels[y * w + x] = on && DitherPattern.IsLit(mode, x, 719 - (h - 1 - y)) ? White : Clear;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, false); // stays readable (tiny; tests read it)
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), StyleSprites.UiPixelsPerUnit,
                0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return ui[i] = sprite;
        }

        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Clear = new Color32(255, 255, 255, 0);

        static Texture2D NewTexture(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
    }
}
