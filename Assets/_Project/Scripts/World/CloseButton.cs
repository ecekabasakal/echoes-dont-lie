using System;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using UnityEngine;

namespace Echoes.World
{
    // The fake crash dialog's CLOSE GAME button (room 3-1, legend kind 'close-button'). Solid like a wall
    // (layer World) and pressed by touching it (decision 2026-12-14: no mouse): a trigger slightly larger
    // than the block (TouchMargin at the sides and bottom, TouchMarginTop on top) catches walking into it
    // and, while TouchMarginTop > 0, standing on it.
    //
    // Player touches it: PlayerTouched, then the loop ends like a death (LoopEndReason.Death), so a recording
    // longer than the minimum still becomes an echo. Application.Quit is never called (Section 5, 3-1).
    // Echo touches it: EchoTouched(echo) only, unless EchoTouchResetsRoom is set (rule still open with Ece).
    // Each fires at most once per body per loop.
    [DefaultExecutionOrder(WorldOrder.Hazards)]
    public sealed class CloseButton : MonoBehaviour, IResettable
    {
        public const float TouchMargin = 0.05f;

        // How far the touch area reaches above the button. > 0: standing on CLOSE GAME presses it (current
        // behavior); 0 would make it a platform you can stand on and press only from the sides/below
        // (open question to Ece, QA finding 4).
        public const float TouchMarginTop = TouchMargin;

        // Open question to Ece: does an echo touching CLOSE GAME reset the room too? Default: no.
        public static bool EchoTouchResetsRoom = false;

        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        readonly List<Echo> touchedEchoes = new List<Echo>(8);
        BoxCollider2D solid;
        BoxCollider2D touch;
        ContactFilter2D filter;
        LoopManager loop;
        bool playerTouched;

        public event Action PlayerTouched;
        public event Action<Echo> EchoTouched;

        public bool IsBuilt => solid != null;
        public BoxCollider2D Solid => solid;
        public BoxCollider2D TouchTrigger => touch;
        public bool PlayerTouchedThisLoop => playerTouched;
        public LoopManager Loop => loop;

        public void Build(Vector2 size)
        {
            if (IsBuilt) return;
            filter = WorldBodies.Filter;
            gameObject.layer = Layers.World;
            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;

            var go = new GameObject("Touch") { layer = Layers.Trigger };
            go.transform.SetParent(transform, false);
            touch = go.AddComponent<BoxCollider2D>();
            touch.isTrigger = true;
            touch.size = size + new Vector2(2f * TouchMargin, TouchMargin + TouchMarginTop);
            touch.offset = new Vector2(0f, (TouchMarginTop - TouchMargin) * 0.5f);

            // Concept: solid white button, dark label.
            WorldSprites.AddTiledVisual(transform, WorldSprites.Solid, size, Layers.World);
            WorldLabel.Create(transform, "Label", Label, Vector2.zero, size, CrashDialogLook.ButtonFontSize,
                UIFactory.HeadingFont, UIFactory.InkOnWhiteColor, TextAnchor.MiddleCenter, layer: Layers.World);
        }

        public const string Label = "CLOSE GAME";

        public void Bind(LoopManager loopManager) => loop = loopManager;

        // Called for every collider overlapping the touch area; public so tests can drive it without physics.
        public void Touch(Collider2D other)
        {
            if (!WorldBodies.TryGetLive(other, out _, out var echo, out var player)) return;
            if (player != null)
            {
                if (playerTouched) return;
                playerTouched = true;
                PlayerTouched?.Invoke();
                if (loop != null) loop.EndLoop(LoopEndReason.Death);
                return;
            }
            if (touchedEchoes.Contains(echo)) return;
            touchedEchoes.Add(echo);
            EchoTouched?.Invoke(echo);
            if (EchoTouchResetsRoom && loop != null) loop.EndLoop(LoopEndReason.Death);
        }

        public void ResetToLoopStart()
        {
            playerTouched = false;
            touchedEchoes.Clear();
        }

        void FixedUpdate()
        {
            if (!IsBuilt) return;
            int count = touch.Overlap(filter, overlaps);
            for (int i = 0; i < count; i++) Touch(overlaps[i]);
        }
    }
}
