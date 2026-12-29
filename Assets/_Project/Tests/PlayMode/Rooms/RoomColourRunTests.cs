using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Style;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // The game camera holds one fixed background color per room (RoomPalette, approved 2026-12-26, brighter
    // 2026-12-27): after the 0.5 s fade nothing changes while the room is played (loop ends, deaths, restart), the
    // first room is blue #255CCC and the last room in Data/RoomOrder.txt is red #C02222. Runs through the real
    // GameManager with every room in the play order, so ColorFor(index, count) sees the real count.
    public class RoomColourRunTests
    {
        const string SaveKey = "echoes.tests.roomColour";
        const float TimeoutSeconds = 30f;
        const float AfterFade = BackgroundCycler.FadeSeconds + 0.2f;

        GameObject go, camGo;
        GameManager game;
        SaveData save;

        static List<string> RoomOrderIds() => new List<string>(
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt"))));

        static RoomSource Source(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            if (camGo != null) Object.Destroy(camGo);
            var eventSystem = GameObject.Find("EventSystem");
            if (eventSystem != null) Object.Destroy(eventSystem);
            save?.Clear();
            save?.Exits.ClearAll(); // exits found survive Clear by design
        }

        Color Background => game.GameCamera.backgroundColor;

        static IEnumerator WaitRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        // Samples the background every frame for `seconds` of real time; every sample must equal `expected`.
        IEnumerator AssertHolds(Color expected, float seconds, string when)
        {
            float end = Time.realtimeSinceStartup + seconds;
            int samples = 0;
            while (Time.realtimeSinceStartup < end)
            {
                Assert.AreEqual(expected, Background, $"background changed {when} (sample {samples})");
                Assert.AreEqual(expected, BackgroundCycler.Current, $"BackgroundCycler.Current changed {when}");
                samples++;
                yield return null;
            }
            Assert.Greater(samples, 3, "sampled several frames");
        }

        IEnumerator EndLoop()
        {
            yield return WaitUntil(() => !game.Bridge.InputBlocked
                && game.Loop.Controller.Step >= game.Loop.Controller.MinLoopSteps, "the minimum loop length");
            int loop = game.Loop.LoopNumber;
            game.Bridge.RequestEndLoop();
            yield return WaitUntil(() => game.Loop.LoopNumber > loop, "the loop to end");
        }

        [UnityTest]
        public IEnumerator RoomBackground_IsFixedWhilePlaying_SurvivesRestart_AndTheLastRoomIsRed()
        {
            var ids = RoomOrderIds();
            Assert.Greater(ids.Count, 1, "at least two rooms in the order");
            Assert.AreEqual("1-1", ids[0], "the order starts with 1-1");

            camGo = new GameObject("TestCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;

            save = new SaveData(SaveKey);
            save.Clear();
            var sources = new List<RoomSource>();
            foreach (var id in ids) sources.Add(Source(id));
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            yield return null; // Start
            Assert.AreEqual(ids.Count, game.RoomCount, "every room parsed");
            Assert.AreSame(cam, game.GameCamera);
            Assert.IsNotNull(cam.GetComponent<BackgroundCycler>(), "the game camera has a cycler");

            // Room 1-1: blue after the fade, unchanged over ~2 s of play with loop ends and a death.
            game.LoadRoom(0);
            Color first = RoomPalette.ColorFor(0, ids.Count);
            Assert.AreEqual(new Color32(0x25, 0x5C, 0xCC, 0xFF), (Color32)first, "1-1 is blue #255CCC");
            yield return WaitRealSeconds(AfterFade);
            Assert.AreEqual(first, Background, "1-1 color after the fade");

            yield return AssertHolds(first, 0.6f, "while idle in 1-1");
            yield return EndLoop();
            Assert.AreEqual(first, Background, "after ending a loop");
            yield return AssertHolds(first, 0.5f, "after ending a loop");
            yield return WaitUntil(() => !game.Bridge.InputBlocked
                && game.Loop.Controller.Step >= game.Loop.Controller.MinLoopSteps, "the minimum loop length");
            int loop = game.Loop.LoopNumber;
            game.Player.Kill();
            yield return WaitUntil(() => game.Loop.LoopNumber > loop, "the death to end the loop");
            yield return AssertHolds(first, 0.5f, "after a death");

            // Restart: same room, same color, no fade.
            game.RestartRoom();
            Assert.AreEqual(first, Background, "restart changes nothing (same frame)");
            yield return AssertHolds(first, 0.6f, "after RESTART ROOM");

            // The last room in the order: red #C02222 after the fade.
            int last = ids.Count - 1;
            game.LoadRoom(last);
            yield return null;
            Assert.AreNotEqual(first, Background, "a new room fades rather than staying on the old color");
            yield return WaitRealSeconds(AfterFade);
            Color32 shown = Background;
            Assert.AreEqual(new Color32(0xC0, 0x22, 0x22, 0xFF), shown, $"last room {ids[last]} is red");
            Assert.AreEqual(RoomPalette.ColorFor(last, ids.Count), Background, "last room exact palette color");
            yield return AssertHolds(Background, 0.4f, $"while in {ids[last]}");
        }
    }
}
