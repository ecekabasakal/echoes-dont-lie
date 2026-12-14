using System.Collections.Generic;
using Echoes.Core;
using Echoes.Loop;
using UnityEngine;

namespace Echoes.World
{
    // Kinematic platform on layer World that follows a PlatformPath driven by the loop's step index (not
    // accumulated time), so it is in the same place at the same step of every loop.
    //
    // Timing (matches Echo.ReplayStep): on LoopController.StepStarted(step) the platform MovePositions to
    // PositionAt(step + 1), reached at the end of that physics step; on loop reset it is placed at Start.
    //
    // Carrying the player: PlayerController sets its own velocity every step and has no friction, so the
    // platform adds its velocity to a player standing on it after the player's FixedUpdate, and takes it
    // back off at the next step before the player reads its velocity again. Vertical carry is skipped while
    // the player is rising (jumping off).
    //
    // Built in code by the room loader: Build(size, path) with path.Start = rect center at step 0, then
    // Bind(loopManager.Controller). Register with LoopManager for reset.
    [DefaultExecutionOrder(WorldOrder.PlatformCarry)]
    public sealed class MovingPlatform : MonoBehaviour, IResettable
    {
        const float RiderProbeHeight = 0.1f;
        const float RiderProbeWidthFactor = 0.95f;

        readonly List<Collider2D> riderHits = new List<Collider2D>(4);
        Rigidbody2D body;
        BoxCollider2D solid;
        Vector2 size;
        PlatformPath path;
        LoopController controller;
        ContactFilter2D riderFilter;

        Vector2 stepVelocity;
        bool steppedThisFrame;
        Rigidbody2D rider;
        Vector2 riderCarry;

        public PlatformPath Path => path;
        public Vector2 Size => size;
        public bool IsBuilt => body != null;
        public int LastStep { get; private set; } = -1;

        public void Build(Vector2 rectSize, PlatformPath platformPath)
        {
            if (IsBuilt) return;
            size = rectSize;
            path = platformPath;
            gameObject.layer = Layers.World;

            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;
            WorldSprites.AddTiledVisual(transform, WorldSprites.Block, size, Layers.World);

            riderFilter = new ContactFilter2D { useLayerMask = true, layerMask = 1 << Layers.Player, useTriggers = false };
            PlaceAt(path.Start);
        }

        public void Bind(LoopController loop)
        {
            Unbind();
            controller = loop;
            if (controller != null) controller.StepStarted += ApplyStep;
        }

        public void Unbind()
        {
            if (controller != null) controller.StepStarted -= ApplyStep;
            controller = null;
        }

        public void ResetToLoopStart()
        {
            if (!IsBuilt) return;
            // The player is reset to spawn in the same reset, so the carry is dropped, not subtracted.
            rider = null;
            riderCarry = Vector2.zero;
            stepVelocity = Vector2.zero;
            steppedThisFrame = false;
            LastStep = -1;
            PlaceAt(path.Start);
        }

        // Moves the platform through loop step `step` (to PositionAt(step + 1)).
        public void ApplyStep(int step)
        {
            if (!IsBuilt) return;
            RemoveCarry();
            LastStep = step;
            stepVelocity = path.VelocityAt(step);
            body.MovePosition(path.PositionAt(step + 1));
            steppedThisFrame = true;
        }

        void FixedUpdate()
        {
            if (!steppedThisFrame) return;
            steppedThisFrame = false;
            if (stepVelocity == Vector2.zero) return;

            var top = body.position + new Vector2(0f, size.y * 0.5f + RiderProbeHeight * 0.5f - 0.02f);
            int count = Physics2D.OverlapBox(top, new Vector2(size.x * RiderProbeWidthFactor, RiderProbeHeight), 0f, riderFilter, riderHits);
            for (int i = 0; i < count; i++)
            {
                var rb = riderHits[i].attachedRigidbody;
                if (rb == null || !rb.simulated || rb.bodyType != RigidbodyType2D.Dynamic) continue;
                var v = rb.linearVelocity;
                riderCarry = new Vector2(stepVelocity.x, v.y > 0f ? 0f : stepVelocity.y);
                rb.linearVelocity = v + riderCarry;
                rider = rb;
                return;
            }
        }

        void RemoveCarry()
        {
            if (rider != null && rider.simulated) rider.linearVelocity -= riderCarry;
            rider = null;
            riderCarry = Vector2.zero;
        }

        void PlaceAt(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
        }

        void OnDestroy() => Unbind();
    }
}
