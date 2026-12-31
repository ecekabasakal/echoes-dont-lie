using UnityEngine;

namespace Echoes.Style
{
    // Fixed pool of white square specks (echo dissolve, jump / landing dust). All renderers are created once in
    // Build and reused: no allocation after that, ever. When the pool is full the oldest speck is reused.
    // Specks fly with a little gravity and fade out; edges are snapped to whole reference pixels. Scaled
    // time, so they freeze while paused. Sorted just above gameplay (world objects use 0-1), below the UI.
    // Dust (2026-12-29, "clearly visible"): bigger specks that start just outside the feet, slide out along the
    // floor (never below it), stay at full strength for the first half of their life, then fade while they
    // shrink in whole 2 px steps (6 -> 4 -> 2 px): a 1-bit puff, not a soft blur. Dust draws behind every figure
    // (DustSortingOrder), so a figure running through its own puff is never covered; other specks stay on top.
    public sealed class JuiceParticles : MonoBehaviour
    {
        public const int PoolSize = 64;
        public const int SortingOrder = 5;
        public const int DustSortingOrder = -11; // behind the player (2), echoes (0) and the final room's figures (-10 and up); in front of decor (-60)
        public const float SpeckSize = 0.1f; // 4 reference px
        public const float PixelsPerUnit = 40f;
        public const float Gravity = -6f;    // tiles / s^2
        public const int MinDustPx = 2;
        public const float FloorFriction = 6f; // 1 / s, dust sliding on the floor slows down

        struct Speck
        {
            public Vector2 Position, Velocity;
            public float Age, Life, Alpha;
            public int SizePx;     // 4 for plain specks; dust shrinks from its start size
            public float FloorY;   // dust: bottom edge never goes below this; NegativeInfinity otherwise
            public bool Dust;
            public bool Active;
        }

        readonly Speck[] specks = new Speck[PoolSize];
        SpriteRenderer[] renderers;
        int next;
        uint rng = 0x9E3779B9u;

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < PoolSize; i++) if (specks[i].Active) n++;
                return n;
            }
        }

        public int RendererCount => renderers != null ? renderers.Length : 0;

        public static JuiceParticles Create(Transform parent)
        {
            var go = new GameObject("JuiceParticles");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<JuiceParticles>();
            p.Build();
            return p;
        }

        void Build()
        {
            if (renderers != null) return;
            renderers = new SpriteRenderer[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("Speck");
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(SpeckSize, SpeckSize, 1f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = StyleSprites.Square;
                r.sharedMaterial = DitherMaterials.Player;
                r.sortingOrder = SortingOrder;
                r.enabled = false;
                renderers[i] = r;
            }
        }

        // `count` specks from `origin` (world units): speed in tiles/s, upward bias in tiles/s, life in s.
        public void Burst(Vector2 origin, int count, float speed, float upward, float life, float alpha, bool sideways = false)
        {
            Build();
            for (int n = 0; n < count; n++)
            {
                float angle = sideways ? (Next01() < 0.5f ? 0f : Mathf.PI) : Next01() * Mathf.PI * 2f;
                float s = speed * (0.5f + 0.5f * Next01());
                ref var sp = ref specks[next];
                sp.Position = origin + new Vector2((Next01() - 0.5f) * 0.3f, 0f);
                sp.Velocity = new Vector2(Mathf.Cos(angle) * s, Mathf.Sin(angle) * s * (sideways ? 0f : 1f) + upward * (0.5f + Next01()));
                sp.Age = 0f;
                sp.Life = life * (0.75f + 0.25f * Next01());
                sp.Alpha = alpha;
                sp.SizePx = Mathf.RoundToInt(SpeckSize * PixelsPerUnit);
                sp.FloorY = float.NegativeInfinity;
                sp.Dust = false;
                sp.Active = true;
                renderers[next].sortingOrder = SortingOrder;
                renderers[next].enabled = true;
                Write(next);
                next = (next + 1) % PoolSize;
            }
        }

        // Dust puff at the feet: `feet` is the middle of the feet on the floor's top edge, `halfGap` half the
        // body width. Half the specks go left and half go right, each starting just outside the body.
        public void Dust(Vector2 feet, float halfGap, DustSpec spec, float alpha)
        {
            Build();
            float size = spec.SizePx / PixelsPerUnit;
            for (int n = 0; n < spec.Count; n++)
            {
                float side = (n & 1) == 0 ? -1f : 1f;
                ref var sp = ref specks[next];
                float x = feet.x + side * (halfGap + size * 0.5f + Next01() * 2f / PixelsPerUnit);
                sp.Position = new Vector2(x, feet.y + size * 0.5f + Next01() * size);
                sp.Velocity = new Vector2(side * spec.Speed * (0.5f + 0.5f * Next01()), spec.Upward * (0.5f + Next01()));
                sp.Age = 0f;
                sp.Life = spec.Life * (0.8f + 0.2f * Next01());
                sp.Alpha = alpha;
                sp.SizePx = spec.SizePx;
                sp.FloorY = feet.y;
                sp.Dust = true;
                sp.Active = true;
                renderers[next].sortingOrder = DustSortingOrder;
                renderers[next].enabled = true;
                Write(next);
                next = (next + 1) % PoolSize;
            }
        }

        // Size in whole reference px (even) at `t` = age / life: from the start size down to MinDustPx in 2 px steps.
        public static int DustSizeAt(int startPx, float t)
        {
            int steps = (startPx - MinDustPx) / 2 + 1;
            int i = Mathf.Clamp((int)(t * steps), 0, steps - 1);
            return startPx - 2 * i;
        }

        // Dust strength at `t` = age / life: full for the first half, then a linear fade.
        public static float DustAlphaAt(float t) => Mathf.Clamp01(2f * (1f - t));

        public void Clear()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                specks[i].Active = false;
                if (renderers != null) renderers[i].enabled = false;
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f || renderers == null) return;
            for (int i = 0; i < PoolSize; i++)
            {
                ref var sp = ref specks[i];
                if (!sp.Active) continue;
                sp.Age += dt;
                if (sp.Age >= sp.Life)
                {
                    sp.Active = false;
                    renderers[i].enabled = false;
                    continue;
                }
                sp.Velocity.y += Gravity * dt;
                sp.Position += sp.Velocity * dt;
                if (sp.Dust)
                {
                    float half = DustSizeAt(sp.SizePx, sp.Age / sp.Life) * 0.5f / PixelsPerUnit;
                    if (sp.Position.y - half <= sp.FloorY)
                    {
                        sp.Position.y = sp.FloorY + half;
                        sp.Velocity.y = 0f;
                        sp.Velocity.x *= Mathf.Max(0f, 1f - FloorFriction * dt);
                    }
                }
                Write(i);
            }
        }

        void Write(int i)
        {
            ref var sp = ref specks[i];
            float t = sp.Age / sp.Life;
            int px = sp.Dust ? DustSizeAt(sp.SizePx, t) : sp.SizePx;
            var r = renderers[i];
            r.transform.position = SnappedCenter(sp.Position, px);
            r.transform.localScale = new Vector3(px / PixelsPerUnit, px / PixelsPerUnit, 1f);
            r.color = new Color(1f, 1f, 1f, sp.Alpha * (sp.Dust ? DustAlphaAt(t) : 1f - t));
        }

        // The center of a `px`-wide square whose edges sit on whole reference pixels.
        public static Vector3 SnappedCenter(Vector2 center, int px)
        {
            float half = px * 0.5f;
            return new Vector3((Mathf.Round(center.x * PixelsPerUnit - half) + half) / PixelsPerUnit,
                (Mathf.Round(center.y * PixelsPerUnit - half) + half) / PixelsPerUnit, 0f);
        }

        // Read access for tests: the rendered rect (world units) and alpha of pool slot `i`.
        public bool TryGetSpeck(int i, out Rect rect, out float alpha)
        {
            rect = default;
            alpha = 0f;
            if (renderers == null || i < 0 || i >= PoolSize || !specks[i].Active) return false;
            var r = renderers[i];
            Vector2 size = r.transform.localScale;
            rect = new Rect((Vector2)r.transform.position - size * 0.5f, size);
            alpha = r.color.a;
            return true;
        }

        float Next01()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }
    }

    // One kind of dust puff: specks, start size (even, reference px), outward speed and upward kick (tiles / s),
    // life (s).
    public readonly struct DustSpec
    {
        public readonly int Count, SizePx;
        public readonly float Speed, Upward, Life;

        public DustSpec(int count, int sizePx, float speed, float upward, float life)
        {
            Count = count;
            SizePx = sizePx;
            Speed = speed;
            Upward = upward;
            Life = life;
        }
    }
}
