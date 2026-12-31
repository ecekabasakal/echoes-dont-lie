#if UNITY_EDITOR || ECHOES_DEMO
using Echoes.Core;
using NUnit.Framework;

namespace Echoes.Tests
{
    // AutoplayDriver.ParseUrl: only a whole "autoplay" query parameter turns the demo autoplayer on; fast only for
    // exactly "autoplay=fast".
    public class AutoplayUrlTests
    {
        [TestCase("http://127.0.0.1:8766/index.html?mute&autoplay", true, false)]
        [TestCase("http://127.0.0.1:8766/index.html?autoplay&mute", true, false)]
        [TestCase("http://127.0.0.1:8766/index.html?mute&autoplay=fast", true, true)]
        [TestCase("http://127.0.0.1:8766/index.html?autoplay=fast#top", true, true)]
        [TestCase("http://127.0.0.1:8766/index.html?autoplay=1", true, false)]
        [TestCase("http://127.0.0.1:8766/index.html?autoplay=faster", true, false)]
        [TestCase("http://127.0.0.1:8766/index.html?mute", false, false)]
        [TestCase("http://127.0.0.1:8766/index.html?noautoplay", false, false)]
        [TestCase("http://127.0.0.1:8766/index.html?mute&autoplayer=fast", false, false)]
        [TestCase("https://example.org/autoplay/index.html?mute", false, false)]
        [TestCase("https://example.org/index.html#autoplay", false, false)]
        [TestCase("", false, false)]
        [TestCase(null, false, false)]
        public void Parse(string url, bool on, bool fast)
        {
            Assert.AreEqual(on, AutoplayDriver.ParseUrl(url, out bool isFast));
            Assert.AreEqual(fast, isFast);
        }
    }
}
#endif
