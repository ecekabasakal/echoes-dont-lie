using Echoes.Ending;
using Echoes.Narrator;
using NUnit.Framework;

namespace Echoes.Tests.Ending
{
    // Q29.5 b: the final room's countdown waits for the previous room's completed line.
    public class PreviousLineHoldTests
    {
        const float Dt = 0.02f;

        [Test]
        public void NoCarriedLine_DoesNotHold()
        {
            var hold = new PreviousLineHold(null);
            Assert.IsTrue(hold.Done);
            Assert.IsFalse(hold.Holding(null, Dt));
        }

        [Test]
        public void HoldsWhileTheCarriedLineIsCurrent_ReleasesWhenItEnds()
        {
            var line = new NarratorLine("So now you watch yourself.");
            var hold = new PreviousLineHold(line);
            for (int i = 0; i < 100; i++) Assert.IsTrue(hold.Holding(line, Dt), "step " + i); // 2 s
            Assert.IsFalse(hold.Holding(null, Dt), "typed and held: gone from the screen");
            Assert.IsTrue(hold.Done);
            Assert.IsFalse(hold.Holding(line, Dt), "released for good");
        }

        [Test]
        public void ReleasesWhenTheNextLineStarts()
        {
            var line = new NarratorLine("Done.");
            var hold = new PreviousLineHold(line);
            Assert.IsTrue(hold.Holding(line, Dt));
            Assert.IsFalse(hold.Holding(new NarratorLine("THIS TIME, DO NOTHING."), Dt));
        }

        [Test]
        public void ReleasesAfterMaxSeconds_EvenIfTheLineIsStillShown()
        {
            var line = new NarratorLine("A very long line.");
            var hold = new PreviousLineHold(line);
            int steps = 0;
            while (hold.Holding(line, Dt)) steps++;
            Assert.AreEqual(PreviousLineHold.MaxSeconds, (steps + 1) * Dt, Dt);
        }
    }
}
