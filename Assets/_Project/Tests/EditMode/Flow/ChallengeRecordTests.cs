using Echoes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Flow
{
    // Challenge mode's lasting record (decision 2026-12-30): unlocked once, the best time, kept by NEW TEST /
    // PLAY AGAIN / finishing a run (SaveData.Clear), cleared by RESET PROGRESS (ResetAll).
    public class ChallengeRecordTests
    {
        const string Key = "echoes.tests.challengeRecord";
        SaveData save;

        [SetUp]
        public void SetUp()
        {
            save = new SaveData(Key);
            save.ResetAll();
        }

        [TearDown]
        public void TearDown() => save.ResetAll();

        [Test]
        public void Locked_UntilUnlocked_ThenUnlockReportsOnlyTheFirstTime()
        {
            Assert.IsFalse(save.Challenge.Unlocked);
            Assert.IsTrue(save.Challenge.Unlock(), "the first finish unlocks");
            Assert.IsTrue(save.Challenge.Unlocked);
            Assert.IsFalse(save.Challenge.Unlock(), "already unlocked: no CHALLENGE UNLOCKED again");
            Assert.IsTrue(new SaveData(Key).Challenge.Unlocked, "saved");
        }

        [Test]
        public void FirstRun_SetsTheBest_WithoutANewRecord()
        {
            Assert.IsFalse(save.Challenge.HasBest);
            Assert.AreEqual(-1, save.Challenge.BestCentiseconds);
            Assert.IsFalse(save.Challenge.Submit(12345), "nothing to beat");
            Assert.AreEqual(12345, save.Challenge.BestCentiseconds);
        }

        [Test]
        public void Faster_IsANewRecord_EqualOrSlowerIsNot()
        {
            save.Challenge.Submit(10000);
            Assert.IsFalse(save.Challenge.Submit(10000), "equal");
            Assert.IsFalse(save.Challenge.Submit(10001), "slower");
            Assert.AreEqual(10000, save.Challenge.BestCentiseconds, "the best stays");
            Assert.IsTrue(save.Challenge.Submit(9999), "faster");
            Assert.AreEqual(9999, save.Challenge.BestCentiseconds);
        }

        [Test]
        public void Clear_KeepsIt_ResetAllClearsIt()
        {
            save.Challenge.Unlock();
            save.Challenge.Submit(5000);
            save.Clear(); // NEW TEST, PLAY AGAIN, finishing a run
            Assert.IsTrue(save.Challenge.Unlocked);
            Assert.AreEqual(5000, save.Challenge.BestCentiseconds);
            Assert.IsTrue(save.HasProgress, "something for RESET PROGRESS to clear");

            save.ResetAll();
            Assert.IsFalse(save.Challenge.Unlocked, "locked again");
            Assert.IsFalse(save.Challenge.HasBest, "best time cleared");
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ChallengeSuffix + "unlocked"));
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ChallengeSuffix + "bestCs"));
            Assert.IsFalse(save.HasProgress);
        }

        [Test]
        public void OnlyUnlocked_CountsAsProgress()
        {
            save.Challenge.Unlock();
            Assert.IsTrue(save.HasProgress);
        }
    }
}
