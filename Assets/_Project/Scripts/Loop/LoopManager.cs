using Echoes.Core;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Loop
{
    // Drives LoopController from FixedUpdate, resets every registered IResettable when a loop starts and
    // keeps the room's echoes in sync. Runs before other FixedUpdates so each recorded frame is the
    // state produced by the previous physics step, and the room is reset before anyone acts on it.
    [DefaultExecutionOrder(-100)]
    public sealed class LoopManager : MonoBehaviour
    {
        [SerializeField] EchoSpawner echoSpawner;
        [SerializeField] RoomState room = new RoomState();

        readonly ResetRegistry resettables = new ResetRegistry();

        public LoopController Controller { get; } = new LoopController();
        public RoomState Room => room;

        public EchoSpawner EchoSpawner
        {
            get => echoSpawner;
            set => echoSpawner = value;
        }

        // HUD
        public float TimeLeft => Controller.SecondsLeft;
        public int EchoesUsed => Controller.EchoesUsed;
        public int MaxEchoes => Controller.MaxEchoes;
        public int LoopNumber => Controller.LoopNumber;
        public bool IsRunning => Controller.IsRunning;

        void Awake()
        {
            if (Mathf.Abs(Time.fixedDeltaTime - 1f / BuildInfo.PhysicsHz) > 1e-6f)
                Debug.LogError($"[Echoes] Time.fixedDeltaTime is {Time.fixedDeltaTime}, expected {1f / BuildInfo.PhysicsHz}. Run Tools/Echoes/Setup Project.");

            Controller.LoopStarted += OnLoopStarted;
            Controller.StepStarted += OnStepStarted;
        }

        void OnDestroy()
        {
            Controller.LoopStarted -= OnLoopStarted;
            Controller.StepStarted -= OnStepStarted;
        }

        void FixedUpdate() => Controller.FixedStep();

        public bool Register(IResettable item) => resettables.Register(item);
        public bool Unregister(IResettable item) => resettables.Unregister(item);

        public void SetRecordSource(IRecordSource source) => Controller.RecordSource = source;

        // Configures the controller for the room (allocates its recording buffers and echo objects) and
        // starts loop 1.
        public void StartRoom(RoomState state)
        {
            room = state ?? new RoomState();
            Controller.Configure(room.LoopSeconds, room.MaxEchoes, BuildInfo.PhysicsHz);
            if (echoSpawner != null) echoSpawner.Prewarm(room.MaxEchoes);
            Controller.Begin();
        }

        public void StopRoom()
        {
            Controller.Stop();
            if (echoSpawner != null) echoSpawner.HideAll();
        }

        public void EndLoop(LoopEndReason reason) => Controller.EndLoop(reason);
        public void ClearEchoes() => Controller.ClearEchoes();

        void OnLoopStarted()
        {
            resettables.ResetAll();
            if (echoSpawner != null) echoSpawner.Sync(Controller.Echoes, Controller.LoopNumber);
        }

        void OnStepStarted(int step)
        {
            if (echoSpawner != null) echoSpawner.ApplyStep(step);
        }
    }
}
