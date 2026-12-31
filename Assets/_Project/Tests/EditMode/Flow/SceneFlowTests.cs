using System.Collections.Generic;
using Echoes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    // SceneFlow: NEW TEST / PLAY AGAIN load the Game scene as a new run, CONTINUE as a resumed one, TITLE the Boot
    // scene at normal speed. Scene loads go to LoadSceneOverride here, so nothing is loaded.
    public class SceneFlowTests
    {
        readonly List<string> loaded = new List<string>();

        [SetUp]
        public void SetUp()
        {
            loaded.Clear();
            SceneFlow.LoadSceneOverride = loaded.Add;
        }

        [TearDown]
        public void TearDown()
        {
            SceneFlow.Continue(); // back to the default start mode
            SceneFlow.LoadSceneOverride = null;
            Time.timeScale = 1f;
        }

        [Test]
        public void StartNewGame_LoadsTheGameScene_AsANewRun()
        {
            SceneFlow.StartNewGame();
            CollectionAssert.AreEqual(new[] { SceneFlow.GameScene }, loaded);
            Assert.AreEqual(SceneFlow.StartMode.NewGame, SceneFlow.PendingStart);
        }

        [Test]
        public void Continue_LoadsTheGameScene_AsAResumedRun()
        {
            SceneFlow.StartNewGame();
            SceneFlow.Continue();
            CollectionAssert.AreEqual(new[] { SceneFlow.GameScene, SceneFlow.GameScene }, loaded);
            Assert.AreEqual(SceneFlow.StartMode.Continue, SceneFlow.PendingStart);
        }

        [Test]
        public void LoadTitle_LoadsTheBootScene_AtNormalSpeed()
        {
            Time.timeScale = 0f;
            SceneFlow.LoadTitle();
            CollectionAssert.AreEqual(new[] { SceneFlow.BootScene }, loaded);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
