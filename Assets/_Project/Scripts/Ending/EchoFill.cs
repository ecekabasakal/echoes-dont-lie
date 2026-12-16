using System.Collections.Generic;
using Echoes.Style;

namespace Echoes.Ending
{
    // One echo figure of the obey ending: the tile it stands in and its age look.
    public readonly struct EchoFillCell
    {
        public readonly int X;
        public readonly int Y;
        public readonly DitherMode Mode;

        public EchoFillCell(int x, int y, DitherMode mode)
        {
            X = x;
            Y = y;
            Mode = mode;
        }
    }

    // Where the echoes appear when the player obeys (spec 5.1 "the screen slowly fills with echoes"), pure C# and
    // deterministic (fixed seed, no UnityEngine.Random). The figures stack: each new one stands on the floor or on
    // the head of the one below it in its column, like echoes standing on echoes, until every column is full.
    // Columns given as "occupied" (the player, the waiting figures) start one row up.
    // Looks: mostly old, faint echoes (Dots9 40%, Dots6 30%, Checker4 20%, Checker2 10%).
    public static class EchoFill
    {
        public const uint DefaultSeed = 0x3A4u;

        public static List<EchoFillCell> Order(int xMin, int xMax, int floorY, int topY,
            ICollection<int> occupiedColumns = null, uint seed = DefaultSeed)
        {
            var cells = new List<EchoFillCell>();
            if (xMax <= xMin || topY <= floorY) return cells;

            int columns = xMax - xMin;
            var height = new int[columns];
            var open = new List<int>(columns);
            for (int i = 0; i < columns; i++)
            {
                height[i] = floorY + (occupiedColumns != null && occupiedColumns.Contains(xMin + i) ? 1 : 0);
                if (height[i] < topY) open.Add(i);
            }

            uint state = seed == 0 ? 1u : seed;
            while (open.Count > 0)
            {
                int pick = (int)(Next(ref state) % (uint)open.Count);
                int c = open[pick];
                cells.Add(new EchoFillCell(xMin + c, height[c], ModeFor(Next(ref state))));
                height[c]++;
                if (height[c] >= topY)
                {
                    open[pick] = open[open.Count - 1];
                    open.RemoveAt(open.Count - 1);
                }
            }
            return cells;
        }

        // How many of `total` figures are visible at progress p (0..1): slow at first, then faster (p squared).
        public static int VisibleCount(int total, float progress)
        {
            if (progress <= 0f) return 0;
            if (progress >= 1f) return total;
            return (int)(total * progress * progress);
        }

        static DitherMode ModeFor(uint r)
        {
            uint p = r % 10;
            if (p < 4) return DitherMode.Dots9;
            if (p < 7) return DitherMode.Dots6;
            if (p < 9) return DitherMode.Checker4;
            return DitherMode.Checker2;
        }

        // xorshift32
        static uint Next(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return s;
        }
    }
}
