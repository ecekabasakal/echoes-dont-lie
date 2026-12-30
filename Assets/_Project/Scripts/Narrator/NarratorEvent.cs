using System;

namespace Echoes.Narrator
{
    // Reactive narrator events. Each one speaks at most once per room visit, the first time it happens.
    // The first six are the generic ones from Section 4.5; the rest are named room events.
    public enum NarratorEvent
    {
        FirstDeath,          // the player died (not an echo, not the fake exit, not CLOSE GAME)
        FirstEcho,           // a loop ended and became an echo
        EchoDiedOnSafe,      // an echo died while touching a hazard a claim called safe
        EchoSurvivedDeadly,  // a live echo touched a non-lethal hazard a claim called deadly
        LoopLimit,           // the last allowed echo was just created
        RoomCompleted,       // the player reached the real exit
        FakeExitPlayer,      // the player entered a fake exit (the loop ends, room not completed)
        FakeExitEcho,        // an echo entered a fake exit and vanished
        CloseButton,         // the player touched CLOSE GAME (room 3-1)
        ForgedSteppedOff,    // the forged echo stepped off its plate (room 3-2)
        LieCaught,           // a lie of this room was caught (an echo touched its subject)
        Countdown10,         // final room (3-4): 10 s left and the player has not moved
        Countdown5,          // final room (3-4): 5 s left and the player has not moved
        Disobey,             // final room (3-4): the player moved (lines play glitched, then the narrator is gone)
        Obey,                // final room (3-4): the countdown reached 0 without a move
        PlayerOnEcho,        // the player stood on an echo's head
        ChallengeStart,      // a challenge run starts in this room: spoken INSTEAD of the room's first line
        NewRecord,           // final room's script: the challenge summary shows NEW RECORD
    }

    // Zone events ("on zone-<symbol>") and exit events ("on exit-<symbol>") are per legend symbol, not in this
    // enum: RoomScript.ZoneReactive / ExitReactive, RoomNarration.TriggerZone / TriggerExit.
    public static class NarratorEvents
    {
        public static readonly int Count = Enum.GetValues(typeof(NarratorEvent)).Length;

        // Names used in the data file ("on <name>: <text>"), in enum order.
        static readonly string[] names =
        {
            "first-death",
            "first-echo",
            "echo-died-on-safe",
            "echo-survived-deadly",
            "loop-limit",
            "room-completed",
            "fake-exit-player",
            "fake-exit-echo",
            "close-button",
            "forged-stepped-off",
            "lie-caught",
            "countdown-10",
            "countdown-5",
            "disobey",
            "obey",
            "player-on-echo",
            "challenge-start",
            "new-record",
        };

        // "on zone-<symbol>: <text>": the player entered the room's zone <symbol> (legend kind 'zone').
        public const string ZonePrefix = "zone-";

        // "on exit-<symbol>: <text>": the PLAYER left through the room's real exit <symbol> (legend kind 'exit').
        // Spoken instead of room-completed; a room without lines for the exit used speaks room-completed.
        public const string ExitPrefix = "exit-";

        public static string NameOf(NarratorEvent e) => names[(int)e];

        public static bool TryParse(string name, out NarratorEvent e)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] != name) continue;
                e = (NarratorEvent)i;
                return true;
            }
            e = default;
            return false;
        }

        public static string AllNames => string.Join(", ", names);
    }
}
