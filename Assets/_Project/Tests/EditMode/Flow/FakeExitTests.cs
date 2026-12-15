using Echoes.Loop;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Flow
{
    // Room 2-3's fake exit (decision 2026-12-14): whoever enters vanishes; the player's loop ends without
    // completing the room.
    public class FakeExitTests
    {
        GameObject root;
        LoopManager loop;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("FakeExitTests");
            loop = root.AddComponent<LoopManager>(); // Awake does not run in EditMode: drive the controller directly
            loop.Controller.Configure(5f, 2, 50f);
            loop.Controller.Begin();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        Exit MakeExit(bool fake, bool bind = true)
        {
            var exit = new GameObject("Exit").AddComponent<Exit>();
            exit.transform.SetParent(root.transform);
            exit.Build(new Vector2(1f, 2f), fake);
            if (bind) exit.Bind(loop);
            return exit;
        }

        [Test]
        public void Echo_Vanishes_ForTheRestOfTheLoop()
        {
            var exit = MakeExit(true);
            int vanished = 0;
            exit.EchoVanished += _ => vanished++;
            var echo = WorldTestUtil.MakeEcho(root.transform);

            exit.Enter(WorldTestUtil.BodyCollider(echo));

            Assert.AreEqual(1, vanished);
            Assert.IsTrue(echo.IsDead, "stops counting as a body (same path as dying)");
            Assert.IsFalse(WorldTestUtil.BodyCollider(echo).enabled);
            Assert.IsFalse(loop.Controller.IsEndPending, "an echo does not end the loop");

            exit.Enter(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(1, vanished, "a vanished echo can't enter again");

            echo.ResetToLoopStart();
            Assert.IsFalse(echo.IsDead, "back at the next loop");
        }

        [Test]
        public void Player_EndsTheLoop_WithoutCompletingTheRoom()
        {
            var exit = MakeExit(true);
            int vanished = 0, completed = 0;
            exit.PlayerVanished += () => vanished++;
            exit.RoomCompleted += () => completed++;
            LoopEndReason? reason = null;
            loop.Controller.LoopEnded += (r, _) => reason = r;

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(1, vanished);
            Assert.AreEqual(0, completed);
            Assert.IsTrue(loop.Controller.IsEndPending);

            loop.Controller.FixedStep();
            Assert.AreEqual(LoopEndReason.Manual, reason, "not a death");
            Assert.AreEqual(2, loop.Controller.LoopNumber);
            Assert.IsTrue(loop.Controller.IsRunning);
        }

        [Test]
        public void LongEnoughLoop_EndedInTheFakeExit_BecomesAnEcho()
        {
            var exit = MakeExit(true);
            var src = new TestRecordSource(Vector2.zero);
            loop.SetRecordSource(src);
            for (int i = 0; i < loop.Controller.MinLoopSteps; i++) loop.Controller.FixedStep();

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            loop.Controller.FixedStep();
            Assert.AreEqual(1, loop.Controller.EchoesUsed);
        }

        [Test]
        public void Unbound_PlayerEntry_OnlyReports()
        {
            var exit = MakeExit(true, bind: false);
            int vanished = 0;
            exit.PlayerVanished += () => vanished++;
            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(1, vanished);
            Assert.IsFalse(loop.Controller.IsEndPending);
        }

        [Test]
        public void RealExit_DoesNotKillEchoes()
        {
            var exit = MakeExit(false);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            exit.Enter(WorldTestUtil.BodyCollider(echo));
            Assert.IsFalse(echo.IsDead);
        }
    }
}
