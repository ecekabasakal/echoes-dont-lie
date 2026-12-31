using Echoes.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Echoes.Tests.Flow
{
    // The challenge run clock (decision 2026-12-30, Q41): real time minus pauses, from the run start to the moment
    // an ending starts; room restarts keep it going; every second also goes to the room being played.
    public class RunClockTests
    {
        [Test]
        public void NotStarted_CountsNothing()
        {
            var c = new RunClock(3);
            c.Tick(1f, false);
            Assert.IsFalse(c.Running);
            Assert.AreEqual(0f, c.TotalSeconds);
        }

        [Test]
        public void Ticks_AddUp_ExceptWhilePaused()
        {
            var c = new RunClock(3);
            c.Start(0);
            c.Tick(0.5f, false);
            c.Tick(10f, true); // paused
            c.Tick(0.25f, false);
            Assert.AreEqual(0.75f, c.TotalSeconds, 1e-6f);
            Assert.AreEqual(0.75f, c.SplitSeconds(0), 1e-6f);
        }

        [Test]
        public void Splits_GoToTheRoomBeingPlayed_AndAddUpToTheTotal()
        {
            var c = new RunClock(3);
            c.Start(0);
            c.Tick(1f, false);
            c.EnterRoom(0); // a restart: same room, nothing reset
            c.Tick(0.5f, false);
            c.EnterRoom(1);
            c.Tick(2f, false);
            c.EnterRoom(2);
            c.Tick(0.25f, false);
            Assert.AreEqual(1.5f, c.SplitSeconds(0), 1e-6f);
            Assert.AreEqual(2f, c.SplitSeconds(1), 1e-6f);
            Assert.AreEqual(0.25f, c.SplitSeconds(2), 1e-6f);
            Assert.AreEqual(3.75f, c.TotalSeconds, 1e-6f);
            Assert.AreEqual(2, c.CurrentRoom);
            Assert.AreEqual(0f, c.SplitSeconds(7), "out of range: 0");
        }

        [Test]
        public void Stop_FreezesTheTime()
        {
            var c = new RunClock(1);
            c.Start(0);
            c.Tick(1f, false);
            c.Stop();
            c.Tick(5f, false);
            c.EnterRoom(0);
            Assert.IsTrue(c.Stopped);
            Assert.IsFalse(c.Running);
            Assert.AreEqual(1f, c.TotalSeconds);
        }

        [Test]
        public void Start_BeginsANewRunFromZero()
        {
            var c = new RunClock(2);
            c.Start(0);
            c.EnterRoom(1);
            c.Tick(3f, false);
            c.Stop();
            c.Start(0);
            Assert.IsTrue(c.Running);
            Assert.IsFalse(c.Stopped);
            Assert.AreEqual(0f, c.TotalSeconds);
            Assert.AreEqual(0f, c.SplitSeconds(1));
            Assert.AreEqual(0, c.CurrentRoom);
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            var c = new RunClock(9);
            c.Start(0);
            c.Tick(0.01f, false); // warm-up
            Assert.That(() => { c.Tick(0.016f, false); c.EnterRoom(3); c.Tick(0.016f, true); }, Is.Not.AllocatingGCMemory());
        }

        // Thirty minutes of 60 fps frames (float deltas, as from frame times): the double sums stay exact to the
        // centisecond, and the rooms' times add up to the total.
        [Test]
        public void ThirtyMinutesOfFrames_StayExactToTheCentisecond()
        {
            var c = new RunClock(9);
            c.Start(0);
            const float frame = 0.016f; // 0.0160000008 as a float
            const int frames = 112500;   // 1800 s
            double exact = 0.0;
            for (int i = 0; i < frames; i++)
            {
                if (i % 12500 == 0) c.EnterRoom(i / 12500);
                c.Tick(frame, false);
                exact += frame;
            }
            Assert.AreEqual(RunClock.Centiseconds((float)exact), RunClock.Centiseconds(c.TotalSeconds), "the total");
            Assert.AreEqual(180000, RunClock.Centiseconds(c.TotalSeconds), "30:00.00");
            Assert.AreEqual("30:00.00", RunClock.Format(c.TotalSeconds));
            double sum = 0.0;
            for (int r = 0; r < 9; r++) sum += c.SplitSeconds(r);
            Assert.AreEqual(RunClock.Centiseconds(c.TotalSeconds), RunClock.Centiseconds((float)sum), "the room times add up");
            Assert.AreEqual(c.TotalSeconds, sum, 0.001, "to the millisecond");

            float drifting = 0f; // what a float sum would show
            for (int i = 0; i < frames; i++) drifting += frame;
            Assert.Greater(System.Math.Abs(drifting - 1800f), 0.01f, "a float sum would drift (why the clock uses double)");
        }

        [TestCase(187.42f, "3:07.42")]
        [TestCase(0f, "0:00.00")]
        [TestCase(5.019f, "0:05.01")]
        [TestCase(61.5f, "1:01.50")]
        [TestCase(599.999f, "9:59.99")]
        [TestCase(754.25f, "12:34.25")]
        public void Format_IsMinutesSecondsCentiseconds(float seconds, string expected)
        {
            Assert.AreEqual(expected, RunClock.Format(seconds));
        }

        [Test]
        public void Centiseconds_RoundDown_SoTheShownTimeIsTheSavedOne()
        {
            Assert.AreEqual(501, RunClock.Centiseconds(5.019f));
            Assert.AreEqual(150, RunClock.Centiseconds(1.5f));
            Assert.AreEqual(0, RunClock.Centiseconds(-1f));
            Assert.AreEqual(RunClock.Format(5.019f), RunClock.FormatCentiseconds(RunClock.Centiseconds(5.019f)));
        }
    }
}
