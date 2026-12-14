using Echoes.Levels;

namespace Echoes.World
{
    // AND / OR over a door's linked plates (docs/LEVEL_FORMAT.md Section 5).
    // A door with no linked plates stays closed (the validator rejects such rooms anyway).
    public static class DoorLogicEvaluator
    {
        public static bool IsOpen(DoorLogic logic, int activePlates, int linkedPlates)
        {
            if (linkedPlates <= 0 || activePlates <= 0) return false;
            return logic == DoorLogic.Or || activePlates >= linkedPlates;
        }
    }
}
