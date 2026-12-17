using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    public class AmbienceTests
    {
        static string LevelsDir => Path.Combine(Application.dataPath, "_Project/Data/Levels");

        static IEnumerable<string> RoomFiles() => Directory.GetFiles(LevelsDir, "*.txt");

        static LevelDefinition Load(string file)
        {
            var r = LevelParser.Parse(File.ReadAllText(file), Path.GetFileName(file));
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("AmbienceTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void EveryRoom_SameLayoutEveryTime_AndCountsWithinLimits()
        {
            foreach (var file in RoomFiles())
            {
                var def = Load(file);
                var a = RoomAmbience.Generate(def);
                var b = RoomAmbience.Generate(def);
                CollectionAssert.AreEqual(a.Pillars, b.Pillars, def.Id);
                CollectionAssert.AreEqual(a.Pipes, b.Pipes, def.Id);
                CollectionAssert.AreEqual(a.Dust, b.Dust, def.Id);

                Assert.LessOrEqual(a.Dust.Count, RoomAmbience.MaxDust, def.Id);
                Assert.Greater(a.Dust.Count, 0, def.Id);
                Assert.LessOrEqual(a.Pillars.Count, 2 * Mathf.Max(1, def.Width / 16), def.Id);
                if (def.IsFinalRoom)
                {
                    Assert.AreEqual(0, a.Pillars.Count, "final room: dust only");
                    Assert.AreEqual(0, a.Pipes.Count, "final room: dust only");
                }
                else Assert.Greater(a.Pipes.Count, 0, def.Id);
            }
        }

        // A fake and a real object must look the same: no ambience on any object's cells, ever.
        [Test]
        public void EveryRoom_NothingOverlapsARoomObject()
        {
            foreach (var file in RoomFiles())
            {
                var def = Load(file);
                var objects = ObjectCells(def);
                var layout = RoomAmbience.Generate(def);
                foreach (var r in layout.Pillars) AssertClear(r, objects, def.Id + " pillar");
                foreach (var r in layout.Pipes) AssertClear(r, objects, def.Id + " pipes");
                foreach (var d in layout.Dust)
                {
                    var speck = new Rect(d.x - RoomAmbience.DustSize * 0.5f, d.y - RoomAmbience.DustSize * 0.5f,
                        RoomAmbience.DustSize, RoomAmbience.DustSize + DustDrift.RisePx / DustDrift.PixelsPerUnit);
                    AssertClear(speck, objects, def.Id + " dust");
                    Assert.That(d.z, Is.InRange(0.4f, 0.6f));
                }
                foreach (var r in layout.Pillars) AssertNoWall(def, r, def.Id + " pillar");
            }
        }

        [Test]
        public void Build_ParentsEverythingToTheRoomRoot_BehindGameplay()
        {
            var def = Load(Path.Combine(LevelsDir, "2-1.txt"));
            var ambience = RoomAmbience.Build(def, root.transform);
            Assert.AreSame(root.transform, ambience.transform.parent);
            var renderers = ambience.GetComponentsInChildren<SpriteRenderer>();
            var layout = RoomAmbience.Generate(def);
            Assert.AreEqual(layout.Pillars.Count + layout.Pipes.Count + layout.Dust.Count, renderers.Length);
            foreach (var r in renderers)
            {
                Assert.Less(r.sortingOrder, CrashDialogLook.FillSortingOrder, r.name);
                Assert.Less(r.sortingOrder, 0, r.name);
                Assert.IsTrue(r.transform.IsChildOf(root.transform));
                Assert.IsNull(r.GetComponent<Collider2D>());
                if (r.name != "Speck") Assert.Less(r.sortingOrder, LampOrder, r.name + " behind the lamp");
            }
            Assert.AreEqual(1, ambience.GetComponentsInChildren<DustDrift>().Length);
        }

        const int LampOrder = -100; // LampFlicker's sorting order

        [Test]
        public void Build_SharesSpritesAndMaterials()
        {
            var a = RoomAmbience.Build(Load(Path.Combine(LevelsDir, "3-1.txt")), root.transform);
            var b = RoomAmbience.Build(Load(Path.Combine(LevelsDir, "1-1.txt")), root.transform);
            var materials = new HashSet<Material>();
            var sprites = new HashSet<Sprite>();
            foreach (var r in a.GetComponentsInChildren<SpriteRenderer>()) { materials.Add(r.sharedMaterial); sprites.Add(r.sprite); }
            foreach (var r in b.GetComponentsInChildren<SpriteRenderer>()) { materials.Add(r.sharedMaterial); sprites.Add(r.sprite); }
            Assert.LessOrEqual(materials.Count, 2);
            Assert.LessOrEqual(sprites.Count, 2);
        }

        [TestCase(0f, 0)]
        [TestCase(3f, 12)]
        [TestCase(6f, 24)]
        [TestCase(9f, 12)]
        [TestCase(12f, 0)]
        [TestCase(15f, 12)]
        public void Dust_DriftsUp24PxAndBack(float seconds, int px) => Assert.AreEqual(px, DustDrift.OffsetPx(seconds));

        [Test]
        public void Dust_MovesOnlyItsGroupTransform()
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(root.transform, false);
            var drift = go.AddComponent<DustDrift>();
            drift.Apply(6f);
            Assert.AreEqual(24f / 40f, go.transform.localPosition.y, 1e-6f);
            drift.Apply(0f);
            Assert.AreEqual(0f, go.transform.localPosition.y, 1e-6f);
        }

        [Test]
        public void Seed_DependsOnTheRoomId() => Assert.AreNotEqual(RoomAmbience.Seed("2-1"), RoomAmbience.Seed("2-3"));

        static HashSet<Vector2Int> ObjectCells(LevelDefinition def)
        {
            var cells = new HashSet<Vector2Int>();
            void Mark(RectInt r) { foreach (var p in r.allPositionsWithin) cells.Add(p); }
            foreach (var o in def.Exits) Mark(o.Rect);
            foreach (var o in def.Plates) Mark(o.Rect);
            foreach (var o in def.Doors) Mark(o.Rect);
            foreach (var o in def.CrackedWalls) Mark(o.Rect);
            foreach (var o in def.DialogButtons) Mark(o.Rect);
            foreach (var h in def.Hazards) foreach (var c in h.Cells) cells.Add(c);
            foreach (var d in def.Dialogs) foreach (var c in d.Cells) cells.Add(c);
            foreach (var mp in def.MovingPlatforms) { Mark(mp.Rect); Mark(new RectInt(mp.End, mp.Rect.size)); }
            return cells;
        }

        static void AssertClear(Rect r, HashSet<Vector2Int> cells, string what)
        {
            foreach (var c in cells)
                Assert.IsFalse(r.Overlaps(new Rect(c.x, c.y, 1f, 1f)) && Overlap(r, c) > 1e-4f, $"{what} {r} on object cell {c}");
        }

        static float Overlap(Rect r, Vector2Int c) =>
            Mathf.Max(0f, Mathf.Min(r.xMax, c.x + 1) - Mathf.Max(r.xMin, c.x)) * Mathf.Max(0f, Mathf.Min(r.yMax, c.y + 1) - Mathf.Max(r.yMin, c.y));

        static void AssertNoWall(LevelDefinition def, Rect r, string what)
        {
            for (int y = Mathf.FloorToInt(r.yMin); y < Mathf.CeilToInt(r.yMax); y++)
                for (int x = Mathf.FloorToInt(r.xMin); x < Mathf.CeilToInt(r.xMax); x++)
                    Assert.AreEqual(TileType.Empty, def.GetTile(x, y), $"{what} {r} over a wall at ({x},{y})");
        }
    }
}
