using System;
using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    // Invisible, non-solid trigger area from a 'zone' legend entry, for narrator reactions ("on zone-<symbol>").
    // Raises PlayerEntered when the live PLAYER enters; echoes are ignored. Several blocks of one symbol are
    // separate Zone objects with the same Symbol. Built by the room loader with the transform at the rect center.
    public sealed class Zone : MonoBehaviour
    {
        BoxCollider2D trigger;

        public char Symbol { get; private set; }
        public BoxCollider2D Trigger => trigger;
        public bool IsBuilt => trigger != null;

        public event Action<Zone> PlayerEntered;

        public void Build(char symbol, Vector2 size)
        {
            if (IsBuilt) return;
            Symbol = symbol;
            gameObject.layer = Layers.Trigger;
            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;
        }

        // Called by OnTriggerEnter2D; public so tests can drive it without a physics step.
        public void Enter(Collider2D other)
        {
            if (WorldBodies.TryGetLive(other, out _, out _, out var player) && player != null)
                PlayerEntered?.Invoke(this);
        }

        void OnTriggerEnter2D(Collider2D other) => Enter(other);
    }
}
