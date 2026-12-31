using System;
using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Style;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // In-game HUD, laid out like docs/concept/concept-gameplay-2-1.html (1280x720 reference):
    //   top left:  "<seconds left>" (heading font, 46 px) then "SECONDS / LOOP 04" (26 px), from left 32 top 20
    //              (challenge mode: the run time follows it, UI/RunTimerView)
    //   top right: "MEMORIES 2/4" (26 px) then one 26x26 slot per allowed echo (2 px white border, 8 px apart,
    //              right 32 top 16): a slot holding an echo shows that echo's age pattern (EchoLook, oldest
    //              first), the rest are empty. Hidden when the room allows no echoes. Never shows forgery.
    //   under it:  hold-C fill bar (only while C is held and a progress source exists)
    //   in the room: the room's hint lines (level header 'hint:'), word-wrapped and placed in open air by HintLayout
    //   bottom:    the always-visible controls line, under the narrator box (UI/NarratorBox)
    // Texts are rebuilt only when a shown value changes (no per-frame allocations).
    public sealed class HudView : MonoBehaviour
    {
        public const string ControlsLine = "R END LOOP · HOLD C CLEAR ECHOES · HOLD F FAST · ESC PAUSE";
        public const int ControlsFontSize = 25;
        public const float ControlsBottom = 4f;
        public const float ControlsHeight = 22f;
        public const float SlotSize = 26f;
        public const float SlotBorder = 2f;
        public const float SlotGap = 8f;
        public const float SlotsRight = 32f;
        public const float SlotsTop = 16f;
        public const float LabelToSlotsGap = 14f;
        public const int MaxSlots = 8;

        LoopManager loop;
        Text seconds;
        Text loopLabel;
        Text echoes;
        Text hint;
        RectTransform frame;
        HintLayout.Placement hintPlacement;
        bool hintSuppressed;
        Text controls;
        RectTransform clearBar;
        Image clearFill;
        readonly Image[] slotFills = new Image[MaxSlots];
        readonly GameObject[] slots = new GameObject[MaxSlots];
        readonly int[] shownSlotModes = new int[MaxSlots];
        RectTransform slotRoot;

        int shownSeconds = -1;
        int shownLoop = -1;
        int shownUsed = -1;
        int shownMax = -1;

        // 0..1 while the clear-echoes button is held. Null = no source yet: the bar stays hidden.
        public Func<float> ClearHoldProgress { get; set; }

        public string SecondsText => seconds.text;
        public string LoopText => loopLabel.text;
        public string EchoesText => echoes.text;
        public bool EchoesVisible => echoes.gameObject.activeSelf;
        public string HintText => hint.text;
        public bool HintVisible => hint.gameObject.activeSelf;
        public bool ClearBarVisible => clearBar.gameObject.activeSelf;
        public RectTransform ControlsRect => controls.rectTransform;
        public RectTransform HintRect => hint.rectTransform;
        public Text HintLabel => hint;
        public HintLayout.Placement HintPlacement => hintPlacement;

        // While paused the hint is hidden (the pause screen's heading would draw over it).
        public bool HintSuppressed
        {
            get => hintSuppressed;
            set
            {
                hintSuppressed = value;
                hint.gameObject.SetActive(hintPlacement.Found && !value);
            }
        }
        // The 1280x720 reference frame everything is laid out in (UIFactory.CreateFrame).
        public RectTransform Frame => frame;
        // Every HUD element that is ever shown (for overlap tests): timer, loop label, memories label and slots,
        // clear-hold bar and the controls line.
        public RectTransform[] FixedRects => new[] { seconds.rectTransform, loopLabel.rectTransform, echoes.rectTransform, slotRoot, clearBar, controls.rectTransform };
        public int VisibleSlotCount { get { int n = 0; foreach (var s in slots) if (s != null && s.activeSelf) n++; return n; } }

        // Pattern shown in slot i: -1 = empty, otherwise (int)DitherMode.
        public int SlotMode(int i) => i >= 0 && i < MaxSlots && slots[i] != null && slots[i].activeSelf ? shownSlotModes[i] : -1;

        public static HudView Create(Transform parent, LoopManager loopManager)
        {
            var canvas = UIFactory.CreateCanvas("HUD", 10, parent);
            var hud = canvas.gameObject.AddComponent<HudView>();
            hud.loop = loopManager;
            hud.frame = UIFactory.CreateFrame(canvas.transform);
            hud.Build(hud.frame);
            return hud;
        }

        void Build(Transform root)
        {
            // Baseline-aligned like the concept's flex row: both boxes end at top 20 + 46.
            seconds = UIFactory.CreateText("Seconds", root, "", 48, TextAnchor.LowerLeft, UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(seconds.rectTransform, 32f, 14f, 80f, 52f);
            loopLabel = UIFactory.CreateText("Loop", root, "", 25, TextAnchor.LowerLeft);
            UIFactory.PlaceTopLeft(loopLabel.rectTransform, 112f, 34f, 188f, 32f); // "SECONDS / LOOP 999" fits; the run timer follows

            slotRoot = UIFactory.CreateRect("MemorySlots", root);
            UIFactory.Place(slotRoot, new Vector2(1f, 1f), new Vector2(-SlotsRight, -SlotsTop), new Vector2(0f, SlotSize));
            echoes = UIFactory.CreateText("Memories", root, "", 25, TextAnchor.MiddleRight);
            UIFactory.Place(echoes.rectTransform, new Vector2(1f, 1f), new Vector2(-SlotsRight, -SlotsTop), new Vector2(300f, SlotSize));

            clearBar = UIFactory.CreateRect("ClearHoldBar", root);
            UIFactory.Place(clearBar, new Vector2(1f, 1f), new Vector2(-32f, -60f), new Vector2(160f, 10f));
            var frame = clearBar.gameObject.AddComponent<Image>();
            frame.color = new Color(1f, 1f, 1f, 0.25f);
            frame.raycastTarget = false;
            var fillRt = UIFactory.CreateRect("Fill", clearBar);
            UIFactory.Stretch(fillRt);
            clearFill = fillRt.gameObject.AddComponent<Image>();
            clearFill.color = UIFactory.TextColor;
            clearFill.raycastTarget = false;
            fillRt.anchorMax = new Vector2(0f, 1f);
            clearBar.gameObject.SetActive(false);

            hint = UIFactory.CreateText("Hint", root, "", HintLayout.FontSize, TextAnchor.UpperCenter);
            UIFactory.Place(hint.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero);
            hint.gameObject.SetActive(false);

            // Below the narrator box (NarratorBox: bottom edge 28 px above the screen bottom), so they never overlap.
            controls = UIFactory.CreateText("Controls", root, ControlsLine, ControlsFontSize, TextAnchor.LowerCenter);
            controls.color = UIFactory.TextDimColor;
            UIFactory.Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, ControlsBottom), new Vector2(1200f, ControlsHeight));
        }

        public void SetRoom(LevelDefinition def)
        {
            shownSeconds = shownLoop = shownUsed = shownMax = -1;
            SetHint(def);
            Refresh();
        }

        // The room's hint, wrapped and placed in open air (HintLayout); hidden when the room has none.
        public void SetHint(LevelDefinition def)
        {
            var lines = def != null ? def.Hints : null;
            hintPlacement = HintLayout.Place(def, lines, MeasureHint);
            bool show = hintPlacement.Found;
            if (!show && lines != null && lines.Count > 0)
                Debug.LogWarning($"[Echoes] Room {def.Id}: no open space for the hint (needs {HintLayout.Margin} px clear of tiles and objects); it is not shown.");
            hint.text = show ? hintPlacement.Text : "";
            hint.rectTransform.anchoredPosition = hintPlacement.Rect.position;
            hint.rectTransform.sizeDelta = hintPlacement.Rect.size;
            hint.gameObject.SetActive(show && !hintSuppressed);
        }

        Vector2 MeasureHint(string text)
        {
            hint.text = text;
            return new Vector2(hint.preferredWidth, hint.preferredHeight);
        }

        void Update() => Refresh();

        public void Refresh()
        {
            if (loop == null) return;

            int secs = WholeSecondsLeft(loop.TimeLeft);
            if (secs != shownSeconds)
            {
                shownSeconds = secs;
                seconds.text = secs.ToString("00");
            }

            int loopNumber = Mathf.Max(1, loop.LoopNumber);
            if (loopNumber != shownLoop)
            {
                shownLoop = loopNumber;
                loopLabel.text = "SECONDS / LOOP " + loopNumber.ToString("00");
            }

            int used = loop.EchoesUsed, max = loop.MaxEchoes;
            if (used != shownUsed || max != shownMax)
            {
                shownUsed = used;
                shownMax = max;
                echoes.gameObject.SetActive(max > 0);
                echoes.text = EchoesLabel(used, max);
                LayoutSlots(max);
            }
            RefreshSlots();

            float progress = ClearHoldProgress != null ? Mathf.Clamp01(ClearHoldProgress()) : 0f;
            bool showBar = progress > 0f;
            if (clearBar.gameObject.activeSelf != showBar) clearBar.gameObject.SetActive(showBar);
            if (showBar) clearFill.rectTransform.anchorMax = new Vector2(progress, 1f);
        }

        // One slot per allowed echo (up to MaxSlots), right-aligned; the MEMORIES label sits left of them.
        void LayoutSlots(int max)
        {
            int n = Mathf.Clamp(max, 0, MaxSlots);
            for (int i = 0; i < n; i++) if (slots[i] == null) CreateSlot(i);
            float width = SlotsWidth(n);
            for (int i = 0; i < MaxSlots; i++)
            {
                if (slots[i] == null) continue;
                bool on = i < n;
                if (slots[i].activeSelf != on) slots[i].SetActive(on);
                if (on) ((RectTransform)slots[i].transform).anchoredPosition = new Vector2(-width + i * (SlotSize + SlotGap), 0f);
            }
            float right = SlotsRight + (n > 0 ? width + LabelToSlotsGap : 0f);
            echoes.rectTransform.anchoredPosition = new Vector2(-right, -SlotsTop);
        }

        public static float SlotsWidth(int count) => count <= 0 ? 0f : count * SlotSize + (count - 1) * SlotGap;

        void CreateSlot(int i)
        {
            var rt = UIFactory.CreateRect("Slot " + i, slotRoot);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(SlotSize, SlotSize);
            Edge(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, SlotBorder));
            Edge(rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, SlotBorder));
            Edge(rt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(SlotBorder, 0f));
            Edge(rt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(SlotBorder, 0f));

            var fillRt = UIFactory.CreateRect("Fill", rt);
            UIFactory.Stretch(fillRt);
            fillRt.offsetMin = new Vector2(SlotBorder, SlotBorder);
            fillRt.offsetMax = new Vector2(-SlotBorder, -SlotBorder);
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.type = Image.Type.Tiled;
            fill.enabled = false;
            slotFills[i] = fill;
            shownSlotModes[i] = -1;
            slots[i] = rt.gameObject;
        }

        static void Edge(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var rt = UIFactory.CreateRect("Border", parent);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            var image = rt.gameObject.AddComponent<Image>();
            image.color = UIFactory.TextColor;
            image.raycastTarget = false;
        }

        // Slot i shows the age pattern of active echo i (oldest first), or nothing. Changes only when an age does.
        void RefreshSlots()
        {
            var spawner = loop != null ? loop.EchoSpawner : null;
            int active = spawner != null ? spawner.ActiveCount : 0;
            for (int i = 0; i < MaxSlots; i++)
            {
                if (slots[i] == null || !slots[i].activeSelf) continue;
                var echo = i < active ? spawner.GetActive(i) : null;
                int mode = echo != null ? (int)EchoLook.ModeForAge(echo.AgeInLoops) : -1;
                if (mode == shownSlotModes[i]) continue;
                shownSlotModes[i] = mode;
                slotFills[i].enabled = mode >= 0;
                if (mode >= 0) slotFills[i].sprite = StyleSprites.UiPattern((DitherMode)mode);
            }
        }

        // Whole seconds, counted up: 15 at the start of a 15 s loop, 1 during its last second.
        public static int WholeSecondsLeft(float secondsLeft) => Mathf.Max(0, Mathf.CeilToInt(secondsLeft - 1e-4f));

        public static string EchoesLabel(int used, int max) => "MEMORIES " + used + "/" + max;
    }
}
