using System.Collections;
using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Narrator zone lines ("on zone-<symbol>") and player-on-echo through the real Game setup, with real physics:
    // the player entering a zone speaks its line once, an echo standing in it never does; standing on an echo's
    // head speaks player-on-echo once.
    public class ZoneAndOnEchoRunTests
    {
        const string SaveKey = "echoes.tests.zoneRun";
        const float TimeoutSeconds = 30f;

        const string Room = @"id: zr
title: Zone Run
loop: 60
maxEchoes: 2
narrator: Narrator_ZR
---
################
#..............#
#..............#
#.P.....ZZ....X#
################
---
legend:
# wall
P spawn
X exit
Z zone
";

        const string Script = @"
[Narrator_ZR]
on zone-Z: Zone.
on player-on-echo: On you.
";

        GameObject go;
        GameManager game;
        SaveData save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new List<RoomSource> { new RoomSource("zr", Room) }, save, false);
            go.SetActive(true);
            game.ConfigureNarrator(Script);
            yield return null; // Start
            game.LoadRoom(0);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");
            Assert.IsNotNull(game.Narrator.Room);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            var eventSystem = GameObject.Find("EventSystem");
            if (eventSystem != null) Object.Destroy(eventSystem);
            save?.Clear();
            save?.Exits.ClearAll(); // exits found survive Clear by design
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        static IEnumerator Steps(int n)
        {
            for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate();
        }

        // An echo standing still at `center` (world), outside the loop's spawner (a one-frame recording).
        Echo FrozenEcho(Vector2 center)
        {
            var recording = new EchoRecording(1);
            recording.TryAdd(new EchoFrame(center, true, EchoAnimState.Idle, EchoEvents.None));
            var echo = new GameObject("TestEcho").AddComponent<Echo>();
            echo.transform.SetParent(go.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, PlayerLoopBridge.EchoHeadHeight);
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            return echo;
        }

        // Floor top of the room (row y = 1 starts at world y = 1 relative to the root).
        Vector2 OnFloor(float x) => (Vector2)game.CurrentRoom.Root.TransformPoint(new Vector3(x, 1f + PlayerController.BodySize.y * 0.5f + 0.01f, 0f));

        [UnityTest]
        public IEnumerator EchoInTheZone_SaysNothing_PlayerEnteringSpeaksItsLineOnce()
        {
            var zone = game.CurrentRoom.Zones[0];
            var room = game.Narrator.Room;

            var echo = FrozenEcho(OnFloor(zone.transform.localPosition.x));
            yield return Steps(10);
            Assert.IsTrue(zone.Trigger.IsTouching(echo.GetComponent<BoxCollider2D>()), "the echo really stands in the zone");
            Assert.IsFalse(room.HasFiredZone('Z'), "an echo entering a zone never speaks");

            game.Player.ResetTo(OnFloor(zone.transform.localPosition.x + 0.5f));
            yield return WaitUntil(() => room.HasFiredZone('Z'), "the player to enter the zone");
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the line to start");
            Assert.AreEqual("Zone.", game.Narrator.Queue.Current.Text);

            // Out and in again: nothing more.
            game.Player.ResetTo(LevelLoader.SpawnPosition(game.CurrentRoom.Definition) + (Vector2)game.CurrentRoom.Root.position);
            yield return Steps(10);
            Assert.IsFalse(zone.Trigger.IsTouching(game.Player.GetComponent<BoxCollider2D>()), "left the zone");
            game.Player.ResetTo(OnFloor(zone.transform.localPosition.x));
            yield return Steps(10);
            Assert.IsTrue(zone.Trigger.IsTouching(game.Player.GetComponent<BoxCollider2D>()), "back in the zone");
            Assert.AreEqual(0, game.Narrator.Queue.PendingCount, "spoken once per visit");
            Assert.AreEqual("Zone.", game.Narrator.Queue.Current.Text);
        }

        [UnityTest]
        public IEnumerator StandingOnAnEcho_SpeaksPlayerOnEchoOnce()
        {
            var room = game.Narrator.Room;
            FrozenEcho(OnFloor(4.5f));
            yield return Steps(10);
            Assert.IsFalse(room.HasFired(NarratorEvent.PlayerOnEcho), "standing next to it is not on it");

            game.Player.ResetTo(OnFloor(4.5f) + new Vector2(0f, 1.6f));
            yield return WaitUntil(() => game.Player.IsOnEcho, "the player to land on the echo's head");
            yield return Steps(2);
            Assert.IsTrue(room.HasFired(NarratorEvent.PlayerOnEcho));
            yield return WaitUntil(() => game.Narrator.Queue.Current != null, "the line to start");
            Assert.AreEqual("On you.", game.Narrator.Queue.Current.Text);

            // Off and on again: nothing more.
            game.Player.ResetTo(OnFloor(11.5f));
            yield return Steps(10);
            Assert.IsFalse(game.Player.IsOnEcho);
            game.Player.ResetTo(OnFloor(4.5f) + new Vector2(0f, 1.6f));
            yield return WaitUntil(() => game.Player.IsOnEcho, "the player to land on the echo's head again");
            yield return Steps(5);
            Assert.AreEqual(0, game.Narrator.Queue.PendingCount, "spoken once per visit");
            Assert.AreEqual("On you.", game.Narrator.Queue.Current.Text);
        }
    }
}
