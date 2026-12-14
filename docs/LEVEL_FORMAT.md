# Level Format

Reference for room files (`Assets/_Project/Data/Levels/*.txt`). Parser: `Echoes.Levels.LevelParser`, checks: `LevelValidator`, data: `LevelDefinition` (all in `Assets/_Project/Scripts/Levels/`). Tests: `Assets/_Project/Tests/EditMode/Levels/`.

**Rule that will not change:** every hazard declares its lethality explicitly (`lethal=true` or `lethal=false`). Lethality is never inferred from how a hazard looks. A hazard without it is a parse error.

## 1. File layout

```
<header>          key: value lines
---
<grid>            ASCII rows, all the same width
---
<blocks>          legend: (required), links: (if there are doors), forged: (M2)
```

- Text is UTF-8; `\n` or `\r\n` line endings both work.
- Lines starting with `//` are comments, allowed in the header and in the blocks (not inside the grid). Blank lines are ignored outside the grid.
- A line that is exactly `---` (spaces around it are ignored) separates the parts.

## 2. Header

| Key | Required | Type | Default | Meaning |
|---|---|---|---|---|
| `id` | yes | text | | Room id, e.g. `2-1`. Shown in error messages. |
| `title` | yes | text | | Room title, e.g. `Red Floor`. May contain `:`. |
| `loop` | no | seconds (number, `.` decimal) | `15` | Real loop length. Must be > 0. |
| `maxEchoes` | no | whole number | `4` | Echo limit. `0` or more. |
| `narrator` | no | text | none | Narrator script id, e.g. `Narrator_2_1`. |
| `displayedLoop` | no | seconds | none (HUD shows `loop`) | **Interface lie (M2, room 2-2):** the loop length the HUD timer pretends. Must be > 0. |
| `hint` | no, **repeatable** | text | none | On-screen hint shown near the top of the room (control teaching in Chapter 1). Each `hint:` line is one line of text, in file order. May contain `:`. |

- Two hint lines: `hint: A/D OR ←/→ MOVE` then `hint: SPACE: JUMP` on the next line.
- Keys are **case-sensitive**. An unknown key (typo) is an error that lists the valid keys. A key set twice is an error, except `hint` (each `hint:` adds a line).
- New features add new keys; existing files keep working because every new key is optional.

## 3. Grid

- 1 character = 1 tile = 1 world unit. All rows must have the same width (trailing spaces are trimmed; spaces or tabs inside a row are an error).
- `.` is always an empty tile and can't be redefined. Every other character must be declared in `legend:`.
- No blank lines or comments inside the grid. A row can't be exactly `---`.
- **Coordinates** (in `LevelDefinition` and the game): `x` = column from the left (0 = first column), `y` = row counted **from the bottom** (0 = last grid row), y up. Error messages use file line/column instead (1-based).

How symbols become objects:

| Kind | Placement rule |
|---|---|
| `wall` | Any shape; each cell is a solid tile. |
| `spawn` | Each cell is one spawn. The room must have **exactly one**. |
| `exit`, `fake-exit`, `cracked-wall` | Each connected block of the symbol (4-neighbour) is one object and must be a filled rectangle. The same symbol may appear in several places (several objects). |
| `plate`, `door`, `platform` | The symbol is the object's **name** (used by `links:`), so it must form **one** filled rectangle. Use another symbol for another plate/door/platform. |
| `hazard` | Any shape; all cells of the symbol share its visual and lethality. Hazards are not solid (trigger tiles). |

## 4. `legend:` block (required)

One entry per line: `<symbol> <kind> [key=value ...]` (no spaces around `=`, properties in any order).

| Kind | Properties |
|---|---|
| `wall` | none |
| `spawn` | none |
| `exit` | none — reaching it completes the room |
| `fake-exit` | none — looks like an exit; does not complete the room (Chapter 2 lie) |
| `plate` | none — pressure plate, active while any body stands on it |
| `door` | none — logic and plates come from `links:` |
| `hazard` | `visual=red-floor\|spikes\|striped-floor` **and** `lethal=true\|false`, both required |
| `platform` | `move=dx,dy` (whole tiles from its grid position to the other end point, y up) **and** `period=<seconds>` (one full start → end → start cycle; > 0). The cycle restarts at the start of every loop. |
| `cracked-wall` | none — the final room's breakable/passable wall (M3) |

Visual and lethality are independent: `R hazard visual=red-floor lethal=false` and `^ hazard visual=spikes lethal=false` are both valid. Use two symbols if a room needs the same look with different lethality.

## 5. `links:` block (doors)

One line per door: `<door> = <plate> [<op> <plate> ...]`

- `&` = AND: the door is open while **all** listed plates are active.
- `|` = OR: the door is open while **any** listed plate is active.
- One plate alone (`A = a`) is AND.
- `&` and `|` can't be mixed in one line. Each door is linked once. Spaces are optional.
- Every door must have a link, and every linked symbol must be a plate in this room (errors). A plate no door uses is a warning.
- A door symbol can't be `=`, and plate symbols can't be `&` or `|`.

```
links:
A = a & b
B = c | d
C = e
```

## 6. `forged:` block (reserved, M2)

For forged echoes (room 3-2). Each line is a list of `key=value` pairs, stored as raw entries in `LevelDefinition.ForgedEchoes`; the parser only checks the `key=value` shape. Which keys exist (e.g. which echo, when, what deviation) is decided with `ForgedEchoModifier` in M2. Until then a file with a `forged:` block parses with a warning ("not applied yet").

```
forged:
echo=2 at=6.5 action=step-off
```

## 7. Errors and warnings

Every message has the file, the room id, line and column:

```
Levels/2-1.txt [room 2-1] (4,1): error: unknown header key 'mxEchoes'. Valid keys (case-sensitive): id, title, loop, maxEchoes, narrator, displayedLoop, hint
```

`LevelParser.Parse(text, sourceName)` never throws for bad input. It returns a `LevelParseResult` with `Definition` (null if there is any error), `Errors` and `Warnings`. It runs `LevelValidator` automatically; the validator can also be run on a `LevelDefinition` built in code.

**Errors** (the room won't load):
- Syntax: missing `---`, header line without `:`, unknown/duplicate/empty header key, required key missing (`id`, `title`), bad number (`loop`, `displayedLoop`, `maxEchoes`, `period`, `move`), empty grid, blank line or whitespace in the grid, uneven rows, symbol not in the legend, unknown block, block twice, legend symbol longer than one character / redefined / `.`, unknown kind, unknown or duplicate property, property on a kind that takes none.
- Hazards: missing `visual=` or `lethal=`, unknown visual, `lethal` other than `true`/`false`.
- Shapes: object not a filled rectangle; plate/door/platform symbol in more than one place.
- Rules: not exactly one spawn; spawn larger than one tile; no real `exit`; `loop` ≤ 0; `displayedLoop` ≤ 0; `maxEchoes` < 0; door without links; link to something that isn't a plate; link line for a symbol that isn't a door; mixed `&`/`|`; platform `period` ≤ 0; platform start or end (start + `move`) outside the grid.

**Warnings** (the room loads):
- Legend symbol not used in the grid; plate not linked to any door; platform with `move=0,0`; `forged:` block present (not applied until M2); `loop` above 120 s; `maxEchoes` above 16.

## 8. Complete example

A format example showing every feature (not one of the 12 rooms). It is also the main parser test (`LevelParserTests.Example_*`).

```
// Format example: shows every feature. Not a real room.
id: example
title: Format Example
loop: 12.5
displayedLoop: 15
maxEchoes: 3
narrator: Narrator_Example
---
######################
#....................#
#.^^^^^^......E......#
#..........#####.....%
#.......==.......A...#
#................A..X#
#.P..a..RRR..b.ssA..X#
######################
---
legend:
# wall
P spawn
X exit
E fake-exit
a plate
b plate
A door
R hazard visual=red-floor lethal=false
^ hazard visual=spikes lethal=true
s hazard visual=striped-floor lethal=true
= platform move=6,0 period=4
% cracked-wall

links:
A = a | b
```

What it parses to (x, y from the bottom-left):
- Grid 22 × 8. Spawn at (2, 1).
- Real exit `X`: 1 × 2 at (20, 1). Fake exit `E` at (14, 5).
- Plates `a` (5, 1) and `b` (13, 1). Door `A`: 1 × 3 at (17, 1), OR logic: open while `a` or `b` is pressed.
- Hazards: `R` red floor, **not lethal** (3 tiles); `^` spikes, lethal (6 tiles); `s` striped floor, lethal (2 tiles).
- Moving platform `=`: 2 × 1, from (8, 3) to (14, 3) and back every 4 s, restarting each loop.
- Cracked wall `%` at (21, 4) (part of the right wall).
- Real loop 12.5 s, HUD shows 15 s; at most 3 echoes; narrator script `Narrator_Example`.

## 9. Not covered yet

These later-room needs are not in the format yet. They will be added as new optional keys, kinds or blocks, so existing files stay valid:
- Room 2-4 "Well Done" (fake ROOM COMPLETE screen, then the room reloads with one change).
- Room 3-1 "The Crash" (dialog title bar and buttons as platforms; CLOSE GAME resets the room).
- Room 3-3 "Fading" (echoes older than 2 loops decay).
- `forged:` keys (Section 6).

## 10. Room order

`Assets/_Project/Data/RoomOrder.txt` lists the room ids the game plays, one per line (`//` comments allowed). The game reads them from `Data/RoomCatalog.asset`, which is generated from that file by `Tools/Echoes/Generate Scenes`, `Tools/Echoes/Validate All Levels` and the build script. After the last listed room the game shows "end of demo".
