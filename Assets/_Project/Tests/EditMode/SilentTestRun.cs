using NUnit.Framework;
using UnityEngine;

// Every test in this assembly runs muted: nothing is played aloud on the test machine. No namespace, so NUnit
// applies it to the whole assembly (once, before the first test).
[SetUpFixture]
public class SilentTestRun
{
    [OneTimeSetUp]
    public void MuteAudio() => AudioListener.volume = 0f;
}
