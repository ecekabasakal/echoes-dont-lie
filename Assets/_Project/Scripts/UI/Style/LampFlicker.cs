using UnityEngine;

namespace Echoes.Style
{
    // Ceiling lamp from the concept: a 40x18 px solid head and a 220x240 px trapezoid cone of 4 px checker
    // whose opacity steps through
    //   @keyframes edlFlicker { 0%,100% .25; 45% .18; 50% .32; 53% .12; 58% .28 }  4s steps(1) infinite
    // steps(1) holds each keyframe's value until the next keyframe. Deterministic from unscaled time.
    // Place this GameObject at the ceiling point; head and cone are built as children hanging down.
    public sealed class LampFlicker : MonoBehaviour
    {
        public const float PeriodSeconds = 4f;
        public const int HeadWidthPx = 40, HeadHeightPx = 18;

        // Keyframe start times (s) and the opacity held from there. The 100% key (.25) is never held.
        static readonly float[] KeyTimes = { 0f, 1.8f, 2.0f, 2.12f, 2.32f };
        static readonly float[] KeyOpacity = { 0.25f, 0.18f, 0.32f, 0.12f, 0.28f };

        [Tooltip("Width of the cone's bottom edge in world units. Everything else keeps the concept proportions.")]
        [SerializeField] float coneWidth = 5.5f;
        [SerializeField] float timeOffset;
        [SerializeField] int sortingOrder = -100;

        SpriteRenderer cone;
        float lastOpacity = -1f;

        public static float Opacity(float seconds)
        {
            float t = Mathf.Repeat(seconds, PeriodSeconds);
            int i = KeyTimes.Length - 1;
            while (i > 0 && t < KeyTimes[i]) i--;
            return KeyOpacity[i];
        }

        void Awake()
        {
            float pxToUnits = coneWidth / StyleSprites.ConeWidthPx;

            cone = new GameObject("Cone").AddComponent<SpriteRenderer>();
            cone.transform.SetParent(transform, false);
            cone.transform.localScale = new Vector3(coneWidth, coneWidth, 1f); // sprite is 1 unit wide
            cone.sprite = StyleSprites.LampCone;
            cone.sharedMaterial = DitherMaterials.For(DitherMode.Checker4);
            cone.sortingOrder = sortingOrder;

            var head = new GameObject("Head").AddComponent<SpriteRenderer>();
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, -HeadHeightPx * 0.5f * pxToUnits, 0f);
            head.transform.localScale = new Vector3(HeadWidthPx * pxToUnits, HeadHeightPx * pxToUnits, 1f);
            head.sprite = StyleSprites.Square;
            head.sharedMaterial = DitherMaterials.Player;
            head.sortingOrder = sortingOrder + 1;

            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            float a = Opacity(Time.unscaledTime + timeOffset);
            if (a == lastOpacity) return;
            lastOpacity = a;
            cone.color = new Color(1f, 1f, 1f, a);
        }
    }
}
