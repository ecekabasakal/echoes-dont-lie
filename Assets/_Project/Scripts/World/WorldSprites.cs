using Echoes.Levels;
using Echoes.Style;
using UnityEngine;

namespace Echoes.World
{
    // Sprites and looks of the world objects, Style E (Section 7.3), drawn in code (white only, Section 7.1).
    // Each sprite is created once and cached. Patterns (checker, stripes) come from the Echoes/Dither shader
    // (DitherMaterials), which anchors them to screen pixels, so neighbouring pieces line up; the sprites here are
    // mostly shape masks for it.
    //
    // Hazard looks depend only on the visual type, never on lethality (Section 4.4): a lying hazard is drawn by
    // exactly the same sprite, material, color and size as a real one.
    public static class WorldSprites
    {
        public const int PixelsPerUnit = 8;
        const int N = PixelsPerUnit;

        // Reference pixels per tile (1280x720 view of 32x18 tiles). Detail sprites use it so 1 texel = 1 px.
        public const int ReferencePixelsPerTile = 40;

        // Wall/platform top edge (concept: border-top 4px) in world units.
        public const float TopEdgeUnits = DitherMaterials.WallTopEdgePx / ReferencePixelsPerTile;

        // Exit doorway frame (concept: 4px border on left, top and right; no bottom) in world units.
        public const float ExitFrameUnits = 4f / ReferencePixelsPerTile;

        // Opacity of an open door: a faint ghost of the closed door, so the doorway stays visible.
        public const byte DoorOpenAlpha = 64;

        static Sprite solid, block, cracked, doorOpen, redFloor, spikes, stripedFloor;

        // Plain white unit square (plates, crash dialog parts, wall fill mask). 8 px per unit, for Tiled mode.
        public static Sprite Solid => solid != null ? solid : solid = Create("WorldSolid", N, N, (x, y) => 255);

        // Closed door / moving platform: one opaque unit square, drawn Simple and scaled to the rect, so the
        // Wall material's 4 px top edge sits on top of the whole rect (not on every tile).
        public static Sprite Block => block != null ? block : block = Create("WorldBlock", 4, 4, (x, y) => 255);

        // Open door: the same shape at DoorOpenAlpha (the Wall material multiplies by the mask's alpha).
        public static Sprite DoorOpen => doorOpen != null ? doorOpen : doorOpen = Create("WorldDoorOpen", 4, 4, (x, y) => DoorOpenAlpha);

        // Cracked wall (final room): wall fill with a jagged crack through every tile.
        public static Sprite Cracked => cracked != null ? cracked : cracked = Create("WorldCracked", N, N,
            (x, y) => OnCrack(x, y) ? (byte)0 : (byte)255);

        public static Sprite ForHazard(HazardVisual visual)
        {
            switch (visual)
            {
                case HazardVisual.RedFloor:
                    // Unused (Style E has no red floor); horizontal hatch so it differs from the others.
                    return redFloor != null ? redFloor : redFloor = Create("HazardRedFloor", N, N, (x, y) => (y & 1) == 0 ? (byte)255 : (byte)0);
                case HazardVisual.Spikes:
                    // Concept: a row of solid teeth 8 px wide. 5 per tile, tips 36 px up (the hitbox top).
                    return spikes != null ? spikes : spikes = Create("HazardSpikes", ReferencePixelsPerTile, ReferencePixelsPerTile,
                        (x, y) => InSpike(x, y) ? (byte)255 : (byte)0);
                case HazardVisual.StripedFloor:
                    // Shape mask only; the stripes and the top edge come from DitherMaterials.StripedFloor.
                    return stripedFloor != null ? stripedFloor : stripedFloor = Create("HazardStripedFloor", 4, 4, (x, y) => 255);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(visual), visual, "Hazard needs a visual type.");
            }
        }

        // Spike teeth in a 40 x 40 px tile: tooth k covers x in [8k, 8k+8); its two middle columns reach
        // SpikeTipPx (the top of the hazard's hitbox), each column further out is 9 px lower.
        public const int SpikeToothPx = 8, SpikeTipPx = 36;

        public static bool InSpike(int x, int y)
        {
            float d = Mathf.Abs((x % SpikeToothPx) + 0.5f - SpikeToothPx * 0.5f); // 0.5, 1.5, 2.5, 3.5
            float h = SpikeTipPx * (1f - (d - 0.5f) / (SpikeToothPx * 0.5f));
            return y < h;
        }

        static bool OnCrack(int x, int y)
        {
            int cx = 2 + (y * 3) / N + ((y & 2) >> 1); // wanders left/right as it goes down
            return x == cx || x == cx + 1;
        }

        static Sprite Create(string name, int w, int h, System.Func<int, int, byte> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = new Color32(255, 255, 255, alpha(x, y));
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            // Every sprite is exactly 1 x 1 world unit.
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Adds a child renderer covering `size` (world units) with the sprite's Style E look:
        //  - Block / DoorOpen (doors, moving platforms): Simple, scaled to the rect, Wall material
        //    (4 px top edge + 50% checker). Door swaps Block <-> DoorOpen on the same renderer.
        //  - Solid (plates, dialog parts): tiled, plain white.
        //  - Cracked: tiled, 50% checker fill through the crack mask.
        //  - Hazards: spikes tiled solid white; striped floor Simple with the StripedFloor material.
        // Chosen by sprite only, so real and lying hazards of one visual type always look the same.
        public static SpriteRenderer AddTiledVisual(Transform parent, Sprite sprite, Vector2 size, int layer)
        {
            var go = new GameObject("Visual") { layer = layer };
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            bool simple = sprite == Block || sprite == DoorOpen || sprite == ForHazard(HazardVisual.StripedFloor);
            if (simple)
            {
                renderer.drawMode = SpriteDrawMode.Simple;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                renderer.sharedMaterial = sprite == stripedFloor ? DitherMaterials.StripedFloor : DitherMaterials.Wall;
            }
            else
            {
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                renderer.size = size;
                if (sprite == Cracked) renderer.sharedMaterial = DitherMaterials.For(DitherMode.Checker4);
            }
            return renderer;
        }

        // Wall fill (Section 7.3): 50% checker over the whole rect, tiled. The top edges are separate strips
        // (AddTopEdge) on the wall tops that are open to the room, so merged wall rects never show a seam.
        public static SpriteRenderer AddWallFill(Transform parent, Vector2 size, int layer)
        {
            var renderer = AddTiledVisual(parent, Solid, size, layer);
            renderer.sharedMaterial = DitherMaterials.For(DitherMode.Checker4);
            return renderer;
        }

        // A solid white strip TopEdgeUnits tall whose top is at `top` (parent space), from x0 to x1.
        public static SpriteRenderer AddTopEdge(Transform parent, float x0, float x1, float top, int layer)
        {
            return AddStrip(parent, "TopEdge", new Vector2((x0 + x1) * 0.5f, top - TopEdgeUnits * 0.5f),
                new Vector2(x1 - x0, TopEdgeUnits), layer);
        }

        // A solid white axis-aligned rectangle (center and size in parent space).
        public static SpriteRenderer AddStrip(Transform parent, string name, Vector2 center, Vector2 size, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Block;
            return renderer;
        }

        // Outline of a w x h rect centered on the parent, `thickness` thick, without the bottom side if
        // openBottom (exit doorway). Strips: Left, Right, Top, Bottom (in that order).
        public static void AddFrame(Transform parent, Vector2 size, float thickness, bool openBottom, int layer)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, t = thickness;
            AddStrip(parent, "Left", new Vector2(-hx + t * 0.5f, 0f), new Vector2(t, size.y), layer);
            AddStrip(parent, "Right", new Vector2(hx - t * 0.5f, 0f), new Vector2(t, size.y), layer);
            AddStrip(parent, "Top", new Vector2(0f, hy - t * 0.5f), new Vector2(size.x - 2f * t, t), layer);
            if (!openBottom) AddStrip(parent, "Bottom", new Vector2(0f, -hy + t * 0.5f), new Vector2(size.x - 2f * t, t), layer);
        }
    }
}
