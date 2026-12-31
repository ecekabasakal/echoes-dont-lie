using System.Linq;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Style;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Levels
{
    // Legend kinds 'decor' (purely visual) and 'zone' (invisible player trigger for the narrator): parser,
    // validator, loader and the hint layout.
    public class DecorZoneTests
    {
        // Lines: 1 id, 2 title, 3 ---, 4-6 grid (y = 2, 1, 0), 7 ---, 8 legend:, 9-11 entries, 12+ `extra`.
        static string Room(string row4, string row5, params string[] extra)
        {
            var lines = new System.Collections.Generic.List<string>
            {
                "id: t", "title: Test", "---",
                row4, row5, "#####",
                "---", "legend:", "# wall", "P spawn", "X exit",
            };
            lines.AddRange(extra);
            return string.Join("\n", lines);
        }

        static LevelParseResult Parse(string text) => LevelParser.Parse(text, "test.txt");

        static LevelDefinition ExpectSuccess(string text)
        {
            var r = Parse(text);
            Assert.IsTrue(r.Success, "expected success. Got:\n" + r);
            Assert.IsEmpty(r.Messages, r.ToString());
            return r.Definition;
        }

        static void ExpectError(string text, string contains, int line, int column)
        {
            var r = Parse(text);
            Assert.IsFalse(r.Success, "expected the parse to fail");
            var m = r.Errors.FirstOrDefault(e => e.Text.Contains(contains));
            Assert.IsNotNull(m, $"no error containing \"{contains}\". Got:\n{r}");
            Assert.AreEqual(line, m.Line, $"line of: {m}");
            Assert.AreEqual(column, m.Column, $"column of: {m}");
        }

        // ---------- parser / validator: decor ----------

        [Test]
        public void Decor_EachBlockIsOneObject_WithItsLook_AndTheTilesStayEmpty()
        {
            var d = ExpectSuccess(Room("pp.ww", "P...X", "p decor look=pipe", "w decor look=window"));
            Assert.AreEqual(2, d.Decors.Count);
            var pipe = d.Decors.Single(x => x.Symbol == 'p');
            Assert.AreEqual(DecorKind.Pipe, pipe.Look);
            Assert.AreEqual(new RectInt(0, 2, 2, 1), pipe.Rect);
            Assert.AreEqual(DecorKind.Window, d.Decors.Single(x => x.Symbol == 'w').Look);
            for (int x = 0; x < 5; x++) Assert.AreEqual(TileType.Empty, d.GetTile(x, 2), "decor is not a wall");
        }

        [Test]
        public void Decor_OneSymbolInSeveralPlaces_IsSeveralObjects()
        {
            var d = ExpectSuccess(Room("c.c.c", "P...X", "c decor look=crate"));
            Assert.AreEqual(3, d.Decors.Count);
            Assert.IsTrue(d.Decors.All(x => x.Look == DecorKind.Crate && x.Rect.size == Vector2Int.one));
        }

        [TestCase("pipe", DecorKind.Pipe)]
        [TestCase("cable", DecorKind.Cable)]
        [TestCase("rail", DecorKind.Rail)]
        [TestCase("vent", DecorKind.Vent)]
        [TestCase("sign", DecorKind.Sign)]
        [TestCase("crate", DecorKind.Crate)]
        [TestCase("window", DecorKind.Window)]
        public void Decor_EveryLook(string look, DecorKind expected)
        {
            var d = ExpectSuccess(Room("..p..", "P...X", "p decor look=" + look));
            Assert.AreEqual(expected, d.Decors[0].Look);
        }

        [Test]
        public void Decor_WithoutLook_IsAnError() =>
            ExpectError(Room("..p..", "P...X", "p decor"), "decor 'p' has no look=", 12, 1);

        [Test]
        public void Decor_UnknownLook_IsAnError() =>
            ExpectError(Room("..p..", "P...X", "p decor look=tree"), "unknown decor look 'tree'", 12, 14);

        [Test]
        public void Decor_UnknownProperty_IsAnError() =>
            ExpectError(Room("..p..", "P...X", "p decor look=pipe size=2"), "unknown property 'size' for decor", 12, 19);

        [Test]
        public void Decor_BlockNotARectangle_IsAnError() =>
            ExpectError(Room("pp...", "Pp..X", "p decor look=pipe"), "decor 'p' must be a filled rectangle", 4, 1);

        [Test]
        public void Validator_DecorWithoutLook_InCode_IsAnError()
        {
            var d = ExpectSuccess(Room(".....", "P...X"));
            d.Decors.Add(new DecorDefinition { Symbol = 'p', Rect = new RectInt(1, 2, 1, 1) });
            var errors = LevelValidator.Validate(d, "code").Where(m => m.IsError).ToList();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("decor 'p' has no look", errors[0].Text);
        }

        // ---------- parser: zone ----------

        [Test]
        public void Zone_EachBlockIsOneObject_WithTheSameSymbol_AndTheTilesStayEmpty()
        {
            var d = ExpectSuccess(Room("zz..z", "P...X", "z zone"));
            Assert.AreEqual(2, d.Zones.Count);
            Assert.IsTrue(d.Zones.All(z => z.Symbol == 'z'));
            Assert.AreEqual(new RectInt(0, 2, 2, 1), d.Zones[0].Rect);
            Assert.AreEqual(new RectInt(4, 2, 1, 1), d.Zones[1].Rect);
            Assert.AreEqual(TileType.Empty, d.GetTile(0, 2));
        }

        [Test]
        public void Zone_WithAProperty_IsAnError() =>
            ExpectError(Room("..z..", "P...X", "z zone size=2"), "'zone' takes no properties", 12, 8);

        [Test]
        public void Zone_BlockNotARectangle_IsAnError() =>
            ExpectError(Room("zz...", "Pz..X", "z zone"), "zone 'z' must be a filled rectangle", 4, 1);

        // ---------- hint layout ----------

        [Test]
        public void HintLayout_AvoidsDecor_AndIgnoresZones()
        {
            var d = ExpectSuccess(Room("pp.zz", "P...X", "p decor look=pipe", "z zone"));
            var rects = HintLayout.ObjectRects(d);
            CollectionAssert.Contains(rects, new Rect(0, 2, 2, 1), "decor is drawn: the hint keeps clear of it");
            CollectionAssert.DoesNotContain(rects, new Rect(3, 2, 2, 1), "a zone is invisible: the hint may cover it");
        }

        // ---------- loader ----------

        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("DecorZoneTests");

        [TearDown]
        public void TearDown()
        {
            Decor.Drawer = null;
            Object.DestroyImmediate(root);
        }

        LoadedRoom Load(string text) => LevelLoader.Build(ExpectSuccess(text), root.transform, null);

        [Test]
        public void Loader_Decor_HasNoCollider_AndDrawsItsLookBehindTheFigures()
        {
            var room = Load(Room("pp...", "P...X", "p decor look=vent"));
            Assert.AreEqual(1, room.Decors.Count);
            var decor = room.Decors[0];
            Assert.AreEqual(DecorKind.Vent, decor.Look);
            Assert.AreEqual(new RectInt(0, 2, 2, 1), decor.Rect);
            Assert.AreEqual(new Vector3(1f, 2.5f, 0f), decor.transform.localPosition, "at the rect center");
            Assert.IsEmpty(decor.GetComponentsInChildren<Collider2D>(true), "decor never blocks or triggers anything");
            Assert.IsNull(decor.GetComponentInChildren<Rigidbody2D>(true));
            var r = decor.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(r, "look drawn");
            Assert.AreSame(DecorLook.SpriteFor(DecorKind.Vent, 2, 1), r.sprite);
            Assert.AreEqual(new Vector2(2f, 1f), (Vector2)r.sprite.bounds.size, "covers the decor's rect");
            Assert.AreSame(DitherMaterials.Player, r.sharedMaterial);
            Assert.AreEqual(Decor.SortingOrder, r.sortingOrder);
            Assert.Less(r.sortingOrder, 0, "behind the player and echoes");
            Assert.AreEqual(DecorLook.AlphaFor(DecorKind.Vent), r.color.a, 1e-4f);
            Assert.AreEqual(Color.white, new Color(r.color.r, r.color.g, r.color.b), "1-bit: white only");
        }

        // Every look, at several sizes: draws something, is faint line art (no fills), and has no solid
        // horizontal run as long as a floor, platform or door top edge, so it never reads as something to stand on.
        [Test]
        public void DecorLooks_AreQuietLineArt_NeverAStandableEdge(
            [Values] DecorKind look,
            [Values(1, 2, 4)] int w,
            [Values(1, 2, 3)] int h)
        {
            if (look == DecorKind.Unset) return;
            int pw = w * DecorLook.PixelsPerTile, ph = h * DecorLook.PixelsPerTile;
            int on = 0;
            for (int y = 0; y < ph; y++)
            {
                int run = 0;
                for (int x = 0; x < pw; x++)
                {
                    if (!DecorLook.Pixel(look, x, y, pw, ph)) { run = 0; continue; }
                    on++;
                    run++;
                    Assert.LessOrEqual(run, DecorLook.MaxSolidRun, $"{look} {w}x{h}: solid run at row {y}");
                }
            }
            Assert.Greater(on, 0, $"{look} {w}x{h} draws nothing");
            Assert.Less(on / (float)(pw * ph), 0.3f, $"{look} {w}x{h}: too dense for background detail");
            float alpha = DecorLook.AlphaFor(look);
            Assert.That(alpha, Is.InRange(0.5f, 0.7f), "visible, but fainter than the walls (0.9) and the figures (1)");
        }

        // A tall rail is a vertical guide rail with no top bar, and a vertical pipe's flanges are side nubs, not
        // rungs: neither has any horizontal solid run longer than a 3 px track or nub (nothing reads as a ledge/ladder).
        [TestCase(DecorKind.Rail, 1, 6)]
        [TestCase(DecorKind.Rail, 1, 2)]
        [TestCase(DecorKind.Pipe, 1, 3)]
        public void TallRailAndPipe_HaveNoLedgesOrRungs(DecorKind look, int w, int h)
        {
            int pw = w * DecorLook.PixelsPerTile, ph = h * DecorLook.PixelsPerTile;
            for (int y = 0; y < ph; y++)
            {
                int run = 0;
                for (int x = 0; x < pw; x++)
                {
                    run = DecorLook.Pixel(look, x, y, pw, ph) ? run + 1 : 0;
                    Assert.LessOrEqual(run, 3, $"{look} {w}x{h}: horizontal run at row {y}");
                }
            }
        }

        // A box standing on a floor must not read as a step or a shelf: in the top 6 rows of a vent, crate, sign or
        // window no bar (ink with gaps of at most 3 px, so a dashed line counts as one bar) spans more than half the
        // rect's width.
        [Test]
        public void Boxes_HaveNoBarAcrossTheirTop(
            [Values(DecorKind.Vent, DecorKind.Crate, DecorKind.Sign, DecorKind.Window)] DecorKind look,
            [Values(1, 2, 4)] int w,
            [Values(1, 2, 3)] int h)
        {
            int pw = w * DecorLook.PixelsPerTile, ph = h * DecorLook.PixelsPerTile;
            for (int y = ph - 6; y < ph; y++)
            {
                int start = -1, last = -100;
                for (int x = 0; x < pw; x++)
                {
                    if (!DecorLook.Pixel(look, x, y, pw, ph)) continue;
                    if (x - last > 4) start = x; // gap of 4+ px: a new bar
                    last = x;
                    Assert.LessOrEqual(last - start + 1, pw / 2, $"{look} {w}x{h}: bar across the top at row {y}");
                }
            }
        }

        // A vertical pipe's side nubs never pair up at one height (a peg ladder).
        [Test]
        public void VerticalPipe_NubsAreStaggered()
        {
            int pw = DecorLook.PixelsPerTile, ph = 3 * DecorLook.PixelsPerTile;
            for (int y = 0; y < ph; y++)
            {
                bool left = false, right = false;
                for (int x = 0; x < pw; x++)
                {
                    if (!DecorLook.Pixel(DecorKind.Pipe, x, y, pw, ph)) continue;
                    if (x < pw / 2 - 12) left = true;
                    if (x >= pw / 2 + 12) right = true;
                }
                Assert.IsFalse(left && right, $"nubs on both sides at row {y}");
            }
        }

        // A short cable in a 1-wide rect (2-1, 2-3: 1x2 under the ceiling) hangs: a clamp at the top centre and a
        // cable all the way down near the centre line, never a sideways sag squiggle along the top.
        [TestCase(1, 1)]
        [TestCase(1, 2)]
        [TestCase(1, 3)]
        public void ShortCable_HangsFromAClamp(int w, int h)
        {
            int pw = w * DecorLook.PixelsPerTile, ph = h * DecorLook.PixelsPerTile, cx = pw / 2;
            for (int x = cx - 3; x < cx + 3; x++)
                Assert.IsTrue(DecorLook.Pixel(DecorKind.Cable, x, ph - 1, pw, ph), $"{w}x{h}: clamp at the top centre");
            int lowest = ph;
            for (int y = 0; y < ph; y++)
                for (int x = 0; x < pw; x++)
                {
                    if (!DecorLook.Pixel(DecorKind.Cable, x, y, pw, ph)) continue;
                    Assert.LessOrEqual(Mathf.Abs(x - cx), 4, $"{w}x{h}: ink at ({x},{y}) strays from the hanging line");
                    lowest = Mathf.Min(lowest, y);
                }
            Assert.Less(lowest, 4, $"{w}x{h}: the cable hangs to the bottom of its rect");
        }

        // The ceiling pipe band runs on over decor hanging under the ceiling (decor draws in front of it).
        [Test]
        public void Ambience_PipeBandRunsOnOverDecor()
        {
            var def = ExpectSuccess(Room("#####", "Pc..X", "c decor look=cable"));
            var layout = RoomAmbience.Generate(def);
            Assert.AreEqual(1, layout.Pipes.Count, "one unbroken band");
            Assert.AreEqual(0f, layout.Pipes[0].xMin, 1e-4f, "from the wall, over the decor cell (x 1)");
            Assert.AreEqual(4f, layout.Pipes[0].xMax, 1e-4f, "to the exit");
        }

        [Test]
        public void Ambience_NeverDrawsOnDecor()
        {
            var def = ExpectSuccess(Room("ccccc", "P...X", "c decor look=cable"));
            var layout = RoomAmbience.Generate(def);
            var decor = new Rect(0f, 2f, 5f, 1f);
            foreach (var p in layout.Pillars) Assert.IsFalse(p.Overlaps(decor), "pillar on decor");
            foreach (var d in layout.Dust) Assert.IsFalse(decor.Contains(new Vector2(d.x, d.y)), "dust on decor");
        }

        [Test]
        public void Loader_Decor_UsesTheDrawerHook_WhenSet()
        {
            Decor seen = null;
            Decor.Drawer = d => seen = d;
            var room = Load(Room("..s..", "P...X", "s decor look=sign"));
            Assert.AreSame(room.Decors[0], seen);
            Assert.AreEqual(DecorKind.Sign, seen.Look);
            Assert.IsNull(seen.GetComponentInChildren<SpriteRenderer>(), "no placeholder when a drawer is set");
        }

        [Test]
        public void Loader_Zone_IsAnInvisibleTriggerOnTheTriggerLayer()
        {
            var room = Load(Room("zz..z", "P...X", "z zone"));
            Assert.AreEqual(2, room.Zones.Count);
            var zone = room.Zones[0];
            Assert.AreEqual('z', zone.Symbol);
            Assert.AreEqual(Layers.Trigger, zone.gameObject.layer);
            var box = zone.GetComponent<BoxCollider2D>();
            Assert.IsTrue(box.isTrigger, "never solid");
            Assert.AreEqual(new Vector2(2f, 1f), box.size);
            Assert.AreEqual(new Vector3(1f, 2.5f, 0f), zone.transform.localPosition);
            Assert.IsEmpty(zone.GetComponentsInChildren<Renderer>(true), "not drawn");
        }

        [Test]
        public void Zone_ReportsThePlayerOnly()
        {
            var room = Load(Room("..z..", "P...X", "z zone"));
            var zone = room.Zones[0];
            int entered = 0;
            Zone by = null;
            zone.PlayerEntered += z => { entered++; by = z; };

            zone.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.AreEqual(0, entered, "an echo never counts");

            zone.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(1, entered);
            Assert.AreSame(zone, by);
        }

        [Test]
        public void Unload_RemovesDecorAndZones()
        {
            var room = Load(Room("p...z", "P...X", "p decor look=rail", "z zone"));
            var decor = room.Decors[0];
            var zone = room.Zones[0];
            room.Unload();
            Assert.IsTrue(decor == null && zone == null, "destroyed with the room");
        }
    }
}
