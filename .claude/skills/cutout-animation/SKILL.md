---
name: cutout-animation
description: Create, edit, retime or polish INNER ABYSS character animations (Cero, Kael, NPCs, Crimson Sentinel) built on the JSON cutout rig — abyss_clips.json keyframes, CutoutAnimator2D one-shots/holds, attack/power timing, secondary springs. Use for any request about animaciones, poses, ataques, locomoción, cinemáticas de personaje or "se ve rígido/robótico".
---
# Cutout animation (INNER ABYSS)

Characters are NOT animated with Unity AnimationClips/Animator. The live pipeline is code + JSON:

| Piece | Path | Role |
|---|---|---|
| Rig definition | `Assets/_InnerAbyss2D/Resources/Characters/<Kind>_rig.json` | bones, parent, sprite, pivot, offset, order, scale, tint, rot |
| Part PNGs | `Resources/Characters/<Kind>/*.png` | one PNG per part (see `character-rig` skill) |
| Clips | `Resources/Characters/abyss_clips.json` (+ `Enemies/enemy_clips.json`, `Enemies/sentinel_clips.json`) | keyframed angles per bone |
| Builder | `Scripts/Characters/CutoutRig2D.cs` | builds bones at runtime, hides legacy sprite, `ApplyPose` |
| Sampler | `Scripts/Characters/CutoutClipLibrary2D.cs` | loads all clip files, `CutoutClip2D.Sample` |
| Driver | `Scripts/Characters/CutoutAnimator2D.cs` | locomotion state, `Play/Hold/Release`, springs, stride, blends |
| Boss | `Scripts/Boss/BossRigAnimator2D.cs` | same rig for `CrimsonSentinel` |

The legacy `Animations/Characters/*/AC_*.controller` and `*.anim` files are old single-sprite assets: do not "fix" animation there.

## Clip schema (exact semantics)
```json
{"name": "attack_fwd", "loop": false, "length": 0.34, "ease": "linear?", "phaseDriven": false, "plantFeet": false,
 "base": {"sword": -55}, "keys": [{"t": 0, "p": {"arm_f": 10, "_y": 0.01}}, ...]}
```
- Channels = bone names from the rig (`hips torso neck head arm_f fore_f hand_f arm_b fore_b thigh_f shin_f foot_f thigh_b shin_b foot_b sword cape scarf tail_a tail_b skirt_f skirt_b crest ...` — check the rig JSON) plus `_x`, `_y` (body offset in units), `_spin` (whole-body degrees about the feet).
- Angles in degrees. Positive = hanging limbs swing forward; upright torso/neck/head positive = lean back. Rig art faces right; `SetFacing` mirrors.
- A key value **replaces** `base` for that channel (it is not additive). Channels missing in a key fall back to base, else 0.
- Interpolation is smoothstep between keys unless `"ease": "linear"`. To hold a pose, repeat the key; to get a snap, put two keys close together.
- `loop` wraps time; `phaseDriven` means t is a 0..1 gait phase driven by distance travelled (run/walk; keep `length: 1.0`).
- `plantFeet` counter-rotates feet so they stay flat (idle/stances).
- Bone rotation = channel + rig `rot`. Spring bones (`cape scarf tail_a tail_b skirt_f skirt_b crest`) also get physics offsets in `CutoutAnimator2D` — author their rest angle, not their flutter.

## Gameplay contracts — never break silently
- `attack_*` timing must match `MeleeAttack2D` (wind-up 0.08 s, active ~0.08–0.18 s): the blade must visibly travel through the hitbox during the active window. If you change clip timing, change/verify the serialized `windupSeconds/activeSeconds`, not just the JSON.
- Clip names are referenced from code (`Play("…")`, `Hold("…")`, string concat like `"attack_" + dir`). Before renaming/removing: `grep -rn "\"<name>\"\|attack_" Assets/_InnerAbyss2D/Scripts Assets/_InnerAbyss2D/Editor`.
- Powers (`pulse`, `barrier`, `infiltration`, `rupture`, …) must keep `CharacterPower2D`/`PowerVfx2D` timing aligned; do not change radius/damage/duration as part of an animation task.
- Cero is quicker/lighter; Kael has more anticipation, weight and recovery. Never copy a clip between them without retuning.
- Cero's sword is hidden before the sister-sword ceremony (`SetBoneVisible("sword", …)`); don't key visibility in JSON.

## Workflow
1. Read the request, the rig JSON and the current clip. List clip names: `python -I .claude/skills/cutout-animation/tools/rig_preview.py Cero`.
2. Render the current clip to the scratchpad (both facings if relevant, light + dark bg):
   `python -I .claude/skills/cutout-animation/tools/rig_preview.py <Kind> <clip> --frames 8 --out <scratchpad>/anim [--left] [--gif] [--bg "#d8d0c8"]`
   Open the PNG with Read and judge it. To test an edit before touching the real file, write the edited clip(s) to a scratch JSON with the same `{"clips":[...]}` schema and pass `--clips <file>` (it overrides by name).
3. Animation principles to check per frame: clear key poses; anticipation → action → follow-through/overlap; arcs for hands/sword tip; weight shift on hips/torso; feet don't slide or sink below the ground line; no joint gaps or parts separating; silhouette readable at gameplay size; sword stays in the hand; head counter-rotates to keep gaze.
4. Edit `abyss_clips.json` with the smallest change (Edit tool, preserve formatting style of neighbours). Validate JSON parses: `python -I -c "import json;json.load(open('Assets/_InnerAbyss2D/Resources/Characters/abyss_clips.json',encoding='utf-8'))"`.
5. Re-render and compare before/after sheets.
6. Unity validation (see `unity-validate` skill): EditMode tests; in-engine captures when visual claims matter. The preview does not simulate springs, stride phase, blends or `CutoutAnimator2D` overrides — **only Unity Play Mode / user Game View is visual approval.** Say so in the report.

## Quality bar
Final-release quality (user rule 2026-11-11): no mechanical sine-wave loops presented as final, no "will polish later". If the part art cannot bend convincingly (gaps at elbows/knees), report it and hand off to `character-rig` instead of hiding it with extreme angles.
