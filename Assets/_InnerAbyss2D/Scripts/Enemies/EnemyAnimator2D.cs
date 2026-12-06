using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Animates an enemy by mesh deformation (<see cref="WarpSprite2D"/>) with data clips
    /// (Resources/Enemies/enemy_clips.json) chosen from its AI state: idle, patrol, detect, chase,
    /// windup (anticipation), attack, recover, hurt, stunned, dead. Profiles with the deformer
    /// regions live in Resources/Enemies/enemy_profiles.json.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyAnimator2D : MonoBehaviour
    {
        private static Dictionary<string, object> profiles;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => profiles = null;

        private IAnimatedEnemy2D source;
        private CombatHealth2D health;
        private WarpSprite2D warp;
        private Transform warpTransform;
        private Vector3 warpBasePosition;
        private Vector3 warpBaseScale = Vector3.one;
        private SpriteRenderer shield;
        private Vector3 shieldBase;
        private SpriteRenderer tellGlow;   // a luminous pulse during the wind-up: reads even on red/pink art
        private string prefix;
        private string currentState;
        private CutoutClip2D clip;
        private float time;
        private float flash;
        private readonly Dictionary<string, float> sampled = new Dictionary<string, float>();
        private readonly Dictionary<string, float> output = new Dictionary<string, float>();
        private readonly Dictionary<string, float> from = new Dictionary<string, float>();
        private float blend, blendDuration;
        private readonly HashSet<string> deformerChannels = new HashSet<string>();
        private readonly List<string> keyScratch = new List<string>();

        public string Prefix => prefix;
        public string CurrentClipName => clip?.Name;
        public WarpSprite2D Warp => warp;
        /// <summary>The articulated body (Act I species with a "rig" in their profile), or null for the warped illustration.</summary>
        public EnemyRig2D Rig => rig;
        private EnemyRig2D rig;

        public static string ProfileFor(WaveEnemyKind2D kind) => kind switch
        {
            WaveEnemyKind2D.MacrophageTracker => "macrophage",
            WaveEnemyKind2D.SporeWisp => "spore",
            WaveEnemyKind2D.ImmuneSentinel => "immune",
            WaveEnemyKind2D.FloatingParasite => "parasite",
            _ => "fragment"
        };

        public static EnemyAnimator2D AttachTo(WaveEnemy2D enemy)
        {
            var animator = Attach(enemy.gameObject, enemy, string.IsNullOrEmpty(enemy.AnimationProfile) ? ProfileFor(enemy.Kind) : enemy.AnimationProfile);
            if (animator != null)
            {
                enemy.ExternalVisuals = true;
                enemy.ShieldBlocked += () => animator.flash = .6f;
                float width = enemy.Kind == WaveEnemyKind2D.ImmuneSentinel ? 1.15f : enemy.Kind == WaveEnemyKind2D.MacrophageTracker ? 1.3f : 1f;
                ContactShadow2D.Attach(enemy.gameObject, width, 0f, enemy.IsAerial ? .3f : .42f);
            }
            return animator;
        }

        /// <summary>Builds the warp mesh for a GameObject with a "Visual" child (created if missing).</summary>
        public static EnemyAnimator2D Attach(GameObject owner, IAnimatedEnemy2D source, string profileName)
        {
            if (owner.TryGetComponent(out EnemyAnimator2D existing)) return existing;
            var profile = Profile(profileName);
            if (profile == null) return null;

            var visual = owner.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(owner.transform, false);
            }
            var legacy = visual.GetComponent<SpriteRenderer>();

            // the articulated body made of Codex's separated pieces (Act I species, 2026-12-06): built instead of the warped
            // illustration, which stays as the fallback when the rig's art is missing
            string rigId = profile.TryGetValue("rig", out var rg) ? rg as string : null;
            if (!string.IsNullOrEmpty(rigId) && source is WaveEnemy2D waveOwner && EnemyRig2D.Available(rigId))
            {
                Material rigMaterial = legacy != null ? legacy.sharedMaterial : FindSpriteMaterial();
                int rigLayer = legacy != null ? legacy.sortingLayerID : 0;
                int rigOrder = legacy != null ? legacy.sortingOrder : 14;
                if (legacy != null) legacy.enabled = false;
                visual.localPosition = Vector3.zero;   // body space, as for the Resources art below
                visual.localScale = Vector3.one;
                float rigHeight = F(profile, "worldHeight", 1.2f);
                float baseY = 0f;
                string rigAnchor = profile.TryGetValue("anchor", out var ra) ? ra as string : "feet";
                if (ColliderSpan(owner, out float rb, out float rt))
                    baseY = rigAnchor == "center" ? (rb + rt) * .5f - rigHeight * .5f : rb + F(profile, "feetOffset", 0f);
                var built = EnemyRig2D.Create(visual, rigId, rigHeight, rigMaterial, rigLayer, rigOrder, waveOwner, baseY, waveOwner.Variant);
                if (built != null)
                {
                    var rigAnimator = owner.AddComponent<EnemyAnimator2D>();
                    rigAnimator.InitializeRig(source, built, profileName, profile, rigOrder);
                    return rigAnimator;
                }
            }
            string spriteName = profile.TryGetValue("sprite", out var s) ? s as string : null;
            Sprite sprite = !string.IsNullOrEmpty(spriteName) ? EnemyArt2D.Get(spriteName) : legacy != null ? legacy.sprite : null;
            if (sprite == null && string.IsNullOrEmpty(spriteName))
            {
                // Enemy created from code (level layout): no prefab sprite to reuse, so load the same
                // imported sprite the wave prefab uses and match the prefab's Visual placement.
                string spawnSprite = profile.TryGetValue("spawnSprite", out var ss) ? ss as string : null;
                sprite = !string.IsNullOrEmpty(spawnSprite) ? Resources.Load<Sprite>("Enemies/" + spawnSprite) : null;
                if (sprite != null)
                {
                    visual.localPosition = new Vector3(0f, F(profile, "spawnY", 0f), 0f);
                    visual.localScale = Vector3.one * F(profile, "spawnScale", 1f);
                }
            }
            if (sprite == null)
            {
                Debug.LogWarning($"[EnemyAnimator2D] No sprite for enemy profile '{profileName}' on {owner.name}; it would be invisible.");
                return null;
            }

            Material material = legacy != null ? legacy.sharedMaterial : FindSpriteMaterial();
            int layer = legacy != null ? legacy.sortingLayerID : 0;
            int order = legacy != null ? legacy.sortingOrder : 14;
            int cols = profile.TryGetValue("cols", out var c) ? (int)(double)c : 18;
            int rows = profile.TryGetValue("rows", out var r) ? (int)(double)r : 12;
            var warp = WarpSprite2D.Create(visual, sprite, material, layer, order, cols, rows, FindNormalMap(spriteName, sprite));
            if (legacy != null) legacy.enabled = false;

            if (!string.IsNullOrEmpty(spriteName) && profile.TryGetValue("worldHeight", out var wh))
            {
                // art from Resources is placed in body space: neutralise any prefab Visual offset/scale
                // so wave prefabs and layout-spawned enemies look identical
                if (legacy != null) { visual.localPosition = Vector3.zero; visual.localScale = Vector3.one; }
                float height = (float)(double)wh;
                float scale = height / Mathf.Max(.01f, sprite.bounds.size.y);
                bool facesRight = profile.TryGetValue("facesRight", out var fr) && fr is bool frb && frb;
                // gameplay assumes left-facing source art (WaveEnemy2D.Face); mirror right-facing art once
                warp.transform.localScale = new Vector3(facesRight ? -scale : scale, scale, 1f);
                // anchor: "feet" sits the art on the collider bottom, "center" on its centre;
                // centerY (explicit) wins for cropped parts that keep their place in the creature
                float y = height * .5f;
                string anchor = profile.TryGetValue("anchor", out var an) ? an as string : null;
                if (anchor != null && ColliderSpan(owner, out float bottom, out float top))
                    y = anchor == "feet" ? bottom + height * .5f + F(profile, "feetOffset", 0f) : (bottom + top) * .5f;
                warp.transform.localPosition = new Vector3(0f, F(profile, "centerY", y), 0f);
            }

            // articulated appendages simulated as ropes (Floating Parasite), defined in the profile
            if (profile.TryGetValue("tentacles", out var tl) && tl is List<object> tentacleList && source is WaveEnemy2D)
            {
                var defs = new List<TentacleDef2D>();
                foreach (var o in tentacleList)
                    if (o is Dictionary<string, object> d)
                        defs.Add(new TentacleDef2D
                        {
                            Root = new Vector2(F(d, "x", 0f), F(d, "y", 0f)),
                            Length = F(d, "len", .4f),
                            Back = d.TryGetValue("back", out var bk) && bk is bool bb && bb
                        });
                ParasiteTentacles2D.Attach(owner, visual, source, defs, material, layer, order);
            }

            var animator = owner.AddComponent<EnemyAnimator2D>();
            animator.Initialize(source, warp, profileName, profile);
            return animator;
        }

        /// <summary>Vertical span of the body collider in the owner's local space (from its shape, not stale bounds).</summary>
        private static bool ColliderSpan(GameObject owner, out float bottom, out float top)
        {
            bottom = top = 0f;
            float sy = Mathf.Abs(owner.transform.lossyScale.y);
            switch (owner.GetComponent<Collider2D>())
            {
                case CapsuleCollider2D cap: bottom = (cap.offset.y - cap.size.y * .5f) * sy; top = (cap.offset.y + cap.size.y * .5f) * sy; return true;
                case BoxCollider2D box: bottom = (box.offset.y - box.size.y * .5f) * sy; top = (box.offset.y + box.size.y * .5f) * sy; return true;
                case CircleCollider2D circle: bottom = (circle.offset.y - circle.radius) * sy; top = (circle.offset.y + circle.radius) * sy; return true;
                default: return false;
            }
        }

        /// <summary>Generated normal map (<c>&lt;texture&gt;_n</c>) next to the enemy art in Resources/Enemies, if any.</summary>
        private static Texture2D FindNormalMap(string spriteName, Sprite sprite)
        {
            if (!string.IsNullOrEmpty(spriteName))
            {
                var n = Resources.Load<Texture2D>("Enemies/" + spriteName + "_n");
                if (n != null) return n;
            }
            string texture = sprite != null && sprite.texture != null ? sprite.texture.name : null;
            if (string.IsNullOrEmpty(texture)) return null;
            return Resources.Load<Texture2D>("Enemies/" + texture + "_n") ?? Resources.Load<Texture2D>("Enemies/Waves/" + texture + "_n");
        }

        private static Material FindSpriteMaterial()
        {
            foreach (var r in FindObjectsByType<SpriteRenderer>())
                if (r.sharedMaterial != null) return r.sharedMaterial;
            return new Material(Shader.Find("Sprites/Default"));
        }

        private static Dictionary<string, object> Profile(string name)
        {
            if (profiles == null)
            {
                var asset = Resources.Load<TextAsset>("Enemies/enemy_profiles");
                var root = asset != null ? MiniJson.Parse(asset.text) as Dictionary<string, object> : null;
                profiles = root != null && root.TryGetValue("profiles", out var p) ? p as Dictionary<string, object> : new Dictionary<string, object>();
            }
            return profiles.TryGetValue(name, out var profile) ? profile as Dictionary<string, object> : null;
        }

        private static float F(Dictionary<string, object> d, string key, float fallback) =>
            d.TryGetValue(key, out var v) && v is double x ? (float)x : fallback;

        private void Initialize(IAnimatedEnemy2D enemy, WarpSprite2D mesh, string profileName, Dictionary<string, object> profile)
        {
            source = enemy;
            warp = mesh;
            // "clips": reuse another profile's clip set (e.g. parasite_flat plays the parasite.* clips)
            prefix = profile.TryGetValue("clips", out var cp) && cp is string clipPrefix ? clipPrefix : profileName;
            warpTransform = mesh.transform;
            warpBasePosition = warpTransform.localPosition;
            warpBaseScale = warpTransform.localScale;
            health = GetComponent<CombatHealth2D>();
            if (health != null) health.Damaged += (_, _, _) => flash = 1f;
            {
                float worldHeight = F(profile, "worldHeight", 1.2f);
                var parentScale = warpTransform.parent != null ? warpTransform.parent.lossyScale : Vector3.one;
                tellGlow = WorldArt2D.CreateSprite("glow_soft", warpTransform.parent, Vector3.zero, worldHeight * 1.1f, new Color(1f, .9f, .92f, 0f), mesh.Renderer.sortingOrder + 2);
                tellGlow.name = "Telegraph glow";
                tellGlow.sortingLayerID = mesh.Renderer.sortingLayerID;
                tellGlow.transform.localPosition = new Vector3(0f, worldHeight * .55f / Mathf.Max(.01f, Mathf.Abs(parentScale.y)), 0f);
                tellGlow.transform.localScale /= Mathf.Max(.01f, Mathf.Abs(parentScale.y));
            }
            if (profile.TryGetValue("deformers", out var list) && list is List<object> defs)
                foreach (var o in defs)
                {
                    if (!(o is Dictionary<string, object> d)) continue;
                    var def = new WarpDeformer2D
                    {
                        Type = d.TryGetValue("type", out var t) ? (string)t : "bend",
                        Channel = d.TryGetValue("channel", out var ch) ? (string)ch : null,
                        U0 = F(d, "u0", 0f), U1 = F(d, "u1", 1f), V0 = F(d, "v0", 0f), V1 = F(d, "v1", 1f),
                        Feather = F(d, "feather", .08f), PivotU = F(d, "pu", .5f), PivotV = F(d, "pv", .5f),
                        Frequency = F(d, "freq", 1.5f), Speed = F(d, "speed", 6f), Radius = F(d, "radius", .2f),
                        Vertical = d.TryGetValue("vertical", out var vv) && vv is bool vb && vb,
                        TipRamp = !d.TryGetValue("tipRamp", out var tr) || !(tr is bool tb) || tb,
                        TipFromStart = d.TryGetValue("tipFromStart", out var tfs) && tfs is bool tfb && tfb,
                        ShiftX = F(d, "sx", 0f), ShiftY = F(d, "sy", 0f),
                    };
                    mesh.Deformers.Add(def);
                    if (def.Channel != null) deformerChannels.Add(def.Channel);
                }
            // "shieldSprite": "none" — the body is its own shield (the Act III patroller's shell)
            if (prefix == "immune" && !(profile.TryGetValue("shieldSprite", out var noShield) && noShield is string ns && ns == "none"))
            {
                var go = new GameObject("Membrane shield");
                go.transform.SetParent(warpTransform.parent, false);
                shield = go.AddComponent<SpriteRenderer>();
                shield.sprite = EnemyArt2D.Get(profile.TryGetValue("shieldSprite", out var shs) && shs is string shn ? shn : "immune_shield");
                shield.sharedMaterial = mesh.Renderer.sharedMaterial;
                shield.sortingLayerID = mesh.Renderer.sortingLayerID;
                shield.sortingOrder = mesh.Renderer.sortingOrder + 1;
                float h = shield.sprite.bounds.size.y;
                go.transform.localScale = Vector3.one * (F(profile, "shieldHeight", 1.15f) / Mathf.Max(.01f, h)) / Mathf.Max(.01f, Mathf.Abs(warpTransform.parent.lossyScale.y));
                // art faces left: shield in front = negative local x
                shieldBase = new Vector3(-F(profile, "shieldX", .42f) / Mathf.Max(.01f, Mathf.Abs(warpTransform.parent.lossyScale.x)), F(profile, "shieldY", .75f) / Mathf.Max(.01f, Mathf.Abs(warpTransform.parent.lossyScale.y)), 0f);
                go.transform.localPosition = shieldBase;
                go.transform.localScale = new Vector3(-go.transform.localScale.x, go.transform.localScale.y, 1f);
            }
            PlayState("idle");
        }

        private void InitializeRig(IAnimatedEnemy2D enemy, EnemyRig2D body, string profileName, Dictionary<string, object> profile, int order)
        {
            source = enemy;
            rig = body;
            prefix = profileName;
            health = GetComponent<CombatHealth2D>();
            if (health != null) health.Damaged += (_, _, _) => { if (rig != null) rig.Flash(); };
            float worldHeight = F(profile, "worldHeight", 1.2f);
            var parent = rig.transform.parent;
            // the telegraph glow stays (smaller than before: the pose now carries the tell)
            tellGlow = WorldArt2D.CreateSprite("glow_soft", parent, new Vector3(0f, worldHeight * .55f, 0f), worldHeight * .7f, new Color(1f, .82f, .86f, 0f), order + 2);
            tellGlow.name = "Telegraph glow";
        }

        private void LateUpdateRig()
        {
            if (source == null) return;
            float dt = Time.deltaTime;
            string state = source.AnimationState;
            // death plays even off screen (the body leaves the enemy and wilts on its own)
            if (state != "dead" && !ViewCull2D.InView(transform.position, 8f)) return;
            rig.Tick(dt, state, source.IsTelegraphing);
            if (tellGlow != null)
            {
                float target = source.IsTelegraphing && state != "dead" ? .22f + .14f * Mathf.Sin(Time.time * 26f) : 0f;
                var gc = tellGlow.color;
                tellGlow.color = new Color(gc.r, gc.g, gc.b, Mathf.MoveTowards(gc.a, target, dt * 8f));
            }
        }

        private void PlayState(string state)
        {
            var next = Find(state);
            if (next == null || next == clip) return;
            from.Clear();
            foreach (var kv in output) from[kv.Key] = kv.Value;
            blendDuration = blend = state == "attack" || state == "hurt" ? .04f : .12f;
            clip = next;
            time = 0f;
        }

        private CutoutClip2D Find(string state)
        {
            var c = CutoutClipLibrary2D.Get($"{prefix}.{state}");
            if (c != null) return c;
            string fallback = state switch
            {
                "stunned" => "hurt",
                "block" => "hurt",
                "turn" => "detect",
                "exposed" => "stunned",
                "return" => "patrol",
                "patrol" => "idle",
                "chase" => "patrol",
                "detect" => "idle",
                "recover" => "idle",
                "walk" => "chase",
                _ => "idle"
            };
            c = CutoutClipLibrary2D.Get($"{prefix}.{fallback}");
            return c ?? CutoutClipLibrary2D.Get($"{prefix}.idle");
        }

        private void LateUpdate()
        {
            if (rig != null) { LateUpdateRig(); return; }
            if (warp == null || source == null) return;
            // an enemy nobody can see is not animated (the state is picked up again when it comes into view)
            if (!ViewCull2D.InView(transform.position, 8f)) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            string state = source.AnimationState;
            if (state != currentState)
            {
                currentState = state;
                PlayState(state);
            }
            if (clip == null) return;
            time += dt;
            clip.Sample(time, sampled);
            keyScratch.Clear();
            keyScratch.AddRange(output.Keys);   // reused list: no per-frame allocation per enemy
            foreach (var k in keyScratch) output[k] = 0f;
            foreach (var kv in sampled) output[kv.Key] = kv.Value;
            if (blend > 0f)
            {
                blend -= dt;
                float w = 1f - Mathf.Clamp01(blend / blendDuration);
                foreach (var kv in from)
                {
                    output.TryGetValue(kv.Key, out float to);
                    output[kv.Key] = Mathf.Lerp(kv.Value, to, w);
                }
            }
            foreach (var channel in deformerChannels)
                warp.SetChannel(channel, output.TryGetValue(channel, out float v) ? v : 0f);

            output.TryGetValue("_x", out float x);
            output.TryGetValue("_y", out float y);
            output.TryGetValue("_rot", out float rot);
            output.TryGetValue("_sx", out float sx);
            output.TryGetValue("_sy", out float sy);
            output.TryGetValue("_fade", out float fade);
            warpTransform.localPosition = warpBasePosition + new Vector3(x, y, 0f);
            warpTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            warpTransform.localScale = new Vector3(warpBaseScale.x * (1f + sx), warpBaseScale.y * (1f + sy), 1f);

            flash = Mathf.Max(0f, flash - dt * 6f);
            Color tint = Color.white;
            if (source.IsTelegraphing) tint = Color.Lerp(Color.white, new Color(1f, .45f, .5f), .55f + .35f * Mathf.Sin(Time.time * 28f));
            if (flash > 0f) tint = Color.Lerp(tint, new Color(1f, .95f, .95f) * 1.4f, flash);
            tint.a = 1f - Mathf.Clamp01(fade);
            warp.SetTint(tint);
            if (tellGlow != null)
            {
                float target = source.IsTelegraphing ? .5f + .3f * Mathf.Sin(Time.time * 26f) : 0f;
                var gc = tellGlow.color;
                tellGlow.color = new Color(gc.r, gc.g, gc.b, Mathf.MoveTowards(gc.a, target * (1f - Mathf.Clamp01(fade)), dt * 8f));
            }

            if (shield != null)
            {
                output.TryGetValue("shield", out float raise);
                shield.transform.localPosition = shieldBase + new Vector3(x - raise * .1f, y + raise * .25f, 0f);
                var sc = shield.color;
                sc.a = Mathf.Clamp01(.85f + raise * .15f) * (1f - Mathf.Clamp01(fade));
                bool lowered = source is WaveEnemy2D enemy && enemy.ShieldLowered;
                if (lowered) sc.a *= .3f;   // the opening must read at a glance
                if (lowered) sc = new Color(.75f, .6f, .65f, sc.a);
                else if (flash > .3f) sc = new Color(.7f, 1f, 1f, sc.a);
                else sc = new Color(1f, 1f, 1f, sc.a);
                shield.color = sc;
            }
        }
    }
}
