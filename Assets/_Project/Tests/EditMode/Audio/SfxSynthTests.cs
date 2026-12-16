using System;
using System.Collections.Generic;
using Echoes.Audio;
using NUnit.Framework;

namespace Echoes.Tests.Audio
{
    public class SfxSynthTests
    {
        static IEnumerable<TestCaseData> AllSounds()
        {
            yield return new TestCaseData(SfxLibrary.Jump).SetName("Jump");
            yield return new TestCaseData(SfxLibrary.EchoCreated).SetName("EchoCreated");
            yield return new TestCaseData(SfxLibrary.Death).SetName("Death");
            for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++)
                yield return new TestCaseData(SfxLibrary.BlipVariant(i)).SetName("Blip" + i);
        }

        [TestCaseSource(nameof(AllSounds))]
        public void Render_IsDeterministic(SfxParams p)
        {
            CollectionAssert.AreEqual(SfxSynth.Render(p), SfxSynth.Render(p));
        }

        [TestCaseSource(nameof(AllSounds))]
        public void Render_IsShortMono44kAndMatchesDuration(SfxParams p)
        {
            Assert.That(SfxSynth.SampleRate, Is.EqualTo(44100));
            Assert.That(p.Duration, Is.GreaterThan(0f).And.LessThan(SfxLibrary.MaxSeconds));
            var samples = SfxSynth.Render(p);
            Assert.That(samples.Length, Is.EqualTo((int)Math.Ceiling(p.Duration * SfxSynth.SampleRate)));
        }

        [TestCaseSource(nameof(AllSounds))]
        public void Render_HasNoNaNNoClippingAndIsAudible(SfxParams p)
        {
            var samples = SfxSynth.Render(p);
            float peak = 0f;
            foreach (float s in samples)
            {
                Assert.That(float.IsNaN(s) || float.IsInfinity(s), Is.False);
                peak = Math.Max(peak, Math.Abs(s));
            }
            Assert.That(peak, Is.LessThanOrEqualTo(SfxLibrary.MaxPeak));
            Assert.That(peak, Is.GreaterThan(0.02f), "should not be silent");
        }

        [TestCaseSource(nameof(AllSounds))]
        public void Render_StartsAndEndsNearZero(SfxParams p)
        {
            var samples = SfxSynth.Render(p);
            Assert.That(Math.Abs(samples[0]), Is.LessThan(0.01f));
            Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f));
        }

        [Test]
        public void Library_TwoOverlappingSoundsStayBelowFullScale()
        {
            float loudest = Math.Max(SfxLibrary.Jump.Volume, Math.Max(SfxLibrary.EchoCreated.Volume, SfxLibrary.Death.Volume));
            Assert.That(2f * loudest, Is.LessThan(1f));
        }

        // Release fix: every sound loud enough for laptop speakers in WebGL; the echo chime is not quieter
        // than the death crunch it usually follows by one step.
        [Test]
        public void Library_PeaksAreLevelled_EchoChimeIsTheLoudest()
        {
            foreach (var p in new[] { SfxLibrary.Jump, SfxLibrary.EchoCreated, SfxLibrary.Death, SfxLibrary.Blip })
                Assert.That(p.Volume, Is.InRange(0.2f, SfxLibrary.MaxPeak));
            Assert.That(SfxLibrary.EchoCreated.Volume, Is.GreaterThanOrEqualTo(SfxLibrary.Death.Volume));
            Assert.That(SfxLibrary.EchoCreated.Volume, Is.GreaterThanOrEqualTo(SfxLibrary.Jump.Volume));
            Assert.That(SfxLibrary.EchoCreated.Volume, Is.GreaterThan(SfxLibrary.Blip.Volume));
        }

        [Test]
        public void Noise_DifferentSeedGivesDifferentSamples()
        {
            var a = SfxLibrary.Death;
            var b = a;
            b.Seed = a.Seed + 1;
            CollectionAssert.AreNotEqual(SfxSynth.Render(a), SfxSynth.Render(b));
        }

        [Test]
        public void Square_HasExpectedPitch()
        {
            var p = new SfxParams
            {
                Wave = SfxWave.Square, StartHz = 441f, EndHz = 441f, Duty = 0.5f,
                Attack = 0.001f, Sustain = 0.2f, Release = 0.001f, Volume = 0.5f,
            };
            var samples = SfxSynth.Render(p);
            int rising = 0;
            for (int i = 1; i < samples.Length; i++)
                if (samples[i - 1] < 0f && samples[i] > 0f) rising++;
            // 0.202 s at 441 Hz = ~89 periods.
            Assert.That(rising, Is.InRange(87, 90));
        }

        [Test]
        public void Step_ChangesPitchAfterStepTime()
        {
            var p = SfxLibrary.EchoCreated;
            var samples = SfxSynth.Render(p);
            int stepSample = (int)(p.StepTime * SfxSynth.SampleRate);
            int before = Crossings(samples, 0, stepSample);
            int after = Crossings(samples, stepSample, stepSample * 2);
            Assert.That(after, Is.GreaterThan(before));
        }

        [Test]
        public void Envelope_RisesHoldsAndFallsToZero()
        {
            var p = new SfxParams { Attack = 0.1f, Sustain = 0.1f, Release = 0.1f };
            Assert.That(SfxSynth.Envelope(p, 0f), Is.EqualTo(0f));
            Assert.That(SfxSynth.Envelope(p, 0.05f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(SfxSynth.Envelope(p, 0.15f), Is.EqualTo(1f));
            Assert.That(SfxSynth.Envelope(p, 0.25f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(SfxSynth.Envelope(p, 0.3f), Is.EqualTo(0f));
        }

        [Test]
        public void BlipVariants_UseTheirRatio()
        {
            for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++)
                Assert.That(SfxLibrary.BlipVariant(i).StartHz, Is.EqualTo(SfxLibrary.Blip.StartHz * SfxLibrary.BlipRatios[i]));
        }

        static int Crossings(float[] s, int from, int to)
        {
            int n = 0;
            for (int i = Math.Max(1, from); i < to && i < s.Length; i++)
                if (s[i - 1] < 0f && s[i] > 0f) n++;
            return n;
        }
    }
}
