using System;
using UnityEngine;

namespace Echoes.Recording
{
    // One forged echo (memory lie, Section 4.6; room 3-2): a scripted deviation applied at replay time on top
    // of the recording. The stored recording is never changed. Everything here is a pure function of the
    // fixed step, so every replay of the forged echo is identical.
    //
    // step-off: from StartStep the echo walks OffsetX tiles sideways at walking speed, then keeps that
    // offset for the rest of the loop (still following any later recorded movement, shifted). The offset
    // runs on the recording's clock (Echo.ReplayStep): an echo whose recording has ended is frozen, so it
    // stops wherever its offset was at its last recorded step. Only x changes: the recorded y is kept, and
    // echo bodies are kinematic (they pass through walls), so the level must have floor at the same height
    // where it ends up and no wall in between (docs/LEVEL_FORMAT.md; the validator checks |dx| < width).
    //
    // The tell (Section 4.6 / 7.3), also deterministic: a sideways glitch of the visual starting at every
    // glitch step (every GlitchPeriodSteps; held on screen for at least one rendered frame by Echo), and the
    // dither pattern shifted by DitherOffset.
    public sealed class ForgedDeviation
    {
        // Same as the player's default PlayerTuning.moveSpeed, so the step-off looks like a normal walk.
        public const float WalkSpeed = 6f;

        // One glitch every 2 s at 50 Hz, the first 1 s into the loop.
        public const int GlitchPeriodSteps = 100;
        public const int GlitchPhaseSteps = 50;

        // Visual-only sideways jump during a glitch, in tiles (5 px at 40 px per tile). The body (plates,
        // head) never jitters.
        public const float GlitchShift = 0.125f;

        public static readonly Vector2Int DitherOffset = new Vector2Int(1, 0);

        // True when the constructor would accept these values (LevelLoader skips invalid forged lines).
        public static bool IsValid(int echoNumber, int startStep, float offsetX, float stepsPerSecond) =>
            echoNumber >= 1 && startStep >= 0 && offsetX != 0f && !float.IsNaN(offsetX) && !float.IsInfinity(offsetX)
            && stepsPerSecond > 0f;

        public ForgedDeviation(int echoNumber, int startStep, float offsetX, float stepsPerSecond)
        {
            if (echoNumber < 1) throw new ArgumentOutOfRangeException(nameof(echoNumber), echoNumber, "Echo number is 1-based.");
            if (startStep < 0) throw new ArgumentOutOfRangeException(nameof(startStep), startStep, "Start step must be >= 0.");
            if (offsetX == 0f || float.IsNaN(offsetX) || float.IsInfinity(offsetX))
                throw new ArgumentOutOfRangeException(nameof(offsetX), offsetX, "Step-off distance must be a non-zero number.");
            if (!(stepsPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(stepsPerSecond), stepsPerSecond, "Step rate must be > 0.");

            EchoNumber = echoNumber;
            StartStep = startStep;
            OffsetX = offsetX;
            WalkSteps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(offsetX) / WalkSpeed * stepsPerSecond - 1e-3f));
        }

        // Which echo is forged: the Nth echo made in the room (1 = oldest), counted again from 1 after C.
        public int EchoNumber { get; }

        // First fixed step of the step-off (the echo starts moving during this step's physics).
        public int StartStep { get; }

        // Tiles, signed (negative = left).
        public float OffsetX { get; }

        // Fixed steps the walk takes; the full offset is reached at the end of step StartStep + WalkSteps - 1.
        public int WalkSteps { get; }

        public static int StepForSeconds(float seconds, float stepsPerSecond) => Mathf.RoundToInt(seconds * stepsPerSecond);

        // Horizontal offset added to the recorded position the echo targets during fixed step `step`
        // (Echo.ReplayStep targets frame step + 1, the position after this step's physics).
        public float OffsetAt(int step)
        {
            if (step < StartStep) return 0f;
            int done = step - StartStep + 1;
            return done >= WalkSteps ? OffsetX : OffsetX * done / WalkSteps;
        }

        public bool IsWalking(int step) => step >= StartStep && step < StartStep + WalkSteps;

        public bool FacingRightWhileWalking => OffsetX > 0f;

        public static bool IsGlitchStep(int step) => step >= 0 && step % GlitchPeriodSteps == GlitchPhaseSteps;
    }
}
