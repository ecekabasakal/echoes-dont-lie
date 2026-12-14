using System.Collections;
using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Real 2D physics checks for echoes (spec 4.1, 4.3): the player passes through an echo sideways,
    // stands on its head, and a replaying echo ends each physics step on the recorded position.
    public class EchoPhysicsTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("EchoPhysicsTests");

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.Destroy(root);
        }

        GameObject Floor()
        {
            var floor = new GameObject("Floor") { layer = Layers.World };
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);
            return floor;
        }

        Echo StandingEcho(Vector2 position)
        {
            var recording = new EchoRecording(1);
            recording.TryAdd(new EchoFrame(position, true, EchoAnimState.Idle, EchoEvents.None));
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            return echo;
        }

        Rigidbody2D PlayerBox(Vector2 position)
        {
            var go = new GameObject("PlayerBox") { layer = Layers.Player };
            go.transform.SetParent(root.transform);
            go.transform.position = position;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 4f;
            rb.freezeRotation = true;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = PlayerController.BodySize;
            box.sharedMaterial = new PhysicsMaterial2D { friction = 0f, bounciness = 0f };
            return rb;
        }

        [UnityTest]
        public IEnumerator PlayerWalksThroughEchoSideways()
        {
            Floor();
            StandingEcho(new Vector2(0f, 0.5f));
            var player = PlayerBox(new Vector2(-3f, 0.5f));

            for (int i = 0; i < 100 && player.position.x < 3f; i++)
            {
                player.linearVelocity = new Vector2(5f, player.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(player.position.x, 3f, "the player was blocked by the echo (body or head collider)");
            Assert.AreEqual(0.5f, player.position.y, 0.05f, "the player was lifted or pushed down while passing the echo");
        }

        [UnityTest]
        public IEnumerator PlayerControllerLandsAndStandsOnEchoHead()
        {
            Floor();
            StandingEcho(new Vector2(0f, 0.5f));

            var go = new GameObject("Player") { layer = Layers.Player };
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(0f, 3f, 0f);
            var player = go.AddComponent<PlayerController>();

            for (int i = 0; i < 100; i++) yield return new WaitForFixedUpdate();

            // Echo top is at y = 1; the player (height 1) stands with its centre at 1.5.
            Assert.AreEqual(1.5f, player.Position.y, 0.05f, "the player did not come to rest on the echo's head");
            Assert.IsTrue(player.IsGrounded, "standing on an echo head must count as grounded");
        }

        [UnityTest]
        public IEnumerator ReplayingEchoEndsEachPhysicsStepOnTheRecordedPosition()
        {
            Floor();
            const int frames = 60;
            var recording = new EchoRecording(frames);
            for (int k = 0; k < frames; k++)
                recording.TryAdd(new EchoFrame(new Vector2(-2f + 0.07f * k, 0.5f + 0.013f * k), true, EchoAnimState.Run, EchoEvents.None));

            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            echo.Bind(recording, 0);
            var body = echo.GetComponent<Rigidbody2D>();

            var firstRun = new Vector2[frames - 1];
            for (int run = 0; run < 2; run++)
            {
                echo.ResetToLoopStart();
                yield return new WaitForFixedUpdate(); // let the reset settle before stepping
                for (int step = 0; step < frames - 1; step++)
                {
                    echo.ReplayStep(step);
                    yield return new WaitForFixedUpdate();
                    var expected = recording[step + 1].Position;
                    Assert.AreEqual(expected.x, body.position.x, 1e-4f, $"run {run}, step {step} x");
                    Assert.AreEqual(expected.y, body.position.y, 1e-4f, $"run {run}, step {step} y");
                    if (run == 0) firstRun[step] = body.position;
                    else Assert.AreEqual(firstRun[step], body.position, $"run 2 differs at step {step}");
                }
            }
        }
    }
}
