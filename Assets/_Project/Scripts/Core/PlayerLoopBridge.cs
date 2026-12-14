using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Core
{
    // Connects the player to the loop:
    //  - IRecordSource: LoopManager records the player's state from here every fixed step.
    //  - IResettable: the player goes back to the spawn at the start of every loop.
    //  - Player death ends the loop (Death); R ends it (Manual); holding C clears the echoes.
    // The echo bodies get the player's body size (EchoSpawner.Configure) before any echo is created.
    public sealed class PlayerLoopBridge : MonoBehaviour, IRecordSource, IResettable
    {
        public const float EchoHeadHeight = 0.1f;
        public const float RunSpeedThreshold = 0.01f;

        PlayerController player;
        PlayerInputReader input;
        LoopManager loop;

        public Vector2 SpawnPoint { get; set; }

        // True while paused or between rooms: R and C do nothing.
        public bool InputBlocked { get; set; }

        public PlayerController Player => player;
        public bool IsBound => loop != null;

        public void Bind(PlayerController playerController, PlayerInputReader inputReader, LoopManager loopManager)
        {
            Unbind();
            player = playerController;
            input = inputReader;
            loop = loopManager;

            if (loop.EchoSpawner != null)
                loop.EchoSpawner.Configure(PlayerController.BodySize, Vector2.zero, EchoHeadHeight);
            loop.Register(this);
            loop.SetRecordSource(this);

            if (player != null) player.Died += OnPlayerDied;
            if (input != null)
            {
                input.EndLoopPressed += RequestEndLoop;
                input.ClearEchoesHeld += RequestClearEchoes;
            }
        }

        public void Unbind()
        {
            if (player != null) player.Died -= OnPlayerDied;
            if (input != null)
            {
                input.EndLoopPressed -= RequestEndLoop;
                input.ClearEchoesHeld -= RequestClearEchoes;
            }
            if (loop != null)
            {
                loop.Unregister(this);
                if (loop.Controller.RecordSource == (IRecordSource)this) loop.SetRecordSource(null);
            }
            player = null;
            input = null;
            loop = null;
        }

        void OnDestroy() => Unbind();

        public void RequestEndLoop()
        {
            if (!InputBlocked && loop != null) loop.EndLoop(LoopEndReason.Manual);
        }

        public void RequestClearEchoes()
        {
            if (!InputBlocked && loop != null) loop.ClearEchoes();
        }

        void OnPlayerDied()
        {
            if (loop != null) loop.EndLoop(LoopEndReason.Death);
        }

        public EchoFrame Capture() =>
            CaptureFrom(player.Position, player.FacingRight, player.IsGrounded, player.Velocity, player.JumpedThisStep);

        public void ResetToLoopStart()
        {
            if (player != null) player.ResetTo(SpawnPoint);
        }

        public static EchoFrame CaptureFrom(Vector2 position, bool facingRight, bool grounded, Vector2 velocity, bool jumped) =>
            new EchoFrame(position, facingRight, AnimStateFor(grounded, velocity),
                jumped ? EchoEvents.JumpPressed : EchoEvents.None);

        public static EchoAnimState AnimStateFor(bool grounded, Vector2 velocity)
        {
            if (!grounded) return velocity.y > 0f ? EchoAnimState.Jump : EchoAnimState.Fall;
            return Mathf.Abs(velocity.x) > RunSpeedThreshold ? EchoAnimState.Run : EchoAnimState.Idle;
        }
    }
}
