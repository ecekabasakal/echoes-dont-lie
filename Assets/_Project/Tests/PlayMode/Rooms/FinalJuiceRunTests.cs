using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Room 3-4 juice through the real Game setup (2026-12-28): countdown pulse on the last 5 s, crack specks and
    // shake on disobey, footstep specks in the corridor; stops on pause, starts fresh on restart.
    public class FinalJuiceRunTests
    {
        const string SaveKey = "echoes.tests.finalJuiceRun";
        const float TimeoutSeconds = 40f;

        GameObject go, camGo;
        GameManager game;
        SaveData save;

        IEnumerator StartGame()
        {
            save = new SaveData(SaveKey);
            save.Clear();
            if (Camera.main == null)
            {
                camGo = new GameObject("FinalJuiceCamera") { tag = "MainCamera" };
                camGo.AddComponent<Camera>().orthographic = true;
            }
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels/3-4.txt");
            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(new List<RoomSource> { new RoomSource("Levels/3-4.txt", File.ReadAllText(path)) }, save, false);
            go.SetActive(true);
            yield return null;
            game.LoadRoom(0);
            Assert.IsNotNull(game.Final);
            Assert.IsNotNull(game.Juice.Final, "the final room's juice is bound");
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

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        void SetPaused(bool value) =>
            typeof(GameManager).GetMethod("SetPaused", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, new object[] { value });

        [UnityTest]
        public IEnumerator Countdown_PulsesOnTheLastFiveDigits_AndPauseStopsIt()
        {
            yield return StartGame();
            var juice = game.Juice.Final;
            var final = game.Final;
            Time.timeScale = 4f; // the countdown runs on fixed steps: same story, sooner
            yield return WaitUntil(() => final.Choice.WholeSecondsLeft == 6, "6 s left");
            Assert.AreEqual(0, juice.PulseCount, "no pulse before the last 5 s");
            var label = final.View.CountdownLabel;
            var rest = label.rectTransform.anchoredPosition;
            Assert.AreEqual(EndingView.CountdownFontSize, label.fontSize);

            yield return WaitUntil(() => juice.PulseCount == 1, "the 5");
            Assert.AreEqual("5", final.View.CountdownText);
            Assert.AreEqual(FinalRoomJuice.PopFontSize, label.fontSize, "the 5 pops");
            Assert.AreEqual(Vector3.one, label.rectTransform.localScale, "never a fractional scale");
            var lifted = label.rectTransform.anchoredPosition - rest;
            Assert.AreEqual(new Vector2(0f, FinalRoomJuice.PopLiftPx), lifted, "centred, whole px");
            Assert.That(label.rectTransform.rect.height, Is.GreaterThanOrEqualTo(FinalRoomJuice.PopFontSize + 8f), "nothing cut off");

            SetPaused(true);
            yield return null;
            Assert.AreEqual(EndingView.CountdownFontSize, label.fontSize, "paused: at rest");
            Assert.AreEqual(rest, label.rectTransform.anchoredPosition);
            SetPaused(false);
            Time.timeScale = 4f;

            yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Obeyed, "the obey");
            Assert.AreEqual(5, juice.PulseCount, "5, 4, 3, 2, 1: once each");
            yield return null;
            Assert.AreEqual(EndingView.CountdownFontSize, label.fontSize, "the ending: at rest");
            Assert.AreEqual(rest, label.rectTransform.anchoredPosition);
            Assert.AreEqual(Vector3.one, label.rectTransform.localScale);
        }

        [UnityTest]
        public IEnumerator Disobey_CrackSpecksAndShake_CorridorFootsteps_RestartStartsFresh()
        {
            yield return StartGame();
            var final = game.Final;
            yield return WaitUntil(() => final.Choice.Armed, "the move detector to arm");
            game.Juice.Particles.Clear();
            game.Player.ResetTo(game.Player.Position + new Vector2(1f, 0f)); // disobey
            yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Disobeyed, "the move");
            Assert.GreaterOrEqual(game.Juice.Particles.ActiveCount, FinalRoomJuice.CrackSpecks, "specks along the crack");
            var shake = game.GameCamera.GetComponent<CameraShake>();
            Assert.IsNotNull(shake);
            Assert.IsTrue(shake.IsShaking);

            // Walk the corridor along its floor (real physics), as FinalRoomRunTests does.
            var juice = game.Juice.Final;
            float y = game.Player.Position.y;
            game.Player.ResetTo(new Vector2(final.CorridorStartX + 0.5f, y));
            var body = game.Player.GetComponent<Rigidbody2D>();
            float deadline = Time.time + 3f;
            while (game.Player.Position.x < final.CorridorStartX + 5f && Time.time < deadline)
            {
                body.linearVelocity = new Vector2(game.Player.Tuning.moveSpeed, body.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }
            yield return null;
            Assert.That(juice.FootstepCount, Is.InRange(3, 5), "about one speck per tile walked");

            game.RestartRoom();
            yield return null;
            Assert.AreNotSame(juice, game.Juice.Final, "a restart starts fresh");
            Assert.AreEqual(0, game.Juice.Final.PulseCount);
            Assert.AreEqual(0, game.Juice.Final.FootstepCount);
            Assert.AreEqual(0, game.Juice.Particles.ActiveCount, "nothing carries over");
        }
    }
}
