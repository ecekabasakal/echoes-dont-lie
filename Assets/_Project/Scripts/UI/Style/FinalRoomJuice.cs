using Echoes.Ending;
using Echoes.Player;
using Echoes.UI;
using Echoes.World;
using UnityEngine;

namespace Echoes.Style
{
    // Room 3-4 "Do Nothing" juice (2026-12-28). Visual only, owned and ticked by GameJuice; nothing here changes
    // the countdown, the choice or any timing.
    //  - Countdown pulse: each of the last PulseFromSeconds digits (5 .. 1) pops: drawn at PopFontSize (the next
    //    crisp size of the 8 px Silkscreen grid above the countdown's 56) for PopSeconds, then back. Font sizes
    //    only, never a fractional scale (Style E: crisp pixels); the popped digit moves up by half the size
    //    difference (4 px) so it stays centred on the same line.
    //  - Crack opens (disobey): CrackSpecks specks shake loose along the cracked wall's face and a CrackShakePx shake.
    //  - Corridor footsteps: past the wall, one faint speck behind the player's feet every FootstepSpacing tiles
    //    walked on the ground.
    // The waiting figures stay perfectly still (any idle motion could read as them moving, i.e. disobeying).
    // Blocked (pause, ending): the countdown sits at scale 1 and nothing spawns.
    public sealed class FinalRoomJuice
    {
        public const int PulseFromSeconds = 5;
        public const int PopFontSize = 64;
        public const float PopSeconds = 0.15f;
        public static int PopLiftPx => (PopFontSize - EndingView.CountdownFontSize) / 2;
        public const int CrackSpecks = 8;
        public const int CrackShakePx = 2;
        public const float CrackShakeSeconds = 0.15f;
        public const float FootstepSpacing = 1f; // tiles
        public const float FootstepAlpha = 0.5f;
        public const float FootstepSeconds = 0.25f;

        readonly FinalRoom final;
        readonly JuiceParticles particles;
        readonly System.Func<CameraShake> shake;
        readonly CrackedWall[] walls;
        int lastSeconds = -1;
        float pulseAge = float.MaxValue;
        float walked, lastX;
        bool wasWalking;

        public int PulseCount { get; private set; }
        public int FootstepCount { get; private set; }
        public bool CountdownPopped { get; private set; }
        Vector2 restPosition;
        bool restKnown;

        public FinalRoomJuice(FinalRoom final, CrackedWall[] walls, JuiceParticles particles, System.Func<CameraShake> shake)
        {
            this.final = final;
            this.walls = walls ?? new CrackedWall[0];
            this.particles = particles;
            this.shake = shake;
            if (final != null && final.Choice != null) final.Choice.Disobeyed += OnDisobeyed;
        }

        public System.Func<bool> Blocked;

        public void Dispose()
        {
            if (final != null && final.Choice != null) final.Choice.Disobeyed -= OnDisobeyed;
            SetPopped(false);
        }

        // Whether a digit `age` seconds after it appeared is drawn popped.
        public static bool PoppedAt(float age) => age >= 0f && age < PopSeconds;

        public void Tick(float dt, bool blocked, PlayerController player)
        {
            if (final == null || final.Choice == null) return;
            if (blocked || dt <= 0f)
            {
                SetPopped(false);
                return;
            }
            TickCountdown(dt);
            TickFootsteps(player);
        }

        void TickCountdown(float dt)
        {
            bool counting = final.Choice.Current == FinalChoice.State.Countdown && final.View != null && final.View.CountdownVisible;
            if (!counting) { SetPopped(false); return; }
            int s = final.Choice.WholeSecondsLeft;
            if (s != lastSeconds)
            {
                if (lastSeconds >= 0 && s >= 1 && s <= PulseFromSeconds)
                {
                    pulseAge = 0f;
                    PulseCount++;
                }
                lastSeconds = s;
            }
            else if (pulseAge < PopSeconds) pulseAge += dt;
            SetPopped(PoppedAt(pulseAge));
        }

        void TickFootsteps(PlayerController player)
        {
            if (player == null || particles == null || final.Choice.Current != FinalChoice.State.Disobeyed) return;
            var p = player.Position;
            bool walking = player.isActiveAndEnabled && !player.IsDead && player.IsGrounded && p.x >= final.CorridorStartX;
            if (!walking) { wasWalking = false; return; }
            if (!wasWalking) { walked = 0f; lastX = p.x; wasWalking = true; return; }
            walked += Mathf.Abs(p.x - lastX);
            lastX = p.x;
            if (walked < FootstepSpacing) return;
            walked -= FootstepSpacing;
            var feet = new Vector2(p.x, p.y - PlayerController.BodySize.y * 0.5f + JuiceParticles.SpeckSize * 0.5f);
            particles.Burst(feet, 1, 1f, 0.4f, FootstepSeconds, FootstepAlpha, true);
            FootstepCount++;
        }

        void OnDisobeyed()
        {
            if (Blocked != null && Blocked()) return;
            int perWall = walls.Length > 0 ? Mathf.Max(1, CrackSpecks / walls.Length) : 0;
            foreach (var w in walls)
            {
                if (w == null || !w.TryGetComponent(out BoxCollider2D box) || particles == null) continue;
                var t = box.transform;
                Vector2 c = t.TransformPoint(box.offset);
                Vector2 size = Vector2.Scale(box.size, new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y)));
                for (int i = 0; i < perWall; i++)
                {
                    float y = c.y - size.y * 0.5f + size.y * (i + 0.5f) / perWall;
                    particles.Burst(new Vector2(c.x - size.x * 0.5f, y), 1, 2f, 0.5f, GameJuice.DissolveSeconds, 1f);
                }
            }
            var s = shake != null ? shake() : null;
            if (s != null) s.Kick(CrackShakePx, CrackShakeSeconds);
        }

        void SetPopped(bool popped)
        {
            var label = final != null && final.View != null ? final.View.CountdownLabel : null;
            if (label == null) { CountdownPopped = false; return; }
            var rt = label.rectTransform;
            if (!restKnown) { restPosition = rt.anchoredPosition; restKnown = true; }
            if (popped == CountdownPopped && label.fontSize == (popped ? PopFontSize : EndingView.CountdownFontSize)) return;
            CountdownPopped = popped;
            label.fontSize = popped ? PopFontSize : EndingView.CountdownFontSize;
            rt.anchoredPosition = restPosition + (popped ? new Vector2(0f, PopLiftPx) : Vector2.zero);
        }
    }
}
