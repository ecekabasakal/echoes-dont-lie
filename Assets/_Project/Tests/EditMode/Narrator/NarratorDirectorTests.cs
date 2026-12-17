using Echoes.Levels;
using Echoes.Narrator;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    // The director wired to a real (headless) room: lines, room events and the narrator box.
    public class NarratorDirectorTests
    {
        GameObject root;
        LoadedRoom room;
        NarratorDirector director;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("NarratorDirectorTests");
            room = LevelLoader.Build(NarratorRoomFixture.Definition(), root.transform, null);
            director = NarratorDirector.Create(root.transform);
            director.SetScripts(NarratorRoomFixture.Scripts());
        }

        [TearDown]
        public void TearDown()
        {
            director.EndRoom(false);
            room.Unload();
            Object.DestroyImmediate(root);
        }

        Exit FakeExit()
        {
            foreach (var e in room.Exits)
                if (e.IsFake) return e;
            Assert.Fail("no fake exit");
            return null;
        }

        [Test]
        public void BeginRoom_QueuesTheScript_AndTellsItsLies()
        {
            director.BeginRoom(room, null, null);
            Assert.IsNotNull(director.Room);
            Assert.AreEqual(5, director.Queue.PendingCount);
            Assert.AreEqual(4, director.Ledger.ToldCount);
            Assert.IsTrue(director.Probe.IsBound);
        }

        [Test]
        public void RoomWithoutScript_HasNoNarrator()
        {
            director.SetScripts(NarratorScriptSet.Empty);
            director.BeginRoom(room, null, null);
            Assert.IsNull(director.Room);
            Assert.IsTrue(director.Queue.IsIdle);
            Assert.AreEqual(0, director.Ledger.ToldCount);
            director.RoomCompleted(); // nothing to say, no exception
        }

        [Test]
        public void EchoInTheFakeExit_Vanishes_CatchesTheLie_AndReacts()
        {
            director.BeginRoom(room, null, null);
            director.Queue.ClearAll();
            var echo = WorldTestUtil.MakeEcho(root.transform);

            FakeExit().Enter(WorldTestUtil.BodyCollider(echo));

            Assert.IsTrue(echo.IsDead, "the echo is gone for the rest of the loop");
            Assert.IsTrue(director.Ledger.IsCaught("Narrator_T#3"));
            Assert.IsTrue(director.Room.HasFired(NarratorEvent.FakeExitEcho));
            Assert.IsTrue(director.Room.HasFired(NarratorEvent.LieCaught));
            director.Queue.Tick(0.01f);
            Assert.AreEqual("Caught.", director.Queue.Current.Text);
        }

        [Test]
        public void PlayerInTheFakeExit_Reacts_ButCatchesNothing()
        {
            director.BeginRoom(room, null, null);
            FakeExit().Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.IsTrue(director.Room.HasFired(NarratorEvent.FakeExitPlayer));
            Assert.AreEqual(0, director.Ledger.CaughtCount);
        }

        [Test]
        public void RoomCompleted_ReplacesTheQueue_AndPlaysOnIntoTheNextRoom()
        {
            director.BeginRoom(room, null, null);
            director.Queue.Tick(0.01f);
            director.RoomCompleted();
            Assert.AreEqual("Done.", director.Queue.Current.Text);

            director.EndRoom(true);
            Assert.AreEqual("Done.", director.Queue.Current.Text, "kept across the room switch");
            Assert.IsNull(director.Room);

            director.BeginRoom(room, null, null);
            Assert.AreEqual("Done.", director.Queue.Current.Text);
            Assert.AreEqual(5, director.Queue.PendingCount, "the next room's lines follow");
        }

        [Test]
        public void EndRoom_Unsubscribes()
        {
            director.BeginRoom(room, null, null);
            director.EndRoom(false);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            FakeExit().Enter(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(0, director.Ledger.CaughtCount);
            Assert.IsTrue(director.Queue.IsIdle);
            Assert.IsFalse(director.Probe.IsBound);
        }
    }

    public class NarratorBoxTests
    {
        GameObject root;
        NarratorBox box;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("NarratorBoxTests");
            box = NarratorBox.Create(root.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void MatchesTheConceptBox()
        {
            var rt = box.Box;
            Assert.AreEqual(new Vector2(0f, 1f), rt.anchorMin);
            Assert.AreEqual(new Vector2(0f, 1f), rt.pivot);
            Assert.AreEqual(new Vector2(40f, -616f), rt.anchoredPosition);
            Assert.AreEqual(new Vector2(1200f, 76f), rt.sizeDelta);
            Assert.AreEqual("NARRATOR >", box.LabelText);
            var fill = rt.GetComponent<UnityEngine.UI.Image>();
            Assert.AreEqual(0.35f, fill.color.a, 1e-4f);
        }

        [Test]
        public void HiddenWhileIdle_TypesTheCurrentLine()
        {
            var q = new NarratorQueue();
            box.Show(q);
            Assert.IsFalse(box.IsVisible);

            q.Enqueue(new NarratorLine("Hello there."));
            q.Tick(0f);
            box.Show(q);
            Assert.IsTrue(box.IsVisible);
            Assert.AreEqual("", box.LineText);

            q.Tick(5f / 45f + 1e-4f);
            box.Show(q);
            Assert.AreEqual("Hello", box.LineText);

            q.Tick(1f);
            box.Show(q);
            Assert.AreEqual("Hello there.", box.LineText);

            q.Tick(2.1f);
            box.Show(q);
            Assert.IsFalse(box.IsVisible);
        }

        [Test]
        public void LongLine_ShrinksToFitOneRow()
        {
            var q = new NarratorQueue();
            q.Enqueue(new NarratorLine(new string('W', 100)));
            q.Tick(0f);
            box.Show(q);
            Assert.Less(box.LineFontSizeNow, NarratorBox.LineFontSize);
            Assert.GreaterOrEqual(box.LineFontSizeNow, NarratorBox.MinLineFontSize);
        }
    }
}
