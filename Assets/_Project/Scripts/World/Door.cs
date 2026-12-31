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
    //
    // Look (juice, approved 2026-12-28): a Block panel over the faint DoorOpen look. When the door opens during
    // play the panel slides up into the top of the door in PanelSlideSeconds (ease-in-out) and slides back
    // down when it closes; Build and loop resets snap. Visual only: the collider switches at once, as before.
    [DefaultExecutionOrder(WorldOrder.Doors)]
    public sealed class Door : MonoBehaviour, IResettable
    {
        // The doorway query is the door rect shrunk by this on every side, so a body merely touching the
        // door's face does not count as inside.
        public const float DoorwayInset = 0.05f;
        public const float PanelSlideSeconds = 0.15f;

        PressurePlate[] plates = new PressurePlate[0];
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        BoxCollider2D solid;
        SpriteRenderer visual, panel;
        Vector2 size, doorwaySize;
        float panelFrom, panelTo = 1f, panelT = 1f; // panel cover: 1 = closed (full), 0 = open
        ContactFilter2D filter;

        // Raised when the door opens or closes during play (not by Build or a loop reset): door, open. For sound;
        // changes nothing.
        public event System.Action<Door, bool> OpenChanged;

        public DoorLogic Logic { get; private set; } = DoorLogic.And;
        public int LinkCount => plates.Length;
        public bool IsOpen { get; private set; }
        public bool IsBuilt => solid != null;
        // How much of the doorway the panel covers now (1 closed, 0 open) and whether it is still sliding.
        public float PanelCover { get; private set; } = 1f;
        public bool IsSliding => panelT < 1f;

        public void Build(Vector2 size)
        {
            if (IsBuilt) return;
            gameObject.layer = Layers.World;
            filter = WorldBodies.Filter;
            this.size = size;
            doorwaySize = new Vector2(Mathf.Max(0.01f, size.x - 2f * DoorwayInset), Mathf.Max(0.01f, size.y - 2f * DoorwayInset));
            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;
            visual = WorldSprites.AddTiledVisual(transform, WorldSprites.DoorOpen, size, Layers.World);
            panel = WorldSprites.AddTiledVisual(transform, WorldSprites.Block, size, Layers.World);
            panel.gameObject.name = "Panel";
            SetOpen(false, false);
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

        public void ResetToLoopStart() => SetOpen(false, false);

        void FixedUpdate()
        {
            if (IsBuilt) Refresh();
        }

        void Update() => TickVisual(Time.deltaTime);

        // Advances the panel slide (scaled time: frozen while paused). Public for tests.
        public void TickVisual(float dt)
        {
            if (!IsSliding || dt <= 0f) return;
            panelT = Mathf.Min(1f, panelT + dt / PanelSlideSeconds);
            ApplyPanel(Mathf.Lerp(panelFrom, panelTo, Echoes.Style.CssEase.EaseInOut(panelT)));
        }

        static bool HasLiveBody(IReadOnlyList<Collider2D> doorway)
        {
            for (int i = 0; i < doorway.Count; i++)
                if (WorldBodies.TryGetLive(doorway[i], out _)) return true;
            return false;
        }

        void Switch(bool open)
        {
            SetOpen(open, true);
            OpenChanged?.Invoke(this, open);
        }

        void SetOpen(bool open, bool slide)
        {
            IsOpen = open;
            if (solid != null) solid.enabled = !open;
            panelFrom = slide ? PanelCover : (open ? 0f : 1f);
            panelTo = open ? 0f : 1f;
            panelT = slide ? 0f : 1f;
            ApplyPanel(slide ? panelFrom : panelTo);
        }

        // The panel hangs from the top of the door, `cover` of its height; the faint open look fills the rest
        // below it (no overlap, so the two dither patterns never mix). The fill shows its top edge only when fully open.
        void ApplyPanel(float cover)
        {
            PanelCover = cover;
            if (panel == null) return;
            float top = size.y * 0.5f;
            float h = Mathf.Round(size.y * cover * 40f) / 40f; // whole reference px
            panel.enabled = h > 0f;
            panel.transform.localScale = new Vector3(size.x, h, 1f);
            panel.transform.localPosition = new Vector3(0f, top - h * 0.5f, 0f);
            float rest = size.y - h;
            visual.enabled = rest > 0f;
            // The fill's top edge would draw a band under a partly open panel: only fully open shows it.
            visual.sharedMaterial = h > 0f ? Echoes.Style.DitherMaterials.For(Echoes.Style.DitherMode.Checker4)
                : Echoes.Style.DitherMaterials.Wall;
            visual.transform.localScale = new Vector3(size.x, rest, 1f);
            visual.transform.localPosition = new Vector3(0f, -top + rest * 0.5f, 0f);
        }
    }
}
