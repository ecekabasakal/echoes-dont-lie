using System.Collections.Generic;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class PlateStateTests
    {
        [Test]
        public void TwoBodies_EnterAndLeave()
        {
            var state = new PlateState();
            object a = new object(), b = new object();

            state.BeginStep();
            Assert.IsFalse(state.IsActive);

            state.BeginStep();
            state.Add(a);
            Assert.AreEqual(1, state.Count);
            Assert.IsTrue(state.IsActive);
            Assert.IsTrue(state.Changed);

            state.BeginStep();
            state.Add(a);
            state.Add(b);
            Assert.AreEqual(2, state.Count);
            Assert.IsFalse(state.Changed);

            state.BeginStep(); // a leaves
            state.Add(b);
            Assert.AreEqual(1, state.Count);
            Assert.IsTrue(state.IsActive);
            Assert.IsFalse(state.Contains(a));

            state.BeginStep(); // b leaves
            Assert.AreEqual(0, state.Count);
            Assert.IsFalse(state.IsActive);
            Assert.IsTrue(state.Changed);
        }

        [Test]
        public void SameBodyTwiceInOneStep_CountsOnce()
        {
            var state = new PlateState();
            object a = new object();
            state.BeginStep();
            Assert.IsTrue(state.Add(a));
            Assert.IsFalse(state.Add(a));
            Assert.IsFalse(state.Add(null));
            Assert.AreEqual(1, state.Count);
        }

        [Test]
        public void Reset_ClearsBodies()
        {
            var state = new PlateState();
            state.BeginStep();
            state.Add(new object());
            state.Reset();
            Assert.IsFalse(state.IsActive);
            Assert.IsFalse(state.WasActive);
        }
    }

    public class PressurePlateTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("PressurePlateTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        PressurePlate MakePlate()
        {
            var plate = new GameObject("Plate").AddComponent<PressurePlate>();
            plate.transform.SetParent(root.transform);
            plate.Build(Vector2.one);
            return plate;
        }

        [Test]
        public void Build_IsTriggerOnTriggerLayer()
        {
            var plate = MakePlate();
            var trigger = plate.GetComponent<BoxCollider2D>();
            Assert.AreEqual(Core.Layers.Trigger, plate.gameObject.layer);
            Assert.IsTrue(trigger.isTrigger);
        }

        [Test]
        public void PlayerAndEcho_Count_KilledEchoStopsImmediately()
        {
            var plate = MakePlate();
            var player = WorldTestUtil.MakePlayer(root.transform);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            // Both bodies, and the echo's body collider listed twice (one body counts once).
            var overlapping = new List<Collider2D>
            {
                WorldTestUtil.BodyCollider(player),
                WorldTestUtil.BodyCollider(echo),
                WorldTestUtil.BodyCollider(echo),
            };

            plate.Refresh(overlapping);
            Assert.AreEqual(2, plate.State.Count);
            Assert.IsTrue(plate.IsActive);

            echo.Kill();
            plate.Refresh(overlapping); // even if physics still reported the overlap
            Assert.AreEqual(1, plate.State.Count);

            overlapping.RemoveAt(0); // player steps off
            plate.Refresh(overlapping);
            Assert.AreEqual(0, plate.State.Count);
            Assert.IsFalse(plate.IsActive);
        }

        [Test]
        public void EchoHeadCollider_DoesNotPress()
        {
            var plate = MakePlate();
            var echo = WorldTestUtil.MakeEcho(root.transform);
            var head = echo.transform.Find("Head").GetComponent<BoxCollider2D>();
            plate.Refresh(new List<Collider2D> { head });
            Assert.IsFalse(plate.IsActive);
        }

        [Test]
        public void PressedPlate_IsLowerThanReleased()
        {
            var plate = MakePlate();
            float released = plate.VisualHeightNow;
            var echo = WorldTestUtil.MakeEcho(root.transform);
            plate.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echo) });
            Assert.IsTrue(plate.IsActive, "active at once; only the look tweens");
            Assert.IsTrue(plate.IsTweening);
            plate.TickVisual(PressurePlate.PressSeconds * 0.5f);
            Assert.Less(plate.VisualHeightNow, released, "halfway down");
            Assert.Greater(plate.VisualHeightNow, PressurePlate.PressedVisualHeight);
            plate.TickVisual(PressurePlate.PressSeconds);
            Assert.IsFalse(plate.IsTweening);
            Assert.AreEqual(PressurePlate.PressedVisualHeight, plate.VisualHeightNow, 1e-5f);
            plate.ResetToLoopStart();
            Assert.IsFalse(plate.IsTweening, "a loop reset snaps");
            Assert.AreEqual(released, plate.VisualHeightNow);
        }

        [Test]
        public void ReleasedPlate_TweensBackUp()
        {
            var plate = MakePlate();
            var echo = WorldTestUtil.MakeEcho(root.transform);
            plate.Refresh(new List<Collider2D> { WorldTestUtil.BodyCollider(echo) });
            plate.TickVisual(1f);
            plate.Refresh(new List<Collider2D>());
            Assert.IsFalse(plate.IsActive);
            Assert.AreEqual(PressurePlate.PressedVisualHeight, plate.VisualHeightNow, 1e-5f, "starts from where it was");
            plate.TickVisual(1f);
            Assert.AreEqual(PressurePlate.VisualHeight, plate.VisualHeightNow, 1e-5f);
            var visual = plate.transform.Find("Visual");
            Assert.AreEqual(-0.5f, visual.localPosition.y - visual.localScale.y * 0.5f, 1e-5f, "bottom stays on the floor");
        }
    }
}
