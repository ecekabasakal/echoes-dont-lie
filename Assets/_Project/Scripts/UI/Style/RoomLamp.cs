using Echoes.Levels;
using UnityEngine;

namespace Echoes.Style
{
    // One ceiling lamp per room (Section 7.4, concept room 2-1): hung from the ceiling above the room's middle
    // column, behind everything (LampFlicker sorts at -100) and faint (cone opacity 12-32%).
    public static class RoomLamp
    {
        public static LampFlicker Add(LevelDefinition def, Transform roomRoot)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(roomRoot, false);
            go.transform.localPosition = CeilingPoint(def);
            return go.AddComponent<LampFlicker>();
        }

        // Bottom of the first wall found going down the middle column from the top: the ceiling's underside.
        // A room without a ceiling there gets the lamp at its top edge.
        public static Vector2 CeilingPoint(LevelDefinition def)
        {
            int x = def.Width / 2;
            float cx = def.Width * 0.5f;
            int y = def.Height - 1;
            while (y >= 0 && def.GetTile(x, y) == TileType.Wall) y--;
            return new Vector2(cx, Mathf.Min(def.Height, y + 1));
        }
    }
}
