using UnityEngine;

namespace Echoes.Style
{
    // One fixed background color per room (instructor feedback, approved 2026-12-26): warmer as the game gets
    // harder. The four palette colors sit evenly over the room order (t = index / (count - 1); anchors at
    // t = 0, 1/3, 2/3, 1) and rooms in between interpolate linearly in sRGB (gamma) space.
    public static class RoomPalette
    {
        static readonly Color32[] Anchors =
            { BackgroundCycler.Indigo, BackgroundCycler.Teal, BackgroundCycler.Plum, BackgroundCycler.Crimson };

        // Gradient position 0..1 of room `index` in a sequence of `count` rooms.
        public static float PositionOf(int index, int count) =>
            count <= 1 ? 0f : Mathf.Clamp01((float)index / (count - 1));

        public static Color ColorFor(int index, int count)
        {
            float t = PositionOf(index, count) * (Anchors.Length - 1);
            int segment = Mathf.Min((int)t, Anchors.Length - 2);
            return Color.LerpUnclamped(Anchors[segment], Anchors[segment + 1], t - segment);
        }
    }
}
