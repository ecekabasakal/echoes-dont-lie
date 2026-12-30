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
        // Held still with physics off (the room is completed; GameManager.OnRoomCompleted). ResetTo releases it.
        public bool IsFrozen { get; private set; }
        // Standing on an echo's head this step (grounded, with a head under the feet).
        public bool IsOnEcho { get; private set; }
        // A jump press waiting for the next FixedUpdate (a tap can be released before any step has run).
        public bool JumpQueued => _jumpQueued;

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
            if (IsDead || IsFrozen) return;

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
        //
        // Step-up (developer decision 2026-12-28: an echo must never block the player): a solid head whose top is
        // a hair above the feet (at most EchoHeadTopEpsilon, e.g. an echo frozen mid-jump just above a floor)
        // would stop a walking player at its side. When the player is about to run into such a head this step,
        // the player is lifted onto it instead (see EchoHeadStepUp). The lift is decided first, so the one-way
        // pass below already uses the lifted feet (a second head a little higher must not turn solid while the
        // player overlaps it). Known limit, left as is: the sweep uses the player's own velocity only, not a
        // moving platform's carry, so a player standing still on a platform that carries them into such a head is
        // not lifted (walking into it is).
        void UpdateEchoHeadCollisions(Vector2 velocity)
        {
            Bounds b = _collider.bounds;
            float dt = Time.fixedDeltaTime;
            var size = new Vector2(
                b.size.x + 2f * (Mathf.Abs(velocity.x) * dt + EchoHeadQueryMargin),
                b.size.y + 2f * (Mathf.Abs(velocity.y) * dt + EchoHeadQueryMargin));
            int count = Physics2D.OverlapBox(b.center, size, 0f, _echoHeadFilter, _echoHeadHits);

            float lift = 0f;
            for (int i = 0; i < count; i++)
            {
                var head = _echoHeadHits[i];
                Bounds h = head.bounds;
                float headVelocityY = 0f;
                var headBody = head.attachedRigidbody;
                if (headBody != null && headBody.TryGetComponent(out Echo echo)) headVelocityY = echo.Velocity.y;
                lift = Mathf.Max(lift, EchoHeadStepUp(b.min.x, b.max.x, b.min.y, velocity, dt, h.min.x, h.max.x, h.max.y, headVelocityY));
            }
            float feetY = b.min.y;
            if (lift > 0f && HasHeadroom(b, lift))
            {
                _rb.position += new Vector2(0f, lift);
                feetY += lift;
            }

            for (int i = 0; i < count; i++)
            {
                var head = _echoHeadHits[i];
                bool solid = IsEchoHeadSolid(feetY, head.bounds.max.y);
                if (Physics2D.GetIgnoreCollision(_collider, head) == solid)
                    Physics2D.IgnoreCollision(_collider, head, !solid);
            }
        }

        // Nothing solid of the world (walls, doors, platforms) in the strip the lift would move the player into.
        bool HasHeadroom(Bounds b, float lift)
        {
            var center = new Vector2(b.center.x, b.max.y + lift * 0.5f);
            var size = new Vector2(b.size.x * GroundProbeWidthFactor, lift);
            int count = Physics2D.OverlapBox(center, size, 0f, _groundFilter, _groundHits);
            for (int i = 0; i < count; i++)
                if (_groundHits[i].gameObject.layer != Layers.EchoHead) return false;
            return true;
        }

        // A lift that leaves the feet exactly at the head's top still catches the head's corner (the physics
        // contact picks the side), so the player is lifted this much higher and settles onto the head by gravity.
        public const float EchoHeadStepUpClearance = 0.02f;

        // How far to lift the player onto an echo head this step (0 = no lift): the head is solid for the player
        // (IsEchoHeadSolid), its top is above the feet, the player is not rising relative to it, and the player's
        // box, swept by this step's horizontal move, overlaps the head's x range. Above-the-feet only: a player
        // already standing on the head (feet at or above its top) is never moved.
        public static float EchoHeadStepUp(float playerMinX, float playerMaxX, float feetY, Vector2 velocity, float dt,
            float headMinX, float headMaxX, float headTopY, float headVelocityY = 0f)
        {
            float up = headTopY - feetY;
            if (up <= 0f || !IsEchoHeadSolid(feetY, headTopY)) return 0f;
            if (velocity.y - headVelocityY > EchoHeadVelocityEpsilon) return 0f;
            float move = velocity.x * dt;
            float minX = playerMinX + Mathf.Min(0f, move), maxX = playerMaxX + Mathf.Max(0f, move);
            return minX < headMaxX && maxX > headMinX ? up + EchoHeadStepUpClearance : 0f;
        }

        public static bool IsEchoHeadSolid(float feetY, float headTopY) => feetY >= headTopY - EchoHeadTopEpsilon;

        // Standing on an echo head: feet at or above the head's top (minus a small epsilon) and not moving
        // up relative to the head. Feet that entered the thin head strip from the side are below its top.
        public static bool CountsAsEchoHeadGround(float feetY, float velocityY, float headTopY, float headVelocityY = 0f) =>
            velocityY - headVelocityY <= EchoHeadVelocityEpsilon && feetY >= headTopY - EchoHeadTopEpsilon;

        public void ResetTo(Vector2 spawnPosition)
        {
            IsDead = false;
            IsFrozen = false;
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

        // Stops the body where it is: no gravity, no momentum, no contacts (hazards and exits ignore a body that is
        // not simulated, WorldBodies.TryGetLive). Not a death: Died is not raised.
        public void Freeze()
        {
            if (IsDead || IsFrozen) return;
            IsFrozen = true;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
            _jumpQueued = false;
            Velocity = Vector2.zero;
            JumpedThisStep = false;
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
