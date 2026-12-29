using System.Collections.Generic;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.Core
{
    // The real exits the PLAYER has ever left through, across all runs (decision 2026-12-29: "EXITS FOUND x/y"
    // on the end summary). One PlayerPrefs key per exit id (room id + exit symbol, e.g. "2-1X"), apart from the
    // progress save: finishing the game (GameManager.FinishGame) and NEW TEST clear SaveData, never this. An index
    // key lists the ids written, so ClearAll (RESET PROGRESS, tests) can remove them all without knowing the rooms.
    public sealed class ExitsFound
    {
        const char IndexSeparator = '|';

        readonly string prefix;
        readonly string indexKey;

        public ExitsFound(string keyPrefix)
        {
            prefix = keyPrefix;
            indexKey = keyPrefix + "index";
        }

        public static string IdFor(string roomId, char exitSymbol) => roomId + exitSymbol;

        public bool IsFound(string exitId) => PlayerPrefs.GetInt(prefix + exitId, 0) == 1;

        // True if this is the first time.
        public bool MarkFound(string exitId)
        {
            if (string.IsNullOrEmpty(exitId) || IsFound(exitId)) return false;
            PlayerPrefs.SetInt(prefix + exitId, 1);
            string index = PlayerPrefs.GetString(indexKey, "");
            PlayerPrefs.SetString(indexKey, index.Length == 0 ? exitId : index + IndexSeparator + exitId);
            PlayerPrefs.Save();
            return true;
        }

        public int CountFound(IReadOnlyList<string> exitIds)
        {
            int count = 0;
            for (int i = 0; i < exitIds.Count; i++)
                if (IsFound(exitIds[i])) count++;
            return count;
        }

        public bool Any => PlayerPrefs.GetString(indexKey, "").Length > 0;

        // RESET PROGRESS and tests: forget every exit found under this save key (no key is left behind).
        public void ClearAll()
        {
            foreach (var id in PlayerPrefs.GetString(indexKey, "").Split(IndexSeparator))
                if (id.Length > 0) PlayerPrefs.DeleteKey(prefix + id);
            PlayerPrefs.DeleteKey(indexKey);
            PlayerPrefs.Save();
        }

        // Every real exit of the rooms (the play order) except the final room's, once each: the "y" of x/y.
        public static List<string> RealExitIds(IReadOnlyList<LevelDefinition> rooms)
        {
            var ids = new List<string>();
            foreach (var room in rooms)
            {
                if (room == null || room.IsFinalRoom) continue;
                foreach (var exit in room.Exits)
                {
                    string id = IdFor(room.Id, exit.Symbol);
                    if (!exit.IsFake && !ids.Contains(id)) ids.Add(id);
                }
            }
            return ids;
        }

        public static string SummaryText(int found, int total) => "EXITS FOUND " + found + "/" + total;

        // The end summary line: the lie count (null when no lie was told) next to the exits found.
        public const string Separator = "   ";

        public static string WithLies(string liesSummary, string exitsSummary) =>
            string.IsNullOrEmpty(liesSummary) ? exitsSummary : liesSummary + Separator + exitsSummary;
    }
}
