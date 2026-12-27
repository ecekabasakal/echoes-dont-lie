using NUnit.Framework;
using UnityEngine;

// Every PlayMode test run is silent (tools/unity-test.sh also passes -echoesMute).
[SetUpFixture]
public class SilentPlayModeTests
{
    [OneTimeSetUp] public void Mute() => AudioListener.volume = 0f;
}
