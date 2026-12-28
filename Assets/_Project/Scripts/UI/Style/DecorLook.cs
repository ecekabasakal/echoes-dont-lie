using System.Collections.Generic;
using Echoes.Levels;
using Echoes.World;
using UnityEngine;

namespace Echoes.Style
{
    // The seven decor looks (level legend 'decor look=...'), Style E: 1-bit white line art drawn at 1 reference px
    // per texel (40 per tile) over the decor's whole rect, faint like the ceiling pipes and pillars (alpha 0.35-0.45).
    // Quiet background detail that must never read as something to stand on or touch:
    //   - no solid horizontal run longer than MaxSolidRun px (walls, floors, doors and platforms have solid
    //     4 px top edges; exits have a solid frame), so long lines are dashed or 1 px checker-dithered;
    //   - no fills (walls and platforms are 50% checker blocks), only outlines, slats and sparse dots;
    //   - no diagonal hatching (the striped-floor hazard).
    //   pipe   tube with dithered edges, a dotted highlight and a solid flange every tile (horizontal or vertical
    //          by the rect shape)
    //   cable  dashed sagging cable between two clamps (a hanging, wiggling cable in a tall or 1-wide rect)
    //   rail   handrail: dashed top bar, dithered mid bar, a post every tile; in a tall rect a vertical guide
    //          rail (two tracks, no top bar)
    //   vent   dithered frame with dashed slats
    //   sign   dashed panel with "text" dash lines, hung on two wires
    //   crate  dashed box with end battens and dithered plank seams
    //   window dashed frame, mullion cross, sparse "outside" dots and a glare stroke
    // Each (look, size) texture is built once and shared.
    public static class DecorLook
    {
        public const int PixelsPerTile = 40;
        public const int MaxSolidRun = 24; // px: shorter than any floor or platform top edge (a whole tile and up)

        static readonly Dictionary<(DecorKind, int, int), Sprite> cache = new Dictionary<(DecorKind, int, int), Sprite>();

        public static float AlphaFor(DecorKind look)
        {
            switch (look)
            {
                case DecorKind.Pipe: return 0.45f; // as the ceiling pipe band
                case DecorKind.Crate:
                case DecorKind.Window: return 0.35f; // as the pillars
                default: return 0.4f;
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
        static bool Dash(int t) => t % 8 < 6;     // 6 on, 2 off
        static bool In(int v, int lo, int hi) => v >= lo && v < hi;

        // Dashed rectangle outline, `t` px thick, inset `inset` px.
        static bool DashedFrame(int x, int y, int w, int h, int inset, int t)
        {
            if (!In(x, inset, w - inset) || !In(y, inset, h - inset)) return false;
            bool horizontal = y < inset + t || y >= h - inset - t;
            bool vertical = x < inset + t || x >= w - inset - t;
            return (horizontal && Dash(x - inset)) || (vertical && Dash(y - inset));
        }

        // Tube along x (called transposed for a vertical pipe): edges 2 px, 1 px checker; a flange every tile:
        // solid, 4 px wide and 3 px proud when horizontal; when vertical only a 2 px nub on each side, never a bar
        // across the tube, so a vertical pipe can't read as a ladder.
        static bool Pipe(int x, int y, int w, int h, bool vertical)
        {
            int t = Mathf.Min(h - 8, 16);
            if (t < 6) t = Mathf.Max(4, h - 2);
            int y0 = (h - t) / 2, y1 = y0 + t;
            if (vertical)
            {
                if (In(x % PixelsPerTile, 19, 21) && (y == y0 - 1 || y == y1)) return true; // nubs, no rung across
            }
            else if (In(x % PixelsPerTile, 18, 22) && In(y, y0 - 3, y1 + 3)) return true;
            bool edge = In(y, y0, y0 + 2) || In(y, y1 - 2, y1);
            if (edge) return Checker(x, y);
            // A dotted highlight along the tube (dots, never diagonal hatching: that is the striped-floor hazard).
            return y == y0 + 4 && x % 4 == 0;
        }

        // Sagging cable between clamps at the top corners; dashed so its flat middle never reads as a ledge.
        static bool Cable(int x, int y, int w, int h)
        {
            if ((x < 4 || x >= w - 4) && In(y, h - 10, h - 2)) return true; // clamps
            float u = 2f * x / Mathf.Max(1, w - 1) - 1f;
            float sag = Mathf.Min(h - 10, 6 + w * 0.08f);
            float yc = h - 6 - sag * (1f - u * u);
            return Mathf.Abs(y - yc) < 1.1f && x % 10 < 7;
        }

        // Tall rect: a cable hanging from a clamp at the top, wiggling 2 px.
        static bool HangingCable(int x, int y, int w, int h)
        {
            int cx = w / 2;
            if (In(x, cx - 3, cx + 3) && y >= h - 6) return true; // clamp
            float xc = cx + 2f * Mathf.Sin(y * 2f * Mathf.PI / PixelsPerTile);
            return Mathf.Abs(x - xc) < 1.1f && y % 10 < 8;
        }

        // Handrail: posts (2 px) every tile, dashed top bar (3 px), checker mid bar (2 px).
        static bool Rail(int x, int y, int w, int h)
        {
            int top = h - 8;
            if (In(x % PixelsPerTile, 19, 21) && y < top) return true;
            if (In(y, top, top + 3)) return Dash(x);
            int mid = top / 2;
            return In(y, mid, mid + 2) && Checker(x, y);
        }

        // Tall rect: a vertical guide rail, no top bar (it must not read as a ledge): a solid 2 px track and a
        // 1 px checker track 8 px apart, joined by a 2 x 2 dot every tile.
        static bool GuideRail(int x, int y, int w, int h)
        {
            int cx = w / 2;
            if (In(x, cx - 5, cx - 3)) return true;
            if (x == cx + 3) return Checker(x, y);
            return In(y % PixelsPerTile, 19, 21) && In(x, cx - 1, cx + 1);
        }

        // Vent grille: 2 px checker frame, dashed 2 px slats every 6 px inside.
        static bool Vent(int x, int y, int w, int h)
        {
            const int inset = 4, t = 2;
            if (!In(x, inset, w - inset) || !In(y, inset, h - inset)) return false;
            bool frame = x < inset + t || x >= w - inset - t || y < inset + t || y >= h - inset - t;
            if (frame) return Checker(x, y);
            bool inner = In(x, inset + 6, w - inset - 6) && In(y, inset + 6, h - inset - 6);
            return inner && (y - inset) % 6 < 2 && x % 12 < 10;
        }

        static readonly float[] SignRows = { 0.7f, 0.5f, 0.3f };    // "text" rows, fraction of the panel height
        static readonly float[] SignLengths = { 0.8f, 0.55f, 0.7f }; // their lengths, fraction of the panel width

        // Sign: panel on two wires from the top, dashed frame, three rows of "words".
        static bool Sign(int x, int y, int w, int h)
        {
            int top = h - Mathf.Min(10, h / 4);           // panel top; wires above it
            const int inset = 4;
            if (y >= top) return x == w / 4 || x == w - 1 - w / 4;
            if (DashedFrame(x, y, w, top, inset, 2)) return true;
            int ix0 = inset + 8, ix1 = w - inset - 8, ih = top - 2 * inset;
            if (ix1 <= ix0 || ih < 12) return false;
            for (int i = 0; i < SignRows.Length; i++)
            {
                int ry = inset + Mathf.RoundToInt(SignRows[i] * ih);
                if (!In(y, ry - 1, ry + 1)) continue;
                int end = ix0 + Mathf.RoundToInt(SignLengths[i] * (ix1 - ix0));
                return In(x, ix0, end) && (x - ix0) % 14 < 10;
            }
            return false;
        }

        // Crate: dashed box, two dashed end battens, 1 px checker plank seams every 10 px. No X (that mark
        // belongs to the echo death and the crash dialog's close button).
        static bool Crate(int x, int y, int w, int h)
        {
            const int inset = 3;
            if (DashedFrame(x, y, w, h, inset, 2)) return true;
            if (!In(x, inset + 2, w - inset - 2) || !In(y, inset + 2, h - inset - 2)) return false;
            if (In(x, inset + 6, inset + 8) || In(x, w - inset - 8, w - inset - 6)) return Dash(y);
            return (y - inset) % 10 == 0 && Checker(x, y);
        }

        // Window: dashed frame, solid vertical mullion, dashed transom, sparse dots and a glare stroke.
        static bool Window(int x, int y, int w, int h)
        {
            const int inset = 3;
            if (DashedFrame(x, y, w, h, inset, 2)) return true;
            if (!In(x, inset + 2, w - inset - 2) || !In(y, inset + 2, h - inset - 2)) return false;
            int cx = w / 2, cy = h / 2;
            if (In(x, cx - 1, cx + 1)) return true;
            if (In(y, cy - 1, cy + 1)) return Dash(x);
            int gx = x - (inset + 6), gy = (h - inset - 6) - y; // glare in the upper-left pane
            if (gx >= 0 && gy >= 0 && gx + gy < Mathf.Min(cx, h - cy) - 10 && (gx - gy == 0 || gx - gy == 4)) return gx + gy > 4;
            return x % 9 == 4 && y % 9 == 4; // the dim outside
        }
    }
}
