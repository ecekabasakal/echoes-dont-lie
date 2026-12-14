using Echoes.Core;
using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Flow
{
    // EditMode: Awake does not run, so the player has no Rigidbody (Position comes from the transform) and
    // ResetTo/Kill can't run here; reset and death are covered by PlayMode RoomRunTests.
    public class PlayerLoopBridgeTests
    {
        GameObject root;
        LoopManager loop;
        EchoSpawner spawner;
        PlayerController player;
        PlayerLoopBridge bridge;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("BridgeTests");
            loop = root.AddComponent<LoopManager>();
            spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;

            var p = new GameObject("Player") { layer = Layers.Player };
            p.transform.SetParent(root.transform);
            player = p.AddComponent<PlayerController>();
            bridge = p.AddComponent<PlayerLoopBridge>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void AnimState_FromGroundedAndVelocity()
        {
            Assert.AreEqual(EchoAnimState.Idle, PlayerLoopBridge.AnimStateFor(true, Vector2.zero));
            Assert.AreEqual(EchoAnimState.Run, PlayerLoopBridge.AnimStateFor(true, new Vector2(-6f, 0f)));
            Assert.AreEqual(EchoAnimState.Jump, PlayerLoopBridge.AnimStateFor(false, new Vector2(0f, 3f)));
            Assert.AreEqual(EchoAnimState.Fall, PlayerLoopBridge.AnimStateFor(false, new Vector2(2f, -1f)));
            Assert.AreEqual(EchoAnimState.Fall, PlayerLoopBridge.AnimStateFor(false, Vector2.zero));
        }

        [Test]
        public void CaptureFrom_CopiesStateAndJumpEvent()
        {
            var f = PlayerLoopBridge.CaptureFrom(new Vector2(3.5f, 1.5f), false, true, new Vector2(-6f, 0f), true);
            Assert.AreEqual(new Vector2(3.5f, 1.5f), f.Position);
            Assert.IsFalse(f.FacingRight);
            Assert.AreEqual(EchoAnimState.Run, f.AnimState);
            Assert.AreEqual(EchoEvents.JumpPressed, f.Events);

            var g = PlayerLoopBridge.CaptureFrom(Vector2.zero, true, true, Vector2.zero, false);
            Assert.AreEqual(EchoEvents.None, g.Events);
        }

        [Test]
        public void Capture_ReadsThePlayer()
        {
            bridge.Bind(player, null, loop);
            player.transform.position = new Vector3(4.5f, 2.5f, 0f);
            var f = bridge.Capture();
            Assert.AreEqual(new Vector2(4.5f, 2.5f), f.Position);
            Assert.IsTrue(f.FacingRight);
            Assert.AreEqual(EchoEvents.None, f.Events);
        }

        [Test]
        public void Bind_RegistersAsResettableAndRecordSource()
        {
            bridge.Bind(player, null, loop);
            Assert.AreSame(bridge, loop.Controller.RecordSource);
            Assert.IsFalse(loop.Register(bridge), "the bridge should already be registered for loop resets");
            Assert.IsTrue(bridge.IsBound);
        }

        [Test]
        public void Unbind_RemovesRegistrationAndRecordSource()
        {
            bridge.Bind(player, null, loop);
            bridge.Unbind();
            Assert.IsNull(loop.Controller.RecordSource);
            Assert.IsFalse(loop.Unregister(bridge));
            Assert.IsFalse(bridge.IsBound);
        }

        [Test]
        public void Bind_GivesEchoesThePlayerBodySize()
        {
            bridge.Bind(player, null, loop);
            var rec = new EchoRecording(1);
            rec.TryAdd(new EchoFrame(Vector2.zero, true, EchoAnimState.Idle, EchoEvents.None));
            rec.RecordedInLoop = 1;
            spawner.Sync(new[] { rec }, 2);
            var echo = spawner.GetActive(0);
            Assert.AreEqual(PlayerController.BodySize, echo.GetComponent<BoxCollider2D>().size);
        }

        [Test]
        public void RequestEndLoop_EndsTheLoopManually_UnlessBlocked()
        {
            bridge.Bind(player, null, loop);
            loop.StartRoom(new RoomState(5f, 2, Vector2.zero));

            bridge.InputBlocked = true;
            bridge.RequestEndLoop();
            Assert.IsFalse(loop.Controller.IsEndPending);

            bridge.InputBlocked = false;
            bridge.RequestEndLoop();
            Assert.IsTrue(loop.Controller.IsEndPending);
        }

        [Test]
        public void RequestClearEchoes_RestartsAtLoopOne()
        {
            bridge.Bind(player, null, loop);
            loop.StartRoom(new RoomState(5f, 2, Vector2.zero));
            // A loop shorter than MinLoopSteps creates no echo, so run at least that long.
            for (int i = 0; i < loop.Controller.MinLoopSteps; i++) loop.Controller.FixedStep();
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(2, loop.LoopNumber);
            Assert.AreEqual(1, loop.EchoesUsed);

            bridge.RequestClearEchoes();
            Assert.AreEqual(1, loop.LoopNumber);
            Assert.AreEqual(0, loop.EchoesUsed);
        }
    }
}
