using System.Collections.Generic;
using Echoes.Loop;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;

namespace Echoes.Tests
{
    public class ReplayDeterminismTests
    {
        GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        // Records one loop through the real LoopController, the way LoopManager drives it:
        // FixedStep() then one "physics step" (source.Advance()).
        static (LoopController controller, List<Vector2> playerAfterStep) RecordOneLoop(float seconds)
        {
            var source = new TestRecordSource(new Vector2(1f, 0f));
            var controller = new LoopController(seconds, 4, 50f) { RecordSource = source };
            controller.LoopStarted += () => source.Reset(new Vector2(1f, 0f));
            var playerAfterStep = new List<Vector2>();
            bool ended = false;
            controller.LoopEnded += (_, __) => ended = true;
            controller.Begin();
            while (true)
            {
                controller.FixedStep();
                if (ended) break;
                source.Advance();
                playerAfterStep.Add(source.Position);
            }
            return (controller, playerAfterStep);
        }

        [Test]
        public void RecordedFramesMatchThePlayerAtEveryStep()
        {
            var (controller, playerAfterStep) = RecordOneLoop(1f);
            var recording = controller.Echoes[0];

            Assert.AreEqual(controller.StepsPerLoop, playerAfterStep.Count);
            Assert.AreEqual(controller.StepsPerLoop + 1, recording.Count);
            Assert.AreEqual(new Vector2(1f, 0f), recording[0].Position);
            for (int k = 0; k < playerAfterStep.Count; k++)
                Assert.AreEqual(playerAfterStep[k], recording[k + 1].Position, $"frame {k + 1}");
        }

        [Test]
        public void ReplayTargetsMatchThePlayerAfterEachPhysicsStep()
        {
            var (controller, playerAfterStep) = RecordOneLoop(1f);
            var recording = controller.Echoes[0];
            for (int step = 0; step < playerAfterStep.Count; step++)
                Assert.AreEqual(playerAfterStep[step], recording[EchoRecording.ReplayIndex(step, recording.Count)].Position, $"step {step}");
        }

        [Test]
        public void SameInputGivesIdenticalRecordings()
        {
            var a = RecordOneLoop(2f).controller.Echoes[0];
            var b = RecordOneLoop(2f).controller.Echoes[0];
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i], b[i], $"frame {i}");
        }

        [Test]
        public void EchoReplayIsIdenticalOnEveryRun()
        {
            var (controller, playerAfterStep) = RecordOneLoop(1f);
            var recording = controller.Echoes[0];

            root = new GameObject("ReplayTest");
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(Vector2.one, Vector2.zero, 0.1f);
            echo.Bind(recording, 0);

            int steps = controller.StepsPerLoop + 20; // past the end: frozen on the last frame
            var firstRun = new Vector2[steps];
            for (int run = 0; run < 2; run++)
            {
                echo.ResetToLoopStart();
                Assert.AreEqual(recording[0].Position, echo.TargetPosition);
                for (int step = 0; step < steps; step++)
                {
                    echo.ReplayStep(step);
                    if (run == 0)
                    {
                        firstRun[step] = echo.TargetPosition;
                        var expected = step < playerAfterStep.Count ? playerAfterStep[step] : recording[recording.Count - 1].Position;
                        Assert.AreEqual(expected, echo.TargetPosition, $"step {step}");
                    }
                    else
                    {
                        Assert.AreEqual(firstRun[step], echo.TargetPosition, $"run 2, step {step}");
                    }
                }
            }
            Assert.AreEqual(recording.Count - 1, echo.FrameIndex, "Frozen on the last frame.");
        }

        [Test]
        public void SteppingAndEndingLoopsDoesNotAllocate()
        {
            var source = new TestRecordSource(Vector2.zero);
            var controller = new LoopController(0.5f, 2, 50f) { RecordSource = source };
            controller.Begin();
            for (int i = 0; i < 27; i++) controller.FixedStep(); // warm up: one full loop incl. its end (1 echo)

            // 4 more loop ends: the second echo, then the limit, then recording reuse.
            Assert.That(() =>
            {
                for (int i = 0; i < 4 * 26; i++)
                {
                    controller.FixedStep();
                    source.Advance();
                }
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            Assert.AreEqual(2, controller.EchoesUsed);
        }
    }
}
