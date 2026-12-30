using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // Challenge mode's run time (DECISIONS 2026-12-30) in the HUD band, styled like the loop timer next to it:
    //   "3:07.42" (Silkscreen 32, right-aligned so the hundredths never move) then "RUN TIME" (VT323 25),
    //   baseline-aligned with "11 SECONDS / LOOP 04", between that label and fast-forward's ">>" (1280x720 frame:
    //   time 320-496 x 13-61, label 504-592 x 34-66; the arrows start at 612).
    // Polls runSeconds every frame: null = hidden (normal mode). Also hidden whenever the HUD under the same host
    // is (the final room, the ending), so it never sits over a room the HUD band doesn't frame.
    public sealed class RunTimerView : MonoBehaviour
    {
        public const int SortingOrder = 10;            // the HUD's
        public const int TimeFontSize = 32;            // Silkscreen is crisp at multiples of 8
        public const int LabelFontSize = 25;           // like "SECONDS / LOOP 04"
        public const string LabelText = "RUN TIME";
        public static readonly Rect TimeRect = new Rect(320f, 13f, 176f, 48f);   // left, top, width, height
        public static readonly Rect LabelRect = new Rect(504f, 34f, 88f, 32f);
        public const long MaxCentiseconds = 99 * 6000 + 5999;  // 99:59.99; longer runs show that
        public const string WidestTime = "99:59.99";

        Func<float?> runSeconds;
        Canvas canvas;
        RectTransform frame;
        Text time;
        Text label;
        HudView hud;
        long shownCentis = -1;

        public bool Visible { get; private set; }
        public string TimeText => time.text;
        public RectTransform Frame => frame;
        public RectTransform TimeRectTransform => time.rectTransform;
        public RectTransform LabelRectTransform => label.rectTransform;
        public Text TimeLabel => time;
        public Text Label => label;

        public static RunTimerView Attach(GameObject host, Func<float?> runSeconds)
        {
            var view = host.AddComponent<RunTimerView>();
            view.runSeconds = runSeconds;
            view.Build(host.transform);
            return view;
        }

        void Build(Transform parent)
        {
            canvas = UIFactory.CreateCanvas("RunTimer", SortingOrder, parent);
            frame = UIFactory.CreateFrame(canvas.transform);
            // Bottom 5 px above the loop seconds' (66): the smaller font's shorter descent, so the digits share a baseline.
            time = UIFactory.CreateText("RunTime", frame, "", TimeFontSize, TextAnchor.LowerRight, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(time.rectTransform, TimeRect.x, TimeRect.y, TimeRect.width, TimeRect.height);
            label = UIFactory.CreateText("RunTimeLabel", frame, LabelText, LabelFontSize, TextAnchor.LowerLeft);
            UIFactory.PlaceTopLeft(label.rectTransform, LabelRect.x, LabelRect.y, LabelRect.width, LabelRect.height);
            canvas.gameObject.SetActive(false);
            Visible = false;
        }

        void Update() => Tick();

        // One frame (public for EditMode tests, where Update doesn't run).
        public void Tick()
        {
            if (hud == null) hud = GetComponentInChildren<HudView>(true);
            float? value = runSeconds != null ? runSeconds() : null;
            bool on = value.HasValue && (hud == null || hud.isActiveAndEnabled);
            if (on != Visible)
            {
                Visible = on;
                canvas.gameObject.SetActive(on);
            }
            if (!on) return;
            long centis = Centiseconds(value.Value);
            if (centis == shownCentis) return;
            shownCentis = centis;
            time.text = Format(centis);
        }

        // m:ss.cc, rounded down to the hundredth: 0:00.00, 0:59.99, 1:00.00, 10:00.00; capped at 99:59.99.
        public static string Format(float seconds) => Format(Centiseconds(seconds));

        static long Centiseconds(float seconds)
        {
            if (!(seconds > 0f)) return 0;                                  // negative or NaN
            if (seconds >= MaxCentiseconds / 100f) return MaxCentiseconds;  // also infinity
            return Echoes.Core.RunClock.Centiseconds(seconds); // the summary's and the saved best's conversion
        }

        static string Format(long centis)
        {
            long m = centis / 6000, s = centis / 100 % 60, c = centis % 100;
            return m + ":" + s.ToString("00") + "." + c.ToString("00");
        }

        void OnDestroy()
        {
            if (canvas != null && Application.isPlaying) Destroy(canvas.gameObject); // the component alone removed
        }
    }
}
