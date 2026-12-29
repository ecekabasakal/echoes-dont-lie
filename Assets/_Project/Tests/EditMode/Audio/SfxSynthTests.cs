using System;
using System.Collections.Generic;
using Echoes.Audio;
using NUnit.Framework;

namespace Echoes.Tests.Audio
{
    public class SfxSynthTests
    {
        static readonly SfxSound[] AllSoundIds = (SfxSound[])Enum.GetValues(typeof(SfxSound));

        // Every clip the game plays: each cue, and the blip's pitch variants.
        static IEnumerable<TestCaseData> AllClips()
        {
            foreach (var sound in AllSoundIds)
            {
                if (sound == SfxSound.Blip) continue;
                yield return new TestCaseData(SfxLibrary.For(sound).Notes, SfxLibrary.For(sound).MaxSeconds).SetName(sound.ToString());
            }
            for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++)
                yield return new TestCaseData(new[] { new SfxNote(0f, SfxLibrary.BlipVariant(i)) }, SfxLibrary.ShortSeconds).SetName("Blip" + i);
        }

        static float Peak(SfxSound sound) => SfxSynth.Peak(SfxSynth.Render(SfxLibrary.For(sound).Notes));

        [Test]
        public void EverySoundId_HasACue()
        {
            Assert.AreEqual(AllSoundIds.Length, SfxLibrary.Cues.Length);
            foreach (var sound in AllSoundIds)
            {
                var cue = SfxLibrary.For(sound);
                Assert.IsNotNull(cue, sound.ToString());
                Assert.IsNotEmpty(cue.Notes, sound.ToString());
                Assert.Greater(cue.Priority, 0, sound.ToString());
                Assert.Greater(cue.MinInterval, 0f, sound.ToString());
            }
        }

        [TestCaseSource(nameof(AllClips))]
        public void Render_IsDeterministic(SfxNote[] notes, float maxSeconds)
        {
            CollectionAssert.AreEqual(SfxSynth.Render(notes), SfxSynth.Render(notes));
        }

        [TestCaseSource(nameof(AllClips))]
        public void Render_IsMono44k_AndWithinItsLengthBudget(SfxNote[] notes, float maxSeconds)
        {
            Assert.That(SfxSynth.SampleRate, Is.EqualTo(44100));
            float duration = SfxSynth.Duration(notes);
            Assert.That(duration, Is.GreaterThan(0f).And.LessThanOrEqualTo(maxSeconds));
            Assert.That(SfxSynth.Render(notes).Length, Is.EqualTo(SfxSynth.SampleCount(duration)));
        }

        [TestCaseSource(nameof(AllClips))]
        public void Render_HasNoNaNNoClippingAndIsAudible(SfxNote[] notes, float maxSeconds)
        {
            var samples = SfxSynth.Render(notes);
            foreach (float s in samples) Assert.That(float.IsNaN(s) || float.IsInfinity(s), Is.False);
            float peak = SfxSynth.Peak(samples);
            Assert.That(peak, Is.LessThanOrEqualTo(SfxLibrary.MaxPeak));
            Assert.That(peak, Is.GreaterThan(0.1f), "should be clearly audible");
        }

        [TestCaseSource(nameof(AllClips))]
        public void Render_StartsAndEndsNearZero(SfxNote[] notes, float maxSeconds)
        {
            var samples = SfxSynth.Render(notes);
            Assert.That(Math.Abs(samples[0]), Is.LessThan(0.01f));
            Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f));
        }

        [Test]
        public void MostSoundsAreShort_OnlyDeathCompleteCrashAndEndingsAreLonger()
        {
            var longer = new List<SfxSound>();
            foreach (var sound in AllSoundIds)
                if (SfxLibrary.For(sound).Duration >= SfxLibrary.ShortSeconds) longer.Add(sound);
            CollectionAssert.AreEquivalent(new[]
            {
                SfxSound.Death, SfxSound.RoomComplete, SfxSound.FakeCrash, SfxSound.EndingObey, SfxSound.EndingDisobey,
            }, longer);
            Assert.That(SfxLibrary.For(SfxSound.Death).Duration, Is.LessThanOrEqualTo(0.7f));
            Assert.That(SfxLibrary.For(SfxSound.EndingObey).Duration, Is.LessThanOrEqualTo(3.5f));
        }

        [Test]
        public void Library_TwoOverlappingSoundsStayBelowFullScale()
        {
            float loudest = 0f;
            foreach (var sound in AllSoundIds) loudest = Math.Max(loudest, Peak(sound));
            Assert.That(2f * loudest, Is.LessThan(1f));
        }

        // Release fix 2026-12-16: the echo chime is not quieter than the sounds it meets (death, jump, blips).
        // Instructor feedback 2026-12-26: frequent small sounds sit below the rare important ones; an echo's
        // death below the player's.
        [Test]
        public void Library_MixTiers()
        {
            float chime = Peak(SfxSound.EchoCreated);
            foreach (var s in new[] { SfxSound.Death, SfxSound.Jump, SfxSound.Blip, SfxSound.EchoDied, SfxSound.LoopEnd })
                Assert.That(chime, Is.GreaterThanOrEqualTo(Peak(s)), s.ToString());

            var frequent = new[] { SfxSound.Blip, SfxSound.PlateOn, SfxSound.PlateOff, SfxSound.Land, SfxSound.LineCue, SfxSound.UiMove };
            var important = new[]
            {
                SfxSound.Death, SfxSound.EchoCreated, SfxSound.LieCaught, SfxSound.RoomComplete,
                SfxSound.FakeCrash, SfxSound.EndingObey, SfxSound.EndingDisobey,
            };
            foreach (var f in frequent)
            {
                Assert.That(Peak(f), Is.LessThanOrEqualTo(0.25f), f.ToString());
                foreach (var i in important)
                {
                    Assert.That(Peak(f), Is.LessThan(Peak(i)), $"{f} vs {i}");
                    Assert.That(SfxLibrary.For(f).Priority, Is.LessThan(SfxLibrary.For(i).Priority), $"{f} vs {i}");
                }
            }

            // Ece 2026-12-27: the narrator blip is the quietest of the frequent small sounds.
            foreach (var f in frequent)
                if (f != SfxSound.Blip) Assert.That(Peak(SfxSound.Blip), Is.LessThan(Peak(f)), $"Blip vs {f}");
            Assert.That(Peak(SfxSound.Blip), Is.LessThanOrEqualTo(0.12f + 1e-5f));

            Assert.That(Peak(SfxSound.EchoDied), Is.LessThan(Peak(SfxSound.Death)));
            Assert.That(Peak(SfxSound.PlateOff), Is.LessThanOrEqualTo(Peak(SfxSound.PlateOn)));
            Assert.That(SfxLibrary.EchoVolume, Is.InRange(0.3f, 0.9f), "echo sounds a bit quieter than the player's");
        }

        // Ece 2026-12-29 (Q40): the endings are the climax, louder than a jump; "about 0.40" -> whole sounds peak ~0.44.
        [Test]
        public void Library_EndingsAreLouderThanAJump()
        {
            foreach (var ending in new[] { SfxSound.EndingObey, SfxSound.EndingDisobey })
            {
                Assert.That(Peak(ending), Is.GreaterThan(Peak(SfxSound.Jump)), ending.ToString());
                Assert.That(Peak(ending), Is.InRange(0.40f, 0.45f), ending.ToString());
            }
        }

        [Test]
        public void Death_IsADescendingWahWah()
        {
            var notes = SfxLibrary.For(SfxSound.Death).Notes;
            Assert.That(notes.Length, Is.GreaterThanOrEqualTo(2));
            for (int i = 1; i < notes.Length; i++)
            {
                Assert.That(notes[i].Start, Is.GreaterThan(notes[i - 1].Start));
                Assert.That(notes[i].Sound.StartHz, Is.LessThan(notes[i - 1].Sound.StartHz), "each wah lower");
            }
            Assert.That(notes[notes.Length - 1].Sound.Duration, Is.GreaterThan(notes[0].Sound.Duration), "the last one long");
        }

        [Test]
        public void Fall_IsAWhoops_UpThenDown()
        {
            var notes = SfxLibrary.For(SfxSound.Fall).Notes;
            Assert.That(notes[0].Sound.EndHz, Is.GreaterThan(notes[0].Sound.StartHz));
            Assert.That(notes[notes.Length - 1].Sound.EndHz, Is.LessThan(notes[notes.Length - 1].Sound.StartHz));
        }

        [Test]
        public void PlateOn_GoesUp_PlateOff_GoesDown()
        {
            var on = SfxLibrary.For(SfxSound.PlateOn).Notes[0].Sound;
            var off = SfxLibrary.For(SfxSound.PlateOff).Notes[0].Sound;
            Assert.That(on.EndHz, Is.GreaterThan(on.StartHz));
            Assert.That(off.EndHz, Is.LessThan(off.StartHz));
            Assert.That(on.StartHz, Is.GreaterThan(off.StartHz), "on higher than off");
        }

        [Test]
        public void LoopEndEcho_IsTheRewindThenTheChime()
        {
            var both = SfxLibrary.For(SfxSound.LoopEndEcho).Notes;
            var rewind = SfxLibrary.For(SfxSound.LoopEnd).Notes;
            var chime = SfxLibrary.For(SfxSound.EchoCreated).Notes;
            Assert.AreEqual(rewind.Length + chime.Length, both.Length);
            Assert.AreEqual(0f, both[0].Start);
            Assert.AreEqual(SfxLibrary.EchoCreated.StartHz, both[both.Length - 1].Sound.StartHz);
            Assert.That(both[both.Length - 1].Start, Is.GreaterThan(0.1f), "the chime after the rewind");
        }

        [Test]
        public void Endings_ObeyFalls_DisobeyRises()
        {
            var obey = Melody(SfxSound.EndingObey);
            var disobey = Melody(SfxSound.EndingDisobey);
            Assert.That(obey[obey.Count - 1], Is.LessThan(obey[0]));
            Assert.That(disobey[disobey.Count - 1], Is.GreaterThan(disobey[0]));
        }

        // The square notes above the drone, in time order.
        static List<float> Melody(SfxSound sound)
        {
            var notes = SfxLibrary.For(sound).Notes;
            var hz = new List<float>();
            foreach (var n in notes)
                if (n.Sound.Wave == SfxWave.Square && n.Sound.StartHz > 200f) hz.Add(n.Sound.StartHz);
            return hz;
        }

        [Test]
        public void Render_MixesNotesAtTheirStartTimes()
        {
            var tone = new SfxParams
            {
                Wave = SfxWave.Square, StartHz = 441f, EndHz = 441f, Duty = 0.5f,
                Attack = 0f, Sustain = 0.1f, Release = 0f, Volume = 0.2f,
            };
            var samples = SfxSynth.Render(new[] { new SfxNote(0f, tone), new SfxNote(0.05f, tone) });
            Assert.That(samples.Length, Is.EqualTo(SfxSynth.SampleCount(0.15f)).Within(1));
            Assert.That(Math.Abs(samples[100]), Is.EqualTo(0.2f).Within(1e-5f), "one note");
            Assert.That(Math.Abs(samples[SfxSynth.SampleRate / 20 + 100]), Is.LessThanOrEqualTo(0.4f + 1e-5f), "two notes add");
            Assert.That(Math.Abs(samples[SfxSynth.SampleCount(0.12f)]), Is.EqualTo(0.2f).Within(1e-5f), "the second alone");
        }

        [Test]
        public void Noise_DifferentSeedGivesDifferentSamples()
        {
            var a = SfxLibrary.EchoDeath;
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
        public void Vibrato_KeepsTheAveragePitch()
        {
            var p = new SfxParams
            {
                Wave = SfxWave.Square, StartHz = 441f, EndHz = 441f, Duty = 0.5f, VibratoHz = 10f, VibratoDepth = 0.05f,
                Attack = 0.001f, Sustain = 0.2f, Release = 0.001f, Volume = 0.5f,
            };
            Assert.That(Crossings(SfxSynth.Render(p), 0, int.MaxValue), Is.InRange(86, 91));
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

        // Ece 2026-12-27: a soft, low triangle tick with a gentle envelope and narrow pitch variants.
        [Test]
        public void Blip_IsASoftLowTriangle()
        {
            var b = SfxLibrary.Blip;
            Assert.That(b.Wave, Is.EqualTo(SfxWave.Triangle));
            Assert.That(b.StartHz, Is.InRange(280f, 330f));
            Assert.That(b.EndHz, Is.EqualTo(b.StartHz));
            Assert.That(b.Attack, Is.InRange(0.005f, 0.008f), "no click on the attack");
            Assert.That(b.Release, Is.InRange(0.03f, 0.04f));
            Assert.That(b.Volume, Is.InRange(0.1f, 0.12f));
            foreach (float r in SfxLibrary.BlipRatios) Assert.That(r, Is.InRange(0.94f, 1.06f), "within a semitone");
        }

        [Test]
        public void Triangle_StepsBetweenPlusAndMinusVolume_AndEndsAtZero()
        {
            var p = new SfxParams
            {
                Wave = SfxWave.Triangle, StartHz = 441f, EndHz = 441f,
                Attack = 0.006f, Sustain = 0.05f, Release = 0.03f, Volume = 0.2f,
            };
            var samples = SfxSynth.Render(p);
            Assert.That(SfxSynth.Peak(samples), Is.LessThanOrEqualTo(p.Volume + 1e-6f));
            Assert.That(SfxSynth.Peak(samples), Is.GreaterThan(p.Volume * 0.95f));
            Assert.That(Math.Abs(samples[0]), Is.LessThan(1e-6f));
            Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f));

            // Softer than a square: in the sustain, neighbouring samples move by at most one of the 16 steps.
            int from = (int)((p.Attack + 0.001f) * SfxSynth.SampleRate), to = (int)((p.Attack + p.Sustain) * SfxSynth.SampleRate);
            for (int i = from + 1; i < to; i++)
                Assert.That(Math.Abs(samples[i] - samples[i - 1]), Is.LessThanOrEqualTo(p.Volume * 2f / 15f + 1e-5f), $"sample {i}");

            // Same pitch as a square of the same frequency.
            var sq = p;
            sq.Wave = SfxWave.Square;
            sq.Duty = 0.5f;
            int squareCrossings = Crossings(SfxSynth.Render(sq), 1, samples.Length);
            Assert.That(Crossings(samples, 1, samples.Length), Is.InRange(squareCrossings - 2, squareCrossings + 2));
        }

        // Adding the triangle must not change the square: same samples as the original formula.
        [Test]
        public void Square_IsUnchangedByTheTriangle()
        {
            var p = new SfxParams
            {
                Wave = SfxWave.Square, StartHz = 523f, EndHz = 523f, Duty = 0.25f,
                Attack = 0f, Sustain = 0.05f, Release = 0f, Volume = 0.3f,
            };
            var samples = SfxSynth.Render(p);
            double phase = 0.0;
            for (int i = 0; i < samples.Length; i++)
            {
                phase += p.StartHz / SfxSynth.SampleRate;
                if (phase >= 1.0) phase -= Math.Floor(phase);
                float t = (float)i / SfxSynth.SampleRate;
                Assert.That(samples[i], Is.EqualTo((phase < p.Duty ? 1f : -1f) * SfxSynth.Envelope(p, t) * p.Volume), $"sample {i}");
            }
        }

        [Test]
        public void BlipVariants_UseTheirRatio()
        {
            for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++)
                Assert.That(SfxLibrary.BlipVariant(i).StartHz, Is.EqualTo(SfxLibrary.Blip.StartHz * SfxLibrary.BlipRatios[i]));
        }

        [Test]
        public void Wav_HasAPcmHeaderAndOneShortPerSample()
        {
            var samples = new[] { 0f, 0.5f, -0.5f, 1f, -2f };
            var bytes = SfxWav.Encode(samples, SfxSynth.SampleRate);
            Assert.AreEqual(44 + samples.Length * 2, bytes.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.AreEqual(SfxSynth.SampleRate, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(bytes, 44 + 6), "full scale");
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(bytes, 44 + 8), "clamped");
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
