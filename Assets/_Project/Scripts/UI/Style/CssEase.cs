namespace Echoes.Style
{
    // CSS cubic-bezier timing functions, so animations match the concept HTML.
    public static class CssEase
    {
        // CSS "ease-in-out" = cubic-bezier(0.42, 0, 0.58, 1).
        public static float EaseInOut(float x) => CubicBezier(0.42f, 0f, 0.58f, 1f, x);

        public static float CubicBezier(float x1, float y1, float x2, float y2, float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;

            // Solve Bx(t) = x: Newton first, bisection if it doesn't converge.
            float t = x;
            for (int i = 0; i < 8; i++)
            {
                float err = Bezier(x1, x2, t) - x;
                if (System.Math.Abs(err) < 1e-6f) return Bezier(y1, y2, t);
                float d = BezierSlope(x1, x2, t);
                if (System.Math.Abs(d) < 1e-6f) break;
                t -= err / d;
            }
            float lo = 0f, hi = 1f;
            t = x;
            for (int i = 0; i < 40; i++)
            {
                float bx = Bezier(x1, x2, t);
                if (System.Math.Abs(bx - x) < 1e-6f) break;
                if (bx < x) lo = t; else hi = t;
                t = (lo + hi) * 0.5f;
            }
            return Bezier(y1, y2, t);
        }

        // 1D cubic bezier with P0 = 0, P3 = 1.
        static float Bezier(float p1, float p2, float t)
        {
            float u = 1f - t;
            return 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t;
        }

        static float BezierSlope(float p1, float p2, float t)
        {
            float u = 1f - t;
            return 3f * u * u * p1 + 6f * u * t * (p2 - p1) + 3f * t * t * (1f - p2);
        }
    }
}
