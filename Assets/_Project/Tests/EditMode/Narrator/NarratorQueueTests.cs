using Echoes.Narrator;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Echoes.Tests.Narrator
{
    public class NarratorQueueTests
    {
        static NarratorLine L(string text) => new NarratorLine(text);

        static void Run(NarratorQueue q, float seconds, float dt = 0.01f)
        {
            for (float t = 0f; t < seconds - 1e-5f; t += dt) q.Tick(dt);
        }

        [Test]
        public void Defaults_AreSpecValues()
        {
            var q = new NarratorQueue();
            Assert.AreEqual(45f, q.CharsPerSecond);
            Assert.AreEqual(2f, q.HoldSeconds);
            Assert.IsTrue(q.IsIdle);
        }

        [Test]
        public void CharsPerSecond_StaysInTheTunableRange()
        {
            var q = new NarratorQueue { CharsPerSecond = 10f };
            Assert.AreEqual(30f, q.CharsPerSecond);
            q.CharsPerSecond = 99f;
            Assert.AreEqual(60f, q.CharsPerSecond);
            q.CharsPerSecond = 50f;
            Assert.AreEqual(50f, q.CharsPerSecond);
        }

        [Test]
        public void TypesAt45CharsPerSecond_ThenHolds2Seconds_ThenNextLine()
        {
            var q = new NarratorQueue();
            var first = L(new string('a', 45));
            var second = L("next");
            q.Enqueue(first);
            q.Enqueue(second);

            q.Tick(0f);
            Assert.AreSame(first, q.Current);
            Assert.AreEqual(0, q.VisibleChars);

            q.Tick(0.5f);
            Assert.AreEqual(22, q.VisibleChars);
            Assert.IsTrue(q.IsTyping);

            q.Tick(0.5f);
            Assert.AreEqual(45, q.VisibleChars);
            Assert.IsFalse(q.IsTyping);

            q.Tick(1.9f);
            Assert.AreSame(first, q.Current, "stays on screen about 2 s after finishing");
            q.Tick(0.2f);
            Assert.AreSame(second, q.Current);
            Assert.AreEqual(0, q.VisibleChars);

            Run(q, 0.2f + 2.1f);
            Assert.IsTrue(q.IsIdle);
            Assert.IsNull(q.Current);
        }

        [Test]
        public void Interrupt_DropsTheQueue_AndShowsTheLineNow()
        {
            var q = new NarratorQueue();
            q.Enqueue(L("one"));
            q.Enqueue(L("two"));
            q.Tick(0.01f);
            var done = L("done");
            q.Interrupt(done);
            Assert.AreSame(done, q.Current);
            Assert.AreEqual(0, q.PendingCount);
        }

        [Test]
        public void ClearPending_KeepsTheCurrentLine_ClearAllDoesNot()
        {
            var q = new NarratorQueue();
            var one = L("one");
            q.Enqueue(one);
            q.Enqueue(L("two"));
            q.Tick(0.01f);
            q.ClearPending();
            Assert.AreSame(one, q.Current);
            Assert.AreEqual(0, q.PendingCount);
            q.ClearAll();
            Assert.IsTrue(q.IsIdle);
        }

        [Test]
        public void LineStarted_IsRaisedOncePerLine()
        {
            var q = new NarratorQueue();
            int started = 0;
            q.LineStarted += _ => started++;
            q.Enqueue(L("a"));
            q.Enqueue(L("b"));
            Run(q, 10f);
            Assert.AreEqual(2, started);
        }

        [Test]
        public void Typing_DoesNotAllocate()
        {
            var q = new NarratorQueue();
            q.Enqueue(L(new string('x', 60)));
            q.Enqueue(L(new string('y', 60)));
            q.Tick(0f);
            Assert.That(() =>
            {
                for (int i = 0; i < 300; i++) q.Tick(1f / 60f);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
