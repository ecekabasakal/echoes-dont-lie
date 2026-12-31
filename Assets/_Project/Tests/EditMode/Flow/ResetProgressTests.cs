using Echoes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    // RESET PROGRESS on the title (decision 2026-12-29): SaveData.ResetAll clears every key a run leaves behind
    // (the room CONTINUE resumes, the lie record, every exit found and the exits index), so the next run is a
    // first run. HasProgress decides whether the title offers the reset at all.
    public class ResetProgressTests
    {
        const string Key = "echoes.tests.resetProgress";

        static readonly string[] Exits = { "1-3X", "1-3O", "2-1X" };

        SaveData save;

        [SetUp]
        public void SetUp()
        {
            save = new SaveData(Key);
            save.ResetAll();
        }

        [TearDown]
        public void TearDown() => save.ResetAll();

        void PlayARun()
        {
            save.SaveRoom("2-1");
            save.SaveLies("told:3;caught:1");
            foreach (var id in Exits) save.Exits.MarkFound(id);
        }

        [Test]
        public void ResetAll_ClearsEveryKeyARunWrites()
        {
            PlayARun();
            Assert.IsTrue(PlayerPrefs.HasKey(Key));
            Assert.IsTrue(PlayerPrefs.HasKey(Key + SaveData.LiesSuffix));

            save.ResetAll();

            Assert.IsFalse(PlayerPrefs.HasKey(Key), "the room CONTINUE resumes");
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.LiesSuffix), "the lie record");
            foreach (var id in Exits)
                Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ExitsSuffix + id), "exit " + id);
            Assert.IsFalse(PlayerPrefs.HasKey(Key + SaveData.ExitsSuffix + "index"), "the exits index");
            Assert.IsFalse(save.HasSave);
            Assert.AreEqual("", save.Lies);
            Assert.AreEqual(0, save.Exits.CountFound(Exits), "exits found back to 0");
            Assert.IsFalse(save.HasProgress);
        }

        [Test]
        public void ResetAll_LeavesOtherSaveSlotsAlone()
        {
            var other = new SaveData(Key + ".other");
            try
            {
                other.SaveRoom("1-2");
                other.Exits.MarkFound("1-3X");
                PlayARun();
                save.ResetAll();
                Assert.IsTrue(other.HasSave);
                Assert.IsTrue(other.Exits.IsFound("1-3X"));
            }
            finally { other.ResetAll(); }
        }

        [Test]
        public void HasProgress_IsTrueForAnyOneThingToReset()
        {
            Assert.IsFalse(save.HasProgress, "a fresh save");

            save.SaveRoom("1-1");
            Assert.IsTrue(save.HasProgress, "a run to continue");
            save.ResetAll();

            save.SaveLies("told:1;caught:0");
            Assert.IsTrue(save.HasProgress, "a lie record");
            save.ResetAll();

            save.Exits.MarkFound("1-3X");
            Assert.IsTrue(save.HasProgress, "only exits found (the game was finished: Clear keeps them)");
            save.Clear();
            Assert.IsTrue(save.HasProgress, "Clear (NEW TEST, finishing the game) keeps the exits found");
            save.ResetAll();
            Assert.IsFalse(save.HasProgress);
        }

        [Test]
        public void ResetAll_OnAnEmptySave_IsHarmless()
        {
            Assert.DoesNotThrow(() => save.ResetAll());
            Assert.IsFalse(save.HasProgress);
        }
    }
}
