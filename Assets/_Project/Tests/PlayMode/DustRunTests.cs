using System.Collections;
using Echoes.Core;
using Echoes.Player;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Jump / landing dust (2026-12-29) with the real PlayerController and a test keyboard: a jump puffs
    // JumpDust beside the feet, a full jump's landing puffs LandingDust; no speck ever covers the feet.
    public class DustRunTests : InputTestFixture
    {
        GameObject root;
        Keyboard keyboard;
        PlayerController player;
        GameJuice juice;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            root = new GameObject("DustRunTests");
            var floor = new GameObject("Floor") { layer = Layers.World };
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);
        }

        public override void TearDown()
        {
            if (root != null)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            base.TearDown();
        }

        void Key(bool down)
        {
            InputSystem.Update();
            if (down) Press(keyboard.spaceKey);
            else Release(keyboard.spaceKey);
            InputSystem.Update();
        }

        void AssertBesideTheFeet()
        {
            float x = player.Position.x, half = PlayerController.BodySize.x * 0.5f;
            for (int i = 0; i < JuiceParticles.PoolSize; i++)
            {
                if (!juice.Particles.TryGetSpeck(i, out var rect, out _)) continue;
                Assert.GreaterOrEqual(rect.yMin, -1e-3f, "on or above the floor");
                Assert.IsTrue(rect.xMax <= x - half + 0.03f || rect.xMin >= x + half - 0.03f, "beside the feet");
            }
        }

        [UnityTest]
        public IEnumerator Jump_PuffsDust_AndTheLandingPuffsMore()
        {
            var go = new GameObject("Player") { layer = Layers.Player };
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(0f, 0.5f, 0f);
            go.AddComponent<PlayerInputReader>();
            player = go.AddComponent<PlayerController>();
            juice = new GameObject("Juice").AddComponent<GameJuice>();
            juice.transform.SetParent(root.transform);
            juice.Bind(player, null, () => null, () => false);
            for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.IsGrounded, "the player stands");
            yield return null;
            juice.Particles.Clear();

            Key(true);
            for (int i = 0; i < 15 && player.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(player.IsGrounded, "take-off");
            Assert.AreEqual(GameJuice.JumpDust.Count, juice.Particles.ActiveCount, "jump dust");
            AssertBesideTheFeet();

            for (int i = 0; i < 200 && !player.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Key(false);
            Assert.IsTrue(player.IsGrounded, "landed");
            yield return null; // LateUpdate sees the landing
            Assert.AreEqual(GameJuice.LandingDust.Count, juice.Particles.ActiveCount, "landing dust (the jump's is gone)");
            AssertBesideTheFeet();
        }
    }
}
