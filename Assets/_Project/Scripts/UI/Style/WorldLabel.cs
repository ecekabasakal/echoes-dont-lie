using Echoes.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.Style
{
    // Text drawn in the room (EXIT signs, crash dialog labels): a small world-space uGUI canvas, so it uses the
    // same fonts (UIFactory) and the always-included UI shader as the HUD. 1 canvas unit = 1 reference pixel
    // (40 per tile), so font sizes match the concept CSS. Built once; nothing updates per frame.
    public static class WorldLabel
    {
        public const float PixelsPerUnit = 40f;

        // Above the blocks they are written on (sorting order 0).
        // In front of the player (PlayerFigure.SortingOrder 2), so an EXIT sign stays readable with the player in
        // the doorway; behind juice particles (5).
        public const int DefaultSortingOrder = 3;

        // A label box of sizeWorld (world units) centered at localCenter (parent space).
        public static Text Create(Transform parent, string name, string value, Vector2 localCenter, Vector2 sizeWorld,
            int fontSize, Font font, Color color, TextAnchor alignment, int sortingOrder = DefaultSortingOrder, int layer = 0)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.localPosition = new Vector3(localCenter.x, localCenter.y, 0f);
            rt.localScale = new Vector3(1f / PixelsPerUnit, 1f / PixelsPerUnit, 1f);
            rt.sizeDelta = sizeWorld * PixelsPerUnit;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = sortingOrder;

            var text = UIFactory.CreateText("Text", go.transform, value, fontSize, alignment, font);
            UIFactory.Stretch(text.rectTransform);
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            // Never spill out of the box: shrink if the built-in font runs wider than the concept font.
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(8, fontSize / 2);
            text.resizeTextMaxSize = fontSize;
            return text;
        }
    }
}
