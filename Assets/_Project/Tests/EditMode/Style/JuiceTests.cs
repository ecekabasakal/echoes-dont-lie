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
            Assert.AreEqual(GameJuice.LandingDust.Count, juice.Particles.ActiveCount);
        }

        [Test]
        public void ReplayingEcho_JumpDust()
        {
            var r = new EchoRecording(4);
            r.TryAdd(new EchoFrame(new Vector2(0f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1.3f), true, EchoAnimState.Jump, EchoEvents.JumpPressed));
            r.TryAdd(new EchoFrame(new Vector2(0f, 1.6f), true, EchoAnimState.Jump, EchoEvents.None));
            r.RecordedInLoop = 1;
            Assert.IsTrue(GameJuice.JumpedAt(r, 1));
            Assert.IsFalse(GameJuice.JumpedAt(r, 2));
            Assert.IsFalse(GameJuice.JumpedAt(Fall(2f), 1), "airborne without a jump press (walked off)");

            var loopGo = new GameObject("Loop");
            loopGo.transform.SetParent(root.transform);
            var loop = loopGo.AddComponent<LoopManager>();
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;
            spawner.Sync(new List<EchoRecording> { r }, 2);
            var echo = spawner.GetActive(0);
            echo.ResetToLoopStart();

            var juice = root.AddComponent<GameJuice>();
            juice.Bind(null, loop, () => null, () => false);
            juice.WatchEchoes();
            echo.ReplayStep(0); // frame 1: the jump starts
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.JumpDust.Count, juice.Particles.ActiveCount);
        }

        // A recording standing at x 0, y 1, with a jump starting on frame `jumpAt` (and airborne after it). Frames
        // listed in `landAt` are landings after a 2-tile fall (airborne the frame before).
        static EchoRecording Steps(int count, int jumpAt, params int[] landAt)
        {
            var r = new EchoRecording(count);
            for (int f = 0; f < count; f++)
            {
                bool airborne = f >= jumpAt || System.Array.IndexOf(landAt, f + 1) >= 0;
                bool landing = System.Array.IndexOf(landAt, f) >= 0;
                var anim = landing ? EchoAnimState.Idle : f >= jumpAt ? EchoAnimState.Jump : airborne ? EchoAnimState.Fall : EchoAnimState.Idle;
                float y = airborne && f != jumpAt ? 3f : 1f;
                r.TryAdd(new EchoFrame(new Vector2(0f, y), true, anim, f == jumpAt ? EchoEvents.JumpPressed : EchoEvents.None));
            }
            r.RecordedInLoop = 1;
            return r;
        }

        (GameJuice, Echo) Replaying(EchoRecording r, ForgedDeviation forgery = null)
        {
            var loopGo = new GameObject("Loop");
            loopGo.transform.SetParent(root.transform);
            var loop = loopGo.AddComponent<LoopManager>();
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;
            spawner.Sync(new List<EchoRecording> { r }, 2);
            var echo = spawner.GetActive(0);
            if (forgery != null) echo.SetForgery(forgery);
            echo.ResetToLoopStart();
            var juice = root.AddComponent<GameJuice>();
            juice.Bind(null, loop, () => null, () => false);
            juice.WatchEchoes();
            return (juice, echo);
        }

        // Review blocker (3-2): a forged echo that stepped off jumps later; its dust is under its shifted body,
        // never at the x the original recording stood on (that would give the lie away).
        [Test]
        public void ForgedEcho_JumpDust_IsUnderItsShiftedBody()
        {
            const float offset = 2f;
            var forgery = new ForgedDeviation(1, 1, offset, 50f);
            int jumpAt = 1 + forgery.WalkSteps + 3;
            var (juice, echo) = Replaying(Steps(jumpAt + 3, jumpAt), forgery);
            for (int step = 0; step < jumpAt; step++)
            {
                echo.ReplayStep(step);
                juice.WatchEchoes();
            }
            Assert.AreEqual(jumpAt, echo.FrameIndex);
            Assert.AreEqual(offset, echo.TargetPosition.x, 1e-4f, "the body stands at the shifted x");
            Assert.AreEqual(GameJuice.JumpDust.Count, juice.Particles.ActiveCount);
            for (int i = 0; i < JuiceParticles.PoolSize; i++)
                if (juice.Particles.TryGetSpeck(i, out var rect, out _))
                    Assert.Less(Mathf.Abs(rect.center.x - offset), 1f, "dust beside the shifted feet, not at x 0");
            Assert.AreEqual(offset, GameJuice.EchoFeetAt(echo, jumpAt - 1).x, 1e-4f);
        }

        // Review minor 1: a landing and a jump inside one LateUpdate window (slow frame) both puff.
        [Test]
        public void LandingThenJump_InOneWindow_BothPuff()
        {
            var (juice, echo) = Replaying(Steps(8, 4, 3));
            Assert.IsTrue(GameJuice.LandedAt(echo.Recording, 3, out _));
            Assert.IsTrue(GameJuice.JumpedAt(echo.Recording, 4));
            echo.ReplayStep(0);
            juice.WatchEchoes(); // frame 1
            for (int step = 1; step < 4; step++) echo.ReplayStep(step); // frames 2..4 in one window
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.LandingDust.Count + GameJuice.JumpDust.Count, juice.Particles.ActiveCount);
        }

        // Review minor 2: after the rewind to the loop start, a jump on frame 1 (buffered at the spawn) puffs.
        [Test]
        public void JumpOnFrameOne_AfterARewind_Puffs()
        {
            var (juice, echo) = Replaying(Steps(6, 1));
            for (int step = 0; step < 4; step++) echo.ReplayStep(step);
            juice.WatchEchoes();
            juice.Particles.Clear();
            echo.ResetToLoopStart();
            echo.ReplayStep(0); // frame 1: the jump
            juice.WatchEchoes();
            Assert.AreEqual(GameJuice.JumpDust.Count, juice.Particles.ActiveCount);
        }

        // Review minor 3: dust never draws over a figure (player, echoes, the final room's figures); the other
        // specks (dissolve, plates, lie caught) stay on top.
        [Test]
        public void Dust_DrawsBehindEveryFigure_InFrontOfDecor()
        {
            Assert.Less(JuiceParticles.DustSortingOrder, PlayerFigure.SortingOrder);
            Assert.Less(JuiceParticles.DustSortingOrder, 0, "echoes and room objects draw at 0");
            Assert.Less(JuiceParticles.DustSortingOrder, Echoes.Ending.FinalRoom.FigureSortingOrderBase);
            Assert.Greater(JuiceParticles.DustSortingOrder, Echoes.World.Decor.SortingOrder);
            var p = JuiceParticles.Create(root.transform);
            p.Dust(Vector2.zero, 0.4f, GameJuice.LandingDust, 1f);
            p.Burst(Vector2.zero, 2, 1f, 1f, 0.4f, 1f);
            int dust = 0, specks = 0;
            foreach (var r in p.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!r.enabled) continue;
                if (r.sortingOrder == JuiceParticles.DustSortingOrder) dust++;
                else if (r.sortingOrder == JuiceParticles.SortingOrder) specks++;
            }
            Assert.AreEqual(GameJuice.LandingDust.Count, dust);
            Assert.AreEqual(2, specks);
        }

        [Test]
        public void Dust_JumpLessThanLandingLessThanHardLanding_AllShortLived()
        {
            DustSpec jump = GameJuice.JumpDust, land = GameJuice.LandingDust, hard = GameJuice.HardLandingDust;
            Assert.Less(jump.Count, land.Count);
            Assert.Less(land.Count, hard.Count);
            Assert.LessOrEqual(jump.SizePx, land.SizePx);
            Assert.LessOrEqual(land.SizePx, hard.SizePx);
            Assert.Less(jump.Life, land.Life);
            Assert.LessOrEqual(land.Life, hard.Life);
            foreach (var d in new[] { jump, land, hard })
            {
                Assert.GreaterOrEqual(d.SizePx, 6, "bigger than the old 4 px specks");
                Assert.AreEqual(0, d.SizePx % 2, "even size: edges on whole pixels");
                Assert.LessOrEqual(d.Life, 0.6f, "well under a second");
                Assert.AreEqual(0, d.Count % 2, "half left, half right");
            }
            Assert.AreEqual(land.Count, GameJuice.LandingDustFor(2.5f).Count, "a flat jump's landing");
            Assert.AreEqual(hard.Count, GameJuice.LandingDustFor(GameJuice.HardLandingFall).Count);
            Assert.GreaterOrEqual(JuiceParticles.PoolSize, 4 * hard.Count, "four echoes landing hard at once");
        }

        [Test]
        public void DustSize_StepsDownBy2Px_AndFadesInTheSecondHalf()
        {
            Assert.AreEqual(6, JuiceParticles.DustSizeAt(6, 0f));
            Assert.AreEqual(4, JuiceParticles.DustSizeAt(6, 0.5f));
            Assert.AreEqual(2, JuiceParticles.DustSizeAt(6, 0.99f));
            Assert.AreEqual(8, JuiceParticles.DustSizeAt(8, 0.2f));
            Assert.AreEqual(2, JuiceParticles.DustSizeAt(8, 0.99f));
            Assert.AreEqual(1f, JuiceParticles.DustAlphaAt(0.25f));
            Assert.AreEqual(1f, JuiceParticles.DustAlphaAt(0.5f), 1e-5f);
            Assert.AreEqual(0.5f, JuiceParticles.DustAlphaAt(0.75f), 1e-5f);
            Assert.AreEqual(0f, JuiceParticles.DustAlphaAt(1f));
        }

        // Every speck of every puff, every 20 ms of its life: on the pixel grid, never below the floor, never over
        // the feet (the body's column), white at most the given strength; all gone within the puff's life.
        [Test]
        public void Dust_StaysOnTheFloor_BesideTheFeet_OnThePixelGrid([Values(0, 1, 2)] int kind)
        {
            var spec = kind == 0 ? GameJuice.JumpDust : kind == 1 ? GameJuice.LandingDust : GameJuice.HardLandingDust;
            var p = JuiceParticles.Create(root.transform);
            var feet = new Vector2(3f, 2f);
            const float halfGap = 0.4f;
            const float alpha = 0.85f;
            const float eps = 1e-4f;
            p.Dust(feet, halfGap, spec, alpha);
            Assert.AreEqual(spec.Count, p.ActiveCount);
            int left = 0, right = 0;
            for (float t = 0f; p.ActiveCount > 0; t += 0.02f)
            {
                Assert.LessOrEqual(t, spec.Life + 0.021f, "gone within its life");
                for (int i = 0; i < JuiceParticles.PoolSize; i++)
                {
                    if (!p.TryGetSpeck(i, out var rect, out float a)) continue;
                    Assert.GreaterOrEqual(rect.yMin, feet.y - eps, "never below the floor");
                    Assert.IsTrue(rect.xMax <= feet.x - halfGap + eps || rect.xMin >= feet.x + halfGap - eps, "beside the feet");
                    float px = JuiceParticles.PixelsPerUnit;
                    Assert.AreEqual(Mathf.Round(rect.xMin * px), rect.xMin * px, 1e-2f, "x on the grid");
                    Assert.AreEqual(Mathf.Round(rect.yMin * px), rect.yMin * px, 1e-2f, "y on the grid");
                    Assert.AreEqual(rect.width, rect.height, eps, "square");
                    Assert.LessOrEqual(a, alpha + eps);
                    if (t == 0f)
                    {
                        Assert.AreEqual(spec.SizePx / px, rect.width, eps, "starts at full size");
                        Assert.AreEqual(alpha, a, eps, "starts at full strength");
                        if (rect.center.x < feet.x) left++; else right++;
                    }
                }
                p.Tick(0.02f);
            }
            Assert.AreEqual(spec.Count / 2, left);
            Assert.AreEqual(spec.Count / 2, right);
        }
    }
}
