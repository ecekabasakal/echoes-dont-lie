using System.IO;
using System.Linq;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Ending
{
    // Room 3-4's data: the room file, its place in the order and its narrator script.
    public class FinalRoomDataTests
    {
        static string DataPath(string relative) => Path.Combine(Application.dataPath, "_Project/Data", relative);

        static LevelDefinition Room(string id)
        {
            var r = LevelParser.Parse(File.ReadAllText(DataPath("Levels/" + id + ".txt")), id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        [Test]
        public void Room3_4_IsTheFinalRoom_AndPlaysLast()
        {
            var def = Room("3-4");
            Assert.IsTrue(def.IsFinalRoom);
            Assert.AreEqual(15f, def.LoopSeconds, "the countdown");
            Assert.AreEqual(0, def.MaxEchoes);
            Assert.AreEqual("Narrator_3_4", def.NarratorId);
            Assert.AreEqual(1, def.CrackedWalls.Count);
            Assert.AreEqual(1, def.Exits.Count(e => !e.IsFake));

            var ids = RoomOrder.ParseIds(File.ReadAllText(DataPath("RoomOrder.txt")));
            Assert.AreEqual("3-4", ids[ids.Count - 1]);
            Assert.AreEqual("3-2", ids[ids.Count - 2]);
            foreach (var id in ids.Take(ids.Count - 1)) Assert.IsFalse(Room(id).IsFinalRoom, id);
        }

        // The corridor's end is reachable along the floor only through the cracked wall, and is off the first
        // screen (32 columns) while the wall and the spawn are on it.
        [Test]
        public void Room3_4_CorridorEndIsBehindTheCrack()
        {
            var def = Room("3-4");
            var spawn = def.Spawn;
            var wall = def.CrackedWalls[0].Rect;
            var end = def.Exits.Single(e => !e.IsFake).Rect;
            Assert.Less(spawn.x, wall.xMin);
            Assert.Less(wall.xMax, end.xMin);
            Assert.LessOrEqual(wall.xMax, 32, "the wall is on screen");
            Assert.GreaterOrEqual(end.xMin, 32, "the corridor's end is off screen");
            Assert.AreEqual(spawn.y, end.yMin, "same floor");
            Assert.LessOrEqual(wall.yMin, spawn.y);
            Assert.Greater(wall.yMax, spawn.y + 1, "the crack blocks a standing player");

            for (int x = spawn.x; x < end.xMin; x++)
            {
                Assert.AreEqual(TileType.Wall, def.GetTile(x, spawn.y - 1), $"floor under x {x}");
                bool inCrack = x >= wall.xMin && x < wall.xMax;
                for (int y = spawn.y; y < spawn.y + 2; y++)
                    if (!inCrack) Assert.AreEqual(TileType.Empty, def.GetTile(x, y), $"open at ({x},{y})");
            }
        }

        [Test]
        public void Narrator3_4_HasTheFinalEvents_AndCountsNothing()
        {
            string path = DataPath("Narrator/Resources/EchoesNarrator.txt");
            var result = NarratorScriptParser.Parse(File.ReadAllText(path));
            Assert.IsTrue(result.Success, result.ToString());
            var s = result.Scripts.Get("Narrator_3_4");
            Assert.IsNotNull(s);
            Assert.IsFalse(s.CountsLies);
            Assert.AreEqual(0, s.CountedLies);
            Assert.AreEqual("THIS TIME, DO NOTHING. JUST WAIT.", s.Lines[0].Text);
            Assert.AreEqual(1, s.Reactive(NarratorEvent.Countdown10).Count);
            Assert.AreEqual(1, s.Reactive(NarratorEvent.Countdown5).Count);
            Assert.AreEqual(2, s.Reactive(NarratorEvent.Disobey).Count);
            Assert.AreEqual(1, s.Reactive(NarratorEvent.Obey).Count);
        }

        [Test]
        public void FinalEvents_HaveDataNames()
        {
            Assert.AreEqual("countdown-10", NarratorEvents.NameOf(NarratorEvent.Countdown10));
            Assert.AreEqual("countdown-5", NarratorEvents.NameOf(NarratorEvent.Countdown5));
            Assert.AreEqual("disobey", NarratorEvents.NameOf(NarratorEvent.Disobey));
            Assert.AreEqual("obey", NarratorEvents.NameOf(NarratorEvent.Obey));
        }

        // A narration of 3-4 adds nothing to the lie totals.
        [Test]
        public void Narration3_4_TellsNoLie()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath("Narrator/Resources/EchoesNarrator.txt"))).Scripts;
            var ledger = new LieLedger();
            ledger.MarkTold("Narrator_1_4#0");
            var room = new RoomNarration(scripts.Get("Narrator_3_4"), new NarratorQueue(), ledger);
            room.Begin();
            room.Trigger(NarratorEvent.Disobey, true);
            room.EchoTouched(Echoes.Narrator.LieSubjects.WallCrack);
            Assert.AreEqual(1, ledger.ToldCount);
            Assert.AreEqual(0, ledger.CaughtCount);
        }
    }

    public class NarratorBoxFinalLayoutTests
    {
        GameObject root;
        NarratorBox box;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("NarratorBoxFinalLayoutTests");
            box = NarratorBox.Create(root.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static NarratorQueue Typed(string text, int chars)
        {
            var q = new NarratorQueue();
            q.Enqueue(new NarratorLine(text));
            q.Tick(0f);
            if (chars > 0) q.Tick(chars / q.CharsPerSecond + 1e-4f);
            return q;
        }

        [Test]
        public void FinalLayout_ShowsTheLineAtTheTop_LayoutStableWhileTyping()
        {
            box.SetLayout(NarratorBox.Layout.FinalInstruction);
            var q = Typed("THIS TIME, DO NOTHING. JUST WAIT.", 4);
            box.Show(q, 0f);
            Assert.IsTrue(box.IsVisible);
            Assert.IsFalse(box.Box.gameObject.activeSelf);
            Assert.AreEqual("NARRATOR // FINAL INSTRUCTION", box.LabelText);
            Assert.AreEqual("THIS", box.VisibleText);
            StringAssert.StartsWith("THIS<color=#00000000> TIME,", box.LineText);

            box.SetLayout(NarratorBox.Layout.Box);
            box.Show(q, 0f);
            Assert.IsFalse(box.FinalRoot.gameObject.activeSelf);
            Assert.AreEqual("THIS", box.LineText, "the bottom box is unchanged");
        }

        [Test]
        public void Glitch_CorruptsSomeCharacters_Deterministically()
        {
            const string text = "Sta... stay. Stay. St...";
            string a = NarratorBox.Corrupt(text, 1);
            Assert.AreEqual(text.Length, a.Length);
            Assert.AreEqual(a, NarratorBox.Corrupt(text, 1));
            Assert.AreNotEqual(text, a);
            Assert.AreNotEqual(a, NarratorBox.Corrupt(text, 2));
            Assert.IsFalse(a.Contains("<") || a.Contains(">"));
            for (int i = 0; i < text.Length; i++)
                if (text[i] == ' ') Assert.AreEqual(' ', a[i], "spaces stay");

            var seen = new bool[NarratorBox.GlitchVariants + 1];
            for (int step = 0; step < 200; step++)
            {
                int v = NarratorBox.GlitchVariant(step * NarratorBox.GlitchStepSeconds + 0.001f);
                Assert.AreEqual(v, NarratorBox.GlitchVariant(step * NarratorBox.GlitchStepSeconds + 0.001f));
                seen[v] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true, true }, seen, "clean and every corrupted copy appear");
        }

        [Test]
        public void Glitch_ShowsACorruptedCopyOfTheTypedPart()
        {
            box.Glitch = true;
            const string text = "Do n... do not...";
            var q = Typed(text, text.Length);
            float t = 0.001f;
            while (NarratorBox.GlitchVariant(t) == 0) t += NarratorBox.GlitchStepSeconds;
            box.Show(q, t);
            int v = box.ShownVariant;
            Assert.Greater(v, 0);
            Assert.AreEqual(NarratorBox.Corrupt(text, v), box.LineText);
            Assert.AreEqual(text, box.VisibleText);

            box.Glitch = false;
            box.Show(q, t);
            Assert.AreEqual(text, box.LineText);
        }
    }
}
