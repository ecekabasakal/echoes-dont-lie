using System.Collections.Generic;
using Echoes.Narrator;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // The narrator box at the bottom of the screen, placed as in docs/concept/concept-gameplay-2-1.html:
    // left 40, 1200 wide (1280x720 reference), 4 px white border, black 35% fill, "NARRATOR >" label (16 px)
    // then the line, 22 px padding and 24 px gap. The concept's box is top 616, 76 tall; ours is top 630, 62 tall
    // (same bottom edge, 28 px above the screen bottom) so the band between the HUD and the box holds a 14-tile
    // room (RoomFraming; Q35). Built-in font until the font license check; the line
    // uses up to LineFontSize (the concept's 34 px is for VT323, which is much narrower than the built-in
    // font) and shrinks so the whole line fits on one row.
    //
    // Final room (3-4): Layout.FinalInstruction shows the same lines at the top of the screen instead, as in
    // docs/concept/concept-final.html: "NARRATOR // FINAL INSTRUCTION" (26 px, #E6E6E6) at top 80, the line
    // under it in the heading font (46 px), centered, wrapping onto a second row; no box. The not-yet-typed
    // rest of the line is laid out invisibly so words never jump between rows while typing.
    // Glitch (3-4 disobey): while on, the line flickers between the clean text and corrupted copies (some
    // characters swapped for #/_|=\ and the row shifted sideways), changing every GlitchStepSeconds.
    //
    // Show(queue) once per frame. A line's prefixes (and glitch copies) are built once when it starts, so
    // typing allocates nothing per frame. The narrator is visible only while a line is on screen.
    public sealed class NarratorBox : MonoBehaviour
    {
        public enum Layout { Box, FinalInstruction }

        public const string Label = "NARRATOR >";
        public static readonly Vector2 BoxPosition = new Vector2(40f, 630f); // left, top
        public static readonly Vector2 BoxSize = new Vector2(1200f, 62f);
        public const float Border = 4f;
        public const float Padding = 22f;
        public const float Gap = 24f;
        public const int LabelFontSize = 16;
        public const int LineFontSize = 34; // concept size
        public const int MinLineFontSize = 18;
        public static readonly Color FillColor = new Color(0f, 0f, 0f, 0.35f);

        // Final-room layout (concept-final.html: column centered at top 80, 14 px gap).
        public const string FinalLabel = "NARRATOR // FINAL INSTRUCTION";
        public const float FinalTop = 80f;
        public const int FinalLabelFontSize = 25;
        public const float FinalLabelHeight = 30f;
        public const int FinalLineFontSize = 40; // Silkscreen 1.28 em rows: two fit FinalLineHeight
        public const float FinalLineTop = FinalTop + FinalLabelHeight + 14f;
        public const float FinalLineWidth = 1000f;
        public const float FinalLineHeight = 110f; // two rows
        const string HiddenOpen = "<color=#00000000>";
        const string HiddenClose = "</color>";

        // Glitch look.
        public const float GlitchStepSeconds = 0.06f;
        public const int GlitchVariants = 3;
        const string GlitchChars = "#/_|=\\";
        static readonly float[] GlitchShiftPx = { -7f, 5f, -3f };

        RectTransform box;
        Text label;
        Text line;
        RectTransform final;
        Text finalLabel;
        Text finalLine;
        Layout layout = Layout.Box;
        bool glitch;
        float lineBaseX;

        NarratorLine shownLine;
        int shownChars = -1;
        int shownVariant = -1;
        string[] prefixes = new string[96];
        readonly string[][] glitchPrefixes = new string[GlitchVariants][];

        public Layout CurrentLayout => layout;
        public bool IsVisible => ActiveRoot.gameObject.activeSelf;
        public string LineText => ActiveLine.text;
        public string LabelText => layout == Layout.Box ? label.text : finalLabel.text;
        public int LineFontSizeNow => line.fontSize;
        public RectTransform Box => box;
        public RectTransform FinalRoot => final;

        // The typed part of the line on screen, without glitch or layout markup ("" when hidden). For tests.
        public string VisibleText => shownLine != null && shownChars > 0 ? shownLine.Text.Substring(0, shownChars) : "";

        // Which glitch copy is on screen: 0 = clean, 1..GlitchVariants = corrupted, -1 = nothing shown yet.
        public int ShownVariant => shownVariant;

        RectTransform ActiveRoot => layout == Layout.Box ? box : final;
        Text ActiveLine => layout == Layout.Box ? line : finalLine;

        public bool Glitch
        {
            get => glitch;
            set
            {
                if (glitch == value) return;
                glitch = value;
                shownLine = null; // rebuild the line with (or without) its glitch copies
            }
        }

        public static NarratorBox Create(Transform parent, int sortingOrder = 12)
        {
            var canvas = UIFactory.CreateCanvas("NarratorBox", sortingOrder, parent);
            var view = canvas.gameObject.AddComponent<NarratorBox>();
            var frame = UIFactory.CreateFrame(canvas.transform);
            view.Build(frame);
            view.BuildFinal(frame);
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
            lineBaseX = x;

            box.gameObject.SetActive(false);
        }

        void BuildFinal(Transform root)
        {
            final = UIFactory.CreateRect("FinalInstruction", root);
            UIFactory.Stretch(final);

            finalLabel = UIFactory.CreateText("Label", final, FinalLabel, FinalLabelFontSize, TextAnchor.UpperCenter, UIFactory.BodyFont);
            finalLabel.color = UIFactory.TextFaintColor;
            UIFactory.Place(finalLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -FinalTop),
                new Vector2(FinalLineWidth, FinalLabelHeight));

            finalLine = UIFactory.CreateText("Line", final, "", FinalLineFontSize, TextAnchor.UpperCenter, UIFactory.HeadingFont);
            finalLine.horizontalOverflow = HorizontalWrapMode.Wrap;
            finalLine.supportRichText = true;
            UIFactory.Place(finalLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -FinalLineTop),
                new Vector2(FinalLineWidth, FinalLineHeight));

            final.gameObject.SetActive(false);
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

        // Box (every room) or FinalInstruction (room 3-4). Switching hides the other layout.
        public void SetLayout(Layout value)
        {
            if (layout == value) return;
            ActiveRoot.gameObject.SetActive(false);
            layout = value;
            shownLine = null;
        }

        public void Show(NarratorQueue queue) => Show(queue, Time.unscaledTime);

        // Shows the queue's current line and typed characters (no allocation unless a new line starts).
        // `seconds` drives the glitch flicker only.
        public void Show(NarratorQueue queue, float seconds)
        {
            var root = ActiveRoot;
            var current = queue != null ? queue.Current : null;
            if (current == null)
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                shownLine = null;
                shownChars = -1;
                shownVariant = -1;
                return;
            }

            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (current != shownLine)
            {
                shownLine = current;
                shownChars = -1;
                shownVariant = -1;
                PrepareLine(current.Text);
            }

            int visible = Mathf.Clamp(queue.VisibleChars, 0, current.Text.Length);
            int variant = glitch ? GlitchVariant(seconds) : 0;
            if (visible == shownChars && variant == shownVariant) return;
            shownChars = visible;
            var text = ActiveLine;
            if (variant != shownVariant)
            {
                var pos = text.rectTransform.anchoredPosition;
                pos.x = (layout == Layout.Box ? lineBaseX : 0f) + (variant > 0 ? GlitchShiftPx[variant - 1] : 0f);
                text.rectTransform.anchoredPosition = pos;
            }
            shownVariant = variant;
            text.text = variant > 0 ? glitchPrefixes[variant - 1][visible] : prefixes[visible];
        }

        void PrepareLine(string text)
        {
            bool hideRest = layout == Layout.FinalInstruction;
            var breaks = hideRest ? FinalLineBreaks(text) : null;
            string laid = WithBreaks(text, breaks);
            prefixes = BuildPrefixes(laid, prefixes, hideRest);
            if (glitch)
                for (int v = 0; v < GlitchVariants; v++)
                    glitchPrefixes[v] = BuildPrefixes(WithBreaks(Corrupt(text, v + 1), breaks), glitchPrefixes[v], hideRest, laid);

            if (layout != Layout.Box) return;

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

        // Final instruction: balanced rows (TextWrap), so the second row is never a lone word or two.
        List<int> FinalLineBreaks(string text)
        {
            var overflow = finalLine.horizontalOverflow;
            bool rich = finalLine.supportRichText;
            finalLine.horizontalOverflow = HorizontalWrapMode.Overflow;
            finalLine.supportRichText = false;
            var breaks = TextWrap.BreakIndices(text, FinalLineWidth, t =>
            {
                finalLine.text = t;
                return finalLine.preferredWidth;
            });
            finalLine.text = "";
            finalLine.horizontalOverflow = overflow;
            finalLine.supportRichText = rich;
            return breaks;
        }

        // The text with the spaces at `breaks` turned into line breaks (same length, so typing indices hold).
        static string WithBreaks(string text, List<int> breaks)
        {
            if (breaks == null || breaks.Count == 0) return text;
            var chars = text.ToCharArray();
            foreach (int i in breaks)
                if (i >= 0 && i < chars.Length && chars[i] == ' ') chars[i] = '\n';
            return new string(chars);
        }

        // prefixes[i] = the first i characters; with hideRest the rest follows invisibly (stable wrapping).
        // `layoutText` is what the hidden rest is cut from (the clean text, so glitch copies wrap the same way).
        static string[] BuildPrefixes(string text, string[] into, bool hideRest, string layoutText = null)
        {
            layoutText = layoutText ?? text;
            if (into == null || into.Length < text.Length + 1) into = new string[text.Length + 1];
            for (int i = 0; i <= text.Length; i++)
            {
                string shown = text.Substring(0, i);
                into[i] = hideRest && i < layoutText.Length
                    ? shown + HiddenOpen + layoutText.Substring(i) + HiddenClose
                    : shown;
            }
            return into;
        }

        // Which copy the glitch shows at `seconds`: 0 = clean, 1..GlitchVariants = corrupted. A fixed
        // pseudo-random sequence per GlitchStepSeconds step (deterministic, about a quarter of the steps clean).
        public static int GlitchVariant(float seconds)
        {
            int step = Mathf.FloorToInt(Mathf.Max(0f, seconds) / GlitchStepSeconds);
            return (int)(Hash((uint)step) % (GlitchVariants + 1));
        }

        // Corrupted copy `variant` (1..GlitchVariants) of a line: about one non-space character in four is
        // replaced. Same length as the line; never produces rich-text markup.
        public static string Corrupt(string text, int variant)
        {
            var chars = text.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] == ' ') continue;
                uint h = Hash((uint)(i * 31 + variant * 1013));
                if (h % 4 == 0) chars[i] = GlitchChars[(int)((h >> 8) % (uint)GlitchChars.Length)];
            }
            return new string(chars);
        }

        static uint Hash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7feb352dU;
            x ^= x >> 15;
            x *= 0x846ca68bU;
            x ^= x >> 16;
            return x;
        }
    }
}
