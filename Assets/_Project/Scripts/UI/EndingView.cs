using Echoes.Core;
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
    //              "CHALLENGE UNLOCKED" the first time a normal run finishes, or a challenge run's result
    //              (Q44): TIME (heading font), BEST with NEW RECORD, and the time per room in a 3 x 3 grid, all
    //              between the top of the screen and the summary note (layout constants below, frame pixels from
    //              the top; EndingLayoutTests keeps them apart and on screen). Placeholder layout, no concept.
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

        // Challenge result layout (frame pixels, top-left based like the concept CSS).
        public const float RunTimeTop = 64f, RunTimeHeight = 56f;
        public const int RunTimeFontSize = 40;
        public const float BestTop = 124f, BestHeight = 30f;
        public const float SplitsTop = 172f, SplitRowHeight = 30f, SplitColumnWidth = 300f;
        public const int SplitColumns = 3, MaxSplits = 9, RunFontSize = 25;
        public const float UnlockedTop = 216f, UnlockedHeight = 48f;
        public const int UnlockedFontSize = 32;
        public const string ChallengeUnlockedText = "CHALLENGE UNLOCKED";
        const float CenteredWidth = 1000f;

        Text unlockedText;
        Text runTimeText;
        Text bestText;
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

            runTimeText = UIFactory.CreateText("RunTime", frame, "", RunTimeFontSize, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(runTimeText.rectTransform, centeredLeft, RunTimeTop, CenteredWidth, RunTimeHeight);
            runTimeText.gameObject.SetActive(false);

            bestText = UIFactory.CreateText("Best", frame, "", RunFontSize, TextAnchor.MiddleCenter);
            UIFactory.PlaceTopLeft(bestText.rectTransform, centeredLeft, BestTop, CenteredWidth, BestHeight);
            bestText.gameObject.SetActive(false);

            for (int i = 0; i < MaxSplits; i++)
            {
                var t = UIFactory.CreateText("Split " + i, frame, "", RunFontSize, TextAnchor.MiddleCenter);
                var rect = SplitRect(i);
                UIFactory.PlaceTopLeft(t.rectTransform, rect.x, rect.y, rect.width, rect.height);
                t.gameObject.SetActive(false);
                splitTexts[i] = t;
            }
        }

        // Split i's cell (left, top, width, height in frame pixels): row by row, SplitColumns per row, centred.
        public static Rect SplitRect(int i)
        {
            float left = (UIFactory.ReferenceWidth - SplitColumns * SplitColumnWidth) * 0.5f;
            return new Rect(left + (i % SplitColumns) * SplitColumnWidth, SplitsTop + (i / SplitColumns) * SplitRowHeight,
                SplitColumnWidth, SplitRowHeight);
        }

        public bool ChallengeUnlockedVisible => unlockedText.gameObject.activeSelf;
        public bool RunTimesVisible => runTimeText.gameObject.activeSelf;
        public string RunTimeText => runTimeText.text;
        public string BestText => bestText.text;
        public Text RunTimeLabel => runTimeText;
        public Text BestLabel => bestText;
        public Text UnlockedLabel => unlockedText;
        public Text SplitLabel(int i) => splitTexts[i];

        public int SplitsShown
        {
            get
            {
                int n = 0;
                foreach (var t in splitTexts) if (t.gameObject.activeSelf) n++;
                return n;
            }
        }

        public void ShowChallengeUnlocked(bool show) => unlockedText.gameObject.SetActive(show);

        public void ShowRunTimes(ChallengeSummary run)
        {
            runTimeText.text = run.TimeLine;
            runTimeText.gameObject.SetActive(true);
            bestText.text = run.NewRecord ? run.BestLine + "   " + ChallengeSummary.NewRecordText : run.BestLine;
            bestText.gameObject.SetActive(true);
            if (run.Splits.Count > MaxSplits)
                Debug.LogWarning($"[Echoes] EndingView: {run.Splits.Count} room times, room for {MaxSplits}; the rest are not shown.");
            for (int i = 0; i < MaxSplits; i++)
            {
                bool show = i < run.Splits.Count;
                splitTexts[i].text = show ? run.Splits[i] : "";
                splitTexts[i].gameObject.SetActive(show);
            }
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
