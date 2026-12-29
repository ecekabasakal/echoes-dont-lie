using System.Collections.Generic;
using Echoes.Levels;
using Echoes.World;
using UnityEngine;

namespace Echoes.Style
{
    // The seven decor looks (level legend 'decor look=...'), Style E: 1-bit white line art drawn at 1 reference px
    // per texel (40 per tile) over the decor's whole rect.
    // Stronger since 2026-12-29 (Ece: "too subtle, the rooms still look almost the same"): 3 px strokes instead of
    // 1-2 px, a sparse 2 x 2 dot fill inside a pipe so each shape reads as a mass,
    // and alpha 0.6-0.7 (was 0.35-0.45). Still clearly background, never something to stand on or touch:
    //   - every horizontal stroke is dashed (6 on, 3 off) or checkered, and no horizontal solid run is longer
    //     than MaxSolidRun px (walls, floors, doors and platforms have solid 4 px top edges over a whole tile
    //     and more; exits have a solid frame); vertical strokes may be solid;
    //   - no fills like the walls' 50% checker, only outlines, slats and sparse dots (DotFill: 2 x 2 dots, 1 px in 9);
    //   - no diagonal hatching (the striped-floor hazard), no X (echo death, CLOSE GAME), no triangles (spikes);
    //   - no bar across the top of a box (vent, crate, window, sign): nothing reads as a step or a shelf;
    //   - always fainter than the walls (0.9) and the figures (solid white).
    //   pipe   tube: dashed edges (solid when vertical), dot fill, dashed highlight, a flange every tile (a solid
    //          collar across a horizontal pipe; staggered side nubs on a vertical one, never a rung or peg pair)
    //   cable  3 px dashed sagging cable between two clamp blocks (a solid hanging, wiggling cable ending in a stub in a tall
    //          or 1-wide rect)
    //   rail   handrail: dashed top bar, dashed mid bar, a solid post with a foot every tile; in a tall rect a
    //          vertical guide rail (two solid tracks, no top bar, no rungs)
    //   vent   frame (solid sides, dashed bottom, no top) with dashed 2 px slats
    //   sign   framed panel with "text" dash rows, hung on two wires
    //   crate  frame (no top), two solid end battens, dithered plank seams, nail dots
    //   window frame (top corners only), mullion cross, sparse "outside" dots and one 2 px glare stroke
    // Each (look, size) texture is built once and shared.
    public static class DecorLook
    {
        public const int PixelsPerTile = 40;
        public const int MaxSolidRun = 12; // px: well under a floor, platform or door top edge (a tile, 40 px, and up)
        public const int Stroke = 3;       // px, outline weight

        static readonly Dictionary<(DecorKind, int, int), Sprite> cache = new Dictionary<(DecorKind, int, int), Sprite>();

        public static float AlphaFor(DecorKind look)
        {
            switch (look)
            {
                case DecorKind.Pipe: return 0.7f;
                case DecorKind.Crate:
                case DecorKind.Window: return 0.6f; // big boxes: a little quieter
                default: return 0.65f;
            }
        }

        // Draws `decor`'s look as a child "Visual" renderer centered on it.
        public static void Draw(Decor decor)
        {
            var go = new GameObject("Visual") { layer = decor.gameObject.layer };
            go.transform.SetParent(decor.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = SpriteFor(decor.Look, decor.Rect.width, decor.Rect.height);
            r.sharedMaterial = DitherMaterials.Player;
            r.color = new Color(1f, 1f, 1f, AlphaFor(decor.Look));
            r.sortingOrder = Decor.SortingOrder;
        }

        public static Sprite SpriteFor(DecorKind look, int widthTiles, int heightTiles)
        {
            widthTiles = Mathf.Max(1, widthTiles);
            heightTiles = Mathf.Max(1, heightTiles);
            var key = (look, widthTiles, heightTiles);
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            int w = widthTiles * PixelsPerTile, h = heightTiles * PixelsPerTile;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Decor_" + look + "_" + widthTiles + "x" + heightTiles,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[w * h];
            var white = new Color32(255, 255, 255, 255);
            var clear = new Color32(255, 255, 255, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = Pixel(look, x, y, w, h) ? white : clear;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerTile, 0, SpriteMeshType.FullRect);
            s.name = tex.name;
            s.hideFlags = HideFlags.HideAndDontSave;
            cache[key] = s;
            return s;
        }

        // Whether texel (x, y) of a w x h px look is white (origin bottom-left).
        public static bool Pixel(DecorKind look, int x, int y, int w, int h)
        {
            switch (look)
            {
                case DecorKind.Pipe: return w >= h ? Pipe(x, y, w, h, false) : Pipe(y, x, h, w, true);
                case DecorKind.Cable: // taller than wide, or one tile wide (no room to sag): hanging
                    return h > w || w <= PixelsPerTile ? HangingCable(x, y, w, h) : Cable(x, y, w, h);
                case DecorKind.Rail: return h > w ? GuideRail(x, y, w, h) : Rail(x, y, w, h);
                case DecorKind.Vent: return Vent(x, y, w, h);
                case DecorKind.Sign: return Sign(x, y, w, h);
                case DecorKind.Crate: return Crate(x, y, w, h);
                case DecorKind.Window: return Window(x, y, w, h);
                default: return false;
            }
        }

        static bool Checker(int x, int y) => ((x + y) & 1) == 0;
        static bool Dash(int t) => ((t % 9) + 9) % 9 < 6;   // 6 on, 3 off
        static bool In(int v, int lo, int hi) => v >= lo && v < hi;
        static bool DotFill(int x, int y) => x % 6 < 2 && y % 6 < 2;   // 2 x 2 dots on a 6 px grid

        // Rectangle outline `t` px thick, inset `inset` px: solid sides, dashed bottom; the top is a dashed bar
        // (Top.Bar), only a corner piece on each side (Top.Corners) or left out (Top.None), so a box standing on
        // a floor never reads as a step.
        enum Top { Bar, Corners, None }

        const int CornerPx = 12;

        static bool Frame(int x, int y, int w, int h, int inset, int t, Top top = Top.Bar)
        {
            if (!In(x, inset, w - inset) || !In(y, inset, h - inset)) return false;
            if (x < inset + t || x >= w - inset - t) return true;
            if (y < inset + t) return Dash(x - inset);
            if (y >= h - inset - t)
            {
                if (top == Top.None) return false;
                if (top == Top.Corners && In(x, inset + CornerPx, w - inset - CornerPx)) return false;
                return Dash(x - inset);
            }
            return false;
        }

        // Inside a Frame (inset + t + gap from every side).
        static bool Inside(int x, int y, int w, int h, int margin) => In(x, margin, w - margin) && In(y, margin, h - margin);

        // Tube along x (called transposed for a vertical pipe).
        static bool Pipe(int x, int y, int w, int h, bool vertical)
        {
            int t = Mathf.Min(h - 10, 20);
            if (t < 8) t = Mathf.Max(6, h - 2);
            int y0 = (h - t) / 2, y1 = y0 + t;
            int m = x % PixelsPerTile;
            if (vertical)
            {
                // Side nubs, 1 px clear of the tube, staggered (one side at 12-20, the other at 32-40 px of each
                // tile): never a bar across it and never a pair of pegs at one height (no ladder).
                if (In(m, 12, 20) && In(y, y0 - 4, y0 - 1)) return true;
                if (In(m, 32, 40) && In(y, y1 + 1, y1 + 4)) return true;
            }
            else if (In(m, 17, 23) && In(y, y0 - 4, y1 + 4)) return true; // collar, 6 px wide
            bool edge = In(y, y0, y0 + Stroke) || In(y, y1 - Stroke, y1);
            if (edge) return vertical || (Dash(x) && !In(m, 14, 17) && !In(m, 23, 26)); // a gap each side of a collar
            if (vertical)
            {
                // Across a vertical tube every run stays short (no rungs): edge, gap, 1 px highlight, gap, dots.
                if (y == y0 + Stroke + 2) return Dash(x);
                return In(y, y0 + Stroke + 4, y1 - Stroke - 1) && DotFill(x, y - y0);
            }
            if (!In(y, y0 + Stroke, y1 - Stroke)) return false;
            if (y == y1 - Stroke - 3) return Dash(x + 4) && x % 3 != 0; // highlight under the top edge
            return In(y, y0 + Stroke + 1, y1 - Stroke - 4) && DotFill(x, y - y0);
        }

        // Sagging cable between clamp blocks at the top corners; dashed so its flat middle never reads as a ledge.
        static bool Cable(int x, int y, int w, int h)
        {
            if ((x < 6 || x >= w - 6) && In(y, h - 12, h - 2)) return true; // clamps
            float u = 2f * x / Mathf.Max(1, w - 1) - 1f;
            float sag = Mathf.Min(h - 14, 8 + w * 0.1f);
            float yc = h - 8 - sag * (1f - u * u);
            return Mathf.Abs(y - yc) < 1.6f && x % 10 < 7;
        }

        // Tall rect: a solid 3 px cable hanging from a clamp at the top, wiggling, ending in a 2 px stub (no plug
        // or other block at head height: that would read as a pickup or a live wire).
        static bool HangingCable(int x, int y, int w, int h)
        {
            int cx = w / 2;
            if (In(x, cx - 4, cx + 4) && y >= h - 6) return true; // clamp
            if (y < 4) return In(x, cx - 1, cx + 1);                       // stub
            float xc = cx - 0.5f + 1.5f * Mathf.Sin(y * 2f * Mathf.PI / PixelsPerTile);
            return Mathf.Abs(x - xc) < 1.6f; // solid: it hangs (vertical), so it can't read as a ledge
        }

        // Handrail: solid posts (3 px) every tile with a foot, dashed top bar (3 px), dashed mid bar (2 px).
        static bool Rail(int x, int y, int w, int h)
        {
            int top = h - 10;
            int m = x % PixelsPerTile;
            if (In(m, 18, 18 + Stroke) && y < top) return true;
            if (In(m, 15, 24) && y < 3) return true;           // foot, 9 px
            if (In(y, top, top + Stroke)) return Dash(x);
            int mid = top / 2;
            return In(y, mid, mid + 2) && Dash(x + 4) && !In(m, 15, 24); // clear of the post
        }

        // Tall rect: a vertical guide rail, no top bar (it must not read as a ledge): two solid 3 px tracks 6 px
        // apart, and a 2 x 4 bolt on each track every tile, never a rung between them.
        static bool GuideRail(int x, int y, int w, int h)
        {
            int cx = w / 2;
            if (In(x, cx - 6, cx - 3) || In(x, cx + 3, cx + 6)) return true;
            int m = y % PixelsPerTile;
            return In(m, 18, 22) && (In(x, cx - 9, cx - 7) || In(x, cx + 7, cx + 9));
        }

        // Vent grille: frame without a top bar, dashed 2 px slats every 6 px.
        static bool Vent(int x, int y, int w, int h)
        {
            const int inset = 3;
            if (Frame(x, y, w, h, inset, Stroke, Top.None)) return true;
            int margin = inset + Stroke + 3;
            if (!Inside(x, y, w, h, margin)) return false;
            int r = (y - margin) % 6;
            return r < 2 && x % 12 < 8;
        }

        static readonly float[] SignRows = { 0.7f, 0.5f, 0.3f };    // "text" rows, fraction of the panel height
        static readonly float[] SignLengths = { 0.8f, 0.55f, 0.7f }; // their lengths, fraction of the panel width

        // Sign: panel on two wires from the top, framed, three rows of "words" (3 px tall).
        static bool Sign(int x, int y, int w, int h)
        {
            int top = h - Mathf.Min(10, h / 4);           // panel top; wires above it
            const int inset = 3;
            if (y >= top) return In(x, w / 4 - 1, w / 4 + 1) || In(x, w - 1 - w / 4 - 1, w - w / 4);
            if (Frame(x, y, w, top, inset, Stroke)) return true;
            int ix0 = inset + 9, ix1 = w - inset - 9, ih = top - 2 * inset;
            if (ix1 <= ix0 || ih < 12) return false;
            for (int i = 0; i < SignRows.Length; i++)
            {
                int ry = inset + Mathf.RoundToInt(SignRows[i] * ih);
                if (!In(y, ry - 1, ry + 2)) continue;
                int end = ix0 + Mathf.RoundToInt(SignLengths[i] * (ix1 - ix0));
                return In(x, ix0, end) && (x - ix0) % 13 < 9;
            }
            return false;
        }

        // Crate: frame without a top bar, two solid end battens (wider than a tile), 1 px checker plank seams
        // every 10 px with a row of nail dots between. No X (that mark belongs to the echo death and the crash
        // dialog's close button).
        static bool Crate(int x, int y, int w, int h)
        {
            const int inset = 3;
            if (Frame(x, y, w, h, inset, Stroke, Top.None)) return true;
            int margin = inset + Stroke + 1;
            if (!Inside(x, y, w, h, margin)) return false;
            if (w > PixelsPerTile && (In(x, margin + 4, margin + 7) || In(x, w - margin - 7, w - margin - 4))) return true;
            return (y - inset) % 10 == 0 ? Checker(x, y) : (y - inset) % 10 == 5 && x % 6 < 2;
        }

        // Window: frame with only corner pieces on top, solid vertical mullion, dashed transom, sparse dots and
        // one 2 px glare stroke.
        static bool Window(int x, int y, int w, int h)
        {
            const int inset = 3;
            if (Frame(x, y, w, h, inset, Stroke, Top.Corners)) return true;
            int margin = inset + Stroke;
            if (!Inside(x, y, w, h, margin)) return false;
            int cx = w / 2, cy = h / 2;
            if (In(x, cx - 1, cx + 2)) return true;
            if (In(y, cy - 1, cy + 1)) return Dash(x) && !In(x, cx - 4, cx + 5); // clear of the mullion
            int gx = x - (margin + 5), gy = (h - margin - 5) - y; // glare in the upper-left pane
            int d = gx - gy;
            if (gx >= 0 && gy >= 0 && gx + gy < Mathf.Min(cx, h - cy) - 10 && (d == 0 || d == 1))
                return gx + gy > 4;
            return x % 8 == 4 && y % 8 == 4; // the dim outside
        }
    }
}
