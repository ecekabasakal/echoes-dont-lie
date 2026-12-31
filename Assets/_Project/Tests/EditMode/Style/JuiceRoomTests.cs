using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Recording;
using Echoes.Style;
using Echoes.Tests.Narrator;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    // Room juice (2026-12-28): plate press specks and the lie-caught pulse, on the narrator test room.
    public class JuiceRoomTests
    {
        GameObject root;
        LoadedRoom room;
        RoomNarration narration;
        GameJuice juice;
        CameraShake shake;
        EchoSpawner spawner;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("JuiceRoomTests");
            room = LevelLoader.Build(NarratorRoomFixture.Definition(), root.transform, null);
            var queue = new NarratorQueue();
            narration = new RoomNarration(NarratorRoomFixture.Scripts().Get("Narrator_T"), queue, new LieLedger());
            narration.Begin();
            spawner = NarratorRoomFixture.Spawner(root.transform, NarratorRoomFixture.PlateCenter);
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(root.transform);
            var cam = camGo.AddComponent<Camera>();
            shake = CameraShake.For(cam);
            juice = root.AddComponent<GameJuice>();
            juice.Bind(null, null, () => cam, () => false);
            juice.BindRoom(room, narration);
        }

        [TearDown]
        public void TearDown()
        {
            juice.UnbindRoom();
            room.Unload();
            Object.DestroyImmediate(root);
        }

        void Press() => room.Plates[0].Refresh(new List<Collider2D> { spawner.GetActive(0).GetComponent<BoxCollider2D>() });

        [Test]
        public void PlatePress_PuffsTwoSpecks_ReleaseNone()
        {
            Press();
            Assert.AreEqual(GameJuice.PlateSpecks, juice.Particles.ActiveCount);
            room.Plates[0].Refresh(new List<Collider2D>());
            Assert.AreEqual(GameJuice.PlateSpecks, juice.Particles.ActiveCount, "no specks on release");
            Assert.AreEqual(0, juice.Pulse.StartedCount, "a press is not a caught lie");
        }

        [Test]
        public void LieCaught_PulsesOncePerCatch_WithShakeAndSpecks()
        {
            Press();
            juice.Particles.Clear();
            Assert.AreEqual(1, narration.EchoTouched(LieSubjects.Plate));
            Assert.AreEqual(1, juice.LieCaughtCount);
            Assert.AreEqual(1, juice.Pulse.StartedCount, "one outline: the room has one plate");
            Assert.AreEqual(1, juice.Pulse.ActiveCount);
            Assert.That(juice.Particles.ActiveCount, Is.InRange(1, GameJuice.LieCaughtSpecks));
            Assert.IsTrue(juice.Pulse.IsPulsing(room.Plates[0].transform));
            Assert.IsTrue(shake.IsShaking);
            Assert.LessOrEqual(Mathf.Abs(shake.OffsetPx.x), GameJuice.LieCaughtShakePx);

            Assert.AreEqual(0, narration.EchoTouched(LieSubjects.Plate), "already caught");
            Assert.AreEqual(1, juice.LieCaughtCount, "no second pulse for the same lie");
            Assert.AreEqual(1, juice.Pulse.StartedCount);

            juice.Pulse.Tick(LiePulse.Seconds * 0.5f);
            Assert.AreEqual(1, juice.Pulse.ActiveCount, "still pulsing halfway");
            juice.Pulse.Tick(LiePulse.Seconds);
            Assert.AreEqual(0, juice.Pulse.ActiveCount, "gone after the pulse");
            foreach (var r in juice.Pulse.GetComponentsInChildren<SpriteRenderer>(true)) Assert.IsFalse(r.enabled);
        }

        [Test]
        public void LieCaught_OutlinesItsSubject_OutsideItsBox()
        {
            narration.EchoTouched(LieSubjects.Spikes);
            Assert.AreEqual(1, juice.Pulse.StartedCount);
            var targets = new List<Transform>();
            var rects = new List<Rect>();
            GameJuice.FindSubjects(room, LieSubjects.Spikes, targets, rects);
            Assert.AreEqual(1, rects.Count);
            var hazardBox = room.Hazards.Find(h => h.Visual == HazardVisual.Spikes).GetComponent<BoxCollider2D>();
            Assert.AreSame(hazardBox.transform, targets[0]);

            var strips = System.Array.FindAll(juice.Pulse.GetComponentsInChildren<SpriteRenderer>(), r => r.enabled);
            Assert.AreEqual(4, strips.Length, "four strips, one outline");
            var outline = strips[0].bounds;
            foreach (var s in strips) outline.Encapsulate(s.bounds);
            Assert.Less(outline.min.x, rects[0].xMin);
            Assert.Greater(outline.max.x, rects[0].xMax);
            Assert.Less(outline.min.y, rects[0].yMin);
            Assert.Greater(outline.max.y, rects[0].yMax);
            foreach (var s in strips) Assert.AreEqual(Color.white, new Color(s.color.r, s.color.g, s.color.b), "white only");
        }

        [Test]
        public void LieCaught_EverySubjectFindsItsObjects()
        {
            var targets = new List<Transform>();
            var rects = new List<Rect>();
            foreach (var subject in new[] { LieSubjects.Plate, LieSubjects.StripedFloor, LieSubjects.Spikes, LieSubjects.FakeExit })
            {
                GameJuice.FindSubjects(room, subject, targets, rects);
                Assert.AreEqual(1, rects.Count, subject);
                Assert.Greater(rects[0].width, 0f, subject);
            }
            GameJuice.FindSubjects(room, LieSubjects.Exit, targets, rects);
            Assert.AreEqual(0, rects.Count, "the real exit is never a caught lie");
        }

        [Test]
        public void NothingWhileBlocked_AndUnbindStopsListening()
        {
            bool blocked = true;
            juice.Bind(null, null, () => null, () => blocked);
            Press();
            narration.EchoTouched(LieSubjects.Plate);
            Assert.AreEqual(0, juice.Particles.ActiveCount);
            Assert.AreEqual(0, juice.Pulse.StartedCount);

            blocked = false;
            juice.UnbindRoom();
            narration.EchoTouched(LieSubjects.Spikes);
            Assert.AreEqual(0, juice.Pulse.StartedCount);
        }

        LoopManager RunningLoop()
        {
            var loop = new GameObject("Loop").AddComponent<LoopManager>();
            loop.transform.SetParent(root.transform);
            loop.Controller.Configure(10f, 2);
            loop.Controller.Begin();
            juice.Bind(null, loop, () => shake.GetComponent<Camera>(), () => false);
            return loop;
        }

        [Test]
        public void ClearEchoes_ClearsSpecksPulsesAndShake()
        {
            var loop = RunningLoop();
            Press();
            narration.EchoTouched(LieSubjects.Plate);
            Assert.Greater(juice.Particles.ActiveCount, 0);
            Assert.AreEqual(1, juice.Pulse.ActiveCount);
            Assert.IsTrue(shake.IsShaking);

            loop.ClearEchoes();
            Assert.AreEqual(0, juice.Particles.ActiveCount);
            Assert.AreEqual(0, juice.Pulse.ActiveCount);
            Assert.IsFalse(shake.IsShaking);
            foreach (var r in juice.Particles.GetComponentsInChildren<SpriteRenderer>()) Assert.IsFalse(r.enabled, "speck");
            foreach (var r in juice.Pulse.GetComponentsInChildren<SpriteRenderer>()) Assert.IsFalse(r.enabled, "outline");
        }

        [Test]
        public void NewLoop_LetsPulsesAndSpecksPlayOut()
        {
            var loop = RunningLoop();
            narration.EchoTouched(LieSubjects.Spikes);
            int specks = juice.Particles.ActiveCount;
            Assert.Greater(specks, 0);
            Assert.AreEqual(1, juice.Pulse.ActiveCount);

            loop.EndLoop(LoopEndReason.Death);
            loop.Controller.FixedStep(); // the loop ends and the next one starts
            Assert.AreEqual(2, loop.LoopNumber);
            Assert.AreEqual(1, juice.Pulse.ActiveCount, "a lie caught on the last step is still seen");
            Assert.AreEqual(specks, juice.Particles.ActiveCount, "a death's dissolve still plays over the respawn");
            juice.Pulse.Tick(LiePulse.Seconds);
            Assert.AreEqual(0, juice.Pulse.ActiveCount, "and ends on its own");
        }
    }
}
