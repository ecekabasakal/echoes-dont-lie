using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    // Room 3-1's crash-dialog flicker and CLOSE GAME jolt (2026-12-28), on the real room file.
    public class CrashDialogGlitchTests
    {
        const float Px = 1f / CrashDialogGlitch.PixelsPerUnit;

        GameObject root;
        LoadedRoom room;
        GameJuice juice;
        LoopManager loop;
        CrashDialogGlitch glitch;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("CrashDialogGlitchTests");
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels/3-1.txt");
            var parsed = LevelParser.Parse(File.ReadAllText(path), "3-1");
            Assert.IsTrue(parsed.Success, parsed.ToString());
            room = LevelLoader.Build(parsed.Definition, root.transform, null);
            loop = new GameObject("Loop").AddComponent<LoopManager>();
            loop.transform.SetParent(root.transform);
            loop.Controller.Configure(15f, 3, Hz);
            loop.Controller.Begin();
            juice = root.AddComponent<GameJuice>();
            juice.Bind(null, loop, () => null, () => false);
            juice.BindRoom(room, null);
            glitch = juice.Glitch;
            Assert.IsNotNull(glitch);
        }

        [TearDown]
        public void TearDown()
        {
            juice.UnbindRoom();
            room.Unload();
            Object.DestroyImmediate(root);
        }

        List<Collider2D> Colliders()
        {
            var list = new List<Collider2D>();
            foreach (var b in room.DialogBlocks) list.AddRange(b.GetComponentsInChildren<Collider2D>(true));
            foreach (var c in room.CloseButtons) list.AddRange(c.GetComponentsInChildren<Collider2D>(true));
            return list;
        }

        static List<Vector3> Positions(List<Collider2D> cs)
        {
            var p = new List<Vector3>();
            foreach (var c in cs) p.Add(c.transform.position);
            return p;
        }

        List<Vector3> Visuals(out List<Transform> ts)
        {
            ts = new List<Transform>();
            foreach (var b in room.DialogBlocks) ts.Add(b.transform.Find("Visual"));
            foreach (var c in room.CloseButtons) { ts.Add(c.transform.Find("Visual")); ts.Add(c.transform.Find("Label")); }
            ts.Add(room.Root.Find("CrashDialogLook"));
            var p = new List<Vector3>();
            foreach (var t in ts) { Assert.IsNotNull(t); p.Add(t.position); }
            return p;
        }

        const float Hz = 50f;

        [Test]
        public void FlickerAt_EveryInterval_ForAboutTwoFrames_InPatternOrder()
        {
            Assert.AreEqual(-1, CrashDialogGlitch.FlickerAt(-1f));
            Assert.AreEqual(-1, CrashDialogGlitch.FlickerAt(0f));
            Assert.AreEqual(-1, CrashDialogGlitch.FlickerAt(3.48f));
            Assert.AreEqual(0, CrashDialogGlitch.FlickerAt(3.5f));
            Assert.AreEqual(0, CrashDialogGlitch.FlickerAt(3.52f));
            Assert.AreEqual(-1, CrashDialogGlitch.FlickerAt(3.54f));
            Assert.AreEqual(1, CrashDialogGlitch.FlickerAt(7f));
            Assert.AreEqual(3, CrashDialogGlitch.FlickerAt(14f));
            foreach (var o in CrashDialogGlitch.Pattern)
                Assert.That(Mathf.Abs(o.x) + Mathf.Abs(o.y), Is.InRange(1, 2), "1-2 px, subtle");
        }

        // Visible time of each flicker over one 15 s loop, rendering at `fps` (loop time by 50 Hz steps).
        static List<float> FlickerDurations(float fps)
        {
            var d = new List<float>();
            int last = -1;
            float dt = 1f / fps;
            for (int frame = 0; frame * dt < 15f; frame++)
            {
                float loopTime = Mathf.Floor(frame * dt * Hz) / Hz;
                int f = CrashDialogGlitch.FlickerAt(loopTime);
                if (f < 0) { last = -1; continue; }
                if (f != last) d.Add(0f);
                d[d.Count - 1] += dt;
                last = f;
            }
            return d;
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(144f)]
        public void Flicker_LastsAboutTheSameTime_AtAnyFrameRate(float fps)
        {
            var d = FlickerDurations(fps);
            Assert.AreEqual(4, d.Count, "3.5, 7, 10.5, 14 s");
            foreach (var t in d) Assert.That(t, Is.InRange(0.02f, 0.075f), fps + " fps");
        }

        [Test]
        public void Flicker_LandsAtTheSameStepEveryLoop()
        {
            List<int> Run()
            {
                var steps = new List<int>();
                for (int i = 0; i < 400; i++)
                {
                    loop.Controller.FixedStep();
                    glitch.Tick(juice.LoopSeconds, 1f / 60f, false);
                    if (glitch.OffsetPx != Vector2Int.zero) steps.Add(loop.Controller.Step);
                }
                return steps;
            }
            var first = Run();
            Assert.Greater(first.Count, 0);
            loop.EndLoop(LoopEndReason.Manual); // R
            Assert.AreEqual(first, Run());
            loop.ClearEchoes();
            Assert.AreEqual(first, Run());
        }

        [Test]
        public void Flicker_MovesEveryDrawnPartTheSame_AndNoCollider()
        {
            var cs = Colliders();
            Assert.Greater(cs.Count, 0);
            var before = Positions(cs);
            var visualsBefore = Visuals(out var ts);
            Assert.GreaterOrEqual(glitch.TargetCount, ts.Count);

            glitch.Tick(3.5f, 1f / 60f, false);
            var o = glitch.OffsetPx;
            Assert.AreEqual(CrashDialogGlitch.Pattern[0], o);
            var d = new Vector3(o.x * Px, o.y * Px, 0f);
            for (int i = 0; i < ts.Count; i++)
                Assert.That(Vector3.Distance(ts[i].position, visualsBefore[i] + d), Is.LessThan(1e-4f), ts[i].name);
            var during = Positions(cs);
            for (int i = 0; i < cs.Count; i++) Assert.AreEqual(before[i], during[i], cs[i].name + " never moves");

            glitch.Jolt();
            glitch.Tick(1f, 1f / 60f, false);
            during = Positions(cs);
            for (int i = 0; i < cs.Count; i++) Assert.AreEqual(before[i], during[i], cs[i].name + " never moves (jolt)");

            for (int f = 0; f < 4; f++) glitch.Tick(1f, 1f / 60f, false);
            for (int i = 0; i < ts.Count; i++)
                Assert.That(Vector3.Distance(ts[i].position, visualsBefore[i]), Is.LessThan(1e-5f), "back at rest");
        }

        [Test]
        public void Blocked_OrPaused_StaysAtRest()
        {
            glitch.Tick(3.5f, 1f / 60f, true);
            Assert.AreEqual(Vector2Int.zero, glitch.OffsetPx);
            glitch.Tick(3.5f, 0f, false);
            Assert.AreEqual(Vector2Int.zero, glitch.OffsetPx);
            Assert.AreEqual(0, glitch.FlickerCount);
            glitch.Tick(3.5f, 1f / 60f, false);
            Assert.AreEqual(1, glitch.FlickerCount);
        }

        [Test]
        public void Jolt_OnePxBothWays_OnCloseGameTouch_SurvivesTheLoopRestart()
        {
            var echo = WorldTestUtil.MakeEcho(root.transform);
            room.CloseButtons[0].Touch(WorldTestUtil.BodyCollider(echo));
            loop.EndLoop(LoopEndReason.Death);
            loop.Controller.FixedStep(); // the next loop starts before the next render
            glitch.Tick(juice.LoopSeconds, 1f / 60f, false);
            Assert.AreEqual(new Vector2Int(1, 0), glitch.OffsetPx);
            glitch.Tick(juice.LoopSeconds, 1f / 60f, false);
            Assert.AreEqual(new Vector2Int(-1, 0), glitch.OffsetPx);
            glitch.Tick(juice.LoopSeconds, 1f / 60f, false);
            Assert.AreEqual(Vector2Int.zero, glitch.OffsetPx);
        }

        [Test]
        public void Jolt_LastsJoltSeconds_AtAnyFrameRate()
        {
            foreach (float fps in new[] { 60f, 144f })
            {
                glitch.Jolt();
                int frames = 0;
                for (int i = 0; i < 100; i++)
                {
                    glitch.Tick(1f, 1f / fps, false);
                    if (glitch.OffsetPx != Vector2Int.zero) frames++;
                }
                Assert.That(frames / fps, Is.InRange(CrashDialogGlitch.JoltSeconds - 0.5f / fps, CrashDialogGlitch.JoltSeconds + 1.5f / fps), fps + " fps");
            }
        }

        [Test]
        public void ClearEchoes_DropsTheJolt_RoomChangeLeavesItAtRest()
        {
            glitch.Jolt();
            loop.ClearEchoes();
            glitch.Tick(1f, 1f / 60f, false);
            Assert.AreEqual(Vector2Int.zero, glitch.OffsetPx, "clear echoes: no jolt");

            var drawn = Visuals(out var ts);
            glitch.Jolt();
            glitch.Tick(3.5f, 1f / 60f, false);
            Assert.AreNotEqual(Vector2Int.zero, glitch.OffsetPx);
            juice.UnbindRoom(); // room change
            Assert.IsNull(juice.Glitch);
            for (int i = 0; i < ts.Count; i++)
                Assert.That(Vector3.Distance(ts[i].position, drawn[i]), Is.LessThan(1e-5f), "left at rest");
        }

        [Test]
        public void NoDialog_NoGlitch()
        {
            var other = LevelLoader.Build(NarratorRoomFixtureDef(), root.transform, null);
            Assert.IsNull(CrashDialogGlitch.Create(other));
            other.Unload();
        }

        static LevelDefinition NarratorRoomFixtureDef() => Echoes.Tests.Narrator.NarratorRoomFixture.Definition();
    }
}
