using Echoes.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Core
{
    // Debug room jump (decision 2026-12-14: development builds only). PageDown = next room, PageUp = previous
    // room in the play order; no wrap at either end. The room loads fresh, exactly like RESTART ROOM
    // (GameManager.LoadRoom): told lies are a set in the LieLedger, so re-entering a room never counts them twice.
    // Works from any state of the Game scene (paused, end of demo, the final room and its ending screens).
    // F-keys are avoided on purpose: browsers use F5/F11/F12. Read from Keyboard.current (dev-only, so not in
    // PlayerInputReader's actions). Shows "DEV: PgUp/PgDn room" in the bottom-left corner, but not in the final
    // room, its ending screens or the credits (decision 2026-12-29); the keys still work there. Off in challenge
    // runs (no label, keys ignored; Q45).
    //
    // Release guard: IsAvailable is a compile-time false unless UNITY_EDITOR, DEBUG (Unity defines DEBUG only in development player builds; DEVELOPMENT_BUILD is deprecated) or ECHOES_DEMO (BuildScript -echoesDemo: a release build for demos), so GameManager
    // never adds this component to a release build and nothing here runs.
    public sealed class DevRoomJump : MonoBehaviour
    {
        public const string LabelText = "DEV: PgUp/PgDn room";
        public const int LabelFontSize = 14;

        public static bool IsAvailable =>
#if UNITY_EDITOR || DEBUG || ECHOES_DEMO
            true;
#else
            false;
#endif

        // No label while the demo autoplayer plays (AutoplayDriver: screenshots look like the release game).
        static bool AutoplayOn =>
#if ECHOES_DEMO || UNITY_EDITOR
            AutoplayDriver.IsOn;
#else
            false;
#endif

        GameManager game;
        GameObject label;

        public bool LabelShown => label != null && label.activeSelf;

        public static DevRoomJump Attach(GameManager gameManager)
        {
            if (!IsAvailable) return null;
            var dev = gameManager.gameObject.AddComponent<DevRoomJump>();
            dev.game = gameManager;
            var canvas = UIFactory.CreateCanvas("DevLabel", 40, gameManager.transform);
            var label = UIFactory.CreateText("Label", UIFactory.CreateFrame(canvas.transform), LabelText, LabelFontSize, TextAnchor.LowerLeft);
            label.color = UIFactory.TextDimColor;
            UIFactory.Place(label.rectTransform, Vector2.zero, new Vector2(8f, 4f), new Vector2(240f, 20f));
            dev.label = label.gameObject;
            dev.label.SetActive(!AutoplayOn);
            return dev;
        }

        // Index to jump to from `current` by `delta` rooms, or -1 if there is none (already at that end, or no
        // rooms). A current index of -1 (no room yet) jumps to the first room.
        public static int TargetIndex(int current, int delta, int count)
        {
            if (count <= 0 || delta == 0) return -1;
            if (current < 0 || current >= count) return 0;
            int target = current + delta;
            return target >= 0 && target < count ? target : -1;
        }

        void Update()
        {
            // Hidden in the final room (3-4) and everything after it (ending screens, credits, summary).
            bool show = game.Final == null && (game.CurrentDefinition == null || !game.CurrentDefinition.IsFinalRoom);
            if (game.IsChallenge || AutoplayOn) show = false; // off in challenge runs (Q45): no label, no keys
            if (label.activeSelf != show) label.SetActive(show);
            if (game.IsChallenge) return;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.pageDownKey.wasPressedThisFrame) Jump(1);
            else if (keyboard.pageUpKey.wasPressedThisFrame) Jump(-1);
        }

        // True if a room was loaded.
        public bool Jump(int delta)
        {
            if (game.IsChallenge) return false;
            int target = TargetIndex(game.RoomIndex, delta, game.RoomCount);
            if (target < 0) return false;
            Debug.Log($"[Echoes] DEV room jump: {game.RoomIndex} -> {target}");
            game.LoadRoom(target);
            return true;
        }
    }
}
