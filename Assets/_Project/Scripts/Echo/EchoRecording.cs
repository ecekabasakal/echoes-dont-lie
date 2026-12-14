using System;

namespace Echoes.Recording
{
    // Fixed-capacity frame buffer for one loop. Never grows; reused through RecordingPool.
    //
    // Frame k is the player's state at the start of fixed step k, i.e. after k physics steps of the loop.
    // Frame 0 is the state right after the room reset.
    public sealed class EchoRecording
    {
        readonly EchoFrame[] frames;

        public EchoRecording(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be at least 1.");
            frames = new EchoFrame[capacity];
        }

        public int Count { get; private set; }
        public int Capacity => frames.Length;
        public bool IsFull => Count == frames.Length;

        // Loop number (1-based) this recording was made in; 0 while it is not an echo yet.
        public int RecordedInLoop { get; set; }

        public EchoFrame this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index), index, $"Recording has {Count} frames.");
                return frames[index];
            }
        }

        // Returns false (and drops the frame) when full: the buffer never grows.
        public bool TryAdd(in EchoFrame frame)
        {
            if (Count == frames.Length) return false;
            frames[Count++] = frame;
            return true;
        }

        public void Clear()
        {
            Count = 0;
            RecordedInLoop = 0;
        }

        // Frame an echo moves to during fixed step `step` of a later loop. The move is applied by the
        // physics step that follows, so the echo targets frame step + 1: after that physics step it is
        // exactly where the player was after the same step when recording. Past the end it stays on the
        // last frame (frozen until the loop ends).
        public static int ReplayIndex(int step, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "Recording is empty.");
            if (step < 0) throw new ArgumentOutOfRangeException(nameof(step), step, "Step must be >= 0.");
            int next = step + 1;
            return next < count ? next : count - 1;
        }
    }
}
