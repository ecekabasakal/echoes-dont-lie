using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Tests
{
    // Builds live player/echo bodies for world-object tests (no physics step needed).
    static class WorldTestUtil
    {
        public static Echo MakeEcho(Transform parent, string name = "Echo")
        {
            var echo = new GameObject(name).AddComponent<Echo>();
            echo.transform.SetParent(parent);
            echo.Build(new Vector2(0.8f, 1f), Vector2.zero, 0.1f);
            var recording = new EchoRecording(2);
            recording.TryAdd(new EchoFrame(Vector2.zero, true, EchoAnimState.Idle, EchoEvents.None));
            recording.TryAdd(new EchoFrame(Vector2.zero, true, EchoAnimState.Idle, EchoEvents.None));
            recording.RecordedInLoop = 1;
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            return echo;
        }

        public static Collider2D BodyCollider(Echo echo) => echo.GetComponent<BoxCollider2D>();

        // Awake does not run in EditMode, so this is a plain alive player body on layer Player.
        public static PlayerController MakePlayer(Transform parent)
        {
            var go = new GameObject("Player") { layer = Core.Layers.Player };
            go.transform.SetParent(parent);
            return go.AddComponent<PlayerController>();
        }

        public static Collider2D BodyCollider(PlayerController player) => player.GetComponent<BoxCollider2D>();
    }
}
