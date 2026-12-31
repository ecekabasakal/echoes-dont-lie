namespace Echoes.Core
{
    // Physics layers. ProjectSetup (Tools/Echoes/Setup Project) writes the names into the TagManager
    // and applies CollisionMatrix below to the 2D physics settings.
    //
    // 2D collision matrix between our layers (x = collide, . = ignore):
    //
    //              Player  Echo  EchoHead  World  Hazard  Trigger
    //   Player       x      .       x        x      x       x
    //   Echo                .       .        x      x       x
    //   EchoHead                    .        .      .       .
    //   World                                x      x       .
    //   Hazard                                      x       .
    //   Trigger                                             .
    //
    // - Player vs Echo: ignored, so the player walks through echoes sideways.
    // - Player vs EchoHead: collides, but only from above: PlayerController ignores each head while the
    //   player's feet are below its top (one-way, Section 4.3), so the player can only stand on an echo's head.
    // - Echo bodies are kinematic replays: they never touch each other or other heads, but they overlap
    //   World / Hazard / Trigger so plates, hazards and exits react to them like to the player.
    // - EchoHead only exists for the player to stand on; it must not press plates or touch hazards.
    // - World vs Trigger is ignored so moving platforms never press plates (plates react to bodies only).
    // Pairs with Unity's built-in layers (Default etc.) are left untouched.
    public static class Layers
    {
        public const int Player = 8;
        public const int Echo = 9;
        public const int EchoHead = 10;
        public const int World = 11;
        public const int Hazard = 12;
        public const int Trigger = 13;

        public const string PlayerName = "Player";
        public const string EchoName = "Echo";
        public const string EchoHeadName = "EchoHead";
        public const string WorldName = "World";
        public const string HazardName = "Hazard";
        public const string TriggerName = "Trigger";

        public static readonly (int index, string name)[] All =
        {
            (Player, PlayerName),
            (Echo, EchoName),
            (EchoHead, EchoHeadName),
            (World, WorldName),
            (Hazard, HazardName),
            (Trigger, TriggerName),
        };

        // Every pair of our layers, listed once. Must match the table above.
        public static readonly (int a, int b, bool collide)[] CollisionMatrix =
        {
            (Player, Player, true),
            (Player, Echo, false),
            (Player, EchoHead, true),
            (Player, World, true),
            (Player, Hazard, true),
            (Player, Trigger, true),

            (Echo, Echo, false),
            (Echo, EchoHead, false),
            (Echo, World, true),
            (Echo, Hazard, true),
            (Echo, Trigger, true),

            (EchoHead, EchoHead, false),
            (EchoHead, World, false),
            (EchoHead, Hazard, false),
            (EchoHead, Trigger, false),

            (World, World, true),
            (World, Hazard, true),
            (World, Trigger, false),

            (Hazard, Hazard, true),
            (Hazard, Trigger, false),

            (Trigger, Trigger, false),
        };
    }
}
