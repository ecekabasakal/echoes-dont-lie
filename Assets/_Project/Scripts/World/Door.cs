using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.World
{
    // Solid (layer World) while closed; opens when its linked plates satisfy its logic (AND / OR),
    // re-evaluated every fixed step after the plates. Closed at the start of every loop.
    //
    // Doorway rules (decisions 2026-12-14):
    // - An open door stays open while any live body (player or echo) overlaps its doorway, even if its
    //   plates release; it closes once the doorway is empty and its logic says closed.
    // - A closed door kills any live echo overlapping it (kinematic replay can carry an echo into a door
    //   that was open when recorded): same Echo.Kill path as a lethal hazard. The echo is never blocked
    //   or pushed first (kinematic). The player cannot be inside a closed door (it is solid to the player).
    //
    // Built in code by the room loader: Build(size) with the transform at the center of the door's tile
    // rect, then SetLinks(logic, plates). Register with LoopManager for reset.
    [DefaultExecutionOrder(WorldOrder.Doors)]
    public sealed class Door : MonoBehaviour, IResettable
    {
        // The doorway query is the door rect shrunk by this on every side, so a body merely touching the
        // door's face does not count as inside.
        public const float DoorwayInset = 0.05f;

        PressurePlate[] plates = new PressurePlate[0];
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        BoxCollider2D solid;
        SpriteRenderer visual;
        Vector2 doorwaySize;
        ContactFilter2D filter;

        // Raised when the door opens or closes during play (not by Build or a loop reset): door, open. For sound;
        // changes nothing.
        public event System.Action<Door, bool> OpenChanged;

        public DoorLogic Logic { get; private set; } = DoorLogic.And;
        public int LinkCount => plates.Length;
        public bool IsOpen { get; private set; }
        public bool IsBuilt => solid != null;

        public void Build(Vector2 size)
        {
            if (IsBuilt) return;
            gameObject.layer = Layers.World;
            filter = WorldBodies.Filter;
            doorwaySize = new Vector2(Mathf.Max(0.01f, size.x - 2f * DoorwayInset), Mathf.Max(0.01f, size.y - 2f * DoorwayInset));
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

        // Queries the doorway (works while the solid collider is off) and applies the rules above.
        public void Refresh()
        {
            Physics2D.OverlapBox(transform.position, doorwaySize, 0f, filter, overlaps);
            Refresh(overlaps);
        }

        // `doorway` = colliders overlapping the doorway this step (dead and non-body colliders are ignored).
        public void Refresh(IReadOnlyList<Collider2D> doorway)
        {
            if (EvaluateLinks())
            {
                if (!IsOpen) Switch(true);
                return;
            }

            if (IsOpen)
            {
                if (!HasLiveBody(doorway)) Switch(false);
                return;
            }

            for (int i = 0; i < doorway.Count; i++)
                if (WorldBodies.TryGetLive(doorway[i], out _, out var echo, out _) && echo != null)
                    echo.Kill(EchoDeathCause.ClosedDoor);
        }

        public void ResetToLoopStart() => SetOpen(false);

        void FixedUpdate()
        {
            if (IsBuilt) Refresh();
        }

        static bool HasLiveBody(IReadOnlyList<Collider2D> doorway)
        {
            for (int i = 0; i < doorway.Count; i++)
                if (WorldBodies.TryGetLive(doorway[i], out _)) return true;
            return false;
        }

        void Switch(bool open)
        {
            SetOpen(open);
            OpenChanged?.Invoke(this, open);
        }

        void SetOpen(bool open)
        {
            IsOpen = open;
            if (solid != null) solid.enabled = !open;
            if (visual != null) visual.sprite = open ? WorldSprites.DoorOpen : WorldSprites.Block;
        }
    }
}
