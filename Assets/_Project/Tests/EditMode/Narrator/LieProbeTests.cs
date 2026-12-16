using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    // The probe's decisions, driven without a physics step (TouchArea = what Step finds with overlap queries).
    public class LieProbeTests
    {
        GameObject root;
        LoadedRoom room;
        RoomNarration narration;
        NarratorQueue queue;
        LieLedger ledger;
        LieProbe probe;
        EchoSpawner spawner;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("LieProbeTests");
            room = LevelLoader.Build(NarratorRoomFixture.Definition(), root.transform, null);
            queue = new NarratorQueue();
            ledger = new LieLedger();
            narration = new RoomNarration(NarratorRoomFixture.Scripts().Get("Narrator_T"), queue, ledger);
            narration.Begin();
            queue.ClearAll();
            spawner = NarratorRoomFixture.Spawner(root.transform, NarratorRoomFixture.PlateCenter, new Vector2(1.5f, 2.5f));
            probe = root.AddComponent<LieProbe>();
            probe.Bind(narration, room, null, spawner);
        }

        [TearDown]
        public void TearDown()
        {
            room.Unload();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Areas_ForPlatesAndHazards_ByLook()
        {
            NarratorRoomFixture.AreaIndex(probe, LieSubjects.Plate);
            int stripes = NarratorRoomFixture.AreaIndex(probe, LieSubjects.StripedFloor);
            int spikes = NarratorRoomFixture.AreaIndex(probe, LieSubjects.Spikes);
            Assert.IsFalse(probe.AreaHazard(stripes).IsLethal);
            Assert.IsTrue(probe.AreaHazard(spikes).IsLethal);
        }

        [Test]
        public void EchoOnAPlate_CatchesThePlateLie()
        {
            var echo = spawner.GetActive(0);
            room.Plates[0].Refresh(new List<Collider2D> { echo.GetComponent<BoxCollider2D>() });
            Assert.IsTrue(room.Plates[0].State.Contains(echo.Body));

            probe.Step();
            Assert.IsTrue(ledger.IsCaught("Narrator_T#0"));
            Assert.AreEqual(1, ledger.CaughtCount);
            Assert.IsTrue(narration.HasFired(NarratorEvent.LieCaught));
        }

        [Test]
        public void DeadEchoOnAPlate_CatchesNothing()
        {
            var echo = spawner.GetActive(0);
            room.Plates[0].Refresh(new List<Collider2D> { echo.GetComponent<BoxCollider2D>() });
            echo.Kill();
            probe.Step();
            Assert.AreEqual(0, ledger.CaughtCount);
        }

        [Test]
        public void EchoOnAHarmlessHazardCalledDeadly_CatchesTheLie_AndSurvives()
        {
            probe.BeginStep();
            probe.TouchArea(NarratorRoomFixture.AreaIndex(probe, LieSubjects.StripedFloor), 0);
            Assert.IsTrue(ledger.IsCaught("Narrator_T#1"));
            Assert.IsTrue(narration.HasFired(NarratorEvent.EchoSurvivedDeadly));
            Assert.IsFalse(narration.HasFired(NarratorEvent.EchoDiedOnSafe));
        }

        [Test]
        public void EchoKilledByAHazardCalledSafe_ReactsAtTheNextStep()
        {
            int spikes = NarratorRoomFixture.AreaIndex(probe, LieSubjects.Spikes);
            var echo = spawner.GetActive(1);

            probe.BeginStep();
            probe.TouchArea(spikes, 1); // the probe runs before the hazards in a step
            Assert.IsTrue(ledger.IsCaught("Narrator_T#2"));
            Assert.IsTrue(probe.AreaHazard(spikes).Touch(echo.GetComponent<BoxCollider2D>()), "the spikes kill it");
            Assert.IsFalse(narration.HasFired(NarratorEvent.EchoDiedOnSafe));

            probe.BeginStep();
            Assert.IsTrue(narration.HasFired(NarratorEvent.EchoDiedOnSafe));
            Assert.IsFalse(narration.HasFired(NarratorEvent.EchoSurvivedDeadly), "lethal spikes: nobody survived");
        }

        [Test]
        public void EchoDyingElsewhere_IsNotADeathOnSafe()
        {
            probe.BeginStep();
            spawner.GetActive(0).Kill();
            probe.BeginStep();
            Assert.IsFalse(narration.HasFired(NarratorEvent.EchoDiedOnSafe));
        }

        [Test]
        public void NewLoop_ForgetsDeaths()
        {
            int spikes = NarratorRoomFixture.AreaIndex(probe, LieSubjects.Spikes);
            probe.BeginStep();
            probe.TouchArea(spikes, 1);
            probe.ResetForLoop();
            spawner.GetActive(1).Kill();
            probe.BeginStep();
            Assert.IsFalse(narration.HasFired(NarratorEvent.EchoDiedOnSafe), "touch from the previous loop does not count");
        }

        [Test]
        public void Unbound_DoesNothing()
        {
            probe.Unbind();
            Assert.IsFalse(probe.BeginStep());
            probe.Step();
            probe.TouchArea(0, 0);
            Assert.AreEqual(0, ledger.CaughtCount);
        }
    }
}
