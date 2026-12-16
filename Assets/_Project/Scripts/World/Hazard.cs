using System;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.World
{
    // A hazard's look (Visual) and what it does (IsLethal) are separate on purpose (Section 4.4): nothing
    // here reads Visual to decide lethality, and the sprite depends only on Visual.
    // Lethal: kills any live player or echo touching it. Not lethal: nothing happens.
    //
    // Built in code by the room loader, one per hazard tile rect: Build(visual, isLethal, size) with the
    // transform at the rect center. Not solid: a trigger on layer Hazard.
    [DefaultExecutionOrder(WorldOrder.Hazards)]
    public sealed class Hazard : MonoBehaviour
    {
        // Hitbox is the rect shrunk by this much on every side, so grazing a corner doesn't kill.
        public const float HitboxInset = 0.1f;

        readonly List<Collider2D> overlaps = new List<Collider2D>(4);
        BoxCollider2D trigger;
        ContactFilter2D filter;

        public HazardVisual Visual { get; private set; }
        public bool IsLethal { get; private set; }
        public SpriteRenderer Renderer { get; private set; }
        public bool IsBuilt => trigger != null;

        // upsideDown flips the pattern (e.g. ceiling spikes); it changes nothing else.
        public void Build(HazardVisual visual, bool isLethal, Vector2 size, bool upsideDown = false)
        {
            if (IsBuilt) return;
            if (visual == HazardVisual.Unset) throw new ArgumentException("Hazard needs a visual type.", nameof(visual));
            Visual = visual;
            IsLethal = isLethal;
            filter = WorldBodies.Filter;

            gameObject.layer = Layers.Hazard;
            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(Mathf.Max(0.01f, size.x - 2f * HitboxInset), Mathf.Max(0.01f, size.y - 2f * HitboxInset));

            Renderer = WorldSprites.AddTiledVisual(transform, WorldSprites.ForHazard(visual), size, Layers.Hazard);
            Renderer.flipY = upsideDown;
        }

        // Applies the hazard to whatever owns `other`. Returns true if it killed something.
        public bool Touch(Collider2D other)
        {
            if (!IsLethal) return false;
            if (!WorldBodies.TryGetLive(other, out _, out var echo, out var player)) return false;
            if (echo != null) echo.Kill();
            else player.Kill();
            return true;
        }

        void FixedUpdate()
        {
            if (!IsBuilt || !IsLethal) return;
            int count = trigger.Overlap(filter, overlaps);
            for (int i = 0; i < count; i++) Touch(overlaps[i]);
        }
    }
}
