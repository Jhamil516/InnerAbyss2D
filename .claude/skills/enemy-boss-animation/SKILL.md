---
name: enemy-boss-animation
description: Create or polish INNER ABYSS enemies and bosses — WarpSprite2D mesh-deformation profiles (enemy_profiles.json), enemy clips (enemy_clips.json), EnemyFactory2D/EnemyAnimator2D, the Crimson Sentinel cutout rig and sentinel_clips.json, telegraphs and readability. Use for enemigos, jefe, parásitos, centinela, ataques enemigos.
---
# Enemies and bosses (INNER ABYSS)

## Two animation systems
1. **Regular enemies — mesh warp** (`Scripts/Enemies/WarpSprite2D.cs`, `EnemyAnimator2D.cs`, `EnemyArt2D.cs`, `EnemyFactory2D.cs`, `WaveEnemy2D.cs`, `SentinelEnemy2D.cs`):
   - `Resources/Enemies/enemy_profiles.json` → `profiles.<id>`: `sprite` (Resources/Enemies name or "" to reuse prefab sprite), `cols/rows` mesh grid, `worldHeight`, `deformers[]` with `type` `bend | wave | inflate`, a `channel` name, a UV region (`u0 u1 v0 v1`, origin bottom-left, `feather`) and a pivot (`pu pv`) or `radius` / `freq speed tipRamp`.
   - `Resources/Enemies/enemy_clips.json` → clips named `<profile>.<state>` (e.g. `fragment.idle`). Channels = deformer channels plus `_x _y` (units, +x = backward for left-facing art), `_rot`, `_sx _sy` (added to scale 1), `_fade` (0..1). Same key/interp semantics as character clips (values replace base, smoothstep).
2. **Boss — cutout rig** (`CrimsonSentinelBoss2D.cs`, `BossRigAnimator2D.cs`, `BossVfx2D.cs`, `BossAudio2D.cs`, `BossArena2D.cs`, `BossOrb2D.cs`): `Resources/Characters/CrimsonSentinel_rig.json` + parts + `Resources/Enemies/sentinel_clips.json`. Use the `cutout-animation` tool to preview: `python -I .claude/skills/cutout-animation/tools/rig_preview.py CrimsonSentinel <clip> --height 5 --half-width 4 --ppu 60 --out <scratchpad>/boss`.

All clip files are loaded together by `CutoutClipLibrary2D` — clip names must be globally unique.

## Concept-sheet art pipeline (2026-11-15)
Current enemies and the Crimson Sentinel use art cut out of the user's Act I concept sheets (`09_docs/references/acto1_conceptos_2026-11-15/`) into `Resources/Enemies/v2/` (`fragment, macrophage, immune, immune_shield, parasite, spore, sentinel, sentinel_core`).
- Cut-out tool: `tools/cut_creature.py` runs with the isolated venv `C:/Users/jf745/.innerabyss_tools/venv` (free `rembg` + IS-Net/U2-Net models; not a project dependency): `<venv>/Scripts/python.exe .claude/skills/enemy-boss-animation/tools/cut_creature.py <crop.png> <out.png> isnet-general-use <eraseTop> <eraseBottom>`. It removes the trapped dark matte between translucent blades. Paint labels/mushrooms with background colour in the crop first; mirror a symmetric half when the sheet overlaps it (the Immune Sentinel's right wing hides behind its shield). Pad 4 px, then `make_normals.py --round 0.5 --strength 2.0`.
- Profiles: `facesRight` mirrors right-facing art once (gameplay assumes left-facing art), `anchor: feet|center` seats it on the body collider, `tipFromStart` waves appendages trailing behind the head. Previous looks kept as `*_v1`, `parasite_jelly` (rope tentacles), `parasite_flat`.
- GDD v4.0 §11.1 behaviour: Macrophage is a ground hunter, Spore Entity a rooted turret (spores from the canopy), only the Parasite flies (`WaveEnemy2D.IsAerial`).
- Boss: `BossRigAnimator2D` concept mode (shell + exposed-core warp meshes cross-faded in phase II, procedural pose per `AnimationState`, telegraph tint, core light); the 12-part cutout rig stays as fallback when the v2 textures are absent. Hurtbox 1.6 x 3.3 u for the ~4.4 u body.
- These are concept paintings in 3/4 view, not layered production art: legs/blades deform by mesh warp, not articulated parts. Final lateral art with separable parts is still a production need (GDD §11.2).

## Visibility, depth and grounding (learned 2026-11-15)
- Layout-placed enemies are created by `EnemyFactory2D` with **no prefab sprite**. A profile with `"sprite": ""` must define `spawnSprite` (Resources/Enemies path), `spawnScale`, `spawnY` (match the wave prefab's `Visual` transform and the factory collider centre) or the enemy is invisible except for its health bar. `EnemyAnimator2D` logs a warning when this happens.
- Depth: every enemy/rig texture has a generated `<name>_n.png` normal map (`python -I .claude/skills/character-rig/tools/make_normals.py <png|folder> --round 0.6` for big single-image enemies, `--strength 1.8` for character parts). `NormalMapImportRules.cs` imports them; `WarpSprite2D` (needs mesh tangents), `EnemyArt2D` and `CutoutRig2D` bind them as `_NormalMap`; `DepthLighting2D` adds a grazing key light and enables normal shading on local Light2Ds. New enemy art = generate its `_n.png` too.
- `ContactShadow2D` grounds actors; attach it for any new actor type.
- Ground enemies must call `WaveEnemy2D.CanAdvance(dir, ahead)` before any horizontal motion (patrol, chase, back-step, hop-lunge): no ledge/wall probing = enemies fall off platforms.
- Regression test: `Editor/Tests/InnerAbyssEnemyBehaviourTests.cs` (visibility, falls, jitter, territory, depth setup; close-up captures with `INNER_ABYSS_CAPTURE_DIR`). Report: `Logs/InnerAbyss_EnemyDiagnostics.txt`.

## Design rules
- Every attack: readable telegraph (pose + color/VFX + audio) → active → recovery window the player can punish. Keep telegraph time ≥ what the state machine expects; read the state machine before retiming.
- Silhouette distinct from Cero/Kael and from the background (biological palette: crimson tissue vs jade protagonists). Check on dark and light zones.
- Deformation must stay organic (no tearing/inverted triangles): keep bend angles and inflate amounts modest, feather regions.
- Balance values (HP, damage, speed) live in `BalanceConfig`/component fields and are design proposals in the GDD — don't change them inside an animation task.
- VFX must never hide hitboxes or hurt performance (pool, short lifetimes).

## Workflow
1. Read the enemy's script + profile + clips; grep clip names used from code before renaming.
2. Edit JSON minimally; validate it parses with Python `json.load`.
3. For new enemy sprites: real alpha, left-facing (existing convention), placed in `Resources/Enemies/`; let Unity create the `.meta`.
4. Validate with `unity-validate` (tests include `InnerAbyssBossTests` and can write in-engine captures with `INNER_ABYSS_CAPTURE_DIR`). User Game View is the visual approval.

## Spore Mother articulated rig (Act II, 2026-12-04)
- `Scripts/Boss/MotherRig2D.cs` draws the Madre de las Esporas from Codex's 48 pieces (`09_docs/Boss_Act2_Redesign/Production_Assets`), regenerated into `Resources/Npcs/Village/act2/boss_v2/` + `mother_rig.json` by `tools/prepare_mother_v2.py` (crop, ~160 px/u, joint feathering, base sunk into the floor, pivots from alpha). `SporeMotherBoss2D` keeps all fight logic; without the v2 art it falls back to the old `boss/mother_*.png` cut-outs.
- Joints: a segment's exit fades over its child drawn just beneath (order chain*10 + (3 - i)); never draw the child on top or the tube mouths show.
- Phase II = cross-fade of the same transforms to `*_withered/_infected` variants (outside→in), never a second body. Nodules: 4 states on one registration (`SporeNodule2D.VisualState`), destroyed stays destroyed until a fight reset.
- The whole boss sits in a SortingGroup at order 2 (protagonists are 3–5). Test + captures: `InnerAbyssAct2ZoneDTests.Act2_SporeMother_ArticulatedRig`.

## Threshold Guardian articulated rig (Act III, 2026-12-05)
- `Scripts/Boss/GuardianRig2D.cs` + `Resources/Enemies/act3/guardian_v2/` (`guardian_rig.json`, normals) from `tools/prepare_guardian_v2.py`, which recomputes Codex's `build_package.py` composition exactly. Canonical RIGHT side only; the left side is a side group with scale.x = -1 (R = front/facing side). Side-chain angles: + = outward/upward.
- Legs use two-bone IK (`SolveLeg`) toward ankle targets in Visual space; don't animate thigh/shin by hand.
- The health component's hit flash restores the colours it captured: when testing a per-frame colour (cracks), sample a window, not one frame.
- No hand-held sword: the Guardian cuts with wings/arms. Test + captures: `InnerAbyssAct3Tests.Act3_ThresholdGuardian_ArticulatedRig`.

## Crimson Sentinel articulated rig (Act I, 2026-12-05)
- `Scripts/Boss/CrimsonSentinelRig2D.cs` + `Resources/Enemies/v4/` (`sentinel_rig.json`, normals) from `tools/prepare_sentinel_v4.py`, which keeps every piece on Codex's 1528x1018 alignment canvas (sprite_data.json pivots) mapped like the v3 art (4.4 u, centred, bottom on the floor). `BossRigAnimator2D.Attach` prefers it (articulated mode) and still exposes UsesRedesign / CrackProgress / RevealProgress / ShardsThrown / CoreVisible for the tests.
- Driven by `CrimsonSentinelBoss2D.AnimationState` strings plus the `AttackMoment` event (impact, land, launch, wall). Four IK legs (far ones = offset near art, darker), phase II on the same pieces.
- Sorting: SortingGroup order 2 and root z = -0.25 so it wins the tie with the arena's entry membrane (order 2) while staying behind the protagonists.

## Act I common enemies as articulated rigs (2026-12-06)
- Source: Codex's `09_docs/Enemies_Act1_Redesign/Production_Assets` (60 PNG, never modified). `tools/prepare_act1_enemy_rigs.py` (tools venv, `-I`, `--preview out.png` renders the idle poses) rebuilds Codex's review layout (piece fitted in its PLACEMENT box, centred; joint = suggested pivot, top-left based) in figure units and writes `Resources/Enemies/act1_rig/<rig>/<Part>.png` + `enemy_rigs.json`. Then `character-rig/tools/make_normals.py <folder> --round 0.6 --strength 1.8`.
- Joint fixes live in the script: the flat cut discs Codex's cut-outs keep at segment ends are erased with a soft edge — automatic detection (`cap_mask`) only for the Macrófago (verified part by part), hand-placed `FADES` (u, v, radius) for Fragmento, Inmunológico and Esporas. `FLIP` (the Macrófago's appendage was mounted backwards), `OFFSET` (shield over the hand, Parásito tentacles rooted under the body), `REORDER` (spore stem behind its base).
- Runtime: `Scripts/Enemies/EnemyRig2D.cs`, built by `EnemyAnimator2D.Attach` when the profile has `"rig"` (the five Act I profiles); the warped v2 art stays as the fallback. Codex's art faces right: the rig root is mirrored once (gameplay mirrors the Visual for left-facing art). It reads only `WaveEnemy2D` (AnimationState, IsTelegraphing, velocity, Variant, `NextAttackIn` for the spore's pre-charge); at death it detaches from the enemy (destroyed at .9 s as before) and wilts on its own.
- The spore's shot state lasts one physics step: the crown must be fully open at the END of the wind-up. Tests: `InnerAbyssEnemyRigTests` (place the player on screen: rigs do not tick off camera; the parasite only pursues inside zone + .4 u).
- Fixed with the user's OK (46c75fa): `WaveEnemy2D.Shoot` spawned the spore overlapping the Entidad's own capsule and `EnemyProjectile2D` destroyed itself on it; the spore now ignores its shooter's colliders.

## Act II regional enemies and the Raíz Enferma as articulated rigs (2026-12-06)
- Source: Codex's `09_docs/Enemies_Act2_Redesign/Production_Assets` (88 PNG, never modified). `tools/prepare_act2_enemy_rigs.py` (imports the Act I tool for `fade`/`fill_caps`) writes `Resources/Enemies/act2_rig/<rig>/` + `enemy_rigs.json` (now with `tipX/tipY` = lowest point of each piece and `centerX` = the body's joint: the rig is centred on the body, not on a bounding box stretched by a shield or tail). Corrections in the script: `FLIP` + `ATTACH` (the Guardián's leaf shield mirrored and placed with its ring grip in the hand's curl — that point is its pivot), `OFFSET` (Entidad roots under the sac), `PARENT` (the Hongo's cap rides on its stalk), selective `AUTO_CAPS`, `FADES`/`PIVOT` for the root's horn; the Hongo's limbs and the Guardián's back arm hang by `ATTACH` (Codex laid them loose), the Medusa's tentacles and the Entidad's lower petals by `PARENT`.
- `EnemyRig2D` loads every library in `EnemyRig2D.Libraries` (`act1_rig/`, `act2_rig/`); `PathOf(id)` gives a rig's folder. Same brains as the Act I kinds (sporeling/volatile = parasite AI, guardian = immune, tracker = macrophage, burst = spore turret, mushroom = fragment hop).
- Planted feet: `a2_tracker` (4 legs, diagonal groups) and `a2_mushroom` (2) use a two-bone IK (`PlantFeet`/`SolveLeg`): feet stay in world space, step in arcs when left behind, posed (not planted) during the lunge/hop. Codex drew those legs almost straight: `BuildLegs` gives the body a resting crouch (hip-to-floor .76 of the leg) and plants at .82 of the leg, or the IK has no reach and the feet skate. Metric: `MaxPlantedDrift`. The step target is re-aimed every frame (batch frames with captures last ~0.2 s).
- Guardián: the shield is a child of `Mano_Frontal`; the wrist cancels the arm chain so the leaf's world tilt is the pose's `ShieldTilt` (block/windup/attack/exposed/hurt). Entidad Explosiva: `Contraction` → `Charge` (Venas_Carga layer) → `Openness` (crown rises, petals/membranes on their joints) → `FlySeed` from Nucleo_Brillante to the real muzzle at the shot.
- Raíz Enferma: Codex's stalk segments are hollow tubes (mouths = circular gaps). `Scripts/Level/DiseasedRootRig2D.cs` draws the stalk as ONE skinned strip (`Tallo_Continuo.png` = Segmento_Medio_A unrolled along its centre line by the prep script, mouths trimmed, mirrored once) bent by five joints whose bends spread along it; it slides out of `Base_Anclada` (never below the floor, no scaling). Base, horn (mouth faded, pivot at the mouth), bud, membranes, fissures (on the base), impact and withered fragment are Codex pieces. `DiseasedRoot2D` keeps its timings, trigger, lane, damage, purification; the old `tentacle` sprite is the fallback.
- Test staging traps: `act2.dialogue.focus` (x 195.6) locks every enemy idle while its scene runs (mark the zone's dialogue flags); a gate pillar stands at x 200.5; disable Kael's `CompanionFollower2D` or his assists interrupt the attacks; flyers only engage inside zone + .4 u of their (lifted) Home.
- Tests + captures: `InnerAbyssEnemyRigAct2Tests` (census, the six species, roots, real-time sequences, several on screen, cost and GC); `InnerAbyssAct2BestiaryTests` accepts rig or warp.

## Act III regional enemies as articulated rigs (2026-12-06)
- Source: Codex's `09_docs/Enemies_Act3_Redesign` (80 PNG, never modified). `tools/prepare_act3_enemy_rigs.py` reads Codex's PARTS / PLACEMENT / DUPLICATES straight from its `build_package.py` (ast) and writes `Resources/Enemies/act3_rig/`. Far-side limbs (DUPLICATES) are their own bones sharing the PNG (`"src"` in the JSON, `EnemyRigPart2D.src`); `EXTRA` adds more instances (the Autómata's knee covers from `Codo_Rodilla`).
- Codex's limbs are tubes with open mouths at every end. Tools on the copies: `CLOSE` (a mouth closed by cloning the piece's own tissue into it), `TRIM` (a band kept, ends feathered: the Nexo's stalk), `SRC_OVERRIDE` (the Nexo's middle stalk drawn with the straight tube), `ATTACH` (now moves the attached piece's whole subtree). Two layouts work: end-to-end attach (Fragmento legs, Patrullero ball joints, Nexo stalk) or Codex's compact overlapped layout with pivots moved onto each segment's closed top inside its parent (Cuchilla, Autómata) — chaining those end to end made the legs far too long.
- Read-only AI hooks added to `WaveEnemy2D` for rigs: `NexusPulseTell`, `NexusShotsLeft`, `NextIsStomp`, `EngagedTarget`. The Nexo shows one spore per real shot (burstLeft decrements), drops the charge the frame `InterruptedBursts` changes; the Autómata's near leg (legs[0]) is driven by `StompFoot`: lifted in a stomp wind-up, then planted on the waves' real origin (body x, collider floor) — `StompFootError` is measured after the IK solve.
- Legs: 3-bone legs keep the foot level (`Leg.foot`). Shield bearers (ImmuneSentinel kind) stay planted during their attack (bash/stomp are not airborne).
- Test staging: the city's lower street (x 322–366, y 15.6) is open floor; C01 at x 314 is a narrow ledge. Tests: `InnerAbyssEnemyRigAct3Tests`; `InnerAbyssAct3Tests` accepts rig or warp.
