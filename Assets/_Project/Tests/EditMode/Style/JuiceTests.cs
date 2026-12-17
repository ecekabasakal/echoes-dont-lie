using System.Collections.Generic;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    public class JuiceTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("JuiceTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        CameraShake MakeShake(Vector3 rest)
        {
            var go = new GameObject("Camera");
            go.transform.SetParent(root.transform);
            go.transform.position = rest;
            go.AddComponent<Camera>();
            return go.AddComponent<CameraShake>();
        }

        [Test]
        public void Shake_UsesWholePixels_AndReturnsExactlyToRest()
        {
            var rest = new Vector3(16.3f, 4.7f, -10f);
            var shake = MakeShake(rest);
            shake.Kick(GameJuice.PlayerDeathShakePx, GameJuice.PlayerDeathShakeSeconds);
            for (float t = 0f; t < 0.3f; t += 0.01f)
            {
                shake.Tick(0.01f);
                shake.Apply();
                var d = (shake.transform.position - rest) * CameraShake.PixelsPerUnit;
                Assert.AreEqual(Mathf.Round(d.x), d.x, 1e-3f, "whole px");
                Assert.AreEqual(Mathf.Round(d.y), d.y, 1e-3f, "whole px");
                Assert.LessOrEqual(Mathf.Abs(shake.OffsetPx.x), GameJuice.PlayerDeathShakePx);
                Assert.LessOrEqual(Mathf.Abs(shake.OffsetPx.y), GameJuice.PlayerDeathShakePx);
                shake.Restore();
                Assert.AreEqual(rest, shake.transform.position, "rest after every frame");
            }
            Assert.IsFalse(shake.IsShaking);
            Assert.AreEqual(Vector2Int.zero, shake.OffsetPx);
            shake.Apply();
            Assert.AreEqual(rest, shake.transform.position, "nothing applied once it ended");
        }

        [Test]
        public void Shake_NeverAccumulates()
        {
            var rest = new Vector3(0f, 0f, -10f);
            var shake = MakeShake(rest);
            for (int i = 0; i < 50; i++)
            {
                shake.Kick(GameJuice.PlayerDeathShakePx, GameJuice.PlayerDeathShakeSeconds);
                shake.Kick(GameJuice.EchoDeathShakePx, GameJuice.EchoDeathShakeSeconds);
                shake.Tick(0.004f);
                shake.Apply();
                shake.Apply(); // a second Apply without Restore must not add again
                var d = (shake.transform.position - rest) * CameraShake.PixelsPerUnit;
                Assert.LessOrEqual(Mathf.Abs(d.x), GameJuice.PlayerDeathShakePx + 1e-3f);
                Assert.LessOrEqual(Mathf.Abs(d.y), GameJuice.PlayerDeathShakePx + 1e-3f);
                shake.Restore();
                Assert.AreEqual(rest, shake.transform.position);
            }
        }

        [Test]
        public void Shake_NothingWhileBlocked_AndBlockingStopsIt()
        {
            bool blocked = true;
            var shake = MakeShake(Vector3.zero);
            shake.Blocked = () => blocked;
            shake.Kick(4, 0.2f);
            Assert.IsFalse(shake.IsShaking, "paused: no kick");

            blocked = false;
            shake.Kick(4, 0.2f);
            Assert.IsTrue(shake.IsShaking);
            blocked = true;
            shake.Tick(0.01f);
            Assert.IsFalse(shake.IsShaking, "pause cancels it");
            Assert.AreEqual(Vector2Int.zero, shake.OffsetPx);
        }

        [Test]
        public void Pool_NeverGrowsBeyondItsSize_AndFadesOut()
        {
            var p = JuiceParticles.Create(root.transform);
            Assert.AreEqual(JuiceParticles.PoolSize, p.RendererCount);
            for (int i = 0; i < 20; i++) p.Burst(new Vector2(i, 0f), 8, 2f, 1f, 0.4f, 0.7f);
            Assert.AreEqual(JuiceParticles.PoolSize, p.transform.childCount);
            Assert.LessOrEqual(p.ActiveCount, JuiceParticles.PoolSize);
            foreach (var r in p.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.AreEqual(JuiceParticles.SortingOrder, r.sortingOrder);
                Assert.IsNull(r.GetComponent<Collider2D>());
            }

            p.Tick(0f);
            Assert.AreEqual(JuiceParticles.PoolSize, p.ActiveCount, "paused (dt 0): nothing moves or expires");
            for (int i = 0; i < 10; i++) p.Tick(0.05f);
            Assert.AreEqual(0, p.ActiveCount);
            foreach (var r in p.GetComponentsInChildren<SpriteRenderer>(true)) Assert.IsFalse(r.enabled);
        }

        [Test]
        public void Clear_RemovesEverySpeck()
        {
            var juice = root.AddComponent<GameJuice>();
            juice.Bind(null, null, () => null, () => false);
            juice.Particles.Burst(Vector2.zero, 10, 2f, 1f, 0.4f, 0.7f);
            Assert.AreEqual(10, juice.Particles.ActiveCount);
            juice.Clear();
            Assert.AreEqual(0, juice.Particles.ActiveCount);
        }

        static EchoRecording Fall(float height)
        {
            var r = new EchoRecording(6);
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f + height * 0.5f), true, EchoAnimState.Jump, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f + height), true, EchoAnimState.Fall, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f + height * 0.5f), true, EchoAnimState.Fall, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            r.RecordedInLoop = 1;
            return r;
        }

        [Test]
        public void Landing_NeedsAFallOfAtLeastOneTile()
        {
            Assert.IsTrue(GameJuice.LandedAt(Fall(2f), 4, out float fall));
            Assert.AreEqual(2f, fall, 1e-5f);
            Assert.IsFalse(GameJuice.LandedAt(Fall(0.5f), 4, out _), "small hop");
            Assert.IsFalse(GameJuice.LandedAt(Fall(2f), 5, out _), "already grounded");
            Assert.IsFalse(GameJuice.LandedAt(Fall(2f), 2, out _), "still airborne");
        }

        [Test]
        public void EchoDeath_ReleasesDissolveSpecks_OnceWithoutGameplayChange()
        {
            var loopGo = new GameObject("Loop");
            loopGo.transform.SetParent(root.transform);
            var loop = loopGo.AddComponent<LoopManager>();
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;
            spawner.Sync(new List<EchoRecording> { Fall(2f) }, 2);
            var echo = spawner.GetActive(0);
            echo.ResetToLoopStart();

            var juice = root.AddComponent<GameJuice>();
            juice.Bind(null, loop, () => null, () => false);
            juice.WatchEchoes(); // starts tracking
            Assert.AreEqual(0, juice.Particles.ActiveCount);

            echo.Kill();
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.DissolveSpecks, juice.Particles.ActiveCount);
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.DissolveSpecks, juice.Particles.ActiveCount, "once per death");
            Assert.IsTrue(echo.IsDead);
        }

        [Test]
        public void ReplayingEcho_LandingDust()
        {
            var loopGo = new GameObject("Loop");
            loopGo.transform.SetParent(root.transform);
            var loop = loopGo.AddComponent<LoopManager>();
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;
            spawner.Sync(new List<EchoRecording> { Fall(2f) }, 2);
            var echo = spawner.GetActive(0);
            echo.ResetToLoopStart();

            var juice = root.AddComponent<GameJuice>();
            juice.Bind(null, loop, () => null, () => false);
            juice.WatchEchoes();
            for (int step = 0; step < 4; step++) echo.ReplayStep(step); // frame index 1..4, lands at 4
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.LandingSpecks, juice.Particles.ActiveCount);
        }
    }
}
