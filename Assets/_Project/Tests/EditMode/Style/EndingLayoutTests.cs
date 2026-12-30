using System.Collections.Generic;
using Echoes.Core;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.Tests.Style
{
    // The end summary's layout with a challenge result (decision 2026-12-30, Q44): TIME, BEST / NEW RECORD, the
    // nine room times, the lie / exits note and the PLAY AGAIN / TITLE menu never overlap, stay inside the 1280x720
    // frame and above the narrator box (the new-record line), and the longest plausible texts fit their boxes.
    // Everything sits in the reference frame, which the canvas scaler fits to any screen (Expand), so the frame
    // check holds at every screen size; CHALLENGE UNLOCKED (normal runs) is checked the same way.
    public class EndingLayoutTests
    {
        const string LongTime = "TIME 59:59.99";
        const string LongBest = "BEST 59:59.99   " + ChallengeSummary.NewRecordText;
        const string LongSplit = "3-4  59:59.99";
        const string LongNote = "You caught 12 of 12 lies.   EXITS FOUND 16/16";

        GameObject root;
        EndingView view;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("EndingLayoutTests");
            view = EndingView.Create(root.transform);
            view.Summary.Add(GameManager.PlayAgainLabel, null);
            view.Summary.Add(GameManager.TitleLabel, null);
            var run = new ChallengeSummary { TimeLine = LongTime, BestLine = "BEST 59:59.99", NewRecord = true };
            for (int i = 0; i < EndingView.MaxSplits; i++) run.Splits.Add(LongSplit);
            view.ShowRunTimes(run);
            view.ShowChallengeUnlocked(true);
            view.Summary.SetNote(LongNote);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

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

        Dictionary<string, Rect> ChallengeParts()
        {
            var parts = new Dictionary<string, Rect>
            {
                { "TIME", InFrame(view.RunTimeLabel.rectTransform) },
                { "BEST", InFrame(view.BestLabel.rectTransform) },
                { "note", InFrame(Note.rectTransform) },
                { "menu", InFrame((RectTransform)view.Summary.Menu.transform) },
            };
            for (int i = 0; i < EndingView.MaxSplits; i++) parts.Add("split " + i, InFrame(view.SplitLabel(i).rectTransform));
            return parts;
        }

        static void AssertApart(Dictionary<string, Rect> parts)
        {
            var names = new List<string>(parts.Keys);
            for (int i = 0; i < names.Count; i++)
            for (int j = i + 1; j < names.Count; j++)
                Assert.IsFalse(Overlap(parts[names[i]], parts[names[j]]),
                    $"{names[i]} {parts[names[i]]} overlaps {names[j]} {parts[names[j]]}");
        }

        // Touching edges are fine (float noise of the frame transforms allowed).
        static bool Overlap(Rect a, Rect b) =>
            a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;

        static void AssertOnScreenAboveTheNarratorBox(Dictionary<string, Rect> parts)
        {
            foreach (var p in parts)
            {
                Assert.GreaterOrEqual(p.Value.xMin, -0.01f, p.Key);
                Assert.GreaterOrEqual(p.Value.yMin, -0.01f, p.Key);
                Assert.LessOrEqual(p.Value.xMax, UIFactory.ReferenceWidth, p.Key);
                Assert.LessOrEqual(p.Value.yMax, NarratorBox.BoxPosition.y, p.Key + " stays above the narrator box");
            }
        }

        [Test]
        public void ChallengeResult_PartsDoNotOverlap_AndStayOnScreen()
        {
            var parts = ChallengeParts();
            Assert.Greater(parts["menu"].height, 2f * MenuView.ItemHeight, "both entries counted in the menu's box");
            AssertApart(parts);
            AssertOnScreenAboveTheNarratorBox(parts);
        }

        [Test]
        public void ChallengeUnlocked_SitsBetweenTheTopAndTheNote()
        {
            var parts = new Dictionary<string, Rect>
            {
                { "CHALLENGE UNLOCKED", InFrame(view.UnlockedLabel.rectTransform) },
                { "note", InFrame(Note.rectTransform) },
                { "menu", InFrame((RectTransform)view.Summary.Menu.transform) },
            };
            AssertApart(parts);
            AssertOnScreenAboveTheNarratorBox(parts);
        }

        [Test]
        public void SplitGrid_IsThreeByThree_InPlayOrder()
        {
            var first = EndingView.SplitRect(0);
            Assert.AreEqual(first.y, EndingView.SplitRect(2).y, "1-1, 1-2, 1-3 on the first row");
            Assert.Greater(EndingView.SplitRect(1).x, first.x);
            Assert.AreEqual(first.x, EndingView.SplitRect(3).x, "1-4 starts the second row");
            Assert.Greater(EndingView.SplitRect(3).y, first.y);
            Assert.AreEqual(EndingView.MaxSplits, view.SplitsShown);
        }

        [Test]
        public void LongestTexts_FitTheirBoxes()
        {
            AssertFits(view.RunTimeLabel, LongTime);
            AssertFits(view.BestLabel, LongBest);
            for (int i = 0; i < EndingView.MaxSplits; i++) AssertFits(view.SplitLabel(i), LongSplit);
            AssertFits(view.UnlockedLabel, EndingView.ChallengeUnlockedText);
            AssertFits(Note, LongNote);
            Assert.AreEqual(LongBest, view.BestText, "NEW RECORD next to the best time");
        }

        static void AssertFits(Text text, string value)
        {
            Assert.AreEqual(value, text.text, text.name);
            var size = text.rectTransform.rect.size;
            Assert.LessOrEqual(text.preferredWidth, size.x, $"'{value}' fits the width of {text.name}");
            Assert.LessOrEqual(text.preferredHeight, size.y + 2f, $"'{value}' fits the height of {text.name}");
        }
    }
}
