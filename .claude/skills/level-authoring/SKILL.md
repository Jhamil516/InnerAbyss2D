---
name: level-authoring
description: Edit or extend INNER ABYSS levels defined in Resources/Levels/<Scene>.json (areas, sectors, rooms, links, geometry, entries such as sanctuaries, checkpoints, pickups, NPC dialogue, coop puzzles, enemies, boss, spawn) and the runtime builders LevelLayout2D/LevelGeometry2D/OrganicTerrain2D/GameplayDirector2D. Use for niveles, zonas, plataformas, coleccionables, NPCs, diálogos de nivel, mapa.
---
# Level authoring (INNER ABYSS)

Levels are data-driven and built at runtime: `GameplayDirector2D` injects systems; `LevelLayout2D` reads `Resources/Levels/<SceneName>.json` (currently `SC_Act1_Prototype.json`); `LevelGeometry2D` / `OrganicTerrain2D` build terrain; `MapSystem2D` + `UI/Abyss/OrganicMapRenderer.cs` draw the map from areas/sectors/rooms/links.

## JSON top-level keys
`scene, act, regionName, areas[] (id, name, minX, maxX, color), sectors[] (id, name, coreId, x, y, w, h), entries[], dialogues, coopPuzzles, boss, spawn, geometry, enemies, rooms, links`.

`entries[].type` handled in `LevelLayout2D` (`switch` around line 278): `sanctuary, checkpoint, mutagen (amount), memory, capacity_health, capacity_energy, node_health, node_energy, memory_core (label, amount), npc (label, color, lines[{speaker,text}], repeat), blocked (label)` plus decor types `conduit, drips, hut, landmark, lantern, light, mites, motes, sac, shaft, tendrils`. Read the switch before inventing a type — a new type needs code.

## Carved caves (geometry.cave, since 2026-11-15)
`CaveTerrain2D` turns the level into living rock hollowed only where play happens (Ori-like corridors/shafts): headroom above every walkable ground-layer surface (scene + data), jumps between neighbours (`maxGap`), fall columns past edges down to the next surface (`maxDrop`, else a shallow pit), pockets around entries and flyer territories, mover paths, plus hand-authored `carves` (big chambers: capsule, shaft, encounter, village, arena), `tunnels` (polyline + width) and `fills` (rock back). Tunables: `headroom`, `pad`, `dropWidth`, `pocket`, `flyerZone`, `wobble`, `cell`. It is built last in `LevelGeometry2D.Build`; colliders are `EdgeCollider2D` loops on layer 8; `CaveTerrain2D.IsRock(p)` exposes the field (the reachability test samples it). After any geometry or cave change run `Act1_NoImpossibleMandatoryJumpsAndSecretsNeedFutureAbilities` and look at the `cave_overview_*` captures from `InnerAbyssEnemyBehaviourTests`. Auto-carve is the interim enclosure; the GDD v4.0 §16.1 three-room standard (Cápsula → Pozo → Pliegue) is designed by hand with explicit carves/fills.

## Doors, valves, gated dialogues (2026-11-15)
- `geometry.doors[]` → `FlowDoor2D`: sealed organic door (vertical, or `horizontal` hatch in a floor) that opens when all `flags` exist; `label` explains what it waits for, `openMessage` plays on opening. It is a BoxCollider2D wall for reachability until open.
- `geometry.valves[]` → `FlowValve2D`: E sets flag = id, optional `requires`.
- `dialogues[].requiresFlag`: area conversation that plays only after a story flag (e.g. return to the village).
- Story chain of the Deep Conduits: talk to Daren (`act1.npc.daren`) → hatch in the Lower Cave opens → cooperative puzzle `act1.conduits.flow_restored` in the Heart of the Conduit → Barrier sphincter (x 60.3) opens → return dialogue in the village → Sentinel.
- Jump budget: Kael jumps 2.35 u (Cero 2.6): mandatory rises ≤ 2.0 u (the reachability test uses dy < h − 0.25).

## Story objectives & map (2026-11-15)
- `objectives[]` (`id, text, x, y, doneFlag, requires`), in story order: the first one whose `requires` exists and whose `doneFlag` does not is "where to go now". It drives the HUD line (`GameplayDirector2D.CurrentObjective`), the pulsing golden pin + line on the map (M) and `ObjectiveGuide2D` (arrow next to the protagonist when the objective changes, after closing the map or after 4 s idle). Add an objective for every new story step.
- The map (M) draws the real carved caves (`OrganicMapRenderer.BuildGeographic`) revealed by visited rooms/explored cells; its bounds come from `sectors[0]` — extend that sector when the level grows (the Deep Conduits were cut off until it went down to y −36).
- Boss arenas engage only at the arena's height (`BossEncounter2D`): never rely on x-only volumes when a region runs under another.

## Rules
- IDs are save-game keys (`act1.mutagen.rise`): never rename or reuse an existing id; new ids follow `act<N>.<kind>.<name>`.
- Story text (NPC lines, dialogues) is canon: new or changed narrative needs user approval; keep the established Spanish voice and characters (Cero, Kael, Luma…). Use `gdd-audit` / `gdd-continuity-reviewer` for continuity.
- Platforming must be reachable with current motor values (jump height, dash) for both protagonists, and the companion must be able to follow; avoid unreachable pickups and blind drops into `FallDeathZone2D`.
- Keep areas' minX/maxX contiguous and matching geometry; update map rooms/links when geometry changes.
- Respect the act ability canon in the GDD (no gating with abilities not yet acquired).

## Workflow
1. Read the JSON section and the code handling it. Validate after editing: `python -I -c "import json;json.load(open('Assets/_InnerAbyss2D/Resources/Levels/SC_Act1_Prototype.json',encoding='utf-8'))"` (file is UTF-8 with Spanish accents — keep encoding).
2. Optionally plot entries/geometry with a scratchpad Python script (matplotlib/PIL) to check spacing before Unity.
3. Validate with `unity-validate` (Act I integration/smoke tests) and ask the user to playtest the changed route; tests do not prove fun or readability.
