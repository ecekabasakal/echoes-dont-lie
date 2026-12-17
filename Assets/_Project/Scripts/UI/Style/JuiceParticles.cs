using UnityEngine;

namespace Echoes.Style
{
    // Fixed pool of 4 x 4 px white specks (echo dissolve, landing dust). All renderers are created once in
    // Build and reused: no allocation after that, ever. When the pool is full the oldest speck is reused.
    // Specks fly with a little gravity and fade out; positions are snapped to whole reference pixels. Scaled
    // time, so they freeze while paused. Sorted just above gameplay (world objects use 0-1), below the UI.
    public sealed class JuiceParticles : MonoBehaviour
    {
        public const int PoolSize = 32;
        public const int SortingOrder = 5;
        public const float SpeckSize = 0.1f; // 4 reference px
        public const float PixelsPerUnit = 40f;
        public const float Gravity = -6f;    // tiles / s^2

        struct Speck
        {
            public Vector2 Position, Velocity;
            public float Age, Life, Alpha;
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
                sp.Active = true;
                renderers[next].enabled = true;
                Write(next);
                next = (next + 1) % PoolSize;
            }
        }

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
                Write(i);
            }
        }

        void Write(int i)
        {
            ref var sp = ref specks[i];
            var p = new Vector3(Mathf.Round(sp.Position.x * PixelsPerUnit) / PixelsPerUnit,
                Mathf.Round(sp.Position.y * PixelsPerUnit) / PixelsPerUnit, 0f);
            renderers[i].transform.position = p;
            renderers[i].color = new Color(1f, 1f, 1f, sp.Alpha * (1f - sp.Age / sp.Life));
        }

        float Next01()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }
    }
}
