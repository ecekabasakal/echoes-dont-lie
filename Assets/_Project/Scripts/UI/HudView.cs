using System;
using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Loop;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // Temporary in-game HUD (until the style pass), laid out like the gameplay concept:
    //   top left:  "<seconds left>  SECONDS / LOOP 04"
    //   top right: "MEMORIES 2/4" (hidden when the room allows no echoes)
    //   under it:  hold-C fill bar (only while C is held and a progress source exists)
    //   top of the room: the room's hint lines (level header 'hint:')
    //   bottom:    the always-visible controls line, under the narrator box (UI/NarratorBox)
    // Texts are rebuilt only when a shown value changes (no per-frame allocations).
    public sealed class HudView : MonoBehaviour
    {
        public const string ControlsLine = "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE";
        public const float PixelsPerTile = 40f; // 1280x720 reference / 32x18-tile view
        public const int ControlsFontSize = 16;
        public const float ControlsBottom = 4f;
        public const float ControlsHeight = 22f;

        LoopManager loop;
        Text seconds;
        Text loopLabel;
        Text echoes;
        Text hint;
        Text controls;
        RectTransform clearBar;
        Image clearFill;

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

        public static HudView Create(Transform parent, LoopManager loopManager)
        {
            var canvas = UIFactory.CreateCanvas("HUD", 10, parent);
            var hud = canvas.gameObject.AddComponent<HudView>();
            hud.loop = loopManager;
            hud.Build(canvas.transform);
            return hud;
        }

        void Build(Transform root)
        {
            seconds = UIFactory.CreateText("Seconds", root, "", 46, TextAnchor.UpperLeft);
            UIFactory.Place(seconds.rectTransform, new Vector2(0f, 1f), new Vector2(32f, -14f), new Vector2(80f, 50f));
            loopLabel = UIFactory.CreateText("Loop", root, "", 26, TextAnchor.UpperLeft);
            UIFactory.Place(loopLabel.rectTransform, new Vector2(0f, 1f), new Vector2(110f, -30f), new Vector2(360f, 30f));

            echoes = UIFactory.CreateText("Memories", root, "", 26, TextAnchor.UpperRight);
            UIFactory.Place(echoes.rectTransform, new Vector2(1f, 1f), new Vector2(-32f, -20f), new Vector2(300f, 30f));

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

            hint = UIFactory.CreateText("Hint", root, "", 24, TextAnchor.UpperCenter);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 120f));
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.gameObject.SetActive(false);

            // Below the narrator box (NarratorBox: bottom edge 28 px above the screen bottom), so they never overlap.
            controls = UIFactory.CreateText("Controls", root, ControlsLine, ControlsFontSize, TextAnchor.LowerCenter);
            controls.color = UIFactory.TextDimColor;
            UIFactory.Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, ControlsBottom), new Vector2(1200f, ControlsHeight));
        }

        // Shows the room's hint just below its top wall. The camera is centered on the room and shows
        // PixelsPerTile reference pixels per tile, so the room's top edge is height/2 tiles above center.
        public void SetRoom(LevelDefinition def)
        {
            shownSeconds = shownLoop = shownUsed = shownMax = -1;
            SetHint(def != null ? def.Hints : null, def != null ? def.Height : 0);
            Refresh();
        }

        public void SetHint(IReadOnlyList<string> lines, int roomHeightTiles)
        {
            bool any = lines != null && lines.Count > 0;
            hint.gameObject.SetActive(any);
            if (!any)
            {
                hint.text = "";
                return;
            }
            hint.text = string.Join("\n", lines);
            float topInside = (roomHeightTiles * 0.5f - 1f) * PixelsPerTile; // bottom edge of the top wall row
            hint.rectTransform.anchoredPosition = new Vector2(0f, topInside - 12f);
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
            }

            float progress = ClearHoldProgress != null ? Mathf.Clamp01(ClearHoldProgress()) : 0f;
            bool showBar = progress > 0f;
            if (clearBar.gameObject.activeSelf != showBar) clearBar.gameObject.SetActive(showBar);
            if (showBar) clearFill.rectTransform.anchorMax = new Vector2(progress, 1f);
        }

        // Whole seconds, counted up: 15 at the start of a 15 s loop, 1 during its last second.
        public static int WholeSecondsLeft(float secondsLeft) => Mathf.Max(0, Mathf.CeilToInt(secondsLeft - 1e-4f));

        public static string EchoesLabel(int used, int max) => "MEMORIES " + used + "/" + max;
    }
}
