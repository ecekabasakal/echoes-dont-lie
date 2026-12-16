namespace Echoes.World
{
    // FixedUpdate order inside one physics step. LoopManager (-100) resets the room and moves echoes and
    // platforms first; then hazards kill (a dead echo's collider is off before plates look), plates count
    // live bodies, doors read the plates; PlayerController runs at 0; platforms add their carry last.
    public static class WorldOrder
    {
        public const int Hazards = -70;
        public const int Plates = -60;
        public const int Doors = -50;
        public const int PlatformCarry = 100;
    }
}
