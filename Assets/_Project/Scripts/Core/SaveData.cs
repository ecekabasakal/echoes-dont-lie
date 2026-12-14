using UnityEngine;

namespace Echoes.Core
{
    // Progress save: the id of the room to continue at. PlayerPrefs works in WebGL (IndexedDB) and desktop.
    // Saved when a room starts, so CONTINUE resumes the room the player was in. After the last available
    // room it keeps pointing at that room.
    public sealed class SaveData
    {
        public const string DefaultKey = "echoes.currentRoom";

        public static readonly SaveData Default = new SaveData(DefaultKey);

        readonly string key;

        public SaveData(string prefsKey)
        {
            key = prefsKey;
        }

        public bool HasSave => !string.IsNullOrEmpty(CurrentRoomId);

        public string CurrentRoomId => PlayerPrefs.GetString(key, "");

        public void SaveRoom(string roomId)
        {
            if (string.IsNullOrEmpty(roomId) || CurrentRoomId == roomId) return;
            PlayerPrefs.SetString(key, roomId);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
