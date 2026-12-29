using System.Linq;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Levels
{
    public class LevelParserTests
    {
        static string Lines(params string[] lines) => string.Join("\n", lines);

        // Same room as the example in docs/LEVEL_FORMAT.md.
        static readonly string Example = Lines(
            "// Format example: shows every feature. Not a real room.", // 1
            "id: example",                                              // 2
            "title: Format Example",                                    // 3
            "loop: 12.5",                                               // 4
            "displayedLoop: 15",                                        // 5
            "maxEchoes: 3",                                             // 6
            "narrator: Narrator_Example",                               // 7
            "---",                                                      // 8
            "######################",                                   // 9  y=7
            "#....................#",                                   // 10 y=6
            "#.^^^^^^......E......#",                                   // 11 y=5
            "#..........#####.....%",                                   // 12 y=4
            "#.......==.......A...#",                                   // 13 y=3
            "#................A..X#",                                   // 14 y=2
            "#.P..a..RRR..b.ssA..X#",                                   // 15 y=1
            "######################",                                   // 16 y=0
            "---",                                                      // 17
            "legend:",                                                  // 18
            "# wall",                                                   // 19
            "P spawn",                                                  // 20
            "X exit",                                                   // 21
            "E fake-exit",                                              // 22
            "a plate",                                                  // 23
            "b plate",                                                  // 24
            "A door",                                                   // 25
            "R hazard visual=red-floor lethal=false",                   // 26
            "^ hazard visual=spikes lethal=true",                       // 27
            "s hazard visual=striped-floor lethal=true",                // 28
            "= platform move=6,0 period=4",                             // 29
            "% cracked-wall",                                           // 30
            "",                                                         // 31
            "links:",                                                   // 32
            "A = a | b");                                               // 33

        // Minimal valid room. Lines: 1 id, 2 title, 3 ---, 4-6 grid, 7 ---, 8 legend:, 9-11 entries.
        static string Minimal(string row4 = ".....", string row5 = "P...X", string extraLegend = null, string extraBlocks = null)
        {
            var lines = new System.Collections.Generic.List<string>
            {
                "id: t", "title: Test", "---",
                row4, row5, "#####",
                "---", "legend:", "# wall", "P spawn", "X exit",
            };
            if (extraLegend != null) lines.AddRange(extraLegend.Split('\n'));
            if (extraBlocks != null) lines.AddRange(extraBlocks.Split('\n'));
            return string.Join("\n", lines);
        }

        static LevelParseResult Parse(string text) => LevelParser.Parse(text, "test.txt");

        static LevelMessage ExpectError(LevelParseResult r, string contains, int line, int column)
        {
            Assert.IsFalse(r.Success, "expected the parse to fail");
            Assert.IsNull(r.Definition);
            var m = r.Errors.FirstOrDefault(e => e.Text.Contains(contains));
            Assert.IsNotNull(m, $"no error containing \"{contains}\". Got:\n{r}");
            Assert.AreEqual(line, m.Line, $"line of: {m}");
            Assert.AreEqual(column, m.Column, $"column of: {m}");
            return m;
        }

        static LevelDefinition ExpectSuccess(string text)
        {
            var r = Parse(text);
            Assert.IsTrue(r.Success, "expected success. Got:\n" + r);
            return r.Definition;
        }

        // ---------- valid file ----------

        [Test]
        public void Example_ParsesWithoutErrorsOrWarnings()
        {
            var r = Parse(Example);
            Assert.IsTrue(r.Success, r.ToString());
            Assert.IsEmpty(r.Messages, r.ToString());
        }

        [Test]
        public void Example_Header()
        {
            var d = ExpectSuccess(Example);
            Assert.AreEqual("example", d.Id);
            Assert.AreEqual("Format Example", d.Title);
            Assert.AreEqual("Narrator_Example", d.NarratorId);
            Assert.AreEqual(12.5f, d.LoopSeconds);
            Assert.AreEqual(15f, d.DisplayedLoopSeconds);
            Assert.AreEqual(3, d.MaxEchoes);
        }

        [Test]
        public void Example_GridAndTiles()
        {
            var d = ExpectSuccess(Example);
            Assert.AreEqual(22, d.Width);
            Assert.AreEqual(8, d.Height);
            Assert.AreEqual(9, d.GridPos.Line);
            Assert.AreEqual(TileType.Wall, d.GetTile(0, 0));
            Assert.AreEqual(TileType.Wall, d.GetTile(21, 7));
            Assert.AreEqual(TileType.Wall, d.GetTile(11, 4)); // the "#####" shelf on line 12
            Assert.AreEqual(TileType.Empty, d.GetTile(1, 1));
            Assert.AreEqual(TileType.Empty, d.GetTile(21, 4)); // cracked wall is an object, not a wall tile
            Assert.AreEqual(TileType.Empty, d.GetTile(-1, 0)); // out of bounds
        }

        [Test]
        public void Example_Objects()
        {
            var d = ExpectSuccess(Example);

            Assert.AreEqual(1, d.Spawns.Count);
            Assert.AreEqual(new Vector2Int(2, 1), d.Spawn);

            Assert.AreEqual(2, d.Exits.Count);
            var real = d.Exits.Single(e => !e.IsFake);
            Assert.AreEqual(new RectInt(20, 1, 1, 2), real.Rect);
            Assert.AreEqual(14, real.Pos.Line);
            Assert.AreEqual(21, real.Pos.Column);
            var fake = d.Exits.Single(e => e.IsFake);
            Assert.AreEqual(new RectInt(14, 5, 1, 1), fake.Rect);

            Assert.AreEqual(2, d.Plates.Count);
            Assert.AreEqual(new RectInt(5, 1, 1, 1), d.FindPlate('a').Rect);
            Assert.AreEqual(new RectInt(13, 1, 1, 1), d.FindPlate('b').Rect);

            var door = d.Doors.Single();
            Assert.AreEqual('A', door.Symbol);
            Assert.AreEqual(new RectInt(17, 1, 1, 3), door.Rect);
            Assert.AreEqual(DoorLogic.Or, door.Logic);
            CollectionAssert.AreEqual(new[] { 'a', 'b' }, door.Plates);

            var mp = d.MovingPlatforms.Single();
            Assert.AreEqual(new RectInt(8, 3, 2, 1), mp.Rect);
            Assert.AreEqual(new Vector2Int(8, 3), mp.Start);
            Assert.AreEqual(new Vector2Int(14, 3), mp.End);
            Assert.AreEqual(4f, mp.PeriodSeconds);

            Assert.AreEqual(new RectInt(21, 4, 1, 1), d.CrackedWalls.Single().Rect);
            Assert.IsEmpty(d.ForgedEchoes);
        }

        [Test]
        public void Example_Hazards()
        {
            var d = ExpectSuccess(Example);
            Assert.AreEqual(3, d.Hazards.Count);

            var red = d.Hazards.Single(h => h.Symbol == 'R');
            Assert.AreEqual(HazardVisual.RedFloor, red.Visual);
            Assert.IsFalse(red.IsLethal);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(8, 1), new Vector2Int(9, 1), new Vector2Int(10, 1) }, red.Cells);

            var spikes = d.Hazards.Single(h => h.Symbol == '^');
            Assert.AreEqual(HazardVisual.Spikes, spikes.Visual);
            Assert.IsTrue(spikes.IsLethal);
            Assert.AreEqual(6, spikes.Cells.Count);

            var striped = d.Hazards.Single(h => h.Symbol == 's');
            Assert.AreEqual(HazardVisual.StripedFloor, striped.Visual);
            Assert.IsTrue(striped.IsLethal);
        }

        [Test]
        public void Defaults_LoopIs15_MaxEchoesIs4_NoDisplayedLoop_NoNarrator()
        {
            var d = ExpectSuccess(Minimal());
            Assert.AreEqual(15f, d.LoopSeconds);
            Assert.AreEqual(4, d.MaxEchoes);
            Assert.IsNull(d.DisplayedLoopSeconds);
            Assert.IsNull(d.NarratorId);
        }

        [Test]
        public void WindowsLineEndings_CommentsAndTrailingSpaces_AreAccepted()
        {
            string text = "// comment\r\nid: t\r\ntitle: Test\r\n---\r\n.....  \r\nP...X\r\n#####\r\n---\r\n// legend next\r\nlegend:\r\n# wall\r\nP spawn\r\nX exit\r\n";
            var d = ExpectSuccess(text);
            Assert.AreEqual(5, d.Width);
        }

        [Test]
        public void TitleMayContainColons()
        {
            var d = ExpectSuccess(Minimal().Replace("title: Test", "title: Exit: Trust Me"));
            Assert.AreEqual("Exit: Trust Me", d.Title);
        }

        [Test]
        public void AndLink_ParsesAsAnd()
        {
            var d = ExpectSuccess(Minimal(row4: "a.b.D", extraLegend: "a plate\nb plate\nD door", extraBlocks: "links:\nD = a & b"));
            var door = d.Doors.Single();
            Assert.AreEqual(DoorLogic.And, door.Logic);
            CollectionAssert.AreEqual(new[] { 'a', 'b' }, door.Plates);
        }

        [Test]
        public void SingleLink_IsAnd()
        {
            var d = ExpectSuccess(Minimal(row4: "a...D", extraLegend: "a plate\nD door", extraBlocks: "links:\nD=a"));
            Assert.AreEqual(DoorLogic.And, d.Doors.Single().Logic);
        }

        // A real exit is saved and spoken by its symbol (EXITS FOUND, `on exit-<symbol>`): one symbol in two
        // separate places would count as one exit, so it is an error (exit review B1).
        [Test]
        public void SameExitSymbolInTwoPlaces_IsAnError()
        {
            ExpectError(Parse(Minimal(row4: "X....", row5: "P...X")), "exit 'X' appears in 2 separate places", 5, 5);
        }

        // Decision 2026-12-29 (two visible exits): each real exit can have its own symbol (X exit 1, O exit 2).
        [Test]
        public void TwoExitSymbols_GiveTwoExits_WithTheirSymbols()
        {
            var d = ExpectSuccess(Minimal(row4: "O....", row5: "P...X", extraLegend: "O exit"));
            Assert.AreEqual(2, d.Exits.Count);
            Assert.IsTrue(d.Exits.All(e => !e.IsFake));
            CollectionAssert.AreEquivalent(new[] { 'X', 'O' }, d.Exits.Select(e => e.Symbol));
            Assert.AreEqual(0, d.Exits.Single(e => e.Symbol == 'O').Rect.x, "O is the one in the first column");
        }

        // ---------- lethality is independent of visual type ----------

        [TestCase("red-floor", "false", HazardVisual.RedFloor, false)]
        [TestCase("red-floor", "true", HazardVisual.RedFloor, true)]
        [TestCase("spikes", "false", HazardVisual.Spikes, false)]
        [TestCase("spikes", "true", HazardVisual.Spikes, true)]
        [TestCase("striped-floor", "false", HazardVisual.StripedFloor, false)]
        [TestCase("striped-floor", "true", HazardVisual.StripedFloor, true)]
        public void Lethality_IsIndependentOfVisual(string visual, string lethal, HazardVisual expectedVisual, bool expectedLethal)
        {
            var d = ExpectSuccess(Minimal(row4: "..H..", extraLegend: $"H hazard visual={visual} lethal={lethal}"));
            var h = d.Hazards.Single();
            Assert.AreEqual(expectedVisual, h.Visual);
            Assert.AreEqual(expectedLethal, h.IsLethal);
        }

        [Test]
        public void PropertyOrder_DoesNotMatter()
        {
            var d = ExpectSuccess(Minimal(row4: "..H..", extraLegend: "H hazard lethal=false visual=spikes"));
            Assert.AreEqual(HazardVisual.Spikes, d.Hazards.Single().Visual);
            Assert.IsFalse(d.Hazards.Single().IsLethal);
        }

        // ---------- errors required by the brief ----------

        [Test]
        public void MissingLethality_IsError()
        {
            var r = Parse(Minimal(row4: "..R..", extraLegend: "R hazard visual=red-floor")); // legend line 12
            ExpectError(r, "no lethal=true/false", 12, 1);
        }

        [Test]
        public void UnevenRows_IsError()
        {
            var r = Parse(Minimal(row5: "P...X."));
            ExpectError(r, "all rows must be the same width", 5, 6);
        }

        [Test]
        public void ShorterRow_IsError()
        {
            var r = Parse(Minimal(row5: "P..X"));
            ExpectError(r, "all rows must be the same width", 5, 5);
        }

        [Test]
        public void UnknownHeaderKey_IsError()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nmxEchoes: 3"));
            var m = ExpectError(r, "unknown header key 'mxEchoes'", 3, 1);
            StringAssert.Contains("maxEchoes", m.Text); // lists the valid keys
        }

        [Test]
        public void HeaderKeys_AreCaseSensitive()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nMaxEchoes: 3"));
            ExpectError(r, "unknown header key 'MaxEchoes'", 3, 1);
        }

        [Test]
        public void MissingSpawn_IsError()
        {
            var r = Parse(Minimal(row5: "....X"));
            ExpectError(r, "room has no spawn", 4, 1);
        }

        [Test]
        public void TwoSpawns_IsError_AtTheSecondOne()
        {
            var r = Parse(Minimal(row4: "..P..", row5: "P...X"));
            var m = ExpectError(r, "2 spawns", 5, 1);
            StringAssert.Contains("line 4, col 3", m.Text);
        }

        [Test]
        public void DoorLinkedToMissingPlate_IsError()
        {
            // links: on line 15 -> "D = a & b": 'b' is at column 9
            var r = Parse(Minimal(row4: "a...D", extraLegend: "a plate\nD door", extraBlocks: "links:\nD = a & b"));
            ExpectError(r, "links to 'b', which is not a plate", 15, 9);
        }

        [Test]
        public void DoorLinkedToNonPlateSymbol_IsError()
        {
            var r = Parse(Minimal(row4: "a...D", extraLegend: "a plate\nD door", extraBlocks: "links:\nD = a | X"));
            ExpectError(r, "links to 'X', which is not a plate", 15, 9);
        }

        [Test]
        public void BadLoopNumber_IsError()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nloop: fifteen"));
            ExpectError(r, "loop must be a number", 3, 7);
        }

        [Test]
        public void BadMaxEchoesNumber_IsError()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nmaxEchoes: 2.5"));
            ExpectError(r, "maxEchoes must be a whole number", 3, 12);
        }

        [Test]
        public void BadPlatformPeriod_IsError()
        {
            var r = Parse(Minimal(row4: "==...", extraLegend: "= platform move=2,0 period=slow"));
            ExpectError(r, "period must be a number", 12, 28);
        }

        // ---------- other errors and warnings ----------

        [Test]
        public void LoopZero_IsError()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nloop: 0"));
            ExpectError(r, "loop must be greater than 0", 3, 7);
        }

        [Test]
        public void NegativeMaxEchoes_IsError_ZeroIsAllowed()
        {
            ExpectError(Parse(Minimal().Replace("title: Test", "title: Test\nmaxEchoes: -1")), "maxEchoes must be 0 or more", 3, 12);
            Assert.AreEqual(0, ExpectSuccess(Minimal().Replace("title: Test", "title: Test\nmaxEchoes: 0")).MaxEchoes);
        }

        [Test]
        public void DuplicateHeaderKey_IsError()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\ntitle: Again"));
            ExpectError(r, "set twice", 3, 1);
        }

        [Test]
        public void MissingId_IsError()
        {
            var r = Parse(Minimal().Replace("id: t\n", ""));
            ExpectError(r, "missing required header key 'id'", 2, 1);
        }

        [Test]
        public void MissingGridSeparator_IsError()
        {
            var r = Parse("id: t\ntitle: Test\n---\nP...X\n#####\nlegend:\n# wall");
            Assert.IsFalse(r.Success);
            Assert.IsTrue(r.Errors.Any(e => e.Text.Contains("missing '---' line after the grid")), r.ToString());
        }

        [Test]
        public void SymbolNotInLegend_IsError()
        {
            var r = Parse(Minimal(row4: "..?.."));
            ExpectError(r, "symbol '?' is not in the legend", 4, 3);
        }

        [Test]
        public void WhitespaceInGrid_IsError()
        {
            var r = Parse(Minimal(row4: ".. .."));
            ExpectError(r, "whitespace inside a grid row", 4, 3);
        }

        [Test]
        public void UnknownKind_IsError()
        {
            var r = Parse(Minimal(row4: "..L..", extraLegend: "L ladder"));
            ExpectError(r, "unknown kind 'ladder'", 12, 3);
        }

        [Test]
        public void UnknownHazardVisual_IsError()
        {
            var r = Parse(Minimal(row4: "..H..", extraLegend: "H hazard visual=lava lethal=true"));
            ExpectError(r, "unknown hazard visual 'lava'", 12, 17);
        }

        [Test]
        public void BadLethalValue_IsError()
        {
            var r = Parse(Minimal(row4: "..H..", extraLegend: "H hazard visual=spikes lethal=yes"));
            ExpectError(r, "lethal must be 'true' or 'false'", 12, 31);
        }

        [Test]
        public void UnknownHazardProperty_IsError()
        {
            var r = Parse(Minimal(row4: "..H..", extraLegend: "H hazard visual=spikes lethal=true dmg=3"));
            ExpectError(r, "unknown property 'dmg'", 12, 36);
        }

        [Test]
        public void PropertyOnSimpleKind_IsError()
        {
            var r = Parse(Minimal(row4: "a....", extraLegend: "a plate lethal=true"));
            ExpectError(r, "takes no properties", 12, 9);
        }

        [Test]
        public void DuplicateLegendSymbol_IsError()
        {
            var r = Parse(Minimal(extraLegend: "P exit"));
            ExpectError(r, "defined twice", 12, 1);
        }

        [Test]
        public void MixedAndOr_IsError()
        {
            var r = Parse(Minimal(row4: "abc.D", extraLegend: "a plate\nb plate\nc plate\nD door", extraBlocks: "links:\nD = a & b | c"));
            ExpectError(r, "can't mix & and |", 17, 11);
        }

        [Test]
        public void DoorWithoutLinks_IsError()
        {
            var r = Parse(Minimal(row4: "a...D", extraLegend: "a plate\nD door"));
            ExpectError(r, "door 'D' has no links", 4, 5);
        }

        [Test]
        public void LinkToNonDoor_IsError()
        {
            var r = Parse(Minimal(row4: "a....", extraLegend: "a plate", extraBlocks: "links:\nX = a"));
            ExpectError(r, "'X' is declared as 'exit', not 'door'", 14, 1);
        }

        [Test]
        public void PlateInTwoPlaces_IsError()
        {
            var r = Parse(Minimal(row4: "a.a.D", extraLegend: "a plate\nD door", extraBlocks: "links:\nD = a"));
            ExpectError(r, "appears in 2 separate places", 4, 3);
        }

        [Test]
        public void NonRectangularDoor_IsError()
        {
            // L-shaped door: one connected block, but not a rectangle
            var r = Parse(Minimal(row4: "a..DD", row5: "P..DX", extraLegend: "a plate\nD door", extraBlocks: "links:\nD = a"));
            ExpectError(r, "must be a filled rectangle", 4, 4);
        }

        [Test]
        public void UnknownBlock_IsError()
        {
            var r = Parse(Minimal(extraBlocks: "triggers:\nfoo"));
            ExpectError(r, "unknown block 'triggers:'", 12, 1);
        }

        [Test]
        public void PlatformEndOutsideGrid_IsError()
        {
            var r = Parse(Minimal(row4: "==...", extraLegend: "= platform move=4,0 period=3"));
            ExpectError(r, "outside the 5x3 grid", 12, 1);
        }

        [Test]
        public void PlatformWithoutPeriod_IsError()
        {
            var r = Parse(Minimal(row4: "==...", extraLegend: "= platform move=2,0"));
            ExpectError(r, "has no period=", 12, 1);
        }

        [Test]
        public void ZeroPeriod_IsError()
        {
            var r = Parse(Minimal(row4: "==...", extraLegend: "= platform move=2,0 period=0"));
            ExpectError(r, "period must be greater than 0", 12, 1);
        }

        [Test]
        public void OnlyFakeExit_IsError()
        {
            var r = Parse(Minimal(row5: "P...E", extraLegend: "E fake-exit"));
            ExpectError(r, "no real exit", 4, 1);
        }

        [Test]
        public void UnusedPlate_IsWarning()
        {
            var r = Parse(Minimal(row4: "a....", extraLegend: "a plate"));
            Assert.IsTrue(r.Success, r.ToString());
            var w = r.Warnings.Single(m => m.Text.Contains("not linked to any door"));
            Assert.AreEqual(4, w.Line);
            Assert.AreEqual(1, w.Column);
        }

        [Test]
        public void UnusedLegendSymbol_IsWarning()
        {
            var r = Parse(Minimal(extraLegend: "E fake-exit"));
            Assert.IsTrue(r.Success, r.ToString());
            Assert.AreEqual(12, r.Warnings.Single(m => m.Text.Contains("not used in the grid")).Line);
        }

        [Test]
        public void ForgedBlock_IsParsedIntoTypedEntries()
        {
            var r = Parse(Minimal(extraBlocks: "forged:\necho=2 at=6.5 action=step-off dx=-1"));
            Assert.IsTrue(r.Success, r.ToString());
            Assert.IsEmpty(r.Warnings);
            var f = r.Definition.ForgedEchoes.Single();
            Assert.AreEqual("2", f.Values["echo"]);
            Assert.AreEqual(2, f.EchoNumber);
            Assert.AreEqual(6.5f, f.AtSeconds);
            Assert.AreEqual(ForgedAction.StepOff, f.Action);
            Assert.AreEqual(-1f, f.Dx);
            Assert.AreEqual(13, f.Pos.Line);
        }

        static LevelParseResult ParseForged(string line) => Parse(Minimal(extraBlocks: "forged:\n" + line));

        [Test]
        public void Forged_MissingRequiredKey_IsError()
        {
            ExpectError(ParseForged("echo=2 action=step-off dx=-1"), "needs at=", 13, 1);
            ExpectError(ParseForged("at=2 action=step-off dx=-1"), "needs echo=", 13, 1);
            ExpectError(ParseForged("echo=2 at=2 dx=-1"), "needs action=", 13, 1);
        }

        [Test]
        public void Forged_StepOffWithoutDx_IsError()
        {
            ExpectError(ParseForged("echo=2 at=1 action=step-off"), "action=step-off needs dx=", 13, 1);
        }

        [Test]
        public void Forged_UnknownKey_IsError()
        {
            ExpectError(ParseForged("echo=2 at=1 action=step-off dx=1 when=3"), "unknown forged: key 'when'", 13, 34);
        }

        [Test]
        public void Forged_UnknownAction_IsError()
        {
            ExpectError(ParseForged("echo=2 at=1 action=jump dx=1"), "unknown forged action 'jump'", 13, 20);
        }

        [Test]
        public void Forged_BadNumbers_AreErrors()
        {
            ExpectError(ParseForged("echo=two at=1 action=step-off dx=1"), "echo must be a whole number", 13, 6);
            ExpectError(ParseForged("echo=2 at=soon action=step-off dx=1"), "at must be a number of seconds", 13, 11);
            ExpectError(ParseForged("echo=2 at=1 action=step-off dx=left"), "dx must be a number of tiles", 13, 32);
        }

        [Test]
        public void Forged_KeyTwiceOrNotKeyValue_IsError()
        {
            ExpectError(ParseForged("echo=2 echo=3 at=1 action=step-off dx=1"), "property 'echo' is set twice", 13, 8);
            ExpectError(ParseForged("echo=2 at=1 step-off dx=1"), "expected 'key=value' in the forged: block", 13, 13);
        }

        [Test]
        public void Forged_ValidatorRules_AreErrors()
        {
            ExpectError(ParseForged("echo=5 at=1 action=step-off dx=1"), "can never exist: maxEchoes is 4", 13, 1);
            ExpectError(ParseForged("echo=0 at=1 action=step-off dx=1"), "must be 1 or more", 13, 1);
            ExpectError(ParseForged("echo=2 at=15 action=step-off dx=1"), "must be from 0 to less than the loop length", 13, 1);
            ExpectError(ParseForged("echo=2 at=-1 action=step-off dx=1"), "must be from 0 to less than the loop length", 13, 1);
            ExpectError(ParseForged("echo=2 at=1 action=step-off dx=0"), "non-zero dx", 13, 1);
            ExpectError(ParseForged("echo=2 at=1 action=step-off dx=1\necho=2 at=3 action=step-off dx=-1"), "echo 2 is forged twice (first on line 13)", 14, 1);
        }

        [Test]
        public void ForgedFixture_ParsesWithoutMessages()
        {
            var r = Parse(LevelFixtures.ForgedRoom);
            Assert.IsTrue(r.Success, r.ToString());
            Assert.IsEmpty(r.Messages, r.ToString());
            var f = r.Definition.ForgedEchoes.Single();
            Assert.AreEqual(2, f.EchoNumber);
            Assert.AreEqual(-1f, f.Dx);
        }

        // ---------- crash dialog (3-1) ----------

        [Test]
        public void CrashFixture_MostlyDialog_ParsesWithoutMessages()
        {
            var r = Parse(LevelFixtures.CrashRoom);
            Assert.IsTrue(r.Success, r.ToString());
            Assert.IsEmpty(r.Messages, r.ToString());
            var d = r.Definition;

            Assert.AreEqual(2, d.Dialogs.Count);
            var title = d.Dialogs.Single(x => x.Symbol == 'T');
            Assert.AreEqual(15, title.Cells.Count);
            Assert.IsTrue(title.Cells.All(c => c.y == 9 && c.x >= 4 && c.x <= 18));
            Assert.AreEqual(15 + 8, d.Dialogs.Single(x => x.Symbol == 'F').Cells.Count);
            Assert.AreEqual(24, d.Tiles.Count(t => t == TileType.Wall), "only the floor is wall");
            Assert.AreEqual(TileType.Empty, d.GetTile(4, 9), "dialog cells are not wall tiles");

            Assert.AreEqual(2, d.DialogButtons.Count);
            var close = d.DialogButtons.Single(b => b.IsClose);
            Assert.AreEqual('C', close.Symbol);
            Assert.AreEqual(new RectInt(15, 5, 3, 1), close.Rect);
            var report = d.DialogButtons.Single(b => !b.IsClose);
            Assert.AreEqual(new RectInt(10, 5, 4, 1), report.Rect);
        }

        [Test]
        public void DialogKinds_TakeNoProperties()
        {
            ExpectError(Parse(Minimal(row4: "C....", extraLegend: "C close-button lethal=true")), "'close-button' takes no properties", 12, 16);
        }

        [Test]
        public void CloseButton_InTwoPlaces_IsError()
        {
            ExpectError(Parse(Minimal(row4: "C...C", extraLegend: "C close-button")), "close-button 'C' appears in 2 separate places", 4, 5);
        }

        [Test]
        public void Dialog_AnyShape_IsAccepted()
        {
            var d = ExpectSuccess(Minimal(row4: "TT.T.", extraLegend: "T dialog"));
            Assert.AreEqual(3, d.Dialogs.Single().Cells.Count);
        }

        [Test]
        public void Messages_IncludeSourceRoomIdLineAndColumn()
        {
            var r = Parse(Minimal().Replace("title: Test", "title: Test\nloop: x"));
            Assert.AreEqual("test.txt [room t] (3,7): error: loop must be a number of seconds (e.g. 'loop: 15' or 'loop: 12.5'), got 'x'",
                r.Errors.Single().ToString());
        }

        [Test]
        public void NullOrEmptyText_ReturnsErrors_DoesNotThrow()
        {
            Assert.IsFalse(LevelParser.Parse(null, "x").Success);
            Assert.IsFalse(LevelParser.Parse("", "x").Success);
            Assert.IsFalse(LevelParser.Parse("---\n---\n", "x").Success);
        }
    }
}
