using System;
using System.Collections.Generic;

namespace Echoes.Narrator
{
    // Pure C# line queue + typewriter (Section 4.5). Tick(dt) once per frame with scaled time, so the narrator
    // pauses with the game. One line at a time: it types at CharsPerSecond, stays HoldSeconds after the last
    // character, then the next queued line starts. No allocations while ticking (the queue only grows when
    // more than its initial capacity is pending).
    public sealed class NarratorQueue
    {
        public const float DefaultCharsPerSecond = 45f; // tunable 30-60 (spec 4.5)
        public const float MinCharsPerSecond = 30f;
        public const float MaxCharsPerSecond = 60f;
        public const float DefaultHoldSeconds = 2f;

        readonly Queue<NarratorLine> pending = new Queue<NarratorLine>(16);
        NarratorLine lastPending;
        float charsPerSecond = DefaultCharsPerSecond;
        float typed;
        float holdLeft;

        public NarratorLine Current { get; private set; }
        public int VisibleChars { get; private set; }
        public int PendingCount => pending.Count;
        public bool IsIdle => Current == null && pending.Count == 0;
        public bool IsTyping => Current != null && VisibleChars < Current.Text.Length;

        public float HoldSeconds { get; set; } = DefaultHoldSeconds;

        // The line that will be on screen last if nothing else is queued: the last pending one, else Current.
        public NarratorLine LastQueued => pending.Count > 0 ? lastPending : Current;

        // True if `line` is queued and not shown yet. No allocations (struct enumerator).
        public bool IsPending(NarratorLine line)
        {
            if (line == null) return false;
            foreach (var l in pending)
                if (l == line) return true;
            return false;
        }

        public float CharsPerSecond
        {
            get => charsPerSecond;
            set => charsPerSecond = Math.Max(MinCharsPerSecond, Math.Min(MaxCharsPerSecond, value));
        }

        public event Action<NarratorLine> LineStarted;

        public void Enqueue(NarratorLine line)
        {
            if (line == null) return;
            pending.Enqueue(line);
            lastPending = line;
        }

        // Drops everything queued and shows `line` now (e.g. the room-completed line).
        public void Interrupt(NarratorLine line)
        {
            pending.Clear();
            if (line != null) Start(line);
            else Current = null;
        }

        // Drops the queued lines; the line on screen finishes normally.
        public void ClearPending() => pending.Clear();

        // The skip key (decision 2026-12-30, Q42): the line on screen goes away at once, typing or holding, and the
        // next queued line starts. False if no line was on screen.
        public bool Skip()
        {
            if (Current == null) return false;
            Current = null;
            VisibleChars = 0;
            if (pending.Count > 0) Start(pending.Dequeue());
            return true;
        }

        public void ClearAll()
        {
            pending.Clear();
            Current = null;
            VisibleChars = 0;
        }

        public void Tick(float dt)
        {
            if (dt < 0f) dt = 0f;
            if (Current == null)
            {
                if (pending.Count == 0) return;
                Start(pending.Dequeue());
            }

            int length = Current.Text.Length;
            if (VisibleChars < length)
            {
                typed += dt * charsPerSecond;
                VisibleChars = typed >= length ? length : (int)typed;
                if (VisibleChars == length) holdLeft = HoldSeconds;
                return;
            }

            holdLeft -= dt;
            if (holdLeft > 0f) return;
            Current = null;
            VisibleChars = 0;
            if (pending.Count > 0) Start(pending.Dequeue());
        }

        void Start(NarratorLine line)
        {
            Current = line;
            typed = 0f;
            VisibleChars = 0;
            holdLeft = HoldSeconds;
            LineStarted?.Invoke(line);
        }
    }
}
