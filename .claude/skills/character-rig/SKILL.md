---
name: character-rig
description: Create, fix or extend INNER ABYSS characters (Cero, Kael, NPCs, new enemies/bosses using the cutout rig) — separated part PNGs, <Kind>_rig.json bones/pivots/sorting/scale, import settings, identity/silhouette canon. Use for personajes, piezas, rig, pivotes, "se separan las articulaciones", new NPC or character art integration.
---
# Character rig and part art (INNER ABYSS)

## How a character is assembled
`CutoutRig2D.Build(kind)` loads `Resources/Characters/<Kind>_rig.json` and one PNG per bone from `Resources/Characters/<Kind>/<sprite>.png`, creates a Transform per bone (root at `hipsHeight` above the feet pivot) with a child SpriteRenderer (`pivot` normalized 0..1, `pixelsPerUnit` from the JSON, part `scale`, `order` inside a SortingGroup, `tint`). Physics (Rigidbody2D/colliders on the prefab root) is untouched; the legacy `VisualRoot` sprites are disabled at runtime. Prefabs are not modified.

Rig JSON bone fields: `name, parent ("" = root), sprite, pivot[2], offset[2] (units, in parent space), order, scale[2], tint[4], rot (deg rest angle)`.

Existing rigs: `Cero`, `Kael` (same 26-part topology: front/back arm, forearm, hand, thigh, shin, foot, shoulders, skirts, cape, scarf, tails, crest, belt, sword…), `CrimsonSentinel` (boss). Keep Cero/Kael bone names identical — all `abyss_clips.json` clips depend on them.

## Identity canon (never reinterpret)
- **Cero**: jade/ivory palette, organic leaf-like crest/head, jade cape and leaf skirt, slim; sister sword after the ceremony.
- **Kael**: white/crimson, red crests, long rear extensions, heavier build.
- Keep approved silhouettes and proportions; new parts must be cut/redrawn from the approved layered master, not repainted in a new style. Narrative/design changes need user approval.

## Part art requirements
- Real alpha (no painted checkerboard, no opaque/dark background, no labels/text, no ground shadow).
- Each part complete under the joints (hidden overlap at shoulder, elbow, hip, knee, ankle) so rotation does not open gaps.
- Not touching the canvas edge; consistent scale across parts (same source canvas/PPU).
- Pivot on the joint: limbs usually `[0.5, ~0.87]` (top center), sword `[~0.14, 0.5]` at the grip.
- Import settings of existing parts (`.meta`): Sprite single, PPU 100 (ignored — the rig uses JSON `pixelsPerUnit`), bilinear, uncompressed, alphaIsTransparency, max 2048. Copy these when adding PNGs; let Unity create the `.meta`, never hand-write GUIDs, never delete/regenerate existing `.meta`.

## Workflow
1. Audit parts (read-only):
   `python -I .claude/skills/character-rig/tools/audit_parts.py Assets/_InnerAbyss2D/Resources/Characters/<Kind> --rig Assets/_InnerAbyss2D/Resources/Characters/<Kind>_rig.json --out <scratchpad>/parts`
   Flags: missing alpha, checkerboard, edge-touching (cut) parts, soft fringe, white matte, missing/unused sprites, bad pivots. Then Read the light/dark contact sheet — warnings are suspects, your eyes decide.
2. Render poses with the animation tool to see joints at extreme angles:
   `python -I .claude/skills/cutout-animation/tools/rig_preview.py <Kind> run --frames 8 --out <scratchpad>/rig` (also `attack_fwd`, `jump`, `land_hard`, `evade`). Look for gaps, wrong overlap order, floating feet, sword off the hand.
3. Fix in the smallest place: pivot/offset/order/scale in the rig JSON; repaint only when the art itself is incomplete (report as blocked on art if you cannot produce it at matching quality — never ship reinterpreted anatomy).
4. New character/NPC on the same system: add `<Name>_rig.json` + `<Name>/` parts reusing Cero/Kael bone names if it must use the shared clips; attach via the same code path (`CutoutAnimator2D.Attach(motor, kind)` or `CutoutRig2D.Build`). Check `hipsHeight` vs collider height so feet sit on the ground.
5. Validate in Unity (`unity-validate` skill): import (no console errors/warnings `[CutoutRig2D] Missing …`), EditMode tests, in-engine capture; the user's Game View is the visual approval.
6. Visual sign-off review can be delegated to the `visual-art-auditor` agent (read-only) with captures.

## Depth (normal maps)
Every part has a generated `<part>_n.png` (tangent-space, +Y up) so 2D lights shade it with volume. After adding or repainting a part, regenerate: `python -I .claude/skills/character-rig/tools/make_normals.py Assets/_InnerAbyss2D/Resources/Characters/<Kind> --strength 1.8 --force`. `CutoutRig2D` binds `_n` automatically (`NormalMappedParts` counts them); `Editor/Tools/NormalMapImportRules.cs` imports them as Normal Map. Lighting comes from `DepthLighting2D` (grazing key light + normal-mapped local lights).

## Do not
- Do not run `Inner Abyss > Build Character Rigs and Animations` or other builders without explicit authorization (they may overwrite prefabs/controllers).
- Do not change Rigidbody2D/collider sizes to fit art; adjust the visual rig.
- Do not add Sprite Skin/bone weights or PSD importer pipelines unless the user asks for a pipeline change — the installed `com.unity.2d.animation`/`psdimporter` are available but not used by the live rig.

## NPC articulated library (2026-12-05)
- Source: Codex's `09_docs/NPC_Redesign/` (never modified). `tools/prepare_npc_rigs.py` (tools venv, `-I`) copies the pieces to `Resources/Npcs/Rig/<Rig>/` (resampled to ~320 px/unit at the rig's reference height), writes `Resources/Npcs/Rig/npc_rigs.json` (7 rigs: Luma, Daren, Sira, Orven, Citizen, Healer, Guard) and copies the portraits (`Resources/Npcs/<Name>/expressions/<Mood>.png`, `Resources/Npcs/Rig/City/portraits/<Role>.png`). Then run `make_normals.py <folder> --round 0.6 --strength 1.8` on each rig folder.
- Layout rule: a piece PNG is pasted at `reference_box_px - 8`; its joint is `pivot_local_px` (top-left based). Citizen/Healer anatomy is composed at dy = 160 / 125 (their accessories are already in that space). Joints are exported in figure units (figure height = 1, feet at 0) so one rig serves any world height.
- Only the pieces Codex composes form the base pose (Daren's and Sira's heads already carry their antennae; `Antenna_*_Optional` unused). Variants (`Head_Ill`, `Face_Alert`…) are children of the piece they replace and cross-fade by alpha only (RGB stays free for `HealingAttempt2D` tints). The lumen flower is stored in the arm's rest frame (Codex placed it with the arm at -12°).
- Runtime: `Scripts/Narrative/NpcRig2D.cs` (one component, posture layer eased + oscillation layer), `NpcCast2D.cs` + `Resources/Npcs/Rig/npc_cast.json` (look per city NPC id; mood/gesture per exact line text, so the level dialogues are untouched). `NpcSpeaker2D` builds the rig first and keeps the WarpSprite2D concept as fallback; rigs tick only on screen (`ViewCull2D`). Tests: `InnerAbyssNpcRigTests`.
