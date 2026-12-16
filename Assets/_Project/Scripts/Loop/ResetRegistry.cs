using System;
using System.Collections.Generic;
using Echoes.Core;

namespace Echoes.Loop
{
    // Everything that returns to its start state when a loop begins (player, plates, doors, platforms).
    public sealed class ResetRegistry
    {
        readonly List<IResettable> items = new List<IResettable>(64);

        public int Count => items.Count;

        // Returns false if already registered (each object is reset once per loop).
        public bool Register(IResettable item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (items.Contains(item)) return false;
            items.Add(item);
            return true;
        }

        public bool Unregister(IResettable item) => item != null && items.Remove(item);

        public void ResetAll()
        {
            for (int i = 0; i < items.Count; i++) items[i].ResetToLoopStart();
        }
    }
}
