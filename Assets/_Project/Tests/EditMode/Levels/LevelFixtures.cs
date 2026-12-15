namespace Echoes.Tests.Levels
{
    // Room texts for parser/loader tests that are not real rooms (Data/Levels is the level designer's).
    static class LevelFixtures
    {
        // A room whose geometry is mostly the fake crash dialog (3-1 style). 24 x 12; the dialog is 15 tiles
        // wide like the concept (600 px at 40 px per tile).
        //   T: title bar (15 x 1 at x 4..18, y 9)
        //   F: frame (sides x 4 and x 18, y 5..8; bottom 15 x 1 at y 4)
        //   R: REPORT 4 x 1 at (10, 5); C: CLOSE GAME 3 x 1 at (15, 5)
        public static readonly string CrashRoom = string.Join("\n",
            "id: crash-fixture",
            "title: Crash Fixture",
            "loop: 12",
            "maxEchoes: 3",
            "---",
            "........................",
            "........................",
            "....TTTTTTTTTTTTTTT.....",
            "....F.............F.....",
            "....F.............F.....",
            "....F.............F.....",
            "....F.....RRRR.CCCF.....",
            "....FFFFFFFFFFFFFFF.....",
            "........................",
            "........................",
            ".P....................X.",
            "########################",
            "---",
            "legend:",
            "# wall",
            "P spawn",
            "X exit",
            "T dialog",
            "F dialog",
            "R report-button",
            "C close-button");

        // A 3-2 style room: one plate holding a door, echo 2 forged to step off the plate at 6.5 s.
        public static readonly string ForgedRoom = string.Join("\n",
            "id: forged-fixture",
            "title: Forged Fixture",
            "loop: 12",
            "maxEchoes: 3",
            "---",
            "..........",
            "......A...",
            ".P.a..A.X.",
            "##########",
            "---",
            "legend:",
            "# wall",
            "P spawn",
            "X exit",
            "a plate",
            "A door",
            "links:",
            "A = a",
            "forged:",
            "echo=2 at=6.5 action=step-off dx=-1");
    }
}
