using System;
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

        [SerializeField] PlayerInputReader inputReader;
        [SerializeField] PlayerTuning tuning = new PlayerTuning();

        public event Action Died;

        public Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;
        public Vector2 Velocity { get; private set; }
        public bool FacingRight { get; private set; } = true;
        public bool IsGrounded { get; private set; }
        public bool JumpedThisStep { get; private set; }
        public bool IsDead { get; private set; }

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
        int _groundMask;
        bool _inputEnabled = true;
        bool _jumpQueued;

        void Awake()
        {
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

            _groundMask = LayerMask.GetMask("World", "EchoHead");
            if (_groundMask == 0)
                Debug.LogWarning("PlayerController: layers 'World' and 'EchoHead' are missing; the player will never be grounded.", this);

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

            Vector2 velocity = _motor.Step(_rb.linearVelocity, input, ProbeGround(), Time.fixedDeltaTime);
            _rb.linearVelocity = velocity;

            Velocity = velocity;
            IsGrounded = _motor.IsGrounded;
            JumpedThisStep = _motor.JumpedThisStep;
            if (input.MoveX > FacingDeadzone) FacingRight = true;
            else if (input.MoveX < -FacingDeadzone) FacingRight = false;
        }

        bool ProbeGround()
        {
            Bounds b = _collider.bounds;
            var center = new Vector2(b.center.x, b.min.y - GroundProbeDepth * 0.5f);
            var size = new Vector2(b.size.x * GroundProbeWidthFactor, GroundProbeDepth);
            return Physics2D.OverlapBox(center, size, 0f, _groundMask) != null;
        }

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
            JumpedThisStep = false;
            Died?.Invoke();
        }
    }
}
