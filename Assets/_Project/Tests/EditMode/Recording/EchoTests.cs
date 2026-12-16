using System.Collections.Generic;
using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using Echoes.Style;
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
        public void HeadArcIsBelow180SoSidewaysContactsPassThrough()
        {
            var effector = MakeEcho().GetComponentInChildren<PlatformEffector2D>();
            Assert.That(effector.surfaceArc, Is.InRange(160f, 170f));
        }

        static void AssertSize(Echo echo, Vector2 size, Vector2 offset, float headHeight)
        {
            var body = echo.GetComponent<BoxCollider2D>();
            Assert.AreEqual(size, body.size);
            Assert.AreEqual(offset, body.offset);
            Assert.AreEqual(size, echo.BodySize);
            var head = echo.GetComponentInChildren<PlatformEffector2D>().GetComponent<BoxCollider2D>();
            Assert.AreEqual(new Vector2(size.x, headHeight), head.size);
            Assert.AreEqual(offset + new Vector2(0f, (size.y - headHeight) * 0.5f), (Vector2)head.transform.localPosition);
            Assert.AreEqual(FigureSprites.ScaleFor(size), echo.transform.Find("Visual").localScale);
        }

        [Test]
        public void SpawnerDefaultsToThePlayerBodySize()
        {
            var spawner = root.AddComponent<EchoSpawner>();
            Assert.AreEqual(PlayerController.BodySize, spawner.BodySize);
            spawner.Prewarm(1);
            AssertSize(spawner.GetComponentInChildren<Echo>(true), PlayerController.BodySize, Vector2.zero, 0.1f);
        }

        [Test]
        public void ConfigureAfterPrewarmResizesPooledEchoes()
        {
            var spawner = root.AddComponent<EchoSpawner>();
            spawner.Prewarm(3);
            var size = new Vector2(0.6f, 1.4f);
            var offset = new Vector2(0f, 0.2f);
            spawner.Configure(size, offset, 0.15f);

            var echoes = spawner.GetComponentsInChildren<Echo>(true);
            Assert.AreEqual(3, echoes.Length);
            foreach (var echo in echoes) AssertSize(echo, size, offset, 0.15f);

            spawner.Prewarm(4);
            AssertSize(spawner.GetComponentsInChildren<Echo>(true)[3], size, offset, 0.15f);
        }

        [Test]
        public void BuildTwiceOnlyResizes()
        {
            var echo = MakeEcho();
            echo.Build(new Vector2(0.5f, 0.5f), Vector2.zero, 0.1f);
            Assert.AreEqual(1, echo.GetComponents<BoxCollider2D>().Length);
            Assert.AreEqual(1, echo.GetComponentsInChildren<PlatformEffector2D>().Length);
            AssertSize(echo, new Vector2(0.5f, 0.5f), Vector2.zero, 0.1f);
        }

        [Test]
        public void KillCancelsTheQueuedMoveAndStaysWhereItDied()
        {
            var echo = MakeEcho();
            var recording = MakeRecording(10);
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            echo.ReplayStep(0); // queues the move to frame 1; no physics step runs in EditMode
            Assert.AreEqual(recording[1].Position, echo.TargetPosition);

            echo.Kill();
            Assert.AreEqual(recording[0].Position, echo.TargetPosition, "killed at frame 0, not frame 1");
            Assert.AreEqual(echo.GetComponent<Rigidbody2D>().position, echo.TargetPosition);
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
