using UnityEngine;

namespace Echoes.Core
{
    // Challenge mode's lasting record (decision 2026-12-30), in the save that survives finishing the game, next to
    // the exits found: whether challenge mode is unlocked (finishing the game once in normal mode) and the best
    // challenge run time (whole centiseconds, RunClock.Centiseconds). SaveData.Clear (NEW TEST, PLAY AGAIN,
    // finishing a run) never touches it; SaveData.ResetAll (RESET PROGRESS) clears it.
    public sealed class ChallengeRecord
    {
        readonly string unlockedKey;
        readonly string bestKey;

        public ChallengeRecord(string keyPrefix)
        {
            unlockedKey = keyPrefix + "unlocked";
            bestKey = keyPrefix + "bestCs";
        }

        public bool Unlocked => PlayerPrefs.GetInt(unlockedKey, 0) == 1;

        // True if this call unlocked it (the summary then shows CHALLENGE UNLOCKED).
        public bool Unlock()
        {
            if (Unlocked) return false;
            PlayerPrefs.SetInt(unlockedKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        public bool HasBest => PlayerPrefs.HasKey(bestKey);

        // The best run time in centiseconds, or -1 if no challenge run was finished yet.
        public int BestCentiseconds => PlayerPrefs.GetInt(bestKey, -1);

        // A finished run's time. Saved if it is the first or faster than the best; true only if it beat an earlier
        // best (NEW RECORD: the first run has nothing to beat, and an equal time is not a record).
        public bool Submit(int centiseconds)
        {
            int best = BestCentiseconds;
            if (best >= 0 && centiseconds >= best) return false;
            PlayerPrefs.SetInt(bestKey, centiseconds);
            PlayerPrefs.Save();
            return best >= 0;
        }

        public bool Any => Unlocked || HasBest;

        public void ClearAll()
        {
            PlayerPrefs.DeleteKey(unlockedKey);
            PlayerPrefs.DeleteKey(bestKey);
            PlayerPrefs.Save();
        }
    }
}
