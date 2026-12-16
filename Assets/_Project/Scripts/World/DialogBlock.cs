using Echoes.Core;
using Echoes.Style;
using Echoes.UI;
using UnityEngine;

namespace Echoes.World
{
    public enum DialogPart { Frame, ReportButton }

    // A solid part of the fake crash dialog (room 3-1): title bar / frame pieces (legend kind 'dialog') or
    // the REPORT button ('report-button', solid and does nothing). Solid on layer World like a wall.
    // Look (concept-crash.html): frame parts plain white; REPORT = dark fill, 3 px white outline, white label.
    // The title bar text and the dialog's message are added by Style.CrashDialogLook.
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
            if (part == DialogPart.ReportButton) BuildReportVisual(size);
            else WorldSprites.AddTiledVisual(transform, WorldSprites.Solid, size, Layers.World);
        }

        public const string ReportLabel = "REPORT";

        void BuildReportVisual(Vector2 size)
        {
            var go = new GameObject("Visual") { layer = Layers.World };
            go.transform.SetParent(transform, false);
            var fill = WorldSprites.AddStrip(go.transform, "Fill", Vector2.zero, size, Layers.World);
            fill.color = CrashDialogLook.FillColor;
            WorldSprites.AddFrame(go.transform, size, CrashDialogLook.ButtonBorderUnits, false, Layers.World);
            WorldLabel.Create(go.transform, "Label", ReportLabel, Vector2.zero, size, CrashDialogLook.ButtonFontSize,
                UIFactory.HeadingFont, UIFactory.TextColor, TextAnchor.MiddleCenter, layer: Layers.World);
        }
    }
}
