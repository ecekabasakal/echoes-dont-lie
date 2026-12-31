using System;

namespace Echoes.Ending
{
    public enum EndingKind { None, Obey, Disobey }

    // None -> (Obey only) Filling -> EndingText -> Credits -> Summary. Summary waits for PLAY AGAIN / TITLE.
    public enum EndingPhase { None, Filling, EndingText, Credits, Summary }

    // The ending's screens in order and how long each lasts (spec 5.1), pure C#. Tick(dt) once per frame with
    // scaled time (pause is off during the ending). Durations are tunable presentation values.
    public sealed class EndingSequence
    {
        public const string ObeyText = "You stayed. Someone else will use you."; // spec 5.1
        public const string DisobeyText = "You chose.";                          // spec 5.1

        public const float DefaultFillSeconds = 8f;
        public const float DefaultTextSeconds = 5f;
        public const float DefaultCreditsSeconds = 6f;

        public float FillSeconds = DefaultFillSeconds;
        public float TextSeconds = DefaultTextSeconds;
        public float CreditsSeconds = DefaultCreditsSeconds;

        public EndingKind Kind { get; private set; }
        public EndingPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public bool IsStarted => Phase != EndingPhase.None;

        public event Action<EndingPhase> PhaseChanged;

        // 0..1 through the filling phase; 1 once it is over.
        public float FillProgress =>
            Phase == EndingPhase.Filling ? (FillSeconds > 0f ? Math.Min(1f, PhaseTime / FillSeconds) : 1f)
            : Phase > EndingPhase.Filling ? 1f : 0f;

        public string Text => TextFor(Kind);

        public static string TextFor(EndingKind kind) =>
            kind == EndingKind.Obey ? ObeyText : kind == EndingKind.Disobey ? DisobeyText : null;

        // Starts once; later calls are ignored.
        public void Start(EndingKind kind)
        {
            if (IsStarted || kind == EndingKind.None) return;
            Kind = kind;
            Enter(kind == EndingKind.Obey ? EndingPhase.Filling : EndingPhase.EndingText);
        }

        public void Tick(float dt)
        {
            if (!IsStarted || Phase == EndingPhase.Summary || dt <= 0f) return;
            PhaseTime += dt;
            while (Phase != EndingPhase.Summary && PhaseTime >= Duration(Phase))
            {
                float over = PhaseTime - Duration(Phase);
                Enter(Phase + 1);
                PhaseTime = over;
            }
        }

        public float Duration(EndingPhase phase)
        {
            switch (phase)
            {
                case EndingPhase.Filling: return FillSeconds;
                case EndingPhase.EndingText: return TextSeconds;
                case EndingPhase.Credits: return CreditsSeconds;
                default: return float.PositiveInfinity;
            }
        }

        void Enter(EndingPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
