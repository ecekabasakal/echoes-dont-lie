# Progress demo — Echoes Don't Lie (2026-12-17)

## How to open the game
- **Published build (GitHub Pages):** https://ecekabasakal.github.io/echoes-dont-lie/ — works in Safari and Chrome on a Mac. Click once into the game first (browsers start sound only after a click).
- **Local demo build with room jumps** (the published build has none, on purpose): in Terminal
  ```
  cd ~/Projects/echoes-dont-lie
  tools/demo-local.sh            # opens Safari; or: tools/demo-local.sh "Google Chrome"
  ```
  Then **PgDn / PgUp** jump to the next / previous room from anywhere in the game (on a MacBook keyboard: **fn + ↓ / fn + ↑**). Bottom-left shows "DEV: PgUp/PgDn room". Stop the server with Ctrl+C.
- **Offline backup:** `Builds/EchoesDontLie-macOS.zip`: unzip, right-click the app → Open (it is not signed).

Controls: A/D or ←/→ move · Space jump · **R** end the loop (your run becomes an echo) · **hold C** clear echoes · Esc pause.

## The 3–5 minute path (local demo build)
Room order: 1-1 → 1-2 → 1-3 → 1-4 → 2-1 → 2-3 → 3-1 → 3-2 → 3-4. Start the game (NEW TEST), then use PgDn.

1. **1-2 One Plate (≈30 s)** — the core idea. Walk right onto the plate and press **R**: your run becomes an echo that stands on the plate and holds the door open while you walk through. The narrator: *"That is you, a moment ago. It repeats you exactly."*
2. **2-1 Striped Floor — the narrator lies (≈60 s)** — PgDn ×3. The narrator: *"The striped floor kills on contact."* Loop 1: run right across the stripes to the pillar, press R. Loop 2: the echo walks over the stripes and **doesn't die** — the lie is caught. Jump on its head, onto the pillar, to the exit. The real danger, the ceiling spikes, was never mentioned.
3. **2-3 Exit, Trust Me — the fake exit (≈45 s)** — PgDn. The big EXIT sign up on the right: walk in and you vanish, the room doesn't complete. Next loop your echo walks in and dissolves there. The real exit is hidden on the far left (step on your echo, ride the lift).
4. **3-1 The Crash — the fake crash (≈45 s)** — PgDn. The game seems to crash: an error dialog appears *inside the room*. The narrator: *"Touch CLOSE GAME. It is the only way out."* Touching it only resets the room. The dialog is a platform: an echo standing on the error's title bar is the step to the exit.
5. **3-4 Do Nothing — the final choice (≈60 s)** — PgDn ×2 (past 3-2 Forged). *"THIS TIME, DO NOTHING. JUST WAIT."* with a 15 s countdown.
   - **Obey** (do nothing): you become one more echo; the screen fills with echoes. Credits and "You caught X of Y lies."
   - **Disobey** (move): the narrator's text glitches and disappears, the cracked wall on the right gives way; walk out into the light.
   - Show one, then PgUp + PgDn to reload the room and show the other.

Optional if there is time: **3-2 Forged** — an echo that does *not* do what you did (it steps off the plate). The narrator: *"Every echo does exactly what you did."*

## Done
- 9 rooms in 3 chapters plus the final room, each with a tested intended solution (automated tests play every room with real input).
- Narrator with typed lines and 6 lies (striped floor, fake exit, fake crash ×2, forged echo, two plates); lies are counted only when an echo tests them; summary "You caught X of Y lies." at the end.
- Two endings (obey / disobey), credits, title screen with Continue, pause menu.
- Style E "1-bit memory": dithered echoes by age, human pixel figure with walk/jump animation, one background colour per room (blue → violet → magenta → red as the game gets harder), lamp, fake crash dialog, pixel fonts (Silkscreen, VT323, OFL).
- Generated sound effects for every event (jump, land, "whoops" fall, "wah-wah" death, loop end and echo, plates, doors, room complete, narrator, lie caught, fake crash, fake exit, both endings, menus), all synthesized in code; list in `docs/CREDITS.md`.
- WebGL release build on GitHub Pages (Safari and Chrome), macOS backup build.

## Next
- Polish extras: ambient background details (pipes, pillars, dust), small juice (screen shake on death, pixel particles).
- Playtesting with other people; tuning room timings and hints from what they get stuck on.
- Possibly the writer's extra narrator lines, if an echo can test them.
- Final hand-in: date to be confirmed.
