using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Echoes.UI
{
    // uGUI building blocks for Style E: screen-space canvases at the 1280x720 reference resolution, white text.
    // Everything is created in code.
    //
    // Fonts live here and only here: HeadingFont (Silkscreen in the concept: headings, labels, menu entries,
    // the big seconds counter) and BodyFont (VT323: narrator, HUD text, notes). Both are Unity's built-in font
    // until the font license check; swapping in the real fonts is a change to these two properties.
    public static class UIFactory
    {
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        // Indigo, the first key of the background cycle (Section 7.1). The live background is
        // Style.BackgroundCycler.Current.
        public static readonly Color BackgroundColor = new Color32(0x1E, 0x16, 0x50, 0xFF);
        public static readonly Color TextColor = Color.white;
        public static readonly Color TextDimColor = new Color32(0xDC, 0xDC, 0xDC, 0xFF); // concept #DCDCDC
        public static readonly Color TextFaintColor = new Color32(0xE6, 0xE6, 0xE6, 0xFF); // concept #E6E6E6
        public static readonly Color InkOnWhiteColor = new Color32(0x11, 0x11, 0x11, 0xFF); // concept #111111
        public static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.5f);

        static Font builtinFont;

        static Font BuiltinFont => builtinFont != null ? builtinFont : builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Font HeadingFont => BuiltinFont;
        public static Font BodyFont => BuiltinFont;
        public static Font DefaultFont => BodyFont;

        // Keyboard/gamepad navigation through the Input System UI module (its default UI actions).
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Full-screen rectangle (background or dark overlay).
        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            Stretch(rt);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(string name, Transform parent, string value, int size, TextAnchor alignment, Font font = null)
        {
            var rt = CreateRect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font != null ? font : BodyFont;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = TextColor;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        // A plain colored rectangle placed from the top-left corner like the concept CSS (left, top, w, h).
        public static Image CreateBox(string name, Transform parent, Color color, float left, float top, float width, float height)
        {
            var rt = CreateRect(name, parent);
            PlaceTopLeft(rt, left, top, width, height);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // Concept CSS position: left/top from the screen's top-left corner, in reference pixels.
        public static void PlaceTopLeft(RectTransform rt, float left, float top, float width, float height) =>
            Place(rt, new Vector2(0f, 1f), new Vector2(left, -top), new Vector2(width, height));

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // Places a rect by anchor/pivot (both the same point, 0..1) at a pixel offset from that point.
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
        }
    }
}
