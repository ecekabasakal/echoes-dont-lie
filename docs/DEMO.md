# Demo — Echoes Don't Lie

First written for the progress demo (2026-12-17); updated for the final build. What changed since then: [What's new since the progress demo](#whats-new-since-the-progress-demo).

## How to open the game
- **Published build (GitHub Pages):** https://ecekabasakal.github.io/echoes-dont-lie/ — the release build. Works in Safari and Chrome on a Mac. Click once into the game first (browsers start sound only after a click).
- **Local demo build with room jumps** (the release build has none, on purpose): in Terminal
  ```
  cd ~/Projects/echoes-dont-lie
  tools/demo-local.sh            # opens Safari; or: tools/demo-local.sh "Google Chrome"
  ```
  Then **PgDn / PgUp** jump to the next / previous room from anywhere in the game (on a MacBook keyboard: **fn + ↓ / fn + ↑**); not in challenge mode. Bottom-left shows "DEV: PgUp/PgDn room". Stop the server with Ctrl+C.
- **Demo-build URL flags** (demo builds only; the release build ignores them), added to the local address, e.g. `http://localhost:8000/?autoplay`:
  - `?autoplay` plays a whole challenge run by itself (CHALLENGE must be unlocked first: finish the game once). `?autoplay=fast` does the same and holds F wherever the routes wait, so the run is faster.
  - `?soak` is a stability test: the game plays itself (walk, jump, R, hold C, room jumps) until the page is closed.
- **Offline backup:** `Builds/EchoesDontLie-macOS.zip`: unzip, right-click the app → Open (it is not signed).

Controls: A/D or ←/→ move · Space jump · **R** end the loop (your run becomes an echo) · **hold C** clear echoes · **hold F** fast-forward 3x (only while standing still) · Esc pause · Enter skips the narrator's line. Gamepad: right shoulder = F, East button = skip.

## The 3–5 minute path (local demo build)
Room order: 1-1 → 1-2 → 1-3 → 1-4 → 2-1 → 2-3 → 3-1 → 3-2 → 3-4. Start the game (NEW TEST), then use PgDn.

1. **1-2 One Plate (≈30 s)** — the core idea. Walk left onto the plate (against the wall) and press **R**: your run becomes an echo that stands on the plate and holds the door open while you walk through. The narrator: *"That is you, a moment ago. It repeats you exactly."*
2. **2-1 Striped Floor — the narrator lies (≈60 s)** — PgDn ×3. The narrator: *"The striped floor kills on contact."* Loop 1: run right across the stripes to the pillar, press R. Loop 2: the echo walks over the stripes and **doesn't die** — the lie is caught. Jump on its head, onto the pillar, to exit X. The real danger, the ceiling spikes, was never mentioned. (Second route: never touch the stripes, ride the platform to exit O top left.)
3. **2-3 Exit, Trust Me — the fake exit (≈45 s)** — PgDn. The big EXIT sign up on the right has no light over it: walk in and you vanish, the room doesn't complete. Next loop your echo walks in and dissolves there. The two real exits (lit) are on the far left: on the block (step on your echo, ride the lift) or in the pocket below (an echo on the plate by the fake EXIT opens the door).
4. **3-1 The Crash — the fake crash (≈45 s)** — PgDn. The game seems to crash: an error dialog appears *inside the room*. The narrator: *"Touch CLOSE GAME. It is the only way out now."* Touching it only resets the room. The dialog is a platform: an echo standing on the error's title bar is the step to exit X.
5. **3-4 Do Nothing — the final choice (≈60 s)** — PgDn ×2 (past 3-2 Forged). *"THIS TIME, DO NOTHING. JUST WAIT."* with a 15 s countdown.
   - **Obey** (do nothing): you become one more echo; the screen fills with echoes. Credits and "You caught X of Y lies." with EXITS FOUND.
   - **Disobey** (move): the narrator's text glitches and disappears, the cracked wall on the right gives way; walk out into the light.
   - Show one, then **PLAY AGAIN** or **TITLE**, or PgUp + PgDn to reload the room and show the other.
6. **Challenge mode (optional, ≈2 min to show)** — after an ending, CHALLENGE is on the title screen. Start it and show the run timer in the HUD, or let `?autoplay=fast` play a run and show the summary.

Optional if there is time: **3-2 Forged** — an echo that does *not* do what you did (it steps off the plate). The narrator: *"Every echo does exactly what you did."*

## Done
- 9 rooms in 3 chapters plus the final room; every room after the tutorials has two real exits with two different echo plans, each tested by automated playthroughs with real input.
- Narrator with typed lines and 6 lies (striped floor, fake exit, fake crash ×2, forged echo, two plates); lies are counted only when an echo tests them; summary "You caught X of Y lies." with EXITS FOUND.
- Two endings (obey / disobey), credits, PLAY AGAIN / TITLE, title screen with CONTINUE, CHALLENGE and RESET PROGRESS, pause menu.
- Challenge mode (time trial with run timer, best time and room times).
- Style E "1-bit memory": dithered echoes by age, human pixel figure, one background colour per room (blue → violet → magenta → red as the game gets harder), lamp, fake crash dialog, pixel fonts (Silkscreen, VT323, OFL).
- Generated sound effects for every event, all synthesized in code; list in `docs/CREDITS.md`.
- WebGL release build on GitHub Pages (Safari and Chrome), macOS backup build.

## What's new since the progress demo
- **Two real exits** in every room except the tutorials 1-1 and 1-2 (X and O), each reached by its own echo plan; a lit lamp over real exits, a dark one over 2-3's fake EXIT; a narrator line per exit. The end screen shows **EXITS FOUND x/14**, counted across all runs. Echo limits tightened so each exit needs its own plan: 2-1 max 1, 3-2 max 2.
- **Livelier rooms:** more shape and height, bolder ceiling details (never a ledge), new narrator lines at key spots, a spike pit and sliding platform on the climb to 2-3's fake EXIT; 1-1's pit has real spikes and a true warning.
- **Fast-forward:** hold F (gamepad right shoulder) for 3x while standing still, with a VHS-style look; narrator lines keep normal speed.
- **Skip a narrator line:** Enter / gamepad East.
- **PLAY AGAIN / TITLE** after both endings and on the end-of-demo screen.
- **Challenge mode:** unlocked by finishing the game once. A time trial over the same rooms with a run timer in the HUD; pause menu RESUME / RESTART ROOM / RESTART RUN / QUIT TO TITLE; summary with total time, BEST, NEW RECORD, room times, lies and EXITS FOUND; two new narrator lines (*"Again? Fine. This time I am counting the seconds."* and *"A new record. Your past self is slower than you now."*).
- **RESET PROGRESS** on the title screen (with a confirmation, NO is the default): clears the saved run, exits found, the challenge unlock and the best time.
- **Losing focus pauses the game** (switching tabs or windows).
- Juice: dust on jump and land, door and plate animations, screen shake on death, a pulse when a lie is caught.

| Challenge summary | Run timer in the HUD (2-3) |
|---|---|
| ![Challenge summary](preview/challenge-summary.png) | ![Challenge HUD](preview/challenge-hud.png) |

## Still open
- Final hand-in: date to be confirmed.
