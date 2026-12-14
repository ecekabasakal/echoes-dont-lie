# Decisions

Format: date, decision, who decided, short reason. Newest at the bottom.

## 2026-12-11 — M0 setup (answers from Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q1 | Unity version | **6000.6.9f1 (Unity 6.6)**. Both teammates must use exactly this version. | Ece |
| Q2 | Render pipeline | **URP with the 2D Renderer** (Universal 2D). | Ece |
| Q3 | Input | **New Input System** package. | Ece |
| Q4 | Build platforms | **Windows + macOS**. Ece adds "Windows Build Support (Mono)" in Unity Hub; Claude gives the steps when they're needed. | Ece |
| Q5 | GitHub repo | `ecekabasakal/echoes-dont-lie`, **public**, description: "A 2D puzzle-platformer where the narrator lies and only your echoes tell the truth." | Ece |
| Q6 | Branching | **Feature branches + PRs into `main`.** | Ece |
| Q7 | Git LFS | **Yes.** `brew install git-lfs` + `git lfs install` approved; both ran on 2026-12-11 (git-lfs 3.8.1). | Ece |
| Q8 | Commit author (Ece's Mac) | `Ece Kabasakal <ecekabasakal@hotmail.com>`, set **locally for this repo only**. The email is linked to GitHub. | Ece |
| Q9 | License | **None (all rights reserved).** Font OFL license files are still included. | Ece |
| Q10 | Dates | Start **2026-12-11**. Presentation date not fixed; plan for **2027-01-01** (3 weeks). Ece will confirm. | Ece |
| Q11 | Project location | `~/Projects/echoes-dont-lie` (outside iCloud). `EchoesDontLie.md` moved to `docs/`. | Ece |
| Q12 | Concept art | Ece will send it later (needed by M3). Still open. | Ece |

## 2026-12-11 — Claude's own choices

- **Squash merges:** merge PRs with `gh pr merge --squash`; squash title = PR title, squash body = commit messages. Merge commits and rebase merges are disabled in the repo settings, so `main` only gets squashed commits.
- **Unity project created in batchmode** (2026-12-14), not from a Hub template. Configuration is code: `Assets/_Project/Editor/ProjectSetup.cs` (menu `Tools/Echoes/Setup Project`), so it can be re-run and reviewed.
- **Packages** (official Unity, bundled with 6000.6.9f1): URP 17.6.0, Input System 1.20.1, Test Framework 1.8.0, 2D Sprite 1.0.0, 2D Tilemap 1.0.0, uGUI 2.6.0 (HUD/menus). No third-party packages.
- **Active input handling = Input System only** (`activeInputHandler: 1`).
- **2D Renderer without post-process data:** URP's `postProcessData` is internal in 17.6. We don't need post-processing (the 1-bit look is shader-based; screen shake is a camera offset).
- **URP global settings** (`Assets/UniversalRenderPipelineGlobalSettings.asset`, `Assets/DefaultVolumeProfile.asset`) stay where URP auto-created them.
- **Assemblies:** `Echoes.Runtime` (Scripts), `Echoes.Editor`, `Echoes.Tests.EditMode`, `Echoes.Tests.PlayMode`.
- **Test runner script:** `tools/unity-test.sh EditMode|PlayMode` prints pass/fail counts from the NUnit XML.
- **Empty folders** from Section 6.2 hold a `.gitkeep` so the layout survives a clone.
- **Agent files** in `.claude/agents/` were copied verbatim from Appendix A with a script, so the text matches exactly.
- **GitHub repo created** 2026-12-14: `ecekabasakal/echoes-dont-lie`, public. Settings: squash merge only (merge commits and rebase merges off), squash title = PR title, squash body = commit messages. Auto-delete of merged branches was off at first (deleting branches needs Ece's OK).

## 2026-12-14 — Answers from Ece

| # | Topic | Decision | By |
|---|---|---|---|
| Q14 | First push | Approved. `main` pushed to `ecekabasakal/echoes-dont-lie` (commits db008e1, b5838bd). | Ece |
| — | uGUI package | Keep it. | Ece |
| — | Auto-delete merged branches | **On.** GitHub deletes a PR's head branch after merge. | Ece |
| Q10b | Presentation date | **2027-01-01 is tentative**: a working target only, not confirmed. Ece gives the real date when the instructor announces it; it may be earlier. | Ece |
| — | Presentable build rule | M1, M2 and M3 each end with a presentable build: every room finished so far, from the title screen (before M3: a simple start screen) to a short "end of demo" screen, with no errors. If the date moves earlier, Claude proposes what to cut so the latest presentable build can be presented, and asks Ece before cutting anything. | Ece |
| Q13 | Plan | **Approved** in its compressed form: finish as early as possible (M1 Dec 15–17, M2 Dec 18–21, M3 Dec 22–24, M4 Dec 25–26, all tentative). No scope cuts; quality bar unchanged; presentable-build rule kept. | Ece |
| Q-A | Early docs | Narrator script draft and GDD draft may start during M1, before the playtest gate (docs only). | Ece |
| Q-B | Early style work | visual-engineer may start M3 style work during M2, on separate files. | Ece |
| Q16 | Audio | **(b) simple sound effects we generate ourselves** (no third-party audio). | Ece |
| Q17 | Caught lie | **(A)** A lie counts as caught when any echo touches the thing the claim is about (e.g. a "deadly" tile, a "fake" exit). | Ece |
| — | First push of `chore/m0-wrapup` | Approved; push and open its PR. | Ece |

| — | Attribution (replaces the earlier co-author rule) | Claude must not appear on GitHub: no attribution in commits, PR titles/bodies or files; `.claude/settings.json` sets `attribution` (commit "", pr "", sessionUrl false). History rewritten and the GitHub repo recreated (approved 2026-12-14). README credits decided later. | Ece |
