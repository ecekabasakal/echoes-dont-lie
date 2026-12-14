namespace Echoes.Style
{
    // C# mirror of the pattern math in Art/Shaders/Resources/EchoesDither.shader, for code that builds
    // textures (e.g. HUD memory icons) and for tests. (x, y) are reference pixels, y counted bottom-up;
    // with a 720 px tall screen the phase matches the concept CSS (top-down).
    public static class DitherPattern
    {
        public static bool IsLit(DitherMode mode, int x, int y)
        {
            switch (mode)
            {
                case DitherMode.Solid: return true;
                case DitherMode.Checker2: return Checker(x, y, 1);
                case DitherMode.Checker4: return Checker(x, y, 2);
                case DitherMode.Dots6: return Dot(x, y, 6, 2);
                case DitherMode.Dots9: return Dot(x, y, 9, 2);
                case DitherMode.Stripes: return Mod(x + y, 12) < 4;
                default: throw new System.ArgumentOutOfRangeException(nameof(mode), mode, null);
            }
        }

        static bool Checker(int x, int y, int cell) => Mod(FloorDiv(x, cell) + FloorDiv(y, cell), 2) == 0;

        static bool Dot(int x, int y, int period, int size)
        {
            int start = (period - size) / 2;
            int qx = Mod(x, period), qy = Mod(y, period);
            return qx >= start && qx < start + size && qy >= start && qy < start + size;
        }

        static int Mod(int a, int m) => ((a % m) + m) % m;
        static int FloorDiv(int a, int b) => (a - Mod(a, b)) / b;
    }
}
