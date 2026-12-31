namespace Echoes.Narrator
{
    // Holds the switch to the next room until the lines queued when the room was completed (room-completed or
    // the exit's `on exit-<symbol>` lines, one or several) have all been shown and the last one has finished
    // typing, plus BeatSeconds so its last words can be read (decision 2026-12-29: the next room waits until the
    // line has finished). The wait ends at once when there is no line, when the last line is no longer on screen
    // or queued (cleared, replaced, held out), and after MaxSeconds at the latest. Pure C#, no allocations.
    public sealed class LineReadWait
    {
        public const float BeatSeconds = 0.8f;
        public const float MaxSeconds = 8f; // a safety net; a two-line exit reaction takes about 5 s

        NarratorLine line;
        float beatLeft;
        float waited;

        public bool Active => line != null;

        // Right after the room was completed: waits for the last line now queued (null queue = nothing to wait for).
        public void Begin(NarratorQueue queue)
        {
            line = queue?.LastQueued;
            beatLeft = BeatSeconds;
            waited = 0f;
        }

        public void Cancel() => line = null;

        // Once per frame with the narrator's queue (narrator time, like the queue's own Tick). True while the
        // room switch must still wait.
        public bool Waiting(NarratorQueue queue, float dt)
        {
            if (line == null) return false;
            waited += dt;
            if (queue == null || waited >= MaxSeconds || (queue.Current != line && !queue.IsPending(line)))
            {
                line = null;
                return false;
            }
            if (queue.Current != line || queue.IsTyping) return true; // earlier lines first, then the typing
            beatLeft -= dt;
            if (beatLeft > 0f) return true;
            line = null;
            return false;
        }
    }
}
