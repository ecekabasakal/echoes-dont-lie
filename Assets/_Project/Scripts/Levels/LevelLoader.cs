using System;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using Echoes.World;
using UnityEngine;

namespace Echoes.Levels
{
    // Builds a room from a LevelDefinition at runtime (and in EditMode tests) under one root object, and
    // tears it down again. 1 tile = 1 world unit; tile (x, y) covers [x, x+1] x [y, y+1] relative to the root.
    //
    // Walls: runs of wall tiles are merged into a few rectangles (one BoxCollider2D each, layer World).
    // Hazards: their cells are merged into rectangles the same way; each keeps the symbol's visual and
    // lethality exactly as written in the file.
    public static class LevelLoader
    {
        public static LoadedRoom Build(LevelDefinition def, Transform parent, LoopManager loop)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));

            var root = new GameObject("Room " + def.Id);
            if (parent != null) root.transform.SetParent(parent, false);
            var room = new LoadedRoom(def, root.transform, loop);

            BuildWalls(def, room);

            foreach (var e in def.Exits)
            {
                var exit = Create<Exit>(room, (e.IsFake ? "FakeExit " : "Exit ") + e.Symbol, e.Rect);
                exit.Build(e.Rect.size, e.IsFake, e.Symbol);
                room.Exits.Add(exit);
            }

            var platesBySymbol = new Dictionary<char, PressurePlate>();
            foreach (var p in def.Plates)
            {
                var plate = Create<PressurePlate>(room, "Plate " + p.Symbol, p.Rect);
                plate.Build(p.Rect.size);
                platesBySymbol[p.Symbol] = plate;
                room.Plates.Add(plate);
                room.AddResettable(plate);
            }

            var linked = new List<PressurePlate>(4);
            foreach (var d in def.Doors)
            {
                var door = Create<Door>(room, "Door " + d.Symbol, d.Rect);
                door.Build(d.Rect.size);
                linked.Clear();
                foreach (char s in d.Plates)
                    if (platesBySymbol.TryGetValue(s, out var plate)) linked.Add(plate);
                door.SetLinks(d.Logic, linked);
                room.Doors.Add(door);
                room.AddResettable(door);
            }

            foreach (var hz in def.Hazards)
            {
                var cells = new HashSet<Vector2Int>(hz.Cells);
                foreach (var rect in MergeRects(def.Width, def.Height, (x, y) => cells.Contains(new Vector2Int(x, y))))
                {
                    var hazard = Create<Hazard>(room, "Hazard " + hz.Symbol, rect);
                    bool upsideDown = hz.Visual == HazardVisual.Spikes
                        && def.GetTile(rect.xMin, rect.yMax) == TileType.Wall
                        && def.GetTile(rect.xMin, rect.yMin - 1) != TileType.Wall;
                    hazard.Build(hz.Visual, hz.IsLethal, rect.size, upsideDown);
                    room.Hazards.Add(hazard);
                }
            }

            foreach (var mp in def.MovingPlatforms)
            {
                var platform = Create<MovingPlatform>(room, "Platform " + mp.Symbol, mp.Rect);
                var path = new PlatformPath(Center(mp.Rect), mp.Offset, mp.PeriodSeconds, BuildInfo.PhysicsHz);
                platform.Build(mp.Rect.size, path);
                if (loop != null) platform.Bind(loop.Controller);
                room.Platforms.Add(platform);
                room.AddResettable(platform);
            }

            foreach (var cw in def.CrackedWalls)
            {
                var wall = Create<CrackedWall>(room, "CrackedWall " + cw.Symbol, cw.Rect);
                wall.Build(cw.Rect.size);
                room.CrackedWalls.Add(wall);
                room.AddResettable(wall);
            }

            // Crash dialog (room 3-1): solid parts merged into rects like walls, then the buttons.
            foreach (var dlg in def.Dialogs)
            {
                var cells = new HashSet<Vector2Int>(dlg.Cells);
                foreach (var rect in MergeRects(def.Width, def.Height, (x, y) => cells.Contains(new Vector2Int(x, y))))
                {
                    var block = Create<DialogBlock>(room, "Dialog " + dlg.Symbol, rect);
                    block.Build(rect.size, DialogPart.Frame);
                    room.DialogBlocks.Add(block);
                }
            }

            foreach (var b in def.DialogButtons)
            {
                if (b.IsClose)
                {
                    var button = Create<CloseButton>(room, "CloseButton " + b.Symbol, b.Rect);
                    button.Build(b.Rect.size);
                    button.Bind(loop);
                    room.CloseButtons.Add(button);
                    room.AddResettable(button);
                }
                else
                {
                    var block = Create<DialogBlock>(room, "ReportButton " + b.Symbol, b.Rect);
                    block.Build(b.Rect.size, DialogPart.ReportButton);
                    room.DialogBlocks.Add(block);
                }
            }

            if (def.Dialogs.Count > 0) CrashDialogLook.Build(def, room.Root);

            foreach (var d in def.Decors)
            {
                var decor = Create<Decor>(room, "Decor " + d.Symbol, d.Rect);
                decor.Build(d.Look, d.Rect);
                room.Decors.Add(decor);
            }

            foreach (var z in def.Zones)
            {
                var zone = Create<Zone>(room, "Zone " + z.Symbol, z.Rect);
                zone.Build(z.Symbol, z.Rect.size);
                room.Zones.Add(zone);
            }

            if (def.ForgedEchoes.Count > 0)
            {
                // Never throws on bad data: invalid lines (the validator reports them) are skipped with one error.
                var deviations = new List<ForgedDeviation>(def.ForgedEchoes.Count);
                int skipped = 0;
                foreach (var f in def.ForgedEchoes)
                {
                    int startStep = f.AtSeconds >= 0f && !float.IsNaN(f.AtSeconds)
                        ? ForgedDeviation.StepForSeconds(f.AtSeconds, BuildInfo.PhysicsHz) : -1;
                    if (f.Action != ForgedAction.StepOff
                        || !ForgedDeviation.IsValid(f.EchoNumber, startStep, f.Dx, BuildInfo.PhysicsHz))
                    {
                        skipped++;
                        continue;
                    }
                    deviations.Add(new ForgedDeviation(f.EchoNumber, startStep, f.Dx, BuildInfo.PhysicsHz));
                }
                if (skipped > 0)
                    Debug.LogError($"[Echoes] Room {def.Id}: skipped {skipped} invalid forged: line(s); validate the level file for details.");
                var go = new GameObject("ForgedEchoes");
                go.transform.SetParent(room.Root, false);
                room.ForgedEchoes = go.AddComponent<ForgedEchoModifier>();
                room.ForgedEchoes.Bind(loop != null ? loop.Controller : null, loop != null ? loop.EchoSpawner : null,
                    deviations, room.Plates);
            }

            return room;
        }

        // World position of a tile rect's center (relative to the room root).
        public static Vector2 Center(RectInt r) => new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.5f);

        // Where the player stands at the start of each loop: the spawn tile's center.
        public static Vector2 SpawnPosition(LevelDefinition def) => Center(def.Spawns[0].Rect);

        // Greedy merge of set cells into rectangles: grow right along the row, then grow up while the whole
        // span is set. Every set cell ends up in exactly one rectangle. Deterministic (bottom-left first).
        public static List<RectInt> MergeRects(int width, int height, Func<int, int, bool> isSet)
        {
            var rects = new List<RectInt>();
            var used = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (used[y * width + x] || !isSet(x, y)) continue;

                    int w = 1;
                    while (x + w < width && !used[y * width + x + w] && isSet(x + w, y)) w++;

                    int h = 1;
                    while (y + h < height && RowFree(x, y + h, w)) h++;

                    for (int yy = y; yy < y + h; yy++)
                        for (int xx = x; xx < x + w; xx++)
                            used[yy * width + xx] = true;
                    rects.Add(new RectInt(x, y, w, h));
                }
            }
            return rects;

            bool RowFree(int x0, int row, int w)
            {
                for (int i = 0; i < w; i++)
                    if (used[row * width + x0 + i] || !isSet(x0 + i, row)) return false;
                return true;
            }
        }

        static void BuildWalls(LevelDefinition def, LoadedRoom room)
        {
            var walls = new GameObject("Walls") { layer = Layers.World };
            walls.transform.SetParent(room.Root, false);
            foreach (var rect in MergeRects(def.Width, def.Height, (x, y) => def.GetTile(x, y) == TileType.Wall))
            {
                var go = new GameObject($"Wall {rect.x},{rect.y} {rect.width}x{rect.height}") { layer = Layers.World };
                go.transform.SetParent(walls.transform, false);
                go.transform.localPosition = Center(rect);
                var box = go.AddComponent<BoxCollider2D>();
                box.size = rect.size;
                WorldSprites.AddWallFill(go.transform, rect.size, Layers.World);
                room.WallColliders.Add(box);
            }

            // Style E: a 4 px white edge on every wall top that is open to the room (not on the outer border).
            for (int y = 0; y < def.Height - 1; y++)
            {
                for (int x = 0; x < def.Width; x++)
                {
                    if (!OpenTop(def, x, y)) continue;
                    int x0 = x;
                    while (x < def.Width && OpenTop(def, x, y)) x++;
                    WorldSprites.AddTopEdge(walls.transform, x0, x, y + 1, Layers.World);
                }
            }
        }

        static bool OpenTop(LevelDefinition def, int x, int y) =>
            def.GetTile(x, y) == TileType.Wall && def.GetTile(x, y + 1) != TileType.Wall;

        static T Create<T>(LoadedRoom room, string name, RectInt rect) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(room.Root, false);
            go.transform.localPosition = Center(rect);
            return go.AddComponent<T>();
        }
    }

    // Everything one LevelLoader.Build created. Unload() unregisters, unbinds and destroys it all.
    public sealed class LoadedRoom
    {
        readonly List<IResettable> resettables = new List<IResettable>(16);
        LoopManager loop;

        public LevelDefinition Definition { get; }
        public Transform Root { get; private set; }
        public bool IsLoaded => Root != null;

        public readonly List<BoxCollider2D> WallColliders = new List<BoxCollider2D>();
        public readonly List<Exit> Exits = new List<Exit>();
        public readonly List<PressurePlate> Plates = new List<PressurePlate>();
        public readonly List<Door> Doors = new List<Door>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<MovingPlatform> Platforms = new List<MovingPlatform>();
        public readonly List<CrackedWall> CrackedWalls = new List<CrackedWall>();
        public readonly List<DialogBlock> DialogBlocks = new List<DialogBlock>();
        public readonly List<CloseButton> CloseButtons = new List<CloseButton>();
        public readonly List<Decor> Decors = new List<Decor>();
        public readonly List<Zone> Zones = new List<Zone>();

        // Null when the room has no forged: block. Events for the narrator / lie tracker.
        public ForgedEchoModifier ForgedEchoes { get; internal set; }

        public IReadOnlyList<IResettable> Resettables => resettables;

        public LoadedRoom(LevelDefinition definition, Transform root, LoopManager loopManager)
        {
            Definition = definition;
            Root = root;
            loop = loopManager;
        }

        // Loop settings for LoopManager.StartRoom.
        public RoomState CreateRoomState() =>
            new RoomState(Definition.LoopSeconds, Definition.MaxEchoes, LevelLoader.SpawnPosition(Definition));

        internal void AddResettable(IResettable item)
        {
            resettables.Add(item);
            if (loop != null) loop.Register(item);
        }

        public void Unload()
        {
            if (loop != null)
                foreach (var r in resettables) loop.Unregister(r);
            foreach (var p in Platforms)
                if (p != null) p.Unbind();
            foreach (var b in CloseButtons)
                if (b != null) b.Bind(null);
            if (ForgedEchoes != null) ForgedEchoes.Unbind();
            resettables.Clear();
            loop = null;

            if (Root != null)
            {
                // Deactivate first: Destroy is deferred to the end of the frame, and the old colliders must not
                // touch anything in the meantime (e.g. remaining physics steps of this frame).
                Root.gameObject.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(Root.gameObject);
                else UnityEngine.Object.DestroyImmediate(Root.gameObject);
            }
            Root = null;
        }
    }
}
