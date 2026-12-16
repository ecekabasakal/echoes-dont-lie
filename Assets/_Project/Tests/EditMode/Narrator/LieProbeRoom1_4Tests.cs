using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    // Room 1-4 with the game's own level and narrator data (DECISIONS 2026-12-16, Q25 add.): the lie "This door
    // needs two plates" is caught only when door A is open while only one plate is held, with an echo on it.
    // An echo alone on the decoy plate b catches nothing, so "Hm. It opened." never plays with the door shut.
    // Driven without a physics step: plates and the door are refreshed by hand, then the probe steps.
    public class LieProbeRoom1_4Tests
    {
        const string OpenedLine = "Hm. It opened. I must have counted twice.";

        GameObject root;
        LoadedRoom room;
        NarratorQueue queue;
        LieLedger ledger;
        RoomNarration narration;
        PressurePlate plateA, plateB;
        Door door;

        static string DataFile(params string[] parts) => Path.Combine(Application.dataPath, Path.Combine(parts));

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("LieProbeRoom1_4Tests");
            var level = LevelParser.Parse(File.ReadAllText(DataFile("_Project", "Data", "Levels", "1-4.txt")), "1-4");
            Assert.IsTrue(level.Success, level.ToString());
            room = LevelLoader.Build(level.Definition, root.transform, null);
            var scripts = NarratorScriptParser.Parse(
                File.ReadAllText(DataFile("_Project", "Data", "Narrator", "Resources", "EchoesNarrator.txt")), "narrator");
            queue = new NarratorQueue();
            ledger = new LieLedger();
            narration = new RoomNarration(scripts.Scripts.Get("Narrator_1_4"), queue, ledger);
            narration.Begin();
            queue.ClearAll();

            Assert.AreEqual(2, room.Plates.Count);
            bool firstIsA = room.Plates[0].transform.position.x > room.Plates[1].transform.position.x; // a is right of b
            plateA = firstIsA ? room.Plates[0] : room.Plates[1];
            plateB = firstIsA ? room.Plates[1] : room.Plates[0];
            door = room.Doors[0];
        }

        [TearDown]
        public void TearDown()
        {
            room.Unload();
            Object.DestroyImmediate(root);
        }

        LieProbe Probe(EchoSpawner spawner)
        {
            var probe = root.AddComponent<LieProbe>();
            probe.Bind(narration, room, null, spawner);
            return probe;
        }

        static List<Collider2D> On(params Component[] bodies)
        {
            var list = new List<Collider2D>();
            foreach (var b in bodies) list.Add(b.GetComponent<BoxCollider2D>());
            return list;
        }

        void Refresh(List<Collider2D> onA, List<Collider2D> onB)
        {
            plateA.Refresh(onA);
            plateB.Refresh(onB);
            door.Refresh(new List<Collider2D>());
        }

        bool OpenedLineQueued() => queue.Current != null && queue.Current.Text == OpenedLine;

        [Test]
        public void EchoOnPlateA_OpensTheDoor_CatchesTheLie_AndSaysItOpened()
        {
            var spawner = NarratorRoomFixture.Spawner(root.transform, plateA.transform.position);
            var probe = Probe(spawner);
            Refresh(On(spawner.GetActive(0)), On());
            Assert.IsTrue(door.IsOpen);

            probe.Step();
            Assert.AreEqual(1, ledger.CaughtCount);
            Assert.IsTrue(narration.HasFired(NarratorEvent.LieCaught));
            queue.Tick(0f);
            Assert.IsTrue(OpenedLineQueued(), "\"Hm. It opened.\" plays");
        }

        [Test]
        public void EchoAloneOnDecoyPlateB_CatchesNothing_AndSaysNothing()
        {
            var spawner = NarratorRoomFixture.Spawner(root.transform, plateB.transform.position);
            var probe = Probe(spawner);
            Refresh(On(), On(spawner.GetActive(0)));
            Assert.IsFalse(door.IsOpen, "b opens nothing");

            for (int i = 0; i < 10; i++) probe.Step();
            Assert.AreEqual(0, ledger.CaughtCount);
            Assert.IsFalse(narration.HasFired(NarratorEvent.LieCaught));
            queue.Tick(0f);
            Assert.IsFalse(OpenedLineQueued());
        }

        [Test]
        public void BothPlatesHeld_DoorOpen_IsNotCaught()
        {
            // The believer: an echo on each plate. The door is open but two plates are held.
            var spawner = NarratorRoomFixture.Spawner(root.transform, plateA.transform.position, plateB.transform.position);
            var probe = Probe(spawner);
            Refresh(On(spawner.GetActive(0)), On(spawner.GetActive(1)));
            Assert.IsTrue(door.IsOpen);

            probe.Step();
            Assert.AreEqual(0, ledger.CaughtCount);
        }

        [Test]
        public void DeadEchoOnPlateA_IsNotCaught()
        {
            var spawner = NarratorRoomFixture.Spawner(root.transform, plateA.transform.position);
            var probe = Probe(spawner);
            var echo = spawner.GetActive(0);
            Refresh(On(echo), On());
            echo.Kill();

            probe.Step();
            Assert.AreEqual(0, ledger.CaughtCount);
        }
    }
}
