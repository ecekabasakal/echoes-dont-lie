using Echoes.Core;
using Echoes.Levels;
using Echoes.UI;
using UnityEngine;

namespace Echoes.Style
{
    // The fake crash dialog's text and dark body (room 3-1, docs/concept/concept-crash.html). Geometry comes
    // from the room file: the dialog is the bounding box of its 'dialog' cells and buttons, its top row is the
    // title bar, the cells inside the frame are the body. Purely visual: no colliders.
    //
    //   title bar (white, dark text):  ECHOES.EXE // FATAL ERROR ............ X
    //   body (black 55%):              THE GAME HAS STOPPED RESPONDING.
    //                                  ERROR 0x15: MEMORY_NOT_FOUND
    //                                  AT NARRATOR.TELL_TRUTH()
    // Button labels are drawn by DialogBlock (REPORT) and CloseButton (CLOSE GAME).
    public static class CrashDialogLook
    {
        public const string TitleText = "ECHOES.EXE // FATAL ERROR";
        public const string CloseMark = "X";
        public const string Headline = "THE GAME HAS STOPPED RESPONDING.";
        public const string ErrorText = "ERROR 0x15: MEMORY_NOT_FOUND\nAT NARRATOR.TELL_TRUTH()";

        public const int TitleFontSize = 16;
        public const int ButtonFontSize = 16;
        public const int HeadlineFontSize = 34;
        public const int ErrorFontSize = 24;
        public const float TitlePaddingPx = 14f;
        public const float BodyPaddingPx = 12f;

        public const float ButtonBorderUnits = 3f / WorldLabel.PixelsPerUnit;
        public static readonly Color FillColor = new Color(0f, 0f, 0f, 0.55f);

        // Body fill sits behind everything in the room except the lamp cone.
        public const int FillSortingOrder = -50;

        // The dialog's bounding rect in tiles, or false if the room has no dialog.
        public static bool TryGetBounds(LevelDefinition def, out RectInt bounds)
        {
            bounds = default;
            int xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue;
            foreach (var d in def.Dialogs)
                foreach (var c in d.Cells)
                {
                    xMin = Mathf.Min(xMin, c.x); yMin = Mathf.Min(yMin, c.y);
                    xMax = Mathf.Max(xMax, c.x + 1); yMax = Mathf.Max(yMax, c.y + 1);
                }
            foreach (var b in def.DialogButtons)
            {
                xMin = Mathf.Min(xMin, b.Rect.xMin); yMin = Mathf.Min(yMin, b.Rect.yMin);
                xMax = Mathf.Max(xMax, b.Rect.xMax); yMax = Mathf.Max(yMax, b.Rect.yMax);
            }
            if (xMin >= xMax || yMin >= yMax) return false;
            bounds = new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
            return true;
        }

        public static void Build(LevelDefinition def, Transform roomRoot)
        {
            if (!TryGetBounds(def, out var r)) return;

            var root = new GameObject("CrashDialogLook").transform;
            root.SetParent(roomRoot, false);

            // Title bar: the top row of the dialog.
            var bar = new Vector2(r.width, 1f);
            var barCenter = new Vector2(r.x + r.width * 0.5f, r.yMax - 0.5f);
            float pad = TitlePaddingPx / WorldLabel.PixelsPerUnit;
            var textBox = bar - new Vector2(2f * pad, 0f);
            WorldLabel.Create(root, "Title", TitleText, barCenter, textBox, TitleFontSize,
                UIFactory.HeadingFont, UIFactory.InkOnWhiteColor, TextAnchor.MiddleLeft, layer: Layers.World);
            WorldLabel.Create(root, "CloseMark", CloseMark, barCenter, textBox, TitleFontSize,
                UIFactory.HeadingFont, UIFactory.InkOnWhiteColor, TextAnchor.MiddleRight, layer: Layers.World);

            // Body: inside the one-tile frame, between the title bar and the bottom row.
            if (r.width < 3 || r.height < 3) return;
            var body = new Vector2(r.width - 2f, r.height - 2f);
            var bodyCenter = new Vector2(r.x + r.width * 0.5f, r.y + 1f + body.y * 0.5f);
            var fill = World.WorldSprites.AddStrip(root, "BodyFill", bodyCenter, body, Layers.World);
            fill.color = FillColor;
            fill.sortingOrder = FillSortingOrder;

            float bodyPad = BodyPaddingPx / WorldLabel.PixelsPerUnit;
            float headlineH = (HeadlineFontSize + 6f) / WorldLabel.PixelsPerUnit;
            float textW = body.x - 2f * bodyPad;
            float top = bodyCenter.y + body.y * 0.5f - bodyPad;
            WorldLabel.Create(root, "Headline", Headline, new Vector2(bodyCenter.x, top - headlineH * 0.5f),
                new Vector2(textW, headlineH), HeadlineFontSize, UIFactory.BodyFont, UIFactory.TextColor,
                TextAnchor.UpperLeft, FillSortingOrder + 1, Layers.World);

            float errorTop = top - headlineH - bodyPad;
            float errorH = Mathf.Max(0.5f, errorTop - (bodyCenter.y - body.y * 0.5f) - bodyPad);
            WorldLabel.Create(root, "Error", ErrorText, new Vector2(bodyCenter.x, errorTop - errorH * 0.5f),
                new Vector2(textW, errorH), ErrorFontSize, UIFactory.BodyFont, UIFactory.TextFaintColor,
                TextAnchor.UpperLeft, FillSortingOrder + 1, Layers.World);
        }
    }
}
