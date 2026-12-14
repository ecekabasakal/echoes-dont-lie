using Echoes.Core;
using NUnit.Framework;

namespace Echoes.Tests.Flow
{
    public class RoomSequenceTests
    {
        static RoomSequence Chapter1() => new RoomSequence(new[] { "1-1", "1-2", "1-3", "1-4" });

        [Test]
        public void Next_GoesThroughTheRoomsInOrder()
        {
            var s = Chapter1();
            Assert.AreEqual(1, s.Next(0));
            Assert.AreEqual(2, s.Next(1));
            Assert.AreEqual(3, s.Next(2));
        }

        [Test]
        public void Next_AfterTheLastRoom_IsEndOfDemo()
        {
            Assert.AreEqual(RoomSequence.EndOfDemo, Chapter1().Next(3));
            Assert.AreEqual(RoomSequence.EndOfDemo, new RoomSequence(new[] { "1-1" }).Next(0));
            Assert.AreEqual(RoomSequence.EndOfDemo, new RoomSequence(new string[0]).Next(0));
        }

        [Test]
        public void Extending_TheOrder_MovesTheEndOfDemo()
        {
            var s = new RoomSequence(new[] { "1-1", "1-2", "1-3", "1-4", "2-1", "2-3", "3-1", "3-2", "3-4" });
            Assert.AreEqual(4, s.Next(3));
            Assert.AreEqual("2-1", s.IdAt(s.Next(3)));
            Assert.AreEqual(RoomSequence.EndOfDemo, s.Next(8));
        }

        [Test]
        public void ContinueIndex_UsesTheSavedRoom_OrFallsBackToTheFirst()
        {
            var s = Chapter1();
            Assert.AreEqual(2, s.ContinueIndex("1-3"));
            Assert.AreEqual(0, s.ContinueIndex(null));
            Assert.AreEqual(0, s.ContinueIndex(""));
            Assert.AreEqual(0, s.ContinueIndex("9-9"));
        }
    }

    public class SaveDataTests
    {
        const string Key = "echoes.tests.saveData";
        SaveData save;

        [SetUp]
        public void SetUp()
        {
            save = new SaveData(Key);
            save.Clear();
        }

        [TearDown]
        public void TearDown() => save.Clear();

        [Test]
        public void NoSave_ByDefault()
        {
            Assert.IsFalse(save.HasSave);
            Assert.AreEqual("", save.CurrentRoomId);
        }

        [Test]
        public void SaveRoom_ThenRead_ThenClear()
        {
            save.SaveRoom("1-3");
            Assert.IsTrue(save.HasSave);
            Assert.AreEqual("1-3", new SaveData(Key).CurrentRoomId);
            save.Clear();
            Assert.IsFalse(save.HasSave);
        }
    }
}
