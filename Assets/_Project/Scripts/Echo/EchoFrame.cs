using System;
using UnityEngine;

namespace Echoes.Recording
{
    public enum EchoAnimState : byte
    {
        Idle,
        Run,
        Jump,
        Fall,
    }

    [Flags]
    public enum EchoEvents : byte
    {
        None = 0,
        JumpPressed = 1 << 0,
        Interact = 1 << 1,
    }

    // One recorded fixed step of the player. Unmanaged value type: stored in preallocated arrays, no GC.
    [Serializable]
    public struct EchoFrame : IEquatable<EchoFrame>
    {
        public Vector2 Position;
        public bool FacingRight;
        public EchoAnimState AnimState;
        public EchoEvents Events;

        public EchoFrame(Vector2 position, bool facingRight, EchoAnimState animState, EchoEvents events)
        {
            Position = position;
            FacingRight = facingRight;
            AnimState = animState;
            Events = events;
        }

        // Exact comparison on purpose: replay must reproduce the recorded values bit for bit.
        public bool Equals(EchoFrame other) =>
            Position.x.Equals(other.Position.x) && Position.y.Equals(other.Position.y) &&
            FacingRight == other.FacingRight && AnimState == other.AnimState && Events == other.Events;

        public override bool Equals(object obj) => obj is EchoFrame other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Position.x, Position.y, FacingRight, AnimState, Events);

        public override string ToString() => $"({Position.x}, {Position.y}) right={FacingRight} {AnimState} {Events}";
    }
}
