# Echoes Don't Lie

A short 2D puzzle-platformer for a university game design course. Every attempt at a room lasts a few seconds; when the loop ends, your attempt comes back as an **echo** that replays exactly what you did. A narrator explains each room's rules — but the narrator lies. Your echoes are the only honest witness.

**Play in the browser: https://ecekabasakal.github.io/echoes-dont-lie/** (Safari or Chrome on a Mac; click into the game once so sound can start). Offline backup: macOS build `EchoesDontLie-macOS.zip` (unzip, right-click the app → Open; it is not signed).

> Status: **in development** (progress demo 2026-12-17; final hand-in date to be confirmed). All 9 rooms, both endings and the challenge mode are playable.

## How to play
- Reach an exit in each room. Each attempt (a **loop**) lasts a few seconds. Most rooms have **two real exits** (each needs its own plan); the end screen shows **EXITS FOUND x/14**, counted across all your runs.
- When a loop ends, your attempt comes back as an **echo** that repeats exactly what you did. Echoes press plates, hold doors open, and you can stand on their heads.
- Press **R** to end a loop early and record an echo. Hold **C** for 1 second to clear all echoes and restart the room. Hold **F** while standing still to fast-forward (3x).
- The narrator lies. Send an echo to test what it tells you.
- After either ending: **PLAY AGAIN** or **TITLE**. Losing focus (switching tabs or windows) pauses the game.
- **RESET PROGRESS** on the title screen (with a confirmation) clears the saved run, the exits found, the challenge unlock and the best time, so the game can be shown fresh.

## Challenge mode
Finish the game once to unlock **CHALLENGE** on the title screen: a time trial through the same rooms, with the same rules, echo limits and exits (either exit counts). The run time shows in the HUD; it runs from the start of 1-1 until an ending starts, minus pauses (so fast-forward helps), and keeps running through R, C and RESTART ROOM. Rooms don't wait for the narrator. Pause menu: RESUME / RESTART ROOM / RESTART RUN / QUIT TO TITLE. The summary shows the total time, your BEST (NEW RECORD when you beat it), this run's room times, the lies caught and EXITS FOUND. A challenge run never touches your saved game (CONTINUE).

![Challenge summary](docs/preview/challenge-summary.png)

## Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A/D or ←/→ | Left stick / D-pad |
| Jump | Space / W / ↑ | South button |
| End loop (record echo) | R | West button |
| Clear echoes | C (hold 1 s) | North button (hold) |
| Fast-forward 3x (only while standing still) | F (hold) | Right shoulder (hold) |
| Pause | Esc | Start |
| Skip the narrator's line | Enter / Numpad Enter | East button |

## Requirements
- Unity **6000.6.9f1** (exactly this version), via Unity Hub
- Git + Git LFS (`git lfs install` once per machine)

## Getting started
1. `git clone https://github.com/ecekabasakal/echoes-dont-lie.git`
2. Unity Hub → **Add** → select the cloned folder → open with 6000.6.9f1.
3. If rendering looks wrong, run **Tools → Echoes → Setup Project**.

## Running tests
- In the editor: **Window → General → Test Runner**.
- From the terminal (macOS): `tools/unity-test.sh EditMode` and `tools/unity-test.sh PlayMode`.

## Building
Main target: WebGL (played in the browser, published on GitHub Pages). Backup: macOS.
- In the editor: **Tools → Echoes → Build → WebGL** (or **macOS**).
- From the terminal (close the editor first; only one Unity process can open the project):
  ```
  <Unity> -batchmode -quit -projectPath . -executeMethod Echoes.EditorTools.BuildScript.BuildWebGL
  <Unity> -batchmode -quit -projectPath . -executeMethod Echoes.EditorTools.BuildScript.BuildMacOS
  ```
  `<Unity>` is `/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity` on macOS. Add `-echoesDev` for a development build.
- Output (not in git): `Builds/WebGL`, `Builds/macOS/EchoesDontLie.app`. The release WebGL build is Gzip-compressed with the decompression fallback on, so it works on GitHub Pages.

## Playing a local WebGL build
Browsers won't run a WebGL build from `file://`. Serve the folder and open it:
```
python3 -m http.server 8000 --directory Builds/WebGL
```
Then open http://localhost:8000. Click the game once so it gets keyboard focus.

## Known issues
- Every WebGL build reports **0 errors and 2 warnings**. Both warnings come from Unity's own emscripten link step, not from the game's code, and settings cannot remove them (accepted 2026-12-28, Q36):
  1. a `#warning` about Firefox in Unity's bundled `lib_webgpu.js` (Unity always links its WebGPU library, even with WebGL2 only);
  2. a notice that the exported `$stackTrace` symbol is deprecated.

## Docs
- Spec: [`docs/EchoesDontLie.md`](docs/EchoesDontLie.md) · Plan: [`docs/PLAN.md`](docs/PLAN.md)
- [`docs/GDD.md`](docs/GDD.md) · [`docs/LEVELS.md`](docs/LEVELS.md) · [`docs/DEMO.md`](docs/DEMO.md) · [`docs/CREDITS.md`](docs/CREDITS.md) · [`docs/DECISIONS.md`](docs/DECISIONS.md) · [`docs/QUESTIONS.md`](docs/QUESTIONS.md) · [`docs/LEVEL_FORMAT.md`](docs/LEVEL_FORMAT.md) · [`docs/NARRATOR_SCRIPT.md`](docs/NARRATOR_SCRIPT.md)

## Credits
- Ece Kabasakal

Sound effects: every sound is synthesized in code for this project (`Assets/_Project/Scripts/Audio/`); no third-party audio. Full list of sounds and assets: [`docs/CREDITS.md`](docs/CREDITS.md).

Fonts: [Silkscreen](https://github.com/googlefonts/silkscreen) (Copyright 2001 The Silkscreen Project Authors) and [VT323](https://github.com/google/fonts/tree/main/ofl/vt323) (Copyright 2011 The VT323 Project Authors), both under the SIL Open Font License 1.1. License texts: [`Assets/_Project/Art/Fonts/`](Assets/_Project/Art/Fonts/).

## License
All rights reserved.
