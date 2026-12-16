# Fonts

Both fonts are licensed under the SIL Open Font License, Version 1.1. The license texts are next to this
file. Neither license names a Reserved Font Name. The font files are unmodified.

| File | Font | Source | License |
|---|---|---|---|
| `Resources/Silkscreen-Regular.ttf` | Silkscreen Regular (Copyright 2001 The Silkscreen Project Authors) | https://github.com/googlefonts/silkscreen (`fonts/ttf/Silkscreen-Regular.ttf`, identical to google/fonts `ofl/silkscreen`) | `Silkscreen-OFL.txt` (SIL OFL 1.1) |
| `Resources/VT323-Regular.ttf` | VT323 Regular (Copyright 2011 The VT323 Project Authors) | https://github.com/google/fonts (`ofl/vt323/VT323-Regular.ttf`) | `VT323-OFL.txt` (SIL OFL 1.1) |

This is the Google Fonts Silkscreen under the OFL, not the older Kottke-licensed version.

Usage: `UIFactory.HeadingFont` (Silkscreen: headings, labels, menu entries, the seconds counter) and
`UIFactory.BodyFont` (VT323: narrator, HUD text, notes). Both are loaded with `Resources.Load<Font>`.

Pixel grids: Silkscreen draws 8 pixels per em, so it is crisp at multiples of 8 px. VT323 draws
12.5 pixels per em (half-pixel rows), so it is crisp at 25 px and 50 px.
