# Echoes Don't Lie

A short 2D puzzle-platformer for a university game design course. Every attempt at a room lasts a few seconds; when the loop ends, your attempt comes back as an **echo** that replays exactly what you did. A narrator explains each room's rules — but the narrator lies. Your echoes are the only honest witness.

> Status: **M0 — project setup.** Not playable yet.

## Controls (planned)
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
To be written in M3 (Windows + macOS).

## Docs
- Spec: [`docs/EchoesDontLie.md`](docs/EchoesDontLie.md) · Plan: [`docs/PLAN.md`](docs/PLAN.md)
- [`docs/GDD.md`](docs/GDD.md) · [`docs/DECISIONS.md`](docs/DECISIONS.md) · [`docs/QUESTIONS.md`](docs/QUESTIONS.md) · [`docs/LEVEL_FORMAT.md`](docs/LEVEL_FORMAT.md) · [`docs/NARRATOR_SCRIPT.md`](docs/NARRATOR_SCRIPT.md)

## Credits
- Ece Kabasakal
- Teammate (TBA)

Fonts (from M3): Silkscreen and VT323, SIL Open Font License — license files will be included.

## License
All rights reserved.
