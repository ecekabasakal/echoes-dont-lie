# Overnight log — 2026-12-15 → 12-16

Rules: no push, no publishing, no branch deletion, no destructive git; commits on local branches only; questions go to `docs/QUESTIONS.md` and the task is marked blocked.

## Questions waiting for Ece
See `docs/QUESTIONS.md`: Q10c (exact date), Q20 (branch pushes), Q22 (hint wording), Q23 (3-1 CLOSE GAME and echoes), Q24 (2-1 upper EXIT), Q25 (narrator script v2 approval), Q26 (QUIT in the browser), font license check.

## Log

### 21:30 — session start
- Read CLAUDE.md, the spec, PLAN, DECISIONS, QUESTIONS and the status note; checked git (branch `m1/integration` clean; WIP on `feat/memory-lies`; `feat/narrator` and `feat/rooms-ch2` empty).
- Ece's answers 2–5 and the teaching rule were already in DECISIONS (2026-12-14). Re-confirmed them in a 2026-12-15 table. The deadline answer still held the template "[2026-12-21 / exact date]", so Q10c stays open (planning for 12-21).
- Q21 closed: "Style E has no red", so the remaining red-floor mentions in the spec (Sections 3, 4.4, 4.6, 6.3 example) now say striped floor. Section 5 and the narrator draft already did.
- Moved the open items that were only in the status note into QUESTIONS (Q23–Q25).
- Commit `30e355a` on `m1/integration`.

### 21:45 — build #1 checked in a browser
- Served `Builds/WebGL` locally, loaded it in headless Chrome (software WebGL 2), pressed Enter, →, Space, R.
- Result: loads with **no console errors**; title screen OK; room 1-1 renders; the timer runs; R ends the loop (LOOP 02); the bottom HUD line "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE" shows.
- Bug found: the 1-1 hint showed "A/D OR / MOVE" because the built-in UI font has no ← → glyphs. Fixed the text to "A/D OR ARROW KEYS MOVE · SPACE JUMP" (commit `6cc8b91`); build #1 needs a rebuild (queued).
- Noted: QUIT is hidden on the title screen in WebGL by design (`Application.Quit` does nothing in a browser) → Q26.

### 21:50 — agents started (max two at once)
- `gameplay-engineer` on `feat/memory-lies`: finish forged echo (3-2) + crash dialog kinds (3-1). The echo rule for CLOSE GAME stays a switch (Q23).
- `level-designer` on `feat/rooms-ch2`: rooms 2-1 and 2-3. 2-1 is built without the concept's upper EXIT (blocked part: Q24).
