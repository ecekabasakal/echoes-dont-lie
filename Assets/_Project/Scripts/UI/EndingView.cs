using System;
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
    //   Summary:   "You caught X of Y lies.   EXITS FOUND x/y" (GameManager.EndSummary) and BACK TO TITLE.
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

        public OverlayScreen Credits { get; private set; }
        public OverlayScreen Summary { get; private set; }

        public bool CountdownVisible => countdown.gameObject.activeSelf;
        public string CountdownText => countdown.text;
        public Text CountdownLabel => countdown; // juice: the last-5-s pop switches its font size
        public bool EndingTextVisible => endingBand.gameObject.activeSelf;
        public string EndingText => endingText.text;

        public static EndingView Create(Transform parent, string backToTitleLabel, Action backToTitle)
        {
            var canvas = UIFactory.CreateCanvas("Ending", 25, parent);
            var view = canvas.gameObject.AddComponent<EndingView>();
            view.Build(UIFactory.CreateFrame(canvas.transform), parent, backToTitleLabel, backToTitle);
            return view;
        }

        void Build(Transform root, Transform parent, string backToTitleLabel, Action backToTitle)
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
            Summary = OverlayScreen.Create(parent, "Summary", "", Color.clear, 30);
            Summary.Add(backToTitleLabel, backToTitle);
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
