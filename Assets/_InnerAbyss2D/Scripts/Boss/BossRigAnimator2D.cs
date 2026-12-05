using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Draws the Crimson Sentinel. Three art paths, the first one present wins:
    ///  1. the articulated rig (2026-12-05, <see cref="CrimsonSentinelRig2D"/>, Codex's production pieces in Resources/Enemies/v4):
    ///     separate pelvis, thorax, neck/head, four IK legs, shells, core, membranes, eye lights; phase II on the same pieces;
    ///  2. the redesign / concept sheets (Enemies/v3, v2): whole images deformed as meshes (kept as fallback and reference);
    ///  3. the legacy 12-part cutout rig below.
    /// Legacy description: drives the Crimson Sentinel's hierarchical cutout rig (12 parts rebuilt from the boss
    /// illustration, Resources/Characters/CrimsonSentinel_rig.json) with the "sentinel.*" clips:
    /// state clips with blending, an additive flinch layer when hit (never interrupts an attack),
    /// a pulsing tint while telegraphing, stun sparks, and the phase-II reveal (glowing fissures on
    /// the chest plates and an exposed biological core with its own light).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(60)]
    public sealed class BossRigAnimator2D : MonoBehaviour
    {
        private const string Kind = "CrimsonSentinel";
        private static readonly Vector3 CoreLocal = new Vector3(-.074f, .593f, 0f);

        private CrimsonSentinelBoss2D boss;
        private CutoutRig2D rig;
        private CombatHealth2D health;
        private CutoutClip2D clip;
        private string clipState;
        private float time;
        private readonly Dictionary<string, float> sampled = new Dictionary<string, float>();
        private readonly Dictionary<string, float> output = new Dictionary<string, float>();
        private readonly Dictionary<string, float> from = new Dictionary<string, float>();
        private float blend, blendDuration;
        private float flinch, hitFlash, fade = 1f, fadeSpeed;
        private SpriteRenderer cracks, core;
        private Light2D coreLight, telegraphLight;
        private float phaseReveal = -1f;
        private bool phaseTwo;
        private Transform stunSparks;

        public string CurrentClipName => articulated != null || warpMode ? "sentinel." + warpState : clip?.Name;
        public CutoutRig2D Rig => rig;
        public bool CoreVisible => articulated != null ? articulated.CoreVisible
            : warpMode ? phaseTwo && warpB != null && warpBAlpha > .5f : core != null && core.enabled && core.color.a > .5f;
        /// <summary>The redesign: one individual whose shell opens (the articulated rig, or the v3 images).</summary>
        public bool UsesRedesign => redesign || articulated != null;
        /// <summary>The articulated rig (null with the image-based or legacy art).</summary>
        public CrimsonSentinelRig2D Articulated => articulated;
        /// <summary>Phase II reveal progress 0..1 (the shell opening from the core outward).</summary>
        public float RevealProgress => articulated != null ? articulated.RevealProgress : warpBAlpha;
        /// <summary>Fissures under the closed shell before it opens (0..1).</summary>
        public float CrackProgress => articulated != null ? articulated.CrackProgress : preCrack;
        /// <summary>Shell fragments thrown when the shell opened (tests).</summary>
        public int ShardsThrown { get => articulated != null ? articulated.Shards : shardsThrown; private set => shardsThrown = value; }
        private int shardsThrown;
        /// <summary>True when the visuals are built (articulated rig, concept-art warp meshes or the legacy cutout rig).</summary>
        public bool IsBuilt => articulated != null || (warpMode ? warpA != null : rig != null && rig.IsBuilt);
        public bool UsesConceptArt => warpMode || articulated != null;
        private CrimsonSentinelRig2D articulated;

        public const string ConceptArtPath = "Enemies/v2/sentinel";
        /// <summary>Redesign (09_docs/Boss_Act1_Redesign): phase I and phase II of the same body, same canvas.</summary>
        public const string RedesignPath = "Enemies/v3/sentinel";

        public static BossRigAnimator2D Attach(CrimsonSentinelBoss2D boss)
        {
            // the articulated Sentinel (Codex's production pieces, Resources/Enemies/v4) comes first
            if (Resources.Load<TextAsset>(CrimsonSentinelRig2D.RigPath) != null)
            {
                var articulatedAnimator = UnityObjectExtensions2D.GetOrAdd<BossRigAnimator2D>(boss.gameObject);
                if (articulatedAnimator.InitializeArticulated(boss))
                {
                    ContactShadow2D.Attach(boss.gameObject, 3.4f, 0f, .55f);
                    return articulatedAnimator;
                }
            }
            // Act I concept sheet (2026-11-15): the Sentinel drawn by the art direction, animated as
            // two deforming meshes (shell / exposed core) driven by a procedural pose per state.
            bool redesignArt = Resources.Load<Texture2D>(RedesignPath + "_p1") != null && Resources.Load<Texture2D>(RedesignPath + "_p2") != null;
            if (redesignArt || Resources.Load<Texture2D>(ConceptArtPath) != null && Resources.Load<Texture2D>(ConceptArtPath + "_core") != null)
            {
                var concept = UnityObjectExtensions2D.GetOrAdd<BossRigAnimator2D>(boss.gameObject);
                concept.InitializeConcept(boss);
                ContactShadow2D.Attach(boss.gameObject, 3.4f, 0f, .55f);
                return concept;
            }
            var rig = UnityObjectExtensions2D.GetOrAdd<CutoutRig2D>(boss.gameObject);
            if (!rig.Build(Kind)) return null;
            var visual = boss.transform.Find("Visual");
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (rig.Sorting != null) rig.Sorting.sortingOrder = 15;
            // the boss prefab is scaled down; keep the rebuilt parts at their authored ~3 u height
            var lossy = boss.transform.lossyScale;
            rig.BaseScale = new Vector3(1f / Mathf.Max(.01f, Mathf.Abs(lossy.x)), 1f / Mathf.Max(.01f, Mathf.Abs(lossy.y)), 1f);
            rig.SetFacing(1);
            var animator = UnityObjectExtensions2D.GetOrAdd<BossRigAnimator2D>(boss.gameObject);
            animator.Initialize(boss, rig);
            ContactShadow2D.Attach(boss.gameObject, 2.6f, 0f, .5f);
            return animator;
        }

        private void Initialize(CrimsonSentinelBoss2D owner, CutoutRig2D cutout)
        {
            boss = owner;
            rig = cutout;
            health = GetComponent<CombatHealth2D>();
            if (health != null)
            {
                health.RefreshRenderers();
                health.Damaged += (_, _, _) => { flinch = 1f; hitFlash = 1f; };
            }
            var torso = rig.Bone("torso");
            if (torso != null)
            {
                var rigDef = JsonUtility.FromJson<CutoutRigDef2D>(Resources.Load<TextAsset>($"Characters/{Kind}_rig").text);
                CutoutBoneDef2D torsoDef = null;
                foreach (var b in rigDef.bones) if (b.name == "torso") torsoDef = b;
                var crackTex = Resources.Load<Texture2D>($"Characters/{Kind}/torso_cracks");
                if (crackTex != null && torsoDef != null)
                {
                    cracks = CreatePart("Phase II fissures", torso, Sprite.Create(crackTex, new Rect(0, 0, crackTex.width, crackTex.height),
                        new Vector2(torsoDef.pivot[0], torsoDef.pivot[1]), rigDef.pixelsPerUnit, 0, SpriteMeshType.FullRect), torsoDef.order + 1, Vector3.zero);
                }
                var coreTex = Resources.Load<Texture2D>($"Characters/{Kind}/core");
                if (coreTex != null)
                {
                    core = CreatePart("Exposed core", torso, Sprite.Create(coreTex, new Rect(0, 0, coreTex.width, coreTex.height), new Vector2(.5f, .5f), 256f / .42f), torsoDef != null ? torsoDef.order + 2 : 22, CoreLocal);
                    coreLight = WorldPickup2D.AddGlow(core.gameObject, new Color(1f, .45f, .38f), 2.6f, 0f);
                }
                telegraphLight = WorldPickup2D.AddGlow(torso.gameObject, new Color(1f, .25f, .25f), 4.2f, 0f);
            }
            SetPhaseTwo(false, false);
            PlayState("idle");
        }

        private SpriteRenderer CreatePart(string name, Transform parent, Sprite sprite, int order, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            var any = rig.PartRenderer("torso");
            if (any != null) { r.sortingLayerID = any.sortingLayerID; r.sharedMaterial = any.sharedMaterial; }
            return r;
        }

        /// <summary>Phase II look. <paramref name="animate"/> plays the cracking reveal.</summary>
        public void SetPhaseTwo(bool on, bool animate)
        {
            if (articulated != null) { phaseTwo = on; articulated.SetPhaseTwo(on, animate); return; }
            if (warpMode)
            {
                phaseTwo = on;
                phaseReveal = on && animate ? 0f : -1f;
                if (!animate) warpBAlpha = on ? 1f : 0f;
                if (!on) preCrack = 0f;
                if (redesign && on && animate) ThrowShards();
                if (redesign) ApplyRevealTint(Color.white);
                return;
            }
            phaseTwo = on;
            phaseReveal = on && animate ? 0f : -1f;
            float a = on && !animate ? 1f : 0f;
            if (cracks != null) cracks.color = new Color(1f, 1f, 1f, a);
            if (core != null) { core.color = new Color(1f, 1f, 1f, a); core.transform.localScale = Vector3.one * (a > 0f ? 1f : .2f); }
            if (coreLight != null) coreLight.intensity = a * 1.2f;
        }

        public void FadeOut(float seconds)
        {
            fadeSpeed = 1f / Mathf.Max(.05f, seconds);
            articulated?.FadeOut(seconds);
        }

        /// <summary>The articulated rig on its own art root (feet at the boss root, compensating the prefab's scale).</summary>
        private bool InitializeArticulated(CrimsonSentinelBoss2D owner)
        {
            boss = owner;
            health = GetComponent<CombatHealth2D>();
            var legacyVisual = boss.transform.Find("Visual");
            var lossy = boss.transform.lossyScale;
            compensation = new Vector3(1f / Mathf.Max(.01f, Mathf.Abs(lossy.x)), 1f / Mathf.Max(.01f, Mathf.Abs(lossy.y)), 1f);
            artRoot = new GameObject("Sentinel art (articulated)").transform;
            artRoot.SetParent(boss.transform, false);
            artRoot.localScale = compensation;
            artBody = new GameObject("Body (feet pivot)").transform;
            artBody.SetParent(artRoot, false);
            articulated = CrimsonSentinelRig2D.Build(boss, artBody);
            if (articulated == null)
            {
                Destroy(artRoot.gameObject);
                artRoot = artBody = null;
                return false;
            }
            if (legacyVisual != null)
                foreach (var r in legacyVisual.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            warpState = boss.AnimationState;
            UpdateArticulated();
            return true;
        }

        private void UpdateArticulated()
        {
            if (boss == null || articulated == null) return;
            warpState = boss.AnimationState;
            artRoot.localScale = new Vector3(compensation.x * (boss.Facing >= 0 ? 1f : -1f), compensation.y, 1f);   // art faces right
            articulated.Tick(Time.deltaTime);
        }

        private void PlayState(string state)
        {
            var next = CutoutClipLibrary2D.Get("sentinel." + state) ?? CutoutClipLibrary2D.Get("sentinel.idle");
            if (next == null) return;
            if (next == clip && state == clipState) return;
            from.Clear();
            foreach (var kv in output) from[kv.Key] = kv.Value;
            // fast blends into strikes (no mushy impacts), soft blends into idles and recoveries
            blendDuration = blend = state is "slam" or "burst" or "shoot" or "wall_hit" or "land" ? .04f : state.EndsWith("windup") ? .1f : .18f;
            clip = next;
            clipState = state;
            time = 0f;
        }

        private void LateUpdate()
        {
            if (articulated != null) { UpdateArticulated(); return; }
            if (warpMode) { UpdateConcept(); return; }
            if (boss == null || rig == null || !rig.IsBuilt) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            rig.SetFacing(-boss.Facing);   // source art faces left
            string state = boss.AnimationState;
            if (state != clipState) PlayState(state);
            if (clip == null) return;
            time += dt;
            clip.Sample(time, sampled);
            foreach (var k in new List<string>(output.Keys)) output[k] = 0f;
            foreach (var kv in sampled) output[kv.Key] = kv.Value;
            if (blend > 0f)
            {
                blend -= dt;
                float w = 1f - Mathf.Clamp01(blend / blendDuration);
                w = w * w * (3f - 2f * w);
                foreach (var kv in from)
                {
                    output.TryGetValue(kv.Key, out float to);
                    output[kv.Key] = Mathf.LerpAngle(kv.Value, to, w);
                }
            }
            // additive flinch layer: the body recoils but the attack keeps its timing
            flinch = Mathf.Max(0f, flinch - dt * 5f);
            if (flinch > 0f)
            {
                Add("torso", -9f * flinch);
                Add("head", -7f * flinch);
                Add("spikes", -10f * flinch);
                Add("_x", .05f * flinch);
            }
            // enraged: restless core breathing on the plates
            if (phaseTwo && boss.State != BossState2D.Dying && boss.State != BossState2D.Dead)
                Add("spikes", Mathf.Sin(Time.time * 9f) * 3f);
            rig.ApplyPose(output);
            UpdateTint(dt);
            UpdatePhaseReveal(dt);
            UpdateStunSparks();
        }

        private void Add(string channel, float value)
        {
            output.TryGetValue(channel, out float v);
            output[channel] = v + value;
        }

        private void UpdateTint(float dt)
        {
            hitFlash = Mathf.Max(0f, hitFlash - dt * 7f);
            Color m = Color.white;
            if (boss.IsTelegraphing)
            {
                float k = .5f + .5f * Mathf.Sin(Time.time * (boss.Enraged ? 30f : 22f));
                m = Color.Lerp(Color.white, new Color(1.25f, .62f, .62f, 1f), .35f + .4f * k);
            }
            if (boss.State == BossState2D.Stunned) m = Color.Lerp(m, new Color(.8f, .8f, 1f, 1f), .35f);
            if (hitFlash > 0f) m = Color.Lerp(m, new Color(2f, 1.8f, 1.8f, 1f), hitFlash * .7f);
            if (fadeSpeed > 0f) fade = Mathf.Max(0f, fade - dt * fadeSpeed);
            m.a = fade;
            rig.SetColorMultiplier(m);
            if (telegraphLight != null)
                telegraphLight.intensity = Mathf.MoveTowards(telegraphLight.intensity, boss.IsTelegraphing ? 1.4f : 0f, dt * 8f);
            if (cracks != null && phaseTwo && phaseReveal < 0f) cracks.color = new Color(1f, 1f, 1f, fade);
            if (core != null && phaseTwo)
            {
                float pulse = 1f + .08f * Mathf.Sin(Time.time * 6.5f) + (boss.IsTelegraphing ? .12f * Mathf.Sin(Time.time * 26f) : 0f);
                if (phaseReveal < 0f) core.transform.localScale = Vector3.one * pulse;
                core.color = new Color(1f, 1f, 1f, phaseReveal < 0f ? fade : core.color.a);
                if (coreLight != null && phaseReveal < 0f) coreLight.intensity = (1.1f + .35f * Mathf.Sin(Time.time * 6.5f)) * fade;
            }
        }

        private void UpdatePhaseReveal(float dt)
        {
            if (phaseReveal < 0f) return;
            phaseReveal += dt;
            float u = Mathf.Clamp01(phaseReveal / .9f);
            if (cracks != null) cracks.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 1.6f));
            if (core != null)
            {
                float pop = u < .6f ? Mathf.Lerp(.2f, 1.25f, u / .6f) : Mathf.Lerp(1.25f, 1f, (u - .6f) / .4f);
                core.transform.localScale = Vector3.one * pop;
                core.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 2f));
            }
            if (coreLight != null) coreLight.intensity = 2.4f * (1f - u) + 1.1f * u;
            if (u >= 1f) phaseReveal = -1f;
        }

        private void UpdateStunSparks()
        {
            bool stunned = boss.State == BossState2D.Stunned;
            if (stunned && stunSparks == null)
            {
                var head = rig.Bone("head");
                stunSparks = new GameObject("Stun sparks").transform;
                stunSparks.SetParent(head != null ? head : transform, false);
                stunSparks.localPosition = new Vector3(.05f, .75f, 0f);
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Spark");
                    go.transform.SetParent(stunSparks, false);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = WorldArt2D.Get("glow_soft");
                    r.color = new Color(1f, .95f, .55f, .95f);
                    r.sortingOrder = 40;
                    go.transform.localScale = Vector3.one * (.3f / Mathf.Max(.01f, r.sprite.bounds.size.x));
                }
            }
            else if (!stunned && stunSparks != null)
            {
                Destroy(stunSparks.gameObject);
                stunSparks = null;
            }
            if (stunSparks == null) return;
            for (int i = 0; i < stunSparks.childCount; i++)
            {
                float a = Time.time * 5f + i * 2.094f;
                stunSparks.GetChild(i).localPosition = new Vector3(Mathf.Cos(a) * .55f, Mathf.Sin(a) * .18f, 0f);
            }
        }
    
        // ================================================================== concept-art mode
        private bool warpMode;
        private WarpSprite2D warpA, warpB;
        private Transform artRoot, artBody;
        private Vector3 compensation = Vector3.one;
        private string warpState = "idle";
        private float warpBAlpha;
        private Light2D conceptCoreLight;
        private float stateClock;
        // spring-smoothed pose (target set per state): crouch y, lean, squash, head, blade wave, puff, shift
        private readonly float[] poseValue = new float[7], poseVel = new float[7], poseTarget = new float[7];
        private const int PY = 0, PLean = 1, PSquash = 2, PHead = 3, PBlade = 4, PPuff = 5, PX = 6;
        private const float HeightShell = 4.4f, HeightCore = 4.0f;
        private static readonly Vector2 CoreUV = new Vector2(.584f, .422f);
        private Vector2 coreUV = CoreUV;

        // ---- redesign (v3): the same body in both phases; phase II opens from the core outward, it never swaps creatures
        private bool redesign;
        private WarpSprite2D warpCracks;
        private float[] revealOrder, alphaP1, alphaP2, alphaCracks;
        private float preCrack;                       // fissures spreading under the closed shell (start of the transformation)
        private const float RevealSeconds = 1.0f, RevealFront = .12f, CrackResidual = .32f;
        private Texture2D shardTexture;
        private readonly List<(Rect rect, Vector2 uv)> shardDefs = new List<(Rect, Vector2)>();
        private float canvasHeightPx = 1f;
        private Material artMaterial;
        private int artLayer;

        [System.Serializable] private sealed class ShardMeta { public float u, v, x, y, w, h; }
        [System.Serializable] private sealed class RedesignMeta { public float width, height, coreU, coreV; public ShardMeta[] shards; }

        private void InitializeConcept(CrimsonSentinelBoss2D owner)
        {
            warpMode = true;
            boss = owner;
            health = GetComponent<CombatHealth2D>();
            if (health != null) health.Damaged += (_, _, _) => { flinch = 1f; hitFlash = 1f; };
            var legacyVisual = boss.transform.Find("Visual");
            Material material = null;
            int layer = 0;
            if (legacyVisual != null)
                foreach (var r in legacyVisual.GetComponentsInChildren<Renderer>(true))
                {
                    if (material == null && r is SpriteRenderer sr) { material = sr.sharedMaterial; layer = sr.sortingLayerID; }
                    r.enabled = false;
                }
            if (material == null)
                foreach (var r in FindObjectsByType<SpriteRenderer>()) if (r.sharedMaterial != null) { material = r.sharedMaterial; layer = r.sortingLayerID; break; }

            var lossy = boss.transform.lossyScale;
            compensation = new Vector3(1f / Mathf.Max(.01f, Mathf.Abs(lossy.x)), 1f / Mathf.Max(.01f, Mathf.Abs(lossy.y)), 1f);
            artRoot = new GameObject("Sentinel art (concept sheet)").transform;
            artRoot.SetParent(boss.transform, false);
            artRoot.localScale = compensation;
            artBody = new GameObject("Body (feet pivot)").transform;
            artBody.SetParent(artRoot, false);

            artMaterial = material;
            artLayer = layer;
            redesign = Resources.Load<Texture2D>(RedesignPath + "_p1") != null && Resources.Load<Texture2D>(RedesignPath + "_p2") != null;
            Vector2 sizeB;
            if (redesign)
            {
                var metaAsset = Resources.Load<TextAsset>(RedesignPath + "_meta");
                var meta = metaAsset != null ? JsonUtility.FromJson<RedesignMeta>(metaAsset.text) : null;
                if (meta != null) { coreUV = new Vector2(meta.coreU, meta.coreV); canvasHeightPx = Mathf.Max(1f, meta.height); }
                // three meshes on one grid and one set of deformers: they bend together, so they always line up
                warpA = BuildWarp("v3/sentinel_p1", HeightShell, material, layer, 15, out _, 40, 26);
                warpB = BuildWarp("v3/sentinel_p2", HeightShell, material, layer, 16, out sizeB, 40, 26);
                if (Resources.Load<Texture2D>(RedesignPath + "_cracks") != null)
                    warpCracks = BuildWarp("v3/sentinel_cracks", HeightShell, material, layer, 17, out _, 40, 26);
                foreach (var w in new[] { warpA, warpB, warpCracks }) if (w != null) AddDeformers(w, true, coreUV);
                BuildRevealOrder();
                shardTexture = Resources.Load<Texture2D>(RedesignPath + "_shards");
                if (meta?.shards != null && shardTexture != null)
                    foreach (var s in meta.shards) shardDefs.Add((new Rect(s.x, s.y, s.w, s.h), new Vector2(s.u, s.v)));
            }
            else
            {
                warpA = BuildWarp("sentinel", HeightShell, material, layer, 15, out _);
                warpB = BuildWarp("sentinel_core", HeightCore, material, layer, 16, out sizeB);
                AddDeformers(warpA, false, CoreUV);
                AddDeformers(warpB, true, CoreUV);
            }
            // the exposed core of phase II carries its own light
            var coreObject = new GameObject("Exposed core light");
            coreObject.transform.SetParent(warpB.transform, false);
            coreObject.transform.localPosition = new Vector3((coreUV.x - .5f) * sizeB.x, (coreUV.y - .5f) * sizeB.y, 0f);
            conceptCoreLight = WorldPickup2D.AddGlow(coreObject, new Color(.35f, 1f, .85f), 3.2f, 0f);
            telegraphLight = WorldPickup2D.AddGlow(artBody.gameObject, new Color(1f, .25f, .25f), 5f, 0f);
            telegraphLight.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            warpBAlpha = 0f;
            UpdateConcept();
        }

        private WarpSprite2D BuildWarp(string name, float height, Material material, int layer, int order, out Vector2 spriteSize,
            int columns = 28, int rows = 18)
        {
            string path = name.Contains("/") ? name : "v2/" + name;
            var sprite = EnemyArt2D.Get(path);
            var normal = Resources.Load<Texture2D>("Enemies/" + path + "_n");
            var warp = WarpSprite2D.Create(artBody, sprite, material, layer, order, columns, rows, normal);
            float scale = height / Mathf.Max(.01f, sprite.bounds.size.y);
            warp.transform.localScale = Vector3.one * scale;
            warp.transform.localPosition = new Vector3(0f, height * .5f, 0f);
            spriteSize = sprite.bounds.size;
            return warp;
        }

        private static void AddDeformers(WarpSprite2D warp, bool core, Vector2 coreAt)
        {
            // art faces right: trailing blades on the left half, head top-right
            warp.Deformers.Add(new WarpDeformer2D { Type = "wave", Channel = "blades", U0 = 0f, U1 = .6f, V0 = .25f, V1 = 1f, Feather = .1f, Frequency = 1.1f, Speed = 3.2f, TipFromStart = true });
            warp.Deformers.Add(new WarpDeformer2D { Type = "wave", Channel = "front", U0 = .6f, U1 = 1f, V0 = .15f, V1 = .85f, Feather = .08f, Frequency = 1.4f, Speed = 4f });
            warp.Deformers.Add(new WarpDeformer2D { Type = "bend", Channel = "head", U0 = .74f, U1 = 1f, V0 = .5f, V1 = 1f, Feather = .08f, PivotU = .76f, PivotV = .62f });
            warp.Deformers.Add(new WarpDeformer2D { Type = "inflate", Channel = "breathe", PivotU = .55f, PivotV = .5f, Radius = .45f });
            if (core) warp.Deformers.Add(new WarpDeformer2D { Type = "inflate", Channel = "core", PivotU = coreAt.x, PivotV = coreAt.y, Radius = .12f });
        }

        /// <summary>Pose targets per animation state: crouch, lean, squash, head, blades, puff, shift.</summary>
        private void PoseFor(string s, float t)
        {
            float breathe = Mathf.Sin(t * 1.7f);
            float[] p = poseTarget;
            p[PY] = 0f; p[PLean] = 0f; p[PSquash] = 0f; p[PHead] = breathe * 2f; p[PBlade] = .035f + .01f * breathe; p[PPuff] = .025f * breathe; p[PX] = 0f;
            switch (s)
            {
                case "walk": case "walk_enraged": p[PY] = Mathf.Abs(Mathf.Sin(t * 5f)) * .08f; p[PLean] = -6f; p[PBlade] = .05f; break;
                case "roar": p[PLean] = 10f; p[PHead] = 18f; p[PBlade] = .09f; p[PPuff] = .07f; break;
                case "detect": p[PHead] = 8f; break;
                case "slam_windup": p[PY] = .25f; p[PLean] = 12f; p[PSquash] = -.05f; p[PHead] = 14f; p[PBlade] = .08f; break;
                case "slam": p[PY] = -.25f; p[PLean] = -16f; p[PSquash] = .1f; p[PHead] = -10f; p[PBlade] = .02f; break;
                case "charge_windup": p[PY] = -.15f; p[PLean] = -8f; p[PSquash] = .06f; p[PX] = -.25f; p[PBlade] = .06f; break;
                case "charge": p[PLean] = -20f; p[PSquash] = -.08f; p[PHead] = -8f; p[PBlade] = .1f; break;
                case "wall_hit": p[PLean] = 14f; p[PSquash] = .12f; p[PHead] = 20f; break;
                case "jump_windup": p[PY] = -.3f; p[PSquash] = .14f; p[PLean] = -4f; break;
                case "jump": p[PSquash] = -.12f; p[PLean] = 6f; p[PBlade] = .07f; break;
                case "fall": p[PSquash] = -.05f; p[PLean] = -6f; p[PBlade] = .09f; break;
                case "land": p[PY] = -.2f; p[PSquash] = .16f; p[PLean] = -6f; break;
                case "burst_windup": p[PY] = -.1f; p[PPuff] = -.04f; p[PLean] = 6f; p[PBlade] = .02f; break;
                case "burst": p[PPuff] = .14f; p[PBlade] = .12f; p[PHead] = 16f; break;
                case "shoot_windup": p[PLean] = 8f; p[PHead] = 12f; p[PPuff] = .05f; break;
                case "shoot": p[PLean] = -6f; p[PPuff] = .1f; p[PBlade] = .08f; break;
                case "recover": p[PY] = -.12f; p[PLean] = -6f; p[PHead] = -10f; p[PBlade] = .025f; break;
                case "stunned": p[PY] = -.35f; p[PLean] = -12f; p[PHead] = -22f + Mathf.Sin(t * 3f) * 4f; p[PBlade] = .015f; p[PSquash] = .06f; break;
                case "phase":
                    if (redesign && !phaseTwo)
                    {
                        // it stops and curls in on itself; the light pulses under the closed plates
                        p[PY] = -.3f; p[PSquash] = .1f; p[PLean] = 7f + Mathf.Sin(t * 34f) * 1.5f; p[PHead] = -14f; p[PBlade] = .02f; p[PPuff] = -.03f;
                    }
                    else { p[PLean] = Mathf.Sin(t * 30f) * 3f; p[PHead] = 20f; p[PPuff] = .1f; p[PBlade] = .12f; }
                    break;
                case "hurt": p[PLean] = 8f; p[PHead] = 10f; break;
                case "idle_enraged": p[PBlade] = .06f + .02f * Mathf.Sin(t * 6f); p[PPuff] = .04f * Mathf.Sin(t * 3.5f); break;
                case "dying": p[PY] = -.9f * Mathf.Clamp01(t / 1.2f); p[PLean] = -24f * Mathf.Clamp01(t / 1.2f); p[PHead] = -30f; p[PBlade] = .01f; p[PSquash] = .1f; break;
                case "dead": p[PY] = -.9f; p[PLean] = -24f; p[PHead] = -30f; p[PBlade] = 0f; p[PSquash] = .1f; break;
            }
            // phase II stance: the same body lower and leaning in, claws forward (more pressure, same silhouette)
            if (redesign && phaseTwo && s != "phase" && s != "dying" && s != "dead") { p[PY] -= .08f; p[PLean] -= 5f; p[PX] += .1f; }
        }

        private void UpdateConcept()
        {
            if (boss == null || warpA == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            string state = boss.AnimationState;
            if (state != warpState) { warpState = state; stateClock = 0f; }
            stateClock += dt;
            PoseFor(warpState, warpState == "dying" ? stateClock : Time.time);
            // the transformation begins under the closed shell: fissures spread from the core before it opens
            if (redesign && warpState == "phase" && !phaseTwo) preCrack = Mathf.Clamp01(stateClock / RevealSeconds);
            bool strike = warpState is "slam" or "charge" or "burst" or "shoot" or "land" or "wall_hit";
            float k = strike ? 420f : 140f, d = strike ? 28f : 18f;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 8);
            float h = dt / steps;
            for (int i = 0; i < poseValue.Length; i++)
                for (int s = 0; s < steps; s++)
                {
                    poseVel[i] += (k * (poseTarget[i] - poseValue[i]) - d * poseVel[i]) * h;
                    poseValue[i] += poseVel[i] * h;
                }
            flinch = Mathf.Max(0f, flinch - dt * 5f);
            artRoot.localScale = new Vector3(compensation.x * (boss.Facing >= 0 ? 1f : -1f), compensation.y, 1f);   // art faces right
            float squash = poseValue[PSquash] + flinch * .05f;
            artBody.localPosition = new Vector3(poseValue[PX] - flinch * .08f, poseValue[PY], 0f);
            artBody.localRotation = Quaternion.Euler(0f, 0f, -poseValue[PLean] + flinch * 6f);
            artBody.localScale = new Vector3(1f + squash * .6f, 1f - squash, 1f);
            foreach (var w in new[] { warpA, warpB })
            {
                w.SetChannel("blades", poseValue[PBlade]);
                w.SetChannel("front", poseValue[PBlade] * .6f);
                w.SetChannel("head", poseValue[PHead] - flinch * 10f);
                w.SetChannel("breathe", poseValue[PPuff]);
                w.SetChannel("core", phaseTwo ? .08f + .05f * Mathf.Sin(Time.time * 6.5f) + (boss.IsTelegraphing ? .06f * Mathf.Sin(Time.time * 26f) : 0f) : 0f);
            }

            // phase II: v2 cross-fades the shell into the core view; the redesign opens the same body from the core outward
            float revealSeconds = redesign ? RevealSeconds : .9f;
            if (phaseReveal >= 0f)
            {
                phaseReveal += dt;
                warpBAlpha = Mathf.Clamp01(phaseReveal / revealSeconds);
                if (phaseReveal >= revealSeconds) phaseReveal = -1f;
            }
            else if (phaseTwo) warpBAlpha = Mathf.MoveTowards(warpBAlpha, 1f, dt * 2f);
            if (fadeSpeed > 0f) fade = Mathf.Max(0f, fade - dt * fadeSpeed);
            hitFlash = Mathf.Max(0f, hitFlash - dt * 7f);
            Color m = Color.white;
            if (boss.IsTelegraphing)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.time * (boss.Enraged ? 30f : 22f));
                m = Color.Lerp(Color.white, new Color(1f, .55f, .55f, 1f), .3f + .45f * pulse);
            }
            if (boss.State == BossState2D.Stunned) m = Color.Lerp(m, new Color(.8f, .82f, 1f, 1f), .35f);
            if (hitFlash > 0f) m = Color.Lerp(m, Color.white, hitFlash);
            if (redesign) ApplyRevealTint(new Color(m.r, m.g, m.b, fade));
            else
            {
                warpA.SetTint(new Color(m.r, m.g, m.b, fade * (1f - warpBAlpha)));
                warpB.SetTint(new Color(m.r, m.g, m.b, fade * warpBAlpha));
            }
            if (conceptCoreLight != null) conceptCoreLight.intensity = warpBAlpha * fade * (1.2f + .4f * Mathf.Sin(Time.time * 6.5f)) + (phaseReveal >= 0f ? 1.5f * (1f - warpBAlpha) : 0f)
                // before it opens: the light beats under the closed plates, faster as the fissures spread
                + (redesign && !phaseTwo ? preCrack * fade * (.5f + .5f * Mathf.Sin(Time.time * (8f + 10f * preCrack))) * 1.4f : 0f);
            if (telegraphLight != null) telegraphLight.intensity = Mathf.MoveTowards(telegraphLight.intensity, boss.IsTelegraphing ? 1.5f : 0f, dt * 8f);
            UpdateConceptStunSparks();
        }

        // ================================================================== redesign: reveal and shell fragments
        /// <summary>Order in which each vertex opens: distance from the core (aspect-correct) plus a little grain, so the
        /// front is ragged like a fracture, not a perfect circle.</summary>
        private void BuildRevealOrder()
        {
            int n = warpB.VertexCount;
            revealOrder = new float[n];
            alphaP1 = new float[n];
            alphaP2 = new float[n];
            alphaCracks = new float[n];
            float aspect = warpB.Size.x / Mathf.Max(.01f, warpB.Size.y);
            float max = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 uv = warpB.VertexUV(i);
                float d = Vector2.Distance(new Vector2(uv.x * aspect, uv.y), new Vector2(coreUV.x * aspect, coreUV.y));
                revealOrder[i] = d;
                max = Mathf.Max(max, d);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 uv = warpB.VertexUV(i);
                float grain = Mathf.Repeat(Mathf.Sin(uv.x * 127.1f + uv.y * 311.7f) * 43758.5453f, 1f);
                revealOrder[i] = Mathf.Clamp01(revealOrder[i] / Mathf.Max(.01f, max)) * .86f + grain * .14f;
            }
        }

        private static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>
        /// Phase I body, phase II body and the fissures, per vertex. Closed: only phase I. Opening: phase II spreads from the
        /// core behind a glowing fracture front (each point switches once, locally — never the whole body at once). Open:
        /// only phase II, the fissures still glowing faintly.
        /// </summary>
        private void ApplyRevealTint(Color m)
        {
            if (revealOrder == null) return;
            bool settledClosed = !phaseTwo && preCrack <= 0f;
            bool settledOpen = phaseTwo && phaseReveal < 0f && warpBAlpha >= 1f;
            if (settledClosed)
            {
                warpA.SetTint(m);
                warpB.SetTint(new Color(m.r, m.g, m.b, 0f));
                warpCracks?.SetTint(new Color(m.r, m.g, m.b, 0f));
                return;
            }
            if (settledOpen)
            {
                warpA.SetTint(new Color(m.r, m.g, m.b, 0f));
                warpB.SetTint(m);
                float pulse = CrackResidual + .1f * Mathf.Sin(Time.time * 6.5f) + (boss.IsTelegraphing ? .15f : 0f);
                warpCracks?.SetTint(new Color(m.r, m.g, m.b, m.a * pulse));
                return;
            }
            float front = phaseTwo ? warpBAlpha * (1f + RevealFront * 2f) : -1f;   // the opening front, past the far edge at 1
            float crackReach = preCrack * .42f;                                     // fissures under the closed shell
            for (int i = 0; i < revealOrder.Length; i++)
            {
                float r = revealOrder[i];
                float open = phaseTwo ? Smooth01((front - r) / RevealFront) : 0f;
                alphaP2[i] = open;
                alphaP1[i] = 1f - open;
                float under = Smooth01((crackReach - r) / .08f) * .95f;
                float band = phaseTwo ? Mathf.Clamp01(1f - Mathf.Abs(front - r) / .16f) : 0f;
                alphaCracks[i] = Mathf.Max(Mathf.Max(under * (1f - open), band), open * CrackResidual);
            }
            warpA.SetTint(m, alphaP1);
            warpB.SetTint(m, alphaP2);
            warpCracks?.SetTint(m, alphaCracks);
        }

        /// <summary>World point of a spot of the art (uv of the shared canvas).</summary>
        private Vector3 ArtPoint(Vector2 uv) =>
            warpA.transform.TransformPoint(new Vector3((uv.x - .5f) * warpA.Size.x, (uv.y - .5f) * warpA.Size.y, 0f));

        /// <summary>The chest plates break away when the shell opens: real pieces of the phase-I shell, thrown outward.</summary>
        private void ThrowShards()
        {
            if (shardTexture == null || shardDefs.Count == 0 || warpA == null) return;
            Vector3 core = ArtPoint(coreUV);
            float ppu = canvasHeightPx / HeightShell;
            float facing = Mathf.Sign(artRoot.lossyScale.x);
            foreach (var (rect, uv) in shardDefs)
            {
                var go = new GameObject("Shell fragment");
                go.transform.position = ArtPoint(uv);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = Sprite.Create(shardTexture, rect, new Vector2(.5f, .5f), ppu);
                if (artMaterial != null) r.sharedMaterial = artMaterial;
                r.sortingLayerID = artLayer;
                r.sortingOrder = 18;
                go.transform.localScale = new Vector3(facing, 1f, 1f);
                Vector2 away = ((Vector2)(go.transform.position - core)).normalized;
                if (away.sqrMagnitude < .01f) away = Vector2.up;
                go.AddComponent<SentinelShard2D>().Launch(away * Random.Range(3.5f, 6.5f) + Vector2.up * Random.Range(2.5f, 5f),
                    Random.Range(-420f, 420f));
                ShardsThrown++;
            }
        }

        private void UpdateConceptStunSparks()
        {
            bool stunned = boss.State == BossState2D.Stunned;
            if (stunned && stunSparks == null)
            {
                stunSparks = new GameObject("Stun sparks").transform;
                stunSparks.SetParent(artBody, false);
                stunSparks.localPosition = new Vector3(.9f, 3.6f, 0f);
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Spark");
                    go.transform.SetParent(stunSparks, false);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = WorldArt2D.Get("glow_soft");
                    r.color = new Color(1f, .95f, .55f, .95f);
                    r.sortingOrder = 40;
                    go.transform.localScale = Vector3.one * (.35f / Mathf.Max(.01f, r.sprite.bounds.size.x));
                }
            }
            else if (!stunned && stunSparks != null) { Destroy(stunSparks.gameObject); stunSparks = null; }
            if (stunSparks == null) return;
            for (int i = 0; i < stunSparks.childCount; i++)
            {
                float a = Time.time * 5f + i * 2.094f;
                stunSparks.GetChild(i).localPosition = new Vector3(Mathf.Cos(a) * .7f, Mathf.Sin(a) * .22f, 0f);
            }
        }
}
}
