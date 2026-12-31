using Echoes.Levels;
using UnityEngine;

namespace Echoes.UI
{
    // Where a room sits in the 1280x720 game view (40 px per tile, pixel-perfect camera): centred horizontally,
    // and vertically centred in the band between the HUD (top) and the narrator box (bottom), so the box never
    // covers room tiles. The band is 560 px: rooms up to 14 tiles tall fit (3-1 exactly). A taller room would sit
    // with its bottom on the box's top edge and reach up under the HUD (HintLayoutTests fails for it). The final
    // room (no HUD, narrator at the top) stays centred. GameManager points the camera with CameraCenter; HintLayout maps tiles to the HUD with RoomOrigin.
    public static class RoomFraming
    {
        public const float PixelsPerTile = 40f;

        public static float BandTop => HintLayout.HudBottom;           // from the frame's top
        public static float BandBottom => NarratorBox.BoxPosition.y;   // the narrator box's top edge

        public static bool FitsBand(LevelDefinition def) => def.Height * PixelsPerTile <= BandBottom - BandTop;

        // The room's bottom-left corner in frame pixels (bottom-left origin), whole pixels.
        public static Vector2 RoomOrigin(LevelDefinition def)
        {
            float w = def.Width * PixelsPerTile, h = def.Height * PixelsPerTile;
            float bottomFromTop;
            if (def.IsFinalRoom) bottomFromTop = (UIFactory.ReferenceHeight + h) * 0.5f;
            else if (FitsBand(def)) bottomFromTop = (BandTop + BandBottom + h) * 0.5f;
            else bottomFromTop = BandBottom;
            return new Vector2(Mathf.Round((UIFactory.ReferenceWidth - w) * 0.5f), Mathf.Round(UIFactory.ReferenceHeight - bottomFromTop));
        }

        // World point at the centre of the view.
        public static Vector2 CameraCenter(LevelDefinition def)
        {
            var origin = RoomOrigin(def);
            return new Vector2((UIFactory.ReferenceWidth * 0.5f - origin.x) / PixelsPerTile,
                (UIFactory.ReferenceHeight * 0.5f - origin.y) / PixelsPerTile);
        }
    }
}
