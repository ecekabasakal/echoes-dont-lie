using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.World;
using UnityEngine;

namespace Echoes.Narrator
{
    // Watches which room objects the live echoes touch, for the lie bookkeeping and the hazard reactions:
    //  - a live echo touching a subject of an uncaught lie -> RoomNarration.EchoTouched(subject)
    //    (door-one-plate: a door open by its plates, only one plate held, a live echo on that plate)
    //  - a live echo touching a NON-lethal hazard a claim called deadly -> EchoSurvivedDeadly
    //  - an echo that dies while touching a hazard a claim called safe -> EchoDiedOnSafe
    // Event-based subjects (fake-exit, close-button, forged-plate) are wired by NarratorDirector instead.
    //
    // Runs before the hazards in each fixed step (WorldOrder), so it sees an echo alive on the hazard that
    // kills it in this step, and notices the death at the start of the next step (or at the loop end, which
    // LoopManager handles before anything else). Everything is preallocated at Bind; an area is skipped once
    // nothing about it can still fire. Deterministic: it reads the same post-physics state as the world.
    [DefaultExecutionOrder(WorldOrder.Hazards - 10)]
    public sealed class LieProbe : MonoBehaviour
    {
        // Solid subjects (door, dialog, cracked wall, platform) count as touched within this distance, so an
        // echo standing on or leaning against them counts (as CloseButton.TouchMargin).
        public const float TouchMargin = 0.05f;

        struct Area
        {
            public string Subject;
            public BoxCollider2D Box;
            public float Margin;
            public Hazard Hazard;
            public PressurePlate Plate;
            public Door OpenDoor; // door-one-plate: this door open with one plate held
        }

        readonly List<Area> areas = new List<Area>(16);
        readonly List<PressurePlate> plates = new List<PressurePlate>(8);
        readonly List<Collider2D> hits = new List<Collider2D>(8);
        ContactFilter2D filter;
        RoomNarration narration;
        EchoSpawner spawner;
        LoopController controller;
        bool[] wasDead = new bool[0];
        bool[] onSafeHazard = new bool[0];

        public int AreaCount => areas.Count;
        public string AreaSubject(int area) => areas[area].Subject;
        public Hazard AreaHazard(int area) => areas[area].Hazard;
        public bool IsBound => narration != null;

        public void Bind(RoomNarration roomNarration, LoadedRoom room, LoopController loopController, EchoSpawner echoSpawner)
        {
            Unbind();
            narration = roomNarration;
            spawner = echoSpawner;
            controller = loopController;
            filter = WorldBodies.Filter;
            areas.Clear();
            plates.Clear();
            if (narration == null || room == null) return;

            foreach (var p in room.Plates)
            {
                if (p == null) continue;
                plates.Add(p);
                AddArea(LieSubjects.Plate, null, 0f, null, p);
            }
            foreach (var h in room.Hazards)
            {
                if (h == null) continue;
                string subject = SubjectFor(h.Visual);
                if (subject != null) AddArea(subject, h.GetComponent<BoxCollider2D>(), 0f, h, null);
            }
            foreach (var d in room.Doors)
            {
                if (d == null) continue;
                AddArea(LieSubjects.Door, d.GetComponent<BoxCollider2D>(), TouchMargin, null, null);
                areas.Add(new Area { Subject = LieSubjects.DoorOnePlate, OpenDoor = d });
            }
            foreach (var b in room.DialogBlocks)
                if (b != null) AddArea(LieSubjects.CrashDialog, b.Collider, TouchMargin, null, null);
            foreach (var w in room.CrackedWalls)
                if (w != null) AddArea(LieSubjects.WallCrack, w.GetComponent<BoxCollider2D>(), TouchMargin, null, null);
            foreach (var m in room.Platforms)
                if (m != null) AddArea(LieSubjects.MovingPlatform, m.GetComponent<BoxCollider2D>(), TouchMargin, null, null);

            int capacity = Mathf.Max(1, room.Definition != null ? room.Definition.MaxEchoes : 0) + 1;
            wasDead = new bool[capacity];
            onSafeHazard = new bool[capacity];
            if (controller != null)
            {
                controller.LoopEnded += OnLoopEnded;
                controller.LoopStarted += ResetForLoop;
            }
        }

        public void Unbind()
        {
            if (controller != null)
            {
                controller.LoopEnded -= OnLoopEnded;
                controller.LoopStarted -= ResetForLoop;
            }
            controller = null;
            narration = null;
            spawner = null;
            areas.Clear();
            plates.Clear();
        }

        void OnDestroy() => Unbind();

        public static string SubjectFor(HazardVisual visual)
        {
            switch (visual)
            {
                case HazardVisual.StripedFloor: return LieSubjects.StripedFloor;
                case HazardVisual.Spikes: return LieSubjects.Spikes;
                default: return null; // red-floor is not used by any room (Style E)
            }
        }

        void AddArea(string subject, BoxCollider2D box, float margin, Hazard hazard, PressurePlate plate)
        {
            if (plate == null && box == null) return;
            areas.Add(new Area { Subject = subject, Box = box, Margin = margin, Hazard = hazard, Plate = plate });
        }

        void FixedUpdate() => Step();

        // One fixed step; public so tests can drive it.
        public void Step()
        {
            if (!BeginStep()) return;
            int echoes = EchoCount;
            for (int a = 0; a < areas.Count; a++)
            {
                var area = areas[a];
                if (!Matters(area)) continue;

                if (area.OpenDoor != null)
                {
                    var held = DoorOpenOnOnePlate(area.OpenDoor);
                    if (held == null) continue;
                    for (int i = 0; i < echoes; i++)
                    {
                        var echo = spawner.GetActive(i);
                        if (echo != null && !echo.IsDead && held.State.Contains(echo.Body)) Touch(area, i);
                    }
                    continue;
                }

                if (area.Plate != null)
                {
                    for (int i = 0; i < echoes; i++)
                    {
                        var echo = spawner.GetActive(i);
                        if (echo != null && !echo.IsDead && area.Plate.State.Contains(echo.Body)) Touch(area, i);
                    }
                    continue;
                }

                var box = area.Box;
                var rb = box.attachedRigidbody;
                Vector2 center = (rb != null ? rb.position : (Vector2)box.transform.position) + box.offset;
                Vector2 size = box.size + new Vector2(2f * area.Margin, 2f * area.Margin);
                int count = Physics2D.OverlapBox(center, size, 0f, filter, hits);
                for (int h = 0; h < count; h++)
                {
                    if (!WorldBodies.TryGetLive(hits[h], out _, out var echo, out _) || echo == null) continue;
                    int index = IndexOf(echo, echoes);
                    if (index >= 0) Touch(area, index);
                }
            }
        }

        // The one held plate when `door` is open by its plates (not merely held open by a body in the doorway)
        // and exactly one plate of the room is held; otherwise null.
        PressurePlate DoorOpenOnOnePlate(Door door)
        {
            if (!door.IsOpen || door.LinkCount == 0 || !door.EvaluateLinks()) return null;
            PressurePlate held = null;
            for (int i = 0; i < plates.Count; i++)
            {
                if (!plates[i].IsActive) continue;
                if (held != null) return null;
                held = plates[i];
            }
            return held;
        }

        int EchoCount => spawner != null ? Mathf.Min(spawner.ActiveCount, onSafeHazard.Length) : 0;

        // Start of a step: reacts to echoes that died since the last step, then forgets who touched what.
        // Returns false while unbound.
        public bool BeginStep()
        {
            if (narration == null || spawner == null) return false;
            CheckDeaths();
            int echoes = EchoCount;
            for (int i = 0; i < echoes; i++) onSafeHazard[i] = false;
            return true;
        }

        // Active echo `echoIndex` touches area `area` this step (what Step finds with physics queries); public
        // so tests can drive it without a physics step.
        public void TouchArea(int area, int echoIndex)
        {
            if (narration == null || area < 0 || area >= areas.Count || echoIndex < 0 || echoIndex >= EchoCount) return;
            Touch(areas[area], echoIndex);
        }

        bool Matters(Area area)
        {
            if (narration.HasUncaughtLie(area.Subject)) return true;
            if (area.Hazard == null) return false;
            var says = narration.SaysAbout(area.Subject);
            if (says == ClaimSays.Deadly) return !area.Hazard.IsLethal && !narration.HasFired(NarratorEvent.EchoSurvivedDeadly);
            if (says == ClaimSays.Safe) return !narration.HasFired(NarratorEvent.EchoDiedOnSafe);
            return false;
        }

        void Touch(Area area, int echoIndex)
        {
            narration.EchoTouched(area.Subject);
            if (area.Hazard == null) return;
            var says = narration.SaysAbout(area.Subject);
            if (says == ClaimSays.Deadly && !area.Hazard.IsLethal) narration.Trigger(NarratorEvent.EchoSurvivedDeadly);
            else if (says == ClaimSays.Safe) onSafeHazard[echoIndex] = true;
        }

        int IndexOf(Echo echo, int echoes)
        {
            for (int i = 0; i < echoes; i++)
                if (spawner.GetActive(i) == echo) return i;
            return -1;
        }

        // An echo that died since the last check: if it was on a hazard called safe, the narrator reacts.
        void CheckDeaths()
        {
            int echoes = Mathf.Min(spawner.ActiveCount, wasDead.Length);
            for (int i = 0; i < echoes; i++)
            {
                var echo = spawner.GetActive(i);
                bool dead = echo != null && echo.IsDead;
                if (dead && !wasDead[i] && onSafeHazard[i]) narration.Trigger(NarratorEvent.EchoDiedOnSafe);
                wasDead[i] = dead;
            }
        }

        void OnLoopEnded(LoopEndReason reason, bool echoCreated)
        {
            if (narration != null && spawner != null) CheckDeaths();
        }

        // LoopController.LoopStarted; public so tests can drive it.
        public void ResetForLoop()
        {
            for (int i = 0; i < wasDead.Length; i++)
            {
                wasDead[i] = false;
                onSafeHazard[i] = false;
            }
        }
    }
}
