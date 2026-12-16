using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class ExitTests
    {
        GameObject root;
        int completed;
        Rigidbody2D fakeEnteredBy;
        int fakeEntered;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("ExitTests");
            completed = 0;
            fakeEntered = 0;
            fakeEnteredBy = null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        Exit MakeExit(bool fake)
        {
            var exit = new GameObject("Exit").AddComponent<Exit>();
            exit.transform.SetParent(root.transform);
            exit.Build(new Vector2(1f, 2f), fake);
            exit.RoomCompleted += () => completed++;
            exit.FakeExitEntered += body => { fakeEntered++; fakeEnteredBy = body; };
            return exit;
        }

        [Test]
        public void RealExit_CompletesForPlayerOnly()
        {
            var exit = MakeExit(false);
            Assert.AreEqual(Core.Layers.Trigger, exit.gameObject.layer);
            Assert.IsTrue(exit.GetComponent<BoxCollider2D>().isTrigger);

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.AreEqual(0, completed);

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(1, completed);
            Assert.AreEqual(0, fakeEntered);
        }

        [Test]
        public void FakeExit_NeverCompletes_ReportsWhoEntered()
        {
            var exit = MakeExit(true);
            Assert.IsTrue(exit.IsFake);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            exit.Enter(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(1, fakeEntered);
            Assert.AreSame(echo.GetComponent<Rigidbody2D>(), fakeEnteredBy);

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(2, fakeEntered);
            Assert.AreEqual(0, completed);
        }

        [Test]
        public void RealAndFakeExits_LookTheSame()
        {
            var real = MakeExit(false);
            var fake = MakeExit(true);
            var r = real.GetComponentInChildren<SpriteRenderer>();
            var f = fake.GetComponentInChildren<SpriteRenderer>();
            Assert.AreSame(r.sprite, f.sprite);
            Assert.AreEqual(r.transform.localScale, f.transform.localScale);
        }

        [Test]
        public void DeadEcho_DoesNotEnter()
        {
            var exit = MakeExit(true);
            var echo = WorldTestUtil.MakeEcho(root.transform);
            echo.Kill();
            exit.Enter(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(0, fakeEntered);
        }
    }
}
