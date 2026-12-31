using Echoes.Narrator;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Echoes.Tests.Narrator
{
    // The room switch waits for the room-completed line (decision 2026-12-29): typing, then LineReadWait.BeatSeconds.
    public class LineReadWaitTests
    {
        const float Dt = 0.01f;

        // Ticks the queue and the wait like a frame does; returns the seconds waited (at most `limit`).
        static float WaitSeconds(NarratorQueue q, LineReadWait wait, float limit = 20f)
        {
            float t = 0f;
            while (t < limit)
            {
                q.Tick(Dt);
                if (!wait.Waiting(q, Dt)) return t;
                t += Dt;
            }
            return t;
        }

        [Test]
        public void WaitsForTheTyping_ThenTheBeat()
        {
            var q = new NarratorQueue();
            var line = new NarratorLine("Past the door. Let us not count the plates. I never do."); // 1-4, 56 chars
            q.Interrupt(line);
            var wait = new LineReadWait();
            wait.Begin(q);

            float typing = line.Text.Length / NarratorQueue.DefaultCharsPerSecond;
            float waited = WaitSeconds(q, wait);
            Assert.AreEqual(typing + LineReadWait.BeatSeconds, waited, 0.05f);
            Assert.AreSame(line, q.Current, "the line is still on screen (holding) when the switch happens");
            Assert.AreEqual(line.Text.Length, q.VisibleChars, "fully typed");
            Assert.IsFalse(wait.Active);
        }

        [Test]
        public void IsStillWaiting_WhileTheLineIsTyping()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("You climbed out of a crash. I will note that."));
            var wait = new LineReadWait();
            wait.Begin(q);
            for (int i = 0; i < 50; i++)
            {
                q.Tick(Dt);
                Assert.IsTrue(q.IsTyping);
                Assert.IsTrue(wait.Waiting(q, Dt), "step " + i);
            }
        }

        [Test]
        public void NoLine_DoesNotWait()
        {
            var wait = new LineReadWait();
            wait.Begin(null);
            Assert.IsFalse(wait.Active);
            wait.Begin(new NarratorQueue());
            Assert.IsFalse(wait.Active, "an empty queue");
            Assert.IsFalse(wait.Waiting(new NarratorQueue(), Dt));
        }

        [Test]
        public void LineCleared_EndsTheWaitAtOnce()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("A long line that would take a while to type out in full."));
            var wait = new LineReadWait();
            wait.Begin(q);
            q.Tick(Dt);
            Assert.IsTrue(wait.Waiting(q, Dt));
            q.ClearAll(); // e.g. the narrator went away
            Assert.IsFalse(wait.Waiting(q, Dt));
        }

        [Test]
        public void LineReplaced_EndsTheWaitAtOnce()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("First line, still typing."));
            var wait = new LineReadWait();
            wait.Begin(q);
            q.Tick(Dt);
            q.Interrupt(new NarratorLine("Something else."));
            Assert.IsFalse(wait.Waiting(q, Dt));
        }

        [Test]
        public void ShortHold_LineGoneBeforeTheBeat_EndsTheWait()
        {
            var q = new NarratorQueue { HoldSeconds = 0.1f };
            var line = new NarratorLine("Done.");
            q.Interrupt(line);
            var wait = new LineReadWait();
            wait.Begin(q);
            float waited = WaitSeconds(q, wait);
            Assert.Less(waited, line.Text.Length / NarratorQueue.DefaultCharsPerSecond + LineReadWait.BeatSeconds);
        }

        [Test]
        public void NeverWaitsLongerThanMaxSeconds()
        {
            var q = new NarratorQueue { CharsPerSecond = NarratorQueue.MinCharsPerSecond };
            q.Interrupt(new NarratorLine(new string('a', 1000))); // 33 s of typing
            var wait = new LineReadWait();
            wait.Begin(q);
            Assert.AreEqual(LineReadWait.MaxSeconds, WaitSeconds(q, wait), 0.05f);
        }

        // A multi-line room-completed / exit reaction (decision 2026-12-29): the next room waits until the LAST
        // line queued at completion has been shown and typed, not just the first.
        [Test]
        public void SeveralLines_WaitsForTheLastOne()
        {
            var q = new NarratorQueue();
            var first = new NarratorLine("Out on the ledge. Fine.");
            var second = new NarratorLine("Somebody had to try the other door.");
            q.Interrupt(first);
            q.Enqueue(second);
            var wait = new LineReadWait();
            wait.Begin(q);

            float expected = first.Text.Length / NarratorQueue.DefaultCharsPerSecond + q.HoldSeconds
                + second.Text.Length / NarratorQueue.DefaultCharsPerSecond + LineReadWait.BeatSeconds;
            Assert.Less(expected, LineReadWait.MaxSeconds, "fits under the cap");
            float waited = WaitSeconds(q, wait);
            Assert.AreEqual(expected, waited, 0.1f);
            Assert.AreSame(second, q.Current, "the switch happens on the last line");
            Assert.AreEqual(second.Text.Length, q.VisibleChars, "fully typed");
        }

        [Test]
        public void SeveralLines_StillWaiting_WhileTheFirstHolds()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("One."));
            q.Enqueue(new NarratorLine("Two, the line that must still be read."));
            var wait = new LineReadWait();
            wait.Begin(q);
            for (int i = 0; i < 150; i++) // 1.5 s: the first line typed and holding, the second not started
            {
                q.Tick(Dt);
                Assert.IsTrue(wait.Waiting(q, Dt), "step " + i);
            }
        }

        [Test]
        public void SeveralLines_Cleared_EndsTheWaitAtOnce()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("First."));
            q.Enqueue(new NarratorLine("Second."));
            var wait = new LineReadWait();
            wait.Begin(q);
            q.Tick(Dt);
            Assert.IsTrue(wait.Waiting(q, Dt));
            q.Interrupt(new NarratorLine("Something else.")); // drops the queued second line
            Assert.IsFalse(wait.Waiting(q, Dt));
        }

        [Test]
        public void SeveralLines_NeverWaitLongerThanMaxSeconds()
        {
            var q = new NarratorQueue();
            for (int i = 0; i < 5; i++) q.Enqueue(new NarratorLine("A line of about forty characters, more or less."));
            q.Tick(0f);
            var wait = new LineReadWait();
            wait.Begin(q);
            Assert.AreEqual(LineReadWait.MaxSeconds, WaitSeconds(q, wait), 0.05f);
        }

        [Test]
        public void Waiting_DoesNotAllocate_WithLinesQueued()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("First."));
            q.Enqueue(new NarratorLine("Second."));
            q.Enqueue(new NarratorLine("Third."));
            var wait = new LineReadWait();
            wait.Begin(q);
            wait.Waiting(q, Dt);
            TestDelegate tick = () => wait.Waiting(q, Dt);
            Assert.That(tick, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Cancel_StopsWaiting()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("Still typing."));
            var wait = new LineReadWait();
            wait.Begin(q);
            wait.Cancel();
            Assert.IsFalse(wait.Waiting(q, Dt));
        }

        [Test]
        public void Waiting_DoesNotAllocate()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("Past the door. Let us not count the plates. I never do."));
            var wait = new LineReadWait();
            wait.Begin(q);
            wait.Waiting(q, Dt);
            TestDelegate tick = () => wait.Waiting(q, Dt);
            Assert.That(tick, Is.Not.AllocatingGCMemory());
        }
    }
}
