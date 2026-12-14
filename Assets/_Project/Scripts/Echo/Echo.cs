using System;
using Echoes.Core;
using UnityEngine;

namespace Echoes.Recording
{
    // Kinematic replay of one recording. Built in code by EchoSpawner (Build), driven by LoopManager
    // through EchoSpawner.ApplyStep once per fixed step.
    //
    // Hierarchy:  Echo (layer Echo: kinematic Rigidbody2D + body BoxCollider2D)
    //               Visual  (SpriteRenderer, shrinks while dissolving)
    //               Head    (layer EchoHead: thin BoxCollider2D + one-way PlatformEffector2D)
    //               Marker  (SpriteRenderer "X", shown after death until the loop ends)
    public sealed class Echo : MonoBehaviour, IResettable
    {
        public const float DissolveSeconds = 0.3f;
        public const float MarkerSize = 0.5f;

        Rigidbody2D body;
        BoxCollider2D bodyCollider;
        BoxCollider2D headCollider;
        SpriteRenderer visual;
        SpriteRenderer marker;
        Vector2 bodySize;
        float dissolveLeft;

        public EchoRecording Recording { get; private set; }

        // How many loops ago the recording was made: 0 = the previous loop (Section 7.3 dither by age).
        public int AgeInLoops { get; private set; }

        public bool IsDead { get; private set; }
        public bool IsBuilt => body != null;

        // Recording frame the echo is currently at (or moving to).
        public int FrameIndex { get; private set; }
        public Vector2 TargetPosition { get; private set; }

        public event Action<Echo> Died;

        public void Build(Vector2 size, Vector2 offset, float headHeight)
        {
            if (IsBuilt) return;
            bodySize = size;
            gameObject.layer = Layers.Echo;

            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true; // contact callbacks with static hazards/floors, no response
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            bodyCollider = gameObject.AddComponent<BoxCollider2D>();
            bodyCollider.size = size;
            bodyCollider.offset = offset;

            visual = CreateChild("Visual", Layers.Echo, offset).AddComponent<SpriteRenderer>();
            visual.sprite = EchoSprites.Block;
            visual.transform.localScale = new Vector3(size.x, size.y, 1f);

            var head = CreateChild("Head", Layers.EchoHead, offset + new Vector2(0f, (size.y - headHeight) * 0.5f));
            headCollider = head.AddComponent<BoxCollider2D>();
            headCollider.size = new Vector2(size.x, headHeight);
            headCollider.usedByEffector = true;
            var effector = head.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useColliderMask = false; // the layer collision matrix decides who stands on heads
            effector.surfaceArc = 180f;
            effector.useSideFriction = false;
            effector.useSideBounce = false;

            marker = CreateChild("Marker", Layers.Echo, offset).AddComponent<SpriteRenderer>();
            marker.sprite = EchoSprites.Cross;
            marker.transform.localScale = new Vector3(MarkerSize, MarkerSize, 1f);
            marker.enabled = false;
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
            visual.transform.localScale = new Vector3(bodySize.x, bodySize.y, 1f);
            marker.enabled = false;
            FrameIndex = 0;

            if (Recording == null || Recording.Count == 0) return;
            var frame = Recording[0];
            transform.position = frame.Position;
            body.position = frame.Position;
            TargetPosition = frame.Position;
            visual.flipX = !frame.FacingRight;
        }

        // Called once per fixed step of the loop, before physics runs.
        public void ReplayStep(int step)
        {
            if (IsDead || Recording == null || Recording.Count == 0) return;
            FrameIndex = EchoRecording.ReplayIndex(step, Recording.Count);
            var frame = Recording[FrameIndex];
            TargetPosition = frame.Position;
            body.MovePosition(frame.Position);
            visual.flipX = !frame.FacingRight;
        }

        // Lethal hazard: stop, dissolve, leave an "X" until the loop ends. The body stops pressing plates
        // and the head stops carrying the player immediately.
        public void Kill()
        {
            if (IsDead || !IsBuilt || Recording == null) return;
            IsDead = true;
            bodyCollider.enabled = false;
            headCollider.enabled = false;
            dissolveLeft = DissolveSeconds;
            Died?.Invoke(this);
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
            visual.transform.localScale = new Vector3(bodySize.x * remaining, bodySize.y * remaining, 1f);
        }

        GameObject CreateChild(string childName, int layer, Vector2 localPosition)
        {
            var child = new GameObject(childName) { layer = layer };
            child.transform.SetParent(transform, false);
            child.transform.localPosition = localPosition;
            return child;
        }
    }
}
