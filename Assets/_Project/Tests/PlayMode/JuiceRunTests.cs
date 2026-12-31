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
    // Juice through the real Game setup (2026-12-28): the player dissolves into specks on death, and the game
    // binds the room's juice (plates, lie pulse) on load.
    public class JuiceRunTests
    {
        const string SaveKey = "echoes.tests.juiceRun";
        const float TimeoutSeconds = 30f;

        GameObject go, camGo;
        GameManager game;
        SaveData save;

        static RoomSource Source(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        IEnumerator StartGame(string id)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            if (Camera.main == null)
            {
                camGo = new GameObject("JuiceRunCamera") { tag = "MainCamera" };
                camGo.AddComponent<Camera>();
            }
            game.Configure(new List<RoomSource> { Source(id) }, save, false);
            go.SetActive(true);
            yield return null; // Start
            game.LoadRoom(0);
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
            save?.Exits.ClearAll();
            save?.Challenge.ClearAll(); // finishing a normal run unlocks challenge mode
        }

        [UnityTest]
        public IEnumerator PlayerDeath_DissolvesIntoSpecks_AndShakes()
        {
            yield return StartGame("1-2");
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while ((game.Bridge.InputBlocked || game.Loop.Controller.Step < game.Loop.Controller.MinLoopSteps)
                   && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(game.Juice.HasRoom, "the room's juice is bound on load");

            game.Juice.Particles.Clear();
            var at = game.Player.Position;
            game.Player.Kill();
            Assert.AreEqual(GameJuice.DissolveSpecks, game.Juice.Particles.ActiveCount);
            var shake = game.GameCamera.GetComponent<CameraShake>();
            Assert.IsNotNull(shake);
            Assert.IsTrue(shake.IsShaking, "the 4 px death shake still plays");

            int shown = 0;
            foreach (var s in game.Juice.Particles.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!s.enabled) continue;
                shown++;
                Assert.Less(Vector2.Distance(s.transform.position, at), 0.5f, "specks start where the player died");
                Assert.AreEqual(GameJuice.PlayerDissolveAlpha, s.color.a, 1e-3f);
            }
            Assert.AreEqual(GameJuice.DissolveSpecks, shown);
        }
    }
}
