using UnityEngine;

namespace Echoes.Style
{
    // Moves the whole dust group like the concept's single animated layer:
    //   @keyframes edlDrift { 0% translateY(0) 100% translateY(-24px) }  6s linear infinite alternate
    // i.e. up 24 px over 6 s, then back down. One transform per room, stepped to whole reference pixels,
    // written only when the pixel changes. No allocations. Unscaled time, like the lamp.
    public sealed class DustDrift : MonoBehaviour
    {
        public const float HalfPeriodSeconds = 6f;
        public const float RisePx = 24f;
        public const float PixelsPerUnit = 40f;

        int lastPx = -1;

        // Whole reference pixels above the start position at time t: 0 -> 24 -> 0 over 12 s.
        public static int OffsetPx(float seconds)
        {
            float t = Mathf.PingPong(seconds / HalfPeriodSeconds, 1f);
            return Mathf.FloorToInt(t * RisePx + 1e-4f);
        }

        void Update() => Apply(Time.unscaledTime);

        public void Apply(float seconds)
        {
            int px = OffsetPx(seconds);
            if (px == lastPx) return;
            lastPx = px;
            transform.localPosition = new Vector3(0f, px / PixelsPerUnit, 0f);
        }
    }
}
