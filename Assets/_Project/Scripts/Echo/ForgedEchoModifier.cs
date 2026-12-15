using System;
using System.Collections.Generic;
using Echoes.Loop;
using Echoes.World;
using UnityEngine;

namespace Echoes.Recording
{
    // Applies a room's forged echoes (forged: block, docs/LEVEL_FORMAT.md) and reports what they do, for the
    // narrator / lie tracker. Created by LevelLoader when the room has a forged: block.
    //
    // The deviation and the tell themselves live in Echo.ReplayStep (EchoSpawner hands each echo its
    // ForgedDeviation at every loop start). This component only watches:
    //  - SteppedOff(forged echo, plate it was standing on or null) at the deviation's start step, if alive
    //    and its recording has not ended before it.
    //  - LeftPlateCovered(forged echo, plate, other echo) the first step after that in which the forged echo
    //    is off the plate and another live echo stands on it (decision 2026-12-14: that is how this lie is
    //    caught). Nothing fires for a forged echo that was not on a plate at the start step.
    // Both fire at most once per forged echo per loop. Plate states are the ones from the previous physics
    // step (plates refresh after LoopManager), which is deterministic.
    public sealed class ForgedEchoModifier : MonoBehaviour
    {
        readonly List<ForgedDeviation> deviations = new List<ForgedDeviation>(2);
        readonly List<PressurePlate> plates = new List<PressurePlate>(8);
        LoopController controller;
        EchoSpawner spawner;
        Echo[] steppedOff = Array.Empty<Echo>();
        PressurePlate[] leftPlate = Array.Empty<PressurePlate>();
        bool[] covered = Array.Empty<bool>();

        public event Action<Echo, PressurePlate> SteppedOff;
        public event Action<Echo, PressurePlate, Echo> LeftPlateCovered;

        public IReadOnlyList<ForgedDeviation> Deviations => deviations;
        public bool IsBound => controller != null || spawner != null;

        // State of deviation `index` in the current loop (null / false until it happens).
        public Echo SteppedOffEcho(int index) => steppedOff[index];
        public PressurePlate LeftPlate(int index) => leftPlate[index];
        public bool IsLeftPlateCovered(int index) => covered[index];

        public void Bind(LoopController loopController, EchoSpawner echoSpawner,
            IReadOnlyList<ForgedDeviation> forged, IReadOnlyList<PressurePlate> roomPlates)
        {
            Unbind();
            deviations.Clear();
            if (forged != null)
                for (int i = 0; i < forged.Count; i++) deviations.Add(forged[i]);
            plates.Clear();
            if (roomPlates != null)
                for (int i = 0; i < roomPlates.Count; i++) plates.Add(roomPlates[i]);
            steppedOff = new Echo[deviations.Count];
            leftPlate = new PressurePlate[deviations.Count];
            covered = new bool[deviations.Count];

            controller = loopController;
            spawner = echoSpawner;
            if (spawner != null) spawner.SetForgeries(deviations);
            if (controller != null)
            {
                controller.LoopStarted += ResetForLoop;
                controller.StepStarted += ApplyStep;
            }
        }

        public void Unbind()
        {
            if (controller != null)
            {
                controller.LoopStarted -= ResetForLoop;
                controller.StepStarted -= ApplyStep;
            }
            if (spawner != null) spawner.SetForgeries(null);
            controller = null;
            spawner = null;
        }

        void OnDestroy() => Unbind();

        // LoopController.LoopStarted; public so tests can drive it without a LoopManager.
        public void ResetForLoop()
        {
            for (int i = 0; i < deviations.Count; i++)
            {
                steppedOff[i] = null;
                leftPlate[i] = null;
                covered[i] = false;
            }
        }

        // LoopController.StepStarted; public so tests can drive it without a LoopManager.
        public void ApplyStep(int step)
        {
            if (spawner == null) return;
            for (int d = 0; d < deviations.Count; d++)
            {
                var f = deviations[d];
                var echo = spawner.GetActive(f.EchoNumber - 1);
                if (echo == null || echo.Forgery != f) continue;

                if (steppedOff[d] == null)
                {
                    // On the recording's clock (Echo.ReplayStep): an echo frozen before the start step never steps off.
                    if (echo.FrameIndex - 1 != f.StartStep || echo.IsDead) continue;
                    steppedOff[d] = echo;
                    leftPlate[d] = PlateUnder(echo);
                    SteppedOff?.Invoke(echo, leftPlate[d]);
                }
                else if (!covered[d] && leftPlate[d] != null && step > f.StartStep
                         && !leftPlate[d].State.Contains(echo.Body))
                {
                    var other = OtherEchoOn(leftPlate[d], echo);
                    if (other == null) continue;
                    covered[d] = true;
                    LeftPlateCovered?.Invoke(echo, leftPlate[d], other);
                }
            }
        }

        PressurePlate PlateUnder(Echo echo)
        {
            for (int i = 0; i < plates.Count; i++)
                if (plates[i] != null && plates[i].State.Contains(echo.Body)) return plates[i];
            return null;
        }

        Echo OtherEchoOn(PressurePlate plate, Echo forged)
        {
            for (int i = 0; i < spawner.ActiveCount; i++)
            {
                var e = spawner.GetActive(i);
                if (e != forged && !e.IsDead && plate.State.Contains(e.Body)) return e;
            }
            return null;
        }
    }
}
