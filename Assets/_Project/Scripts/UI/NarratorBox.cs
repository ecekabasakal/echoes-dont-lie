using Echoes.Narrator;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // The narrator box at the bottom of the screen, placed as in docs/concept/concept-gameplay-2-1.html:
    // left 40, top 616, 1200x76 (1280x720 reference), 4 px white border, black 35% fill, "NARRATOR >" label
    // (16 px) then the line, 22 px padding and 24 px gap. Built-in font until the font license check; the line
    // uses up to LineFontSize (the concept's 34 px is for VT323, which is much narrower than the built-in
    // font) and shrinks so the whole line fits on one row.
    //
    // Show(queue) once per frame. A line's prefixes are built once when it starts, so typing allocates
    // nothing per frame. The box is visible only while a line is on screen.
    public sealed class NarratorBox : MonoBehaviour
    {
        public const string Label = "NARRATOR >";
        public static readonly Vector2 BoxPosition = new Vector2(40f, 616f); // left, top
        public static readonly Vector2 BoxSize = new Vector2(1200f, 76f);
        public const float Border = 4f;
        public const float Padding = 22f;
        public const float Gap = 24f;
        public const int LabelFontSize = 16;
        public const int LineFontSize = 30;
        public const int MinLineFontSize = 18;
        public static readonly Color FillColor = new Color(0f, 0f, 0f, 0.35f);

        RectTransform box;
        Text label;
        Text line;
        NarratorLine shownLine;
        int shownChars = -1;
        string[] prefixes = new string[96];

        public bool IsVisible => box.gameObject.activeSelf;
        public string LineText => line.text;
        public string LabelText => label.text;
        public int LineFontSizeNow => line.fontSize;
        public RectTransform Box => box;

        public static NarratorBox Create(Transform parent, int sortingOrder = 12)
        {
            var canvas = UIFactory.CreateCanvas("NarratorBox", sortingOrder, parent);
            var view = canvas.gameObject.AddComponent<NarratorBox>();
            view.Build(canvas.transform);
            return view;
        }

        void Build(Transform root)
        {
            box = UIFactory.CreateRect("Box", root);
            UIFactory.Place(box, new Vector2(0f, 1f), new Vector2(BoxPosition.x, -BoxPosition.y), BoxSize);

            var fill = box.gameObject.AddComponent<Image>();
            fill.color = FillColor;
            fill.raycastTarget = false;

            Edge("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, Border));
            Edge("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, Border));
            Edge("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(Border, 0f));
            Edge("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(Border, 0f));

            float x = Border + Padding;
            label = UIFactory.CreateText("Label", box, Label, LabelFontSize, TextAnchor.MiddleLeft, UIFactory.HeadingFont);
            float labelWidth = Mathf.Ceil(label.preferredWidth);
            PlaceInRow(label.rectTransform, x, labelWidth);

            x += labelWidth + Gap;
            line = UIFactory.CreateText("Line", box, "", LineFontSize, TextAnchor.MiddleLeft, UIFactory.BodyFont);
            PlaceInRow(line.rectTransform, x, BoxSize.x - x - Border - Padding);

            box.gameObject.SetActive(false);
        }

        void Edge(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var rt = UIFactory.CreateRect("Border" + name, box);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            var image = rt.gameObject.AddComponent<Image>();
            image.color = UIFactory.TextColor;
            image.raycastTarget = false;
        }

        static void PlaceInRow(RectTransform rt, float left, float width)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(left, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
        }

        public float LineWidth => line.rectTransform.sizeDelta.x;

        // Shows the queue's current line and typed characters (no allocation unless a new line starts).
        public void Show(NarratorQueue queue)
        {
            var current = queue != null ? queue.Current : null;
            if (current == null)
            {
                if (box.gameObject.activeSelf) box.gameObject.SetActive(false);
                shownLine = null;
                shownChars = -1;
                return;
            }

            if (!box.gameObject.activeSelf) box.gameObject.SetActive(true);
            if (current != shownLine)
            {
                shownLine = current;
                shownChars = -1;
                PrepareLine(current.Text);
            }

            int visible = Mathf.Clamp(queue.VisibleChars, 0, current.Text.Length);
            if (visible == shownChars) return;
            shownChars = visible;
            line.text = prefixes[visible];
        }

        void PrepareLine(string text)
        {
            if (prefixes.Length < text.Length + 1) prefixes = new string[text.Length + 1];
            prefixes[0] = "";
            for (int i = 1; i <= text.Length; i++) prefixes[i] = text.Substring(0, i);

            // Fit the whole line on one row.
            int size = LineFontSize;
            line.fontSize = size;
            line.text = text;
            float width = LineWidth;
            while (size > MinLineFontSize && line.preferredWidth > width)
            {
                size -= 2;
                line.fontSize = size;
            }
            line.text = "";
        }
    }
}
