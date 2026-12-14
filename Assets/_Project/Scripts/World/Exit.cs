using System;
using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    // Real exit: RoomCompleted when the live PLAYER enters (echoes do nothing).
    // Fake exit: looks identical; FakeExitEntered(body) for any live player or echo body that enters, and
    // nothing else yet (what a fake exit does is an open M2 question).
    //
    // Built in code by the room loader: Build(size, isFake) with the transform at the rect center.
    public sealed class Exit : MonoBehaviour
    {
        BoxCollider2D trigger;

        public bool IsFake { get; private set; }
        public bool IsBuilt => trigger != null;

        public event Action RoomCompleted;
        public event Action<Rigidbody2D> FakeExitEntered;

        public void Build(Vector2 size, bool isFake)
        {
            if (IsBuilt) return;
            IsFake = isFake;
            gameObject.layer = Layers.Trigger;
            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;

            var go = new GameObject("Visual") { layer = Layers.Trigger };
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<SpriteRenderer>().sprite = WorldSprites.Exit;
        }

        // Called by OnTriggerEnter2D; public so tests can drive it without a physics step.
        public void Enter(Collider2D other)
        {
            if (!WorldBodies.TryGetLive(other, out var body, out _, out var player)) return;
            if (IsFake) FakeExitEntered?.Invoke(body);
            else if (player != null) RoomCompleted?.Invoke();
        }

        void OnTriggerEnter2D(Collider2D other) => Enter(other);
    }
}
