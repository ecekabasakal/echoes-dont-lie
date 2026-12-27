using System.Collections;
using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Echo heads are one-way platforms for the player (spec 4.3, PlayerController.UpdateEchoHeadCollisions), with
    // the real PlayerController driven by a test keyboard: walk through echoes sideways, jump up through a head and
    // land on it, from inside one echo or a stack of two, and onto an echo frozen in mid-air. Floor top y = 0;
    // echoes are the player's size (0.8 x 1), heads 0.1 thick.
    //
    // The "AfterALoopReset" cases are the bug from 1-3 / 1-4 B: the loop ends (R) while the player stands on echo 1's
    // head, and the reset puts the player and echo 1 on the same spot. With a one-way PlatformEffector2D the head
    // contact survived the teleport still enabled (the effector decides once, when a contact begins), so the head
    // pushed the player down into the floor and a straight jump from inside the echo or the stack went nowhere.
    public class EchoHeadOneWayTests : InputTestFixture
    {
        const float Tolerance = 0.05f;

        GameObject root;
        Keyboard keyboard;
        PlayerController player;

        float Feet => player.Position.y - PlayerController.BodySize.y * 0.5f;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            root = new GameObject("EchoHeadOneWayTests");
            var floor = new GameObject("Floor") { layer = Layers.World };
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);
        }

        public override void TearDown()
        {
            if (root != null)
            {
                root.SetActive(false); // input actions off while the test input system is still active
                Object.Destroy(root);
            }
            base.TearDown();
        }

        IEnumerator SpawnPlayer(float x, float y = 0.5f)
        {
            var go = new GameObject("Player") { layer = Layers.Player };
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(x, y, 0f);
            go.AddComponent<PlayerInputReader>();
            player = go.AddComponent<PlayerController>();
            for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.IsGrounded, "the player stands");
        }

        // Like ending a loop with R while standing on echo 1's head (at x): the player is reset to the floor at the
        // same x, inside echo 1, which is reset to the same spot too.
        IEnumerator StandOnEchoThenLoopReset(Echo echo, float x)
        {
            yield return SpawnPlayer(x, 2.5f);
            Assert.AreEqual(1.03f, Feet, Tolerance, "standing on echo 1's head before the reset");
            player.ResetTo(new Vector2(x, 0.5f));
            echo.ResetToLoopStart();
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.IsGrounded, "on the floor after the reset");
        }

        // An echo frozen at `center` (a one-frame recording), placed like at a loop start: onto the player.
        Echo FrozenEcho(Vector2 center)
        {
            var recording = new EchoRecording(1);
            recording.TryAdd(new EchoFrame(center, true, EchoAnimState.Idle, EchoEvents.None));
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, PlayerLoopBridge.EchoHeadHeight);
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            return echo;
        }

        // A stack of two echoes at x, like 1-3 / 1-4 B: echo 2 was recorded standing on echo 1's head.
        Echo BottomEcho(float x) => FrozenEcho(new Vector2(x, 0.515f));
        Echo TopEcho(float x) => FrozenEcho(new Vector2(x, 1.53f));

        void Stack(float x)
        {
            BottomEcho(x);
            TopEcho(x);
        }

        void Key(ButtonControl key, bool down)
        {
            InputSystem.Update(); // see SolutionTestBase.Key
            if (down) Press(key);
            else Release(key);
            InputSystem.Update();
        }

        IEnumerator Until(System.Func<bool> condition, string what, int maxSteps = 200)
        {
            for (int i = 0; !condition(); i++)
            {
                if (i >= maxSteps) Assert.Fail($"timed out waiting for {what}: feet {Feet:F3}, x {player.Position.x:F3}");
                yield return new WaitForFixedUpdate();
            }
        }

        // Jumps straight up and waits until landed. releaseAboveRise: let go of jump once the feet rose this
        // much (a short hop); infinity = full jump.
        IEnumerator JumpStraightUp(float releaseAboveRise = float.PositiveInfinity)
        {
            float start = Feet;
            Key(keyboard.spaceKey, true);
            yield return Until(() => !player.IsGrounded, "take-off", 15);
            bool down = true;
            yield return Until(() =>
            {
                if (down && Feet - start >= releaseAboveRise)
                {
                    Key(keyboard.spaceKey, false);
                    down = false;
                }
                return player.IsGrounded;
            }, "landing");
            if (down) Key(keyboard.spaceKey, false);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator PlayerWalksThroughAnEchoAndAStackSideways()
        {
            yield return SpawnPlayer(-3f);
            FrozenEcho(new Vector2(0f, 0.515f));
            Stack(2f);

            Key(keyboard.dKey, true);
            float maxFeet = Feet;
            yield return Until(() =>
            {
                maxFeet = Mathf.Max(maxFeet, Feet);
                return player.Position.x > 4f;
            }, "walking right past the echo and the stack", 100);
            Key(keyboard.dKey, false);

            Assert.AreEqual(0f, Feet, Tolerance, "still on the floor");
            Assert.Less(maxFeet, Tolerance, "the player was lifted while passing the echoes");
        }

        [UnityTest]
        public IEnumerator JumpStraightUpInsideOneEcho_LandsOnItsHead()
        {
            yield return SpawnPlayer(0f);
            FrozenEcho(new Vector2(0f, 0.515f));
            yield return JumpStraightUp();
            Assert.AreEqual(1.03f, Feet, Tolerance, "on the echo's head (top 1)");
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator FullJumpStraightUpInsideAStack_LandsOnTheTopHead([Values(0f, 0.3f)] float offsetX)
        {
            yield return SpawnPlayer(offsetX);
            Stack(0f);
            yield return JumpStraightUp();
            Assert.AreEqual(2.045f, Feet, Tolerance, "on echo 2's head (top 2): a full jump (2.5) clears both heads");
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator HopInsideAStack_LandsOnTheBottomHead_ThenAJumpLandsOnTheTopHead()
        {
            yield return SpawnPlayer(0f);
            Stack(0f);

            yield return JumpStraightUp(releaseAboveRise: 1f);
            Assert.AreEqual(1.03f, Feet, Tolerance, "a hop that clears only echo 1's head lands on it (top 1)");
            Assert.IsTrue(player.IsGrounded);

            yield return JumpStraightUp();
            Assert.AreEqual(2.045f, Feet, Tolerance, "the next jump lands on echo 2's head (top 2)");
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator AfterALoopReset_JumpStraightUpInsideOneEcho_LandsOnItsHead()
        {
            var echo = BottomEcho(0f);
            yield return StandOnEchoThenLoopReset(echo, 0f);
            Assert.AreEqual(0f, Feet, Tolerance, "the head does not push the player into the floor");
            yield return JumpStraightUp();
            Assert.AreEqual(1.03f, Feet, Tolerance, "on the echo's head (top 1)");
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator AfterALoopReset_FullJumpStraightUpInsideAStack_LandsOnTheTopHead()
        {
            var bottom = BottomEcho(0f);
            yield return StandOnEchoThenLoopReset(bottom, 0f);
            TopEcho(0f); // echo 2 was recorded standing on echo 1
            yield return JumpStraightUp();
            Assert.AreEqual(2.045f, Feet, Tolerance, "on echo 2's head (top 2)");
            Assert.IsTrue(player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator AfterALoopReset_WalkOutOfTheEcho_StaysOnTheFloor()
        {
            var echo = BottomEcho(0f);
            yield return StandOnEchoThenLoopReset(echo, 0f);
            Key(keyboard.dKey, true);
            yield return Until(() => player.Position.x > 2f, "walking right out of the echo", 100);
            Key(keyboard.dKey, false);
            Assert.AreEqual(0f, Feet, Tolerance, "walked out on the floor, not pushed into it or onto the head");
        }

        [UnityTest]
        public IEnumerator JumpUpThroughAnEchoFrozenInMidAir_LandsOnItsHead()
        {
            yield return SpawnPlayer(0f);
            FrozenEcho(new Vector2(0f, 1.6f)); // feet 1.1, head top 2.1: just above the player's head
            yield return JumpStraightUp();
            Assert.AreEqual(2.115f, Feet, Tolerance, "on the mid-air echo's head");
            Assert.IsTrue(player.IsGrounded);
        }
    }
}
