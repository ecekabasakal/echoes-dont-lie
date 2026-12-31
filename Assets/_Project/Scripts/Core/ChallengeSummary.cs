using System.Collections.Generic;
using Echoes.Levels;

namespace Echoes.Core
{
    // The challenge run's lines on the end summary (decision 2026-12-30, Q44), as text: the total time, the best
    // time (NewRecord when this run beat an earlier best) and this run's time per room (room id and time apart,
    // for the summary's columns), in the play order. Built once when the summary shows (EndingView.ShowRunTimes
    // lays them out).
    public sealed class ChallengeSummary
    {
        public const string NewRecordText = "NEW RECORD";

        public string TimeLine;
        public string BestLine;
        public bool NewRecord;
        public readonly List<(string RoomId, string Time)> Splits = new List<(string RoomId, string Time)>();

        public static string TimeText(float seconds) => RunClock.Format(seconds);

        public static string BestText(int bestCentiseconds) => "BEST " + RunClock.FormatCentiseconds(bestCentiseconds);

        public static ChallengeSummary Build(RunClock clock, IReadOnlyList<LevelDefinition> rooms, int bestCentiseconds, bool newRecord)
        {
            var summary = new ChallengeSummary
            {
                TimeLine = TimeText(clock.TotalSeconds),
                BestLine = BestText(bestCentiseconds),
                NewRecord = newRecord,
            };
            for (int i = 0; i < rooms.Count && i < clock.RoomCount; i++)
                summary.Splits.Add((rooms[i].Id, RunClock.Format(clock.SplitSeconds(i))));
            return summary;
        }
    }
}
