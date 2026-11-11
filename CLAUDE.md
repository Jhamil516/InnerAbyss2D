# INNER ABYSS 2D — Claude Code project instructions

## Session start
1. Read `AGENTS.md`, `09_docs/GDD_INNER_ABYSS_2D.md`, `09_docs/TASKS_INNER_ABYSS_2D.md`, and the relevant current phase reports, especially `ACT1_EXPANSION_REPORT.md`, `FIRST_PLAYABLE_REPORT.md`, `CHARACTER_ART_INTEGRATION_REPORT.md`, and `AI_TOOLS_SETUP_REPORT.md`.
2. Inspect `git status --short`, current branch, diff, pending Unity constructor request markers, and relevant files before proposing edits. Treat all user changes and untracked files as valuable.
3. State the active task, exact files in scope, dependencies, acceptance evidence, and any conflict with the current phase. Do not start implementation if the request is only an audit or plan.

## Non-negotiable project facts
- This is the existing Unity 2D project at Unity 6000.5.5f1. Preserve it. Do not convert it to Three.js, create a replacement project, or apply 3D architecture.
- `SC_Act1_Prototype` is the current development version per user (2026-11-09); avoid calling the whole game a disposable prototype. Some specific assets and the Act I expansion remain unverified/provisional as stated in dated reports.
- Cero and Kael are switchable solo protagonists; the inactive one is a simple companion. No multiplayer/networking.
- Follow the phase/status in `TASKS_INNER_ABYSS_2D.md`. Phase 1 is complete; Phase 2 is in progress. Rig/animation work is blocked on clean layered art. Do not move into later phases unless the user explicitly authorizes it.
- 2026-11-10: the user authorized autonomous implementation of the full master specification (`09_docs/MASTER_PLAN_INNER_ABYSS_2D.md`, GDD v3.0) on branch `Feature_MasterPlan2D`, including scripts, scenes, prefabs, Input Actions, UI, resources and Git commits of stable increments. Still ask before destructive/irreversible actions, deleting important content, narrative changes or paid tools.
- GDD proposals are not proof of implementation. Keep balance, story details, and unverified behavior labelled proposed/pending.

## Protect the existing project
- Never discard, reset, stash, overwrite, regenerate, or normalize user work. Never change branches, commit, push, or delete without explicit instruction.
- Preserve `.meta` files and GUIDs, existing scenes/prefabs, packages/lockfile, input actions, and project settings. Inspect generated scene/prefab diffs carefully.
- Do not execute Unity menu builders or batch constructors that may overwrite assets unless the exact target and current recovery state are established and the user authorized that change.
- Do not add paid services, paid plugins, MCP servers, or new dependencies. Prefer installed Unity packages and built-in/free tools. Never assume Claude Code usage is free; use only the user's already available access and do not recommend purchasing a plan as a prerequisite.
- Do not claim compilation, import, Play Mode, or build success unless that exact check was run. Separate static inspection from Editor and runtime validation.

## Workflow for authorized implementation
- Work incrementally in the smallest safe slice. Before edits, identify exact files and why each must change. After each slice inspect the diff and report evidence/remaining steps.
- Use existing patterns and APIs. Avoid broad architecture rewrites and speculative systems. Do not add systems (health, combat, save/progression) beyond the active task.
- Tests and Unity validation should be proportionate to the user request; clearly state unavailable editor/runtime checks. Update TASKS/reports only when evidence supports a state change.
- Delegate only independent, read-only audits or parallel deliverables with clear file ownership. Do not delegate overlapping edits. The main agent integrates findings and remains responsible for the final diff.

## Quality gate
Before declaring done: check every modified file and diff; confirm no unrelated changes; list acceptance criteria with evidence; record blockers as blocked/in progress, not complete; state what was not validated. For visual claims, inspect actual Unity output or screenshots—source code and YAML alone cannot establish visual quality.
