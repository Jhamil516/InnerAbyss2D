using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Drives the Crimson Sentinel's hierarchical cutout rig (12 parts rebuilt from the boss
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

        public string CurrentClipName => warpMode ? "sentinel." + warpState : clip?.Name;
        public CutoutRig2D Rig => rig;
        public bool CoreVisible => warpMode ? phaseTwo && warpB != null && warpBAlpha > .5f : core != null && core.enabled && core.color.a > .5f;
        /// <summary>True when the visuals are built (concept-art warp meshes or the legacy cutout rig).</summary>
        public bool IsBuilt => warpMode ? warpA != null : rig != null && rig.IsBuilt;
        public bool UsesConceptArt => warpMode;

        public const string ConceptArtPath = "Enemies/v2/sentinel";

        public static BossRigAnimator2D Attach(CrimsonSentinelBoss2D boss)
        {
            // Act I concept sheet (2026-11-15): the Sentinel drawn by the art direction, animated as
            // two deforming meshes (shell / exposed core) driven by a procedural pose per state.
            if (Resources.Load<Texture2D>(ConceptArtPath) != null && Resources.Load<Texture2D>(ConceptArtPath + "_core") != null)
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
            if (warpMode)
            {
                phaseTwo = on;
                phaseReveal = on && animate ? 0f : -1f;
                if (!animate) warpBAlpha = on ? 1f : 0f;
                return;
            }
            phaseTwo = on;
            phaseReveal = on && animate ? 0f : -1f;
            float a = on && !animate ? 1f : 0f;
            if (cracks != null) cracks.color = new Color(1f, 1f, 1f, a);
            if (core != null) { core.color = new Color(1f, 1f, 1f, a); core.transform.localScale = Vector3.one * (a > 0f ? 1f : .2f); }
            if (coreLight != null) coreLight.intensity = a * 1.2f;
        }

        public void FadeOut(float seconds) => fadeSpeed = 1f / Mathf.Max(.05f, seconds);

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

            warpA = BuildWarp("sentinel", HeightShell, material, layer, 15, out _);
            warpB = BuildWarp("sentinel_core", HeightCore, material, layer, 16, out var sizeB);
            AddDeformers(warpA, false);
            AddDeformers(warpB, true);
            // the exposed core of phase II carries its own light
            var coreObject = new GameObject("Exposed core light");
            coreObject.transform.SetParent(warpB.transform, false);
            coreObject.transform.localPosition = new Vector3((CoreUV.x - .5f) * sizeB.x, (CoreUV.y - .5f) * sizeB.y, 0f);
            conceptCoreLight = WorldPickup2D.AddGlow(coreObject, new Color(.35f, 1f, .85f), 3.2f, 0f);
            telegraphLight = WorldPickup2D.AddGlow(artBody.gameObject, new Color(1f, .25f, .25f), 5f, 0f);
            telegraphLight.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            warpBAlpha = 0f;
            UpdateConcept();
        }

        private WarpSprite2D BuildWarp(string name, float height, Material material, int layer, int order, out Vector2 spriteSize)
        {
            var sprite = EnemyArt2D.Get("v2/" + name);
            var normal = Resources.Load<Texture2D>("Enemies/v2/" + name + "_n");
            var warp = WarpSprite2D.Create(artBody, sprite, material, layer, order, 28, 18, normal);
            float scale = height / Mathf.Max(.01f, sprite.bounds.size.y);
            warp.transform.localScale = Vector3.one * scale;
            warp.transform.localPosition = new Vector3(0f, height * .5f, 0f);
            spriteSize = sprite.bounds.size;
            return warp;
        }

        private static void AddDeformers(WarpSprite2D warp, bool core)
        {
            // art faces right: trailing blades on the left half, head top-right
            warp.Deformers.Add(new WarpDeformer2D { Type = "wave", Channel = "blades", U0 = 0f, U1 = .6f, V0 = .25f, V1 = 1f, Feather = .1f, Frequency = 1.1f, Speed = 3.2f, TipFromStart = true });
            warp.Deformers.Add(new WarpDeformer2D { Type = "wave", Channel = "front", U0 = .6f, U1 = 1f, V0 = .15f, V1 = .85f, Feather = .08f, Frequency = 1.4f, Speed = 4f });
            warp.Deformers.Add(new WarpDeformer2D { Type = "bend", Channel = "head", U0 = .74f, U1 = 1f, V0 = .5f, V1 = 1f, Feather = .08f, PivotU = .76f, PivotV = .62f });
            warp.Deformers.Add(new WarpDeformer2D { Type = "inflate", Channel = "breathe", PivotU = .55f, PivotV = .5f, Radius = .45f });
            if (core) warp.Deformers.Add(new WarpDeformer2D { Type = "inflate", Channel = "core", PivotU = CoreUV.x, PivotV = CoreUV.y, Radius = .12f });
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
                case "phase": p[PLean] = Mathf.Sin(t * 30f) * 3f; p[PHead] = 20f; p[PPuff] = .1f; p[PBlade] = .12f; break;
                case "hurt": p[PLean] = 8f; p[PHead] = 10f; break;
                case "idle_enraged": p[PBlade] = .06f + .02f * Mathf.Sin(t * 6f); p[PPuff] = .04f * Mathf.Sin(t * 3.5f); break;
                case "dying": p[PY] = -.9f * Mathf.Clamp01(t / 1.2f); p[PLean] = -24f * Mathf.Clamp01(t / 1.2f); p[PHead] = -30f; p[PBlade] = .01f; p[PSquash] = .1f; break;
                case "dead": p[PY] = -.9f; p[PLean] = -24f; p[PHead] = -30f; p[PBlade] = 0f; p[PSquash] = .1f; break;
            }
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

            // phase II: the shell gives way to the exposed core (cross-fade)
            if (phaseReveal >= 0f)
            {
                phaseReveal += dt;
                warpBAlpha = Mathf.Clamp01(phaseReveal / .9f);
                if (phaseReveal >= .9f) phaseReveal = -1f;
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
            warpA.SetTint(new Color(m.r, m.g, m.b, fade * (1f - warpBAlpha)));
            warpB.SetTint(new Color(m.r, m.g, m.b, fade * warpBAlpha));
            if (conceptCoreLight != null) conceptCoreLight.intensity = warpBAlpha * fade * (1.2f + .4f * Mathf.Sin(Time.time * 6.5f)) + (phaseReveal >= 0f ? 1.5f * (1f - warpBAlpha) : 0f);
            if (telegraphLight != null) telegraphLight.intensity = Mathf.MoveTowards(telegraphLight.intensity, boss.IsTelegraphing ? 1.5f : 0f, dt * 8f);
            UpdateConceptStunSparks();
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
