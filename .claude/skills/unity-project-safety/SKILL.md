---
name: unity-project-safety
description: Safely inspect or change this existing Unity 2D project while protecting scenes, prefabs, GUIDs, pending changes, package versions, and the active development phase. Use before any Unity project edit, builder run, asset regeneration, or review.
---
# Safe Unity project workflow
Read root `AGENTS.md`, GDD, TASKS and current phase report first. Inspect branch/status/diff and pending builder request files. Establish whether user asked for audit, plan, or implementation. Map the smallest file scope. Keep `.meta`, GUID, package lock and scene serialization intact. Never reset/stash/checkout/commit/push/delete or run destructive generators without explicit authorization. Avoid unrelated systems and phases. After authorized change inspect diff and report evidence; static inspection, Unity import, compilation, Play Mode and build are separate checks.
