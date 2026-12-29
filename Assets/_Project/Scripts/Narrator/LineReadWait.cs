namespace Echoes.Narrator
{
    // Holds the switch to the next room until the room-completed line on screen has finished typing, plus
    // BeatSeconds so its last words can be read (decision 2026-12-29). The wait ends at once when there is no
    // line, when the line leaves the screen (cleared, replaced, held out), and after MaxSeconds at the latest.
    // Pure C#, no allocations.
    public sealed class LineReadWait
    {
        public const float BeatSeconds = 0.8f;
        public const float MaxSeconds = 8f; // a safety net; the longest line types in about 2 s

        NarratorLine line;
        float beatLeft;
        float waited;

        public bool Active => line != null;

        // current: the line on screen right after the room was completed (null = nothing to wait for).
        public void Begin(NarratorLine current)
        {
            line = current;
            beatLeft = BeatSeconds;
            waited = 0f;
        }

        public void Cancel() => line = null;

        // Once per frame with the narrator's queue (scaled time, like the queue's own Tick). True while the
        // room switch must still wait.
        public bool Waiting(NarratorQueue queue, float dt)
        {
            if (line == null) return false;
            waited += dt;
            if (queue == null || queue.Current != line || waited >= MaxSeconds)
            {
                line = null;
                return false;
            }
            if (queue.IsTyping) return true;
            beatLeft -= dt;
            if (beatLeft > 0f) return true;
            line = null;
            return false;
        }
    }
}
