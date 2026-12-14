using Echoes.Core;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.World
{
    // The bodies that world objects react to: the player and echoes, while alive.
    public static class WorldBodies
    {
        public const int Mask = (1 << Layers.Player) | (1 << Layers.Echo);

        // Overlap filter for queries from plates and hazards: player and echo bodies, no triggers.
        public static ContactFilter2D Filter => new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = Mask,
            useTriggers = false,
        };

        // Resolves a collider to a live player or echo body. Exactly one of echo / player is set on success.
        // Dead echoes (colliders off) and dead players (body not simulated) are rejected.
        public static bool TryGetLive(Collider2D collider, out Rigidbody2D body, out Echo echo, out PlayerController player)
        {
            body = null;
            echo = null;
            player = null;
            if (collider == null || !collider.isActiveAndEnabled) return false;

            int layer = collider.gameObject.layer;
            if (layer != Layers.Player && layer != Layers.Echo) return false;

            var rb = collider.attachedRigidbody;
            if (rb == null || !rb.simulated) return false;

            if (rb.TryGetComponent(out echo))
            {
                if (echo.IsDead) { echo = null; return false; }
            }
            else if (rb.TryGetComponent(out player))
            {
                if (player.IsDead) { player = null; return false; }
            }
            else return false;

            body = rb;
            return true;
        }

        public static bool TryGetLive(Collider2D collider, out Rigidbody2D body) =>
            TryGetLive(collider, out body, out _, out _);
    }
}
