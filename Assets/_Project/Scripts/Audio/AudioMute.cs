using System;
using UnityEngine;

namespace Echoes.Audio
{
    // Silent test runs: "mute" in the page URL query (WebGL, e.g. index.html?mute) or -echoesMute on the command
    // line (batchmode tests, tools/unity-test.sh) sets the master volume to 0 before the first scene loads.
    public static class AudioMute
    {
        public const string CommandLineArg = "-echoesMute";

        public static bool Requested(string url, string[] args)
        {
            int q = url == null ? -1 : url.IndexOf('?');
            if (q >= 0 && url.IndexOf("mute", q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return args != null && Array.IndexOf(args, CommandLineArg) >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (!Requested(Application.absoluteURL, Environment.GetCommandLineArgs())) return;
            AudioListener.volume = 0f;
            Debug.Log("[Echoes] audio muted");
        }
    }
}
