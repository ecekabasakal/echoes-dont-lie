using System.Collections.Generic;

namespace Echoes.World
{
    // The bodies standing on one pressure plate. Rebuilt every fixed step from what overlaps the plate
    // (BeginStep, then Add per live body), so a body that leaves, dies or is teleported by a room reset
    // stops counting on the very next step, with no enter/exit bookkeeping to get out of sync.
    public sealed class PlateState
    {
        readonly List<object> bodies;

        public PlateState(int capacity = 8)
        {
            bodies = new List<object>(capacity);
        }

        public int Count => bodies.Count;
        public bool IsActive => bodies.Count > 0;
        public bool WasActive { get; private set; } // value before the last BeginStep
        public bool Changed => IsActive != WasActive;

        public void BeginStep()
        {
            WasActive = IsActive;
            bodies.Clear();
        }

        // Counts a body once per step, however many of its colliders overlap. Returns false for a repeat.
        public bool Add(object body)
        {
            if (body == null || bodies.Contains(body)) return false;
            bodies.Add(body);
            return true;
        }

        public bool Contains(object body) => bodies.Contains(body);

        public void Reset()
        {
            bodies.Clear();
            WasActive = false;
        }
    }
}
