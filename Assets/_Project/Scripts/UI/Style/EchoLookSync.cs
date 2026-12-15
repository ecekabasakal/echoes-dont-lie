using Echoes.Recording;
using UnityEngine;

namespace Echoes.Style
{
    // Keeps every active echo's look in step with its age (EchoLook): put it next to the EchoSpawner. Runs in
    // LateUpdate, before rendering, so an echo never shows a frame with a stale pattern after a new loop starts.
    // Only swaps the shared material when the age changed; no allocations. The forged echo's per-renderer
    // pattern offset (DitherMaterials.SetPatternOffset) lives in a property block and survives the swap.
    [RequireComponent(typeof(EchoSpawner))]
    public sealed class EchoLookSync : MonoBehaviour
    {
        EchoSpawner spawner;

        void Awake() => spawner = GetComponent<EchoSpawner>();

        void LateUpdate() => Apply(spawner);

        public static void Apply(EchoSpawner echoes)
        {
            if (echoes == null) return;
            for (int i = 0; i < echoes.ActiveCount; i++)
            {
                var echo = echoes.GetActive(i);
                if (echo == null || echo.Visual == null) continue;
                var material = DitherMaterials.For(EchoLook.ModeForAge(echo.AgeInLoops));
                if (echo.Visual.sharedMaterial != material) echo.Visual.sharedMaterial = material;
            }
        }
    }
}
