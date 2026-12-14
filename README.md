# Echoes Don't Lie

A short 2D puzzle-platformer for a university game design course. Every attempt at a room lasts a few seconds; when the loop ends, your attempt comes back as an **echo** that replays exactly what you did. A narrator explains each room's rules — but the narrator lies. Your echoes are the only honest witness.

> Status: **in development** (hand-in planned for 2026-12-21). Not playable yet.

## How to play
- Reach the exit of each room. Each attempt (a **loop**) lasts a few seconds.
- When a loop ends, your attempt comes back as an **echo** that repeats exactly what you did. Echoes press plates, hold doors open, and you can stand on their heads.
- Press **R** to end a loop early and record an echo. Hold **C** for 1 second to clear all echoes and restart the room.
- The narrator lies. Send an echo to test what it tells you.

## Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A/D or ←/→ | Left stick / D-pad |
| Jump | Space / W / ↑ | South button |
| End loop (record echo) | R | West button |
| Clear echoes | C (hold 1 s) | North button (hold) |
| Pause | Esc | Start |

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
Main target: WebGL (played in the browser, published on GitHub Pages). Backup: macOS. Build steps will be written with the first build.

## Docs
- Spec: [`docs/EchoesDontLie.md`](docs/EchoesDontLie.md) · Plan: [`docs/PLAN.md`](docs/PLAN.md)
- [`docs/GDD.md`](docs/GDD.md) · [`docs/DECISIONS.md`](docs/DECISIONS.md) · [`docs/QUESTIONS.md`](docs/QUESTIONS.md) · [`docs/LEVEL_FORMAT.md`](docs/LEVEL_FORMAT.md) · [`docs/NARRATOR_SCRIPT.md`](docs/NARRATOR_SCRIPT.md)

## Credits
- Ece Kabasakal

Fonts (from M3): Silkscreen and VT323, SIL Open Font License — license files will be included.

## License
All rights reserved.
