using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    public class PlayModeSmokeTest
    {
        [UnityTest]
        public IEnumerator PlayModeRunsAFewFrames()
        {
            var go = new GameObject("smoke");
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(go != null);
            Object.Destroy(go);
        }
    }
}
