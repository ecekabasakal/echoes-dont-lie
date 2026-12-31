# Credits

**Echoes Don't Lie** — a game by Ece Kabasakal.

## Sound effects

Every sound in the game is **synthesized in code** for this project (square-wave and noise "1-bit" sounds, sfxr-style), when the game starts. There are no sound files, samples or third-party audio packages in the project.

- Source: `Assets/_Project/Scripts/Audio/SfxLibrary.cs` (the recipe of each sound), rendered by `SfxSynth.cs` and played by `GameSfx.cs`.
- License: same as the project (all rights reserved). No third-party material.
- To listen outside the game: `Tools/Echoes/Export Sound Preview` in the Unity editor writes every sound as a WAV file to `Builds/audio-preview/`.

| Sound (`SfxSound`) | When it plays | How it sounds | Source | License |
|---|---|---|---|---|
| `Jump` | The player jumps. | Short upward chirp. | Synthesized in code (`Assets/_Project/Scripts/Audio/SfxLibrary.cs`), made for this project | Project license (all rights reserved), no third-party material |
| `Land` | The player lands after a jump or after falling at least one tile. | Soft low thud. | same | same |
| `Fall` | The player leaves the ground without jumping and drops at least one tile ("whoops"). | Quick rise, then a wobbly fall. | same | same |
| `Death` | The player dies (hazard), or touches CLOSE GAME in 3-1 (ends the loop like a death). | Sad trombone "wah-wah-waaah". | same | same |
| `LoopEnd` | The loop ends by the timer or R and no echo is made (limit reached, loop too short). | Fast falling warble ("rewind"). | same | same |
| `LoopEndEcho` | The loop ends by the timer or R and the attempt becomes an echo. | The rewind, then the echo chime. | same | same |
| `EchoCreated` | An echo is made from a loop that a death or the fake exit ended. | Two-note chime, up a fifth. | same | same |
| `EchoDied` | An echo dies on a lethal hazard. | Falling noise crunch (quieter than the player's death). | same | same |
| `EchoGlitch` | An echo walks into a door that is closed now and vanishes. | Short stutter of jumping pitches over a hiss. | same | same |
| `PlateOn` | A pressure plate turns on (an echo's press is quieter). | Short click, going up. | same | same |
| `PlateOff` | A pressure plate turns off (quieter for an echo). | Short click, going down, softer. | same | same |
| `DoorOpen` | A door opens. | Rising buzz with a hiss. | same | same |
| `DoorClose` | A door closes. | Falling buzz with a thud. | same | same |
| `RoomComplete` | The player reaches the real exit. | Rising four-note arpeggio. | same | same |
| `LineCue` | A narrator line starts. | Soft, thin two-note "du-dip". | same | same |
| `Blip` | The narrator's text types (one per word, at most one every 0.15 s, three pitches). | Soft, low triangle "tok", the quietest sound. | same | same |
| `LieCaught` | An echo catches one of the narrator's lies. | "A-HA!": a short note, then a higher held one with a sparkle. | same | same |
| `FakeCrash` | Room 3-1 loads and the fake crash dialog appears. | Harsh low buzz, bursts of static and an error beep. | same | same |
| `FakeExit` | The player or an echo vanishes into the fake EXIT in 2-3 (quieter for an echo). | Wobbling upward sweep with a rising hiss. | same | same |
| `EndingObey` | The final countdown reaches 0 (the player obeyed). | Slow falling notes over a low drone that fades out. | same | same |
| `EndingDisobey` | The player moves in the final room and the wall opens. | Quick rising run into a long climbing note, over a swelling hiss. | same | same |
| `UiMove` | The selection moves in a menu (title, pause, end screens). | Tiny high tick. | same | same |
| `UiConfirm` | A menu entry is chosen. | Two-note confirm, up a fifth. | same | same |

## Fonts

| Font | Used for | Source | License | License file |
|---|---|---|---|---|
| Silkscreen | Headings, menus, HUD | [github.com/googlefonts/silkscreen](https://github.com/googlefonts/silkscreen) (Copyright 2001 The Silkscreen Project Authors) | SIL Open Font License 1.1 | [`Assets/_Project/Art/Fonts/Silkscreen-OFL.txt`](../Assets/_Project/Art/Fonts/Silkscreen-OFL.txt) |
| VT323 | Body text, narrator | [github.com/google/fonts/tree/main/ofl/vt323](https://github.com/google/fonts/tree/main/ofl/vt323) (Copyright 2011 The VT323 Project Authors) | SIL Open Font License 1.1 | [`Assets/_Project/Art/Fonts/VT323-OFL.txt`](../Assets/_Project/Art/Fonts/VT323-OFL.txt) |

## Everything else

The fonts above are the only third-party assets in `Assets/`. Code, levels, narrator text, the dither shader and all sprites (drawn in code) are made for this project and are under the project's license (all rights reserved). The game is built with Unity 6 and its packages (URP 2D, Input System, uGUI), used under the Unity terms.
