using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Echoes.Levels;
using Echoes.Style;
using UnityEngine;

namespace Echoes.UI
{
    // Where a room's hint text goes (level header 'hint:'), computed from the room data so it adapts when a room
    // changes. Works in "frame pixels": the 1280x720 reference frame (UIFactory.CreateFrame), origin bottom-left,
    // y up. The camera frames the room as RoomFraming says and shows PixelsPerTile frame pixels per tile at every
    // aspect ratio (pixel-perfect camera, letterboxed to 16:9), so a world point maps to the frame without a camera.
    //
    // Rule: the text block must sit inside the room, at least Margin (above/below; MarginX left/right) away from
    // every wall tile, room object (exit, plate, door, hazard, moving platform path, crash dialog, cracked wall),
    // the ceiling pipe band and the lamp head, and inside the safe band between the HUD (top) and the narrator box (bottom). Each hint line is
    // word-wrapped at a range of widths (widest first); for each wrap the highest free spot is found (to the
    // nearest tile), then the one closest to the room's centre column. Higher wins, then fewer lines, then closer
    // to the centre. Free space is tested on a 10 px grid with a summed-area table.
    public static class HintLayout
    {
        public const float PixelsPerTile = RoomFraming.PixelsPerTile;
        public const float Margin = 20f;    // half a tile: above and below
        public const float MarginX = 40f;   // a whole tile: left and right
        public const float Grid = 10f;      // placement step and occupancy resolution
        public const float WrapStep = 20f;  // narrower wrap widths are tried in these steps
        public const int FontSize = 25;     // VT323 grid size, like the rest of the HUD text
        public const float HudBottom = 70f; // lowest HUD element (clear-hold bar: top 60, 10 tall), from the top

        const int Cols = (int)(UIFactory.ReferenceWidth / Grid);
        const int Rows = (int)(UIFactory.ReferenceHeight / Grid);

        public struct Placement
        {
            public bool Found;
            public string Text;  // wrapped lines joined with '\n'
            public int Lines;
            public Rect Rect;    // frame pixels (bottom-left origin), multiples of Grid
        }

        // Frame-pixel rect of a world rect (tiles), for a room framed by GameManager (RoomFraming).
        public static Rect WorldToFrame(LevelDefinition def, Rect world)
        {
            var o = RoomFraming.RoomOrigin(def);
            return new Rect(o.x + world.xMin * PixelsPerTile, o.y + world.yMin * PixelsPerTile, world.width * PixelsPerTile, world.height * PixelsPerTile);
        }

        public static Rect FrameToWorld(LevelDefinition def, Rect frame)
        {
            var o = RoomFraming.RoomOrigin(def);
            return new Rect((frame.xMin - o.x) / PixelsPerTile, (frame.yMin - o.y) / PixelsPerTile, frame.width / PixelsPerTile, frame.height / PixelsPerTile);
        }

        // Vertical band the hint may use (frame pixels, bottom-left origin): under the HUD, above the narrator box.
        public static float SafeTop => UIFactory.ReferenceHeight - HudBottom - Margin;
        public static float SafeBottom => UIFactory.ReferenceHeight - NarratorBox.BoxPosition.y + Margin;

        // LevelDefinition lists that are not drawn in the room (or, for zones, are invisible areas): the hint may
        // cover them. Every other list is a room object and is avoided automatically (ObjectRects), so a new kind
        // added to the level format is avoided unless it is named here.
        public static readonly string[] IgnoredLists = { "Spawns", "ForgedEchoes", "Hints", "Zones" };

        // Everything a hint must keep clear of, in world tiles: wall cells, every room object, the crash dialog's
        // whole box (its body is filled), and the ambience a text can't be read over (ceiling pipes, dotted
        // pillars, lamp head).
        public static List<Rect> Obstacles(LevelDefinition def)
        {
            var list = new List<Rect>();
            for (int y = 0; y < def.Height; y++)
                for (int x = 0; x < def.Width; x++)
                    if (def.GetTile(x, y) == TileType.Wall) list.Add(new Rect(x, y, 1f, 1f));
            list.AddRange(ObjectRects(def));

            // The crash dialog: its whole bounding box (frame, buttons and the filled body), as RoomAmbience does.
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var d in def.Dialogs)
                foreach (var c in d.Cells) { min = Vector2Int.Min(min, c); max = Vector2Int.Max(max, c); }
            foreach (var o in def.DialogButtons) { min = Vector2Int.Min(min, o.Rect.min); max = Vector2Int.Max(max, o.Rect.max - Vector2Int.one); }
            if (max.x >= min.x) list.Add(new Rect(min.x, min.y, max.x - min.x + 1, max.y - min.y + 1));

            if (!def.IsFinalRoom)
            {
                var ambience = RoomAmbience.Generate(def);
                list.AddRange(ambience.Pipes);
                list.AddRange(ambience.Pillars);
                var lamp = RoomLamp.CeilingPoint(def);
                float w = LampFlicker.HeadWidthPx / PixelsPerTile, h = LampFlicker.HeadHeightPx / PixelsPerTile;
                list.Add(new Rect(lamp.x - w * 0.5f, lamp.y - h, w, h));
            }
            return list;
        }

        // Rects of every item in every List<> field of LevelDefinition not in IgnoredLists: a PlacedObject's rect
        // (a moving platform's whole path), or each cell of a public 'Cells' list (hazards, dialogs).
        public static List<Rect> ObjectRects(LevelDefinition def)
        {
            var list = new List<Rect>();
            foreach (var field in ObjectListFields())
            {
                if (!(field.GetValue(def) is IList items)) continue;
                foreach (var item in items)
                {
                    if (item is MovingPlatformDefinition mp)
                    {
                        var a = mp.Rect;
                        var e = new RectInt(a.position + mp.Offset, a.size);
                        int xMin = Mathf.Min(a.xMin, e.xMin), yMin = Mathf.Min(a.yMin, e.yMin);
                        list.Add(new Rect(xMin, yMin, Mathf.Max(a.xMax, e.xMax) - xMin, Mathf.Max(a.yMax, e.yMax) - yMin));
                    }
                    else if (item is PlacedObject o) list.Add(new Rect(o.Rect.x, o.Rect.y, o.Rect.width, o.Rect.height));
                    else if (CellsField(item.GetType())?.GetValue(item) is List<Vector2Int> cells)
                        foreach (var c in cells) list.Add(new Rect(c.x, c.y, 1f, 1f));
                }
            }
            return list;
        }

        // List<> fields of LevelDefinition that are not ignored (the ones ObjectRects avoids).
        public static List<FieldInfo> ObjectListFields()
        {
            var fields = new List<FieldInfo>();
            foreach (var f in typeof(LevelDefinition).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (ListElementType(f.FieldType) != null && Array.IndexOf(IgnoredLists, f.Name) < 0) fields.Add(f);
            return fields;
        }

        // Names of avoided lists whose items ObjectRects can't place (not a PlacedObject, no 'Cells'): must be empty.
        public static List<string> UnplaceableLists()
        {
            var names = new List<string>();
            foreach (var f in ObjectListFields())
            {
                var t = ListElementType(f.FieldType);
                if (!typeof(PlacedObject).IsAssignableFrom(t) && CellsField(t) == null) names.Add(f.Name);
            }
            return names;
        }

        public static Type ListElementType(Type t) =>
            t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>) ? t.GetGenericArguments()[0] : null;

        static FieldInfo CellsField(Type t)
        {
            var f = t.GetField("Cells", BindingFlags.Public | BindingFlags.Instance);
            return f != null && f.FieldType == typeof(List<Vector2Int>) ? f : null;
        }

        // measure(text) = the text's size in frame pixels at FontSize (Text.preferredWidth / preferredHeight).
        public static Placement Place(LevelDefinition def, IReadOnlyList<string> paragraphs, Func<string, Vector2> measure)
        {
            var none = new Placement();
            if (def == null || paragraphs == null || paragraphs.Count == 0 || measure == null) return none;

            var free = FreeTable(def);
            float widest = 0f, longestWord = 0f;
            foreach (var p in paragraphs)
            {
                widest = Mathf.Max(widest, measure(p.Trim()).x);
                foreach (var word in Words(p)) longestWord = Mathf.Max(longestWord, measure(word).x);
            }

            var best = none;
            int bestBucket = int.MinValue, bestDist = int.MaxValue;
            string lastText = null;
            for (float width = widest; width >= longestWord - 0.01f; width -= WrapStep)
            {
                string text = Wrap(paragraphs, width, measure, out int lines);
                if (text == lastText) continue;
                lastText = text;
                Vector2 size = measure(text);
                int cw = Mathf.CeilToInt(size.x / Grid - 0.001f), ch = Mathf.CeilToInt(size.y / Grid - 0.001f);
                if (!FindSpot(def, free, cw, ch, out int gx, out int gy, out int dist)) continue;
                int bucket = Mathf.FloorToInt((gy + ch) * Grid / PixelsPerTile);
                bool better = !best.Found || bucket > bestBucket
                    || (bucket == bestBucket && (lines < best.Lines || (lines == best.Lines && dist < bestDist)));
                if (!better) continue;
                best = new Placement { Found = true, Text = text, Lines = lines, Rect = new Rect(gx * Grid, gy * Grid, cw * Grid, ch * Grid) };
                bestBucket = bucket;
                bestDist = dist;
            }
            return best;
        }

        // Balanced word wrap (TextWrap) of each paragraph (each 'hint:' line) to maxWidth; a single word wider
        // than that keeps its own line.
        public static string Wrap(IReadOnlyList<string> paragraphs, float maxWidth, Func<string, Vector2> measure, out int lines)
        {
            var sb = new StringBuilder();
            lines = 0;
            foreach (var p in paragraphs)
                foreach (var line in TextWrap.Balanced(p, maxWidth, t => measure(t).x))
                    Append(sb, line, ref lines);
            return sb.ToString();
        }

        static void Append(StringBuilder sb, string line, ref int lines)
        {
            if (lines > 0) sb.Append('\n');
            sb.Append(line);
            lines++;
        }

        static IEnumerable<string> Words(string paragraph)
        {
            if (string.IsNullOrEmpty(paragraph)) yield break;
            foreach (var w in paragraph.Split(' '))
                if (w.Length > 0) yield return w;
        }

        // Summed-area table of free grid cells: (Cols + 1) x (Rows + 1), cell (x, y) bottom-left origin.
        static int[] FreeTable(LevelDefinition def)
        {
            var blocked = new bool[Cols * Rows];
            var room = WorldToFrame(def, new Rect(0f, 0f, def.Width, def.Height));
            float xMin = Mathf.Max(room.xMin, 0f) + MarginX, xMax = Mathf.Min(room.xMax, UIFactory.ReferenceWidth) - MarginX;
            float yMin = Mathf.Max(room.yMin, SafeBottom), yMax = Mathf.Min(room.yMax, SafeTop);
            yMin = Mathf.Max(yMin, room.yMin + Margin);
            yMax = Mathf.Min(yMax, room.yMax - Margin);
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    blocked[y * Cols + x] = x * Grid < xMin - 0.01f || (x + 1) * Grid > xMax + 0.01f
                        || y * Grid < yMin - 0.01f || (y + 1) * Grid > yMax + 0.01f;

            foreach (var o in Obstacles(def))
            {
                var r = WorldToFrame(def, o);
                int x0 = Mathf.FloorToInt((r.xMin - MarginX) / Grid + 0.001f), x1 = Mathf.CeilToInt((r.xMax + MarginX) / Grid - 0.001f);
                int y0 = Mathf.FloorToInt((r.yMin - Margin) / Grid + 0.001f), y1 = Mathf.CeilToInt((r.yMax + Margin) / Grid - 0.001f);
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(Rows, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(Cols, x1); x++)
                        blocked[y * Cols + x] = true;
            }

            var sum = new int[(Cols + 1) * (Rows + 1)];
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    sum[(y + 1) * (Cols + 1) + x + 1] = (blocked[y * Cols + x] ? 0 : 1)
                        + sum[y * (Cols + 1) + x + 1] + sum[(y + 1) * (Cols + 1) + x] - sum[y * (Cols + 1) + x];
            return sum;
        }

        static bool AllFree(int[] sum, int x, int y, int w, int h)
        {
            int s = sum[(y + h) * (Cols + 1) + x + w] - sum[y * (Cols + 1) + x + w] - sum[(y + h) * (Cols + 1) + x] + sum[y * (Cols + 1) + x];
            return s == w * h;
        }

        // Highest free spot (to the nearest tile), then closest to the room's centre; dist in grid cells.
        static bool FindSpot(LevelDefinition def, int[] sum, int w, int h, out int bestX, out int bestY, out int bestDist)
        {
            bestX = bestY = 0;
            bestDist = int.MaxValue;
            if (w > Cols || h > Rows) return false;
            int tileCells = Mathf.RoundToInt(PixelsPerTile / Grid);
            int center2 = Mathf.RoundToInt(WorldToFrame(def, new Rect(def.Width * 0.5f, 0f, 0f, 0f)).x / Grid * 2f);
            int foundBucket = int.MinValue;
            for (int y = Rows - h; y >= 0; y--)
            {
                int bucket = (y + h) / tileCells;
                if (foundBucket != int.MinValue && bucket < foundBucket) break;
                for (int x = 0; x + w <= Cols; x++)
                {
                    if (!AllFree(sum, x, y, w, h)) continue;
                    int dist = Mathf.Abs(2 * x + w - center2);
                    if (foundBucket != int.MinValue && dist >= bestDist) continue;
                    foundBucket = bucket;
                    bestX = x;
                    bestY = y;
                    bestDist = dist;
                }
            }
            return foundBucket != int.MinValue;
        }
    }
}
