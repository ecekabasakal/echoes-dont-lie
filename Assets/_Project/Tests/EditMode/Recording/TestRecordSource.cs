using Echoes.Recording;
using UnityEngine;

namespace Echoes.Tests
{
    // Deterministic stand-in for the player: a tiny float "simulation" so positions are not trivial.
    // Advance() plays the role of one physics step; Capture() reads the current state.
    public sealed class TestRecordSource : IRecordSource
    {
        const float Dt = 0.02f;
        Vector2 position;
        Vector2 velocity;
        int tick;

        public TestRecordSource(Vector2 start)
        {
            Reset(start);
        }

        public int Captures { get; private set; }
        public Vector2 Position => position;

        public void Reset(Vector2 start)
        {
            position = start;
            velocity = new Vector2(3.7f, 0f);
            tick = 0;
        }

        public void Advance()
        {
            tick++;
            if (tick % 37 == 0) velocity.y = 11.3f;
            velocity.y -= 30f * Dt;
            position += velocity * Dt;
            if (position.y < 0f)
            {
                position.y = 0f;
                velocity.y = 0f;
            }
            if (tick % 90 == 0) velocity.x = -velocity.x;
        }

        public EchoFrame Capture()
        {
            Captures++;
            var anim = position.y > 0f ? (velocity.y > 0f ? EchoAnimState.Jump : EchoAnimState.Fall) : EchoAnimState.Run;
            var events = tick % 37 == 0 && tick > 0 ? EchoEvents.JumpPressed : EchoEvents.None;
            return new EchoFrame(position, velocity.x >= 0f, anim, events);
        }
    }
}
