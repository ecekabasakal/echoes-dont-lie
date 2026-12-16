namespace Echoes.Audio
{
    // The game's four sounds (DECISIONS Q16: jump, echo created, death, narrator blip), generated in code.
    // Dry 1-bit style: plain square / noise, short envelopes. Peaks are levelled for WebGL laptop speakers
    // (release fix 2026-12-16: at 0.07-0.2 the echo chime was buried under the death crunch and the blips):
    // the echo chime is the loudest, jump and death sit just below it, the blips (about 12 a second) lower.
    // Two overlapping sounds stay below full scale. Every sound is shorter than MaxSeconds.
    public static class SfxLibrary
    {
        public const float MaxSeconds = 0.4f;
        public const float MaxPeak = 0.5f;

        // Short upward chirp.
        public static readonly SfxParams Jump = new SfxParams
        {
            Wave = SfxWave.Square, StartHz = 300f, EndHz = 600f, Duty = 0.5f,
            Attack = 0.004f, Sustain = 0.03f, Release = 0.07f, Volume = 0.35f,
        };

        // Two-note "recorded" chime: a thin square that steps up a fifth.
        public static readonly SfxParams EchoCreated = new SfxParams
        {
            Wave = SfxWave.Square, StartHz = 440f, EndHz = 440f, Duty = 0.25f,
            StepTime = 0.07f, StepRatio = 1.5f,
            Attack = 0.004f, Sustain = 0.1f, Release = 0.12f, Volume = 0.45f,
        };

        // Falling noise crunch (player or echo).
        public static readonly SfxParams Death = new SfxParams
        {
            Wave = SfxWave.Noise, StartHz = 2400f, EndHz = 300f,
            Attack = 0.002f, Sustain = 0.04f, Release = 0.24f, Volume = 0.35f, Seed = 0x5EED1u,
        };

        // Narrator tick. Played as BlipVariants pitches in a fixed order (see BlipCadence).
        public static readonly SfxParams Blip = new SfxParams
        {
            Wave = SfxWave.Square, StartHz = 760f, EndHz = 760f, Duty = 0.5f,
            Attack = 0.002f, Sustain = 0.012f, Release = 0.018f, Volume = 0.25f,
        };

        // Pitch ratios of the blip variants: unison, +2, -1, +3 semitones.
        public static readonly float[] BlipRatios = { 1f, 1.1225f, 0.9439f, 1.1892f };

        public static SfxParams BlipVariant(int index)
        {
            var p = Blip;
            float ratio = BlipRatios[index];
            p.StartHz *= ratio;
            p.EndHz *= ratio;
            return p;
        }
    }
}
