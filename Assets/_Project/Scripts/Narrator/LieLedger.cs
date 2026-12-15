using System;
using System.Collections.Generic;

namespace Echoes.Narrator
{
    // The lies the narrator has told and the ones the player caught, across rooms (keys from
    // RoomScript.LieKey). Y = lies told in the rooms visited so far (a counted room's lies are told when the
    // room starts), X = lies caught. Saved with the progress (SaveData), so CONTINUE keeps both; NEW TEST
    // clears them. A caught lie stays caught (replaying a room does not count it twice).
    public sealed class LieLedger
    {
        const char KeySeparator = '|';
        const char SectionSeparator = '\n';

        readonly HashSet<string> told = new HashSet<string>();
        readonly HashSet<string> caught = new HashSet<string>();

        public int ToldCount => told.Count;
        public int CaughtCount => caught.Count;

        // Raised after any change (to save it).
        public event Action Changed;

        public bool IsTold(string key) => told.Contains(key);
        public bool IsCaught(string key) => caught.Contains(key);

        public bool MarkTold(string key)
        {
            if (string.IsNullOrEmpty(key) || !told.Add(key)) return false;
            Changed?.Invoke();
            return true;
        }

        // A caught lie also counts as told.
        public bool MarkCaught(string key)
        {
            if (string.IsNullOrEmpty(key) || !caught.Add(key)) return false;
            told.Add(key);
            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            if (told.Count == 0 && caught.Count == 0) return;
            told.Clear();
            caught.Clear();
            Changed?.Invoke();
        }

        // End-of-demo / end-of-game summary (Section 5.1, count only).
        public string Summary => SummaryText(CaughtCount, ToldCount);

        public static string SummaryText(int caughtCount, int toldCount) =>
            "You caught " + caughtCount + " of " + toldCount + (toldCount == 1 ? " lie." : " lies.");

        // "<told keys joined by |>\n<caught keys joined by |>"
        public string Serialize()
        {
            var t = new List<string>(told);
            var c = new List<string>(caught);
            t.Sort(StringComparer.Ordinal);
            c.Sort(StringComparer.Ordinal);
            return string.Join(KeySeparator.ToString(), t) + SectionSeparator + string.Join(KeySeparator.ToString(), c);
        }

        // Unknown or malformed text gives an empty ledger (never throws).
        public static LieLedger Deserialize(string text)
        {
            var ledger = new LieLedger();
            if (string.IsNullOrEmpty(text)) return ledger;
            string[] parts = text.Split(SectionSeparator);
            AddKeys(ledger.told, parts[0]);
            if (parts.Length > 1) AddKeys(ledger.caught, parts[1]);
            foreach (var key in ledger.caught) ledger.told.Add(key);
            return ledger;
        }

        static void AddKeys(HashSet<string> set, string joined)
        {
            foreach (var key in joined.Split(KeySeparator))
                if (key.Length > 0) set.Add(key);
        }
    }
}
