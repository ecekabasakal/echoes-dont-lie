using System.Collections.Generic;
using Echoes.Audio;
using Echoes.Narrator;
using NUnit.Framework;

namespace Echoes.Tests.Audio
{
    public class BlipCadenceTests
    {
        const float Frame = 1f / 60f;

        // Types `text` at `charsPerSecond` like NarratorQueue and returns the character index (last visible
        // character) and variant of each blip.
        static List<(int index, int variant)> Type(BlipCadence cadence, string text, float charsPerSecond, float frame = Frame)
        {
            var blips = new List<(int, int)>();
            float typed = 0f;
            int visible = 0;
            while (visible < text.Length)
            {
                typed += frame * charsPerSecond;
                visible = typed >= text.Length ? text.Length : (int)typed;
                if (cadence.Update(text, visible, frame, out int variant)) blips.Add((visible - 1, variant));
            }
            for (int i = 0; i < 30; i++)
                if (cadence.Update(text, visible, frame, out int variant)) blips.Add((visible - 1, variant));
            return blips;
        }

        [Test]
        public void FirstLetterTicks()
        {
            var cadence = new BlipCadence();
            Assert.That(cadence.Update("Hello", 1, Frame, out int variant), Is.True);
            Assert.That(variant, Is.EqualTo(BlipCadence.PitchPattern[0]));
        }

        [Test]
        public void SlowTyping_TicksEveryTwoThenThreeLetters_SkippingSpaces()
        {
            var cadence = new BlipCadence();
            const string text = "ab cd ef gh ij";
            var ticks = new List<int>();
            for (int v = 1; v <= text.Length; v++)
                if (cadence.Update(text, v, 1f, out _)) ticks.Add(v - 1);
            // letters a(0) b(1) c(3) d(4) e(6) f(7) g(9) h(10) i(12) j(13):
            // first letter, then every 3rd, 2nd, 3rd ... letter: a, d, f, i
            CollectionAssert.AreEqual(new[] { 0, 4, 7, 12 }, ticks);
            foreach (int i in ticks) Assert.That(text[i], Is.Not.EqualTo(' '));
        }

        [Test]
        public void NeverTicksOnASpace()
        {
            var cadence = new BlipCadence();
            const string text = "I    am    the    narrator.     Trust    me.";
            foreach (var (index, _) in Type(cadence, text, NarratorQueue.DefaultCharsPerSecond))
                Assert.That(char.IsWhiteSpace(text[index]), Is.False, $"tick on index {index}");
        }

        [TestCase(NarratorQueue.MinCharsPerSecond)]
        [TestCase(NarratorQueue.DefaultCharsPerSecond)]
        [TestCase(NarratorQueue.MaxCharsPerSecond)]
        public void TypingSpeeds_StayBelowTheRateCap(float charsPerSecond)
        {
            var cadence = new BlipCadence();
            string text = new string('x', 300);
            var blips = Type(cadence, text, charsPerSecond);
            float seconds = text.Length / charsPerSecond;
            float rate = blips.Count / seconds;
            Assert.That(rate, Is.LessThanOrEqualTo(1f / BlipCadence.MinInterval + 0.5f));
            Assert.That(rate, Is.GreaterThan(6f), "should still patter");
        }

        [Test]
        public void TicksAreAtLeastMinIntervalApart_EvenWithBigFrames()
        {
            var cadence = new BlipCadence();
            string text = new string('x', 200);
            float t = 0f, last = -1f;
            for (int v = 1; v <= text.Length; v++)
            {
                t += 0.02f;
                if (!cadence.Update(text, v, 0.02f, out _)) continue;
                if (last >= 0f) Assert.That(t - last, Is.GreaterThanOrEqualTo(BlipCadence.MinInterval - 1e-4f));
                last = t;
            }

            // A hitch that reveals many characters at once ticks only once.
            var hitch = new BlipCadence();
            Assert.That(hitch.Update(text, 50, 0.5f, out _), Is.True);
            Assert.That(hitch.Update(text, 50, 0.5f, out _), Is.False);
        }

        [Test]
        public void PitchVariants_FollowTheFixedPattern()
        {
            var cadence = new BlipCadence();
            var blips = Type(cadence, new string('x', 120), 10f);
            Assert.That(blips.Count, Is.GreaterThan(BlipCadence.PitchPattern.Length));
            for (int i = 0; i < blips.Count; i++)
            {
                Assert.That(blips[i].variant, Is.EqualTo(BlipCadence.PitchPattern[i % BlipCadence.PitchPattern.Length]));
                Assert.That(blips[i].variant, Is.InRange(0, SfxLibrary.BlipRatios.Length - 1));
            }
        }

        [Test]
        public void SameInputs_GiveSameTicks()
        {
            const string text = "The exit is real. I would never lie to you.";
            var a = Type(new BlipCadence(), text, 45f);
            var b = Type(new BlipCadence(), text, 45f);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void FullyTypedOrNoLine_IsSilent()
        {
            var cadence = new BlipCadence();
            Type(cadence, "Done.", 45f);
            for (int i = 0; i < 100; i++) Assert.That(cadence.Update("Done.", 5, Frame, out _), Is.False);
            for (int i = 0; i < 10; i++) Assert.That(cadence.Update(null, 0, Frame, out _), Is.False);
        }

        [Test]
        public void Quiet_HoldsTheFirstTickBack_ThenThePatterResumes()
        {
            var cadence = new BlipCadence();
            cadence.Quiet(0.1f);
            const string text = "Hello there, test subject.";
            var ticks = new List<float>();
            float t = 0f;
            for (int v = 1; v <= text.Length; v++)
            {
                t += Frame;
                if (cadence.Update(text, v, Frame, out _)) ticks.Add(t);
            }
            Assert.That(ticks.Count, Is.GreaterThan(2), "still patters");
            Assert.That(ticks[0], Is.GreaterThanOrEqualTo(0.1f - 1e-4f), "nothing while the line cue plays");
        }

        [Test]
        public void NewLine_StartsWithATick()
        {
            var cadence = new BlipCadence();
            Type(cadence, "First line.", 45f);
            Assert.That(cadence.Update("Second line.", 1, Frame, out _), Is.True);

            // The same text shown again (VisibleChars drops back) is a new line too.
            Type(cadence, "Again.", 45f);
            Assert.That(cadence.Update("Again.", 1, Frame, out _), Is.True);
        }
    }
}
