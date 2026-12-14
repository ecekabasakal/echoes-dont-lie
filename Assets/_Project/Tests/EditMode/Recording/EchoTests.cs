using System.Collections.Generic;
using Echoes.Core;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class EchoTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("EchoTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static EchoRecording MakeRecording(int frames, int loop = 1)
        {
            var recording = new EchoRecording(frames);
            for (int i = 0; i < frames; i++)
                recording.TryAdd(new EchoFrame(new Vector2(i, 2f * i), i % 2 == 0, EchoAnimState.Run, EchoEvents.None));
            recording.RecordedInLoop = loop;
            return recording;
        }

        Echo MakeEcho()
        {
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(new Vector2(0.8f, 1.2f), Vector2.zero, 0.1f);
            return echo;
        }

        [Test]
        public void BuildSetsUpLayersKinematicBodyAndOneWayHead()
        {
            var echo = MakeEcho();
            Assert.AreEqual(Layers.Echo, echo.gameObject.layer);
            var body = echo.GetComponent<Rigidbody2D>();
            Assert.AreEqual(RigidbodyType2D.Kinematic, body.bodyType);
            Assert.IsNotNull(echo.GetComponent<BoxCollider2D>());

            var effector = echo.GetComponentInChildren<PlatformEffector2D>();
            Assert.IsNotNull(effector);
            Assert.IsTrue(effector.useOneWay);
            Assert.AreEqual(Layers.EchoHead, effector.gameObject.layer);
            Assert.IsTrue(effector.GetComponent<BoxCollider2D>().usedByEffector);
        }

        [Test]
        public void ResetPutsEchoOnFrameZeroAndReplayFreezesOnLastFrame()
        {
            var echo = MakeEcho();
            var recording = MakeRecording(5);
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            Assert.AreEqual(recording[0].Position, echo.TargetPosition);
            Assert.AreEqual(recording[0].Position, (Vector2)echo.transform.position);

            for (int step = 0; step < 10; step++) echo.ReplayStep(step);
            Assert.AreEqual(4, echo.FrameIndex);
            Assert.AreEqual(recording[4].Position, echo.TargetPosition);

            echo.ResetToLoopStart();
            Assert.AreEqual(0, echo.FrameIndex);
            Assert.AreEqual(recording[0].Position, echo.TargetPosition);
        }

        [Test]
        public void KillStopsReplayDisablesCollidersAndResetRevives()
        {
            var echo = MakeEcho();
            echo.Bind(MakeRecording(10), 0);
            echo.ResetToLoopStart();
            int died = 0;
            echo.Died += _ => died++;

            echo.ReplayStep(0);
            echo.ReplayStep(1);
            echo.Kill();
            echo.Kill();
            Assert.IsTrue(echo.IsDead);
            Assert.AreEqual(1, died);
            var colliders = echo.GetComponentsInChildren<Collider2D>();
            foreach (var c in colliders) Assert.IsFalse(c.enabled, c.name);

            var frozenAt = echo.TargetPosition;
            echo.ReplayStep(5);
            Assert.AreEqual(frozenAt, echo.TargetPosition, "A dead echo does not move.");

            echo.ResetToLoopStart();
            Assert.IsFalse(echo.IsDead);
            foreach (var c in colliders) Assert.IsTrue(c.enabled, c.name);
            echo.ReplayStep(5);
            Assert.AreEqual(6, echo.FrameIndex);
        }

        [Test]
        public void SpawnerBindsOneEchoPerRecordingWithAge()
        {
            var spawner = root.AddComponent<EchoSpawner>();
            spawner.Prewarm(4);
            Assert.AreEqual(4, spawner.PooledCount);

            var recordings = new List<EchoRecording> { MakeRecording(3, loop: 1), MakeRecording(3, loop: 2) };
            spawner.Sync(recordings, currentLoop: 3);
            Assert.AreEqual(2, spawner.ActiveCount);
            Assert.AreEqual(4, spawner.PooledCount, "No new Echo objects beyond the prewarmed pool.");
            Assert.AreSame(recordings[0], spawner.GetActive(0).Recording);
            Assert.AreEqual(1, spawner.GetActive(0).AgeInLoops);
            Assert.AreEqual(0, spawner.GetActive(1).AgeInLoops);
            Assert.IsTrue(spawner.GetActive(0).gameObject.activeSelf);

            spawner.ApplyStep(0);
            Assert.AreEqual(1, spawner.GetActive(0).FrameIndex);

            spawner.HideAll();
            Assert.AreEqual(0, spawner.ActiveCount);
        }
    }
}
