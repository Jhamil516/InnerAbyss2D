using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable] public sealed class SentinelRigPart2D { public string name, file, parent, phase; public int order; public float pivotX, pivotY, height, x, y; }
    [Serializable] public sealed class SentinelRigDef2D { public float pixelsPerUnit, height; public float[] farHind, farFore; public SentinelRigPart2D[] parts; }

    /// <summary>
    /// Articulated Crimson Sentinel (Act I boss), built from Codex's production package
    /// (09_docs/Boss_Act1_Redesign/Production_Assets → Resources/Enemies/v4 + sentinel_rig.json, written by
    /// .claude/skills/enemy-boss-animation/tools/prepare_sentinel_v4.py). Driven by <see cref="BossRigAnimator2D"/> from the
    /// boss's animation contract (<see cref="CrimsonSentinelBoss2D.AnimationState"/>); <see cref="CrimsonSentinelBoss2D"/> keeps
    /// every mechanic (22 HP, two phases, the five patterns, hurtbox, timings, arena, save, anomaly).
    ///
    /// Hierarchy under the art body (feet at the boss root, art faces right; the art root is mirrored for facing):
    ///   Pelvis → near hind leg (upper → lower → claws), hip crescent (+cracked), hip fissures, far hind leg (instanced, behind)
    ///   Thorax → near fore leg, far fore leg, neck → head → six eye lights, core (dormant/exposed/fading), shoulder and chest
    ///            shells (+cracked), the three open plates of phase II, chest fissures, five membranes (+frayed)
    /// Legs are two-bone IK chains (claws kept level) so the four feet stay planted, step, gallop, tuck and buckle.
    /// Phase II is the same body: fissures under the closed shell, cracked plates, eight fragments, the shell opening
    /// on its hinges as the open plates come through, the core exposed, the membranes frayed, the fury eye.
    /// </summary>
    public sealed class CrimsonSentinelRig2D : MonoBehaviour
    {
        public const string ArtPath = "Enemies/v4/";
        public const string RigPath = ArtPath + "sentinel_rig";
        private const int GroupOrder = 2;     // behind the protagonists (3–5): they stay visible in the melee

        public float CrackProgress { get; private set; }
        public float RevealProgress { get; private set; }
        public int Shards { get; private set; }
        public bool CoreVisible => phaseTwo && RevealProgress > .5f;
        public int Pieces { get; private set; }
        public string Eye { get; private set; } = "alert";
        public Vector2 HeadPosition => head != null ? (Vector2)head.T.position : Vector2.zero;
        public Vector2 CorePosition => coreD != null ? (Vector2)coreD.T.position : (Vector2)transform.position;
        public Vector2 FootPosition(int leg) => legs[Mathf.Clamp(leg, 0, 3)].Seg[2].T.position;
        public float LegAngle(int leg, int segment) => Mathf.DeltaAngle(0f, legs[Mathf.Clamp(leg, 0, 3)].Seg[Mathf.Clamp(segment, 0, 2)].T.localEulerAngles.z);
        public float MembraneAngle(int i) => Mathf.DeltaAngle(0f, membranes[Mathf.Clamp(i, 0, membranes.Count - 1)].T.localEulerAngles.z);
        public float ShellOpen => shellOpen;

        private CrimsonSentinelBoss2D boss;
        private SentinelRigDef2D def;
        private readonly Dictionary<string, SentinelRigPart2D> parts = new Dictionary<string, SentinelRigPart2D>();

        private sealed class Node
        {
            public Transform T;
            public SpriteRenderer R, Variant;
            public Vector3 Pos;
            public float Rot, Phase;
            public int Order;
        }

        private sealed class Leg
        {
            public readonly Node[] Seg = new Node[3];
            public Vector2 RestAnkle;   // in body space
            public float Bend = 1f;     // knee side chosen so the rest pose is reproduced
            public float GaitPhase;
            public bool Far, Fore;
        }

        private Node pelvis, thorax, neck, head, hip, shoulder, chest, coreD, coreE, coreF, fissChest, fissHip;
        private readonly List<Node> openPlates = new List<Node>();
        private readonly List<Node> membranes = new List<Node>();
        private readonly Leg[] legs = new Leg[4];   // 0 near hind, 1 near fore, 2 far hind, 3 far fore
        private readonly Dictionary<string, SpriteRenderer> eyes = new Dictionary<string, SpriteRenderer>();
        private readonly List<SpriteRenderer> all = new List<SpriteRenderer>();
        private readonly HashSet<SpriteRenderer> freshAlpha = new HashSet<SpriteRenderer>(), farRenderers = new HashSet<SpriteRenderer>(),
            eyeRenderers = new HashSet<SpriteRenderer>();
        private readonly List<Sprite> shardSprites = new List<Sprite>();
        private Sprite orbSprite;
        private Light2D coreLight, telegraphLight;
        private Transform body;

        // state
        private string state = "idle", lastEye = "alert";
        private float clock, fade = 1f, fadeSpeed, flinch, hitFlash, eyeBlend = 1f, painTimer;
        private bool phaseTwo, revealing;
        private float shellOpen, impactKick, landKick, wallKick, launchKick, shootPulse;
        private float bodyY, bodyX, lean, pelvisLean, neckRot, headRot, membraneFlare, membraneStream, corePump, shellClose;
        private float bodyYv, bodyXv, leanV, neckV, headV;
        private readonly Vector2[] ankleOffset = new Vector2[4];
        private float gaitClock, lastX;
        private bool deathShards;

        // ------------------------------------------------------------------ construction
        public static CrimsonSentinelRig2D Build(CrimsonSentinelBoss2D boss, Transform body)
        {
            var asset = Resources.Load<TextAsset>(RigPath);
            if (asset == null) return null;
            var def = JsonUtility.FromJson<SentinelRigDef2D>(asset.text);
            if (def?.parts == null || Resources.Load<Texture2D>(ArtPath + "thorax_base") == null) return null;
            var rig = body.gameObject.AddComponent<CrimsonSentinelRig2D>();
            rig.boss = boss;
            rig.def = def;
            rig.body = body;
            foreach (var p in def.parts) rig.parts[p.name] = p;
            if (!boss.TryGetComponent(out SortingGroup group)) group = boss.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = GroupOrder;
            // the arena's entry membrane shares that order: a hair closer to the camera so the Sentinel wins the tie
            // (it walked behind the glowing membrane after a jump); the protagonists (orders 3–5) stay in front
            var bp = boss.transform.position;
            boss.transform.position = new Vector3(bp.x, bp.y, -.25f);
            rig.BuildParts();
            if (boss.TryGetComponent(out CombatHealth2D health)) health.Damaged += rig.OnDamaged;
            boss.AttackMoment += rig.OnAttackMoment;
            return rig;
        }

        private static Sprite LoadSprite(string file, Vector2 pivot, float height)
        {
            var tex = Resources.Load<Texture2D>(ArtPath + file);
            if (tex == null) return WorldArt2D.Get("glow_soft");
            var normal = Resources.Load<Texture2D>(ArtPath + file + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.height / Mathf.Max(.01f, height), 0, SpriteMeshType.FullRect,
                Vector4.zero, false, secondary);
            s.name = file;
            return s;
        }

        private static Vector2 RestOf(SentinelRigPart2D p) => new Vector2(p.x, p.y);

        /// <summary>A part at its canvas place: local = its pivot minus the parent's pivot (all unrotated at rest).</summary>
        private Node Make(string name, Transform parent, Vector2 parentRest, int orderShift = 0, Color? tint = null, Vector2 offset = default)
        {
            var p = parts[name];
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (Vector3)(RestOf(p) - parentRest + offset);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = LoadSprite(p.file, new Vector2(p.pivotX, p.pivotY), p.height);
            r.sortingOrder = p.order + orderShift;
            if (tint.HasValue) r.color = tint.Value;
            all.Add(r);
            Pieces++;
            return new Node { T = go.transform, R = r, Pos = go.transform.localPosition, Order = r.sortingOrder };
        }

        /// <summary>A phase variant on the same transform (same canvas registration), drawn just above and hidden.</summary>
        private SpriteRenderer Variant(Node n, string name, int orderShift = 1)
        {
            if (!parts.TryGetValue(name, out var v)) return null;
            var go = new GameObject(name);
            go.transform.SetParent(n.T, false);
            var basePart = parts[n.T.name];
            go.transform.localPosition = (Vector3)(RestOf(v) - RestOf(basePart));
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = LoadSprite(v.file, new Vector2(v.pivotX, v.pivotY), v.height);
            r.sortingOrder = n.R.sortingOrder + orderShift;
            r.color = new Color(1f, 1f, 1f, 0f);
            r.enabled = false;
            all.Add(r);
            Pieces++;
            n.Variant = r;
            return r;
        }

        private void BuildParts()
        {
            Vector2 root = Vector2.zero;
            pelvis = Make("Pelvis_Base", body, root);
            thorax = Make("Thorax_Base", body, root);
            Vector2 pr = RestOf(parts["Pelvis_Base"]), tr = RestOf(parts["Thorax_Base"]);
            hip = Make("Hip_Crescent", pelvis.T, pr); Variant(hip, "Hip_Crescent_Cracked");
            fissHip = Make("Fissures_Hip", pelvis.T, pr); fissHip.R.color = new Color(1f, 1f, 1f, 0f);
            neck = Make("Neck_Base", thorax.T, tr);
            head = Make("Head_Main", neck.T, RestOf(parts["Neck_Base"]));
            foreach (var e in new[] { "Eye_Alert", "Eye_Attack", "Eye_Pain", "Eye_Fury", "Eye_Transform", "Eye_Exhausted" })
            {
                var n = Make(e, head.T, RestOf(parts["Head_Main"]));
                n.R.enabled = e == "Eye_Alert";
                eyes[e.Substring(4).ToLowerInvariant()] = n.R;
            }
            coreD = Make("Core_Dormant", thorax.T, tr);
            coreE = Make("Core_Exposed", thorax.T, tr); coreE.R.color = new Color(1f, 1f, 1f, 0f);
            coreF = Make("Core_Fading", thorax.T, tr); coreF.R.color = new Color(1f, 1f, 1f, 0f);
            shoulder = Make("Shoulder_Shell", thorax.T, tr); Variant(shoulder, "Shoulder_Shell_Cracked");
            chest = Make("Chest_Shell", thorax.T, tr); Variant(chest, "Chest_Shell_Cracked");
            foreach (var o in new[] { "Open_Chest_Lower", "Open_Shoulder_Left", "Open_Chest_Right" })
            {
                var n = Make(o, thorax.T, tr);
                n.R.color = new Color(1f, 1f, 1f, 0f);
                n.R.enabled = false;
                openPlates.Add(n);
            }
            fissChest = Make("Fissures_Chest", thorax.T, tr); fissChest.R.color = new Color(1f, 1f, 1f, 0f);
            int mi = 0;
            foreach (var m in new[] { "Dorsal_High", "Dorsal_Mid", "Dorsal_Low", "Dorsal_Tip", "Forward_Lappet" })
            {
                var n = Make(m, thorax.T, tr);
                Variant(n, m + "_Frayed");
                n.Phase = mi++ * 1.3f;
                membranes.Add(n);
            }
            // legs: near ones from the canvas; far ones are the same art offset behind the body, darker, drawn behind it
            var far = new Color(.68f, .6f, .64f, 1f);
            legs[0] = BuildLeg("Hind", pelvis.T, pr, false, 0, Vector2.zero, null);
            legs[1] = BuildLeg("Fore", thorax.T, tr, false, 0, Vector2.zero, null);
            legs[2] = BuildLeg("Hind", pelvis.T, pr, true, -36, new Vector2(def.farHind[0], def.farHind[1]), far);
            legs[3] = BuildLeg("Fore", thorax.T, tr, true, -36, new Vector2(def.farFore[0], def.farFore[1]), far);
            legs[0].GaitPhase = 0f; legs[3].GaitPhase = .25f; legs[2].GaitPhase = .5f; legs[1].GaitPhase = .75f;

            foreach (var n in new[] { "Shell_Shard_01", "Shell_Shard_02", "Shell_Shard_03", "Shell_Shard_04", "Shell_Shard_05", "Shell_Shard_06", "Shell_Shard_07", "Shell_Shard_08" })
                if (parts.TryGetValue(n, out var s)) shardSprites.Add(LoadSprite(s.file, new Vector2(.5f, .5f), s.height));
            if (parts.TryGetValue("Core_Orb", out var orb)) orbSprite = LoadSprite(orb.file, new Vector2(.5f, .5f), orb.height);

            foreach (var n in new[] { hip, shoulder, chest, coreE, coreF, fissChest, fissHip })
            {
                freshAlpha.Add(n.R);
                if (n.Variant != null) freshAlpha.Add(n.Variant);
            }
            foreach (var n in openPlates) freshAlpha.Add(n.R);
            foreach (var m in membranes) { freshAlpha.Add(m.R); if (m.Variant != null) freshAlpha.Add(m.Variant); }
            foreach (var l in new[] { legs[2], legs[3] }) foreach (var n in l.Seg) farRenderers.Add(n.R);
            foreach (var e in eyes.Values) eyeRenderers.Add(e);
            coreLight = WorldPickup2D.AddGlow(coreD.T.gameObject, new Color(.35f, 1f, .85f), 3.2f, .3f);
            telegraphLight = WorldPickup2D.AddGlow(thorax.T.gameObject, new Color(1f, .25f, .25f), 5f, 0f);
            lastX = transform.position.x;
        }

        private Leg BuildLeg(string kind, Transform parent, Vector2 parentRest, bool farSide, int orderShift, Vector2 offset, Color? tint)
        {
            var leg = new Leg { Far = farSide, Fore = kind == "Fore" };
            leg.Seg[0] = Make(kind + "_Upper", parent, parentRest, orderShift, tint, offset);
            leg.Seg[1] = Make(kind + "_Lower", leg.Seg[0].T, RestOf(parts[kind + "_Upper"]), orderShift, tint);
            leg.Seg[2] = Make(kind + "_Claws", leg.Seg[1].T, RestOf(parts[kind + "_Lower"]), orderShift, tint);
            leg.RestAnkle = RestOf(parts[kind + "_Claws"]) + offset;
            // which way the knee bends at rest (the art's own pose): keep it
            Vector2 hip = RestOf(parts[kind + "_Upper"]) + offset, knee = RestOf(parts[kind + "_Lower"]) + offset, ankle = leg.RestAnkle;
            Vector2 a = ankle - hip, k = knee - hip;
            leg.Bend = a.x * k.y - a.y * k.x >= 0f ? 1f : -1f;
            return leg;
        }

        // ------------------------------------------------------------------ events
        private void OnDamaged(CombatHealth2D h, int amount, DamageContext2D context)
        {
            if (amount <= 0) return;
            hitFlash = 1f;
            bool committed = boss.State == BossState2D.Attack || boss.State == BossState2D.PhaseTransition || boss.State == BossState2D.Dying;
            if (!committed) { flinch = 1f; painTimer = .4f; }
        }

        private void OnAttackMoment(SentinelAttack2D attack, string moment)
        {
            switch (moment)
            {
                case "impact": impactKick = 1f; break;
                case "land": landKick = 1f; break;
                case "launch": launchKick = 1f; break;
                case "wall": wallKick = 1f; break;
            }
        }

        private void OnDestroy()
        {
            if (boss == null) return;
            boss.AttackMoment -= OnAttackMoment;
            if (boss.TryGetComponent(out CombatHealth2D health)) health.Damaged -= OnDamaged;
        }

        // ------------------------------------------------------------------ phase
        public void SetPhaseTwo(bool on, bool animate)
        {
            phaseTwo = on;
            revealing = on && animate;
            if (!on)
            {
                CrackProgress = 0f;
                RevealProgress = 0f;
                ApplyPhaseLook(0f, 0f);
                return;
            }
            if (animate) { RevealProgress = 0f; ThrowShards(8, 1f); }
            else { CrackProgress = 1f; RevealProgress = 1f; ApplyPhaseLook(1f, 1f); }
        }

        public void FadeOut(float seconds) => fadeSpeed = 1f / Mathf.Max(.05f, seconds);

        /// <summary>Fissures/cracked plates (crack 0..1, under the closed shell) and the opening (reveal 0..1).</summary>
        private void ApplyPhaseLook(float crack, float reveal)
        {
            float frayed = S(.2f, .9f, reveal);
            SetVariant(shoulder, Mathf.Max(crack, 0f), 1f - S(.25f, .75f, reveal));
            SetVariant(chest, crack, 1f - S(.05f, .55f, reveal));
            SetVariant(hip, Mathf.Max(crack * .8f, reveal), 1f);
            for (int i = 0; i < openPlates.Count; i++)
            {
                // from the core outward: the lower chest, then the shoulder, then the right side
                float a = S(.05f + .2f * i, .55f + .2f * i, reveal);
                openPlates[i].R.enabled = a > .001f;
                openPlates[i].R.color = new Color(1f, 1f, 1f, a);
            }
            foreach (var m in membranes) SetVariant(m, frayed, 1f);
            Color c = coreE.R.color; c.a = S(0f, .6f, reveal); coreE.R.color = c;
            Color f = fissChest.R.color; f.a = Mathf.Clamp01(crack * .9f + reveal * .2f); fissChest.R.color = f;
            f = fissHip.R.color; f.a = Mathf.Clamp01(crack * .8f + reveal * .3f); fissHip.R.color = f;
        }

        /// <summary>The variant covers the piece by <paramref name="w"/>; the whole node fades by <paramref name="visible"/>.</summary>
        private static void SetVariant(Node n, float w, float visible)
        {
            w = Mathf.Clamp01(w);
            visible = Mathf.Clamp01(visible);
            n.R.enabled = visible > .001f && w < .999f;
            n.R.color = new Color(1f, 1f, 1f, visible);
            if (n.Variant == null) return;
            n.Variant.enabled = visible > .001f && w > .001f;
            n.Variant.color = new Color(1f, 1f, 1f, w * visible);
        }

        private void ThrowShards(int count, float strength)
        {
            for (int i = 0; i < count && shardSprites.Count > 0; i++)
            {
                Vector2 from = i % 3 == 2 ? (Vector2)shoulder.T.position + new Vector2(0f, .1f) : (Vector2)chest.T.position + new Vector2(-.3f * (i % 2), -.1f * i);
                var go = new GameObject("Sentinel shell shard");
                go.transform.position = from;
                go.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = shardSprites[i % shardSprites.Count];
                r.sortingOrder = 30;
                float dir = boss != null ? boss.Facing : 1f;
                go.AddComponent<SentinelShard2D>().Launch(new Vector2(dir * UnityEngine.Random.Range(.6f, 3.6f) * strength, UnityEngine.Random.Range(2.5f, 6f) * strength),
                    UnityEngine.Random.Range(-420f, 420f));
                Shards++;
            }
        }

        private void OrbFlash(float delay)
        {
            if (orbSprite == null) return;
            var go = new GameObject("Sentinel core orb flash");
            go.transform.position = CorePosition;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = orbSprite;
            r.sortingOrder = 31;
            r.color = new Color(1f, 1f, 1f, 0f);
            go.AddComponent<SentinelOrbFlash2D>().Delay = delay;
        }

        // ------------------------------------------------------------------ animation
        private static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        private static float Bump(float a, float b, float x) => x <= a || x >= b ? 0f : Mathf.Sin(Mathf.PI * (x - a) / (b - a));

        private static float Spring(ref float value, ref float vel, float target, float k, float d, float dt)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 8);
            float h = dt / steps;
            for (int s = 0; s < steps; s++) { vel += (k * (target - value) - d * vel) * h; value += vel * h; }
            return value;
        }

        /// <summary>Two-bone IK toward an ankle target in body space; the knee keeps the art's own bend; claws level.</summary>
        private void SolveLeg(Leg leg, Vector2 targetBody, float clawTilt)
        {
            var parent = leg.Seg[0].T.parent;
            Vector2 target = parent.InverseTransformPoint(body.TransformPoint(targetBody));
            Vector2 hip = leg.Seg[0].T.localPosition;
            Vector2 knee0 = leg.Seg[1].Pos, ankle0 = leg.Seg[2].Pos;
            float l1 = knee0.magnitude, l2 = ankle0.magnitude;
            float r1 = Mathf.Atan2(knee0.y, knee0.x) * Mathf.Rad2Deg, r2 = Mathf.Atan2(ankle0.y, ankle0.x) * Mathf.Rad2Deg;
            Vector2 v = target - hip;
            float d = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .002f);
            float baseA = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float upperDir = baseA + leg.Bend * Mathf.Acos(cosA) * Mathf.Rad2Deg;
            float upperRot = Mathf.DeltaAngle(0f, upperDir - r1);
            Vector2 knee = hip + new Vector2(Mathf.Cos(upperDir * Mathf.Deg2Rad), Mathf.Sin(upperDir * Mathf.Deg2Rad)) * l1;
            Vector2 toAnkle = (hip + v.normalized * d) - knee;
            float lowerRot = Mathf.DeltaAngle(0f, Mathf.Atan2(toAnkle.y, toAnkle.x) * Mathf.Rad2Deg - r2 - upperRot);
            leg.Seg[0].T.localRotation = Quaternion.Euler(0f, 0f, upperRot);
            leg.Seg[1].T.localRotation = Quaternion.Euler(0f, 0f, lowerRot);
            // claws stay level with the floor (compensate the parents, including the body's own lean)
            leg.Seg[2].T.localRotation = Quaternion.Euler(0f, 0f, -(upperRot + lowerRot) - Mathf.DeltaAngle(0f, parent.localEulerAngles.z) + clawTilt);
        }

        private string DesiredEye(string s, bool two)
        {
            if (s == "dying" || s == "dead") return "exhausted";
            if (s == "phase") return "transform";
            if (painTimer > 0f || s == "stunned" || s == "hurt") return "pain";
            if (s.EndsWith("windup") || s is "slam" or "charge" or "jump" or "fall" or "burst" or "shoot" or "roar") return two ? "fury" : "attack";
            return two ? "fury" : "alert";
        }

        public void Tick(float dt)
        {
            if (boss == null || dt <= 0f) return;
            string s = boss.AnimationState;
            if (s != state) { state = s; clock = 0f; }
            clock += dt;
            float t = Time.time;
            bool two = phaseTwo;
            float vx = (transform.position.x - lastX) / dt;
            lastX = transform.position.x;
            painTimer = Mathf.Max(0f, painTimer - dt);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);
            hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * 7f);
            impactKick = Mathf.MoveTowards(impactKick, 0f, dt * 3.2f);
            landKick = Mathf.MoveTowards(landKick, 0f, dt * 2.8f);
            launchKick = Mathf.MoveTowards(launchKick, 0f, dt * 4f);
            wallKick = Mathf.MoveTowards(wallKick, 0f, dt * 2f);

            // ---------------- the transformation clock (the boss calls SetPhaseTwo(true, true) one second in)
            if (s == "phase" && !phaseTwo) CrackProgress = Mathf.Clamp01(clock / 1.0f);
            if (revealing)
            {
                RevealProgress = Mathf.MoveTowards(RevealProgress, 1f, dt / 1.0f);
                if (RevealProgress >= 1f) revealing = false;
            }
            else if (phaseTwo) RevealProgress = Mathf.MoveTowards(RevealProgress, 1f, dt * 2f);
            ApplyPhaseLook(phaseTwo ? 1f : CrackProgress, RevealProgress);

            // ---------------- pose targets by state (body space, art facing right; lean > 0 = head down/forward)
            float breathRate = two ? 2.3f : 1.6f;
            float breath = Mathf.Sin(t * breathRate);
            float tY = .025f * breath, tX = 0f, tLean = 0f, tNeck = 2f * Mathf.Sin(t * breathRate - .6f), tHead = 0f;
            float tFlare = .5f + .5f * Mathf.Sin(t * 1.1f), tStream = 0f, tPump = 0f, tClose = 0f, tOpen = 0f;
            float gait = 0f, gaitSpeed = 0f, tuck = 0f;
            var lift = new Vector2[4];
            bool alive = s != "dying" && s != "dead";
            if (two && alive) { tY -= .08f; tLean += 4f; tX += .06f; }   // phase II: lower, leaning in
            switch (s)
            {
                case "walk": case "walk_enraged":
                    gait = Mathf.Clamp01(Mathf.Abs(vx) / 1.5f); gaitSpeed = s == "walk" ? 7f : 9f; tLean += 3f; break;
                case "detect": tHead = 8f; tNeck = 6f; break;
                case "roar": tHead = 18f; tNeck = 12f; tLean -= 6f; tFlare = 1.6f; tY += .08f; break;
                case "slam_windup":
                {
                    // the near foreleg rises forward, the shoulder compresses, the head lowers over it
                    float k = S(0f, .5f, clock);
                    lift[1] = new Vector2(.32f, .95f) * k; tLean -= 8f * k; tY += .1f * k; tNeck = -6f * k; tHead = -10f * k; tFlare = .8f;
                    break;
                }
                case "slam":
                {
                    float k = 1f - S(0f, .12f, clock);
                    lift[1] = new Vector2(.42f, .95f) * k; tLean += 10f; tY -= .18f; tNeck = -10f; tHead = -14f;
                    break;
                }
                case "charge_windup":
                {
                    float k = S(0f, .5f, clock);
                    tY -= .28f * k; tLean += 9f * k; tNeck = -4f * k; tHead = -10f * k; tX -= .18f * k;
                    lift[0] = new Vector2(-.18f, 0f) * k; lift[2] = new Vector2(-.18f, 0f) * k;   // hind legs loaded
                    tStream = .4f * k;
                    break;
                }
                case "charge":
                    gait = 1f; gaitSpeed = 15f; tLean += 14f; tY -= .12f; tNeck = -8f; tHead = -10f; tStream = 1f; tFlare = .3f; break;
                case "wall_hit":
                    tLean -= 14f * (1f - S(.6f, 1.6f, clock)); tY -= .2f; tHead = 16f; tNeck = 10f; lift[1] = new Vector2(-.15f, .15f); lift[3] = new Vector2(-.15f, .15f); break;
                case "jump_windup":
                {
                    float k = S(0f, .45f, clock);
                    tY -= .38f * k; tLean -= 3f * k; tFlare = .3f; tNeck = 4f * k;
                    break;
                }
                case "jump": tuck = .9f; tLean -= 8f; tFlare = 1.2f; tStream = .5f; break;
                case "fall": tuck = .35f; tLean += 6f; tFlare = 1.4f; tStream = -.3f; break;
                case "land": tY -= .3f * (1f - S(.05f, .7f, clock)); tLean += 4f; tFlare = .6f; break;
                case "burst_windup":
                {
                    float k = S(0f, .45f, clock);
                    tClose = k; tPump = k; tY -= .1f * k; tHead = -12f * k; tNeck = -8f * k; tFlare = .2f;
                    break;
                }
                case "burst":
                {
                    float k = Bump(0f, .5f, clock);
                    tOpen = k; tPump = 1.2f * (1f - S(0f, .5f, clock)); tFlare = 1.8f * k + .5f; tHead = 12f * k; tY += .06f * k;
                    break;
                }
                case "shoot_windup":
                {
                    float k = S(0f, .5f, clock);
                    tNeck = 10f * k; tHead = 6f * k; tX -= .15f * k; tLean -= 5f * k; tPump = .9f * k;
                    break;
                }
                case "shoot":
                    if (clock - dt <= 0f) for (int i = 0; i < Mathf.Max(1, boss.OrbCount); i++) OrbFlash(i * .06f);
                    tNeck = -4f; tHead = -6f; tLean += 4f; tPump = .7f * (1f - S(0f, .6f, clock)); break;
                case "recover": tY -= .14f; tLean += 6f; tHead = -10f; tNeck = -6f; tFlare = .3f; break;
                case "stunned": tY -= .34f; tLean += 10f; tHead = -22f + 4f * Mathf.Sin(t * 3f); tNeck = -14f; tFlare = .1f; break;
                case "hurt": tLean -= 6f; tHead = 8f; break;
                case "phase":
                    if (!phaseTwo || RevealProgress < 1f)
                    {
                        // it stops and curls in; the body trembles; it opens, then rises lower and tenser
                        float curl = 1f - S(1.6f, 2.1f, clock);
                        tY -= .3f * curl; tLean += 7f * curl + 1.6f * Mathf.Sin(t * 34f) * curl; tHead = -14f * curl; tNeck = -10f * curl;
                        tClose = phaseTwo ? 0f : CrackProgress; tPump = 1f; tFlare = .2f + 1.4f * (phaseTwo ? Bump(0f, 1f, RevealProgress) : 0f);
                    }
                    break;
                case "dying":
                {
                    // a support fails, the head drops, the hips and shoulders give, the core fades
                    float give = S(.25f, .7f, clock), fall = S(.8f, 1.8f, clock);
                    lift[1] = new Vector2(-.25f, -.05f) * give;
                    tLean += 12f * give + 6f * fall; tY -= .3f * give + .5f * fall; tNeck = -18f * give - 10f * fall; tHead = -14f - 16f * fall;
                    tFlare = -.35f * fall; tPump = -1f;   // the membranes settle, never through the floor
                    if (!deathShards && clock > 1.0f) { deathShards = true; ThrowShards(4, .6f); }
                    break;
                }
                case "dead": tY -= .8f; tLean += 18f; tNeck = -28f; tHead = -30f; tFlare = -.6f; tPump = -1f; break;
            }
            if (flinch > 0f) { tLean -= 8f * flinch; tHead += 10f * flinch; tX -= .08f * flinch; }
            tY -= .1f * impactKick + .2f * landKick - .1f * launchKick;
            tLean += 6f * impactKick - 10f * wallKick;

            // ---------------- smoothing: heavy springs (stiffer on strikes)
            bool strike = s is "slam" or "charge" or "burst" or "shoot" or "land" or "wall_hit";
            float k1 = strike ? 380f : 120f, d1 = strike ? 30f : 18f;
            Spring(ref bodyY, ref bodyYv, tY, k1, d1, dt);
            Spring(ref bodyX, ref bodyXv, tX, k1, d1, dt);
            Spring(ref lean, ref leanV, tLean, k1, d1, dt);
            Spring(ref neckRot, ref neckV, tNeck, 90f, 14f, dt);       // the neck follows a little late (mass)
            Spring(ref headRot, ref headV, tHead, 110f, 15f, dt);
            float kk = 1f - Mathf.Exp(-dt * 6f);
            membraneFlare = Mathf.Lerp(membraneFlare, tFlare, kk);
            membraneStream = Mathf.Lerp(membraneStream, tStream, kk);
            corePump = Mathf.Lerp(corePump, tPump, 1f - Mathf.Exp(-dt * 8f));
            shellClose = Mathf.Lerp(shellClose, tClose, 1f - Mathf.Exp(-dt * 10f));
            shellOpen = Mathf.Lerp(shellOpen, tOpen, 1f - Mathf.Exp(-dt * 18f));
            if (s == "dying") eyeBlend = 1f;

            // ---------------- apply: body, spine, neck and head
            body.localPosition = new Vector3(bodyX, bodyY, 0f);
            thorax.T.localRotation = Quaternion.Euler(0f, 0f, -lean);
            pelvis.T.localRotation = Quaternion.Euler(0f, 0f, -lean * .35f + .8f * breath);
            thorax.T.localScale = new Vector3(1f + .012f * breath, 1f + .018f * breath, 1f);
            neck.T.localRotation = Quaternion.Euler(0f, 0f, neckRot + lean * .3f);
            head.T.localRotation = Quaternion.Euler(0f, 0f, headRot);

            float collapseLift = s == "dying" ? S(.6f, 1.8f, clock) : s == "dead" ? 1f : 0f;
            // membranes: slow arcs, each with its own delay; flare on roars and bursts, stream back in the charge
            for (int i = 0; i < membranes.Count; i++)
            {
                var m = membranes[i];
                float amp = alive ? (two ? 2.6f : 1.8f) : .3f;
                float a = amp * Mathf.Sin(t * (1.1f + .17f * i) - m.Phase) + 2.4f * membraneFlare * (i == 4 ? -.6f : 1f) + 4f * membraneStream * (i == 4 ? -.5f : 1f);
                // the low membranes fold up as the body sinks (never through the floor): the rear one and the front lappet
                if (i == 2) a -= 11f * collapseLift;
                if (i == 4) a += 16f * collapseLift;
                m.T.localRotation = Quaternion.Euler(0f, 0f, a);
            }
            // shells: close over the core before a burst, flare open with it (hinged at their pivots)
            float open = shellOpen * 7f - shellClose * 2.5f;
            shoulder.T.localRotation = Quaternion.Euler(0f, 0f, open);
            chest.T.localRotation = Quaternion.Euler(0f, 0f, -open * 1.2f);
            if (phaseTwo || RevealProgress > 0f)
            {
                // the cracked plates swing open on their hinges while they fade and the open plates come through
                float hinge = S(.0f, .7f, RevealProgress) * (1f - S(.7f, 1f, RevealProgress));
                shoulder.T.localRotation = Quaternion.Euler(0f, 0f, open + 16f * hinge);
                chest.T.localRotation = Quaternion.Euler(0f, 0f, -open * 1.2f - 18f * hinge);
            }

            // ---------------- legs: planted, stepping, galloping, tucked; IK for the four
            gaitClock += dt * Mathf.Max(gaitSpeed, .001f) * (gait > 0f ? 1f : 0f);
            for (int i = 0; i < 4; i++)
            {
                var leg = legs[i];
                Vector2 off = lift[i] * (leg.Far ? .85f : 1f);
                if (!leg.Far && i == 1 && (s == "slam_windup" || s == "slam")) { }               // the near foreleg strikes
                else if (leg.Far && (s == "slam_windup" || s == "slam")) off = Vector2.zero;
                if (gait > 0f)
                {
                    float ph = (gaitClock / (2f * Mathf.PI) + leg.GaitPhase) * 2f * Mathf.PI;
                    float stride = (s == "charge" ? .42f : .26f) * gait;
                    off += new Vector2(stride * Mathf.Sin(ph), Mathf.Max(0f, Mathf.Cos(ph)) * (s == "charge" ? .28f : .16f) * gait);
                }
                if (tuck > 0f) off += new Vector2((leg.Fore ? -.35f : .3f) * tuck, .75f * tuck);
                // body offsets move the hips; the feet stay where they stand (planted) unless lifted
                Vector2 target = leg.RestAnkle + off - new Vector2(bodyX, bodyY) * (tuck > 0f ? 0f : 1f);
                if (s == "dying" || s == "dead") target.y = Mathf.Max(target.y, leg.RestAnkle.y - bodyY - .1f);
                SolveLeg(leg, target, 0f);
            }

            // ---------------- core: a slow beat under the plates (phase I), an exposed, unstable glow (phase II)
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * (two ? 4.6f : 3.0f))), 4f);
            float cs = 1f + .06f * beat + .12f * Mathf.Max(0f, corePump);
            coreD.T.localScale = new Vector3(cs, cs, 1f);
            coreE.T.localScale = coreD.T.localScale;
            float dying = s == "dying" ? S(.6f, 1.8f, clock) : s == "dead" ? 1f : 0f;
            var cf = coreF.R.color; cf.a = dying; coreF.R.color = cf;
            float glow = (two ? (1.1f + .4f * beat) * RevealProgress : .25f + .25f * beat + 1.4f * CrackProgress * (.5f + .5f * Mathf.Sin(t * (8f + 10f * CrackProgress))))
                         + .9f * Mathf.Max(0f, corePump);
            if (coreLight != null) coreLight.intensity = glow * (1f - dying) * fade;
            if (telegraphLight != null) telegraphLight.intensity = Mathf.MoveTowards(telegraphLight.intensity, boss.IsTelegraphing ? 1.4f : 0f, dt * 8f);

            // ---------------- the eye light: one expression at a time, a quick cross-fade
            string eye = DesiredEye(s, two);
            if (eye != Eye) { lastEye = Eye; Eye = eye; eyeBlend = 0f; }
            eyeBlend = Mathf.MoveTowards(eyeBlend, 1f, dt / .12f);
            foreach (var kv in eyes)
            {
                var r = kv.Value;
                if (kv.Key == Eye) { r.enabled = true; r.color = new Color(1f, 1f, 1f, eyeBlend * (s == "dead" ? .2f : 1f) * fade); }
                else if (kv.Key == lastEye && eyeBlend < 1f) { r.enabled = true; r.color = new Color(1f, 1f, 1f, (1f - eyeBlend) * fade); }
                else r.enabled = false;
            }

            // ---------------- colour: the tell's red pulse, the hit flash, the stun pallor, the final fade
            if (fadeSpeed > 0f) fade = Mathf.Max(0f, fade - dt * fadeSpeed);
            Color tint = Color.white;
            if (boss.IsTelegraphing) tint = Color.Lerp(tint, new Color(1f, .62f, .62f, 1f), .22f + .3f * (.5f + .5f * Mathf.Sin(t * (two ? 30f : 22f))));
            if (boss.State == BossState2D.Stunned) tint = Color.Lerp(tint, new Color(.82f, .84f, 1f, 1f), .3f);
            if (hitFlash > 0f) tint = Color.Lerp(tint, new Color(1f, .85f, .85f, 1f), hitFlash * .6f);
            if (s == "dying" || s == "dead") tint = Color.Lerp(tint, new Color(.62f, .55f, .58f, 1f), dying);
            foreach (var r in all)
            {
                if (r == null || !r.enabled || eyeRenderers.Contains(r)) continue;
                // pieces whose alpha is recomputed every frame (variants, fissures, plates, cores) keep it; the rest are opaque
                float a = freshAlpha.Contains(r) ? r.color.a : 1f;
                var b = farRenderers.Contains(r) ? FarTint : Color.white;
                r.color = new Color(tint.r * b.r, tint.g * b.g, tint.b * b.b, a * fade);
            }
        }

        private static readonly Color FarTint = new Color(.68f, .6f, .64f, 1f);
    }

    /// <summary>The core-orb motif (Core_Orb) flaring at the core as each orb leaves; the gameplay orb is unchanged.</summary>
    public sealed class SentinelOrbFlash2D : MonoBehaviour
    {
        public float Delay;
        private float age;
        private SpriteRenderer r;

        private void Awake() => r = GetComponent<SpriteRenderer>();

        private void Update()
        {
            age += Time.deltaTime;
            float u = Mathf.Clamp01((age - Delay) / .35f);
            if (age < Delay) return;
            if (r != null) r.color = new Color(1f, 1f, 1f, Mathf.Sin(u * Mathf.PI));
            transform.localScale = Vector3.one * Mathf.Lerp(.6f, 1.3f, u);
            if (u >= 1f) Destroy(gameObject);
        }
    }
}
