using System;

namespace Echoes.Narrator
{
    // The room objects a claim can be about. A lie is caught when a live echo touches its subject
    // (decision Q17, 2026-12-14). How each one is detected:
    //   plate                          an echo stands on any pressure plate (PlateState)
    //   door-one-plate                 a door is open by its plates while only one plate in the room is held,
    //                                  and a live echo is on that plate (room 1-4: "needs two plates"; DECISIONS
    //                                  2026-12-16 Q25 add.). An echo alone on an unlinked plate catches nothing.
    //   striped-floor, spikes          an echo overlaps a hazard of that look (its hitbox)
    //   door, crash-dialog, wall-crack,
    //   moving-platform                an echo overlaps or touches the object (box + TouchMargin)
    //   fake-exit                      an echo enters a fake exit (Exit.EchoVanished)
    //   close-button                   CloseButton.EchoTouched (rule for echoes still open, Q23)
    //   forged-plate                   ForgedEchoModifier.LeftPlateCovered (room 3-2: another echo stands on
    //                                  the plate the forged echo left)
    //   exit                           never caught (only true claims use it)
    public static class LieSubjects
    {
        public const string Exit = "exit";
        public const string FakeExit = "fake-exit";
        public const string Door = "door";
        public const string Plate = "plate";
        public const string DoorOnePlate = "door-one-plate";
        public const string StripedFloor = "striped-floor";
        public const string Spikes = "spikes";
        public const string MovingPlatform = "moving-platform";
        public const string CrashDialog = "crash-dialog";
        public const string CloseButton = "close-button";
        public const string WallCrack = "wall-crack";
        public const string ForgedPlate = "forged-plate";

        static readonly string[] all =
        {
            Exit, FakeExit, Door, Plate, DoorOnePlate, StripedFloor, Spikes, MovingPlatform, CrashDialog, CloseButton, WallCrack,
            ForgedPlate,
        };

        public static bool IsKnown(string subject) => Array.IndexOf(all, subject) >= 0;

        public static bool IsHazard(string subject) => subject == StripedFloor || subject == Spikes;

        public static string AllNames => string.Join(", ", all);
    }
}
