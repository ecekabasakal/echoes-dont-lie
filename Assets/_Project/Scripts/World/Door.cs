using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.World
{
    // Solid (layer World) while closed; open while its linked plates satisfy its logic (AND / OR),
    // re-evaluated every fixed step after the plates. Closed at the start of every loop.
    //
    // Built in code by the room loader: Build(size) with the transform at the center of the door's tile
    // rect, then SetLinks(logic, plates). Register with LoopManager for reset.
    [DefaultExecutionOrder(WorldOrder.Doors)]
    public sealed class Door : MonoBehaviour, IResettable
    {
        PressurePlate[] plates = new PressurePlate[0];
        BoxCollider2D solid;
        SpriteRenderer visual;

        public DoorLogic Logic { get; private set; } = DoorLogic.And;
        public int LinkCount => plates.Length;
        public bool IsOpen { get; private set; }
        public bool IsBuilt => solid != null;

        public void Build(Vector2 size)
        {
            if (IsBuilt) return;
            gameObject.layer = Layers.World;
            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;
            visual = WorldSprites.AddTiledVisual(transform, WorldSprites.Block, size, Layers.World);
            SetOpen(false);
        }

        public void SetLinks(DoorLogic logic, IReadOnlyList<PressurePlate> linkedPlates)
        {
            Logic = logic;
            plates = new PressurePlate[linkedPlates.Count];
            for (int i = 0; i < plates.Length; i++) plates[i] = linkedPlates[i];
        }

        public bool EvaluateLinks()
        {
            int active = 0;
            for (int i = 0; i < plates.Length; i++)
                if (plates[i] != null && plates[i].IsActive) active++;
            return DoorLogicEvaluator.IsOpen(Logic, active, plates.Length);
        }

        public void Refresh()
        {
            bool open = EvaluateLinks();
            if (open != IsOpen) SetOpen(open);
        }

        public void ResetToLoopStart() => SetOpen(false);

        void FixedUpdate()
        {
            if (IsBuilt) Refresh();
        }

        void SetOpen(bool open)
        {
            IsOpen = open;
            if (solid != null) solid.enabled = !open;
            if (visual != null) visual.sprite = open ? WorldSprites.DoorOpen : WorldSprites.Block;
        }
    }
}
