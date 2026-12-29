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
            wait.Begin(q.Current);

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
            wait.Begin(q.Current);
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
            Assert.IsFalse(wait.Waiting(new NarratorQueue(), Dt));
        }

        [Test]
        public void LineCleared_EndsTheWaitAtOnce()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("A long line that would take a while to type out in full."));
            var wait = new LineReadWait();
            wait.Begin(q.Current);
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
            wait.Begin(q.Current);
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
            wait.Begin(q.Current);
            float waited = WaitSeconds(q, wait);
            Assert.Less(waited, line.Text.Length / NarratorQueue.DefaultCharsPerSecond + LineReadWait.BeatSeconds);
        }

        [Test]
        public void NeverWaitsLongerThanMaxSeconds()
        {
            var q = new NarratorQueue { CharsPerSecond = NarratorQueue.MinCharsPerSecond };
            q.Interrupt(new NarratorLine(new string('a', 1000))); // 33 s of typing
            var wait = new LineReadWait();
            wait.Begin(q.Current);
            Assert.AreEqual(LineReadWait.MaxSeconds, WaitSeconds(q, wait), 0.05f);
        }

        [Test]
        public void Cancel_StopsWaiting()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("Still typing."));
            var wait = new LineReadWait();
            wait.Begin(q.Current);
            wait.Cancel();
            Assert.IsFalse(wait.Waiting(q, Dt));
        }

        [Test]
        public void Waiting_DoesNotAllocate()
        {
            var q = new NarratorQueue();
            q.Interrupt(new NarratorLine("Past the door. Let us not count the plates. I never do."));
            var wait = new LineReadWait();
            wait.Begin(q.Current);
            wait.Waiting(q, Dt);
            TestDelegate tick = () => wait.Waiting(q, Dt);
            Assert.That(tick, Is.Not.AllocatingGCMemory());
        }
    }
}
