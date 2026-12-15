using System;
using System.Collections.Generic;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Object = UnityEngine.Object;

namespace Echoes.Tests
{
    // Forged echo (memory lie, room 3-2): scripted deviation at replay time, the tell, and the events the
    // lie tracker uses.
    public class ForgedEchoTests
    {
        const float Hz = 50f;
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("ForgedEchoTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        // Walks right for a while, then stands still (e.g. on a plate) until the end.
        static EchoRecording MakeRecording(int frames, int loop = 1)
        {
            var recording = new EchoRecording(frames);
            for (int i = 0; i < frames; i++)
                recording.TryAdd(new EchoFrame(new Vector2(Mathf.Min(i, 100) * 0.05f, 1.5f), true, EchoAnimState.Run, EchoEvents.None));
            recording.RecordedInLoop = loop;
            return recording;
        }

        Echo MakeEcho()
        {
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(new Vector2(0.8f, 1f), Vector2.zero, 0.1f);
            return echo;
        }

        // ---------- ForgedDeviation (pure) ----------

        [Test]
        public void StepOff_RampsAtWalkingSpeedThenHolds()
        {
            var d = new ForgedDeviation(2, 100, -1f, Hz);
            Assert.AreEqual(9, d.WalkSteps, "1 tile at 6 tiles/s at 50 Hz");
            Assert.AreEqual(0f, d.OffsetAt(0));
            Assert.AreEqual(0f, d.OffsetAt(99));
            Assert.AreEqual(-1f / 9f, d.OffsetAt(100), 1e-6f);
            Assert.AreEqual(-1f, d.OffsetAt(108), 1e-6f);
            Assert.AreEqual(-1f, d.OffsetAt(10000));
            Assert.IsFalse(d.IsWalking(99));
            Assert.IsTrue(d.IsWalking(100));
            Assert.IsTrue(d.IsWalking(108));
            Assert.IsFalse(d.IsWalking(109));
            Assert.IsFalse(d.FacingRightWhileWalking);

            for (int s = 100; s < 109; s++)
                Assert.Less(Mathf.Abs(d.OffsetAt(s) - d.OffsetAt(s - 1)), ForgedDeviation.WalkSpeed / Hz + 1e-5f, "never faster than walking");
        }

        [Test]
        public void StepForSeconds_RoundsToTheNearestStep()
        {
            Assert.AreEqual(325, ForgedDeviation.StepForSeconds(6.5f, Hz));
            Assert.AreEqual(0, ForgedDeviation.StepForSeconds(0f, Hz));
            Assert.AreEqual(51, ForgedDeviation.StepForSeconds(1.02f, Hz));
        }

        [Test]
        public void Constructor_RejectsBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForgedDeviation(0, 0, 1f, Hz));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForgedDeviation(1, -1, 1f, Hz));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForgedDeviation(1, 0, 0f, Hz));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForgedDeviation(1, 0, float.NaN, Hz));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ForgedDeviation(1, 0, 1f, 0f));
        }

        [Test]
        public void Tell_OneGlitchStepEveryTwoSeconds_OnAFixedSchedule()
        {
            Assert.AreEqual(2f, ForgedDeviation.GlitchPeriodSteps / Hz, 1e-6f, "~2 s");
            var glitches = new List<int>();
            for (int s = 0; s < 750; s++)
                if (ForgedDeviation.IsGlitchStep(s)) glitches.Add(s);
            CollectionAssert.AreEqual(new[] { 50, 150, 250, 350, 450, 550, 650 }, glitches);
            Assert.IsFalse(ForgedDeviation.IsGlitchStep(-50));
            Assert.AreEqual(new Vector2Int(1, 0), ForgedDeviation.DitherOffset);
        }

        // ---------- Echo replay ----------

        [Test]
        public void ForgedReplay_IsDeterministic_AndLeavesTheRecordingUntouched()
        {
            var recording = MakeRecording(400);
            var before = new EchoFrame[recording.Count];
            for (int i = 0; i < recording.Count; i++) before[i] = recording[i];

            var deviation = new ForgedDeviation(1, 200, -1.5f, Hz);
            var echo = MakeEcho();
            echo.Bind(recording, 0);
            echo.SetForgery(deviation);
            Assert.IsTrue(echo.IsForged);

            const int steps = 500; // past the end of the recording: frozen, still offset
            var firstTargets = new Vector2[steps];
            var firstGlitch = new bool[steps];
            for (int run = 0; run < 2; run++)
            {
                echo.ResetToLoopStart();
                Assert.IsFalse(echo.TellGlitchVisible);
                for (int step = 0; step < steps; step++)
                {
                    echo.ReplayStep(step);
                    echo.AdvanceGlitchFrame(); // one rendered frame per fixed step
                    int index = EchoRecording.ReplayIndex(step, recording.Count);
                    var expected = recording[index].Position + new Vector2(deviation.OffsetAt(index - 1), 0f);
                    if (run == 0)
                    {
                        Assert.AreEqual(expected, echo.TargetPosition, $"step {step}");
                        Assert.AreEqual(ForgedDeviation.IsGlitchStep(step), echo.TellGlitchVisible, $"glitch at step {step}");
                        firstTargets[step] = echo.TargetPosition;
                        firstGlitch[step] = echo.TellGlitchVisible;
                    }
                    else
                    {
                        Assert.AreEqual(firstTargets[step], echo.TargetPosition, $"run 2, step {step}");
                        Assert.AreEqual(firstGlitch[step], echo.TellGlitchVisible, $"run 2, glitch at step {step}");
                    }
                }
            }

            for (int i = 0; i < recording.Count; i++)
                Assert.AreEqual(before[i], recording[i], $"frame {i} unchanged");
        }

        [Test]
        public void ForgedEcho_FacesTheWayItWalks_AndGlitchesOnlyItsVisual()
        {
            var echo = MakeEcho();
            echo.Bind(MakeRecording(400), 0);
            echo.SetForgery(new ForgedDeviation(1, 200, -1f, Hz));
            echo.ResetToLoopStart();
            var visual = echo.Visual.transform;
            var head = echo.transform.Find("Head");
            Vector2 headLocal = head.localPosition;

            for (int step = 0; step <= 200; step++) echo.ReplayStep(step);
            Assert.IsTrue(echo.Visual.flipX, "walking left");

            echo.ResetToLoopStart();
            for (int step = 0; step <= 50; step++) echo.ReplayStep(step);
            Assert.IsTrue(echo.TellGlitchVisible);
            Assert.AreEqual(ForgedDeviation.GlitchShift, visual.localPosition.x, 1e-6f);
            Assert.AreEqual(headLocal, (Vector2)head.localPosition, "the head (and body) never jitter");
            echo.AdvanceGlitchFrame(); // rendered
            echo.ReplayStep(51);
            echo.AdvanceGlitchFrame();
            Assert.IsFalse(echo.TellGlitchVisible);
            Assert.AreEqual(0f, visual.localPosition.x, 1e-6f);
        }

        Echo MakeForgedEcho(int frames, int startStep, float dx)
        {
            var echo = MakeEcho();
            echo.Bind(MakeRecording(frames), 0);
            echo.SetForgery(new ForgedDeviation(1, startStep, dx, Hz));
            echo.ResetToLoopStart();
            return echo;
        }

        [Test]
        public void Glitch_StaysForAtLeastOneRenderedFrame_BelowFiftyFps()
        {
            var echo = MakeForgedEcho(400, 300, 1f);
            for (int step = 0; step < 50; step++) { echo.ReplayStep(step); echo.AdvanceGlitchFrame(); }
            Assert.IsFalse(echo.TellGlitchVisible);

            // A slow frame: three fixed steps (50..52) run before it renders.
            echo.ReplayStep(50);
            echo.ReplayStep(51);
            echo.ReplayStep(52);
            Assert.IsTrue(echo.TellGlitchVisible, "not cleared by later steps of the same frame");
            echo.AdvanceGlitchFrame();
            Assert.IsTrue(echo.TellGlitchVisible, "this frame renders the glitch");

            echo.ReplayStep(53);
            echo.AdvanceGlitchFrame();
            Assert.IsFalse(echo.TellGlitchVisible, "cleared on the next frame");
        }

        [Test]
        public void Glitch_StaysForAFullFixedStep_AtHighFrameRates()
        {
            var echo = MakeForgedEcho(400, 300, 1f);
            for (int step = 0; step <= 50; step++) echo.ReplayStep(step);
            for (int frame = 0; frame < 3; frame++)
            {
                echo.AdvanceGlitchFrame(); // frames with no fixed step in between
                Assert.IsTrue(echo.TellGlitchVisible, $"frame {frame}");
            }
            echo.ReplayStep(51);
            echo.AdvanceGlitchFrame();
            Assert.IsFalse(echo.TellGlitchVisible);
        }

        [Test]
        public void FrozenEcho_StaysFrozen_MidWalk()
        {
            // 205 frames: the last target is frame 204, reached at step 203, three steps into the walk.
            var echo = MakeForgedEcho(205, 200, -1f);
            var recording = echo.Recording;
            var deviation = echo.Forgery;
            Vector2 frozenAt = recording[204].Position + new Vector2(deviation.OffsetAt(203), 0f);
            Assert.AreNotEqual(0f, deviation.OffsetAt(203));
            Assert.AreNotEqual(deviation.OffsetX, deviation.OffsetAt(203), "stopped mid-walk");

            for (int step = 0; step < 600; step++)
            {
                echo.ReplayStep(step);
                if (step >= 203) Assert.AreEqual(frozenAt, echo.TargetPosition, $"step {step}");
            }
        }

        [Test]
        public void FrozenEcho_RecordingEndsBeforeTheStepOff_NeverDeviates()
        {
            var echo = MakeForgedEcho(150, 200, -1f);
            for (int step = 0; step < 600; step++) echo.ReplayStep(step);
            Assert.AreEqual(echo.Recording[149].Position, echo.TargetPosition);
        }

        [Test]
        public void FrozenEcho_AfterTheStepOff_KeepsItsFullOffset()
        {
            var echo = MakeForgedEcho(300, 200, 2f);
            for (int step = 0; step < 600; step++) echo.ReplayStep(step);
            Assert.AreEqual(echo.Recording[299].Position + new Vector2(2f, 0f), echo.TargetPosition);
        }

        [Test]
        public void KillOrRemovingTheForgery_ClearsTheGlitch()
        {
            var echo = MakeEcho();
            echo.Bind(MakeRecording(100), 0);
            echo.SetForgery(new ForgedDeviation(1, 10, 1f, Hz));
            echo.ResetToLoopStart();
            for (int step = 0; step <= 50; step++) echo.ReplayStep(step);
            Assert.IsTrue(echo.TellGlitchVisible);
            echo.Kill();
            Assert.IsFalse(echo.TellGlitchVisible);

            echo.ResetToLoopStart();
            for (int step = 0; step <= 50; step++) echo.ReplayStep(step);
            echo.SetForgery(null);
            Assert.IsFalse(echo.IsForged);
            Assert.IsFalse(echo.TellGlitchVisible);

            echo.ResetToLoopStart();
            for (int step = 0; step < 60; step++) echo.ReplayStep(step);
            Assert.AreEqual(MakeRecording(100)[60].Position, echo.TargetPosition, "a normal echo again");
        }

        [Test]
        public void ForgedReplay_DoesNotAllocate()
        {
            var echo = MakeEcho();
            echo.Bind(MakeRecording(400), 0);
            echo.SetForgery(new ForgedDeviation(1, 100, 1f, Hz));
            echo.ResetToLoopStart();
            echo.ReplayStep(0); // warm up

            Assert.That(() =>
            {
                for (int step = 1; step < 400; step++)
                {
                    echo.ReplayStep(step);
                    echo.AdvanceGlitchFrame();
                }
                echo.ResetToLoopStart();
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        // ---------- EchoSpawner ----------

        [Test]
        public void Spawner_ForgesTheNthEchoOnly()
        {
            var spawner = root.AddComponent<EchoSpawner>();
            var deviation = new ForgedDeviation(2, 10, 1f, Hz);
            spawner.SetForgeries(new[] { deviation });

            spawner.Sync(new List<EchoRecording> { MakeRecording(50, 1) }, 2);
            Assert.IsFalse(spawner.GetActive(0).IsForged, "only one echo so far");

            var recordings = new List<EchoRecording> { MakeRecording(50, 1), MakeRecording(50, 2), MakeRecording(50, 3) };
            spawner.Sync(recordings, 4);
            Assert.IsFalse(spawner.GetActive(0).IsForged);
            Assert.AreSame(deviation, spawner.GetActive(1).Forgery);
            Assert.IsFalse(spawner.GetActive(2).IsForged);

            spawner.SetForgeries(null);
            spawner.Sync(recordings, 4);
            Assert.IsFalse(spawner.GetActive(1).IsForged);
        }

        // ---------- ForgedEchoModifier ----------

        sealed class Rig
        {
            public EchoSpawner Spawner;
            public ForgedEchoModifier Modifier;
            public PressurePlate Plate;
            public ForgedDeviation Deviation;
            public readonly List<Collider2D> OnPlate = new List<Collider2D>(4);
            public int SteppedOff, Covered;
            public PressurePlate SteppedOffPlate, CoveredPlate;
            public Echo CoveredBy;

            public Echo Forged => Spawner.GetActive(1);
            public Echo Other => Spawner.GetActive(0);
            public Collider2D Body(Echo e) => e.GetComponent<BoxCollider2D>();

            // One fixed step in LoopManager order: echoes replay, the modifier looks, then the plate counts
            // the bodies listed in OnPlate (stand-in for the physics overlap).
            public void Step(int step)
            {
                Spawner.ApplyStep(step);
                Modifier.ApplyStep(step);
                Plate.Refresh(OnPlate);
            }
        }

        Rig MakeRig(int startStep)
        {
            var rig = new Rig();
            rig.Spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            rig.Spawner.transform.SetParent(root.transform);
            rig.Plate = new GameObject("Plate").AddComponent<PressurePlate>();
            rig.Plate.transform.SetParent(root.transform);
            rig.Plate.Build(Vector2.one);
            rig.Deviation = new ForgedDeviation(2, startStep, -1f, Hz);

            rig.Modifier = new GameObject("Forged").AddComponent<ForgedEchoModifier>();
            rig.Modifier.transform.SetParent(root.transform);
            rig.Modifier.Bind(null, rig.Spawner, new[] { rig.Deviation }, new[] { rig.Plate });
            rig.Modifier.SteppedOff += (e, p) => { rig.SteppedOff++; rig.SteppedOffPlate = p; };
            rig.Modifier.LeftPlateCovered += (e, p, other) => { rig.Covered++; rig.CoveredPlate = p; rig.CoveredBy = other; };

            rig.Spawner.Sync(new List<EchoRecording> { MakeRecording(400, 1), MakeRecording(400, 2) }, 3);
            rig.Modifier.ResetForLoop();
            rig.Plate.ResetToLoopStart();
            return rig;
        }

        [Test]
        public void Modifier_SteppedOff_ReportsThePlateItLeft()
        {
            var rig = MakeRig(20);
            Assert.IsTrue(rig.Forged.IsForged);
            rig.OnPlate.Add(rig.Body(rig.Forged));
            for (int step = 0; step < 20; step++) rig.Step(step);
            Assert.AreEqual(0, rig.SteppedOff);

            rig.Step(20);
            Assert.AreEqual(1, rig.SteppedOff);
            Assert.AreSame(rig.Plate, rig.SteppedOffPlate);
            Assert.AreSame(rig.Forged, rig.Modifier.SteppedOffEcho(0));
            Assert.AreSame(rig.Plate, rig.Modifier.LeftPlate(0));

            for (int step = 21; step < 100; step++) rig.Step(step);
            Assert.AreEqual(1, rig.SteppedOff, "once per loop");
        }

        [Test]
        public void Modifier_Caught_WhenAnotherEchoStandsOnTheLeftPlate()
        {
            var rig = MakeRig(20);
            rig.OnPlate.Add(rig.Body(rig.Forged));
            rig.OnPlate.Add(rig.Body(rig.Other)); // both on the plate before the step-off
            for (int step = 0; step <= 25; step++) rig.Step(step);
            Assert.AreEqual(1, rig.SteppedOff);
            Assert.AreEqual(0, rig.Covered, "the forged echo is still on the plate");

            rig.OnPlate.Remove(rig.Body(rig.Forged)); // it has walked off
            rig.Step(26); // plate now: other only
            rig.Step(27);
            Assert.AreEqual(1, rig.Covered);
            Assert.AreSame(rig.Plate, rig.CoveredPlate);
            Assert.AreSame(rig.Other, rig.CoveredBy);
            Assert.IsTrue(rig.Modifier.IsLeftPlateCovered(0));

            for (int step = 28; step < 60; step++) rig.Step(step);
            Assert.AreEqual(1, rig.Covered, "once per loop");

            rig.Modifier.ResetForLoop();
            Assert.IsFalse(rig.Modifier.IsLeftPlateCovered(0));
            Assert.IsNull(rig.Modifier.SteppedOffEcho(0));
        }

        [Test]
        public void Modifier_NotCaught_WhenNobodyTakesThePlate()
        {
            var rig = MakeRig(20);
            rig.OnPlate.Add(rig.Body(rig.Forged));
            for (int step = 0; step <= 21; step++) rig.Step(step);
            rig.OnPlate.Clear();
            for (int step = 22; step < 200; step++) rig.Step(step);
            Assert.AreEqual(1, rig.SteppedOff);
            Assert.AreEqual(0, rig.Covered);
        }

        [Test]
        public void Modifier_OffAPlate_ReportsNullPlate_AndNeverCaught()
        {
            var rig = MakeRig(20);
            rig.OnPlate.Add(rig.Body(rig.Other));
            for (int step = 0; step < 100; step++) rig.Step(step);
            Assert.AreEqual(1, rig.SteppedOff);
            Assert.IsNull(rig.SteppedOffPlate);
            Assert.AreEqual(0, rig.Covered);
        }

        [Test]
        public void Modifier_DeadForgedEcho_DoesNotStepOff()
        {
            var rig = MakeRig(20);
            for (int step = 0; step < 10; step++) rig.Step(step);
            rig.Forged.Kill();
            for (int step = 10; step < 100; step++) rig.Step(step);
            Assert.AreEqual(0, rig.SteppedOff);
        }

        [Test]
        public void Modifier_FrozenBeforeTheStartStep_DoesNotStepOff()
        {
            var rig = MakeRig(450); // recordings have 400 frames
            rig.OnPlate.Add(rig.Body(rig.Forged));
            for (int step = 0; step < 600; step++) rig.Step(step);
            Assert.AreEqual(0, rig.SteppedOff);
        }

        [Test]
        public void Modifier_Unbind_RemovesTheForgery()
        {
            var rig = MakeRig(20);
            Assert.AreSame(rig.Deviation, rig.Spawner.ForgeryFor(2));
            rig.Modifier.Unbind();
            Assert.IsNull(rig.Spawner.ForgeryFor(2));
            Assert.IsFalse(rig.Modifier.IsBound);
        }
    }
}
