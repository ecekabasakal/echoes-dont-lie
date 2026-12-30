using System;

namespace Echoes.Core
{
    // The challenge run's clock (decision 2026-12-30, Q41), pure C#: real time minus paused time, so fast-forward
    // makes a run faster. Starts with the run (room 1-1 begins), stops the moment an ending starts in 3-4; room
    // restarts and C don't stop or reset it. Every tick also goes to the room being played (its split), so the
    // splits always add up to the total. GameManager ticks it once per frame with the real time since the last
    // tick (Time.realtimeSinceStartupAsDouble differences). Sums are kept in double, so a long run doesn't drift
    // (float sums of frame deltas are off by about 0.1 s after 10 minutes); read as float. No allocations after
    // construction.
    public sealed class RunClock
    {
        readonly double[] splits;
        double total;

        public RunClock(int roomCount)
        {
            splits = new double[Math.Max(0, roomCount)];
        }

        public bool Running { get; private set; }
        public bool Stopped { get; private set; }
        public float TotalSeconds => (float)total;
        public int RoomCount => splits.Length;
        public int CurrentRoom { get; private set; } = -1;

        public float SplitSeconds(int room) => room >= 0 && room < splits.Length ? (float)splits[room] : 0f;

        // A new run: everything back to 0, running, in `room`.
        public void Start(int room)
        {
            Array.Clear(splits, 0, splits.Length);
            total = 0.0;
            CurrentRoom = room;
            Running = true;
            Stopped = false;
        }

        // The room being played from now on (the next room loaded; a restart keeps the same room).
        public void EnterRoom(int room)
        {
            if (Running) CurrentRoom = room;
        }

        // Once per frame: unscaled seconds since the last frame; nothing counts while paused.
        public void Tick(double realSeconds, bool paused)
        {
            if (!Running || paused || !(realSeconds > 0.0)) return;
            total += realSeconds;
            if (CurrentRoom >= 0 && CurrentRoom < splits.Length) splits[CurrentRoom] += realSeconds;
        }

        // The ending started: the time is final.
        public void Stop()
        {
            if (!Running) return;
            Running = false;
            Stopped = true;
        }

        // Run times as shown (m:ss.cc, the summary and the HUD's RunTimerView) and as saved: whole centiseconds,
        // rounded down, so what is shown is what is compared. The 1e-3 centisecond lets a float that is just under
        // a whole centisecond (0.29f is 0.28999999) count as it reads.
        public static int Centiseconds(float seconds) => seconds > 0f ? (int)Math.Floor(seconds * 100.0 + 1e-3) : 0;

        public static string Format(float seconds) => FormatCentiseconds(Centiseconds(seconds));

        public static string FormatCentiseconds(int centiseconds)
        {
            if (centiseconds < 0) centiseconds = 0;
            int minutes = centiseconds / 6000;
            int rest = centiseconds % 6000;
            return minutes + ":" + (rest / 100).ToString("00") + "." + (rest % 100).ToString("00");
        }
    }
}
