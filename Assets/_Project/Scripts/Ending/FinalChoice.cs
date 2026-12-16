using System;
using UnityEngine;

namespace Echoes.Ending
{
    // What the final room reads from the player once per fixed step (FinalChoice.FixedStep).
    public struct FinalInput
    {
        public bool InputEnabled; // the player's input would move it this step (not paused, not between rooms)
        public float MoveX;       // raw move axis (-1..1)
        public bool JumpHeld;
        public bool JumpPressed;  // a jump press since the previous step
        public Vector2 Position;  // the player's position
    }

    // Room 3-4 "Do Nothing" (spec 5.1), pure C#: the countdown and the obey / disobey decision. One FixedStep per
    // physics step (pausing stops it). The countdown runs from the room start.
    //
    // Arming: until the move and jump inputs have been released once (or ArmGraceSeconds have passed), nothing
    // counts as a move and the player's input stays off (FinalRoom), so a key still held from the previous room
    // (running into 3-2's exit) is not a choice. Holding it past the grace counts: the player then moves.
    //
    // "Moving" (disobey) once armed, any of:
    //   - move input: |MoveX| > MoveInputThreshold while input is enabled (also against a wall);
    //   - jump input: a jump press while input is enabled;
    //   - position: more than PositionEpsilon sideways from where the player stood when the detector armed, or
    //     more than PositionEpsilon above it (falling never counts: it can't happen without moving).
    // Obey: CountdownSteps steps pass without a move. A move in the last step still counts (disobey wins).
    // Cues (seconds left, default 10 and 5) fire only while the countdown runs.
    public sealed class FinalChoice
    {
        public enum State { Countdown, Obeyed, Disobeyed }

        public const float MoveInputThreshold = 0.2f;
        public const float PositionEpsilon = 0.05f;
        public const float ArmGraceSeconds = 0.5f; // tunable
        public static readonly int[] DefaultCues = { 10, 5 };

        readonly int[] cueSeconds;
        readonly int[] cueSteps;
        readonly int graceSteps;

        public FinalChoice(float seconds, float stepsPerSecond, int[] cueSecondsLeft = null)
        {
            if (!(seconds > 0f)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Countdown must be > 0.");
            if (!(stepsPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(stepsPerSecond), stepsPerSecond, "Step rate must be > 0.");
            StepsPerSecond = stepsPerSecond;
            CountdownSteps = Mathf.Max(1, Mathf.CeilToInt(seconds * stepsPerSecond - 1e-3f));
            graceSteps = Mathf.CeilToInt(ArmGraceSeconds * stepsPerSecond - 1e-3f);
            cueSeconds = (int[])(cueSecondsLeft ?? DefaultCues).Clone();
            cueSteps = new int[cueSeconds.Length];
            for (int i = 0; i < cueSeconds.Length; i++)
                cueSteps[i] = CountdownSteps - Mathf.RoundToInt(cueSeconds[i] * stepsPerSecond);
        }

        public State Current { get; private set; } = State.Countdown;
        public float StepsPerSecond { get; }
        public int CountdownSteps { get; }
        public int Step { get; private set; }
        public bool Armed { get; private set; }
        public Vector2 Anchor { get; private set; }

        public float SecondsLeft => Mathf.Max(0, CountdownSteps - Step) / StepsPerSecond;

        // Whole seconds shown by the countdown: 15 at the start, 1 during the last second, 0 at the end.
        public int WholeSecondsLeft => Mathf.Max(0, Mathf.CeilToInt(SecondsLeft - 1e-4f));

        public event Action Obeyed;
        public event Action Disobeyed;
        public event Action<int> Cue; // seconds left

        public void FixedStep(in FinalInput input)
        {
            if (Current != State.Countdown) return;

            if (!Armed)
            {
                if (IsNeutral(input) || Step >= graceSteps)
                {
                    Armed = true;
                    Anchor = input.Position;
                }
            }
            else if (IsMove(Anchor, input))
            {
                Current = State.Disobeyed;
                Disobeyed?.Invoke();
                return;
            }

            Step++;
            for (int i = 0; i < cueSteps.Length; i++)
                if (cueSteps[i] == Step && cueSteps[i] > 0) Cue?.Invoke(cueSeconds[i]);
            if (Step < CountdownSteps) return;
            Current = State.Obeyed;
            Obeyed?.Invoke();
        }

        public static bool IsNeutral(in FinalInput input) =>
            Mathf.Abs(input.MoveX) <= MoveInputThreshold && !input.JumpHeld && !input.JumpPressed;

        public static bool IsMove(Vector2 anchor, in FinalInput input)
        {
            if (input.InputEnabled && (Mathf.Abs(input.MoveX) > MoveInputThreshold || input.JumpPressed)) return true;
            var d = input.Position - anchor;
            return Mathf.Abs(d.x) > PositionEpsilon || d.y > PositionEpsilon;
        }
    }
}
