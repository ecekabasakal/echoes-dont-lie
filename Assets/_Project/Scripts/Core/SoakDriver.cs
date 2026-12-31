#if ECHOES_DEMO
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echoes.Core
{
    // Stability test for demo builds only (BuildScript -echoesDemo): when the page URL contains "soak", this plays
    // the game by itself with simulated keys through the normal Input System path: start from the title, then
    // repeatedly walk, jump, end the loop (R), clear echoes (hold C) and jump rooms (PgDn / PgUp). A browser crash
    // shows up as the page loading again. Never in release builds.
    public sealed class SoakDriver : MonoBehaviour
    {
        struct Step { public Key key; public float hold, gap; public Step(Key k, float h, float g) { key = k; hold = h; gap = g; } }

        static readonly Step[] Cycle =
        {
            new Step(Key.RightArrow, 0.7f, 0.05f), new Step(Key.Space, 0.25f, 0.05f), new Step(Key.LeftArrow, 0.3f, 0.05f),
            new Step(Key.R, 0.08f, 0.6f),
        };

        int cycle, step;
        float timer = 8f;   // let the title appear first
        bool started, holding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Application.absoluteURL.Contains("soak")) return;
            var go = new GameObject("SoakDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<SoakDriver>();
            Debug.Log("[Echoes] SOAK mode on");
        }

        // Diagnosis flags in the URL: "nosfx" removes the sound effects, "nojump" never changes rooms.
        static bool NoSfx => Application.absoluteURL.Contains("nosfx");
        static bool NoJump => Application.absoluteURL.Contains("nojump");
        float sfxCheck;

        void Update()
        {
            if (NoSfx && (sfxCheck -= Time.unscaledDeltaTime) <= 0f)
            {
                sfxCheck = 1f;
                foreach (var sfx in FindObjectsByType<Echoes.Audio.GameSfx>()) Destroy(sfx.gameObject); // voices and all
            }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            if (holding) { Release(); return; }

            if (!started) { Press(Key.Enter, 0.1f, 3f); started = true; return; }

            if (step < Cycle.Length) { var s = Cycle[step++]; Press(s.key, s.hold, s.gap); return; }
            step = 0;
            cycle++;
            if (cycle % 6 == 0) { Press(Key.C, 1.3f, 0.3f); return; }
            if (cycle % 10 == 0) { Press(Key.Enter, 0.1f, 1f); return; }   // leaves the title or credits if it lands there
            if (NoJump) { timer = 0.05f; return; }
            if (cycle % 36 == 0) { Press(Key.PageUp, 0.06f, 0.1f); pageUps = 8; return; }
            if (pageUps > 0) { pageUps--; Press(Key.PageUp, 0.06f, 0.1f); return; }
            if (cycle % 4 == 0) { Press(Key.PageDown, 0.08f, 0.5f); return; }
            if (cycle % 30 == 0) Debug.Log($"[Echoes] SOAK cycle {cycle}, {Time.realtimeSinceStartup:0} s");
            timer = 0.05f;
        }

        int pageUps;
        float gapAfter;

        void Press(Key key, float hold, float gap)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) { timer = 1f; return; }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            holding = true; timer = hold; gapAfter = gap;
        }

        void Release()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            holding = false; timer = gapAfter;
        }
    }
}
#endif
