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
        public void PlayerEnteringAZone_SpeaksItsLineOnce_EchoesNever()
        {
            var parsed = LevelParser.Parse(@"id: z
title: Zone
narrator: Narrator_Z
---
#######
#..ZZ.#
#P.ZZX#
#######
---
legend:
# wall
P spawn
X exit
Z zone
", "zone-test");
            Assert.IsTrue(parsed.Success, parsed.ToString());
            var scripts = NarratorScriptParser.Parse("[Narrator_Z]\non zone-Z: Zone.", "zone-test");
            Assert.IsTrue(scripts.Success, scripts.ToString());
            var zoneRoom = LevelLoader.Build(parsed.Definition, root.transform, null);
            director.SetScripts(scripts.Scripts);
            director.BeginRoom(zoneRoom, null, null);
            var zone = zoneRoom.Zones[0];

            zone.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.IsFalse(director.Room.HasFiredZone('Z'), "an echo never counts");
            Assert.IsTrue(director.Queue.IsIdle);

            var player = WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform));
            zone.Enter(player);
            zone.Enter(player);
            Assert.IsTrue(director.Room.HasFiredZone('Z'));
            director.Queue.Tick(0.01f);
            Assert.AreEqual("Zone.", director.Queue.Current.Text);
            Assert.AreEqual(0, director.Queue.PendingCount, "spoken once");

            director.EndRoom(false);
            zone.Enter(player); // unsubscribed: no exception, nothing queued
            Assert.IsTrue(director.Queue.IsIdle);
            zoneRoom.Unload();
        }

        [Test]
        public void AfterRoomCompleted_ZonesSayNothing()
        {
            var parsed = LevelParser.Parse(@"id: z
title: Zone
narrator: Narrator_Z
---
#######
#..ZZ.#
#P.ZZX#
#######
---
legend:
# wall
P spawn
X exit
Z zone
", "zone-test");
            Assert.IsTrue(parsed.Success, parsed.ToString());
            var scripts = NarratorScriptParser.Parse("[Narrator_Z]\non zone-Z: Zone.\non room-completed: Done.", "zone-test");
            Assert.IsTrue(scripts.Success, scripts.ToString());
            var zoneRoom = LevelLoader.Build(parsed.Definition, root.transform, null);
            director.SetScripts(scripts.Scripts);
            director.BeginRoom(zoneRoom, null, null);

            director.RoomCompleted();
            director.Queue.Tick(0.01f);
            Assert.AreEqual("Done.", director.Queue.Current.Text);

            zoneRoom.Zones[0].Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.IsFalse(director.Room.HasFiredZone('Z'), "no zone line after the room-completed line");
            Assert.AreEqual(0, director.Queue.PendingCount);
            Assert.AreEqual("Done.", director.Queue.Current.Text);

            director.EndRoom(false);
            zoneRoom.Unload();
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
            Assert.AreEqual(new Vector2(40f, -630f), rt.anchoredPosition, "concept top 616, lowered 14 px (Q35)");
            Assert.AreEqual(new Vector2(1200f, 62f), rt.sizeDelta, "concept 76 tall, 14 px shorter (Q35)");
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
