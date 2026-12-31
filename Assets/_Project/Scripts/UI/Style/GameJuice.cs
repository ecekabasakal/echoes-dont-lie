using System;
using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using UnityEngine;

namespace Echoes.Style
{
    // Juice (approved 2026-12-17): a small screen shake when the player or an echo dies, pixel specks when an
    // echo dissolves (death or fake-exit vanish) and dust when the player or a replaying echo lands after a
    // fall of at least one tile. Visual only: it reads the player, the echoes and their recordings and
    // changes nothing in them. Nothing fires while Blocked (paused, final room ending).
    // Added 2026-12-28: the player dissolves into specks on death too, a pressed plate puffs PlateSpecks, and
    // a caught lie pulses a white outline around its subject(s) with a small shake and specks ("caught!").
    // Room 3-1: the crash dialog flickers and jolts when CLOSE GAME is touched (CrashDialogGlitch).
    // Room 3-4: countdown pulse, crack specks and shake, corridor footsteps (FinalRoomJuice).
    // 2026-12-29 (Ece: "clearly visible dust"): a small dust puff on every jump too, and landing dust is bigger,
    // denser and lasts longer, more again for a hard landing (a fall higher than a flat jump). See JuiceParticles.Dust.
    public sealed class GameJuice : MonoBehaviour
    {
        public const int PlayerDeathShakePx = 4;
        public const float PlayerDeathShakeSeconds = 0.2f;
        public const int EchoDeathShakePx = 2;
        public const float EchoDeathShakeSeconds = 0.15f;

        public const int DissolveSpecks = 8;
        public const float DissolveSeconds = 0.4f;
        public const float LandingMinFall = 1f;     // tiles
        public const float HardLandingFall = 3.5f;  // tiles: more than a flat jump's apex (about 2.5)
        public const float PlayerDustAlpha = 0.85f;
        // count, start size px, outward speed, upward kick, life s
        public static readonly DustSpec JumpDust = new DustSpec(4, 6, 2f, 0.6f, 0.35f);
        public static readonly DustSpec LandingDust = new DustSpec(6, 6, 3f, 1f, 0.45f);
        public static readonly DustSpec HardLandingDust = new DustSpec(10, 8, 4f, 1.4f, 0.55f);
        public const float PlayerDissolveAlpha = 1f;
        public const int PlateSpecks = 2;
        public const float PlateSpeckSeconds = 0.25f;
        public const float PlateSpeckAlpha = 0.6f;
        public const int LieCaughtShakePx = 2;
        public const float LieCaughtShakeSeconds = 0.15f;
        public const int LieCaughtSpecks = 6;
        public const int LieCaughtMaxOutlines = 6;

        const int MaxTracked = 32;

        PlayerController player;
        EchoSpawner spawner;
        LoopManager loop;
        int lastLoopNumber = -1;
        Func<Camera> camera;
        Func<bool> blocked;

        public JuiceParticles Particles { get; private set; }
        public LiePulse Pulse { get; private set; }
        public int LieCaughtCount { get; private set; }
        public bool HasRoom => room != null;
        public CrashDialogGlitch Glitch { get; private set; }
        public FinalRoomJuice Final { get; private set; }

        // The bound room (for plates and lie subjects).
        LoadedRoom room;
        RoomNarration narration;
        readonly List<Transform> subjectTargets = new List<Transform>(LieCaughtMaxOutlines);
        readonly List<Rect> subjectRects = new List<Rect>(LieCaughtMaxOutlines);

        // Player landing state.
        bool playerWasGrounded = true;
        float playerPeakY;

        // Echo state by active index (echoes are pooled; the Echo reference tells a reused slot apart).
        readonly Echo[] trackedEcho = new Echo[MaxTracked];
        readonly bool[] wasDead = new bool[MaxTracked];
        readonly int[] lastFrame = new int[MaxTracked];

        public void Bind(PlayerController player, LoopManager loop, Func<Camera> camera, Func<bool> blocked)
        {
            Unsubscribe();
            this.player = player;
            this.loop = loop;
            spawner = loop != null ? loop.EchoSpawner : null;
            this.camera = camera;
            this.blocked = blocked;
            if (Particles == null) Particles = JuiceParticles.Create(transform);
            if (Pulse == null) Pulse = LiePulse.Create(transform);
            if (player != null)
            {
                player.Died += OnPlayerDied;
                player.Jumped += OnPlayerJumped;
            }
            if (loop != null)
            {
                loop.Controller.EchoesCleared += OnEchoesCleared;
            }
        }

        void OnDestroy()
        {
            Unsubscribe();
            UnbindRoom();
        }

        void Unsubscribe()
        {
            if (player != null)
            {
                player.Died -= OnPlayerDied;
                player.Jumped -= OnPlayerJumped;
            }
            if (loop != null)
            {
                loop.Controller.EchoesCleared -= OnEchoesCleared;
            }
        }

        // Clear echoes restarts the room from scratch: nothing of the old run stays on screen. A plain new loop
        // clears nothing: a lie caught on a loop's last step must still be seen, and a death's dissolve plays
        // out over the respawn.
        void OnEchoesCleared()
        {
            if (Particles != null) Particles.Clear();
            if (Pulse != null) Pulse.Clear();
            var shake = Shake(false);
            if (shake != null) shake.Stop();
            if (Glitch != null) Glitch.ResetAll();
        }

        void OnCloseTouched()
        {
            if (!IsBlocked && Glitch != null) Glitch.Jolt();
        }

        void OnCloseTouchedByEcho(Echo echo) => OnCloseTouched();


        // A freshly built room (after its narration began). narration may be null (no script).
        public void BindRoom(LoadedRoom loadedRoom, RoomNarration roomNarration)
        {
            UnbindRoom();
            room = loadedRoom;
            narration = roomNarration;
            if (narration != null) narration.LieCaught += OnLieCaught;
            if (room == null) return;
            foreach (var plate in room.Plates) if (plate != null) plate.ActiveChanged += OnPlateChanged;
            foreach (var button in room.CloseButtons)
            {
                if (button == null) continue;
                button.PlayerTouched += OnCloseTouched;
                button.EchoTouched += OnCloseTouchedByEcho;
            }
            Glitch = CrashDialogGlitch.Create(room);
        }

        // The final room (after BindRoom). Dropped with the room.
        public void BindFinal(Echoes.Ending.FinalRoom finalRoom)
        {
            UnbindFinal();
            if (finalRoom == null) return;
            var walls = room != null ? room.CrackedWalls.ToArray() : null;
            Final = new FinalRoomJuice(finalRoom, walls, Particles, () => Shake(true)) { Blocked = () => IsBlocked };
        }

        void UnbindFinal()
        {
            if (Final != null) Final.Dispose();
            Final = null;
        }

        public void UnbindRoom()
        {
            if (narration != null) narration.LieCaught -= OnLieCaught;
            if (room != null)
            {
                foreach (var plate in room.Plates) if (plate != null) plate.ActiveChanged -= OnPlateChanged;
                foreach (var button in room.CloseButtons)
                {
                    if (button == null) continue;
                    button.PlayerTouched -= OnCloseTouched;
                    button.EchoTouched -= OnCloseTouchedByEcho;
                }
            }
            if (Glitch != null) Glitch.ResetAll(); // at rest (it goes with the room)
            Glitch = null;
            UnbindFinal();
            narration = null;
            room = null;
        }

        bool IsBlocked => blocked != null && blocked();

        // Seconds into the current loop by fixed steps (the same moment every loop); -1 when no loop runs.
        public float LoopSeconds => loop != null && loop.Controller.IsRunning && loop.Controller.StepsPerSecond > 0f
            ? loop.Controller.Step / loop.Controller.StepsPerSecond : -1f;

        // Room load: no specks or shake carry over; landing/death tracking starts fresh.
        public void Clear()
        {
            if (Particles != null) Particles.Clear();
            if (Pulse != null) Pulse.Clear();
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
            if (player != null && Particles != null)
                Particles.Burst(player.Position, DissolveSpecks, 2.5f, 1f, DissolveSeconds, PlayerDissolveAlpha);
        }

        void OnPlayerJumped()
        {
            if (IsBlocked || player == null || Particles == null) return;
            var p = player.Position;
            Particles.Dust(new Vector2(p.x, p.y - PlayerController.BodySize.y * 0.5f), PlayerController.BodySize.x * 0.5f,
                JumpDust, PlayerDustAlpha);
        }

        void OnPlateChanged(PressurePlate plate, bool active, bool byPlayer)
        {
            if (!active || IsBlocked || plate == null || Particles == null) return;
            Particles.Burst(plate.TopCenter + new Vector2(0f, JuiceParticles.SpeckSize * 0.5f), PlateSpecks, 1.5f, 0.6f,
                PlateSpeckSeconds, PlateSpeckAlpha, true);
        }

        // RoomNarration.LieCaught: one pulse per caught lie (outline around its subjects, shake, specks). Objects
        // still pulsing are skipped (two lies about one subject caught together pulse once); at most
        // LieCaughtSpecks specks in all.
        void OnLieCaught(NarratorLine lie, int index)
        {
            if (IsBlocked || lie == null) return;
            LieCaughtCount++;
            FindSubjects(room, lie.Subject, subjectTargets, subjectRects);
            for (int i = subjectRects.Count - 1; i >= 0; i--)
                if (Pulse != null && Pulse.IsPulsing(subjectTargets[i]))
                {
                    subjectTargets.RemoveAt(i);
                    subjectRects.RemoveAt(i);
                }
            int n = subjectRects.Count;
            if (n == 0) return;
            for (int i = 0; i < n; i++)
            {
                if (Pulse != null) Pulse.Play(subjectTargets[i], subjectRects[i]);
                int specks = LieCaughtSpecks / n + (i < LieCaughtSpecks % n ? 1 : 0);
                if (Particles != null && specks > 0)
                    Particles.Burst(subjectRects[i].center, specks, 2.5f, 1f, DissolveSeconds, 1f);
            }
            var s = Shake(true);
            if (s != null) s.Kick(LieCaughtShakePx, LieCaughtShakeSeconds);
        }

        // The objects of `room` a lie about `subject` is about, as (transform, world rect of its box), at most
        // LieCaughtMaxOutlines. Plate subjects prefer the plates held right now (the one the echo stands on).
        public static void FindSubjects(LoadedRoom room, string subject, List<Transform> targets, List<Rect> rects)
        {
            targets.Clear();
            rects.Clear();
            if (room == null || subject == null) return;
            switch (subject)
            {
                case LieSubjects.Plate:
                case LieSubjects.ForgedPlate:
                    AddPlates(room, targets, rects);
                    break;
                case LieSubjects.DoorOnePlate:
                    foreach (var d in room.Doors) Add(d, targets, rects);
                    AddPlates(room, targets, rects);
                    break;
                case LieSubjects.Door:
                    foreach (var d in room.Doors) Add(d, targets, rects);
                    break;
                case LieSubjects.StripedFloor:
                case LieSubjects.Spikes:
                    foreach (var h in room.Hazards)
                        if (h != null && LieProbe.SubjectFor(h.Visual) == subject) Add(h, targets, rects);
                    break;
                case LieSubjects.MovingPlatform:
                    foreach (var m in room.Platforms) Add(m, targets, rects);
                    break;
                case LieSubjects.CrashDialog:
                    foreach (var b in room.DialogBlocks) Add(b, targets, rects);
                    break;
                case LieSubjects.WallCrack:
                    foreach (var w in room.CrackedWalls) Add(w, targets, rects);
                    break;
                case LieSubjects.CloseButton:
                    foreach (var c in room.CloseButtons) Add(c, targets, rects);
                    break;
                case LieSubjects.FakeExit:
                    foreach (var e in room.Exits) if (e != null && e.IsFake) Add(e, targets, rects);
                    break;
            }
        }

        static void AddPlates(LoadedRoom room, List<Transform> targets, List<Rect> rects)
        {
            int before = rects.Count;
            foreach (var p in room.Plates) if (p != null && p.IsActive) Add(p, targets, rects);
            if (rects.Count == before) foreach (var p in room.Plates) Add(p, targets, rects);
        }

        // The object's first box (its solid or trigger), even while disabled (an open door).
        static void Add(Component c, List<Transform> targets, List<Rect> rects)
        {
            if (c == null || rects.Count >= LieCaughtMaxOutlines || !c.TryGetComponent(out BoxCollider2D box)) return;
            var t = box.transform;
            Vector2 center = t.TransformPoint(box.offset);
            var scale = t.lossyScale;
            Vector2 size = new Vector2(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y));
            targets.Add(t);
            rects.Add(new Rect(center - size * 0.5f, size));
        }

        void LateUpdate()
        {
            if (Glitch != null) Glitch.Tick(LoopSeconds, Time.deltaTime, IsBlocked);
            if (Final != null) Final.Tick(Time.deltaTime, IsBlocked, player);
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
                Particles.Dust(new Vector2(player.Position.x, y - PlayerController.BodySize.y * 0.5f),
                    PlayerController.BodySize.x * 0.5f, LandingDustFor(playerPeakY - y), PlayerDustAlpha);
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
                if (trackedEcho[i] != echo)
                {
                    trackedEcho[i] = echo;
                    wasDead[i] = echo.IsDead;
                    lastFrame[i] = echo.FrameIndex;
                    continue;
                }
                if (echo.FrameIndex < lastFrame[i])
                {
                    // Rewound to the loop start: frame 0 is the reset, so frames 1.. (a jump buffered at the
                    // spawn) still get their puff.
                    wasDead[i] = echo.IsDead;
                    lastFrame[i] = 0;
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

                // Several fixed steps can pass between two LateUpdates (slow WebGL frames): at most one puff of
                // each kind per window, so a jump right after a landing still puffs.
                bool landed = false, jumped = false;
                for (int f = lastFrame[i] + 1; f <= echo.FrameIndex; f++)
                {
                    if (!landed && LandedAt(echo.Recording, f, out float fall))
                    {
                        landed = true;
                        Particles.Dust(EchoFeetAt(echo, f), echo.BodySize.x * 0.5f, LandingDustFor(fall), alpha);
                    }
                    if (!jumped && JumpedAt(echo.Recording, f))
                    {
                        jumped = true;
                        Particles.Dust(EchoFeetAt(echo, f - 1), echo.BodySize.x * 0.5f, JumpDust, alpha);
                    }
                }
                lastFrame[i] = echo.FrameIndex;
            }
        }

        // Where the echo's feet were on frame f: the recorded position plus a forged echo's step-off (Echo.ReplayStep
        // shifts frame f by the deviation of step f - 1), so a forged echo's dust is under its body, not where
        // the original stood.
        public static Vector2 EchoFeetAt(Echo echo, int f)
        {
            var p = echo.Recording[f].Position;
            if (echo.Forgery != null) p.x += echo.Forgery.OffsetAt(f - 1);
            return new Vector2(p.x, p.y - echo.BodySize.y * 0.5f);
        }

        public static DustSpec LandingDustFor(float fall) => fall >= HardLandingFall ? HardLandingDust : LandingDust;

        // Frame f starts a jump (the recorded player's jump began on that step). Its puff is at the feet of
        // frame f - 1 (still on the floor).
        public static bool JumpedAt(EchoRecording r, int f) =>
            r != null && f > 0 && f < r.Count && (r[f].Events & EchoEvents.JumpPressed) != 0;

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
