using System;
using Echoes.Core;
using Echoes.Style;
using UnityEngine;

namespace Echoes.Recording
{
    // Kinematic replay of one recording. Built in code by EchoSpawner (Build), driven by LoopManager
    // through EchoSpawner.ApplyStep once per fixed step.
    //
    // Hierarchy:  Echo (layer Echo: kinematic Rigidbody2D + body BoxCollider2D)
    //               Visual  (SpriteRenderer: the human figure, FigureSprites; shrinks while dissolving)
    //               Head    (layer EchoHead: thin BoxCollider2D + one-way PlatformEffector2D)
    //               Marker  (SpriteRenderer "X", shown after death until the loop ends)
    // Why an echo was removed (for sound; the effect is the same for all three).
    public enum EchoDeathCause { Hazard, ClosedDoor, FakeExit }

    public sealed class Echo : MonoBehaviour, IResettable
    {
        public const float DissolveSeconds = 0.3f;
        public const float MarkerSize = 0.5f;
        public const float HeadSurfaceArc = 160f;

        Rigidbody2D body;
        BoxCollider2D bodyCollider;
        BoxCollider2D headCollider;
        SpriteRenderer visual;
        SpriteRenderer marker;
        Transform head;
        Vector2 bodySize;
        Vector2 visualOffset;
        Vector2 lastBodyPosition;
        float dissolveLeft;

        public EchoRecording Recording { get; private set; }

        // How many loops ago the recording was made: 0 = the previous loop (Section 7.3 dither by age).
        public int AgeInLoops { get; private set; }

        public bool IsDead { get; private set; }
        public EchoDeathCause DeathCause { get; private set; } // valid while IsDead
        public bool IsBuilt => body != null;

        // Recording frame the echo is currently at (or moving to).
        public int FrameIndex { get; private set; }
        public Vector2 TargetPosition { get; private set; }

        // Velocity of the physics step that just ran (measured from the body), e.g. so a player standing on
        // a rising head still counts as grounded. Zero after a reset and once dead.
        public Vector2 Velocity { get; private set; }
        public Vector2 BodySize => bodySize;
        public bool MarkerVisible => marker != null && marker.enabled;
        public Rigidbody2D Body => body;
        public SpriteRenderer Visual => visual;

        // Set by EchoSpawner when this echo is the forged one (room data, ForgedEchoModifier); null otherwise.
        public ForgedDeviation Forgery { get; private set; }
        public bool IsForged => Forgery != null;

        // True while the forged echo's visual is shifted (the tell). Switched on by a glitch step
        // (ForgedDeviation.IsGlitchStep) and kept on until at least one frame has been rendered with it AND a
        // later fixed step has run, so it is visible at any frame rate (below 50 fps several fixed steps can
        // run before one render). The schedule is step-based; only how long it stays on screen depends on
        // rendering. Visual only: the body never jitters.
        public bool TellGlitchVisible { get; private set; }
        bool glitchRendered;
        bool glitchStepPassed;

        public event Action<Echo> Died;

        // Creates the components once; calling it again only applies a new size (e.g. EchoSpawner.Configure
        // after Prewarm).
        public void Build(Vector2 size, Vector2 offset, float headHeight)
        {
            if (!IsBuilt) CreateComponents();
            ApplySize(size, offset, headHeight);
        }

        void CreateComponents()
        {
            gameObject.layer = Layers.Echo;

            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true; // contact callbacks with static hazards/floors, no response
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            bodyCollider = gameObject.AddComponent<BoxCollider2D>();

            visual = CreateChild("Visual", Layers.Echo).AddComponent<SpriteRenderer>();
            visual.sprite = FigureSprites.Idle;

            head = CreateChild("Head", Layers.EchoHead).transform;
            headCollider = head.gameObject.AddComponent<BoxCollider2D>();
            headCollider.usedByEffector = true;
            var effector = head.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useColliderMask = false; // the layer collision matrix decides who stands on heads
            // Less than 180 so a purely sideways contact (normal at 90 degrees) is outside the arc and the
            // player walks through the head strip sideways (Section 4.3); landing from above still holds.
            effector.surfaceArc = HeadSurfaceArc;
            effector.useSideFriction = false;
            effector.useSideBounce = false;

            marker = CreateChild("Marker", Layers.Echo).AddComponent<SpriteRenderer>();
            marker.sprite = EchoSprites.Cross;
            marker.transform.localScale = new Vector3(MarkerSize, MarkerSize, 1f);
            marker.enabled = false;
        }

        void ApplySize(Vector2 size, Vector2 offset, float headHeight)
        {
            bodySize = size;
            bodyCollider.size = size;
            bodyCollider.offset = offset;
            visualOffset = offset;
            visual.transform.localPosition = offset;
            if (!IsDead) visual.transform.localScale = FigureSprites.ScaleFor(size);
            head.localPosition = offset + new Vector2(0f, (size.y - headHeight) * 0.5f);
            headCollider.size = new Vector2(size.x, headHeight);
            marker.transform.localPosition = offset;
        }

        public void Bind(EchoRecording recording, int ageInLoops)
        {
            if (!IsBuilt) throw new InvalidOperationException("Echo.Build must be called before Bind.");
            if (recording == null) throw new ArgumentNullException(nameof(recording));
            Recording = recording;
            AgeInLoops = ageInLoops;
        }

        public void Unbind()
        {
            Recording = null;
            AgeInLoops = 0;
            SetForgery(null);
        }

        // Makes this echo forged (or normal again with null). The stored recording is not touched; the
        // deviation is applied in ReplayStep. The misaligned dither is a per-renderer property, harmless
        // while the visual does not use the dither material yet.
        public void SetForgery(ForgedDeviation deviation)
        {
            bool changed = (Forgery != null) != (deviation != null);
            Forgery = deviation;
            if (!IsBuilt) return;
            if (changed)
                DitherMaterials.SetPatternOffset(visual, deviation != null ? ForgedDeviation.DitherOffset : Vector2Int.zero);
            if (deviation == null) SetGlitch(false);
        }

        // Back to frame 0, alive, at the start of every loop.
        public void ResetToLoopStart()
        {
            if (!IsBuilt) return;
            IsDead = false;
            dissolveLeft = 0f;
            bodyCollider.enabled = true;
            headCollider.enabled = true;
            visual.enabled = true;
            visual.transform.localScale = FigureSprites.ScaleFor(bodySize);
            SetGlitch(false);
            marker.enabled = false;
            FrameIndex = 0;
            Velocity = Vector2.zero;

            if (Recording == null || Recording.Count == 0) return;
            var frame = Recording[0];
            transform.position = frame.Position;
            body.position = frame.Position;
            lastBodyPosition = frame.Position;
            TargetPosition = frame.Position;
            visual.sprite = FigureSprites.For(FigureFrames.Select(frame.AnimState, frame.Position.x));
            visual.flipX = !frame.FacingRight;
        }

        // Called once per fixed step of the loop, before physics runs.
        public void ReplayStep(int step)
        {
            if (IsDead || Recording == null || Recording.Count == 0) return;
            Vector2 now = body.position;
            Velocity = (now - lastBodyPosition) / Time.fixedDeltaTime;
            lastBodyPosition = now;
            FrameIndex = EchoRecording.ReplayIndex(step, Recording.Count);
            var frame = Recording[FrameIndex];
            Vector2 target = frame.Position;
            bool facingRight = frame.FacingRight;
            var animState = frame.AnimState;
            if (Forgery != null)
            {
                // The deviation follows the recording's clock: once the recording has ended the echo is frozen
                // (Section 4.3), so the offset is the one of the last recorded step (FrameIndex - 1; -1 = none).
                int deviationStep = FrameIndex - 1;
                target.x += Forgery.OffsetAt(deviationStep);
                if (Forgery.IsWalking(deviationStep))
                {
                    facingRight = Forgery.FacingRightWhileWalking;
                    if (animState == EchoAnimState.Idle) animState = EchoAnimState.Run; // walks the step-off, no sliding
                }
                if (ForgedDeviation.IsGlitchStep(step))
                {
                    SetGlitch(true);
                    glitchRendered = false;
                    glitchStepPassed = false;
                }
                else if (TellGlitchVisible) glitchStepPassed = true;
            }
            TargetPosition = target;
            body.MovePosition(target);
            // Same pose the player showed at this recorded state and position (PlayerFigure).
            visual.sprite = FigureSprites.For(FigureFrames.Select(animState, target.x));
            visual.flipX = !facingRight;
        }

        void SetGlitch(bool on)
        {
            if (TellGlitchVisible == on) return;
            TellGlitchVisible = on;
            visual.transform.localPosition = visualOffset + (on ? new Vector2(ForgedDeviation.GlitchShift, 0f) : Vector2.zero);
        }

        // Lethal hazard or closed door: stop, dissolve, leave an "X" until the loop ends. The body stops
        // pressing plates and the head stops carrying the player immediately. The echo stays exactly where
        // it was killed: the move ReplayStep queued for this step is replaced by a move to the current
        // position (the last MovePosition call before the physics step wins).
        public void Kill(EchoDeathCause cause = EchoDeathCause.Hazard)
        {
            if (IsDead || !IsBuilt || Recording == null) return;
            IsDead = true;
            DeathCause = cause;
            Velocity = Vector2.zero;
            TargetPosition = body.position;
            body.MovePosition(body.position);
            bodyCollider.enabled = false;
            headCollider.enabled = false;
            SetGlitch(false);
            dissolveLeft = DissolveSeconds;
            Died?.Invoke(this);
        }

        void LateUpdate() => AdvanceGlitchFrame();

        // Once per rendered frame (LateUpdate, before rendering); public so EditMode tests can play frames.
        // The first call after a glitch step lets that frame render the glitch; a later call clears it once
        // a fixed step has also passed.
        public void AdvanceGlitchFrame()
        {
            if (!TellGlitchVisible) return;
            if (glitchRendered && glitchStepPassed) SetGlitch(false);
            else glitchRendered = true;
        }

        // Placeholder dissolve (M1): flicker + shrink, then the marker. Visual only.
        void Update()
        {
            if (!IsDead || dissolveLeft <= 0f) return;
            dissolveLeft -= Time.deltaTime;
            if (dissolveLeft <= 0f)
            {
                visual.enabled = false;
                marker.enabled = true;
                return;
            }
            float remaining = dissolveLeft / DissolveSeconds;
            visual.enabled = (Time.frameCount & 2) == 0;
            var full = FigureSprites.ScaleFor(bodySize);
            visual.transform.localScale = new Vector3(full.x * remaining, full.y * remaining, 1f);
        }

        GameObject CreateChild(string childName, int layer)
        {
            var child = new GameObject(childName) { layer = layer };
            child.transform.SetParent(transform, false);
            return child;
        }
    }
}
