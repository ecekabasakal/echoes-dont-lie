using System;
using System.Collections.Generic;
using Echoes.Loop;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class LoopControllerTests
    {
        LoopController controller;
        TestRecordSource source;
        List<(LoopEndReason reason, bool echoCreated)> ends;
        int starts;
        int clears;

        void Create(float seconds = 1f, int maxEchoes = 4)
        {
            source = new TestRecordSource(Vector2.zero);
            controller = new LoopController(seconds, maxEchoes, 50f) { RecordSource = source };
            ends = new List<(LoopEndReason, bool)>();
            starts = 0;
            clears = 0;
            controller.LoopEnded += (reason, created) => ends.Add((reason, created));
            controller.LoopStarted += () => starts++;
            controller.EchoesCleared += () => clears++;
            controller.Begin();
        }

        void Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                controller.FixedStep();
                source.Advance();
            }
        }

        // Runs the current loop to its end by the given reason, after `stepsFirst` steps.
        void PlayLoop(LoopEndReason reason, int stepsFirst = 30)
        {
            if (reason == LoopEndReason.Timeout)
            {
                Steps(controller.StepsPerLoop - controller.Step + 1);
                return;
            }
            Steps(stepsFirst);
            controller.EndLoop(reason);
            Steps(1);
        }

        [Test]
        public void DefaultsAre15SecondsAnd4Echoes()
        {
            var c = new LoopController();
            Assert.AreEqual(15f, c.LoopSeconds);
            Assert.AreEqual(4, c.MaxEchoes);
            Assert.AreEqual(750, c.StepsPerLoop);
            Assert.IsFalse(c.IsRunning);
        }

        [Test]
        public void BeginStartsLoopOne()
        {
            Create();
            Assert.IsTrue(controller.IsRunning);
            Assert.AreEqual(1, controller.LoopNumber);
            Assert.AreEqual(0, controller.Step);
            Assert.AreEqual(0, controller.EchoesUsed);
            Assert.AreEqual(1, starts);
            Assert.AreEqual(1f, controller.SecondsLeft, 1e-6f);
        }

        [Test]
        public void LoopEndsAtTimeoutAtTheExactStep()
        {
            Create(seconds: 1f); // 50 steps at 50 Hz
            Assert.AreEqual(50, controller.StepsPerLoop);

            Steps(50);
            Assert.AreEqual(0, ends.Count, "All 50 physics steps of the loop run before it ends.");
            Assert.AreEqual(50, controller.Step);
            Assert.AreEqual(0f, controller.SecondsLeft);

            controller.FixedStep(); // step 51: the end is processed first
            Assert.AreEqual(1, ends.Count);
            Assert.AreEqual(LoopEndReason.Timeout, ends[0].reason);
            Assert.IsTrue(ends[0].echoCreated);
            Assert.AreEqual(2, controller.LoopNumber);
            Assert.AreEqual(1, controller.Step, "The new loop's step 0 ran in the same fixed step.");
            Assert.AreEqual(51, controller.Echoes[0].Count, "50 steps + final state = capacity.");
            Assert.AreEqual(controller.RecordingCapacity, controller.Echoes[0].Count);
        }

        [Test]
        public void SecondsLeftCountsDownPerStep()
        {
            Create(seconds: 15f);
            Steps(50);
            Assert.AreEqual(14f, controller.SecondsLeft, 1e-4f);
            Steps(700);
            Assert.AreEqual(0f, controller.SecondsLeft, 1e-6f);
        }

        [Test]
        public void ManualEndTakesEffectOnTheNextStep()
        {
            Create();
            Steps(30);
            controller.EndLoop(LoopEndReason.Manual);
            Assert.IsTrue(controller.IsEndPending);
            Assert.AreEqual(0, ends.Count);

            controller.FixedStep();
            Assert.AreEqual(1, ends.Count);
            Assert.AreEqual(LoopEndReason.Manual, ends[0].reason);
            Assert.IsTrue(ends[0].echoCreated);
            Assert.AreEqual(2, controller.LoopNumber);
            Assert.AreEqual(31, controller.Echoes[0].Count, "30 steps + the final state.");
        }

        [Test]
        public void DeathEndRecordsTheFinalPosition()
        {
            Create();
            Steps(30);
            var deathPosition = source.Position;
            controller.EndLoop(LoopEndReason.Death);
            controller.EndLoop(LoopEndReason.Manual); // first request wins
            controller.FixedStep();

            Assert.AreEqual(1, ends.Count);
            Assert.AreEqual(LoopEndReason.Death, ends[0].reason);
            var echo = controller.Echoes[0];
            Assert.AreEqual(deathPosition, echo[echo.Count - 1].Position);
        }

        [Test]
        public void FifthLoopWithMaxFourCreatesNoEchoAndKeepsTheOldest()
        {
            Create(maxEchoes: 4);
            PlayLoop(LoopEndReason.Timeout);
            var oldest = controller.Echoes[0];
            var oldestFirstFrame = oldest[1];
            PlayLoop(LoopEndReason.Manual);
            PlayLoop(LoopEndReason.Death);
            PlayLoop(LoopEndReason.Manual, 40);
            Assert.AreEqual(4, controller.EchoesUsed);

            PlayLoop(LoopEndReason.Manual, 45);
            Assert.AreEqual(5, ends.Count);
            Assert.IsFalse(ends[4].echoCreated);
            Assert.AreEqual(LoopEndReason.Manual, ends[4].reason);
            Assert.AreEqual(4, controller.EchoesUsed);
            Assert.AreSame(oldest, controller.Echoes[0], "The oldest echo is not replaced.");
            Assert.AreEqual(oldestFirstFrame, controller.Echoes[0][1]);
            Assert.AreEqual(6, controller.LoopNumber, "The room still resets into a new loop.");

            PlayLoop(LoopEndReason.Timeout);
            Assert.IsFalse(ends[5].echoCreated);
            Assert.AreEqual(4, controller.EchoesUsed);
        }

        [Test]
        public void EchoesKeepTheLoopTheyWereRecordedIn()
        {
            Create();
            PlayLoop(LoopEndReason.Manual);
            PlayLoop(LoopEndReason.Manual);
            Assert.AreEqual(1, controller.Echoes[0].RecordedInLoop);
            Assert.AreEqual(2, controller.Echoes[1].RecordedInLoop);
        }

        [Test]
        public void ClearEchoesRestartsAtLoopOneWithNoEchoes()
        {
            Create();
            PlayLoop(LoopEndReason.Manual);
            PlayLoop(LoopEndReason.Timeout);
            Steps(5);
            Assert.AreEqual(2, controller.EchoesUsed);

            controller.ClearEchoes();
            Assert.AreEqual(1, clears);
            Assert.AreEqual(1, controller.LoopNumber);
            Assert.AreEqual(0, controller.Step);
            Assert.AreEqual(0, controller.EchoesUsed);
            Assert.AreEqual(0, controller.CurrentRecording.Count);
            Assert.AreEqual(2, ends.Count, "Clearing is not a loop end.");

            PlayLoop(LoopEndReason.Manual);
            Assert.AreEqual(1, controller.EchoesUsed);
            Assert.AreEqual(2, controller.LoopNumber);
        }

        [Test]
        public void ClearEchoesDropsAPendingEnd()
        {
            Create();
            Steps(3);
            controller.EndLoop(LoopEndReason.Death);
            controller.ClearEchoes();
            controller.FixedStep();
            Assert.AreEqual(0, ends.Count);
            Assert.AreEqual(1, controller.LoopNumber);
        }

        [Test]
        public void RecordingsAreReusedAcrossManyLoopsAndClears()
        {
            Create(seconds: 0.2f, maxEchoes: 2);
            var seen = new HashSet<object>();
            for (int round = 0; round < 5; round++)
            {
                for (int loop = 0; loop < 4; loop++)
                {
                    seen.Add(controller.CurrentRecording);
                    PlayLoop(LoopEndReason.Timeout);
                }
                controller.ClearEchoes();
            }
            Assert.LessOrEqual(seen.Count, 3, "Only max echoes + 1 recordings ever exist.");
        }

        [Test]
        public void ZeroMaxEchoesNeverCreatesEchoes()
        {
            Create(maxEchoes: 0);
            PlayLoop(LoopEndReason.Manual);
            PlayLoop(LoopEndReason.Timeout);
            Assert.AreEqual(0, controller.EchoesUsed);
            Assert.IsFalse(ends[0].echoCreated);
        }

        [Test]
        public void StopHaltsStepping()
        {
            Create();
            Steps(5);
            controller.Stop();
            controller.EndLoop(LoopEndReason.Manual);
            Steps(100);
            Assert.AreEqual(5, controller.Step);
            Assert.AreEqual(0, ends.Count);
        }

        [Test]
        public void StoppingFromLoopEndedDoesNotStartANewLoop()
        {
            Create();
            controller.LoopEnded += (_, __) => controller.Stop();
            PlayLoop(LoopEndReason.Manual);
            Assert.IsFalse(controller.IsRunning);
            Assert.AreEqual(1, controller.LoopNumber);
            Assert.AreEqual(1, controller.EchoesUsed);
        }

        [Test]
        public void MinimumLoopIsHalfASecond()
        {
            Assert.AreEqual(0.5f, LoopController.MinLoopSeconds);
            Create();
            Assert.AreEqual(25, controller.MinLoopSteps);
        }

        [TestCase(LoopEndReason.Manual)]
        [TestCase(LoopEndReason.Death)]
        public void LoopEndedAtStep3CreatesNoEchoAndUsesNoneUp(LoopEndReason reason)
        {
            Create();
            PlayLoop(LoopEndReason.Manual, 30); // one real echo first
            Assert.AreEqual(1, controller.EchoesUsed);

            PlayLoop(reason, 3);
            Assert.AreEqual(2, ends.Count);
            Assert.AreEqual(reason, ends[1].reason);
            Assert.IsFalse(ends[1].echoCreated);
            Assert.AreEqual(1, controller.EchoesUsed);
            Assert.AreEqual(3, controller.LoopNumber, "The room still resets into a new loop.");
            Assert.AreEqual(1, controller.CurrentRecording.Count, "The recording is reused for the new loop.");
        }

        [Test]
        public void LoopEndedAtStep24CreatesNoEcho()
        {
            Create();
            PlayLoop(LoopEndReason.Manual, 24);
            Assert.IsFalse(ends[0].echoCreated);
            Assert.AreEqual(0, controller.EchoesUsed);
        }

        [Test]
        public void LoopEndedAtStep25CreatesAnEcho()
        {
            Create();
            PlayLoop(LoopEndReason.Manual, 25);
            Assert.IsTrue(ends[0].echoCreated);
            Assert.AreEqual(1, controller.EchoesUsed);
            Assert.AreEqual(26, controller.Echoes[0].Count, "25 steps + the final state.");
        }

        [Test]
        public void ShortLoopsStillUseTheLimitOnlyWhenLongEnough()
        {
            Create(maxEchoes: 1);
            PlayLoop(LoopEndReason.Manual, 3);
            PlayLoop(LoopEndReason.Death, 10);
            Assert.AreEqual(0, controller.EchoesUsed);
            PlayLoop(LoopEndReason.Manual, 25);
            Assert.AreEqual(1, controller.EchoesUsed, "Short loops did not use up the only echo.");
        }

        [Test]
        public void TimeoutOfALoopShorterThanTheMinimumStillCreatesAnEcho()
        {
            Create(seconds: 0.2f); // 10 steps
            Assert.AreEqual(10, controller.MinLoopSteps);
            PlayLoop(LoopEndReason.Timeout);
            Assert.IsTrue(ends[0].echoCreated);
        }

        [Test]
        public void InvalidSettingsThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LoopController(0f, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LoopController(15f, -1));
        }
    }
}
