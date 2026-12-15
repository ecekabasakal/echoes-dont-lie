using Echoes.Core;
using UnityEngine;

namespace Echoes.World
{
    public enum DialogPart { Frame, ReportButton }

    // A solid part of the fake crash dialog (room 3-1): title bar / frame pieces (legend kind 'dialog') or
    // the REPORT button ('report-button', solid and does nothing). Solid on layer World like a wall; drawn as
    // a plain white block until the style pass (labels and the concept's outlined REPORT button are visual work).
    public sealed class DialogBlock : MonoBehaviour
    {
        BoxCollider2D solid;

        public DialogPart Part { get; private set; }
        public Vector2 Size { get; private set; }
        public BoxCollider2D Collider => solid;
        public bool IsBuilt => solid != null;

        public void Build(Vector2 size, DialogPart part)
        {
            if (IsBuilt) return;
            Part = part;
            Size = size;
            gameObject.layer = Layers.World;
            solid = gameObject.AddComponent<BoxCollider2D>();
            solid.size = size;
            WorldSprites.AddTiledVisual(transform, WorldSprites.Solid, size, Layers.World);
        }
    }
}
