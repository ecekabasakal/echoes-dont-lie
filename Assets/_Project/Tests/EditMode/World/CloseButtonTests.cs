using Echoes.Core;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    // Crash dialog (room 3-1): CLOSE GAME resets the room when the player touches it; REPORT and the frame
    // are plain solid blocks.
    public class CloseButtonTests
    {
        GameObject root;
        LoopManager loop;
        bool savedEchoRule;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("CloseButtonTests");
            loop = root.AddComponent<LoopManager>(); // Awake does not run in EditMode: the controller is driven directly
            loop.Controller.Configure(5f, 2, 50f);
            loop.Controller.Begin();
            savedEchoRule = CloseButton.EchoTouchResetsRoom;
        }

        [TearDown]
        public void TearDown()
        {
            CloseButton.EchoTouchResetsRoom = savedEchoRule;
            Object.DestroyImmediate(root);
        }

        CloseButton MakeButton(bool bind = true)
        {
            var button = new GameObject("CloseButton").AddComponent<CloseButton>();
            button.transform.SetParent(root.transform);
            button.Build(new Vector2(3f, 1f));
            if (bind) button.Bind(loop);
            return button;
        }

        [Test]
        public void IsSolidWithALargerTouchTrigger()
        {
            var button = MakeButton();
            Assert.AreEqual(Layers.World, button.gameObject.layer);
            Assert.IsFalse(button.Solid.isTrigger, "a platform");
            Assert.AreEqual(new Vector2(3f, 1f), button.Solid.size);
            Assert.IsTrue(button.TouchTrigger.isTrigger);
            Assert.AreEqual(Layers.Trigger, button.TouchTrigger.gameObject.layer);
            Assert.Greater(button.TouchTrigger.size.x, button.Solid.size.x);
            Assert.Greater(button.TouchTrigger.size.y, button.Solid.size.y, "standing on it touches it");

            var touch = button.TouchTrigger;
            Assert.AreEqual(0.5f + CloseButton.TouchMarginTop, touch.offset.y + touch.size.y * 0.5f, 1e-5f, "top edge");
            Assert.AreEqual(-0.5f - CloseButton.TouchMargin, touch.offset.y - touch.size.y * 0.5f, 1e-5f, "bottom edge");
        }

        [Test]
        public void PlayerTouch_EndsTheLoopLikeADeath_Once()
        {
            var button = MakeButton();
            int touched = 0;
            button.PlayerTouched += () => touched++;
            LoopEndReason? reason = null;
            loop.Controller.LoopEnded += (r, _) => reason = r;

            var player = WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform));
            button.Touch(player);
            button.Touch(player);
            Assert.AreEqual(1, touched);
            Assert.IsTrue(button.PlayerTouchedThisLoop);
            Assert.IsTrue(loop.Controller.IsEndPending);

            loop.Controller.FixedStep();
            Assert.AreEqual(LoopEndReason.Death, reason);
            Assert.AreEqual(2, loop.Controller.LoopNumber, "the room restarted; the game did not quit");
        }

        [Test]
        public void LongEnoughLoop_EndedByCloseGame_BecomesAnEcho()
        {
            var button = MakeButton();
            loop.Controller.RecordSource = new TestRecordSource(Vector2.zero);
            for (int i = 0; i < loop.Controller.MinLoopSteps; i++) loop.Controller.FixedStep();
            button.Touch(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            loop.Controller.FixedStep();
            Assert.AreEqual(1, loop.Controller.EchoesUsed);
        }

        [Test]
        public void EchoTouch_ByDefault_OnlyRaisesEchoTouched()
        {
            Assert.IsFalse(CloseButton.EchoTouchResetsRoom, "default rule (Q23 open): an echo does not reset the room");
            var button = MakeButton();
            Echo touchedBy = null;
            int count = 0;
            button.EchoTouched += e => { touchedBy = e; count++; };

            var echo = WorldTestUtil.MakeEcho(root.transform);
            button.Touch(WorldTestUtil.BodyCollider(echo));
            button.Touch(WorldTestUtil.BodyCollider(echo));
            Assert.AreSame(echo, touchedBy);
            Assert.AreEqual(1, count, "once per echo per loop");
            Assert.IsFalse(loop.Controller.IsEndPending);
        }

        [Test]
        public void EchoTouch_WithSwitchOn_EndsTheLoop()
        {
            CloseButton.EchoTouchResetsRoom = true;
            var button = MakeButton();
            button.Touch(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.IsTrue(loop.Controller.IsEndPending);
        }

        [Test]
        public void DeadEcho_DoesNotTouch()
        {
            var button = MakeButton();
            int count = 0;
            button.EchoTouched += _ => count++;
            var echo = WorldTestUtil.MakeEcho(root.transform);
            echo.Kill();
            button.Touch(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(0, count);
        }

        [Test]
        public void ResetToLoopStart_AllowsTouchesAgain()
        {
            var button = MakeButton(bind: false);
            int players = 0, echoes = 0;
            button.PlayerTouched += () => players++;
            button.EchoTouched += _ => echoes++;
            var player = WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform));
            var echo = WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform));

            button.Touch(player);
            button.Touch(echo);
            button.ResetToLoopStart();
            Assert.IsFalse(button.PlayerTouchedThisLoop);
            button.Touch(player);
            button.Touch(echo);
            Assert.AreEqual(2, players);
            Assert.AreEqual(2, echoes);
            Assert.IsFalse(loop.Controller.IsEndPending, "unbound: nothing to end");
        }

        [Test]
        public void DialogBlock_IsSolidAndInert()
        {
            var block = new GameObject("Report").AddComponent<DialogBlock>();
            block.transform.SetParent(root.transform);
            block.Build(new Vector2(4f, 1f), DialogPart.ReportButton);
            Assert.AreEqual(Layers.World, block.gameObject.layer);
            Assert.IsFalse(block.Collider.isTrigger);
            Assert.AreEqual(new Vector2(4f, 1f), block.Collider.size);
            Assert.AreEqual(DialogPart.ReportButton, block.Part);
            Assert.IsNotNull(block.GetComponentInChildren<SpriteRenderer>());
        }
    }
}
