using System.Collections.Generic;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.Style
{
    // Ambient details from concept-gameplay-2-1.html (spec 7.4), generated per room from its tiles and built once
    // under the room root (destroyed with it):
    //   pipe band  under the ceiling: 26 px tall, 4 px white top/bottom border, a 4 px rib every 40 px.
    //   pillars    dotted columns (2 px dots, ~9 px apart) at 35% opacity, from a floor up to a ceiling.
    //   dust       a few 4 x 4 px white specks at 40-60% that drift up 24 px and back (6 s each way).
    // All of it sorts behind the lamp, the walls, the figures and every room object, and none of it is placed
    // on a room object's cells (exits, hazards, plates, doors, platform paths, the crash dialog); pillars and dust
    // also stay off decor (the pipe band runs on behind it). A fake and a real object always get the same
    // (empty) background, so the ambience can never give a lie away.
    // The final room (3-4) gets dust only, so its crack and light stay clean.
    // Deterministic: the layout depends only on the room data and a seed from its id.
    public static class RoomAmbience
    {
        public const int PillarSortingOrder = -130;
        public const int PipeSortingOrder = -120; // the lamp (-100) hangs in front of the pipes
        public const int DustSortingOrder = -90;

        public const float PipeHeight = 26f / 40f;
        public const float PipeAlpha = 0.45f;
        public const float PillarAlpha = 0.35f;
        public const float PillarInset = 0.125f;   // each side: a 2-tile column is 1.75 tiles wide
        public const int MinPillarRunTiles = 4;    // floor-to-ceiling only, never a stub
        public const int MinPipeTiles = 2;
        public const float DustSize = 0.1f;        // 4 reference px
        public const int MaxDust = 24;
        public const int MinDust = 3;
        public const int EmptyCellsPerDust = 36;   // concept: 6 specks in about 210 open tiles

        static readonly float[] DustAlphas = { 0.4f, 0.5f, 0.6f };

        public sealed class Layout
        {
            public readonly List<Rect> Pillars = new List<Rect>();
            public readonly List<Rect> Pipes = new List<Rect>();
            public readonly List<Vector3> Dust = new List<Vector3>(); // x, y = center; z = alpha
        }

        public static GameObject Build(LevelDefinition def, Transform roomRoot)
        {
            var layout = Generate(def);
            var root = new GameObject("Ambience");
            root.transform.SetParent(roomRoot, false);

            for (int i = 0; i < layout.Pillars.Count; i++)
                Add(root.transform, "Pillar", layout.Pillars[i], StyleSprites.Square, DitherMaterials.For(DitherMode.Dots9),
                    PillarAlpha, PillarSortingOrder, false);
            for (int i = 0; i < layout.Pipes.Count; i++)
                Add(root.transform, "Pipes", layout.Pipes[i], StyleSprites.PipeBand, DitherMaterials.Player,
                    PipeAlpha, PipeSortingOrder, true);

            if (layout.Dust.Count > 0)
            {
                var dust = new GameObject("Dust");
                dust.transform.SetParent(root.transform, false);
                for (int i = 0; i < layout.Dust.Count; i++)
                {
                    var d = layout.Dust[i];
                    var rect = new Rect(d.x - DustSize * 0.5f, d.y - DustSize * 0.5f, DustSize, DustSize);
                    Add(dust.transform, "Speck", rect, StyleSprites.Square, DitherMaterials.Player, d.z, DustSortingOrder, false);
                }
                dust.AddComponent<DustDrift>();
            }
            return root;
        }

        static void Add(Transform parent, string name, Rect rect, Sprite sprite, Material material, float alpha, int order, bool tiled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = rect.center;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = material;
            r.color = new Color(1f, 1f, 1f, alpha);
            r.sortingOrder = order;
            if (tiled)
            {
                r.drawMode = SpriteDrawMode.Tiled;
                r.size = rect.size;
            }
            else go.transform.localScale = new Vector3(rect.width, rect.height, 1f);
        }

        public static Layout Generate(LevelDefinition def)
        {
            var layout = new Layout();
            int w = def.Width, h = def.Height;
            if (w <= 0 || h <= 0) return layout;
            var blocked = BlockedCells(def, false);
            var blockedOrDecor = BlockedCells(def, true);
            bool Free(int x, int y) => def.InBounds(x, y) && def.GetTile(x, y) == TileType.Empty && !blockedOrDecor[y * w + x];
            // The pipe band runs on over decor (a cable hanging from the ceiling leaves no gap in it); decor draws
            // in front of it.
            bool FreeForPipes(int x, int y) => def.InBounds(x, y) && def.GetTile(x, y) == TileType.Empty && !blocked[y * w + x];

            var rng = new Rng(Seed(def.Id));
            if (!def.IsFinalRoom)
            {
                AddPipes(def, layout, FreeForPipes);
                AddPillars(def, layout, Free, ref rng);
            }
            AddDust(def, layout, Free, ref rng);
            return layout;
        }

        // Under the top wall row: every column whose top cell is wall and the cell below it is open.
        static void AddPipes(LevelDefinition def, Layout layout, System.Func<int, int, bool> free)
        {
            int top = def.Height - 1, run = 0;
            for (int x = 0; x <= def.Width; x++)
            {
                bool on = x < def.Width && def.GetTile(x, top) == TileType.Wall && free(x, top - 1);
                if (on) { run++; continue; }
                if (run >= MinPipeTiles) layout.Pipes.Add(new Rect(x - run, top - PipeHeight, run, PipeHeight));
                run = 0;
            }
        }

        // One pillar per 16 tiles of width: in each equal section, a random column span (2 or 3 tiles) that is
        // open from a floor to a ceiling (wall under and over the whole span) for at least MinPillarRunTiles,
        // so a pillar never floats or ends on a room object. Positions are tried in random order; a section
        // with no such span gets no pillar.
        static void AddPillars(LevelDefinition def, Layout layout, System.Func<int, int, bool> free, ref Rng rng)
        {
            int count = Mathf.Max(1, def.Width / 16);
            float section = (float)def.Width / count;
            for (int i = 0; i < count; i++)
            {
                int span = rng.Range(2, 4);
                int lo = Mathf.CeilToInt(i * section) + 1;
                int hi = Mathf.FloorToInt((i + 1) * section) - 1 - span;
                if (hi < lo) continue;
                int tries = hi - lo + 1, first = rng.Range(0, tries);
                for (int t = 0; t < tries; t++)
                {
                    int x0 = lo + (first + t) % tries;
                    int before = layout.Pillars.Count;
                    AddPillarRuns(def, layout, free, x0, span);
                    if (layout.Pillars.Count > before) break;
                }
            }
        }

        static void AddPillarRuns(LevelDefinition def, Layout layout, System.Func<int, int, bool> free, int x0, int span)
        {
            bool Solid(int y)
            {
                if (y < 0 || y >= def.Height) return true;
                for (int x = x0; x < x0 + span; x++)
                    if (def.GetTile(x, y) != TileType.Wall) return false;
                return true;
            }
            int run = 0;
            for (int y = 0; y <= def.Height; y++)
            {
                bool open = y < def.Height;
                for (int x = x0; open && x < x0 + span; x++) open = free(x, y);
                if (open) { run++; continue; }
                if (run >= MinPillarRunTiles && Solid(y - run - 1) && Solid(y))
                    layout.Pillars.Add(new Rect(x0 + PillarInset, y - run, span - 2f * PillarInset, run));
                run = 0;
            }
        }

        // Specks on open cells whose cell above is open too (they drift up to 0.6 tiles), on a 4 px grid.
        static void AddDust(LevelDefinition def, Layout layout, System.Func<int, int, bool> free, ref Rng rng)
        {
            var cells = new List<Vector2Int>();
            for (int y = 0; y < def.Height; y++)
                for (int x = 0; x < def.Width; x++)
                    if (free(x, y) && free(x, y + 1)) cells.Add(new Vector2Int(x, y));
            int target = Mathf.Clamp(cells.Count / EmptyCellsPerDust, MinDust, MaxDust);
            for (int i = 0; i < target && cells.Count > 0; i++)
            {
                int k = rng.Range(0, cells.Count);
                var c = cells[k];
                cells[k] = cells[cells.Count - 1];
                cells.RemoveAt(cells.Count - 1);
                float fx = (rng.Range(0, 10) + 0.5f) * DustSize, fy = (rng.Range(0, 10) + 0.5f) * DustSize;
                layout.Dust.Add(new Vector3(c.x + fx, c.y + fy, DustAlphas[rng.Range(0, DustAlphas.Length)]));
            }
        }

        // Cells of every room object: nothing ambient goes there (see the class comment).
        static bool[] BlockedCells(LevelDefinition def, bool withDecor)
        {
            var b = new bool[def.Width * def.Height];
            void Mark(RectInt r)
            {
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++)
                        if (def.InBounds(x, y)) b[y * def.Width + x] = true;
            }
            void MarkCell(Vector2Int c) => Mark(new RectInt(c, Vector2Int.one));

            foreach (var o in def.Exits) Mark(o.Rect);
            foreach (var o in def.Plates) Mark(o.Rect);
            foreach (var o in def.Doors) Mark(o.Rect);
            foreach (var o in def.CrackedWalls) Mark(o.Rect);
            foreach (var o in def.DialogButtons) Mark(o.Rect);
            if (withDecor) foreach (var o in def.Decors) Mark(o.Rect); // pillars and dust never draw through decor
            foreach (var hz in def.Hazards) foreach (var c in hz.Cells) MarkCell(c);
            foreach (var mp in def.MovingPlatforms)
            {
                var a = mp.Rect;
                var e = new RectInt(a.position + mp.Offset, a.size);
                Mark(new RectInt(Mathf.Min(a.xMin, e.xMin), Mathf.Min(a.yMin, e.yMin),
                    Mathf.Max(a.xMax, e.xMax) - Mathf.Min(a.xMin, e.xMin), Mathf.Max(a.yMax, e.yMax) - Mathf.Min(a.yMin, e.yMin)));
            }
            // The crash dialog: its whole bounding box (frame, buttons and the filled body).
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var d in def.Dialogs)
                foreach (var c in d.Cells) { min = Vector2Int.Min(min, c); max = Vector2Int.Max(max, c); }
            foreach (var o in def.DialogButtons) { min = Vector2Int.Min(min, o.Rect.min); max = Vector2Int.Max(max, o.Rect.max - Vector2Int.one); }
            if (max.x >= min.x) Mark(new RectInt(min, max - min + Vector2Int.one));
            return b;
        }

        // FNV-1a of the room id: the same room always gets the same layout.
        public static uint Seed(string id)
        {
            uint hash = 2166136261;
            if (id != null)
                foreach (char ch in id) { hash ^= ch; hash *= 16777619; }
            return hash == 0 ? 1u : hash;
        }

        // xorshift32: small, allocation-free and identical on every platform.
        struct Rng
        {
            uint state;
            public Rng(uint seed) => state = seed;

            public int Range(int min, int maxExclusive)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return min + (int)(state % (uint)(maxExclusive - min));
            }
        }
    }
}
