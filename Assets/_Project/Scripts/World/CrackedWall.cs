using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    // Final-room wall (M3 stub): solid on layer World until SetPassable(true). Each loop starts in the
    // state given to Build. How it becomes passable, and how that looks, is decided in M3.
    public sealed class CrackedWall : MonoBehaviour, IResettable
    {
        BoxCollider2D solid;
        bool passableAtStart;

        public bool IsPassable { get; private set; }
        public bool IsBuilt => solid != null;

        public void Build(Vector2 size, bool startPassable = false)
        {
            if (IsBuilt) return;
            gameObject.layer = Layers.World;
            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;
            WorldSprites.AddTiledVisual(transform, WorldSprites.Cracked, size, Layers.World);
            passableAtStart = startPassable;
            SetPassable(startPassable);
        }

        public void SetPassable(bool passable)
        {
            IsPassable = passable;
            if (solid != null) solid.enabled = !passable;
        }

        public void ResetToLoopStart() => SetPassable(passableAtStart);
    }
}
