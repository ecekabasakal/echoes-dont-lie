namespace Echoes.Audio
{
    // When the narrator typewriter should tick (pure C#, no allocations). Call Update once per frame with
    // the line on screen and how many of its characters are visible. One blip per word: on the frame that
    // types a word's first letter (a non-whitespace character at the line start or after whitespace), at most
    // one per frame and never closer than MinInterval seconds apart; a word that starts inside that window
    // simply gets no blip. At 45 chars/s that is a calm ~5-6 ticks/s. Quiet holds the ticks back (GameSfx
    // does while the narrator's line cue plays). Variants follow a fixed pitch pattern.
    // Ece 2026-12-27: one blip per word instead of every 2-3 letters.
    public sealed class BlipCadence
    {
        public const float MinInterval = 0.15f;
        public static readonly int[] PitchPattern = { 0, 1, 0, 2 };

        string text;
        int seen;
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
            }

            int visible = visibleChars < lineText.Length ? visibleChars : lineText.Length;
            bool typedWordStart = false;
            for (; seen < visible; seen++)
                if (IsWordStart(lineText, seen)) typedWordStart = true;

            if (!typedWordStart || sinceBlip < MinInterval) return false;

            sinceBlip = 0f;
            variant = PitchPattern[pitchIndex];
            pitchIndex = (pitchIndex + 1) % PitchPattern.Length;
            return true;
        }

        public static bool IsWordStart(string text, int index) =>
            !char.IsWhiteSpace(text[index]) && (index == 0 || char.IsWhiteSpace(text[index - 1]));

        // No tick for the next `seconds` (e.g. while the line cue plays); words that start meanwhile get none.
        public void Quiet(float seconds)
        {
            float wait = MinInterval - seconds;
            if (wait < sinceBlip) sinceBlip = wait;
        }

        public void Reset()
        {
            text = null;
            seen = 0;
            pitchIndex = 0;
            sinceBlip = MinInterval;
        }
    }
}
