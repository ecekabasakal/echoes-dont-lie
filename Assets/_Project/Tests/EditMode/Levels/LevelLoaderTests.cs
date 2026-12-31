using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Levels
{
    // Builds rooms headless in EditMode (no physics step) and checks what the loader created.
    public class LevelLoaderTests
    {
        GameObject root;
        LoopManager loop;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("LoaderTests");
            loop = root.AddComponent<LoopManager>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static LevelDefinition LoadFile(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            var r = LevelParser.Parse(File.ReadAllText(path), id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        static LevelDefinition ParseText(params string[] lines)
        {
            var r = LevelParser.Parse(string.Join("\n", lines), "test");
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        static int WallTileCount(LevelDefinition def) => def.Tiles.Count(t => t == TileType.Wall);

        static void AssertWallsCoverExactly(LevelDefinition def, LoadedRoom room)
        {
            var covered = new HashSet<Vector2Int>();
            foreach (var box in room.WallColliders)
            {
                Assert.AreEqual(Echoes.Core.Layers.World, box.gameObject.layer);
                Vector2 c = box.transform.localPosition;
                var min = Vector2Int.RoundToInt(c - box.size * 0.5f);
                var size = Vector2Int.RoundToInt(box.size);
                for (int y = min.y; y < min.y + size.y; y++)
                    for (int x = min.x; x < min.x + size.x; x++)
                    {
                        Assert.AreEqual(TileType.Wall, def.GetTile(x, y), $"collider covers non-wall tile {x},{y}");
                        Assert.IsTrue(covered.Add(new Vector2Int(x, y)), $"tile {x},{y} covered twice");
                    }
            }
            Assert.AreEqual(WallTileCount(def), covered.Count, "every wall tile is covered");
        }

        [Test]
        public void Room_1_2_BuildsTheRightObjects()
        {
            var def = LoadFile("1-2");
            var room = LevelLoader.Build(def, root.transform, loop);

            Assert.AreEqual(1, room.Exits.Count);
            Assert.IsFalse(room.Exits[0].IsFake);
            Assert.AreEqual(1, room.Plates.Count);
            Assert.AreEqual(1, room.Doors.Count);
            Assert.AreEqual(1, room.Doors[0].LinkCount);
            Assert.AreEqual(0, room.Hazards.Count);
            Assert.AreEqual(0, room.Platforms.Count);
            Assert.AreEqual(0, room.CrackedWalls.Count);
            Assert.AreEqual(2, room.Resettables.Count, "plate + door");

            // Door A: x 21, rows y 1..3.
            Assert.AreEqual(new Vector2(21.5f, 2.5f), (Vector2)room.Doors[0].transform.localPosition);
            // Spawn P: x 14, y 1.
            Assert.AreEqual(new Vector2(14.5f, 1.5f), LevelLoader.SpawnPosition(def));

            var state = room.CreateRoomState();
            Assert.AreEqual(15f, state.LoopSeconds);
            Assert.AreEqual(3, state.MaxEchoes);
            Assert.AreEqual(new Vector2(14.5f, 1.5f), state.SpawnPoint);

            AssertWallsCoverExactly(def, room);
            Assert.Less(room.WallColliders.Count, WallTileCount(def) / 4, "wall tiles are merged into few colliders");
        }

        [Test]
        public void Room_1_4_DecoyPlateIsBuiltButNotLinked()
        {
            var def = LoadFile("1-4");
            var room = LevelLoader.Build(def, root.transform, loop);

            Assert.AreEqual(2, room.Exits.Count, "two real exits: X in the tunnel, O on the tower");
            Assert.AreEqual(2, room.Plates.Count);
            Assert.AreEqual(1, room.Doors.Count);
            Assert.AreEqual(1, room.Doors[0].LinkCount, "door A is linked to plate a only");
            Assert.AreEqual(DoorLogic.And, room.Doors[0].Logic);
            Assert.AreEqual(3, room.Resettables.Count, "two plates + door");
            AssertWallsCoverExactly(def, room);
        }

        // 1-1 (DECISIONS 2026-12-27): real spikes fill the pit bottom (x 16-18, y 2), lethal, pointing up.
        [Test]
        public void Room_1_1_PitSpikes_AreLethal_AndPointUp()
        {
            var def = LoadFile("1-1");
            var room = LevelLoader.Build(def, root.transform, loop);

            Assert.AreEqual(1, room.Hazards.Count);
            var spikes = room.Hazards[0];
            Assert.AreEqual(HazardVisual.Spikes, spikes.Visual);
            Assert.IsTrue(spikes.IsLethal);
            Assert.IsFalse(spikes.Renderer.flipY, "floor spikes point up");
            Assert.AreEqual(new Vector2(17.5f, 2.5f), (Vector2)spikes.transform.localPosition, "pit bottom x 16-18, y 2");
        }

        [Test]
        public void EveryResettable_IsRegisteredWithTheLoop()
        {
            var room = LevelLoader.Build(LoadFile("1-4"), root.transform, loop);
            foreach (var r in room.Resettables)
                Assert.IsFalse(loop.Register(r), r + " was not registered");
        }

        [Test]
        public void Hazards_KeepVisualAndLethalityFromData()
        {
            var def = ParseText(
                "id: hz", "title: Hazards", "---",
                "##########",
                "#^^^.....#",
                "#........#",
                "#P.RR.ss.X",
                "##########",
                "---", "legend:", "# wall", "P spawn", "X exit",
                "R hazard visual=red-floor lethal=false",
                "^ hazard visual=spikes lethal=true",
                "s hazard visual=striped-floor lethal=true");
            var room = LevelLoader.Build(def, root.transform, loop);

            Assert.AreEqual(3, room.Hazards.Count, "each symbol's cells merge into one rect here");
            var red = room.Hazards.Single(h => h.Visual == HazardVisual.RedFloor);
            var spikes = room.Hazards.Single(h => h.Visual == HazardVisual.Spikes);
            var striped = room.Hazards.Single(h => h.Visual == HazardVisual.StripedFloor);
            Assert.IsFalse(red.IsLethal);
            Assert.IsTrue(spikes.IsLethal);
            Assert.IsTrue(striped.IsLethal);
            Assert.IsTrue(spikes.Renderer.flipY, "ceiling spikes point down");
            Assert.IsFalse(red.Renderer.flipY);
            Assert.AreEqual(new Vector2(4f, 1.5f), (Vector2)red.transform.localPosition);
            Assert.AreEqual(0, room.Resettables.Count, "hazards and exits don't reset");
        }

        [Test]
        public void Platforms_CrackedWallsAndFakeExits_AreBuiltAndBound()
        {
            var def = ParseText(
                "id: mp", "title: Platforms", "---",
                "##########",
                "#........%",
                "#.==..E..#",
                "#P.......X",
                "##########",
                "---", "legend:", "# wall", "P spawn", "X exit", "E fake-exit",
                "= platform move=4,0 period=2",
                "% cracked-wall");
            var room = LevelLoader.Build(def, root.transform, loop);

            Assert.AreEqual(2, room.Exits.Count);
            Assert.AreEqual(1, room.Exits.Count(e => e.IsFake));
            Assert.AreEqual(1, room.Platforms.Count);
            Assert.AreEqual(1, room.CrackedWalls.Count);
            Assert.AreEqual(2, room.Resettables.Count, "platform + cracked wall");

            var p = room.Platforms[0];
            Assert.AreEqual(new Vector2(3f, 2.5f), p.Path.Start);
            Assert.AreEqual(new Vector2(7f, 2.5f), p.Path.End);
            Assert.AreEqual(2f, p.Path.PeriodSeconds);

            // Bound to the loop: a loop step moves it along its path.
            loop.StartRoom(new RoomState(5f, 0, Vector2.zero));
            loop.Controller.FixedStep();
            Assert.AreEqual(0, p.LastStep);
        }

        [Test]
        public void Unload_UnregistersUnbindsAndDestroys()
        {
            var room = LevelLoader.Build(LoadFile("1-2"), root.transform, loop);
            var plate = room.Plates[0];
            var door = room.Doors[0];
            var rootObject = room.Root.gameObject;

            room.Unload();

            Assert.IsFalse(room.IsLoaded);
            Assert.IsTrue(rootObject == null, "room root destroyed");
            Assert.IsFalse(loop.Unregister(plate));
            Assert.IsFalse(loop.Unregister(door));
            Assert.AreEqual(0, room.Resettables.Count);
            Assert.AreEqual(0, root.transform.childCount);
        }

        [Test]
        public void Unload_UnbindsPlatforms()
        {
            var def = ParseText(
                "id: mp", "title: Platforms", "---",
                "######",
                "#.=..#",
                "#P..X#",
                "######",
                "---", "legend:", "# wall", "P spawn", "X exit", "= platform move=1,0 period=2");
            var room = LevelLoader.Build(def, root.transform, loop);
            Assert.AreEqual(1, room.Platforms.Count);
            room.Unload();

            loop.StartRoom(new RoomState(5f, 0, Vector2.zero));
            Assert.DoesNotThrow(() => loop.Controller.FixedStep(), "a destroyed platform must not still listen to the loop");
        }

        [Test]
        public void CrashRoom_MostlyDialog_BuildsSolidPartsAndButtons()
        {
            var def = ParseText(LevelFixtures.CrashRoom);
            var room = LevelLoader.Build(def, root.transform, loop);

            // T: 1 rect; F: bottom row + two sides = 3 rects; REPORT: 1 block.
            Assert.AreEqual(5, room.DialogBlocks.Count);
            Assert.AreEqual(1, room.DialogBlocks.Count(b => b.Part == DialogPart.ReportButton));
            foreach (var b in room.DialogBlocks)
            {
                Assert.AreEqual(Echoes.Core.Layers.World, b.gameObject.layer, b.name);
                Assert.IsFalse(b.Collider.isTrigger, b.name + " is solid");
            }
            var titleBar = room.DialogBlocks.Single(b => b.name == "Dialog T");
            Assert.AreEqual(new Vector2(11.5f, 9.5f), (Vector2)titleBar.transform.localPosition);
            Assert.AreEqual(new Vector2(15f, 1f), titleBar.Size);

            Assert.AreEqual(1, room.CloseButtons.Count);
            var close = room.CloseButtons[0];
            Assert.AreEqual(new Vector2(16.5f, 5.5f), (Vector2)close.transform.localPosition);
            Assert.IsFalse(close.Solid.isTrigger);
            Assert.IsTrue(close.TouchTrigger.isTrigger);
            Assert.AreSame(loop, close.Loop);
            Assert.AreEqual(1, room.Resettables.Count, "the close button resets each loop");
            Assert.IsFalse(loop.Register(close), "registered with the loop");

            Assert.AreEqual(24, room.WallColliders.Sum(c => Mathf.RoundToInt(c.size.x * c.size.y)), "dialog cells are not walls");
            Assert.IsNull(room.ForgedEchoes);

            room.Unload();
            Assert.IsNull(close.Loop, "unbound on unload");
        }

        [Test]
        public void ForgedRoom_CreatesModifierBoundToTheSpawner()
        {
            var spawner = new GameObject("Echoes").AddComponent<Echoes.Recording.EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;

            var room = LevelLoader.Build(ParseText(LevelFixtures.ForgedRoom), root.transform, loop);
            Assert.IsNotNull(room.ForgedEchoes);
            Assert.IsTrue(room.ForgedEchoes.IsBound);
            var deviation = room.ForgedEchoes.Deviations.Single();
            Assert.AreEqual(2, deviation.EchoNumber);
            Assert.AreEqual(325, deviation.StartStep, "6.5 s at 50 Hz");
            Assert.AreEqual(-1f, deviation.OffsetX);
            Assert.AreSame(deviation, spawner.ForgeryFor(2));
            Assert.IsNull(spawner.ForgeryFor(1));

            room.Unload();
            Assert.IsNull(spawner.ForgeryFor(2), "unload removes the forgery");
        }

        [Test]
        public void ForgedRoom_InvalidLines_AreSkippedWithOneError_NeverThrow()
        {
            var def = ParseText(LevelFixtures.ForgedRoom);
            // Lines the validator would reject; the loader must cope anyway.
            def.ForgedEchoes.Add(new ForgedEchoEntry { EchoNumber = 0, AtSeconds = 1f, Action = ForgedAction.StepOff, Dx = 1f });
            def.ForgedEchoes.Add(new ForgedEchoEntry { EchoNumber = 3, AtSeconds = -2f, Action = ForgedAction.StepOff, Dx = 1f });
            def.ForgedEchoes.Add(new ForgedEchoEntry { EchoNumber = 3, AtSeconds = 1f, Action = ForgedAction.StepOff, Dx = 0f });
            def.ForgedEchoes.Add(new ForgedEchoEntry { EchoNumber = 3, AtSeconds = 1f, Action = ForgedAction.Unset, Dx = 1f });

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("skipped 4 invalid forged"));
            LoadedRoom room = null;
            Assert.DoesNotThrow(() => room = LevelLoader.Build(def, root.transform, loop));
            Assert.AreEqual(1, room.ForgedEchoes.Deviations.Count, "the valid line is kept");
            Assert.AreEqual(2, room.ForgedEchoes.Deviations[0].EchoNumber);
        }

        [Test]
        public void ForgedRoom_WithoutLoop_StillBuilds()
        {
            var room = LevelLoader.Build(ParseText(LevelFixtures.ForgedRoom), root.transform, null);
            Assert.IsNotNull(room.ForgedEchoes);
            Assert.IsFalse(room.ForgedEchoes.IsBound);
            room.Unload();
        }

        [Test]
        public void MergeRects_CoversEverySetCellOnce()
        {
            var rng = new System.Random(1234);
            for (int trial = 0; trial < 50; trial++)
            {
                int w = rng.Next(1, 33), h = rng.Next(1, 19);
                var set = new bool[w, h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        set[x, y] = rng.NextDouble() < 0.5;

                var hit = new int[w, h];
                foreach (var r in LevelLoader.MergeRects(w, h, (x, y) => set[x, y]))
                    for (int y = r.yMin; y < r.yMax; y++)
                        for (int x = r.xMin; x < r.xMax; x++)
                        {
                            Assert.IsTrue(set[x, y], "rect covers an unset cell");
                            hit[x, y]++;
                        }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        Assert.AreEqual(set[x, y] ? 1 : 0, hit[x, y], $"cell {x},{y} in a {w}x{h} grid");
            }
        }

        [Test]
        public void MergeRects_FullRow_IsOneRect()
        {
            var rects = LevelLoader.MergeRects(10, 3, (x, y) => y == 0);
            Assert.AreEqual(1, rects.Count);
            Assert.AreEqual(new RectInt(0, 0, 10, 1), rects[0]);
        }
    }
}
