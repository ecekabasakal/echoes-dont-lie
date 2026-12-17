using System;
using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Style
{
    // Juice (approved 2026-12-17): a small screen shake when the player or an echo dies, pixel specks when an
    // echo dissolves (death or fake-exit vanish) and dust when the player or a replaying echo lands after a
    // fall of at least one tile. Visual only: it reads the player, the echoes and their recordings and
    // changes nothing in them. Nothing fires while Blocked (paused, final room ending).
    public sealed class GameJuice : MonoBehaviour
    {
        public const int PlayerDeathShakePx = 4;
        public const float PlayerDeathShakeSeconds = 0.2f;
        public const int EchoDeathShakePx = 2;
        public const float EchoDeathShakeSeconds = 0.15f;

        public const int DissolveSpecks = 8;
        public const float DissolveSeconds = 0.4f;
        public const int LandingSpecks = 3;
        public const float LandingSeconds = 0.3f;
        public const float LandingMinFall = 1f; // tiles
        public const float PlayerLandingAlpha = 0.6f;

        const int MaxTracked = 32;

        PlayerController player;
        EchoSpawner spawner;
        LoopManager loop;
        int lastLoopNumber = -1;
        Func<Camera> camera;
        Func<bool> blocked;

        public JuiceParticles Particles { get; private set; }

        // Player landing state.
        bool playerWasGrounded = true;
        float playerPeakY;

        // Echo state by active index (echoes are pooled; the Echo reference tells a reused slot apart).
        readonly Echo[] trackedEcho = new Echo[MaxTracked];
        readonly bool[] wasDead = new bool[MaxTracked];
        readonly int[] lastFrame = new int[MaxTracked];

        public void Bind(PlayerController player, LoopManager loop, Func<Camera> camera, Func<bool> blocked)
        {
            this.player = player;
            this.loop = loop;
            spawner = loop != null ? loop.EchoSpawner : null;
            this.camera = camera;
            this.blocked = blocked;
            if (Particles == null) Particles = JuiceParticles.Create(transform);
            if (player != null) player.Died += OnPlayerDied;
        }

        void OnDestroy()
        {
            if (player != null) player.Died -= OnPlayerDied;
        }

        bool IsBlocked => blocked != null && blocked();

        // Room load: no specks or shake carry over; landing/death tracking starts fresh.
        public void Clear()
        {
            if (Particles != null) Particles.Clear();
            var shake = Shake(false);
            if (shake != null) shake.Stop();
            Array.Clear(trackedEcho, 0, MaxTracked);
            playerWasGrounded = true;
            lastLoopNumber = -1;
        }

        CameraShake Shake(bool create)
        {
            var cam = camera != null ? camera() : null;
            if (cam == null) return null;
            var s = create ? CameraShake.For(cam) : cam.GetComponent<CameraShake>();
            if (s != null && s.Blocked == null) s.Blocked = blocked;
            return s;
        }

        void OnPlayerDied()
        {
            if (IsBlocked) return;
            var s = Shake(true);
            if (s != null) s.Kick(PlayerDeathShakePx, PlayerDeathShakeSeconds);
        }

        void LateUpdate()
        {
            if (IsBlocked) return;
            WatchPlayer();
            WatchEchoes();
        }

        void WatchPlayer()
        {
            // A new loop teleports the player back to the spawn: that is not a landing.
            int loopNumber = loop != null ? loop.LoopNumber : 0;
            bool newLoop = loopNumber != lastLoopNumber;
            lastLoopNumber = loopNumber;
            if (newLoop || player == null || !player.isActiveAndEnabled || player.IsDead) { playerWasGrounded = true; return; }
            float y = player.Position.y;
            if (!player.IsGrounded)
            {
                if (playerWasGrounded || y > playerPeakY) playerPeakY = y;
                playerWasGrounded = false;
                return;
            }
            if (!playerWasGrounded && playerPeakY - y >= LandingMinFall)
                Land(new Vector2(player.Position.x, y - PlayerController.BodySize.y * 0.5f), PlayerLandingAlpha);
            playerWasGrounded = true;
        }

        public void WatchEchoes()
        {
            if (spawner == null) return;
            int n = Mathf.Min(spawner.ActiveCount, MaxTracked);
            for (int i = 0; i < n; i++)
            {
                var echo = spawner.GetActive(i);
                if (echo == null || echo.Recording == null) continue;
                if (trackedEcho[i] != echo || echo.FrameIndex < lastFrame[i])
                {
                    trackedEcho[i] = echo;
                    wasDead[i] = echo.IsDead;
                    lastFrame[i] = echo.FrameIndex;
                    continue;
                }

                float alpha = EchoAlpha(echo.AgeInLoops);
                if (echo.IsDead && !wasDead[i])
                {
                    Vector2 at = echo.Body != null ? echo.Body.position : (Vector2)echo.transform.position;
                    Particles.Burst(at, DissolveSpecks, 2.5f, 1f, DissolveSeconds, alpha);
                    var s = Shake(true);
                    if (s != null) s.Kick(EchoDeathShakePx, EchoDeathShakeSeconds);
                }
                wasDead[i] = echo.IsDead;
                if (echo.IsDead) { lastFrame[i] = echo.FrameIndex; continue; }

                for (int f = lastFrame[i] + 1; f <= echo.FrameIndex; f++)
                    if (LandedAt(echo.Recording, f, out float _))
                    {
                        var p = echo.TargetPosition;
                        Land(new Vector2(p.x, p.y - echo.BodySize.y * 0.5f), alpha);
                        break;
                    }
                lastFrame[i] = echo.FrameIndex;
            }
        }

        void Land(Vector2 feet, float alpha) =>
            Particles.Burst(feet + new Vector2(0f, JuiceParticles.SpeckSize * 0.5f), LandingSpecks, 2f, 0.8f, LandingSeconds, alpha, true);

        // Echo specks are white at the strength of the echo's look (cheaper than its dither, readable at 4 px).
        public static float EchoAlpha(int ageInLoops) => ageInLoops <= 0 ? 0.7f : ageInLoops == 1 ? 0.55f : 0.4f;

        static bool Airborne(EchoAnimState s) => s == EchoAnimState.Jump || s == EchoAnimState.Fall;

        // Frame f is a landing: airborne at f - 1, grounded at f, after falling at least LandingMinFall from
        // the highest point of that airborne stretch. Pure, so tests can check it on recordings.
        public static bool LandedAt(EchoRecording r, int f, out float fall)
        {
            fall = 0f;
            if (r == null || f <= 0 || f >= r.Count) return false;
            if (Airborne(r[f].AnimState) || !Airborne(r[f - 1].AnimState)) return false;
            float peak = r[f - 1].Position.y;
            for (int k = f - 1; k >= 0 && Airborne(r[k].AnimState); k--) peak = Mathf.Max(peak, r[k].Position.y);
            fall = peak - r[f].Position.y;
            return fall >= LandingMinFall;
        }
    }
}
