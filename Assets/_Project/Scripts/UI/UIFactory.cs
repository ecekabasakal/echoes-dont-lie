using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Echoes.UI
{
    // uGUI building blocks for Style E: screen-space canvases at the 1280x720 reference resolution, white text.
    // Everything is created in code.
    //
    // Fonts live here and only here: HeadingFont (Silkscreen in the concept: headings, labels, menu entries,
    // the big seconds counter) and BodyFont (VT323: narrator, HUD text, notes), SIL OFL 1.1, from
    // Art/Fonts/Resources (see Art/Fonts/README.md). Pixel fonts: Silkscreen is crisp at multiples of 8 px,
    // VT323 at 25 and 50 px. Unity's built-in font is the fallback if a font asset is missing.
    public static class UIFactory
    {
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        // Indigo, the first key of the title background cycle (Section 7.1; rooms use Style.RoomPalette). The live background is
        // Style.BackgroundCycler.Current.
        public static readonly Color BackgroundColor = new Color32(0x1E, 0x16, 0x50, 0xFF);
        public static readonly Color TextColor = Color.white;
        public static readonly Color TextDimColor = new Color32(0xDC, 0xDC, 0xDC, 0xFF); // concept #DCDCDC
        public static readonly Color TextFaintColor = new Color32(0xE6, 0xE6, 0xE6, 0xFF); // concept #E6E6E6
        public static readonly Color InkOnWhiteColor = new Color32(0x11, 0x11, 0x11, 0xFF); // concept #111111
        public static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.5f);

        public const string HeadingFontResource = "Silkscreen-Regular";
        public const string BodyFontResource = "VT323-Regular";

        static Font builtinFont, headingFont, bodyFont;

        static Font BuiltinFont => builtinFont != null ? builtinFont : builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Font HeadingFont => headingFont != null ? headingFont : headingFont = Load(HeadingFontResource);
        public static Font BodyFont => bodyFont != null ? bodyFont : bodyFont = Load(BodyFontResource);
        public static Font DefaultFont => BodyFont;

        static Font Load(string resource)
        {
            var font = Resources.Load<Font>(resource);
            if (font != null) return font;
            Debug.LogError($"Font resource '{resource}' not found; using the built-in font.");
            return BuiltinFont;
        }

        // Keyboard/gamepad navigation through the Input System UI module: its default UI actions, with Numpad
        // Enter added to Submit (the default binds only the keys with the Submit usage: Enter, not Numpad Enter).
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.SetActive(false); // the module enables its actions in OnEnable: set them up first
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            // This event system's own copy (the shared defaults stay untouched), freed with it (UIActionsOwner).
            var actions = go.AddComponent<UIActionsOwner>().Actions;
            actions.UI.Submit.AddBinding(NumpadEnterPath);
            module.actionsAsset = actions.asset; // re-points every assigned action to this copy, by name
            go.SetActive(true);
        }

        public const string NumpadEnterPath = "<Keyboard>/numpadEnter";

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
            // Expand: the whole 1280x720 reference always fits, like the game camera's 16:9 view (pixel-perfect
            // camera, stretch-fill: letterboxed or pillarboxed at other aspect ratios). Lay content out in
            // CreateFrame so it lines up with that view at every aspect ratio.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // The 1280x720 reference frame, centred on the canvas: it covers exactly the game camera's view at any
        // screen size, so reference positions (concept CSS, 40 px per tile) hold everywhere. Full-screen panels
        // (backgrounds, dim overlays) go on the canvas itself so they also cover the bars around the frame.
        public static RectTransform CreateFrame(Transform canvas)
        {
            var rt = CreateRect("Frame", canvas);
            Place(rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ReferenceWidth, ReferenceHeight));
            return rt;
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
