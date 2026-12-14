using UnityEngine;

namespace Echoes.Player
{
    /// <summary>Graybox player visual: a white 0.8 x 1 unit block, generated once and cached.</summary>
    public static class PlayerPlaceholderSprite
    {
        const int PixelsPerUnit = 10;
        const int WidthPx = 8;   // 0.8 units
        const int HeightPx = 10; // 1.0 units

        static Sprite _sprite;

        public static Sprite Get()
        {
            if (_sprite != null) return _sprite;

            var tex = new Texture2D(WidthPx, HeightPx, TextureFormat.RGBA32, false)
            {
                name = "PlayerPlaceholder",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[WidthPx * HeightPx];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            _sprite = Sprite.Create(tex, new Rect(0, 0, WidthPx, HeightPx), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            _sprite.name = "PlayerPlaceholder";
            _sprite.hideFlags = HideFlags.HideAndDontSave;
            return _sprite;
        }
    }
}
