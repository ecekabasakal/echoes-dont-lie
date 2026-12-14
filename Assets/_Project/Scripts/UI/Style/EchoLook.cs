using UnityEngine;

namespace Echoes.Style
{
    // Echo age -> dither pattern (spec 7.3, concept room 2-1 labels). AgeInLoops 0 = last loop.
    public static class EchoLook
    {
        public static DitherMode ModeForAge(int ageInLoops)
        {
            if (ageInLoops <= 0) return DitherMode.Checker2; // LAST LOOP
            if (ageInLoops == 1) return DitherMode.Checker4; // 2 LOOPS AGO
            if (ageInLoops == 2) return DitherMode.Dots6;    // 3 LOOPS AGO
            return DitherMode.Dots9;                         // older
        }

        // Gives an echo renderer its age look (shared material, no per-renderer state).
        public static void Apply(Renderer renderer, int ageInLoops) =>
            renderer.sharedMaterial = DitherMaterials.For(ModeForAge(ageInLoops));
    }
}
