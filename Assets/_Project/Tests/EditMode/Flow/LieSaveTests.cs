using Echoes.Core;
using Echoes.Narrator;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Flow
{
    // "You caught X of Y lies." is saved with the progress (CONTINUE keeps it, NEW TEST clears it) and shown
    // on the end-of-demo screen.
    public class LieSaveTests
    {
        const string Key = "echoes.tests.lieSave";
        SaveData save;

        [SetUp]
        public void SetUp()
        {
            save = new SaveData(Key);
            save.Clear();
        }

        [TearDown]
        public void TearDown() => save.Clear();

        [Test]
        public void Ledger_SurvivesASaveRoundTrip()
        {
            var ledger = new LieLedger();
            ledger.Changed += () => save.SaveLies(ledger.Serialize());
            ledger.MarkTold("Narrator_1_4#0");
            ledger.MarkCaught("Narrator_2_1#0");

            var loaded = LieLedger.Deserialize(new SaveData(Key).Lies);
            Assert.AreEqual(2, loaded.ToldCount);
            Assert.AreEqual(1, loaded.CaughtCount);
        }

        [Test]
        public void Clear_ForgetsTheRoomAndTheLies()
        {
            save.SaveRoom("1-4");
            save.SaveLies("A#0\nA#0");
            save.Clear();
            Assert.IsFalse(save.HasSave);
            Assert.AreEqual("", save.Lies);
            Assert.AreEqual(0, LieLedger.Deserialize(save.Lies).ToldCount);
        }

        [Test]
        public void Lies_DoNotMakeASave()
        {
            save.SaveLies("A#0\n");
            Assert.IsFalse(save.HasSave, "CONTINUE still needs a room");
        }

        [Test]
        public void Summary_ShownOnlyOnceALieWasTold()
        {
            Assert.IsNull(GameManager.LiesSummary(null));
            var ledger = new LieLedger();
            Assert.IsNull(GameManager.LiesSummary(ledger));
            ledger.MarkTold("A#0");
            Assert.AreEqual("You caught 0 of 1 lies.", GameManager.LiesSummary(ledger));
            ledger.MarkCaught("A#0");
            ledger.MarkTold("B#0");
            Assert.AreEqual("You caught 1 of 2 lies.", GameManager.LiesSummary(ledger));
        }

        [Test]
        public void OverlayNote_ShowsAndHides()
        {
            var root = new GameObject("OverlayNoteTest");
            try
            {
                var screen = OverlayScreen.Create(root.transform, "End", "END OF DEMO", Color.black, 30);
                Assert.IsFalse(screen.NoteVisible);
                screen.SetNote("You caught 1 of 2 lies.");
                Assert.IsTrue(screen.NoteVisible);
                Assert.AreEqual("You caught 1 of 2 lies.", screen.NoteText);
                screen.SetNote(null);
                Assert.IsFalse(screen.NoteVisible);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // The HUD's controls line sits under the narrator box (box bottom = 720 - 616 - 76 = 28 px).
        [Test]
        public void HudControlsLine_DoesNotOverlapTheNarratorBox()
        {
            var root = new GameObject("HudLayoutTest");
            try
            {
                var hud = HudView.Create(root.transform, null);
                var rt = hud.ControlsRect;
                Assert.AreEqual(0f, rt.anchorMin.y);
                float top = rt.anchoredPosition.y + rt.sizeDelta.y * (1f - rt.pivot.y);
                float boxBottom = UIFactory.ReferenceHeight - NarratorBox.BoxPosition.y - NarratorBox.BoxSize.y;
                Assert.LessOrEqual(top, boxBottom);
                Assert.GreaterOrEqual(rt.anchoredPosition.y - rt.sizeDelta.y * rt.pivot.y, 0f, "still on screen");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
