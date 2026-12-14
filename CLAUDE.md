# Echoes Don't Lie — notes for Claude Code

- The spec is `docs/EchoesDontLie.md`. Follow its Section 1 (ask, don't guess) and Section 12 (subagents) at all times.
- Current state: `docs/PLAN.md` (milestones/checkboxes), `docs/DECISIONS.md` (answered), `docs/QUESTIONS.md` (open).
- Unity 6000.6.9f1, URP 2D, new Input System. Project config is code: `Tools/Echoes/Setup Project` (`Assets/_Project/Editor/ProjectSetup.cs`).
- Tests: `tools/unity-test.sh EditMode|PlayMode`. Only one Unity process at a time; close the editor before running batchmode.
- Git: feature branches + squash-merged PRs; no Claude attribution in commits, PRs or files (spec 2.1, `.claude/settings.json`). Ask before any first push of a branch.
