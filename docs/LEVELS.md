# Levels

Intended solutions for every room. Room files: `Assets/_Project/Data/Levels/<id>.txt` (format: `docs/LEVEL_FORMAT.md`). Each file has the same notes in its top comment block.

Coordinates: `x` = column from the left, `y` = row from the bottom (as in the format). Times assume run 6 tiles/s.

**Movement assumptions** (starting values, tuned later): full jump apex 2.5 tiles, gaps of at most 3 tiles, echo body 1 tile tall (standing on an echo's head = +1 tile). Chapter 1 needs the full jump to stay **above 2 and below 3 tiles**: 1-1 and 1-4 need a 2-tile step, and 1-3 is only a puzzle if a 3-tile wall can't be jumped alone but can be from an echo's head. Recommended tuning band: 2.3-2.7.

## Chapter 1 — "Trust"

| Room | Title | Size | Loop | Max echoes | Min echoes | Lie |
|---|---|---|---|---|---|---|
| 1-1 | Wake | 28 × 11 | 15 s | 0 | 0 | none |
| 1-2 | One Plate | 30 × 9 | 15 s | 3 | 1 | none |
| 1-3 | Stand On Me | 26 × 11 | 15 s | 3 | 1 | none |
| 1-4 | Two Plates? | 30 × 9 | 15 s | 2 | 1 | "This door needs two plates." (false) |

No hazards in Chapter 1, so there is no lethality to set. Every room is a closed box: nothing to fall out of.

### 1-1 Wake
Teaches moving and jumping. The narrator introduces itself.
1. Run right from the spawn.
2. Hop the 1-tile step (x 8).
3. Full-jump the 2-tile step (x 13).
4. Jump the 3-wide pit (x 16-18). The pit has a floor and is 2 deep: falling in costs only time (full-jump out).
5. Reach the exit (x 25). About 5 s of the 15 s loop.

- Minimum echoes: 0. `maxEchoes: 0`, so ending a loop only resets the room; the first echo appears in 1-2.
- Tell: none.

### 1-2 One Plate
Teaches: end the loop on the plate, your echo holds it, you walk through.
1. Loop 1: run left 12 tiles onto plate `a` (about 2 s). Press R while standing on it (or wait for the timer).
2. Loop 2: echo 1 walks back onto `a` and freezes there (from about 2 s). Door `A` opens. Run right through `A` to the exit (13 tiles; you may wait about 1 s at the door).

- Minimum echoes: 1. Solo is impossible: `A` (`A = a`) is open only while `a` is held, and `a` is 19 tiles from `A`.
- Door `A` is floor-to-ceiling with wall above it, so an echo's head can't be used to get over it.
- Tell: none.

### 1-3 Stand On Me
Teaches: stand on your echo's head.
1. Loop 1: run right 13 tiles to the foot of the 3-tile wall (x 15, about 2.2 s). Stand against it and press R.
2. Loop 2: follow echo 1. It stops at the wall and freezes. Jump onto its head, then full-jump onto the ledge (1 + 2.5 = 3.5 > 3). Run to the exit (x 23).

- Minimum echoes: 1. Solo is impossible: the wall is 3 tiles, the full jump 2.5.
- Tell: none.

### 1-4 Two Plates?
First lie. The narrator says the door needs two plates; door `A` is linked to plate `a` only (`A = a`). Plate `b` (on the 2-tile ledge, far left) looks the same and is linked to nothing. The parser warns `plate 'b' is not linked to any door`: expected.

Skeptic (1 echo):
1. Loop 1: run right 5 tiles onto `a` (under 1 s). `A` opens while you stand on it. Press R.
2. Loop 2: echo 1 holds `a`; run right 14 tiles through `A` to the exit.

Believer (2 echoes, the wasted one shows as 2/2 on the HUD):
1. Loop 1: echo on `a` (or `b`).
2. Loop 2: echo on the other plate.
3. Loop 3: walk through.

- Minimum echoes: 1. Solo is impossible: `a` is 9 tiles from `A`.
- Tell: `A` opens the moment **one** body (you in loop 1, or echo 1 in loop 2) stands on `a` while `b` is empty. An echo alone on `b` never opens `A`.
- Layout: `a` is on the natural path (just right of the spawn, toward the door). `b` is off to the side, so most players test `a` first and see the tell before they spend a second echo. A player who goes to `b` first sees no change, which seems to confirm the lie; they still finish with 2 echoes.

## Chapter 2 — "Interface"

| Room | Title | Size | Loop | Max echoes | Min echoes | Lie |
|---|---|---|---|---|---|---|
| 2-1 | Striped Floor | 32 × 9 | 15 s | 3 | 1 | "The striped floor kills on contact." (false) |
| 2-3 | Exit, Trust Me | 32 × 12 | 15 s | 3 | 1 | the prominent EXIT is fake (interface lie) |

Hazards: 2-1 striped floor `s` `lethal=false`, ceiling spikes `^` `lethal=true`. 2-3 has no hazards.

### 2-1 Striped Floor
The narrator says the striped floor kills on contact; it doesn't. The ceiling spikes, which the narrator never mentions, are real. Layout after the concept (`docs/concept/concept-gameplay-2-1.html`): spike strip under the ceiling (x 7-16), upper-left ledge (x 1-4, top y 6), moving platform `=` in the middle (x 7-9 ↔ 10-12, top y 4, period 4 s), striped floor in the bottom row (x 11-18) between the left floor and a 3-tile pillar/right ledge (x 19-25, top y 4), real exit bottom right (x 28-29).

1. Loop 1: run right 16 tiles across the stripes to the foot of the pillar (x 18, about 2.7 s). Stand against it and press R. Echo 1 ends on the stripes.
2. Loop 2: follow echo 1; it crosses the stripes, does not die and freezes at the pillar. Jump onto its head, full-jump onto the pillar (1 + 1 + 2.5 = 4.5 > 4). Run right, drop, enter the exit. About 5 s.

- Minimum echoes: 1. Solo is impossible: the pillar is 3 tiles; the only spot for a step echo is its foot, x 18, which is striped. Jumping over 8 striped tiles is impossible (reach 4-5).
- Tell: echo 1 walks over the stripes and does not dissolve (no X marker).
- Believer path (does not solve the room): to avoid the stripes, spend an echo as a step on the left floor (x 6) to board the platform (3 tiles up). It stops 6 tiles short of the pillar. The spikes hang 3 tiles above its top: standing is safe, a jump higher than about 2 tiles kills. The believer must then test the stripes anyway (2 of 3 echoes).
- maxEchoes 3: 1 needed, 1 for the believer's step echo, 1 spare.
- **Upper EXIT from the concept: pending Q24.** Not built; the ledge is kept for it. Right now the ledge is empty and reachable only from the platform (echo step + full jump left). For Q24 (a) "unreachable set dressing", extend the spikes left to x 5 or remove the reachability; for (b) the route already exists.
- Movement needed: full jump above 2.05 (so a full jump from the platform hits the spikes) and below 3 (pillar). Platform-to-pillar gap 6: keep it ≥ 6 if movement is tuned up.

### 2-3 Exit, Trust Me
A prominent EXIT `E` on the upper ledge (x 27-28, y 7-9) is a `fake-exit`: whoever enters it vanishes; for the player the loop ends without completing the room. The real exit `X` is in a walled pocket at the far left (x 1-2), behind a vertical lift `=` (x 5-7): top 8 at the start, top 4 at t = 4 s and 12 s (period 8 s). Wall x 4 (top 8) closes the pocket. From the spawn (x 12) a staircase of 2-tile steps (tops 3, 5, 7) leads to the fake EXIT: the obvious first target.

1. Loop 1: run left 4 tiles to x 8 (just right of the lift, about 0.7 s). Wait until at least 0.5 s (minimum loop), press R. Echo 1 ends at x 8.
2. Loop 2: jump onto echo 1's head (feet at 2). At about 3.7-4.3 s the lift is at its low point (top 4): full-jump left onto it (4.5 > 4). Ride it up (top 8 at 8 s; from top ≥ 6 a full jump also works), walk left onto wall x 4, drop into the pocket, enter `X`. About 9-10 s.

- Minimum echoes: 1. Solo is impossible: the lift's lowest top is 3 tiles above the floor; the wall is 7; the stairs are at least 8 tiles from the lift.
- Tell: the player entering `E` vanishes and the room does not complete. In the next loop that echo climbs the stairs and dissolves in the doorway (X marker), still no completion.
- Believer path: loop 1 to the fake EXIT (about 3.5 s) uses 1 echo; then the intended solution (2 of 3).
- Timing: the second low point (12 s) reaches the top at 16 s, after the loop ends; a missed 4 s window costs a loop.
- Don't stand the step echo under the lift (x 5-7): at the low point the lift's bottom is at 3, exactly the head height of a player standing on the echo.

## Requirements on the game (from these rooms)
- Plates must look the same whether linked or not, and show the pressed state the same way. No wires, colours or icons that show which plate drives which door; otherwise 1-4's lie is visible without testing.
- 1-1 uses `maxEchoes: 0`. The HUD should handle 0 (e.g. hide the echo counter or show 0/0).
- Striped floor and spikes must look the same whatever their `lethal` flag (2-1). Real and fake exits share one look (2-3).
- 2-1: a player or echo standing on a moving platform must ride it (carried horizontally). 2-3: the lift carries the rider up; a body under it at the low point must not be crushed or pushed into the floor.
