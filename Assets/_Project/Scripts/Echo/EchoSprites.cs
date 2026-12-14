using UnityEngine;

namespace Echoes.Recording
{
    // Placeholder graybox sprites drawn in code (white only, Section 7.1). Created once and cached.
    public static class EchoSprites
    {
        static Sprite block;
        static Sprite cross;

        // 1x1 unit white 50% checker (the "echo, last loop" look from Section 7.3, as a texture for M1).
        public static Sprite Block => block != null ? block : block = CreateChecker();

        // 1x1 unit white "X" marker left where an echo died.
        public static Sprite Cross => cross != null ? cross : cross = CreateCross();

        static Sprite CreateChecker()
        {
            const int size = 8;
            var tex = NewTexture("EchoChecker", size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = ((x + y) & 1) == 0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            return Finish(tex, pixels, size);
        }

        static Sprite CreateCross()
        {
            const int size = 8;
            var tex = NewTexture("EchoDeathMarker", size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = x == y || x == size - 1 - y ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            return Finish(tex, pixels, size);
        }

        static Texture2D NewTexture(string name, int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

        static Sprite Finish(Texture2D tex, Color32[] pixels, int size)
        {
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
