using System;
using System.Collections.Generic;

namespace Echoes.Core
{
    // Room order logic (pure C#): which room comes next, when the demo ends, where CONTINUE starts.
    public sealed class RoomSequence
    {
        public const int EndOfDemo = -1;

        readonly List<string> ids;

        public RoomSequence(IEnumerable<string> roomIds)
        {
            if (roomIds == null) throw new ArgumentNullException(nameof(roomIds));
            ids = new List<string>(roomIds);
        }

        public int Count => ids.Count;
        public string IdAt(int index) => ids[index];
        public int IndexOf(string id) => id == null ? -1 : ids.IndexOf(id);

        // Index of the room after `index`, or EndOfDemo after the last available room.
        public int Next(int index) => index >= 0 && index + 1 < ids.Count ? index + 1 : EndOfDemo;

        // Room to start at for CONTINUE: the saved room if it still exists, otherwise the first room.
        public int ContinueIndex(string savedRoomId)
        {
            int i = IndexOf(savedRoomId);
            return i >= 0 ? i : 0;
        }
    }
}
