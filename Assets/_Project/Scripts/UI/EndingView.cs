using System.Collections.Generic;
using Echoes.Core;
using Echoes.Style;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // The final room's countdown and the ending screens (spec 5.1), white on the final room's fixed background (Style E).
    //   Countdown: heading font 56 px, centered under the narrator's final-instruction line (concept-final.html,
    //              the "15" under "THIS TIME, DO NOTHING. JUST WAIT.").
    //   Ending text: "You stayed. Someone else will use you." / "You chose." centered on a 45% black band
    //              (spec 7.1: text on a dark overlay stays readable over the echoes). Layout is a placeholder:
    //              no concept screen exists for it.
    //   Credits:   one screen (OverlayScreen, no menu). CONTENT PENDING Ece's credits decision: title and
    //              "A game by ..." only; the font line ("Fonts: Silkscreen, VT323 (SIL Open Font License)")
    //              is added once the fonts are in.
    //   Summary:   "You caught X of Y lies.   EXITS FOUND x/y" (GameManager.EndSummary) and the menu
    //              GameManager.AddEndChoices fills in (PLAY AGAIN / TITLE). Above them (GameManager.ShowRunResult):
    //              "CHALLENGE UNLOCKED" the first time a normal run finishes (note and menu where OverlayScreen
    //              puts them), or a challenge run's result (Q44), top to bottom in the 1280x720 frame:
    //                 40  "TOTAL TIME"                      Silkscreen 16, centred
    //                 68  12:34.56                          Silkscreen 64, centred (the hero)
    //                160  BEST 12:34.56 [NEW RECORD]        Silkscreen 24; NEW RECORD inverted (white box, text in
    //                                                       the background color), the pair centred
    //                216  ROOM TIMES, 1 px rule at 244      Silkscreen 16, left on the grid (x 248-1032)
    //                252  the room times, 3 rows x 40 px    VT323 32: id left, time right-aligned (cells 160
    //                                                       wide, 48 apart); one row per chapter (up to 4
    //                                                       rooms), else 4 per row
    //                384  1 px rule; 400 the note, 464 the menu (OverlayScreen.PlaceNoteAndMenu)
    //              all above the narrator box (630, the new-record line). EndingLayoutTests keeps every part apart,
    //              on screen and its text unclipped. No concept screen; Style E fonts, fills and rules only.
    public sealed class EndingView : MonoBehaviour
    {
        public const int CountdownFontSize = 56;
        public const float CountdownTop = NarratorBox.FinalLineTop + NarratorBox.FinalLineHeight + 14f;
        public const int EndingTextFontSize = 40;
        public static readonly Vector2 EndingBandSize = new Vector2(1280f, 120f);
        public static readonly Color EndingBandColor = new Color(0f, 0f, 0f, 0.45f);

        // PENDING Ece's credits decision (see the class comment).
        public const string CreditsTitle = "ECHOES DON'T LIE";
        public const string CreditsLine = "A game by Ece Kabasakal";
        public const string FontsCreditLine = "Fonts: Silkscreen, VT323 (SIL OFL 1.1)"; // decision Q29.8

        Text countdown;
        RectTransform endingBand;
        Text endingText;
        int shownSeconds = -1;

        // Challenge result layout (frame pixels, top-left based like the concept CSS; see the class comment).
        public const string TotalCaptionText = "TOTAL TIME", SplitsHeaderText = "ROOM TIMES";
        public const float CaptionTop = 40f, CaptionHeight = 24f;
        public const int CaptionFontSize = 16;
        public const float RunTimeTop = 68f, RunTimeHeight = 84f;
        public const int RunTimeFontSize = 64;
        public const float BestTop = 160f, BestHeight = 36f, RecordWidth = 200f, RecordGap = 16f;
        public const int BestFontSize = 24;
        public const float GridLeft = 248f, GridRight = 1032f;
        public const float SplitsHeaderTop = 216f, SplitsRuleTop = 244f;
        public const float SplitsTop = 252f, SplitRowHeight = 40f, SplitColumnWidth = 208f;
        public const float SplitIdWidth = 48f, SplitTimeWidth = 112f;
        public const int SplitColumns = 4, SplitRows = 3, MaxSplits = 9, SplitFontSize = 32;
        public const float NoteRuleTop = SplitsTop + SplitRows * SplitRowHeight + 12f;
        public const float ChallengeNoteTop = NoteRuleTop + 16f, ChallengeMenuTop = ChallengeNoteTop + 64f;
        public const float UnlockedTop = 216f, UnlockedHeight = 48f;
        public const int UnlockedFontSize = 32;
        public const string ChallengeUnlockedText = "CHALLENGE UNLOCKED";
        const float CenteredWidth = 1000f;

        Text unlockedText;
        GameObject runResult;
        Text runTimeText;
        Text bestText;
        Image recordBox;
        Text recordText;
        readonly RectTransform[] splitCells = new RectTransform[MaxSplits];
        readonly Text[] splitIds = new Text[MaxSplits];
        readonly Text[] splitTexts = new Text[MaxSplits];

        public OverlayScreen Credits { get; private set; }
        public OverlayScreen Summary { get; private set; }

        public bool CountdownVisible => countdown.gameObject.activeSelf;
        public string CountdownText => countdown.text;
        public Text CountdownLabel => countdown; // juice: the last-5-s pop switches its font size
        public bool EndingTextVisible => endingBand.gameObject.activeSelf;
        public string EndingText => endingText.text;

        public static EndingView Create(Transform parent)
        {
            var canvas = UIFactory.CreateCanvas("Ending", 25, parent);
            var view = canvas.gameObject.AddComponent<EndingView>();
            view.Build(UIFactory.CreateFrame(canvas.transform), parent);
            return view;
        }

        void Build(Transform root, Transform parent)
        {
            countdown = UIFactory.CreateText("Countdown", root, "", CountdownFontSize, TextAnchor.UpperCenter, UIFactory.HeadingFont);
            UIFactory.Place(countdown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -CountdownTop), new Vector2(300f, 80f)); // room for the 64 px pop
            countdown.gameObject.SetActive(false);

            endingBand = UIFactory.CreateRect("EndingText", root);
            UIFactory.Place(endingBand, new Vector2(0.5f, 0.5f), Vector2.zero, EndingBandSize);
            var band = endingBand.gameObject.AddComponent<Image>();
            band.color = EndingBandColor;
            band.raycastTarget = false;
            endingText = UIFactory.CreateText("Text", endingBand, "", EndingTextFontSize, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.Stretch(endingText.rectTransform);
            endingBand.gameObject.SetActive(false);

            // Clear: the final room's fixed camera background shows through (the room and player are gone by then).
            Credits = OverlayScreen.Create(parent, "Credits", CreditsTitle, Color.clear, 30);
            Credits.SetNote(CreditsLine + "\n" + FontsCreditLine); // VT323 25: two 25 px rows, centered on the note box
            Summary = OverlayScreen.Create(parent, "Summary", "", Color.clear, 30); // menu: GameManager.AddEndChoices
            BuildRunResult(UIFactory.CreateFrame(Summary.transform));
        }

        // On the summary's canvas, so it shows and hides with it. All hidden until ShowRunResult's calls.
        void BuildRunResult(Transform frame)
        {
            float centeredLeft = (UIFactory.ReferenceWidth - CenteredWidth) * 0.5f;
            unlockedText = UIFactory.CreateText("ChallengeUnlocked", frame, ChallengeUnlockedText, UnlockedFontSize,
                TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(unlockedText.rectTransform, centeredLeft, UnlockedTop, CenteredWidth, UnlockedHeight);
            unlockedText.gameObject.SetActive(false);

            var run = UIFactory.CreateRect("RunResult", frame);
            UIFactory.Stretch(run);
            runResult = run.gameObject;
            float gridWidth = GridRight - GridLeft;

            var caption = UIFactory.CreateText("TotalCaption", run, TotalCaptionText, CaptionFontSize, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(caption.rectTransform, GridLeft, CaptionTop, gridWidth, CaptionHeight);
            runTimeText = UIFactory.CreateText("RunTime", run, "", RunTimeFontSize, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(runTimeText.rectTransform, GridLeft, RunTimeTop, gridWidth, RunTimeHeight);
            bestText = UIFactory.CreateText("Best", run, "", BestFontSize, TextAnchor.MiddleLeft, UIFactory.HeadingFont);
            recordBox = UIFactory.CreateBox("NewRecord", run, UIFactory.TextColor, 0f, BestTop, RecordWidth, BestHeight);
            recordText = UIFactory.CreateText("Text", recordBox.transform, ChallengeSummary.NewRecordText, BestFontSize,
                TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.Stretch(recordText.rectTransform);

            var header = UIFactory.CreateText("SplitsHeader", run, SplitsHeaderText, CaptionFontSize, TextAnchor.MiddleLeft, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(header.rectTransform, GridLeft, SplitsHeaderTop, gridWidth, CaptionHeight);
            UIFactory.CreateBox("SplitsRule", run, UIFactory.TextColor, GridLeft, SplitsRuleTop, gridWidth, 1f);
            UIFactory.CreateBox("NoteRule", run, UIFactory.TextColor, GridLeft, NoteRuleTop, gridWidth, 1f);

            for (int i = 0; i < MaxSplits; i++)
            {
                var cell = UIFactory.CreateRect("Split " + i, run);
                splitIds[i] = UIFactory.CreateText("Room", cell, "", SplitFontSize, TextAnchor.MiddleLeft);
                UIFactory.PlaceTopLeft(splitIds[i].rectTransform, 0f, 0f, SplitIdWidth, SplitRowHeight);
                splitTexts[i] = UIFactory.CreateText("Time", cell, "", SplitFontSize, TextAnchor.MiddleRight);
                UIFactory.PlaceTopLeft(splitTexts[i].rectTransform, SplitIdWidth, 0f, SplitTimeWidth, SplitRowHeight);
                cell.gameObject.SetActive(false);
                splitCells[i] = cell;
            }
            runResult.SetActive(false);
        }

        // Each room time's (column, row) in the grid: a new row for each chapter (the id before '-'), at most
        // SplitColumns per row; if that needs more than SplitRows rows, simply SplitColumns per row in order.
        public static Vector2Int[] SplitCells(IReadOnlyList<string> roomIds)
        {
            var cells = new Vector2Int[roomIds.Count];
            int row = 0, column = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0 && (column == SplitColumns || Chapter(roomIds[i]) != Chapter(roomIds[i - 1]))) { row++; column = 0; }
                cells[i] = new Vector2Int(column++, row);
            }
            if (row >= SplitRows)
                for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2Int(i % SplitColumns, i / SplitColumns);
            return cells;
        }

        static string Chapter(string roomId)
        {
            int dash = roomId.IndexOf('-');
            return dash < 0 ? roomId : roomId.Substring(0, dash);
        }

        // A grid cell (left, top, width, height in frame pixels): the room id and its time, no gap after it.
        public static Rect SplitRect(Vector2Int cell) =>
            new Rect(GridLeft + cell.x * SplitColumnWidth, SplitsTop + cell.y * SplitRowHeight, SplitIdWidth + SplitTimeWidth, SplitRowHeight);

        public bool ChallengeUnlockedVisible => unlockedText.gameObject.activeSelf;
        public bool RunTimesVisible => runResult.activeSelf;
        public bool NewRecordVisible => recordBox.gameObject.activeSelf;
        public string RunTimeText => runTimeText.text;
        public string BestText => bestText.text;
        public Text RunTimeLabel => runTimeText;
        public Text BestLabel => bestText;
        public Text UnlockedLabel => unlockedText;
        public Text SplitLabel(int i) => splitTexts[i];   // the time
        public Text SplitRoomLabel(int i) => splitIds[i]; // the room id
        public Image NewRecordBox => recordBox;

        public int SplitsShown
        {
            get
            {
                int n = 0;
                foreach (var c in splitCells) if (c.gameObject.activeSelf) n++;
                return n;
            }
        }

        public void ShowChallengeUnlocked(bool show) => unlockedText.gameObject.SetActive(show);

        public void ShowRunTimes(ChallengeSummary run)
        {
            runResult.SetActive(true);
            runTimeText.text = run.TimeLine;

            // BEST and the NEW RECORD box, centred together.
            bestText.text = run.BestLine;
            recordBox.gameObject.SetActive(run.NewRecord);
            float bestWidth = Mathf.Ceil(bestText.preferredWidth);
            float left = (UIFactory.ReferenceWidth - bestWidth - (run.NewRecord ? RecordGap + RecordWidth : 0f)) * 0.5f;
            UIFactory.PlaceTopLeft(bestText.rectTransform, left, BestTop, bestWidth, BestHeight);
            UIFactory.PlaceTopLeft(recordBox.rectTransform, left + bestWidth + RecordGap, BestTop, RecordWidth, BestHeight);
            LateUpdate();

            if (run.Splits.Count > MaxSplits)
                Debug.LogWarning($"[Echoes] EndingView: {run.Splits.Count} room times, room for {MaxSplits}; the rest are not shown.");
            var ids = new List<string>();
            for (int i = 0; i < run.Splits.Count && i < MaxSplits; i++) ids.Add(run.Splits[i].RoomId);
            var cells = SplitCells(ids);
            for (int i = 0; i < MaxSplits; i++)
            {
                bool show = i < ids.Count;
                splitCells[i].gameObject.SetActive(show);
                splitIds[i].text = show ? run.Splits[i].RoomId : "";
                splitTexts[i].text = show ? run.Splits[i].Time : "";
                if (!show) continue;
                var r = SplitRect(cells[i]);
                UIFactory.PlaceTopLeft(splitCells[i], r.x, r.y, r.width, r.height);
            }
            Summary.PlaceNoteAndMenu(ChallengeNoteTop, ChallengeMenuTop);
        }

        // NEW RECORD's ink follows the visible background color, like a selected menu entry (MenuEntry).
        void LateUpdate()
        {
            if (recordBox != null && recordBox.gameObject.activeSelf) recordText.color = BackgroundCycler.Current;
        }

        public void ShowCountdown(int wholeSeconds)
        {
            if (!countdown.gameObject.activeSelf) countdown.gameObject.SetActive(true);
            if (wholeSeconds == shownSeconds) return;
            shownSeconds = wholeSeconds;
            countdown.text = wholeSeconds.ToString();
        }

        public void HideCountdown() => countdown.gameObject.SetActive(false);

        public void ShowEndingText(string text)
        {
            endingText.text = text ?? "";
            endingBand.gameObject.SetActive(true);
        }

        public void HideEndingText() => endingBand.gameObject.SetActive(false);

        public void ShowCredits()
        {
            HideCountdown();
            HideEndingText();
            Summary.Hide();
            Credits.Show();
        }

        // note: the end summary line (GameManager.EndSummary), or null for none.
        public void ShowSummary(string note)
        {
            HideCountdown();
            HideEndingText();
            Credits.Hide();
            Summary.SetNote(note);
            Summary.Show();
        }

        void OnDestroy()
        {
            if (Credits != null) Destroy(Credits.gameObject);
            if (Summary != null) Destroy(Summary.gameObject);
        }
    }
}
