namespace Echoes.Audio
{
    // When the narrator typewriter should tick (pure C#, no allocations). Call Update once per frame with
    // the line on screen and how many of its characters are visible. A blip plays every 2-3 newly typed
    // non-whitespace characters (alternating), only on a frame that typed one, at most one per frame and
    // never closer than MinInterval seconds apart, so 45-60 chars/s gives a light ~12/s patter instead of a
    // machine gun. The first character of each line ticks straight away, unless Quiet holds the ticks back
    // (GameSfx does while the narrator's line cue plays). Variants follow a fixed pitch pattern.
    public sealed class BlipCadence
    {
        public const float MinInterval = 0.08f;
        static readonly int[] Spacing = { 2, 3 };
        public static readonly int[] PitchPattern = { 0, 1, 2, 0, 3, 2 };

        string text;
        int seen;
        int pending;
        int spacingIndex;
        int pitchIndex;
        float sinceBlip = MinInterval;

        // Returns true when a blip should play now; variant = index into SfxLibrary.BlipRatios.
        public bool Update(string lineText, int visibleChars, float dt, out int variant)
        {
            variant = 0;
            if (dt > 0f) sinceBlip += dt;

            if (lineText == null)
            {
                text = null;
                return false;
            }
            if (!ReferenceEquals(lineText, text) || visibleChars < seen)
            {
                text = lineText;
                seen = 0;
                spacingIndex = 0;
                pending = Spacing[0] - 1; // the line's first character ticks
            }

            int visible = visibleChars < lineText.Length ? visibleChars : lineText.Length;
            bool typedLetter = false;
            for (; seen < visible; seen++)
            {
                if (char.IsWhiteSpace(lineText[seen])) continue;
                pending++;
                typedLetter = true;
            }

            // Only on a frame that revealed a letter, so a tick never lands on a space.
            if (!typedLetter || pending < Spacing[spacingIndex] || sinceBlip < MinInterval) return false;

            pending = 0;
            sinceBlip = 0f;
            spacingIndex = (spacingIndex + 1) % Spacing.Length;
            variant = PitchPattern[pitchIndex];
            pitchIndex = (pitchIndex + 1) % PitchPattern.Length;
            return true;
        }

        // No tick for the next `seconds` (e.g. while the line cue plays); letters typed meanwhile still count
        // towards the next tick.
        public void Quiet(float seconds)
        {
            float wait = MinInterval - seconds;
            if (wait < sinceBlip) sinceBlip = wait;
        }

        public void Reset()
        {
            text = null;
            seen = 0;
            pending = 0;
            spacingIndex = 0;
            pitchIndex = 0;
            sinceBlip = MinInterval;
        }
    }
}
