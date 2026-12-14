using System.IO;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Levels
{
    public class RoomOrderTests
    {
        static string DataPath(string relative) => Path.Combine(Application.dataPath, "_Project/Data", relative);

        [Test]
        public void ParseIds_SkipsCommentsAndBlanks()
        {
            var ids = RoomOrder.ParseIds("// order\n1-1\r\n\n  1-2  \n// 1-3\n1-4\n");
            CollectionAssert.AreEqual(new[] { "1-1", "1-2", "1-4" }, ids);
            Assert.AreEqual(0, RoomOrder.ParseIds(null).Count);
        }

        // Every room in the play order exists and parses without errors (warnings are fine).
        [Test]
        public void RoomOrderFile_ListsValidRooms()
        {
            var ids = RoomOrder.ParseIds(File.ReadAllText(DataPath("RoomOrder.txt")));
            Assert.Greater(ids.Count, 0);
            Assert.AreEqual("1-1", ids[0]);
            foreach (var id in ids)
            {
                string path = DataPath("Levels/" + id + ".txt");
                Assert.IsTrue(File.Exists(path), "missing room file " + path);
                var r = LevelParser.Parse(File.ReadAllText(path), "Levels/" + id + ".txt");
                Assert.IsTrue(r.Success, r.ToString());
                Assert.AreEqual(id, r.Definition.Id, "room id must match its file name");
            }
        }

        // Chapter 1 teaches the controls on screen (PLAN: nobody may get stuck without knowing R and C).
        [TestCase("1-1")]
        [TestCase("1-2")]
        [TestCase("1-3")]
        public void TeachingRooms_HaveAHint(string id)
        {
            var r = LevelParser.Parse(File.ReadAllText(DataPath("Levels/" + id + ".txt")), id);
            Assert.IsTrue(r.Success, r.ToString());
            Assert.Greater(r.Definition.Hints.Count, 0);
        }
    }
}
