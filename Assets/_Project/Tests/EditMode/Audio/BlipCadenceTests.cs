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

        static int Words(string text)
        {
            int n = 0;
            for (int i = 0; i < text.Length; i++) if (BlipCadence.IsWordStart(text, i)) n++;
            return n;
        }

        static string ManyWords(int count, string word = "abc")
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++) sb.Append(word).Append(' ');
            return sb.ToString();
        }

        [Test]
        public void FirstLetterTicks()
        {
            var cadence = new BlipCadence();
            Assert.That(cadence.Update("Hello", 1, Frame, out int variant), Is.True);
            Assert.That(variant, Is.EqualTo(BlipCadence.PitchPattern[0]));
        }

        // Ece 2026-12-27: one blip per word, on its first letter.
        [Test]
        public void SlowTyping_TicksOnTheFirstLetterOfEachWord()
        {
            var cadence = new BlipCadence();
            const string text = "ab cd  ef\ngh ij.";
            var ticks = new List<int>();
            for (int v = 1; v <= text.Length; v++)
                if (cadence.Update(text, v, 1f, out _)) ticks.Add(v - 1);
            CollectionAssert.AreEqual(new[] { 0, 3, 7, 10, 13 }, ticks);
        }

        [Test]
        public void LeadingWhitespace_TheFirstWordStillTicksOnItsFirstLetter()
        {
            var cadence = new BlipCadence();
            const string text = "  Hi";
            Assert.That(cadence.Update(text, 1, 1f, out _), Is.False);
            Assert.That(cadence.Update(text, 2, 1f, out _), Is.False);
            Assert.That(cadence.Update(text, 3, 1f, out _), Is.True);
            Assert.That(cadence.Update(text, 4, 1f, out _), Is.False, "not on the word's other letters");
        }

        [TestCase(NarratorQueue.MinCharsPerSecond)]
        [TestCase(NarratorQueue.DefaultCharsPerSecond)]
        public void TicksOnlyOnWordStarts_NeverOnASpaceOrMidWord(float charsPerSecond)
        {
            var cadence = new BlipCadence();
            const string text = "I    am    the    narrator.     Trust    me. The exit is real, I would never lie to you.";
            var blips = Type(cadence, text, charsPerSecond);
            Assert.That(blips.Count, Is.GreaterThan(3));
            Assert.That(blips.Count, Is.LessThanOrEqualTo(Words(text)), "at most one per word");
            // Below 60 chars/s each 60 fps frame reveals at most one character, so the tick's index is exact.
            foreach (var (index, _) in blips)
                Assert.That(BlipCadence.IsWordStart(text, index), Is.True, $"tick on index {index}");
        }

        [Test]
        public void LongWord_TicksOnce()
        {
            var cadence = new BlipCadence();
            Assert.That(Type(cadence, new string('x', 300), NarratorQueue.MinCharsPerSecond).Count, Is.EqualTo(1));
        }

        [TestCase(NarratorQueue.MinCharsPerSecond)]
        [TestCase(NarratorQueue.DefaultCharsPerSecond)]
        [TestCase(NarratorQueue.MaxCharsPerSecond)]
        public void TypingSpeeds_StayBelowTheRateCap_ButStillPatter(float charsPerSecond)
        {
            var cadence = new BlipCadence();
            string text = ManyWords(60, "a");
            var blips = Type(cadence, text, charsPerSecond);
            float seconds = text.Length / charsPerSecond;
            float rate = blips.Count / seconds;
            Assert.That(rate, Is.LessThanOrEqualTo(1f / BlipCadence.MinInterval + 0.5f));
            Assert.That(rate, Is.GreaterThan(3f), "should still patter");
        }

        [Test]
        public void WordInsideMinInterval_GetsNoBlip_NotADelayedOne()
        {
            var cadence = new BlipCadence();
            const string text = "a bcdefghijklmnop";
            Assert.That(cadence.Update(text, 1, 0.05f, out _), Is.True);  // "a"
            Assert.That(cadence.Update(text, 3, 0.05f, out _), Is.False); // "b..." starts 0.05 s later: dropped
            for (int v = 4; v <= text.Length; v++)                       // and not ticked once the window has passed
                Assert.That(cadence.Update(text, v, 0.05f, out _), Is.False, $"v={v}");
        }

        [Test]
        public void TicksAreAtLeastMinIntervalApart_EvenWithBigFrames()
        {
            var cadence = new BlipCadence();
            string text = ManyWords(100, "a");
            float t = 0f, last = -1f;
            for (int v = 1; v <= text.Length; v++)
            {
                t += 0.02f;
                if (!cadence.Update(text, v, 0.02f, out _)) continue;
                if (last >= 0f) Assert.That(t - last, Is.GreaterThanOrEqualTo(BlipCadence.MinInterval - 1e-4f));
                last = t;
            }

            // A hitch that reveals many words at once ticks only once.
            var hitch = new BlipCadence();
            Assert.That(hitch.Update(text, 50, 0.5f, out _), Is.True);
            Assert.That(hitch.Update(text, 50, 0.5f, out _), Is.False);
        }

        [Test]
        public void PitchVariants_FollowTheFixedPattern()
        {
            var cadence = new BlipCadence();
            var blips = Type(cadence, ManyWords(40), 10f);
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
        public void Quiet_HoldsTheTicksBack_ThenThePatterResumes()
        {
            var cadence = new BlipCadence();
            cadence.Quiet(0.1f);
            const string text = "Hello there, test subject. Please step into the room.";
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

        [Test]
        public void Reset_ForgetsTheLineAndPattern()
        {
            var cadence = new BlipCadence();
            Type(cadence, ManyWords(5), 10f);
            cadence.Reset();
            Assert.That(cadence.Update("Hi.", 1, 0f, out int variant), Is.True);
            Assert.That(variant, Is.EqualTo(BlipCadence.PitchPattern[0]));
        }
    }
}
