using Echoes.Levels;
using UnityEngine;

namespace Echoes.World
{
    // Placeholder graybox sprites for world objects, drawn in code (white only, Section 7.1). Each is created
    // once and cached. 8 px per unit; full-rect meshes so they can be drawn in Tiled mode over a tile rect.
    // Hazard sprites depend only on the visual type, never on lethality (Section 4.4).
    public static class WorldSprites
    {
        public const int PixelsPerUnit = 8;
        const int N = PixelsPerUnit;

        static Sprite solid, block, cracked, doorOpen, exit, redFloor, spikes, stripedFloor;

        // Plain white unit square (plates).
        public static Sprite Solid => solid != null ? solid : solid = Create("WorldSolid", (x, y) => true);

        // Solid top edge + 50% checker (walls/platforms look, Section 7.3): closed doors, moving platforms.
        public static Sprite Block => block != null ? block : block = Create("WorldBlock", BlockPixel);

        // Block with a jagged crack through it.
        public static Sprite Cracked => cracked != null ? cracked : cracked = Create("WorldCracked",
            (x, y) => BlockPixel(x, y) && !OnCrack(x, y));

        // Sparse dots: where an open door is.
        public static Sprite DoorOpen => doorOpen != null ? doorOpen : doorOpen = Create("WorldDoorOpen",
            (x, y) => (x & 3) == 0 && (y & 3) == 0);

        // Doorway frame (left, right, top) with sparse dots inside. Real and fake exits share it.
        public static Sprite Exit => exit != null ? exit : exit = Create("WorldExit",
            (x, y) => x == 0 || x == N - 1 || y == N - 1 || ((x + y) & 3) == 0);

        public static Sprite ForHazard(HazardVisual visual)
        {
            switch (visual)
            {
                case HazardVisual.RedFloor:
                    // Horizontal hatch.
                    return redFloor != null ? redFloor : redFloor = Create("HazardRedFloor", (x, y) => (y & 1) == 0);
                case HazardVisual.Spikes:
                    // One upward triangle per tile.
                    return spikes != null ? spikes : spikes = Create("HazardSpikes",
                        (x, y) => Mathf.Abs(2 * x + 1 - N) <= 2 * (N - 1 - y));
                case HazardVisual.StripedFloor:
                    // Diagonal stripes, 2 px wide.
                    return stripedFloor != null ? stripedFloor : stripedFloor = Create("HazardStripedFloor",
                        (x, y) => ((x + y) & 3) < 2);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(visual), visual, "Hazard needs a visual type.");
            }
        }

        static bool BlockPixel(int x, int y) => y == N - 1 || ((x + y) & 1) == 0;

        static bool OnCrack(int x, int y)
        {
            int cx = 2 + (y * 3) / N + ((y & 2) >> 1); // wanders left/right as it goes down
            return x == cx || x == cx + 1;
        }

        static Sprite Create(string name, System.Func<int, int, bool> on)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[N * N];
            var white = new Color32(255, 255, 255, 255);
            var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    pixels[y * N + x] = on(x, y) ? white : clear;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var sprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Adds a child renderer covering `size` (world units), tiling the sprite once per unit.
        public static SpriteRenderer AddTiledVisual(Transform parent, Sprite sprite, Vector2 size, int layer)
        {
            var go = new GameObject("Visual") { layer = layer };
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size;
            return renderer;
        }
    }
}
