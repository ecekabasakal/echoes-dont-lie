using System.Collections.Generic;
using Echoes.Levels;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class DoorLogicTests
    {
        static bool Eval(DoorLogic logic, params bool[] plates)
        {
            int active = 0;
            foreach (var p in plates) if (p) active++;
            return DoorLogicEvaluator.IsOpen(logic, active, plates.Length);
        }

        [TestCase(false, ExpectedResult = false)]
        [TestCase(true, ExpectedResult = true)]
        public bool And_OnePlate(bool a) => Eval(DoorLogic.And, a);

        [TestCase(false, false, ExpectedResult = false)]
        [TestCase(true, false, ExpectedResult = false)]
        [TestCase(false, true, ExpectedResult = false)]
        [TestCase(true, true, ExpectedResult = true)]
        public bool And_TwoPlates(bool a, bool b) => Eval(DoorLogic.And, a, b);

        [TestCase(false, false, ExpectedResult = false)]
        [TestCase(true, false, ExpectedResult = true)]
        [TestCase(false, true, ExpectedResult = true)]
        [TestCase(true, true, ExpectedResult = true)]
        public bool Or_TwoPlates(bool a, bool b) => Eval(DoorLogic.Or, a, b);

        [Test]
        public void ThreePlates_FullTruthTable()
        {
            for (int mask = 0; mask < 8; mask++)
            {
                bool a = (mask & 1) != 0, b = (mask & 2) != 0, c = (mask & 4) != 0;
                Assert.AreEqual(a && b && c, Eval(DoorLogic.And, a, b, c), $"AND {a} {b} {c}");
                Assert.AreEqual(a || b || c, Eval(DoorLogic.Or, a, b, c), $"OR {a} {b} {c}");
            }
        }

        [Test]
        public void NoLinkedPlates_StaysClosed()
        {
            Assert.IsFalse(DoorLogicEvaluator.IsOpen(DoorLogic.And, 0, 0));
            Assert.IsFalse(DoorLogicEvaluator.IsOpen(DoorLogic.Or, 0, 0));
        }
    }

    public class DoorTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("DoorTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static readonly List<Collider2D> None = new List<Collider2D>();

        static List<Collider2D> Inside(params Collider2D[] colliders) => new List<Collider2D>(colliders);

        PressurePlate MakePlate(string name)
        {
            var plate = new GameObject(name).AddComponent<PressurePlate>();
            plate.transform.SetParent(root.transform);
            plate.Build(Vector2.one);
            return plate;
        }

        Door MakeDoor(DoorLogic logic, params PressurePlate[] plates)
        {
            var door = new GameObject("Door").AddComponent<Door>();
            door.transform.SetParent(root.transform);
            door.Build(new Vector2(1f, 3f));
            door.SetLinks(logic, plates);
            return door;
        }

        [Test]
        public void Door_IsSolidWorldWhileClosed_AndOpensWithItsPlates()
        {
            var a = MakePlate("a");
            var b = MakePlate("b");
            var door = MakeDoor(DoorLogic.And, a, b);
            var echoA = WorldTestUtil.MakeEcho(root.transform, "EchoA");
            var echoB = WorldTestUtil.MakeEcho(root.transform, "EchoB");
            var solid = door.GetComponent<BoxCollider2D>();
            var none = None;

            Assert.AreEqual(Core.Layers.World, door.gameObject.layer);
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(solid.enabled);
            Assert.IsFalse(solid.isTrigger);

            a.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echoA) });
            b.Refresh(none);
            door.Refresh(None);
            Assert.IsFalse(door.IsOpen, "AND needs both plates");

            b.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echoB) });
            door.Refresh(None);
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(solid.enabled);

            echoB.Kill();
            b.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echoB) });
            door.Refresh(None);
            Assert.IsFalse(door.IsOpen, "a killed echo releases its plate in the same step");
            Assert.IsTrue(solid.enabled);
        }

        [Test]
        public void Door_ClosesOnLoopReset()
        {
            var a = MakePlate("a");
            var door = MakeDoor(DoorLogic.Or, a);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            a.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echo) });
            door.Refresh(None);
            Assert.IsTrue(door.IsOpen);

            a.ResetToLoopStart();
            door.ResetToLoopStart();
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(a.IsActive);
        }

        [Test]
        public void LinkedAndDecoyPlates_LookAndReactTheSame()
        {
            var linked = MakePlate("linked");
            var decoy = MakePlate("decoy");
            MakeDoor(DoorLogic.And, linked);
            var echoA = WorldTestUtil.MakeEcho(root.transform, "EchoA");
            var echoB = WorldTestUtil.MakeEcho(root.transform, "EchoB");

            AssertSameLook(linked, decoy);
            linked.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echoA) });
            decoy.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echoB) });
            Assert.IsTrue(linked.IsActive);
            Assert.IsTrue(decoy.IsActive);
            AssertSameLook(linked, decoy);
        }

        [Test]
        public void OpenDoor_StaysOpenWhileABodyIsInTheDoorway_ThenCloses()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.And, plate);
            var presser = WorldTestUtil.MakeEcho(root.transform, "Presser");
            var walker = WorldTestUtil.MakeEcho(root.transform, "Walker");
            var player = WorldTestUtil.MakePlayer(root.transform);
            var solid = door.GetComponent<BoxCollider2D>();

            plate.Refresh(Inside(WorldTestUtil.BodyCollider(presser)));
            door.Refresh(None);
            Assert.IsTrue(door.IsOpen);

            // Plate released while an echo is in the doorway: stays open.
            plate.Refresh(None);
            door.Refresh(Inside(WorldTestUtil.BodyCollider(walker)));
            Assert.IsTrue(door.IsOpen, "an echo in the doorway holds the door open");
            Assert.IsFalse(solid.enabled);
            Assert.IsFalse(walker.IsDead);

            // The player counts too.
            door.Refresh(Inside(WorldTestUtil.BodyCollider(player)));
            Assert.IsTrue(door.IsOpen, "the player in the doorway holds the door open");

            // Doorway empty and logic closed: closes.
            door.Refresh(None);
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(solid.enabled);
        }

        [Test]
        public void DeadEchoInTheDoorway_DoesNotHoldItOpen()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.Or, plate);
            var presser = WorldTestUtil.MakeEcho(root.transform, "Presser");
            var walker = WorldTestUtil.MakeEcho(root.transform, "Walker");
            plate.Refresh(Inside(WorldTestUtil.BodyCollider(presser)));
            door.Refresh(None);
            Assert.IsTrue(door.IsOpen);

            walker.Kill();
            plate.Refresh(None);
            door.Refresh(Inside(WorldTestUtil.BodyCollider(walker)));
            Assert.IsFalse(door.IsOpen);
        }

        [Test]
        public void ClosedDoor_KillsALiveEchoInside_Once()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.And, plate);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            int deaths = 0;
            echo.Died += _ => deaths++;

            door.Refresh(Inside(WorldTestUtil.BodyCollider(echo)));
            Assert.IsFalse(door.IsOpen, "an echo inside does not open a closed door");
            Assert.IsTrue(echo.IsDead);
            Assert.AreEqual(1, deaths);

            door.Refresh(Inside(WorldTestUtil.BodyCollider(echo)));
            Assert.AreEqual(1, deaths, "a dead echo is not killed twice");
        }

        [Test]
        public void ClosedDoor_LeavesThePlayerAlone()
        {
            var door = MakeDoor(DoorLogic.And, MakePlate("a"));
            var player = WorldTestUtil.MakePlayer(root.transform);
            door.Refresh(Inside(WorldTestUtil.BodyCollider(player)));
            Assert.IsFalse(player.IsDead);
            Assert.IsFalse(door.IsOpen);
        }

        [Test]
        public void DoorOpenedByItsPlates_DoesNotKillAnEchoInside()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.And, plate);
            var presser = WorldTestUtil.MakeEcho(root.transform, "Presser");
            var walker = WorldTestUtil.MakeEcho(root.transform, "Walker");
            plate.Refresh(Inside(WorldTestUtil.BodyCollider(presser)));
            door.Refresh(Inside(WorldTestUtil.BodyCollider(walker)));
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(walker.IsDead);
        }

        static void AssertSameLook(PressurePlate x, PressurePlate y)
        {
            var rx = x.GetComponentsInChildren<SpriteRenderer>();
            var ry = y.GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(rx.Length, ry.Length);
            for (int i = 0; i < rx.Length; i++)
            {
                Assert.AreSame(rx[i].sprite, ry[i].sprite);
                Assert.AreEqual(rx[i].color, ry[i].color);
                Assert.AreEqual(rx[i].transform.localScale, ry[i].transform.localScale);
                Assert.AreEqual(rx[i].transform.localPosition, ry[i].transform.localPosition);
            }
            Assert.AreEqual(x.transform.childCount, y.transform.childCount);
        }

        [Test]
        public void DoorPanel_Slides_ColliderSwitchesInTheSameStep()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.And, plate);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            var solid = door.GetComponent<BoxCollider2D>();
            Assert.AreEqual(1f, door.PanelCover);
            Assert.IsFalse(door.IsSliding);

            plate.Refresh(Inside(WorldTestUtil.BodyCollider(echo)));
            door.Refresh(None);
            Assert.IsFalse(solid.enabled, "collider off in the same step the door opens");
            Assert.IsTrue(door.IsSliding);
            Assert.AreEqual(1f, door.PanelCover, "the slide starts from closed");

            door.TickVisual(Door.PanelSlideSeconds * 0.5f);
            Assert.That(door.PanelCover, Is.GreaterThan(0f).And.LessThan(1f));
            var fill = door.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Assert.AreSame(Echoes.Style.DitherMaterials.For(Echoes.Style.DitherMode.Checker4), fill.sharedMaterial,
                "no top-edge band under a sliding panel");
            door.TickVisual(Door.PanelSlideSeconds);
            Assert.IsFalse(door.IsSliding);
            Assert.AreEqual(0f, door.PanelCover);
            Assert.IsFalse(door.transform.Find("Panel").GetComponent<SpriteRenderer>().enabled, "open: only the faint look");
            Assert.IsTrue(door.transform.Find("Visual").GetComponent<SpriteRenderer>().enabled);
            Assert.AreSame(Echoes.Style.DitherMaterials.Wall, fill.sharedMaterial, "fully open: the faint look with its edge");

            plate.Refresh(None);
            door.Refresh(None);
            Assert.IsTrue(solid.enabled, "collider on in the same step the door closes");
            Assert.IsTrue(door.IsSliding);
            door.TickVisual(1f);
            Assert.AreEqual(1f, door.PanelCover);
            Assert.IsFalse(door.transform.Find("Visual").GetComponent<SpriteRenderer>().enabled, "closed: only the panel");
            var panel = door.transform.Find("Panel");
            Assert.AreEqual(3f, panel.localScale.y, 1e-5f);
            Assert.AreEqual(0f, panel.localPosition.y, 1e-5f);
        }

        [Test]
        public void DoorPanel_ReversesMidSlide_AndSnapsOnLoopReset()
        {
            var plate = MakePlate("a");
            var door = MakeDoor(DoorLogic.And, plate);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            plate.Refresh(Inside(WorldTestUtil.BodyCollider(echo)));
            door.Refresh(None);
            door.TickVisual(Door.PanelSlideSeconds * 0.5f);
            float mid = door.PanelCover;

            plate.Refresh(None);
            door.Refresh(None);
            Assert.AreEqual(mid, door.PanelCover, 1e-5f, "closing starts where the panel is");
            door.TickVisual(Door.PanelSlideSeconds * 0.25f);
            Assert.Greater(door.PanelCover, mid);

            plate.Refresh(Inside(WorldTestUtil.BodyCollider(echo)));
            door.Refresh(None);
            door.ResetToLoopStart();
            Assert.IsFalse(door.IsSliding, "a loop reset snaps");
            Assert.AreEqual(1f, door.PanelCover);
            Assert.IsTrue(door.GetComponent<BoxCollider2D>().enabled);
        }
    }
}
