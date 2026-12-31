using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Levels
{
    // Plain data produced by LevelParser. Format: docs/LEVEL_FORMAT.md.
    // Tile coordinates: x = column (0 = left), y = row counted from the BOTTOM grid row (0 = bottom).
    // 1 tile = 1 world unit. SourcePos values are 1-based file line/column, for error messages.

    public enum TileType : byte { Empty, Wall }

    public enum HazardVisual { Unset, RedFloor, Spikes, StripedFloor }

    // Unset is the default on purpose: a hazard built without an explicit lethality is a validation error,
    // never silently safe or deadly.
    public enum Lethality { Unset, Lethal, Safe }

    public enum DoorLogic { And, Or }

    public readonly struct SourcePos
    {
        public readonly int Line;
        public readonly int Column;

        public SourcePos(int line, int column)
        {
            Line = line;
            Column = column;
        }

        public override string ToString() => $"line {Line}, col {Column}";
    }

    // A rectangular object placed in the grid (one connected block of its symbol).
    public class PlacedObject
    {
        public char Symbol;
        public RectInt Rect;
        public SourcePos Pos; // top-left cell in the file
    }

    public sealed class SpawnDefinition : PlacedObject
    {
        public Vector2Int Cell => Rect.position;
    }

    public sealed class ExitDefinition : PlacedObject
    {
        public bool IsFake;
    }

    public sealed class PlateDefinition : PlacedObject { }

    public sealed class CrackedWallDefinition : PlacedObject { }

    public sealed class DoorDefinition : PlacedObject
    {
        public DoorLogic Logic = DoorLogic.And;
        public readonly List<char> Plates = new List<char>();
        public readonly List<SourcePos> PlatePositions = new List<SourcePos>(); // parallel to Plates (links: block)
    }

    public sealed class HazardDefinition
    {
        public char Symbol;
        public HazardVisual Visual;
        public Lethality Lethality;
        public readonly List<Vector2Int> Cells = new List<Vector2Int>();
        public SourcePos LegendPos;

        public bool IsLethal => Lethality == Lethality.Lethal;
    }

    public sealed class MovingPlatformDefinition : PlacedObject
    {
        public Vector2Int Offset;   // tiles from start to end, y up
        public float PeriodSeconds; // full cycle start -> end -> start; restarts every loop
        public SourcePos LegendPos;

        public Vector2Int Start => Rect.position;
        public Vector2Int End => Rect.position + Offset;
    }

    // Crash dialog (room 3-1). 'dialog': solid parts of any shape (title bar, frame), like walls.
    public sealed class DialogDefinition
    {
        public char Symbol;
        public readonly List<Vector2Int> Cells = new List<Vector2Int>();
        public SourcePos LegendPos;
    }

    // 'close-button' (solid, touching it ends the loop) or 'report-button' (solid, does nothing).
    public sealed class DialogButtonDefinition : PlacedObject
    {
        public bool IsClose;
    }

    // Purely visual set dressing ('decor'): no collider, never blocks or triggers anything. Unset = no look= given
    // (a validation error).
    public enum DecorKind { Unset, Pipe, Cable, Rail, Vent, Sign, Crate, Window }

    // One connected block of a 'decor' symbol (a filled rectangle).
    public sealed class DecorDefinition : PlacedObject
    {
        public DecorKind Look;
        public SourcePos LegendPos;
    }

    // One connected block of a 'zone' symbol (a filled rectangle): an invisible, non-solid trigger area for
    // narrator reactions ("on zone-<symbol>: ..."). Several blocks of one symbol are one zone.
    public sealed class ZoneDefinition : PlacedObject { }

    public enum ForgedAction { Unset, StepOff }

    // One line of the forged: block (ForgedEchoModifier). Values keeps the raw key=value text.
    public sealed class ForgedEchoEntry
    {
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public SourcePos Pos;

        public int EchoNumber;      // echo=N: the Nth echo made in the room (1 = oldest), counted again after C
        public float AtSeconds;     // at=seconds into the loop when the deviation starts
        public ForgedAction Action; // action=step-off
        public float Dx;            // dx=tiles sideways (signed, non-zero) for step-off
    }

    public sealed class LevelDefinition
    {
        public const float DefaultLoopSeconds = 15f;
        public const int DefaultMaxEchoes = 4;

        public string Id;
        public string Title;
        public string NarratorId;          // null if the room has no narrator script
        public float LoopSeconds = DefaultLoopSeconds;
        public int MaxEchoes = DefaultMaxEchoes;
        public float? DisplayedLoopSeconds; // fake HUD loop length (Chapter 2 interface lie); null = show the real one
        public readonly List<string> Hints = new List<string>(); // on-screen hint lines (header 'hint:', repeatable), in file order

        public int Width;
        public int Height;
        public TileType[] Tiles = new TileType[0]; // index y * Width + x
        public SourcePos GridPos;                  // first grid row in the file

        public readonly List<SpawnDefinition> Spawns = new List<SpawnDefinition>();
        public readonly List<ExitDefinition> Exits = new List<ExitDefinition>();
        public readonly List<PlateDefinition> Plates = new List<PlateDefinition>();
        public readonly List<DoorDefinition> Doors = new List<DoorDefinition>();
        public readonly List<HazardDefinition> Hazards = new List<HazardDefinition>();
        public readonly List<MovingPlatformDefinition> MovingPlatforms = new List<MovingPlatformDefinition>();
        public readonly List<CrackedWallDefinition> CrackedWalls = new List<CrackedWallDefinition>();
        public readonly List<DialogDefinition> Dialogs = new List<DialogDefinition>();
        public readonly List<DialogButtonDefinition> DialogButtons = new List<DialogButtonDefinition>();
        public readonly List<ForgedEchoEntry> ForgedEchoes = new List<ForgedEchoEntry>();
        public readonly List<DecorDefinition> Decors = new List<DecorDefinition>();
        public readonly List<ZoneDefinition> Zones = new List<ZoneDefinition>();

        // Where each header key was written; missing keys use their default.
        public readonly Dictionary<string, SourcePos> HeaderPositions = new Dictionary<string, SourcePos>();

        // Valid only after a successful parse (exactly one spawn).
        public Vector2Int Spawn => Spawns[0].Cell;

        // The final room (3-4, spec 5.1) is the room with a cracked wall: the wall crack is used only there
        // (spec 4.4). The game runs it with Ending.FinalRoom instead of the loop.
        public bool IsFinalRoom => CrackedWalls.Count > 0;

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public bool InBounds(RectInt r) => r.width > 0 && r.height > 0 && InBounds(r.xMin, r.yMin) && InBounds(r.xMax - 1, r.yMax - 1);

        public TileType GetTile(int x, int y) => InBounds(x, y) ? Tiles[y * Width + x] : TileType.Empty;

        public PlateDefinition FindPlate(char symbol)
        {
            foreach (var p in Plates)
                if (p.Symbol == symbol) return p;
            return null;
        }

        public SourcePos HeaderPos(string key) =>
            HeaderPositions.TryGetValue(key, out var pos) ? pos : new SourcePos(1, 1);
    }
}
