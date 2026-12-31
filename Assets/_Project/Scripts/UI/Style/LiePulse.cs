using UnityEngine;

namespace Echoes.Style
{
    // "Caught!" outline (juice, approved 2026-12-28): a 2 px white rectangle around a lie's subject that
    // grows outward by GrowPx and fades out over Seconds. Fixed pool of outlines (four strips each), built
    // once; when full the oldest is reused. Follows its target's transform (moving platforms), snaps to whole
    // reference pixels, scaled time (frozen while paused). Sorted with the specks, above gameplay.
    public sealed class LiePulse : MonoBehaviour
    {
        public const int PoolSize = 8;
        public const float Seconds = 0.3f;
        public const float ThicknessPx = 2f;
        public const float GrowPx = 6f;
        public const float StartGapPx = 2f;
        public const float PixelsPerUnit = 40f;

        struct Pulse
        {
            public Transform Target;
            public Vector2 Offset, Size; // world units, offset from the target's position
            public float Age;
            public bool Active;
        }

        readonly Pulse[] pulses = new Pulse[PoolSize];
        SpriteRenderer[] strips; // 4 per pulse: bottom, top, left, right
        int next;

        public int StartedCount { get; private set; }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < PoolSize; i++) if (pulses[i].Active) n++;
                return n;
            }
        }

        // True while an outline around `target` is still showing.
        public bool IsPulsing(Transform target)
        {
            if (target == null) return false;
            for (int i = 0; i < PoolSize; i++)
                if (pulses[i].Active && pulses[i].Target == target) return true;
            return false;
        }

        public static LiePulse Create(Transform parent)
        {
            var go = new GameObject("LiePulse");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<LiePulse>();
            p.Build();
            return p;
        }

        void Build()
        {
            if (strips != null) return;
            strips = new SpriteRenderer[PoolSize * 4];
            for (int i = 0; i < strips.Length; i++)
            {
                var go = new GameObject("Strip");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = StyleSprites.Square;
                r.sharedMaterial = DitherMaterials.Player;
                r.sortingOrder = JuiceParticles.SortingOrder;
                r.enabled = false;
                strips[i] = r;
            }
        }

        // An outline around the world rect `rect` that follows `target` (may be null: stays put).
        public void Play(Transform target, Rect rect)
        {
            Build();
            Vector2 origin = target != null ? (Vector2)target.position : Vector2.zero;
            pulses[next] = new Pulse { Target = target, Offset = rect.center - origin, Size = rect.size, Age = 0f, Active = true };
            Write(next);
            next = (next + 1) % PoolSize;
            StartedCount++;
        }

        public void Clear()
        {
            for (int i = 0; i < PoolSize; i++) pulses[i].Active = false;
            if (strips != null) foreach (var s in strips) s.enabled = false;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f || strips == null) return;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!pulses[i].Active) continue;
                pulses[i].Age += dt;
                if (pulses[i].Age >= Seconds || (pulses[i].Target == null && !ReferenceEquals(pulses[i].Target, null)))
                {
                    pulses[i].Active = false;
                    for (int k = 0; k < 4; k++) strips[i * 4 + k].enabled = false;
                    continue;
                }
                Write(i);
            }
        }

        void Write(int i)
        {
            ref var p = ref pulses[i];
            float t = p.Age / Seconds;
            float ease = 1f - (1f - t) * (1f - t); // ease-out: quick pop, slow settle
            float gap = Snap((StartGapPx + GrowPx * ease) / PixelsPerUnit);
            float th = ThicknessPx / PixelsPerUnit;
            Vector2 c = (p.Target != null ? (Vector2)p.Target.position : Vector2.zero) + p.Offset;
            c = new Vector2(Snap(c.x), Snap(c.y));
            float w = Snap(p.Size.x) + 2f * (gap + th), h = Snap(p.Size.y) + 2f * (gap + th);
            float alpha = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
            var color = new Color(1f, 1f, 1f, alpha);
            Set(strips[i * 4 + 0], new Vector2(c.x, c.y - (h - th) * 0.5f), new Vector2(w, th), color);
            Set(strips[i * 4 + 1], new Vector2(c.x, c.y + (h - th) * 0.5f), new Vector2(w, th), color);
            Set(strips[i * 4 + 2], new Vector2(c.x - (w - th) * 0.5f, c.y), new Vector2(th, h - 2f * th), color);
            Set(strips[i * 4 + 3], new Vector2(c.x + (w - th) * 0.5f, c.y), new Vector2(th, h - 2f * th), color);
        }

        static void Set(SpriteRenderer r, Vector2 center, Vector2 size, Color color)
        {
            r.enabled = true;
            r.transform.position = new Vector3(center.x, center.y, 0f);
            r.transform.localScale = new Vector3(size.x, size.y, 1f);
            r.color = color;
        }

        static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;
    }
}
