using System.Collections.Generic;
using Echoes.Narrator;
using NUnit.Framework;

namespace Echoes.Tests.Narrator
{
    public class RoomNarrationTests
    {
        const string Data = @"
[Lies]
say: Intro.
claim false plate: Two plates.
claim true door: The door opens.
claim false fake-exit: That is the exit.
on first-echo: Echo one.
on lie-caught: Hm.
on room-completed: Done.
on zone-Z: Zone one.
on zone-Z: Zone two.
on player-on-echo: On you.

[Exits]
say: Two doors.
on exit-O: You took the other one.
on exit-O: Bold.
on room-completed: Done.

[Uncounted]
lies: not-counted
claim false plate: Never counted.
";

        NarratorScriptSet scripts;
        NarratorQueue queue;
        LieLedger ledger;

        [SetUp]
        public void SetUp()
        {
            var r = NarratorScriptParser.Parse(Data);
            Assert.IsTrue(r.Success, r.ToString());
            scripts = r.Scripts;
            queue = new NarratorQueue();
            ledger = new LieLedger();
        }

        RoomNarration Visit(string id)
        {
            var n = new RoomNarration(scripts.Get(id), queue, ledger);
            n.Begin();
            return n;
        }

        List<string> Drain()
        {
            var spoken = new List<string>();
            queue.LineStarted += l => spoken.Add(l.Text);
            for (int i = 0; i < 2000 && !queue.IsIdle; i++) queue.Tick(0.05f);
            return spoken;
        }

        [Test]
        public void Begin_QueuesTheLinesInFileOrder_AndTellsTheLies()
        {
            Visit("Lies");
            CollectionAssert.AreEqual(new[] { "Intro.", "Two plates.", "The door opens.", "That is the exit." }, Drain());
            Assert.AreEqual(2, ledger.ToldCount, "only false claims are lies");
            Assert.AreEqual(0, ledger.CaughtCount);
        }

        [Test]
        public void Reactions_PlayOncePerVisit()
        {
            var n = Visit("Lies");
            queue.ClearAll();
            Assert.IsTrue(n.Trigger(NarratorEvent.FirstEcho));
            Assert.IsFalse(n.Trigger(NarratorEvent.FirstEcho));
            Assert.IsTrue(n.HasFired(NarratorEvent.FirstEcho));
            Assert.IsTrue(n.Trigger(NarratorEvent.FirstDeath), "an event without a line is still marked");
            CollectionAssert.AreEqual(new[] { "Echo one." }, Drain());

            var again = Visit("Lies");
            queue.ClearAll();
            Assert.IsTrue(again.Trigger(NarratorEvent.FirstEcho), "a new visit (restart) speaks again");
        }

        [Test]
        public void ZoneLines_PlayOncePerVisit_PerSymbol()
        {
            var n = Visit("Lies");
            queue.ClearAll();
            Assert.IsFalse(n.HasFiredZone('Z'));
            Assert.IsTrue(n.TriggerZone('Z'));
            Assert.IsFalse(n.TriggerZone('Z'), "once per visit");
            Assert.IsTrue(n.HasFiredZone('Z'));
            Assert.IsTrue(n.TriggerZone('q'), "a zone without lines is still marked");
            Assert.IsFalse(n.HasFired(NarratorEvent.LieCaught), "zones are not other events");
            CollectionAssert.AreEqual(new[] { "Zone one.", "Zone two." }, Drain());

            var again = new RoomNarration(scripts.Get("Lies"), queue, ledger);
            Assert.IsTrue(again.TriggerZone('Z'), "a new visit (restart) speaks again");
        }

        [Test]
        public void PlayerOnEcho_PlaysOncePerVisit()
        {
            var n = Visit("Lies");
            queue.ClearAll();
            Assert.IsTrue(n.Trigger(NarratorEvent.PlayerOnEcho));
            Assert.IsFalse(n.Trigger(NarratorEvent.PlayerOnEcho));
            CollectionAssert.AreEqual(new[] { "On you." }, Drain());
        }

        [Test]
        public void RoomCompleted_WithInterrupt_ReplacesWhatIsOnScreen()
        {
            var n = Visit("Lies");
            queue.Tick(0.01f);
            n.Trigger(NarratorEvent.RoomCompleted, true);
            Assert.AreEqual("Done.", queue.Current.Text);
            Assert.AreEqual(0, queue.PendingCount);
        }

        [Test]
        public void EchoTouchingASubject_CatchesItsLieOnce_AndReacts()
        {
            var n = Visit("Lies");
            queue.ClearAll();
            var caught = new List<int>();
            n.LieCaught += (_, i) => caught.Add(i);

            Assert.IsTrue(n.HasUncaughtLie(LieSubjects.Plate));
            Assert.AreEqual(1, n.EchoTouched(LieSubjects.Plate));
            Assert.AreEqual(0, n.EchoTouched(LieSubjects.Plate), "caught once");
            Assert.IsFalse(n.HasUncaughtLie(LieSubjects.Plate));
            Assert.AreEqual(0, n.EchoTouched(LieSubjects.Door), "true claims are never caught");
            Assert.AreEqual(0, n.EchoTouched(LieSubjects.Spikes), "no claim about it");
            CollectionAssert.AreEqual(new[] { 0 }, caught);
            Assert.AreEqual(1, ledger.CaughtCount);
            Assert.AreEqual(2, ledger.ToldCount);
            Assert.IsTrue(ledger.IsCaught("Lies#0"));
            CollectionAssert.AreEqual(new[] { "Hm." }, Drain());
        }

        [Test]
        public void CaughtLies_StayCaught_WhenTheRoomIsPlayedAgain()
        {
            Visit("Lies").EchoTouched(LieSubjects.FakeExit);
            var again = Visit("Lies");
            Assert.IsFalse(again.HasUncaughtLie(LieSubjects.FakeExit));
            Assert.AreEqual(0, again.EchoTouched(LieSubjects.FakeExit));
            Assert.AreEqual(1, ledger.CaughtCount);
            Assert.AreEqual(2, ledger.ToldCount, "not told twice");
        }

        [Test]
        public void UncountedRoom_NeverTellsOrCatches()
        {
            var n = Visit("Uncounted");
            Assert.AreEqual(0, ledger.ToldCount);
            Assert.IsFalse(n.HasUncaughtLie(LieSubjects.Plate));
            Assert.AreEqual(0, n.EchoTouched(LieSubjects.Plate));
            Assert.AreEqual(0, ledger.CaughtCount);
        }

        // ---------- exit-<symbol> (decision 2026-12-29: the narrator reacts per exit) ----------

        [Test]
        public void TriggerExit_WithLinesForThatExit_SpeaksThemInsteadOfRoomCompleted()
        {
            var n = Visit("Exits");
            Assert.IsTrue(n.TriggerExit('O'));
            Assert.AreEqual("You took the other one.", queue.Current.Text, "replaces what is on screen");
            Assert.IsTrue(n.HasFired(NarratorEvent.RoomCompleted), "the room counts as completed");
            Assert.IsFalse(n.Trigger(NarratorEvent.RoomCompleted, true), "room-completed is not spoken as well");
            Assert.IsFalse(n.TriggerExit('X'));
            CollectionAssert.AreEqual(new[] { "Bold." }, Drain());
        }

        [Test]
        public void TriggerExit_WithoutLinesForThatExit_SpeaksRoomCompleted()
        {
            var n = Visit("Exits");
            Assert.IsTrue(n.TriggerExit('X'));
            Assert.AreEqual("Done.", queue.Current.Text);
            Assert.IsTrue(n.HasFired(NarratorEvent.RoomCompleted));
            Assert.IsFalse(n.TriggerExit('O'), "only one completion line per visit");
            Assert.AreEqual("Done.", queue.Current.Text);
        }

        [Test]
        public void TriggerExit_NoLinesAtAll_ClearsTheBox()
        {
            var n = Visit("Uncounted");
            Assert.IsFalse(queue.IsIdle, "its intro is queued");
            Assert.IsTrue(n.TriggerExit('X'));
            Assert.IsTrue(queue.IsIdle, "nothing to say: the box clears, as with room-completed");
        }
    }

    public class LieLedgerTests
    {
        [Test]
        public void TotalsAcrossRooms()
        {
            var l = new LieLedger();
            int changes = 0;
            l.Changed += () => changes++;
            Assert.IsTrue(l.MarkTold("A#0"));
            Assert.IsFalse(l.MarkTold("A#0"));
            l.MarkTold("B#0");
            Assert.IsTrue(l.MarkCaught("B#0"));
            Assert.IsFalse(l.MarkCaught("B#0"));
            Assert.AreEqual(2, l.ToldCount);
            Assert.AreEqual(1, l.CaughtCount);
            Assert.AreEqual(3, changes);
            Assert.AreEqual("You caught 1 of 2 lies.", l.Summary);
        }

        [Test]
        public void CaughtImpliesTold()
        {
            var l = new LieLedger();
            l.MarkCaught("X#0");
            Assert.AreEqual(1, l.ToldCount);
        }

        [Test]
        public void SerializeRoundTrip()
        {
            var l = new LieLedger();
            l.MarkTold("Narrator_1_4#0");
            l.MarkTold("Narrator_2_1#0");
            l.MarkCaught("Narrator_2_1#0");
            var back = LieLedger.Deserialize(l.Serialize());
            Assert.AreEqual(2, back.ToldCount);
            Assert.AreEqual(1, back.CaughtCount);
            Assert.IsTrue(back.IsCaught("Narrator_2_1#0"));
            Assert.IsTrue(back.IsTold("Narrator_1_4#0"));
            Assert.IsFalse(back.IsCaught("Narrator_1_4#0"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("\n")]
        [TestCase("a|b\nc\nextra")]
        public void Deserialize_NeverThrows(string text)
        {
            var l = LieLedger.Deserialize(text);
            Assert.IsNotNull(l);
            Assert.LessOrEqual(l.CaughtCount, l.ToldCount);
        }

        [Test]
        public void Clear_EmptiesBoth()
        {
            var l = new LieLedger();
            l.MarkCaught("A#0");
            l.Clear();
            Assert.AreEqual(0, l.ToldCount);
            Assert.AreEqual(0, l.CaughtCount);
        }
    }
}
