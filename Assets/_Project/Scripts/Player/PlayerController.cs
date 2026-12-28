using System;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Player
{
    /// <summary>
    /// Drives the player's Rigidbody2D with <see cref="PlayerMotor"/> every FixedUpdate.
    /// The motor applies gravity itself (Rigidbody2D.gravityScale is 0) so the jump is fully defined by PlayerTuning.
    /// Position, Velocity, FacingRight, IsGrounded and JumpedThisStep are valid after this component's FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class PlayerController : MonoBehaviour
    {
        public static readonly Vector2 BodySize = new Vector2(0.8f, 1f);
        const float GroundProbeDepth = 0.05f;
        const float GroundProbeWidthFactor = 0.9f;
        const float FacingDeadzone = 0.01f;

        // An echo head counts as ground only if the feet are at most this far below its top (not entered
        // from the side) and the player is not moving up relative to the head. The same epsilon decides when
        // a head is solid for the player (IsEchoHeadSolid).
        public const float EchoHeadTopEpsilon = 0.05f;
        public const float EchoHeadVelocityEpsilon = 0.01f;

        // Extra reach of the echo head query around the player's swept box: covers how far an echo can move
        // in one step (recorded speeds are at most the player's, about 0.4 units per step).
        const float EchoHeadQueryMargin = 1f;

        [SerializeField] PlayerInputReader inputReader;
        [SerializeField] PlayerTuning tuning = new PlayerTuning();

        public event Action Died;
        public event Action Jumped; // fired in FixedUpdate on the step a jump starts

        public Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;
        public Vector2 Velocity { get; private set; }
        public bool FacingRight { get; private set; } = true;
        public bool IsGrounded { get; private set; }
        public bool JumpedThisStep { get; private set; }
        public bool IsDead { get; private set; }
        // Standing on an echo's head this step (grounded, with a head under the feet).
        public bool IsOnEcho { get; private set; }

        public bool InputEnabled
        {
            get => _inputEnabled;
            set
            {
                _inputEnabled = value;
                if (!value) _jumpQueued = false;
            }
        }

        public PlayerTuning Tuning => tuning;

        static PhysicsMaterial2D _noFriction;

        Rigidbody2D _rb;
        BoxCollider2D _collider;
        PlayerMotor _motor;
        ContactFilter2D _groundFilter;
        ContactFilter2D _echoHeadFilter;
        readonly List<Collider2D> _groundHits = new List<Collider2D>(8);
        readonly List<Collider2D> _echoHeadHits = new List<Collider2D>(8);
        bool _inputEnabled = true;
        bool _jumpQueued;

        void Awake()
        {
            gameObject.layer = Layers.Player;

            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

            if (_noFriction == null)
                _noFriction = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

            _collider = GetComponent<BoxCollider2D>();
            _collider.size = BodySize;
            _collider.offset = Vector2.zero;
            _collider.sharedMaterial = _noFriction;

            GetComponent<SpriteRenderer>().sprite = PlayerPlaceholderSprite.Get();

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();

            _groundFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << Layers.World) | (1 << Layers.EchoHead),
                useTriggers = false,
            };
            _echoHeadFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << Layers.EchoHead,
                useTriggers = false,
            };

            _motor = new PlayerMotor(tuning);
        }

        void OnEnable()
        {
            if (inputReader != null) inputReader.JumpPressed += OnJumpPressed;
        }

        void OnDisable()
        {
            if (inputReader != null) inputReader.JumpPressed -= OnJumpPressed;
            _jumpQueued = false;
        }

        void OnJumpPressed()
        {
            if (_inputEnabled && !IsDead) _jumpQueued = true;
        }

        void FixedUpdate()
        {
            JumpedThisStep = false;
            if (IsDead) return;

            bool readInput = _inputEnabled && inputReader != null && inputReader.isActiveAndEnabled;
            var input = readInput
                ? new PlayerMotorInput(inputReader.MoveX, _jumpQueued, inputReader.JumpHeld)
                : default;
            _jumpQueued = false;

            Vector2 velocity = _motor.Step(_rb.linearVelocity, input, ProbeGround(out bool onEchoHead), Time.fixedDeltaTime);
            _rb.linearVelocity = velocity;
            UpdateEchoHeadCollisions(velocity);

            Velocity = velocity;
            IsGrounded = _motor.IsGrounded;
            IsOnEcho = IsGrounded && onEchoHead;
            JumpedThisStep = _motor.JumpedThisStep;
            if (JumpedThisStep) Jumped?.Invoke();
            if (input.MoveX > FacingDeadzone) FacingRight = true;
            else if (input.MoveX < -FacingDeadzone) FacingRight = false;
        }

        // onEchoHead: one of the ground hits is an echo head that counts as ground.
        bool ProbeGround(out bool onEchoHead)
        {
            onEchoHead = false;
            bool grounded = false;
            Bounds b = _collider.bounds;
            var center = new Vector2(b.center.x, b.min.y - GroundProbeDepth * 0.5f);
            var size = new Vector2(b.size.x * GroundProbeWidthFactor, GroundProbeDepth);
            int count = Physics2D.OverlapBox(center, size, 0f, _groundFilter, _groundHits);
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.gameObject.layer != Layers.EchoHead)
                {
                    grounded = true;
                    continue;
                }

                float headVelocityY = 0f;
                var headBody = hit.attachedRigidbody;
                if (headBody != null && headBody.TryGetComponent(out Echo echo)) headVelocityY = echo.Velocity.y;
                if (CountsAsEchoHeadGround(b.min.y, _rb.linearVelocity.y, hit.bounds.max.y, headVelocityY))
                {
                    grounded = true;
                    onEchoHead = true;
                }
            }
            return grounded;
        }

        // Echo heads are one-way platforms for the player (spec 4.3): a head is solid only while the player's
        // feet are at or above its top, so the player lands on it from above and passes through it from the side
        // or from below. Decided again every step, before physics runs, for every head the player can reach
        // this step (LoopManager, order -100, has already reset and moved the echoes). No hidden contact state:
        // a PlatformEffector2D decides once when a contact begins and keeps that decision for the contact's
        // life, so a player who started inside an echo (e.g. at a stack of echoes) was pushed down by the head
        // above or fell through the head below.
        void UpdateEchoHeadCollisions(Vector2 velocity)
        {
            Bounds b = _collider.bounds;
            float dt = Time.fixedDeltaTime;
            var size = new Vector2(
                b.size.x + 2f * (Mathf.Abs(velocity.x) * dt + EchoHeadQueryMargin),
                b.size.y + 2f * (Mathf.Abs(velocity.y) * dt + EchoHeadQueryMargin));
            int count = Physics2D.OverlapBox(b.center, size, 0f, _echoHeadFilter, _echoHeadHits);
            for (int i = 0; i < count; i++)
            {
                var head = _echoHeadHits[i];
                bool solid = IsEchoHeadSolid(b.min.y, head.bounds.max.y);
                if (Physics2D.GetIgnoreCollision(_collider, head) == solid)
                    Physics2D.IgnoreCollision(_collider, head, !solid);
            }
        }

        public static bool IsEchoHeadSolid(float feetY, float headTopY) => feetY >= headTopY - EchoHeadTopEpsilon;

        // Standing on an echo head: feet at or above the head's top (minus a small epsilon) and not moving
        // up relative to the head. Feet that entered the thin head strip from the side are below its top.
        public static bool CountsAsEchoHeadGround(float feetY, float velocityY, float headTopY, float headVelocityY = 0f) =>
            velocityY - headVelocityY <= EchoHeadVelocityEpsilon && feetY >= headTopY - EchoHeadTopEpsilon;

        public void ResetTo(Vector2 spawnPosition)
        {
            IsDead = false;
            _rb.simulated = true;
            transform.position = new Vector3(spawnPosition.x, spawnPosition.y, transform.position.z);
            _rb.position = spawnPosition;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _motor.Reset();
            _jumpQueued = false;
            Velocity = Vector2.zero;
            IsGrounded = false;
            IsOnEcho = false;
            JumpedThisStep = false;
            FacingRight = true;
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
            _jumpQueued = false;
            Velocity = Vector2.zero;
            IsGrounded = false;
            IsOnEcho = false;
            JumpedThisStep = false;
            Died?.Invoke();
        }
    }
}
