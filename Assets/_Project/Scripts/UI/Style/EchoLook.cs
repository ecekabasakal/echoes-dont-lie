using UnityEngine;

namespace Echoes.Style
{
    // Echo age -> dither pattern (spec 7.3, concept room 2-1 labels). AgeInLoops 0 = last loop. Three looks
    // only: every echo 3+ loops old is Dots6 (Dots9 would leave the thin human figure nearly invisible).
    public static class EchoLook
    {
        public static DitherMode ModeForAge(int ageInLoops)
        {
            if (ageInLoops <= 0) return DitherMode.Checker2; // LAST LOOP
            if (ageInLoops == 1) return DitherMode.Checker4; // 2 LOOPS AGO
            return DitherMode.Dots6;                         // 3+ LOOPS AGO
        }

        // Gives an echo renderer its age look (shared material, no per-renderer state).
        public static void Apply(Renderer renderer, int ageInLoops) =>
            renderer.sharedMaterial = DitherMaterials.For(ModeForAge(ageInLoops));
    }
}
