using UnityEngine;

namespace Echoes.Style
{
    // One fixed background color per room (instructor feedback, approved 2026-12-26; brighter palette 2026-12-27):
    // clearly blue in the first room, clearly red in the last, violet and magenta in between. The room anchors are
    // the title cycle's own colors no longer: they are nine saturated colors (S = 0.82) on a hue path
    // 220° -> 360°, each as bright as white text allows at a 6:1 contrast (V capped at 0.80), spaced so that
    // neighbors differ by the same CIE76 deltaE (~20.5). They sit evenly over the room order
    // (t = index / (count - 1)); with another room count the rooms in between interpolate in HSV between the
    // neighboring anchors, so saturation stays high (no grey midpoint).
    public static class RoomPalette
    {
        public static readonly Color32[] Anchors =
        {
            new Color32(0x25, 0x5C, 0xCC, 0xFF), // blue
            new Color32(0x25, 0x42, 0xCC, 0xFF), // royal blue
            new Color32(0x57, 0x25, 0xCC, 0xFF), // indigo violet
            new Color32(0x9B, 0x24, 0xC9, 0xFF), // violet
            new Color32(0xAB, 0x1F, 0xA7, 0xFF), // magenta
            new Color32(0xB4, 0x20, 0x86, 0xFF), // fuchsia
            new Color32(0xBA, 0x21, 0x65, 0xFF), // raspberry
            new Color32(0xBD, 0x22, 0x44, 0xFF), // crimson
            new Color32(0xC0, 0x22, 0x22, 0xFF), // red
        };

        // Gradient position 0..1 of room `index` in a sequence of `count` rooms.
        public static float PositionOf(int index, int count) =>
            count <= 1 ? 0f : Mathf.Clamp01((float)index / (count - 1));

        public static Color ColorFor(int index, int count)
        {
            float t = PositionOf(index, count) * (Anchors.Length - 1);
            int segment = Mathf.Min((int)t, Anchors.Length - 2);
            float f = t - segment;
            if (f < 1e-4f) return Anchors[segment];
            if (f > 1f - 1e-4f) return Anchors[segment + 1];

            Color.RGBToHSV(Anchors[segment], out float h0, out float s0, out float v0);
            Color.RGBToHSV(Anchors[segment + 1], out float h1, out float s1, out float v1);
            if (h1 < h0) h1 += 1f; // the path only climbs in hue: red (0°) is 360°
            return Color.HSVToRGB(Mathf.Repeat(Mathf.Lerp(h0, h1, f), 1f), Mathf.Lerp(s0, s1, f), Mathf.Lerp(v0, v1, f));
        }
    }
}
