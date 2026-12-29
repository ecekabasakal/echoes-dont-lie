using System.Collections;
using System.IO;
using Echoes.Core;
using Echoes.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // QA (temporary): room 2-3, a player standing on an echo directly under the lift (x 5-7) while the lift
    // reaches its low point (top 4, step 200). Player on the echo head spans y 2-3; the low lift spans y 3-4.
    public class QaLiftOverEchoTests
    {
        const string SaveKey = "echoes.tests.qaLift";
        GameObject go;
        GameManager game;
        SaveData save;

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
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        [UnityTest]
        public IEnumerator PlayerOnEchoUnderLowLift_IsNotCrushedPushedOrTeleported()
        {
            save = new SaveData(SaveKey);
            save.Clear();
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels/2-3.txt");
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new[] { new RoomSource("Levels/2-3.txt", File.ReadAllText(path)) }, save, false);
            go.SetActive(true);
            yield return null;
            game.LoadRoom(0);
            var lift = game.CurrentRoom.Platforms[0];
            var ctrl = game.Loop.Controller;

            // Loop 1: stand under the lift centre (x 6) and end the loop: echo 1 stands there.
            yield return new WaitForFixedUpdate();
            game.Player.ResetTo(new Vector2(6f, 1.5f));
            yield return WaitUntil(() => !game.Bridge.InputBlocked && ctrl.Step >= ctrl.MinLoopSteps + 5, "min loop");
            game.Bridge.RequestEndLoop();
            yield return WaitUntil(() => game.Loop.LoopNumber == 2, "loop 2");
            var echo = game.Loop.EchoSpawner.GetActive(0);
            Assert.IsNotNull(echo);

            // Loop 2: wait until the echo is at x 6, then put the player on its head.
            yield return WaitUntil(() => ctrl.Step >= 60, "step 60");
            Vector2 echoPos = echo.GetComponent<Rigidbody2D>().position;
            Debug.Log($"[QA] echo at {echoPos.x:F3},{echoPos.y:F3} step {ctrl.Step}");
            game.Player.ResetTo(new Vector2(6f, 2.6f));

            float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue;
            float liftMinY = float.MaxValue;
            bool died = false;
            int startLoop = game.Loop.LoopNumber;
            Time.timeScale = 5f;
            while (ctrl.Step < 320 && game.Loop.LoopNumber == startLoop)
            {
                yield return new WaitForFixedUpdate();
                if (ctrl.Step < 70) continue; // let the player land
                var p = game.Player.Position;
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                float ly = lift.GetComponent<Rigidbody2D>().position.y;
                if (ly < liftMinY) liftMinY = ly;
                died |= game.Player.IsDead;
                if (ctrl.Step >= 195 && ctrl.Step <= 205)
                    Debug.Log($"[QA] step {ctrl.Step} player {p.x:F3},{p.y:F3} grounded {game.Player.IsGrounded} lift y {ly:F3}");
            }
            Time.timeScale = 1f;
            Debug.Log($"[QA] steps 70-{ctrl.Step}: player x {minX:F3}..{maxX:F3}, y {minY:F3}..{maxY:F3}, lift min centre y {liftMinY:F3}, died {died}, loop {game.Loop.LoopNumber}");

            Assert.AreEqual(startLoop, game.Loop.LoopNumber, "the loop ended (death or other) while under the lift");
            Assert.IsFalse(died, "the player died under the lift");
            Assert.AreEqual(3.5f, liftMinY, 0.01f, "lift low point centre");
            Assert.That(minX, Is.GreaterThan(5.7f), "pushed sideways (left)");
            Assert.That(maxX, Is.LessThan(6.3f), "pushed sideways (right)");
            Assert.That(minY, Is.GreaterThan(2.4f), "pushed down through the echo head");
            Assert.That(maxY, Is.LessThan(2.6f), "lifted or popped up");
        }
    }
}
