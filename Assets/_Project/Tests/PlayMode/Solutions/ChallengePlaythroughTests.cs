using System.Collections;
using System.IO;
using System.Linq;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Narrator;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // A whole challenge run (decision 2026-12-30) through every room of Data/RoomOrder.txt with the intended
    // solutions' real inputs (SolutionTestBase), to the disobey ending: no room waits for lines, the run clock
    // runs from 1-1 to the moment the ending starts with a time that matches the play (at least the game time
    // divided by the test's time scale, at most the real time), the per-room times add up to it, the summary shows
    // them and saves the best, the exits count toward EXITS FOUND and the normal run's save is never touched.
    public class ChallengePlaythroughTests : SolutionTestBase
    {
        const string NormalRunRoom = "2-1"; // a saved normal run that the challenge must leave alone

        static string[] PlayOrder() =>
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt"))).ToArray();

        [UnityTest]
        public IEnumerator FullChallengeRun_EveryRoom_ToTheEnding_WithAPlausibleTime()
        {
            var order = PlayOrder();
            CollectionAssert.AreEqual(new[] { "1-1", "1-2", "1-3", "1-4", "2-1", "2-3", "3-1", "3-2", "3-4" }, order,
                "the solutions below follow this order");
            double realStart = Time.realtimeSinceStartupAsDouble;
            yield return StartChallengeRun(order);
            float gameStart = Time.time;
            save.SaveRoom(NormalRunRoom);
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.ChallengeStart), "1-1 opens with the challenge line");
            Assert.IsTrue(game.Clock.Running);

            yield return Solve1_1();
            yield return NextRoom();
            yield return Solve1_2();
            yield return NextRoom();
            yield return Solve1_3();
            yield return NextRoom();
            yield return Solve1_4();
            yield return NextRoom();
            yield return Solve2_1();
            yield return NextRoom();
            yield return Solve2_3();
            yield return NextRoom();
            yield return Solve3_1();
            yield return NextRoom();
            yield return Solve3_2();
            yield return NextRoom();

            // 3-4: disobey (hold right through the opened wall to the corridor's end).
            var final = game.Final;
            Assert.IsNotNull(final, "3-4 runs as the final room");
            Assert.IsFalse(final.WaitingForPreviousLine, "challenge: the countdown does not wait for 3-2's line");
            final.Sequence.TextSeconds = 0.5f;
            final.Sequence.CreditsSeconds = 0.5f;
            Hold(1);
            yield return Until(() => final.EndingStarted, "the corridor's end", 15f);
            float gameSeconds = Time.time - gameStart;
            double realSeconds = Time.realtimeSinceStartupAsDouble - realStart;
            Hold(0);

            var clock = game.Clock;
            Assert.IsTrue(clock.Stopped, "the clock stops the moment the ending starts");
            float total = clock.TotalSeconds;
            Debug.Log($"[Solutions] challenge run: {RunClock.Format(total)} real ({gameSeconds:F1} s game time at {TimeScale}x)");
            Assert.GreaterOrEqual(total, gameSeconds / TimeScale - 0.5f, "at least the game time at the test's speed");
            Assert.LessOrEqual(total, realSeconds + 0.05f, "at most the real time");
            float sum = 0f;
            for (int i = 0; i < order.Length; i++)
            {
                Assert.Greater(clock.SplitSeconds(i), 0f, $"room {order[i]} has a time");
                sum += clock.SplitSeconds(i);
            }
            Assert.AreEqual(total, sum, 0.01f, "the room times add up to the total");

            yield return Until(() => final.View.Summary.IsShown, "the summary", 20f);
            Assert.AreEqual(total, clock.TotalSeconds, "nothing more counted after the ending started");
            Assert.IsTrue(final.View.RunTimesVisible);
            Assert.AreEqual(ChallengeSummary.TimeText(total), final.View.RunTimeText);
            Assert.AreEqual(order.Length, final.View.SplitsShown);
            Assert.AreEqual("1-1", final.View.SplitRoomLabel(0).text);
            Assert.AreEqual(RunClock.Format(clock.SplitSeconds(0)), final.View.SplitLabel(0).text);
            Assert.AreEqual(RunClock.Centiseconds(total), save.Challenge.BestCentiseconds, "the first run is the best");
            Assert.IsFalse(game.NewRecord, "nothing to beat on the first run");
            Assert.IsFalse(final.View.NewRecordVisible, "no NEW RECORD on the first run");
            Assert.AreEqual(ChallengeSummary.BestText(RunClock.Centiseconds(total)), final.View.BestText, "BEST is this run's time");
            Assert.IsFalse(final.View.ChallengeUnlockedVisible);

            Assert.Greater(game.Ledger.ToldCount, 0, "this run's lies");
            StringAssert.StartsWith("You caught ", final.View.Summary.NoteText);
            StringAssert.EndsWith(game.ExitsSummary, final.View.Summary.NoteText);
            Assert.AreEqual(order.Length - 1, CountExitsFound(order), "one exit found per room (route A) but 3-4");
            Assert.AreEqual(NormalRunRoom, save.CurrentRoomId, "the normal run's save is untouched");
        }

        int CountExitsFound(string[] order)
        {
            int n = 0;
            foreach (var id in order)
            {
                if (save.Exits.IsFound(ExitsFound.IdFor(id, 'X')) || save.Exits.IsFound(ExitsFound.IdFor(id, 'O'))) n++;
            }
            return n;
        }
    }
}
