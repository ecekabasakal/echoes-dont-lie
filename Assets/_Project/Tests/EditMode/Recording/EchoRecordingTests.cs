using System;
using Echoes.Loop;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class EchoRecordingTests
    {
        static EchoFrame Frame(float x) => new EchoFrame(new Vector2(x, 0f), true, EchoAnimState.Idle, EchoEvents.None);

        [Test]
        public void RecordingDoesNotGrowPastCapacity()
        {
            var recording = new EchoRecording(3);
            Assert.IsTrue(recording.TryAdd(Frame(0)));
            Assert.IsTrue(recording.TryAdd(Frame(1)));
            Assert.IsTrue(recording.TryAdd(Frame(2)));
            Assert.IsFalse(recording.TryAdd(Frame(3)));
            Assert.AreEqual(3, recording.Count);
            Assert.AreEqual(3, recording.Capacity);
            Assert.AreEqual(Frame(2), recording[2]);
            Assert.Throws<ArgumentOutOfRangeException>(() => { var _ = recording[3]; });
        }

        [Test]
        public void RecorderStopsAtCapacity()
        {
            var source = new TestRecordSource(Vector2.zero);
            var recorder = new Recorder { Source = source, Target = new EchoRecording(10) };
            int accepted = 0;
            for (int i = 0; i < 25; i++)
            {
                if (recorder.Capture()) accepted++;
                source.Advance();
            }
            Assert.AreEqual(10, accepted);
            Assert.AreEqual(10, recorder.Target.Count);
            Assert.AreEqual(10, recorder.Target.Capacity);
        }

        [Test]
        public void RecorderWithoutSourceOrTargetRecordsNothing()
        {
            Assert.IsFalse(new Recorder { Target = new EchoRecording(2) }.Capture());
            Assert.IsFalse(new Recorder { Source = new TestRecordSource(Vector2.zero) }.Capture());
        }

        [Test]
        public void CapacityIsCeilSecondsTimes50PlusOne()
        {
            Assert.AreEqual(751, new LoopController(15f, 4, 50f).RecordingCapacity);
            Assert.AreEqual(501, new LoopController(10f, 4, 50f).RecordingCapacity);
            Assert.AreEqual(617, new LoopController(12.31f, 4, 50f).RecordingCapacity); // ceil(615.5) + 1
        }

        [Test]
        public void PoolReusesTheSameRecordings()
        {
            var pool = new RecordingPool(2, 5);
            var a = pool.Rent();
            var b = pool.Rent();
            Assert.AreNotSame(a, b);
            Assert.Throws<InvalidOperationException>(() => pool.Rent());

            a.TryAdd(Frame(1));
            pool.Return(a);
            Assert.Throws<InvalidOperationException>(() => pool.Return(a));
            var again = pool.Rent();
            Assert.AreSame(a, again);
            Assert.AreEqual(0, again.Count, "A rented recording starts empty.");
        }

        [Test]
        public void ReplayIndexTargetsNextFrameAndFreezesOnLast()
        {
            Assert.AreEqual(1, EchoRecording.ReplayIndex(0, 5));
            Assert.AreEqual(4, EchoRecording.ReplayIndex(3, 5));
            Assert.AreEqual(4, EchoRecording.ReplayIndex(4, 5));
            Assert.AreEqual(4, EchoRecording.ReplayIndex(500, 5));
            Assert.AreEqual(0, EchoRecording.ReplayIndex(7, 1));
        }
    }
}
