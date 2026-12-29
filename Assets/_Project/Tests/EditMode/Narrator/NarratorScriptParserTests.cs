using System.IO;
using Echoes.Levels;
using Echoes.Narrator;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    public class NarratorScriptParserTests
    {
        const string Sample = @"
// comment
[Room_A]
say: Hello there.
claim true exit: Reach the exit.
claim false striped-floor deadly: The striped floor kills: really.
claim false plate: Two plates.
on first-echo: That is you.
on room-completed: Done.
on room-completed: Really done.

[Room_B]
lies: not-counted
claim false door: Never counted.
";

        static string DataPath => Path.Combine(Application.dataPath, "_Project/Data/Narrator/Resources/EchoesNarrator.txt");

        [Test]
        public void Sample_ParsesLinesClaimsAndReactions()
        {
            var r = NarratorScriptParser.Parse(Sample);
            Assert.IsTrue(r.Success, r.ToString());
            Assert.AreEqual(2, r.Scripts.Count);

            var a = r.Scripts.Get("Room_A");
            Assert.AreEqual(4, a.Lines.Count);
            Assert.AreEqual("Hello there.", a.Lines[0].Text);
            Assert.IsFalse(a.Lines[0].IsClaim);
            Assert.IsNull(a.Lines[0].Subject);

            Assert.IsTrue(a.Lines[1].IsClaim);
            Assert.IsTrue(a.Lines[1].IsTrue);
            Assert.AreEqual(LieSubjects.Exit, a.Lines[1].Subject);

            var stripes = a.Lines[2];
            Assert.IsTrue(stripes.IsLie);
            Assert.AreEqual("The striped floor kills: really.", stripes.Text, "text may contain ':'");
            Assert.AreEqual(ClaimSays.Deadly, stripes.Says);
            Assert.AreEqual(ClaimSays.Deadly, a.SaysAbout(LieSubjects.StripedFloor));
            Assert.AreEqual(ClaimSays.None, a.SaysAbout(LieSubjects.Spikes));

            Assert.AreEqual(2, a.Lies.Count);
            Assert.AreEqual(2, a.CountedLies);
            Assert.AreEqual("Room_A#0", a.LieKey(0));
            Assert.AreEqual("Room_A#1", a.LieKey(1));

            Assert.AreEqual("That is you.", a.Reactive(NarratorEvent.FirstEcho)[0].Text);
            Assert.AreEqual(2, a.Reactive(NarratorEvent.RoomCompleted).Count);
            Assert.AreEqual(0, a.Reactive(NarratorEvent.FirstDeath).Count);
            Assert.IsTrue(a.CountsLies);

            var b = r.Scripts.Get("Room_B");
            Assert.IsFalse(b.CountsLies);
            Assert.AreEqual(1, b.Lies.Count);
            Assert.AreEqual(0, b.CountedLies);
        }

        [Test]
        public void MissingIds_GiveNoScript()
        {
            var r = NarratorScriptParser.Parse(Sample);
            Assert.IsNull(r.Scripts.Get(null));
            Assert.IsNull(r.Scripts.Get(""));
            Assert.IsNull(r.Scripts.Get("Nope"));
            Assert.AreEqual(0, NarratorScriptParser.Parse(null).Scripts.Count);
        }

        [TestCase("say: outside a section", "outside")]
        [TestCase("[A]\nshout: hi", "unknown keyword")]
        [TestCase("[A]\nsay hi", "expected")]
        [TestCase("[A]\nsay:", "empty text")]
        [TestCase("[A]\nclaim maybe plate: x", "'true' or 'false'")]
        [TestCase("[A]\nclaim false lava: x", "unknown subject")]
        [TestCase("[A]\nclaim false plate deadly: x", "only for hazard")]
        [TestCase("[A]\nclaim false spikes sharp: x", "'deadly' or 'safe'")]
        [TestCase("[A]\nclaim false: x", "expected 'claim")]
        [TestCase("[A]\non first-hug: x", "unknown event")]
        [TestCase("[A]\non: x", "argument")]
        [TestCase("[A]\nlies: maybe", "not-counted")]
        [TestCase("[A]\n[A]", "twice")]
        [TestCase("[A B]", "bad script id")]
        [TestCase("[A", "bad section")]
        public void BadInput_IsReportedWithLineNumber_NeverThrows(string text, string expected)
        {
            var r = NarratorScriptParser.Parse(text, "test");
            Assert.IsFalse(r.Success);
            StringAssert.Contains(expected, r.ToString());
            StringAssert.StartsWith("test (", r.Errors[0]);
        }

        [Test]
        public void BadLine_IsSkipped_RestStillLoads()
        {
            var r = NarratorScriptParser.Parse("[A]\nsay: one\nshout: two\nsay: three");
            Assert.AreEqual(1, r.Errors.Count);
            StringAssert.Contains("(3)", r.Errors[0]);
            Assert.AreEqual(2, r.Scripts.Get("A").Lines.Count);
        }

        [Test]
        public void EventNames_RoundTrip()
        {
            for (int i = 0; i < NarratorEvents.Count; i++)
            {
                var e = (NarratorEvent)i;
                Assert.IsTrue(NarratorEvents.TryParse(NarratorEvents.NameOf(e), out var back));
                Assert.AreEqual(e, back);
            }
        }

        // ---------- zones and player-on-echo ----------

        [Test]
        public void ZoneLines_AreKeptPerSymbol_InFileOrder()
        {
            var r = NarratorScriptParser.Parse("[A]\non zone-Z: First.\non zone-Z: Second.\non zone-q: Other.\non first-echo: Echo.");
            Assert.IsTrue(r.Success, r.ToString());
            var a = r.Scripts.Get("A");
            Assert.AreEqual(2, a.ZoneReactive('Z').Count);
            Assert.AreEqual("First.", a.ZoneReactive('Z')[0].Text);
            Assert.AreEqual("Second.", a.ZoneReactive('Z')[1].Text);
            Assert.AreEqual("Other.", a.ZoneReactive('q')[0].Text);
            Assert.AreEqual(0, a.ZoneReactive('x').Count);
            CollectionAssert.AreEquivalent(new[] { 'Z', 'q' }, a.ZoneSymbols);
            Assert.AreEqual(1, a.Reactive(NarratorEvent.FirstEcho).Count, "zone lines are not enum events");
        }

        [TestCase("on zone-: Empty.")]
        [TestCase("on zone-ZZ: Two characters.")]
        [TestCase("on zone-.: Dot.")]
        public void BadZoneName_IsAnError(string line)
        {
            var r = NarratorScriptParser.Parse("[A]\n" + line + "\nsay: Still loads.");
            Assert.AreEqual(1, r.Errors.Count, r.ToString());
            StringAssert.Contains("(2)", r.Errors[0]);
            StringAssert.Contains("zone-<symbol>", r.Errors[0]);
            Assert.AreEqual(1, r.Scripts.Get("A").Lines.Count);
        }

        // ---------- exit-<symbol> ----------

        [Test]
        public void ExitLines_AreKeptPerSymbol_InFileOrder_ApartFromZones()
        {
            var r = NarratorScriptParser.Parse("[A]\non exit-X: Left.\non exit-O: Right.\non exit-O: Right again.\non zone-X: Zone.\non room-completed: Done.");
            Assert.IsTrue(r.Success, r.ToString());
            var a = r.Scripts.Get("A");
            Assert.AreEqual(1, a.ExitReactive('X').Count);
            Assert.AreEqual("Left.", a.ExitReactive('X')[0].Text);
            Assert.AreEqual(2, a.ExitReactive('O').Count);
            Assert.AreEqual("Right again.", a.ExitReactive('O')[1].Text);
            Assert.AreEqual(0, a.ExitReactive('Q').Count);
            CollectionAssert.AreEquivalent(new[] { 'X', 'O' }, a.ExitSymbols);
            CollectionAssert.AreEquivalent(new[] { 'X' }, a.ZoneSymbols, "zone-X is a zone line, not an exit line");
            Assert.AreEqual("Zone.", a.ZoneReactive('X')[0].Text);
            Assert.AreEqual(1, a.Reactive(NarratorEvent.RoomCompleted).Count);
        }

        [TestCase("on exit-: Empty.")]
        [TestCase("on exit-XO: Two characters.")]
        [TestCase("on exit-.: Dot.")]
        public void BadExitName_IsAnError(string line)
        {
            var r = NarratorScriptParser.Parse("[A]\n" + line + "\nsay: Still loads.");
            Assert.AreEqual(1, r.Errors.Count, r.ToString());
            StringAssert.Contains("(2)", r.Errors[0]);
            StringAssert.Contains("exit-<symbol>", r.Errors[0]);
            Assert.AreEqual(1, r.Scripts.Get("A").Lines.Count);
        }

        [Test]
        public void ZoneLine_WithoutText_IsAnError()
        {
            var r = NarratorScriptParser.Parse("[A]\non zone-Z:");
            Assert.AreEqual(1, r.Errors.Count, r.ToString());
            StringAssert.Contains("empty text", r.Errors[0]);
        }

        [Test]
        public void PlayerOnEcho_IsAnEvent()
        {
            Assert.AreEqual("player-on-echo", NarratorEvents.NameOf(NarratorEvent.PlayerOnEcho));
            var r = NarratorScriptParser.Parse("[A]\non player-on-echo: Bold.");
            Assert.IsTrue(r.Success, r.ToString());
            Assert.AreEqual("Bold.", r.Scripts.Get("A").Reactive(NarratorEvent.PlayerOnEcho)[0].Text);
        }

        [Test]
        public void UnknownEvent_ErrorListsZones()
        {
            var r = NarratorScriptParser.Parse("[A]\non nowhere: Hm.");
            Assert.AreEqual(1, r.Errors.Count);
            StringAssert.Contains("player-on-echo", r.Errors[0]);
            StringAssert.Contains("zone-<symbol>", r.Errors[0]);
            StringAssert.Contains("exit-<symbol>", r.Errors[0]);
        }

        // Every `on exit-<symbol>` in the game data names a real exit of a room that uses that script.
        [Test]
        public void GameData_ExitLinesNameARealExit()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            var exitsByScript = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<char>>();
            string folder = Path.Combine(Application.dataPath, "_Project/Data/Levels");
            foreach (var file in Directory.GetFiles(folder, "*.txt"))
            {
                var parsed = LevelParser.Parse(File.ReadAllText(file), Path.GetFileName(file));
                if (!parsed.Success || string.IsNullOrEmpty(parsed.Definition.NarratorId)) continue;
                if (!exitsByScript.TryGetValue(parsed.Definition.NarratorId, out var set))
                    exitsByScript[parsed.Definition.NarratorId] = set = new System.Collections.Generic.HashSet<char>();
                foreach (var e in parsed.Definition.Exits)
                    if (!e.IsFake) set.Add(e.Symbol);
            }
            foreach (var room in scripts.Rooms)
                foreach (char exit in room.ExitSymbols)
                    Assert.IsTrue(exitsByScript.TryGetValue(room.Id, out var set) && set.Contains(exit),
                        $"[{room.Id}] has 'on exit-{exit}' but no room using it has a real exit '{exit}'");
        }

        // Every `on zone-<symbol>` in the game data names a zone of a room that uses that script.
        [Test]
        public void GameData_ZoneLinesNameARealZone()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            var zonesByScript = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<char>>();
            string folder = Path.Combine(Application.dataPath, "_Project/Data/Levels");
            foreach (var file in Directory.GetFiles(folder, "*.txt"))
            {
                var parsed = LevelParser.Parse(File.ReadAllText(file), Path.GetFileName(file));
                if (!parsed.Success || string.IsNullOrEmpty(parsed.Definition.NarratorId)) continue;
                if (!zonesByScript.TryGetValue(parsed.Definition.NarratorId, out var set))
                    zonesByScript[parsed.Definition.NarratorId] = set = new System.Collections.Generic.HashSet<char>();
                foreach (var z in parsed.Definition.Zones) set.Add(z.Symbol);
            }
            foreach (var room in scripts.Rooms)
                foreach (char zone in room.ZoneSymbols)
                    Assert.IsTrue(zonesByScript.TryGetValue(room.Id, out var set) && set.Contains(zone),
                        $"[{room.Id}] has 'on zone-{zone}' but no room using it has a zone '{zone}'");
        }

        // ---------- the real data file ----------

        [Test]
        public void GameData_ParsesWithoutErrors_AndIsMarkedDraft()
        {
            string text = File.ReadAllText(DataPath);
            StringAssert.StartsWith("// DRAFT", text.TrimStart('﻿'));
            var r = NarratorScriptParser.Parse(text, "EchoesNarrator.txt");
            Assert.IsTrue(r.Success, r.ToString());
        }

        [TestCase("Narrator_1_1", 0)]
        [TestCase("Narrator_1_2", 0)]
        [TestCase("Narrator_1_3", 0)]
        [TestCase("Narrator_1_4", 1)]
        [TestCase("Narrator_2_1", 1)]
        [TestCase("Narrator_2_3", 1)]
        [TestCase("Narrator_3_1", 2)]
        [TestCase("Narrator_3_2", 1)]
        [TestCase("Narrator_3_4", 0)]
        [TestCase("Narrator_Title", 0)]
        public void GameData_CountedLiesPerRoom(string id, int lies)
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            var script = scripts.Get(id);
            Assert.IsNotNull(script, id);
            Assert.AreEqual(lies, script.CountedLies);
        }

        [Test]
        public void GameData_LieSubjectsAsDecided()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            Assert.AreEqual(LieSubjects.DoorOnePlate, scripts.Get("Narrator_1_4").Lies[0].Subject);
            Assert.AreEqual(LieSubjects.StripedFloor, scripts.Get("Narrator_2_1").Lies[0].Subject);
            Assert.AreEqual(ClaimSays.Deadly, scripts.Get("Narrator_2_1").Lies[0].Says);
            Assert.AreEqual(LieSubjects.FakeExit, scripts.Get("Narrator_2_3").Lies[0].Subject);
            Assert.AreEqual(LieSubjects.CloseButton, scripts.Get("Narrator_3_1").Lies[0].Subject);
            Assert.AreEqual(LieSubjects.ForgedPlate, scripts.Get("Narrator_3_2").Lies[0].Subject);
            Assert.IsFalse(scripts.Get("Narrator_3_4").CountsLies);
        }

        // 1-1 (DECISIONS 2026-12-27): one TRUE warning about the pit spikes, said at the start, and a first-death
        // reaction. A true claim is never a lie, so 1-1 still counts 0 lies.
        [Test]
        public void GameData_1_1_TrueSpikesWarning_AndFirstDeathLine()
        {
            var script = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts.Get("Narrator_1_1");
            NarratorLine spikes = null;
            foreach (var line in script.Lines)
                if (line.IsClaim && line.Subject == LieSubjects.Spikes) spikes = line;
            Assert.IsNotNull(spikes, "1-1 has a claim about the spikes");
            Assert.IsTrue(spikes.IsTrue, "the spikes claim is true");
            Assert.IsFalse(spikes.IsLie);
            Assert.AreEqual(ClaimSays.Deadly, spikes.Says);
            Assert.Less(IndexOf(script, spikes), 3, "said early, before the player reaches the pit");
            Assert.AreEqual(0, script.Lies.Count);
            Assert.AreEqual(1, script.Reactive(NarratorEvent.FirstDeath).Count);
        }

        static int IndexOf(RoomScript script, NarratorLine line)
        {
            for (int i = 0; i < script.Lines.Count; i++)
                if (script.Lines[i] == line) return i;
            return -1;
        }

        [Test]
        public void GameData_LinesAreShort()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            foreach (var room in scripts.Rooms)
            {
                foreach (var line in room.Lines)
                    Assert.LessOrEqual(line.Text.Length, 70, $"{room.Id} line {line.SourceLine}");
                for (int e = 0; e < NarratorEvents.Count; e++)
                    foreach (var line in room.Reactive((NarratorEvent)e))
                        Assert.LessOrEqual(line.Text.Length, 70, $"{room.Id} line {line.SourceLine}");
                foreach (char zone in room.ZoneSymbols)
                    foreach (var line in room.ZoneReactive(zone))
                        Assert.LessOrEqual(line.Text.Length, 70, $"{room.Id} line {line.SourceLine}");
                foreach (char exit in room.ExitSymbols)
                    foreach (var line in room.ExitReactive(exit))
                        Assert.LessOrEqual(line.Text.Length, 70, $"{room.Id} line {line.SourceLine}");
            }
        }

        // Every room file that names a narrator script has one in the data.
        [Test]
        public void GameData_HasAScriptForEveryRoomThatNamesOne()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            string folder = Path.Combine(Application.dataPath, "_Project/Data/Levels");
            int checkedRooms = 0;
            foreach (var file in Directory.GetFiles(folder, "*.txt"))
            {
                var parsed = LevelParser.Parse(File.ReadAllText(file), Path.GetFileName(file));
                if (!parsed.Success || string.IsNullOrEmpty(parsed.Definition.NarratorId)) continue;
                checkedRooms++;
                Assert.IsTrue(scripts.Contains(parsed.Definition.NarratorId),
                    $"{Path.GetFileName(file)}: no [{parsed.Definition.NarratorId}] section in the narrator data");
            }
            Assert.Greater(checkedRooms, 0);
        }
    }
}
