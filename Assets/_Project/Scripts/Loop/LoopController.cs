using System;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Loop
{
    // Pure C# loop state machine. LoopManager calls FixedStep() once per FixedUpdate.
    //
    // One fixed step:
    //   1. If an end is pending (EndLoop was called, or StepsPerLoop steps have run), the loop finishes:
    //      the final state is recorded, the recording becomes an echo if the limit allows, LoopEnded is
    //      raised, then the next loop starts (LoopStarted: the room resets) - all inside this same step.
    //   2. StepStarted(Step) is raised (echoes replay this step).
    //   3. The source is recorded into frame `Step`, then Step advances.
    // So a loop lasts exactly StepsPerLoop physics steps (15 s = 750 steps at 50 Hz), and a full loop
    // records StepsPerLoop + 1 frames, which is the recording capacity.
    //
    // A loop that ends after fewer than MinLoopSteps steps (MinLoopSeconds, decision 2026-12-14) creates
    // no echo and uses none up, whatever the reason it ended.
    public sealed class LoopController
    {
        public const float MinLoopSeconds = 0.5f;

        readonly Recorder recorder = new Recorder();
        RecordingPool pool;
        List<EchoRecording> echoes;
        bool endPending;
        LoopEndReason pendingReason;

        public LoopController(float loopSeconds = RoomState.DefaultLoopSeconds, int maxEchoes = RoomState.DefaultMaxEchoes,
            float stepsPerSecond = BuildInfo.PhysicsHz)
        {
            Configure(loopSeconds, maxEchoes, stepsPerSecond);
        }

        public event Action LoopStarted;
        public event Action<LoopEndReason, bool> LoopEnded; // reason, echoCreated
        public event Action EchoesCleared;
        public event Action<int> StepStarted;

        public float LoopSeconds { get; private set; }
        public float StepsPerSecond { get; private set; }
        public int StepsPerLoop { get; private set; }
        public int MaxEchoes { get; private set; }
        public int MinLoopSteps { get; private set; } // never more than StepsPerLoop, so a timeout always counts

        public bool IsRunning { get; private set; }
        public int LoopNumber { get; private set; } // 1-based; 0 before Begin()
        public int Step { get; private set; }       // fixed steps run in the current loop
        public bool IsEndPending => endPending;

        public IReadOnlyList<EchoRecording> Echoes => echoes; // oldest first
        public int EchoesUsed => echoes.Count;
        public EchoRecording CurrentRecording => recorder.Target;
        public int RecordingCapacity => pool.FrameCapacity;

        public float SecondsLeft => Mathf.Max(0, StepsPerLoop - Step) / StepsPerSecond;

        public IRecordSource RecordSource
        {
            get => recorder.Source;
            set => recorder.Source = value;
        }

        public static int StepsForSeconds(float seconds, float stepsPerSecond) =>
            Mathf.CeilToInt(seconds * stepsPerSecond - 1e-3f);

        // Allocates the recording pool for a room. Stops the controller; call Begin() afterwards.
        public void Configure(float loopSeconds, int maxEchoes, float stepsPerSecond = BuildInfo.PhysicsHz)
        {
            if (!(loopSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(loopSeconds), loopSeconds, "Loop length must be > 0.");
            if (maxEchoes < 0) throw new ArgumentOutOfRangeException(nameof(maxEchoes), maxEchoes, "Max echoes must be >= 0.");
            if (!(stepsPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(stepsPerSecond), stepsPerSecond, "Step rate must be > 0.");

            LoopSeconds = loopSeconds;
            MaxEchoes = maxEchoes;
            StepsPerSecond = stepsPerSecond;
            StepsPerLoop = Mathf.Max(1, StepsForSeconds(loopSeconds, stepsPerSecond));
            MinLoopSteps = Mathf.Min(StepsPerLoop, StepsForSeconds(MinLoopSeconds, stepsPerSecond));

            pool = new RecordingPool(maxEchoes + 1, StepsPerLoop + 1);
            echoes = new List<EchoRecording>(maxEchoes);
            recorder.Target = null;
            IsRunning = false;
            endPending = false;
            LoopNumber = 0;
            Step = 0;
        }

        // Starts loop 1 with no echoes.
        public void Begin()
        {
            ReleaseAll();
            LoopNumber = 0;
            endPending = false;
            IsRunning = true;
            StartLoop();
        }

        // Halts stepping (e.g. room completed). Echoes are kept until Begin/Configure.
        public void Stop()
        {
            IsRunning = false;
            endPending = false;
        }

        // Requests the end of the current loop. It takes effect at the start of the next FixedStep(), after
        // the physics step that caused it, so the final position (e.g. on the hazard) is recorded.
        // The first request in a step wins.
        public void EndLoop(LoopEndReason reason)
        {
            if (!IsRunning || endPending) return;
            endPending = true;
            pendingReason = reason;
        }

        // Removes every echo and restarts the room at loop 1. The confirm prompt is UI.
        public void ClearEchoes()
        {
            if (!IsRunning) return;
            ReleaseAll();
            LoopNumber = 0;
            endPending = false;
            EchoesCleared?.Invoke();
            StartLoop();
        }

        public void FixedStep()
        {
            if (!IsRunning) return;

            if (!endPending && Step >= StepsPerLoop)
            {
                endPending = true;
                pendingReason = LoopEndReason.Timeout;
            }

            if (endPending)
            {
                FinishLoop();
                if (!IsRunning) return;
            }

            StepStarted?.Invoke(Step);
            recorder.Capture();
            Step++;
        }

        void FinishLoop()
        {
            var reason = pendingReason;
            endPending = false;

            recorder.Capture(); // state after the last physics step of this loop

            var finished = recorder.Target;
            bool echoCreated = false;
            if (echoes.Count < MaxEchoes && Step >= MinLoopSteps && finished.Count > 0)
            {
                finished.RecordedInLoop = LoopNumber;
                echoes.Add(finished);
                recorder.Target = null;
                echoCreated = true;
            }

            LoopEnded?.Invoke(reason, echoCreated);
            if (IsRunning) StartLoop();
        }

        void StartLoop()
        {
            LoopNumber++;
            Step = 0;
            if (recorder.Target == null) recorder.Target = pool.Rent();
            else recorder.Target.Clear();
            LoopStarted?.Invoke();
        }

        void ReleaseAll()
        {
            for (int i = 0; i < echoes.Count; i++) pool.Return(echoes[i]);
            echoes.Clear();
            if (recorder.Target != null)
            {
                pool.Return(recorder.Target);
                recorder.Target = null;
            }
        }
    }
}
