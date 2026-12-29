namespace Echoes.Audio
{
    // Every sound in the game (instructor feedback 2026-12-26: a sound for every event). All are generated in
    // code by SfxSynth; no third-party audio (DECISIONS Q16).
    public enum SfxSound
    {
        Jump,
        Land,
        Fall,          // "whoops": left the ground without jumping and dropped a tile
        Death,         // sad "wah-wah": the player dies (hazard, CLOSE GAME)
        LoopEnd,       // timer ran out or R, no echo made (limit reached / loop too short)
        LoopEndEcho,   // timer ran out or R and the attempt became an echo: rewind + chime in one clip
        EchoCreated,   // the chime alone (a death ended the loop: the wah-wah replaces the rewind)
        EchoDied,
        EchoGlitch,    // an echo vanished in a closed door
        PlateOn,
        PlateOff,
        DoorOpen,
        DoorClose,
        RoomComplete,
        LineCue,       // a narrator line starts
        Blip,          // narrator typewriter tick (variants: SfxLibrary.BlipRatios)
        LieCaught,
        FakeCrash,     // 3-1's crash dialog appears
        FakeExit,      // the player or an echo vanishes into 2-3's fake EXIT
        EndingObey,
        EndingDisobey,
        UiMove,
        UiConfirm,
    }

    // One sound's clip recipe and how the player treats it.
    public sealed class SfxCue
    {
        public SfxNote[] Notes;
        public float MaxSeconds = SfxLibrary.ShortSeconds; // length budget (tests)
        public float MinInterval = 0.05f;                  // repeat guard: the same sound again sooner is skipped
        public int Priority = 1;                           // who may take a voice when all are busy (higher wins)

        public float Duration => SfxSynth.Duration(Notes);
    }

    // The sound recipes. Dry 1-bit style: plain square / noise, short envelopes.
    //
    // Mix (peak amplitude of each clip; the AudioSources play at volume 1, echo sounds at EchoVolume):
    //   0.40-0.45  rare and important: echo chime (loudest, release fix 2026-12-16), death, lie caught,
    //              room complete, fake crash, endings
    //   0.30-0.37  medium: jump, whoops, loop end, fake exit, door open / close, menu confirm
    //   0.16-0.28  frequent or small: echo death and glitch (below the player's death), plates, land, narrator
    //              line cue and blips, menu move
    // No clip peaks above MaxPeak, so two overlapping sounds stay below full scale, and at most
    // GameSfx.VoiceCount play at once.
    public static class SfxLibrary
    {
        public const float ShortSeconds = 0.4f; // most sounds are shorter than this
        public const float MaxPeak = 0.5f;
        public const float EchoVolume = 0.6f;   // an echo's plate press or fake-exit vanish, relative to the player's

        // ---- the original four (DECISIONS Q16) ----

        // Short upward chirp.
        public static readonly SfxParams Jump = Sq(300f, 600f, 0.5f, 0.004f, 0.03f, 0.07f, 0.35f);

        // Two-note "recorded" chime: a thin square that steps up a fifth.
        public static readonly SfxParams EchoCreated = new SfxParams
        {
            Wave = SfxWave.Square, StartHz = 440f, EndHz = 440f, Duty = 0.25f,
            StepTime = 0.07f, StepRatio = 1.5f,
            Attack = 0.004f, Sustain = 0.1f, Release = 0.12f, Volume = 0.45f,
        };

        // Falling noise crunch. Now the echo's death (quieter than the player's wah-wah).
        public static readonly SfxParams EchoDeath = new SfxParams
        {
            Wave = SfxWave.Noise, StartHz = 2400f, EndHz = 300f,
            Attack = 0.002f, Sustain = 0.04f, Release = 0.24f, Volume = 0.28f, Seed = 0x5EED1u,
        };

        // Narrator tick, one per typed word (see BlipCadence): a low, soft triangle "tok" with a gentle
        // envelope, the quietest small sound. Played as BlipVariant pitches in a fixed order.
        // Ece 2026-12-27: softer, lower, quieter than the old 760 Hz square.
        public static readonly SfxParams Blip = new SfxParams
        {
            Wave = SfxWave.Triangle, StartHz = 300f, EndHz = 300f,
            Attack = 0.006f, Sustain = 0.02f, Release = 0.035f, Volume = 0.12f,
        };

        // Pitch ratios of the blip variants: unison, +1, -1 semitone.
        public static readonly float[] BlipRatios = { 1f, 1.0595f, 0.9439f };

        public static SfxParams BlipVariant(int index)
        {
            var p = Blip;
            float ratio = BlipRatios[index];
            p.StartHz *= ratio;
            p.EndHz *= ratio;
            return p;
        }

        // Fast falling warble, like a tape rewinding.
        public static readonly SfxParams Rewind = Vib(Sq(1100f, 280f, 0.25f, 0.003f, 0.04f, 0.09f, 0.3f), 30f, 0.05f);
        public const float RewindChimeDelay = 0.13f; // the chime starts as the rewind has faded

        // ---- the cues, indexed by SfxSound ----

        public static readonly SfxCue[] Cues = Build();

        public static SfxCue For(SfxSound sound) => Cues[(int)sound];

        static SfxCue[] Build()
        {
            var c = new SfxCue[(int)SfxSound.UiConfirm + 1];

            c[(int)SfxSound.Jump] = Cue(4, 0.05f, N(0f, Jump));

            // Soft low thud.
            c[(int)SfxSound.Land] = Cue(2, 0.1f, N(0f, Noise(900f, 250f, 0.002f, 0.015f, 0.06f, 0.2f, 0x1A4Du)));

            // "Whoo-ps": a quick rise, then a wobbly fall.
            c[(int)SfxSound.Fall] = Cue(5, 0.2f,
                N(0f, Sq(520f, 800f, 0.5f, 0.004f, 0.05f, 0.02f, 0.3f)),
                N(0.07f, Vib(Sq(820f, 240f, 0.25f, 0.004f, 0.08f, 0.14f, 0.3f), 12f, 0.03f)));

            // Sad trombone "wah-wah-waaah": three falling semitones, the last one long and wobbling down.
            var death = Cue(9, 0.2f,
                N(0f, Sq(247f, 240f, 0.35f, 0.01f, 0.07f, 0.05f, 0.4f)),
                N(0.15f, Sq(233f, 226f, 0.35f, 0.01f, 0.07f, 0.05f, 0.4f)),
                N(0.3f, Vib(Sq(220f, 196f, 0.35f, 0.01f, 0.2f, 0.16f, 0.4f), 6f, 0.025f)));
            death.MaxSeconds = 0.7f;
            c[(int)SfxSound.Death] = death;

            c[(int)SfxSound.LoopEnd] = Cue(6, 0.1f, N(0f, Rewind));
            c[(int)SfxSound.LoopEndEcho] = Cue(7, 0.1f, N(0f, Rewind), N(RewindChimeDelay, EchoCreated));
            c[(int)SfxSound.EchoCreated] = Cue(7, 0.05f, N(0f, EchoCreated));
            c[(int)SfxSound.EchoDied] = Cue(5, 0.08f, N(0f, EchoDeath));

            // Stutter: six tiny blips at jumping pitches over a hiss.
            c[(int)SfxSound.EchoGlitch] = Cue(5, 0.08f,
                N(0f, Noise(4000f, 1000f, 0.001f, 0.05f, 0.1f, 0.1f, 0x6117u)),
                N(0f, Sq(1500f, 1500f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)),
                N(0.025f, Sq(300f, 300f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)),
                N(0.05f, Sq(1100f, 1100f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)),
                N(0.075f, Sq(200f, 200f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)),
                N(0.1f, Sq(1700f, 1700f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)),
                N(0.125f, Sq(400f, 400f, 0.125f, 0.001f, 0.015f, 0.006f, 0.18f)));

            // Two clicks: on goes up, off goes down and is softer.
            c[(int)SfxSound.PlateOn] = Cue(2, 0.08f, N(0f, Sq(700f, 1000f, 0.5f, 0.001f, 0.02f, 0.02f, 0.22f)));
            c[(int)SfxSound.PlateOff] = Cue(2, 0.08f, N(0f, Sq(520f, 360f, 0.5f, 0.001f, 0.02f, 0.025f, 0.18f)));

            // Door: a rising buzz with a hiss when it opens, a falling buzz with a thud when it closes.
            c[(int)SfxSound.DoorOpen] = Cue(3, 0.15f,
                N(0f, Sq(110f, 220f, 0.125f, 0.01f, 0.08f, 0.08f, 0.14f)),
                N(0f, Noise(300f, 1200f, 0.01f, 0.08f, 0.08f, 0.16f, 0xD0042u)));
            c[(int)SfxSound.DoorClose] = Cue(3, 0.15f,
                N(0f, Sq(220f, 90f, 0.125f, 0.005f, 0.05f, 0.08f, 0.16f)),
                N(0f, Noise(1200f, 200f, 0.002f, 0.02f, 0.08f, 0.16f, 0xD0043u)));

            // Rising C major arpeggio, the top note held.
            var complete = Cue(8, 0.3f,
                N(0f, Sq(523f, 523f, 0.25f, 0.004f, 0.05f, 0.035f, 0.38f)),
                N(0.09f, Sq(659f, 659f, 0.25f, 0.004f, 0.05f, 0.035f, 0.38f)),
                N(0.18f, Sq(784f, 784f, 0.25f, 0.004f, 0.05f, 0.035f, 0.38f)),
                N(0.27f, Sq(1047f, 1047f, 0.25f, 0.004f, 0.1f, 0.18f, 0.38f)));
            complete.MaxSeconds = 0.6f;
            c[(int)SfxSound.RoomComplete] = complete;

            // Soft, thin "du-dip" before the line types (the blips wait LineCueQuietSeconds after it).
            c[(int)SfxSound.LineCue] = Cue(3, 0.1f,
                N(0f, Sq(392f, 392f, 0.125f, 0.002f, 0.025f, 0.02f, 0.16f)),
                N(0.05f, Sq(523f, 523f, 0.125f, 0.002f, 0.025f, 0.02f, 0.16f)));

            c[(int)SfxSound.Blip] = Cue(1, 0.05f, N(0f, Blip));

            // "A-HA!": a short note, then a higher held one with a sparkle on top.
            c[(int)SfxSound.LieCaught] = Cue(8, 0.3f,
                N(0f, Sq(587f, 587f, 0.5f, 0.003f, 0.04f, 0.03f, 0.36f)),
                N(0.09f, Vib(Sq(880f, 880f, 0.5f, 0.003f, 0.12f, 0.14f, 0.36f), 8f, 0.02f)),
                N(0.09f, Sq(1760f, 1760f, 0.125f, 0.002f, 0.03f, 0.03f, 0.1f)));

            // Harsh error: a low buzz that drops, three bursts of static and an error beep.
            var crash = Cue(8, 0.3f,
                N(0f, Step(Sq(98f, 98f, 0.125f, 0.002f, 0.3f, 0.12f, 0.2f), 0.2f, 0.75f)),
                N(0f, Noise(6000f, 3000f, 0.001f, 0.05f, 0.02f, 0.15f, 0xC4A5u)),
                N(0.15f, Noise(5000f, 2500f, 0.001f, 0.05f, 0.02f, 0.15f, 0xC4A6u)),
                N(0.3f, Noise(4000f, 2000f, 0.001f, 0.05f, 0.02f, 0.15f, 0xC4A7u)),
                N(0f, Sq(880f, 880f, 0.5f, 0.002f, 0.08f, 0.03f, 0.12f)));
            crash.MaxSeconds = 0.45f;
            c[(int)SfxSound.FakeCrash] = crash;

            // Vanish: a wobbling upward sweep with a rising hiss.
            c[(int)SfxSound.FakeExit] = Cue(6, 0.1f,
                N(0f, Vib(Sq(300f, 1800f, 0.5f, 0.003f, 0.06f, 0.16f, 0.25f), 25f, 0.04f)),
                N(0f, Noise(2000f, 8000f, 0.05f, 0.03f, 0.12f, 0.12f, 0xFA4Eu)));

            // Ending levels (Ece, Q40, 2026-12-29): both peak at about 0.44 with their drone / hiss, louder than a jump.
            // Obey: slow falling A minor notes, each softer, over a low drone that fades out (spec 7.6 drone).
            var obey = Cue(10, 1f,
                N(0f, Sq(110f, 110f, 0.5f, 0.3f, 1.6f, 1.4f, 0.1f)),
                N(0f, Sq(440f, 440f, 0.25f, 0.02f, 0.3f, 0.25f, 0.34f)),
                N(0.6f, Sq(349f, 349f, 0.25f, 0.02f, 0.3f, 0.25f, 0.30f)),
                N(1.2f, Sq(294f, 294f, 0.25f, 0.02f, 0.3f, 0.25f, 0.27f)),
                N(1.8f, Vib(Sq(220f, 220f, 0.25f, 0.02f, 0.5f, 1f, 0.24f), 5f, 0.02f)));
            obey.MaxSeconds = 3.5f;
            c[(int)SfxSound.EndingObey] = obey;

            // Disobey: a quick rising D major run into a long high note that keeps climbing, over a swelling
            // hiss (the wall opening) and a drone.
            var disobey = Cue(10, 1f,
                N(0f, Sq(147f, 147f, 0.5f, 0.2f, 0.8f, 0.6f, 0.08f)),
                N(0f, Sq(294f, 294f, 0.25f, 0.004f, 0.07f, 0.05f, 0.28f)),
                N(0.13f, Sq(370f, 370f, 0.25f, 0.004f, 0.07f, 0.05f, 0.28f)),
                N(0.26f, Sq(440f, 440f, 0.25f, 0.004f, 0.07f, 0.05f, 0.28f)),
                N(0.39f, Sq(587f, 587f, 0.25f, 0.004f, 0.07f, 0.05f, 0.28f)),
                N(0.52f, Vib(Sq(880f, 988f, 0.25f, 0.01f, 0.35f, 0.6f, 0.28f), 6f, 0.015f)),
                N(0.1f, Noise(400f, 4000f, 0.5f, 0.1f, 0.4f, 0.08f, 0x0FE4u)));
            disobey.MaxSeconds = 1.7f;
            c[(int)SfxSound.EndingDisobey] = disobey;

            c[(int)SfxSound.UiMove] = Cue(2, 0.03f, N(0f, Sq(1046f, 1046f, 0.5f, 0.001f, 0.012f, 0.012f, 0.16f)));
            c[(int)SfxSound.UiConfirm] = Cue(6, 0.05f, N(0f, Step(Sq(660f, 660f, 0.5f, 0.002f, 0.06f, 0.05f, 0.28f), 0.04f, 1.5f)));
            return c;
        }

        static SfxCue Cue(int priority, float minInterval, params SfxNote[] notes) =>
            new SfxCue { Notes = notes, Priority = priority, MinInterval = minInterval };

        static SfxNote N(float start, SfxParams sound) => new SfxNote(start, sound);

        static SfxParams Sq(float startHz, float endHz, float duty, float attack, float sustain, float release, float volume) =>
            new SfxParams
            {
                Wave = SfxWave.Square, StartHz = startHz, EndHz = endHz, Duty = duty,
                Attack = attack, Sustain = sustain, Release = release, Volume = volume,
            };

        static SfxParams Noise(float startHz, float endHz, float attack, float sustain, float release, float volume, uint seed) =>
            new SfxParams
            {
                Wave = SfxWave.Noise, StartHz = startHz, EndHz = endHz,
                Attack = attack, Sustain = sustain, Release = release, Volume = volume, Seed = seed,
            };

        static SfxParams Vib(SfxParams p, float hz, float depth)
        {
            p.VibratoHz = hz;
            p.VibratoDepth = depth;
            return p;
        }

        static SfxParams Step(SfxParams p, float time, float ratio)
        {
            p.StepTime = time;
            p.StepRatio = ratio;
            return p;
        }
    }
}
