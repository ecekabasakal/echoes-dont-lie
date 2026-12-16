using System;
using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    // Position of a moving platform as a pure function of the loop's fixed-step index, so the platform is
    // in exactly the same place at the same step of every loop (echoes stay in sync).
    // One period = start -> end -> start; the platform is at Start on step 0.
    // Profile: linear there and back (constant speed, instant turn-around at the ends).
    public readonly struct PlatformPath
    {
        public readonly Vector2 Start;
        public readonly Vector2 Offset;
        public readonly float PeriodSeconds;
        public readonly float StepsPerSecond;

        public PlatformPath(Vector2 start, Vector2 offset, float periodSeconds, float stepsPerSecond = BuildInfo.PhysicsHz)
        {
            if (!(periodSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(periodSeconds), periodSeconds, "Period must be > 0.");
            if (!(stepsPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(stepsPerSecond), stepsPerSecond, "Step rate must be > 0.");
            Start = start;
            Offset = offset;
            PeriodSeconds = periodSeconds;
            StepsPerSecond = stepsPerSecond;
        }

        public Vector2 End => Start + Offset;

        // 0 at Start, 1 at End.
        public float ProgressAt(int step)
        {
            if (step <= 0) return 0f;
            double cycles = step / ((double)PeriodSeconds * StepsPerSecond);
            double phase = cycles - Math.Floor(cycles);
            return (float)(phase < 0.5 ? 2.0 * phase : 2.0 - 2.0 * phase);
        }

        public Vector2 PositionAt(int step) => Start + Offset * ProgressAt(step);

        // Velocity during the physics step that moves the platform from `step` to `step + 1`.
        public Vector2 VelocityAt(int step) => (PositionAt(step + 1) - PositionAt(step)) * StepsPerSecond;
    }
}
