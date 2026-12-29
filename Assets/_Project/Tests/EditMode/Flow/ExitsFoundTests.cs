using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    // "EXITS FOUND x/y" (decision 2026-12-29): every real exit the player ever used, across all runs, in its own
    // small save that survives finishing the game and NEW TEST (SaveData.Clear).
    public class ExitsFoundTests
    {
        const string Key = "echoes.tests.exitsFound";

        static readonly string[] Ids = { "t-1X", "t-1O", "t-2X" };

        SaveData save;

        [SetUp]
        public void SetUp()
        {
            save = new SaveData(Key);
            save.Clear();
            save.Exits.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            save.Exits.ClearAll();
            save.Clear();
            new SaveData(Key + ".other").Exits.ClearAll();
        }

        static LevelDefinition Room(string id, string row, string legend, string header = "")
        {
            string text = "id: " + id + "\ntitle: T\n" + header + "---\n" + row + "\n#######\n---\nlegend:\n# wall\nP spawn\nX exit\n" + legend;
            var r = LevelParser.Parse(text, id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        [Test]
        public void ExitId_IsRoomIdPlusSymbol()
        {
            Assert.AreEqual("2-1X", ExitsFound.IdFor("2-1", 'X'));
            Assert.AreEqual("2-1O", ExitsFound.IdFor("2-1", 'O'));
        }

        [Test]
        public void MarkFound_OncePerExit_AndCounts()
        {
            Assert.AreEqual(0, save.Exits.CountFound(Ids));
            Assert.IsTrue(save.Exits.MarkFound("t-1O"));
            Assert.IsFalse(save.Exits.MarkFound("t-1O"), "the same exit again counts once");
            Assert.IsTrue(save.Exits.IsFound("t-1O"));
            Assert.IsFalse(save.Exits.IsFound("t-1X"));
            Assert.IsTrue(save.Exits.MarkFound("t-2X"));
            Assert.AreEqual(2, save.Exits.CountFound(Ids));
        }

        [Test]
        public void SurvivesClearingTheProgressSave_AndANewSaveDataObject()
        {
            save.SaveRoom("t-2");
            save.Exits.MarkFound("t-1X");
            save.Clear(); // GameManager.FinishGame and NEW TEST
            Assert.IsFalse(save.HasSave);
            Assert.IsTrue(new SaveData(Key).Exits.IsFound("t-1X"), "kept, and read back by a fresh save object");
        }

        [Test]
        public void ClearAll_RemovesEveryKeyItWrote()
        {
            save.Exits.MarkFound("t-1X");
            save.Exits.MarkFound("t-2X");
            save.Exits.ClearAll();
            Assert.AreEqual(0, save.Exits.CountFound(Ids));
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ExitsSuffix + "t-1X"));
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ExitsSuffix + "index"));
            Assert.IsTrue(save.Exits.MarkFound("t-1X"), "found again after clearing");
        }

        [Test]
        public void IsKeptApartPerSaveKey()
        {
            save.Exits.MarkFound("t-1X");
            Assert.IsFalse(new SaveData(Key + ".other").Exits.IsFound("t-1X"));
        }

        // y = every real exit of the rooms except the final room's; fake exits never count; one id per symbol.
        [Test]
        public void RealExitIds_CountRealExitsOfEveryRoomButTheFinalOne()
        {
            var rooms = new List<LevelDefinition>
            {
                Room("a", "#P.X.O#", "O exit"),          // two exits: aX, aO
                Room("b", "#P.XEX#", "E fake-exit"),     // one symbol in two places + a fake: bX
                Room("c", "#P.%.X#", "% cracked-wall"),  // the final room: none
            };
            Assert.IsTrue(rooms[2].IsFinalRoom);
            CollectionAssert.AreEquivalent(new[] { "aX", "aO", "bX" }, ExitsFound.RealExitIds(rooms));
        }

        // Today's play order: every room but 3-4 has at least one real exit.
        [Test]
        public void RealExitIds_ForThePlayOrder()
        {
            var rooms = new List<LevelDefinition>();
            foreach (var id in RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt"))))
            {
                var r = LevelParser.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt")), id);
                Assert.IsTrue(r.Success, r.ToString());
                rooms.Add(r.Definition);
            }
            var ids = ExitsFound.RealExitIds(rooms);
            int nonFinal = 0;
            foreach (var room in rooms)
            {
                if (room.IsFinalRoom)
                {
                    Assert.IsFalse(ids.Exists(x => x.Length == room.Id.Length + 1 && x.StartsWith(room.Id)), "no exit of the final room");
                    continue;
                }
                nonFinal++;
                Assert.IsTrue(ids.Exists(x => x.Length == room.Id.Length + 1 && x.StartsWith(room.Id)), room.Id + " has a real exit");
            }
            Assert.GreaterOrEqual(ids.Count, nonFinal);
            TestContext.Out.WriteLine("exits: " + string.Join(", ", ids));
        }

        [Test]
        public void SummaryText()
        {
            Assert.AreEqual("EXITS FOUND 3/14", ExitsFound.SummaryText(3, 14));
            Assert.AreEqual("You caught 1 of 2 lies.   EXITS FOUND 3/14",
                ExitsFound.WithLies("You caught 1 of 2 lies.", "EXITS FOUND 3/14"));
            Assert.AreEqual("EXITS FOUND 0/14", ExitsFound.WithLies(null, "EXITS FOUND 0/14"), "no lie told yet");
        }
    }
}
