using Echoes.Levels;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class HazardTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("HazardTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        Hazard MakeHazard(HazardVisual visual, bool lethal)
        {
            var hazard = new GameObject("Hazard").AddComponent<Hazard>();
            hazard.transform.SetParent(root.transform);
            hazard.Build(visual, lethal, Vector2.one);
            return hazard;
        }

        [Test]
        public void Lethality_IsIndependentOfVisual(
            [Values(HazardVisual.RedFloor, HazardVisual.Spikes, HazardVisual.StripedFloor)] HazardVisual visual,
            [Values(true, false)] bool lethal)
        {
            var hazard = MakeHazard(visual, lethal);
            Assert.AreEqual(visual, hazard.Visual);
            Assert.AreEqual(lethal, hazard.IsLethal);
            Assert.AreEqual(Core.Layers.Hazard, hazard.gameObject.layer);
            Assert.IsTrue(hazard.GetComponent<BoxCollider2D>().isTrigger, "hazards are not solid");

            var echo = WorldTestUtil.MakeEcho(root.transform);
            bool killed = hazard.Touch(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(lethal, killed);
            Assert.AreEqual(lethal, echo.IsDead);
        }

        [Test]
        public void NonLethalHazard_LeavesPlayerAlone(
            [Values(HazardVisual.RedFloor, HazardVisual.Spikes, HazardVisual.StripedFloor)] HazardVisual visual)
        {
            var hazard = MakeHazard(visual, false);
            var player = WorldTestUtil.MakePlayer(root.transform);
            Assert.IsFalse(hazard.Touch(WorldTestUtil.BodyCollider(player)));
            Assert.IsFalse(player.IsDead);
        }

        [Test]
        public void Look_DoesNotDependOnLethality(
            [Values(HazardVisual.RedFloor, HazardVisual.Spikes, HazardVisual.StripedFloor)] HazardVisual visual)
        {
            var lethal = MakeHazard(visual, true);
            var safe = MakeHazard(visual, false);
            Assert.AreSame(lethal.Renderer.sprite, safe.Renderer.sprite);
            Assert.AreEqual(lethal.Renderer.color, safe.Renderer.color);
            Assert.AreEqual(lethal.Renderer.size, safe.Renderer.size);
            Assert.AreEqual(lethal.GetComponent<BoxCollider2D>().size, safe.GetComponent<BoxCollider2D>().size);
        }

        [Test]
        public void DifferentVisuals_HaveDifferentSprites()
        {
            var a = WorldSprites.ForHazard(HazardVisual.RedFloor);
            var b = WorldSprites.ForHazard(HazardVisual.Spikes);
            var c = WorldSprites.ForHazard(HazardVisual.StripedFloor);
            Assert.AreNotSame(a, b);
            Assert.AreNotSame(b, c);
            Assert.AreNotSame(a, c);
        }

        [Test]
        public void DeadEcho_IsNotKilledTwice()
        {
            var hazard = MakeHazard(HazardVisual.Spikes, true);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            int deaths = 0;
            echo.Died += _ => deaths++;
            Assert.IsTrue(hazard.Touch(WorldTestUtil.BodyCollider(echo)));
            Assert.IsFalse(hazard.Touch(WorldTestUtil.BodyCollider(echo)));
            Assert.AreEqual(1, deaths);
        }
    }
}
