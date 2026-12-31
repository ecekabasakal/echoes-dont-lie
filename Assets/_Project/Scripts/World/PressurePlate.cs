using System.Collections.Generic;
using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    // Active while any live body (player or echo) stands on it (Section 4.4). Knows nothing about doors:
    // doors read plates, never the other way round, so a linked plate and a decoy plate look and react
    // exactly the same.
    //
    // Built in code by the room loader: Build(size) with the transform at the center of the plate's tile
    // rect. The trigger and the visual sit at the bottom of the rect. Register with LoopManager for reset.
    //
    // Look (juice, approved 2026-12-28): pressing or releasing slides the visual down or up in PressSeconds
    // (ease-in-out); Build and loop resets snap. Visual only: IsActive changes at once, as before. The press
    // specks come from GameJuice (ActiveChanged).
    [DefaultExecutionOrder(WorldOrder.Plates)]
    public sealed class PressurePlate : MonoBehaviour, IResettable
    {
        public const float TriggerHeight = 0.25f;
        public const float VisualHeight = 0.125f;
        public const float PressedVisualHeight = 0.0625f;
        public const float PressSeconds = 0.08f;

        readonly PlateState state = new PlateState();
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        BoxCollider2D trigger;
        SpriteRenderer visual;
        Vector2 size;
        ContactFilter2D filter;
        bool playerOn;
        float heightFrom, heightTo = VisualHeight, heightT = 1f;

        // Raised when the plate turns on or off during play (not by a loop reset): plate, active, and whether the
        // player is the cause (on: the player is on it; off: the player was on it). For sound; changes nothing.
        public event System.Action<PressurePlate, bool, bool> ActiveChanged;

        public PlateState State => state;
        public bool IsActive => state.IsActive;
        public bool IsBuilt => trigger != null;
        public float VisualHeightNow => visual != null ? visual.transform.localScale.y : 0f;
        public bool IsTweening => heightT < 1f;
        // Top middle of the plate when released (world), where press specks start.
        public Vector2 TopCenter => (Vector2)transform.position + new Vector2(0f, VisualHeight - size.y * 0.5f);

        public void Build(Vector2 rectSize)
        {
            if (IsBuilt) return;
            size = rectSize;
            gameObject.layer = Layers.Trigger;
            filter = WorldBodies.Filter;

            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            // Physics2D reports overlaps up to both colliders' contact offsets apart, so a body standing just
            // beside the plate would count. Narrow the trigger by that margin on each side: only real overlap presses it.
            trigger.size = new Vector2(Mathf.Max(0.05f, size.x - 4f * Physics2D.defaultContactOffset), TriggerHeight);
            trigger.offset = new Vector2(0f, (TriggerHeight - size.y) * 0.5f);

            var go = new GameObject("Visual") { layer = Layers.Trigger };
            go.transform.SetParent(transform, false);
            visual = go.AddComponent<SpriteRenderer>();
            visual.sprite = WorldSprites.Solid;
            UpdateVisual(false);
        }

        // Rebuilds the body set from the colliders overlapping the plate this step.
        public void Refresh(IReadOnlyList<Collider2D> overlapping)
        {
            state.BeginStep();
            bool playerWasOn = playerOn;
            playerOn = false;
            for (int i = 0; i < overlapping.Count; i++)
                if (WorldBodies.TryGetLive(overlapping[i], out var body, out _, out var player) && state.Add(body))
                    playerOn |= player != null;
            if (!state.Changed) return;
            UpdateVisual(true);
            ActiveChanged?.Invoke(this, state.IsActive, state.IsActive ? playerOn : playerWasOn);
        }

        public void ResetToLoopStart()
        {
            state.Reset();
            playerOn = false;
            UpdateVisual(false);
        }

        void FixedUpdate()
        {
            if (!IsBuilt) return;
            trigger.Overlap(filter, overlaps);
            Refresh(overlaps);
        }

        void Update() => TickVisual(Time.deltaTime);

        // Advances the press tween (scaled time: frozen while paused). Public for tests.
        public void TickVisual(float dt)
        {
            if (!IsTweening || dt <= 0f) return;
            heightT = Mathf.Min(1f, heightT + dt / PressSeconds);
            SetHeight(Mathf.Lerp(heightFrom, heightTo, Echoes.Style.CssEase.EaseInOut(heightT)));
        }

        void UpdateVisual(bool tween)
        {
            if (visual == null) return;
            heightTo = state.IsActive ? PressedVisualHeight : VisualHeight;
            heightFrom = tween ? VisualHeightNow : heightTo;
            heightT = tween ? 0f : 1f;
            SetHeight(heightFrom);
        }

        void SetHeight(float h)
        {
            visual.transform.localScale = new Vector3(size.x, h, 1f);
            visual.transform.localPosition = new Vector3(0f, (h - size.y) * 0.5f, 0f);
        }
    }
}
