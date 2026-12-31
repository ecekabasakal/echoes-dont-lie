using System.Collections.Generic;
using Echoes.Core;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.Tests.Style
{
    // The end summary's layout (EndingView's class comment). With a challenge result (decision 2026-12-30, Q44):
    // TOTAL TIME, BEST / NEW RECORD, ROOM TIMES and the room grid, the rules, the lie / exits note and the
    // PLAY AGAIN / TITLE menu, in that order from the top, never overlap each other or the narrator box (the
    // new-record line), stay inside the 1280x720 frame, and the longest plausible texts fit their rects. In a
    // normal run CHALLENGE UNLOCKED does the same, with the note and menu where they always were. Checked at
    // every screen size the game is tested at: the canvas scaler (Expand) fits the frame to the screen, so the
    // frame positions hold everywhere, while the text is set at the scaled font size and may measure differently.
    public class EndingLayoutTests
    {
        const string LongTime = "59:59.99";
        const string LongBest = "BEST 59:59.99";
        const string LongNote = "You caught 12 of 12 lies.   EXITS FOUND 16/16";
        static readonly string[] PlayOrder = { "1-1", "1-2", "1-3", "1-4", "2-1", "2-3", "3-1", "3-2", "3-4" };

        static readonly Vector2Int[] ScreenSizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1366, 768), new Vector2Int(1440, 900), new Vector2Int(1920, 1080),
            new Vector2Int(640, 360), new Vector2Int(1280, 800), new Vector2Int(1024, 768), new Vector2Int(800, 600),
            new Vector2Int(2560, 1080),
        };

        GameObject root;
        EndingView view;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("EndingLayoutTests");
            view = EndingView.Create(root.transform);
            view.Summary.Add(GameManager.PlayAgainLabel, null);
            view.Summary.Add(GameManager.TitleLabel, null);
            view.Summary.gameObject.SetActive(true); // shown, as when FinalRoom shows the run result (no event system)
            view.Summary.SetNote(LongNote);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        void ShowChallenge(bool newRecord, IReadOnlyList<string> rooms = null)
        {
            var run = new ChallengeSummary { TimeLine = LongTime, BestLine = LongBest, NewRecord = newRecord };
            foreach (var id in rooms ?? PlayOrder) run.Splits.Add((id, LongTime));
            view.ShowRunTimes(run);
        }

        // As the canvas scaler (Expand) sets it for this screen; the scaler itself only runs in play.
        void SetScreen(Vector2Int size)
        {
            float scale = Mathf.Min(size.x / UIFactory.ReferenceWidth, size.y / UIFactory.ReferenceHeight);
            foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                scaler.enabled = false;
                scaler.GetComponent<Canvas>().scaleFactor = scale;
            }
            Canvas.ForceUpdateCanvases();
        }

        // The rect in its frame's pixels, top-left origin (x right, y down), like UIFactory.PlaceTopLeft.
        static Rect InFrame(RectTransform rt)
        {
            var frame = rt.parent;
            while (frame != null && frame.name != "Frame") frame = frame.parent;
            Assert.IsNotNull(frame, rt.name + " is in a frame");
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = frame.InverseTransformPoint(corners[0]), max = frame.InverseTransformPoint(corners[2]);
            var f = ((RectTransform)frame).rect;
            return Rect.MinMaxRect(min.x - f.xMin, f.yMax - max.y, max.x - f.xMin, f.yMax - min.y);
        }

        RectTransform Menu => (RectTransform)view.Summary.Menu.transform;

        Text Note
        {
            get
            {
                foreach (var t in view.Summary.GetComponentsInChildren<Text>(true))
                    if (t.name == "Note") return t;
                Assert.Fail("the summary's note");
                return null;
            }
        }

        // Everything drawn on the summary (the menu as one box, a box's own label inside it) plus the narrator box.
        Dictionary<string, Rect> VisibleParts()
        {
            var parts = new Dictionary<string, Rect>();
            foreach (var g in view.Summary.GetComponentsInChildren<Graphic>(false))
            {
                if (g.name == "Background" || g.transform.IsChildOf(Menu)) continue;
                if (g is Text t && string.IsNullOrEmpty(t.text)) continue;           // the summary's empty heading
                if (g.transform.parent.GetComponent<Graphic>() != null) continue;    // NEW RECORD's label, in its box
                parts.Add(g.transform.parent.name + "/" + g.name, InFrame(g.rectTransform));
            }
            parts.Add("menu", InFrame(Menu));
            parts.Add("narrator box", new Rect(NarratorBox.BoxPosition, NarratorBox.BoxSize));
            return parts;
        }

        // Touching edges are fine (float noise of the frame transforms allowed).
        static bool Overlap(Rect a, Rect b) =>
            a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;

        static void AssertApartOnScreenAboveTheNarratorBox(Dictionary<string, Rect> parts, string context)
        {
            var failures = new List<string>();
            var names = new List<string>(parts.Keys);
            for (int i = 0; i < names.Count; i++)
            {
                var r = parts[names[i]];
                if (r.xMin < -0.01f || r.yMin < -0.01f || r.xMax > UIFactory.ReferenceWidth + 0.01f)
                    failures.Add($"{names[i]} {r} off the frame");
                if (names[i] != "narrator box" && r.yMax > NarratorBox.BoxPosition.y + 0.01f)
                    failures.Add($"{names[i]} {r} below the narrator box's top");
                for (int j = i + 1; j < names.Count; j++)
                    if (Overlap(r, parts[names[j]])) failures.Add($"{names[i]} {r} overlaps {names[j]} {parts[names[j]]}");
            }
            Assert.IsEmpty(failures, context + ":\n" + string.Join("\n", failures));
        }

        // Every shown text fits its rect at the current scale (Overflow never clips, so this keeps the glyphs inside
        // the rects the overlap check sees).
        void AssertAllTextFits(string context)
        {
            var failures = new List<string>();
            foreach (var t in view.Summary.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                var size = t.rectTransform.rect.size;
                if (t.preferredWidth > size.x + 0.01f) failures.Add($"'{t.text}' {t.preferredWidth} wider than {t.name} {size.x}");
                if (t.preferredHeight > size.y + 2f) failures.Add($"'{t.text}' {t.preferredHeight} taller than {t.name} {size.y}");
            }
            Assert.IsEmpty(failures, context + ":\n" + string.Join("\n", failures));
        }

        [Test]
        public void ChallengeResult_NothingOverlaps_AllOnScreen_AllTextFits([ValueSource(nameof(ScreenSizes))] Vector2Int screen,
            [Values(false, true)] bool newRecord)
        {
            ShowChallenge(newRecord);
            SetScreen(screen);
            var parts = VisibleParts();
            foreach (var name in new[] { "RunResult/TotalCaption", "RunResult/RunTime", "RunResult/Best", "RunResult/SplitsHeader",
                         "RunResult/SplitsRule", "RunResult/NoteRule", "Frame/Note", "Split 8/Room", "Split 8/Time" })
                Assert.IsTrue(parts.ContainsKey(name), name);
            Assert.AreEqual(newRecord, parts.ContainsKey("RunResult/NewRecord"), "the NEW RECORD box only on a record");
            Assert.Greater(parts["menu"].height, 2f * MenuView.ItemHeight, "both entries counted in the menu's box");
            Assert.IsFalse(view.ChallengeUnlockedVisible);
            string context = $"{screen.x}x{screen.y}, new record {newRecord}";
            AssertApartOnScreenAboveTheNarratorBox(parts, context);
            AssertAllTextFits(context);
        }

        [Test]
        public void ChallengeUnlocked_NormalSummary_NothingOverlaps_AllTextFits([ValueSource(nameof(ScreenSizes))] Vector2Int screen)
        {
            view.ShowChallengeUnlocked(true);
            SetScreen(screen);
            var parts = VisibleParts();
            Assert.IsTrue(parts.ContainsKey("Frame/ChallengeUnlocked"));
            Assert.IsFalse(view.RunTimesVisible);
            string context = $"{screen.x}x{screen.y}";
            AssertApartOnScreenAboveTheNarratorBox(parts, context);
            AssertAllTextFits(context);
        }

        // Normal summary as before (OverlayScreen's places); the challenge result moves the note and menu down.
        [Test]
        public void NoteAndMenu_StayPut_InANormalRun_MoveBelowTheGrid_InAChallenge()
        {
            Assert.AreEqual(280f, InFrame(Note.rectTransform).y, 0.01f);
            Assert.AreEqual(340f, InFrame(Menu).y, 0.01f);
            ShowChallenge(true);
            Assert.AreEqual(EndingView.ChallengeNoteTop, InFrame(Note.rectTransform).y, 0.01f);
            Assert.AreEqual(EndingView.ChallengeMenuTop, InFrame(Menu).y, 0.01f);
            Assert.AreEqual(InFrame(Note.rectTransform).center.x, UIFactory.ReferenceWidth * 0.5f, 0.01f, "still centred");
            Assert.AreEqual(InFrame(Menu).center.x, UIFactory.ReferenceWidth * 0.5f, 0.01f, "still centred");
        }

        // Hierarchy: total time first and largest, then BEST, the room times, the note, the menu.
        [Test]
        public void ChallengeResult_ReadsTopToBottom_TotalTimeFirstAndLargest()
        {
            ShowChallenge(true);
            var order = new[]
            {
                InFrame(view.RunTimeLabel.rectTransform), InFrame(view.BestLabel.rectTransform),
                InFrame(view.SplitLabel(0).rectTransform), InFrame(view.SplitLabel(8).rectTransform),
                InFrame(Note.rectTransform), InFrame(Menu),
            };
            for (int i = 1; i < order.Length; i++) Assert.LessOrEqual(order[i - 1].yMax, order[i].yMin + 0.01f, "part " + i);
            foreach (var t in view.Summary.GetComponentsInChildren<Text>(false))
                if (t != view.RunTimeLabel) Assert.Less(t.fontSize, view.RunTimeLabel.fontSize, t.name);
            Assert.AreEqual(LongTime, view.RunTimeText);
        }

        [Test]
        public void Best_AndNewRecord_CentredTogether_RecordInverted([Values(false, true)] bool newRecord)
        {
            ShowChallenge(newRecord);
            var best = InFrame(view.BestLabel.rectTransform);
            float right = newRecord ? InFrame(view.NewRecordBox.rectTransform).xMax : best.xMax;
            Assert.AreEqual(UIFactory.ReferenceWidth * 0.5f, (best.xMin + right) * 0.5f, 0.51f);
            Assert.AreEqual(newRecord, view.NewRecordVisible);
            Assert.AreEqual(LongBest, view.BestText, "BEST alone; NEW RECORD is its own box");
            if (!newRecord) return;
            Assert.AreEqual(best.y, InFrame(view.NewRecordBox.rectTransform).y, 0.01f, "on BEST's row");
            Assert.AreEqual(UIFactory.TextColor, view.NewRecordBox.color, "white box");
            var label = view.NewRecordBox.GetComponentInChildren<Text>();
            Assert.AreEqual(ChallengeSummary.NewRecordText, label.text);
            Assert.AreEqual(Echoes.Style.BackgroundCycler.Current, label.color, "text in the background color");
        }

        [Test]
        public void SplitGrid_OneRowPerChapter_IdLeftTimeRight()
        {
            ShowChallenge(false);
            var cells = EndingView.SplitCells(PlayOrder);
            CollectionAssert.AreEqual(new[]
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2),
            }, cells);
            Assert.AreEqual(EndingView.MaxSplits, view.SplitsShown);
            for (int i = 0; i < PlayOrder.Length; i++)
            {
                Assert.AreEqual(PlayOrder[i], view.SplitRoomLabel(i).text);
                Assert.AreEqual(TextAnchor.MiddleLeft, view.SplitRoomLabel(i).alignment);
                Assert.AreEqual(TextAnchor.MiddleRight, view.SplitLabel(i).alignment, "times right-aligned");
            }
            // Same column, same right edge: the times line up under each other.
            Assert.AreEqual(InFrame(view.SplitLabel(0).rectTransform).xMax, InFrame(view.SplitLabel(4).rectTransform).xMax, 0.01f);
            Assert.AreEqual(InFrame(view.SplitLabel(0).rectTransform).xMax, InFrame(view.SplitLabel(6).rectTransform).xMax, 0.01f);
        }

        [Test]
        public void SplitGrid_TooManyChapters_FourPerRow_OneRoom_FirstCell()
        {
            var ids = new[] { "1-1", "2-1", "3-1", "4-1", "5-1" };
            CollectionAssert.AreEqual(new[]
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(0, 1),
            }, EndingView.SplitCells(ids));
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 0) }, EndingView.SplitCells(new[] { "3-4" }));
            ShowChallenge(false, new[] { "3-4" });
            Assert.AreEqual(1, view.SplitsShown);
        }
    }
}
