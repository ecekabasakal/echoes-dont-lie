using System.Collections.Generic;
using System.Linq;
using Echoes.Ending;
using Echoes.Style;
using NUnit.Framework;

namespace Echoes.Tests.Ending
{
    public class EndingSequenceTests
    {
        static EndingSequence Make(List<EndingPhase> log)
        {
            var s = new EndingSequence { FillSeconds = 8f, TextSeconds = 5f, CreditsSeconds = 6f };
            s.PhaseChanged += p => log.Add(p);
            return s;
        }

        [Test]
        public void Obey_FillsThenTextThenCreditsThenSummary()
        {
            var log = new List<EndingPhase>();
            var s = Make(log);
            Assert.IsFalse(s.IsStarted);
            s.Start(EndingKind.Obey);
            Assert.AreEqual(EndingPhase.Filling, s.Phase);
            Assert.AreEqual(EndingSequence.ObeyText, s.Text);
            Assert.AreEqual("You stayed. Someone else will use you.", s.Text);

            s.Tick(4f);
            Assert.AreEqual(0.5f, s.FillProgress, 1e-5f);
            s.Tick(4f);
            Assert.AreEqual(EndingPhase.EndingText, s.Phase);
            Assert.AreEqual(1f, s.FillProgress);
            s.Tick(5f);
            Assert.AreEqual(EndingPhase.Credits, s.Phase);
            s.Tick(6f);
            Assert.AreEqual(EndingPhase.Summary, s.Phase);
            s.Tick(1000f);
            Assert.AreEqual(EndingPhase.Summary, s.Phase, "the summary waits for PLAY AGAIN / TITLE");
            CollectionAssert.AreEqual(new[] { EndingPhase.Filling, EndingPhase.EndingText, EndingPhase.Credits, EndingPhase.Summary }, log);
        }

        [Test]
        public void Disobey_SkipsTheFill()
        {
            var log = new List<EndingPhase>();
            var s = Make(log);
            s.Start(EndingKind.Disobey);
            Assert.AreEqual(EndingPhase.EndingText, s.Phase);
            Assert.AreEqual("You chose.", s.Text);
            s.Tick(5f);
            s.Tick(6f);
            CollectionAssert.AreEqual(new[] { EndingPhase.EndingText, EndingPhase.Credits, EndingPhase.Summary }, log);
        }

        [Test]
        public void BigStep_PassesEveryPhaseInOrder_KeepingTheRest()
        {
            var log = new List<EndingPhase>();
            var s = Make(log);
            s.Start(EndingKind.Obey);
            s.Tick(8f + 2f);
            Assert.AreEqual(EndingPhase.EndingText, s.Phase);
            Assert.AreEqual(2f, s.PhaseTime, 1e-4f);
            s.Tick(100f);
            CollectionAssert.AreEqual(new[] { EndingPhase.Filling, EndingPhase.EndingText, EndingPhase.Credits, EndingPhase.Summary }, log);
        }

        [Test]
        public void StartsOnce_AndNotWithNone()
        {
            var log = new List<EndingPhase>();
            var s = Make(log);
            s.Start(EndingKind.None);
            Assert.IsFalse(s.IsStarted);
            s.Tick(10f);
            Assert.AreEqual(0, log.Count);
            s.Start(EndingKind.Disobey);
            s.Start(EndingKind.Obey);
            Assert.AreEqual(EndingKind.Disobey, s.Kind);
            Assert.AreEqual(1, log.Count);
        }
    }

    public class EchoFillTests
    {
        // Room 3-4: columns 1-28 between the left wall and the cracked wall, floor top 4, screen top 18.
        static List<EchoFillCell> Room34(uint seed = EchoFill.DefaultSeed) =>
            EchoFill.Order(1, 29, 4, 18, new HashSet<int> { 16, 4, 7, 10, 13 }, seed);

        [Test]
        public void FillsEveryCellOnce_AboveTheOccupiedOnes()
        {
            var cells = Room34();
            Assert.AreEqual(28 * 14 - 5, cells.Count);
            var set = new HashSet<(int, int)>(cells.Select(c => (c.X, c.Y)));
            Assert.AreEqual(cells.Count, set.Count, "no cell twice");
            Assert.IsFalse(set.Contains((16, 4)), "the player stands there");
            Assert.IsTrue(set.Contains((16, 5)));
            Assert.IsTrue(cells.All(c => c.X >= 1 && c.X < 29 && c.Y >= 4 && c.Y < 18));
        }

        [Test]
        public void EveryFigureStandsOnTheFloorOrOnAnother()
        {
            var occupied = new HashSet<int> { 16, 4, 7, 10, 13 };
            var placed = new HashSet<(int, int)>();
            foreach (var c in Room34())
            {
                bool onFloor = c.Y == 4 || (c.Y == 5 && occupied.Contains(c.X));
                Assert.IsTrue(onFloor || placed.Contains((c.X, c.Y - 1)), $"({c.X},{c.Y}) floats");
                placed.Add((c.X, c.Y));
            }
        }

        [Test]
        public void IsDeterministic_AndUsesEveryEchoLook()
        {
            var a = Room34();
            var b = Room34();
            CollectionAssert.AreEqual(a.Select(c => (c.X, c.Y, c.Mode)), b.Select(c => (c.X, c.Y, c.Mode)));
            var other = Room34(12345u);
            Assert.IsFalse(a.Select(c => (c.X, c.Y)).SequenceEqual(other.Select(c => (c.X, c.Y))), "the seed matters");
            foreach (var mode in new[] { DitherMode.Dots9, DitherMode.Dots6, DitherMode.Checker4, DitherMode.Checker2 })
                Assert.IsTrue(a.Any(c => c.Mode == mode), mode.ToString());
            Assert.IsFalse(a.Any(c => c.Mode == DitherMode.Solid || c.Mode == DitherMode.Stripes));
        }

        [Test]
        public void EmptyArea_GivesNothing()
        {
            Assert.AreEqual(0, EchoFill.Order(5, 5, 4, 18).Count);
            Assert.AreEqual(0, EchoFill.Order(1, 5, 4, 4).Count);
        }

        [Test]
        public void VisibleCount_StartsSlow_EndsFull()
        {
            Assert.AreEqual(0, EchoFill.VisibleCount(100, 0f));
            Assert.AreEqual(25, EchoFill.VisibleCount(100, 0.5f));
            Assert.AreEqual(100, EchoFill.VisibleCount(100, 1f));
            int last = 0;
            for (float p = 0f; p <= 1f; p += 0.01f)
            {
                int n = EchoFill.VisibleCount(100, p);
                Assert.GreaterOrEqual(n, last);
                last = n;
            }
        }
    }
}
