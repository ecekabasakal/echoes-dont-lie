using System;

namespace Echoes.Audio
{
    public enum SfxWave
    {
        Square,
        Noise, // sample-and-hold noise: a new random level every period of the current frequency
    }

    // One sfxr-style sound: a square or noise oscillator with an exponential pitch slide, an optional pitch
    // step, and a linear attack / sustain / release envelope that ends at exactly zero (no click).
    [Serializable]
    public struct SfxParams
    {
        public SfxWave Wave;
        public float StartHz;
        public float EndHz;          // exponential slide from StartHz to EndHz over the whole sound
        public float Duty;           // square only: fraction of the period that is high (0.5 = plain square)
        public float StepTime;       // seconds; 0 = no step. From then on the pitch is multiplied by StepRatio
        public float StepRatio;
        public float Attack;         // seconds
        public float Sustain;        // seconds at full level
        public float Release;        // seconds, linear to zero
        public float Volume;         // peak amplitude (0..1)
        public uint Seed;            // noise only; fixed so every run sounds the same

        public float Duration => Attack + Sustain + Release;
    }

    // Renders SfxParams to mono float PCM. Pure C#, deterministic: the same params give the same samples.
    public static class SfxSynth
    {
        public const int SampleRate = 44100;

        public static int SampleCount(in SfxParams p) => Math.Max(1, (int)Math.Ceiling(p.Duration * SampleRate));

        public static float[] Render(in SfxParams p)
        {
            var samples = new float[SampleCount(p)];
            Render(p, samples);
            return samples;
        }

        public static void Render(in SfxParams p, float[] output)
        {
            int count = Math.Min(output.Length, SampleCount(p));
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

                phase += hz / SampleRate;
                if (phase >= 1.0)
                {
                    phase -= Math.Floor(phase);
                    if (p.Wave == SfxWave.Noise) noiseLevel = NextNoise(ref rng);
                }

                float wave = p.Wave == SfxWave.Noise ? noiseLevel : (phase < duty ? 1f : -1f);
                output[i] = wave * Envelope(p, t) * p.Volume;
            }
            for (int i = count; i < output.Length; i++) output[i] = 0f;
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
