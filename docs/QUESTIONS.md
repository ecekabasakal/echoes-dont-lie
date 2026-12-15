# Open Questions

Questions waiting for Ece's answer. Once answered, each one moves to `DECISIONS.md` with the date and the answer.

## Open now

- **Q10c Exact hand-in date.** Your answer on 2026-12-15 still held the template "[2026-12-21 / exact date]". Planning for 2026-12-21; please confirm or give the exact date.
- **Q20 Branch pushes.** May the lead push new branches for PRs without asking each time (still asking before GitHub Pages publishing and anything destructive)?
- **Q22 Hint wording.** The content is decided (Move, Jump, R, hold C). Build #1 uses placeholder text: 1-1 "A/D OR ARROW KEYS MOVE · SPACE JUMP" (the ← → glyphs do not render in the built-in font), 1-2 "STAND ON THE PLATE, THEN PRESS R. YOUR ECHO STAYS.", 1-3 "JUMP ON YOUR ECHO'S HEAD", and an always-visible HUD line "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE". Change anything after the playtest?

- **Q23 3-1 CLOSE GAME and echoes** (blocks the crash-dialog lie bookkeeping in 3-1). If touching CLOSE GAME resets the room, does that loop become an echo, and does the echo reset the room again when it replays the touch? Options: (a) echoes cannot press it, and the lie counts as caught when an echo stands on it (recommended: simple, and it still gives a tell); (b) echoes press it too, so the room resets when the echo touches it; (c) touching it ends the loop with no echo. **Also:** CLOSE GAME is a platform (spec 5); today standing on top of it counts as touching it and resets the room. Should only touching its sides/bottom count (recommended: then it stays a usable platform, and the reset is a surprise you trigger by walking into it), or any contact?
- **Q24 2-1 upper EXIT** (blocks room 2-1's final layout). The concept's 2-1 shows an EXIT on an upper ledge. Proposal: an unreachable fake exit as set dressing, not a claim and not counted. Options: (a) unreachable set dressing (recommended); (b) reachable fake exit, like 2-3 (it would repeat 2-3's lie); (c) remove it.
- **Q25 Narrator script v2** (branch `docs/narrator-draft`) needs your approval, plus its questions Q-a (1-4 caught rule), Q-c (title-screen lie uncounted), Q-d (3-1 extra claim "Do not touch the error."), Q-e (3-2 subject timing). Lines go in as draft until approved.
- **Q26 QUIT on the title screen in the browser.** The title has QUIT in the desktop (macOS) build, but the WebGL build hides it, because a browser page cannot close itself (`Application.Quit` does nothing there). Options: (a) hide it in WebGL (current, recommended: no dead button); (b) show it in WebGL and have it go back to a "you can close this tab" screen.

## Open, not blocking yet

- **Font license check** (Silkscreen, VT323, OFL) together with Ece, by Dec 16.
