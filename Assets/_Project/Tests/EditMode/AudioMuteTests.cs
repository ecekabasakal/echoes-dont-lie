using Echoes.Audio;
using NUnit.Framework;
using UnityEngine;

// Every test run is silent (tools/unity-test.sh also passes -echoesMute).
[SetUpFixture]
public class SilentEditModeTests
{
    [OneTimeSetUp] public void Mute() => AudioListener.volume = 0f;
}

namespace Echoes.Tests.Audio
{
    public class AudioMuteTests
    {
        [TestCase("https://x.github.io/echoes-dont-lie/?mute", true)]
        [TestCase("http://localhost:8000/index.html?soak&mute", true)]
        [TestCase("http://localhost:8000/", false)]
        [TestCase("http://mute.example/", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void Url(string url, bool muted) => Assert.AreEqual(muted, AudioMute.Requested(url, new string[0]));

        [Test]
        public void CommandLine()
        {
            Assert.IsTrue(AudioMute.Requested("", new[] { "Unity", "-batchmode", AudioMute.CommandLineArg }));
            Assert.IsFalse(AudioMute.Requested("", new[] { "Unity", "-batchmode" }));
        }
    }
}
