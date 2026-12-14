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

## Requirements on the game (from these rooms)
- Plates must look the same whether linked or not, and show the pressed state the same way. No wires, colours or icons that show which plate drives which door; otherwise 1-4's lie is visible without testing.
- 1-1 uses `maxEchoes: 0`. The HUD should handle 0 (e.g. hide the echo counter or show 0/0).
