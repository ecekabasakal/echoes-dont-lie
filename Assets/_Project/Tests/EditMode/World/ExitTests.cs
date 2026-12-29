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

        // Decision 2026-12-29 "same frame, subtle tell": every exit has the same lamp housing under its lintel;
        // the lamp is lit (filled) on real exits and dark (empty) on the fake one.
        [Test]
        public void TellLight_OnForRealExits_OffForTheFake_SameFrame()
        {
            var real = MakeExit(false);
            var fake = MakeExit(true);
            Assert.IsTrue(real.TellLit);
            Assert.IsFalse(fake.TellLit);

            var realTell = real.transform.Find("Tell");
            var fakeTell = fake.transform.Find("Tell");
            Assert.IsNotNull(realTell);
            Assert.IsNotNull(fakeTell);
            Assert.AreEqual(realTell.localPosition, fakeTell.localPosition, "same place");
            Assert.IsTrue(realTell.Find("Light").gameObject.activeSelf, "real: lit");
            Assert.IsFalse(fakeTell.Find("Light").gameObject.activeSelf, "fake: dark");
            foreach (var strip in new[] { "Left", "Right", "Top", "Bottom" })
            {
                var r = realTell.Find(strip);
                var f = fakeTell.Find(strip);
                Assert.IsTrue(r.gameObject.activeSelf && f.gameObject.activeSelf, strip);
                Assert.AreEqual(r.localPosition, f.localPosition, strip);
                Assert.AreEqual(r.localScale, f.localScale, strip);
            }

            // Inside the doorway, under the lintel, on whole reference pixels.
            float ppu = WorldSprites.ReferencePixelsPerTile, top = 1f - WorldSprites.ExitFrameUnits; // door 1x2
            float lampTop = realTell.localPosition.y + Exit.TellSizePx.y * 0.5f / ppu;
            Assert.LessOrEqual(lampTop, top - Exit.TellGapPx / ppu + 1e-4f);
            Assert.AreEqual(Mathf.Round(lampTop * ppu), lampTop * ppu, 1e-3f);
        }

        [Test]
        public void RealExit_ReportsItselfWhenThePlayerLeaves()
        {
            var exit = new GameObject("Exit").AddComponent<Exit>();
            exit.transform.SetParent(root.transform);
            exit.Build(new Vector2(1f, 2f), false, 'O');
            Assert.AreEqual('O', exit.Symbol);
            Exit reported = null;
            int order = 0, exitedAt = 0, completedAt = 0;
            exit.PlayerExited += e => { reported = e; exitedAt = ++order; };
            exit.RoomCompleted += () => completedAt = ++order;

            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.IsNull(reported, "echoes never count");
            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreSame(exit, reported);
            Assert.Less(exitedAt, completedAt, "PlayerExited comes before RoomCompleted");
        }

        [Test]
        public void FakeExit_NeverReportsAnExitUsed()
        {
            var exit = MakeExit(true);
            int exited = 0;
            exit.PlayerExited += e => exited++;
            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(0, exited);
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
