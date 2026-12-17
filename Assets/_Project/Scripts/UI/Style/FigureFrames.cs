using System;
using Echoes.Recording;

namespace Echoes.Style
{
    public enum FigurePose : byte
    {
        Idle,
        Walk1,
        Walk2,
        Walk3,
        Walk4,
        Jump,
    }

    // The small human pixel figure for the player and the echoes (Section 7.5; approved change 2026-12-16:
    // a person, not boxes). 16 x 20 figure pixels, drawn 2 reference px each = 32 x 40 px, exactly the
    // player's 0.8 x 1 tile collider: feet on the collider bottom, head top on the collider top, so standing
    // on an echo's head reads right. Facing right; facing left is a mirror (SpriteRenderer.flipX).
    // Rows are top to bottom, '#' = on. Pure data: FigureSprites bakes it; the review preview script parses these
    // rows, so keep the format (one quoted 16-char row per line).
    public static class FigureFrames
    {
        public const int Width = 16;
        public const int Height = 20;
        public const int PoseCount = 6;

        // Walk cycle by position, not time: the same x gives the same frame, so an echo replaying the recorded
        // positions walks exactly like the player did. 4 frames per 2 tiles (12 frames/s at 6 tiles/s).
        public const float WalkUnitsPerFrame = 0.5f;

        static readonly string[] Idle =
        {
            "....########....",
            "....########....",
            "....######.#....",
            "....######.#....",
            "....########....",
            "....########....",
            ".......##.......",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "...##########...",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....####.####...",
        };

        // Contact: legs apart, back arm raised, front arm lowered.
        static readonly string[] Walk1 =
        {
            "....########....",
            "....########....",
            "....######.#....",
            "....######.#....",
            "....########....",
            "....########....",
            ".......##.......",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "...##########.##",
            "...##########.##",
            "....###..###....",
            "...###....###...",
            "...###....###...",
            "..###......###..",
            "..###......###..",
            "..####.....####.",
        };

        // Passing: front leg lifted.
        static readonly string[] Walk2 =
        {
            "....########....",
            "....########....",
            "....######.#....",
            "....######.#....",
            "....########....",
            "....########....",
            ".......##.......",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "...##########...",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....###..####...",
            "....###.........",
            "....####........",
        };

        // Contact again, arms swapped.
        static readonly string[] Walk3 =
        {
            "....########....",
            "....########....",
            "....######.#....",
            "....######.#....",
            "....########....",
            "....########....",
            ".......##.......",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########...",
            "##.##########...",
            "....###..###....",
            "...###....###...",
            "...###....###...",
            "..###......###..",
            "..###......###..",
            "..####.....####.",
        };

        // Passing: back leg lifted.
        static readonly string[] Walk4 =
        {
            "....########....",
            "....########....",
            "....######.#....",
            "....######.#....",
            "....########....",
            "....########....",
            ".......##.......",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "##.##########.##",
            "...##########...",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....####.###....",
            ".........###....",
            ".........####...",
        };

        // Airborne (jump and fall): arms up, knees bent, feet off the bottom row.
        static readonly string[] Jump =
        {
            "....########....",
            "##..########..##",
            "##..######.#..##",
            "##..######.#..##",
            "##..########..##",
            "##..########..##",
            "##.....##.....##",
            "##.##########.##",
            "...##########...",
            "...##########...",
            "...##########...",
            "...##########...",
            "...##########...",
            "...##########...",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....###..###....",
            "....####.####...",
            "................",
        };

        static readonly string[][] Rows = { Idle, Walk1, Walk2, Walk3, Walk4, Jump };

        // Row yTop counted from the top.
        public static bool IsOn(FigurePose pose, int x, int yTop) => Rows[(int)pose][yTop][x] == '#';

        // The pose for a recorded state at horizontal position x (world units).
        public static FigurePose Select(EchoAnimState state, float x)
        {
            switch (state)
            {
                case EchoAnimState.Run: return WalkPose(x);
                case EchoAnimState.Jump:
                case EchoAnimState.Fall: return FigurePose.Jump;
                default: return FigurePose.Idle;
            }
        }

        public static FigurePose WalkPose(float x)
        {
            long i = (long)Math.Floor(x / WalkUnitsPerFrame) % 4;
            if (i < 0) i += 4;
            return (FigurePose)((int)FigurePose.Walk1 + (int)i);
        }
    }
}
