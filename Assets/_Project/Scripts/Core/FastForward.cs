using Echoes.Loop;
using UnityEngine;

namespace Echoes.Core
{
    // Fast-forward (decision 2026-12-30): hold F and the game runs Speed times faster, but only while the player
    // stands still in a running loop. Owned by GameManager, which writes Time.timeScale in one place
    // (GameManager.ApplyTimeScale: pause wins, else Speed while active, else 1).
    //
    // Only Time.timeScale changes: fixedDeltaTime stays 1 / PhysicsHz, so every fixed step (physics, recording,
    // echo replay) is the same at 1x and 3x; there are just more of them per real second.
    //
    // Any move or jump input ends it the same frame it arrives: the Input System processes key events after the
    // frame's fixed steps (dynamic update mode), this Update sees them and drops timeScale to 1, so the first fixed
    // step that simulates the input already runs at 1x.
    //
    // A loop (re)start (timer, R, death, C, room load), pause or focus loss interrupts it while F is held: F must
    // be released and pressed again (Latched). Moving or jumping does not latch: stand still again with F held
    // and it comes back.
    //
    // Never in the final room (its own scripted timer and ending), during the room-completed line wait, between
    // rooms (input blocked), or with no room (end of demo, ending).
    [DefaultExecutionOrder(-50)]
    public sealed class FastForward : MonoBehaviour
    {
        public const float Speed = 3f;
        public const float SfxPitch = 1.5f; // sounds play faster and higher while active (GameSfx.Pitch)
        public const float StillSpeed = 0.05f; // the player's own horizontal speed below this counts as standing

        // Everything but the F key that must hold (Allowed).
        public struct Conditions
        {
            public bool Focused;
            public bool LoopRunning;    // a room's loop is running (not completed, not between rooms)
            public bool EndPending;     // R or a death has ended the loop; the restart comes at the next step
            public bool Paused;
            public bool InputBlocked;   // room load, line wait, pause
            public bool FinalRoom;
            public bool Grounded;
            public bool Frozen;
            public bool Dead;
            public float MoveX;
            public bool JumpInput;      // held, pressed this frame, or queued for the next step
            public float VelocityX;     // the player's own (a moving platform's carry is not in it)
        }

        public static bool Allowed(in Conditions c) =>
            c.Focused && c.LoopRunning && !c.EndPending && !c.Paused && !c.InputBlocked && !c.FinalRoom
            && c.Grounded && !c.Frozen && !c.Dead && c.MoveX == 0f && !c.JumpInput
            && Mathf.Abs(c.VelocityX) < StillSpeed;

        // One evaluation: active while F is held, not latched and allowed. Releasing F clears the latch.
        public static bool Evaluate(ref bool latched, bool keyHeld, bool allowed)
        {
            if (!keyHeld) latched = false;
            return keyHeld && !latched && allowed;
        }

        public static float TimeScaleFor(bool paused, bool active) => paused ? 0f : active ? Speed : 1f;

        GameManager game;
        LoopController loop;
        bool latched;
        bool focused = true;

        public bool IsActive { get; private set; }
        public bool Latched => latched;

        internal void Bind(GameManager owner)
        {
            game = owner;
            loop = owner.Loop.Controller;
            loop.LoopStarted += Interrupt;
        }

        void OnDestroy()
        {
            if (loop != null) loop.LoopStarted -= Interrupt;
            loop = null;
            game = null;
        }

        void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus) Interrupt();
        }

        void Update()
        {
            if (game == null) return;
            Set(Evaluate(ref latched, KeyHeld, Allowed(Read())));
        }

        // Ends fast-forward now; if F is still held it stays off until F is pressed again.
        public void Interrupt()
        {
            if (KeyHeld) latched = true;
            Set(false);
        }

        bool KeyHeld => game != null && game.InputReader != null && game.InputReader.isActiveAndEnabled
            && game.InputReader.FastForwardHeld;

        Conditions Read()
        {
            var player = game.Player;
            var input = game.InputReader;
            var def = game.CurrentDefinition;
            return new Conditions
            {
                Focused = focused,
                LoopRunning = game.CurrentRoom != null && game.Loop.IsRunning,
                EndPending = game.Loop.Controller.IsEndPending,
                Paused = game.IsPaused,
                InputBlocked = game.Bridge.InputBlocked || !player.InputEnabled || game.IsWaitingForCompletedLine,
                FinalRoom = game.Final != null || (def != null && def.IsFinalRoom),
                Grounded = player.IsGrounded,
                Frozen = player.IsFrozen,
                Dead = player.IsDead,
                MoveX = input.MoveX,
                JumpInput = input.JumpHeld || input.JumpPressedThisFrame || player.JumpQueued,
                VelocityX = player.Velocity.x,
            };
        }

        void Set(bool active)
        {
            if (active == IsActive) return;
            IsActive = active;
            if (game != null) game.ApplyTimeScale();
        }
    }
}
