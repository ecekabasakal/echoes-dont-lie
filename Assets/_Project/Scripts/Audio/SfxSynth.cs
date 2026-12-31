using System;

namespace Echoes.Audio
{
    public enum SfxWave
    {
        Square,
        Noise, // sample-and-hold noise: a new random level every period of the current frequency
        Triangle, // NES-style: 32 steps per period (16 levels down, then up), softer than a square
    }

    // One sfxr-style sound: a square, triangle or noise oscillator with an exponential pitch slide, an optional pitch
    // step, an optional vibrato, and a linear attack / sustain / release envelope that ends at exactly zero
    // (no click).
    [Serializable]
    public struct SfxParams
    {
        public SfxWave Wave;
        public float StartHz;
        public float EndHz;          // exponential slide from StartHz to EndHz over the whole sound
        public float Duty;           // square only: fraction of the period that is high (0.5 = plain square)
        public float StepTime;       // seconds; 0 = no step. From then on the pitch is multiplied by StepRatio
        public float StepRatio;
        public float VibratoHz;      // 0 = no vibrato
        public float VibratoDepth;   // pitch swing as a fraction of the pitch (0.03 = +-3 %)
        public float Attack;         // seconds
        public float Sustain;        // seconds at full level
        public float Release;        // seconds, linear to zero
        public float Volume;         // peak amplitude (0..1)
        public uint Seed;            // noise only; fixed so every run sounds the same

        public float Duration => Attack + Sustain + Release;
    }

    // One sound inside a cue, starting Start seconds after the cue starts.
    [Serializable]
    public struct SfxNote
    {
        public float Start;
        public SfxParams Sound;

        public SfxNote(float start, SfxParams sound)
        {
            Start = start;
            Sound = sound;
        }

        public float End => Start + Sound.Duration;
    }

    // Renders SfxParams (or a cue of several notes, mixed by adding) to mono float PCM. Pure C#,
    // deterministic: the same params give the same samples.
    public static class SfxSynth
    {
        public const int SampleRate = 44100;

        public static int SampleCount(in SfxParams p) => SampleCount(p.Duration);

        public static int SampleCount(float seconds) => Math.Max(1, (int)Math.Ceiling(seconds * SampleRate));

        public static float Duration(SfxNote[] notes)
        {
            float end = 0f;
            for (int i = 0; i < notes.Length; i++) end = Math.Max(end, notes[i].End);
            return end;
        }

        public static float[] Render(in SfxParams p)
        {
            var samples = new float[SampleCount(p)];
            Render(p, samples);
            return samples;
        }

        public static void Render(in SfxParams p, float[] output)
        {
            Array.Clear(output, 0, output.Length);
            Add(p, output, 0);
        }

        // Mixes every note into one buffer (the notes' sum; the cue's levels are set so it never clips).
        public static float[] Render(SfxNote[] notes)
        {
            var samples = new float[SampleCount(Duration(notes))];
            for (int i = 0; i < notes.Length; i++)
                Add(notes[i].Sound, samples, (int)Math.Round(notes[i].Start * SampleRate));
            return samples;
        }

        static void Add(in SfxParams p, float[] output, int offset)
        {
            int count = Math.Min(output.Length - offset, SampleCount(p));
            float duration = p.Duration;
            float duty = p.Duty > 0f && p.Duty < 1f ? p.Duty : 0.5f;
            float slide = p.StartHz > 0f && p.EndHz > 0f ? p.EndHz / p.StartHz : 1f;
            uint rng = p.Seed != 0 ? p.Seed : 0x9E3779B9u;
            float noiseLevel = NextNoise(ref rng);
            double phase = 0.0;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float hz = p.StartHz * (float)Math.Pow(slide, duration > 0f ? t / duration : 0f);
                if (p.StepTime > 0f && t >= p.StepTime && p.StepRatio > 0f) hz *= p.StepRatio;
                if (p.VibratoHz > 0f && p.VibratoDepth > 0f)
                    hz *= 1f + p.VibratoDepth * (float)Math.Sin(2.0 * Math.PI * p.VibratoHz * t);

                phase += hz / SampleRate;
                if (phase >= 1.0)
                {
                    phase -= Math.Floor(phase);
                    if (p.Wave == SfxWave.Noise) noiseLevel = NextNoise(ref rng);
                }

                float wave = p.Wave == SfxWave.Noise ? noiseLevel
                    : p.Wave == SfxWave.Triangle ? Triangle(phase)
                    : (phase < duty ? 1f : -1f);
                output[offset + i] += wave * Envelope(p, t) * p.Volume;
            }
        }

        public static float Envelope(in SfxParams p, float t)
        {
            if (t < 0f) return 0f;
            if (t < p.Attack) return t / p.Attack;
            t -= p.Attack;
            if (t < p.Sustain) return 1f;
            t -= p.Sustain;
            if (t >= p.Release) return 0f;
            return 1f - t / p.Release;
        }

        public static float Peak(float[] samples)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
            return peak;
        }

        // NES triangle sequence 15, 14 .. 0, 0, 1 .. 15 -> [-1, 1]
        static float Triangle(double phase)
        {
            int step = (int)(phase * 32.0) & 31;
            int level = step < 16 ? 15 - step : step - 16;
            return level * (2f / 15f) - 1f;
        }

        // xorshift32 -> [-1, 1]
        static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) * (2f / 0xFFFFFF) - 1f;
        }
    }
}
