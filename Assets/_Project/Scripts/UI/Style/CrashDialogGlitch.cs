using System.Collections.Generic;
using Echoes.Levels;
using UnityEngine;

namespace Echoes.Style
{
    // Room 3-1 juice (approved 2026-12-28): the fake crash dialog glitches. Visual only: it moves the dialog's
    // drawn children (frame and button visuals, labels, CrashDialogLook's title and body), never a transform that
    // carries a collider, so nothing solid ever moves.
    //  - Flicker: every FlickerInterval seconds of loop time, for FlickerSeconds (about 2 frames at 60 Hz), the
    //    WHOLE dialog shifts by the next entry of Pattern: 1-2 ref px sideways, or 1 px down (a dropped scanline).
    //    Every part moves the same way, so nothing hints which part is solid. Loop time = the loop's fixed step
    //    count / its step rate, so it lands at the same moment of every loop at any frame rate (and restarts with
    //    each loop: R, a death, clear echoes).
    //  - Jolt: when CLOSE GAME is touched, a 1 px sideways jolt (+1 then -1, JoltSeconds in all, render time) on
    //    its own offset (added to the flicker; no camera shake). It survives the loop restart the touch causes.
    // While blocked (pause, ending, end screen) or paused (dt 0) everything sits at rest. Owned by GameJuice.
    public sealed class CrashDialogGlitch : MonoBehaviour
    {
        public const float FlickerInterval = 3.5f;
        public const float FlickerSeconds = 1f / 30f;
        public const float JoltSeconds = 1f / 30f;
        public const float PixelsPerUnit = 40f;

        // Offsets in reference px, one per flicker in turn.
        public static readonly Vector2Int[] Pattern =
        {
            new Vector2Int(1, 0), new Vector2Int(-2, 0), new Vector2Int(0, -1), new Vector2Int(2, 0), new Vector2Int(-1, 0),
        };

        readonly List<Transform> targets = new List<Transform>(32);
        readonly List<Vector3> rest = new List<Vector3>(32);
        float joltElapsed = float.MaxValue; // since the last Jolt (render time)
        int lastFlicker = -1;
        Vector2Int written;

        public int TargetCount => targets.Count;
        public int FlickerCount { get; private set; }
        public Vector2Int OffsetPx { get; private set; }

        public static CrashDialogGlitch Create(LoadedRoom room)
        {
            if (room == null || room.Root == null || (room.DialogBlocks.Count == 0 && room.CloseButtons.Count == 0)) return null;
            var go = new GameObject("CrashDialogGlitch");
            go.transform.SetParent(room.Root, false);
            var g = go.AddComponent<CrashDialogGlitch>();
            foreach (var b in room.DialogBlocks) if (b != null) g.AddChildren(b.transform);
            foreach (var c in room.CloseButtons) if (c != null) g.AddChildren(c.transform);
            var look = room.Root.Find("CrashDialogLook");
            if (look != null) g.Add(look);
            return g;
        }

        // The object's direct children without colliders (the drawn parts; the touch trigger stays put).
        void AddChildren(Transform t)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                if (c.GetComponentInChildren<Collider2D>(true) == null) Add(c);
            }
        }

        void Add(Transform t)
        {
            targets.Add(t);
            rest.Add(t.localPosition);
        }

        // Clear echoes / room change: no jolt carries over; at rest.
        public void ResetAll()
        {
            joltElapsed = float.MaxValue;
            lastFlicker = -1;
            OffsetPx = Vector2Int.zero;
            Write();
        }

        public void Jolt() => joltElapsed = 0f;

        // Which flicker (0, 1, ...) shows at `loopTime` seconds, or -1 for none. Pure: the same every loop.
        public static int FlickerAt(float loopTime)
        {
            if (!(loopTime >= FlickerInterval)) return -1;
            int k = Mathf.FloorToInt(loopTime / FlickerInterval + 1e-4f);
            return loopTime - k * FlickerInterval < FlickerSeconds - 1e-5f ? k - 1 : -1;
        }

        // One rendered frame. `loopTime` = seconds into the current loop by fixed steps (< 0: no loop running).
        // Blocked or paused (dt 0): at rest.
        public void Tick(float loopTime, float dt, bool blocked)
        {
            if (blocked || dt <= 0f)
            {
                OffsetPx = Vector2Int.zero;
                Write();
                return;
            }
            int f = FlickerAt(loopTime);
            if (f >= 0 && f != lastFlicker) FlickerCount++;
            lastFlicker = f;
            var o = f >= 0 ? Pattern[f % Pattern.Length] : Vector2Int.zero;
            if (joltElapsed < JoltSeconds - 1e-5f)
            {
                o.x += joltElapsed < JoltSeconds * 0.5f - 1e-5f ? 1 : -1;
                joltElapsed += dt;
            }
            OffsetPx = o;
            Write();
        }

        void Write()
        {
            if (OffsetPx == written) return;
            written = OffsetPx;
            var d = new Vector3(OffsetPx.x / PixelsPerUnit, OffsetPx.y / PixelsPerUnit, 0f);
            for (int i = 0; i < targets.Count; i++)
                if (targets[i] != null) targets[i].localPosition = rest[i] + d;
        }
    }
}
