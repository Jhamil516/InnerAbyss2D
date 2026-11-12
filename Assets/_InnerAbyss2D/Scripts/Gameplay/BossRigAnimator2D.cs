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

        public string CurrentClipName => clip?.Name;
        public CutoutRig2D Rig => rig;
        public bool CoreVisible => core != null && core.enabled && core.color.a > .5f;

        public static BossRigAnimator2D Attach(CrimsonSentinelBoss2D boss)
        {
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
    }
}
