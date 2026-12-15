using UnityEngine;

namespace Echoes.Core
{
    // Progress save: the id of the room to continue at, plus the narrator's lie bookkeeping (told / caught,
    // Narrator.LieLedger serialized), so CONTINUE keeps "You caught X of Y lies." PlayerPrefs works in WebGL
    // (IndexedDB) and desktop. The room is saved when a room starts, so CONTINUE resumes the room the player
    // was in. After the last available room it keeps pointing at that room. Clear() (NEW TEST) clears both.
    public sealed class SaveData
    {
        public const string DefaultKey = "echoes.currentRoom";
        public const string LiesSuffix = ".lies";

        public static readonly SaveData Default = new SaveData(DefaultKey);

        readonly string key;
        readonly string liesKey;

        public SaveData(string prefsKey)
        {
            key = prefsKey;
            liesKey = prefsKey + LiesSuffix;
        }

        public bool HasSave => !string.IsNullOrEmpty(CurrentRoomId);

        public string CurrentRoomId => PlayerPrefs.GetString(key, "");

        public void SaveRoom(string roomId)
        {
            if (string.IsNullOrEmpty(roomId) || CurrentRoomId == roomId) return;
            PlayerPrefs.SetString(key, roomId);
            PlayerPrefs.Save();
        }

        public string Lies => PlayerPrefs.GetString(liesKey, "");

        public void SaveLies(string serialized)
        {
            serialized = serialized ?? "";
            if (Lies == serialized) return;
            PlayerPrefs.SetString(liesKey, serialized);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(liesKey);
            PlayerPrefs.Save();
        }
    }
}
