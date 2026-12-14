using UnityEngine;

namespace Echoes.Player
{
    /// <summary>Input for one physics step. JumpPressed = a press happened since the previous step.</summary>
    public readonly struct PlayerMotorInput
    {
        public readonly float MoveX;
        public readonly bool JumpPressed;
        public readonly bool JumpHeld;

        public PlayerMotorInput(float moveX, bool jumpPressed, bool jumpHeld)
        {
            MoveX = moveX;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
        }
    }

    /// <summary>
    /// Pure platformer movement: velocity in, velocity out. Handles coyote time, jump buffer,
    /// variable jump height and gravity. No double jump, no wall jump. No allocations.
    /// </summary>
    public sealed class PlayerMotor
    {
        // Timers count down in dt steps; this absorbs float drift at the exact boundary.
        // A timer is checked before it is decremented, so a window of W seconds covers W / dt steps after
        // the step that set it (coyote 0.10 s: a press on the 5th airborne step still jumps).
        const float TimerEpsilon = 1e-4f;
        const float InputDeadzone = 0.01f;

        public PlayerTuning Tuning { get; }

        /// <summary>Grounded as used by the motor this step (false while rising from a jump).</summary>
        public bool IsGrounded { get; private set; }
        public bool JumpedThisStep { get; private set; }
        public float CoyoteTimer => _coyoteTimer;
        public float JumpBufferTimer => _jumpBufferTimer;

        float _coyoteTimer;
        float _jumpBufferTimer;
        bool _risingFromJump; // ground contacts are ignored while this is set and velocity.y > 0
        bool _canCutJump;

        public PlayerMotor(PlayerTuning tuning)
        {
            Tuning = tuning ?? new PlayerTuning();
        }

        public void Reset()
        {
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _risingFromJump = false;
            _canCutJump = false;
            IsGrounded = false;
            JumpedThisStep = false;
        }

        public Vector2 Step(Vector2 velocity, PlayerMotorInput input, bool grounded, float dt)
        {
            var t = Tuning;
            JumpedThisStep = false;

            // While still rising from our own jump, a ground hit is a one-way platform (e.g. an echo head)
            // we are passing through, not a landing. This prevents a second jump on the way up.
            if (_risingFromJump && velocity.y <= 0f) _risingFromJump = false;
            bool onGround = grounded && !_risingFromJump;
            IsGrounded = onGround;

            if (onGround) _coyoteTimer = t.coyoteTime;
            if (input.JumpPressed) _jumpBufferTimer = t.jumpBufferTime;

            // Variable jump height: releasing early cuts the remaining upward velocity once.
            if (velocity.y <= 0f) _canCutJump = false;
            if (_canCutJump && !input.JumpHeld)
            {
                velocity.y *= t.jumpCutMultiplier;
                _canCutJump = false;
            }

            if (_jumpBufferTimer > TimerEpsilon && _coyoteTimer > TimerEpsilon)
            {
                velocity.y = t.jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _risingFromJump = true;
                _canCutJump = true;
                JumpedThisStep = true;
                IsGrounded = false;
            }
            else
            {
                float gravity = t.Gravity * (velocity.y < 0f ? t.fallMultiplier : 1f);
                velocity.y = Mathf.Max(velocity.y - gravity * dt, -t.maxFallSpeed);
            }

            if (!onGround) _coyoteTimer -= dt;
            if (!input.JumpPressed) _jumpBufferTimer -= dt;

            float moveX = Mathf.Clamp(input.MoveX, -1f, 1f);
            bool hasInput = Mathf.Abs(moveX) > InputDeadzone;
            float rate = IsGrounded
                ? (hasInput ? t.groundAcceleration : t.groundDeceleration)
                : (hasInput ? t.airAcceleration : t.airDeceleration);
            velocity.x = Mathf.MoveTowards(velocity.x, hasInput ? moveX * t.moveSpeed : 0f, rate * dt);

            return velocity;
        }
    }
}
