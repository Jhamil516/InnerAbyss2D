using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable] public sealed class GuardianRigPart2D { public string id, file; public float x, y, pivotX, pivotY, height, rot; public bool flipX; }
    [Serializable] public sealed class GuardianRigDef2D { public float figureHeight; public GuardianRigPart2D[] parts; }

    /// <summary>
    /// Articulated Guardián del Umbral (Act III boss), built from Codex's production pieces
    /// (09_docs/Boss_Act3_Redesign/Production_Assets → Resources/Enemies/act3/guardian_v2 + guardian_rig.json, written by
    /// .claude/skills/enemy-boss-animation/tools/prepare_guardian_v2.py). Purely visual: <see cref="ThresholdGuardianBoss2D"/>
    /// keeps every mechanic (26 HP, two phases, five patterns, hit boxes, windows, checkpoints, C21) and this reads it.
    ///
    /// Hierarchy under the boss's Visual (scale.x = facing; local +x is the side it faces):
    ///   Pelvis → Torso → Head → Visor · Core · Cracks · Arms R/L (upper arm → forearm → hand) · shoulder plates
    ///                    · Wings R/L (root → membrane → tip)
    ///   Pelvis → Legs R/L (thigh → shin → foot), solved by two-bone IK so the feet stay planted.
    /// Side groups mirror the canonical right side (scale.x = -1); R is the front (facing) side, L the back side.
    /// Angles on side chains: positive = outward / upward swing on that side.
    /// Phase II keeps the same pieces: only the visor, the core and the two wing tips cross-fade to their variants,
    /// the torso cracks fade in. No hand-held weapon: its cuts are the blade-wings and the arms, as in the current design.
    /// </summary>
    public sealed class GuardianRig2D : MonoBehaviour
    {
        public const string ArtPath = "Enemies/act3/guardian_v2/";
        private const int GroupOrder = 2;        // behind the protagonists (3–5): they stay visible in the melee
        private const float WingScale = 1.25f;   // the blade-wings keep the wide silhouette of the current Guardian

        /// <summary>Tests: pieces built, expression of the phase blend, angles, positions.</summary>
        public int Pieces { get; private set; }
        public float PhaseBlend { get; private set; }
        public float Glow { get; private set; } = .9f;
        public Transform CoreAnchor => core != null ? core.T : transform;
        public Vector2 VisorPosition => visor != null ? (Vector2)visor.T.position : Vector2.zero;
        public Vector2 CorePosition => core != null ? (Vector2)core.T.position : Vector2.zero;
        public float WingAngle(bool front, int segment) => Mathf.DeltaAngle(0f, (front ? wingR : wingL)[Mathf.Clamp(segment, 0, 2)].T.localEulerAngles.z);
        public float ArmAngle(bool front, int segment) => Mathf.DeltaAngle(0f, (front ? armR : armL)[Mathf.Clamp(segment, 0, 2)].T.localEulerAngles.z);
        public float LegAngle(bool front, int segment) => Mathf.DeltaAngle(0f, (front ? legR : legL)[Mathf.Clamp(segment, 0, 2)].T.localEulerAngles.z);
        public Vector2 FootPosition(bool front) => (front ? legR : legL)[2].T.position;
        public float CracksAlpha => cracks != null ? cracks.R.color.a : 0f;

        private ThresholdGuardianBoss2D boss;
        private GuardianRigDef2D def;
        private readonly Dictionary<string, GuardianRigPart2D> parts = new Dictionary<string, GuardianRigPart2D>();

        private sealed class Node
        {
            public Transform T;
            public SpriteRenderer R, Variant;
            public Vector3 Pos;
            public float Rot, Angle, Blend;
            public int Order;
        }

        private Node pelvis, torso, head, visor, core, cracks;
        private readonly Node[] wingR = new Node[3], wingL = new Node[3], armR = new Node[3], armL = new Node[3], legR = new Node[3], legL = new Node[3];
        private Node plateR, plateL;
        private Transform sideArmsR, sideArmsL, sideWingsR, sideWingsL, sideLegsR, sideLegsL;
        private readonly List<SpriteRenderer> all = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> silhouette = new List<SpriteRenderer>();
        private SpriteRenderer fallMark, lane, guardGlow;
        private Vector2 ankleRestR, ankleRestL;      // in Visual space
        private float pelvisY;

        // smoothed pose channels
        private float lean, crouch, headTilt, coreScale = 1f, flinch, flinchHeavy, flash, stride, strideDir, glow = .9f, crackBoost;
        private readonly float[] wR = new float[3], wL = new float[3], aR = new float[3], aL = new float[3];
        private GuardianState2D lastState = GuardianState2D.Dormant;
        private bool phaseFx1, phaseFx2, deathFlash, deathDust;
        private float lastX;
        private float fade = 1f;

        // ------------------------------------------------------------------ construction
        public static GuardianRig2D TryCreate(ThresholdGuardianBoss2D boss, Transform visual)
        {
            var asset = Resources.Load<TextAsset>(ArtPath + "guardian_rig");
            if (asset == null || Resources.Load<Texture2D>(ArtPath + "torso") == null) return null;
            var def = JsonUtility.FromJson<GuardianRigDef2D>(asset.text);
            if (def?.parts == null) return null;
            var rig = visual.gameObject.AddComponent<GuardianRig2D>();
            rig.boss = boss;
            rig.def = def;
            foreach (var p in def.parts) rig.parts[p.id] = p;
            if (!boss.TryGetComponent(out SortingGroup group)) group = boss.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = GroupOrder;
            rig.Build();
            if (boss.TryGetComponent(out CombatHealth2D health)) health.Damaged += rig.OnDamaged;
            return rig;
        }

        private static Sprite LoadSprite(string file, Vector2 pivot, float worldHeight)
        {
            var tex = Resources.Load<Texture2D>(ArtPath + file);
            if (tex == null) return WorldArt2D.Get("glow_soft");
            var normal = Resources.Load<Texture2D>(ArtPath + file + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.height / Mathf.Max(.01f, worldHeight), 0,
                SpriteMeshType.FullRect, Vector4.zero, false, secondary);
            s.name = file;
            return s;
        }

        internal static SpriteRenderer Fx(string file, Transform parent, float worldWidth, int order, Color color)
        {
            var go = new GameObject("fx " + file);
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>(ArtPath + file);
            r.sprite = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), tex.width / Mathf.Max(.01f, worldWidth))
                                   : WorldArt2D.Get("glow_soft");
            r.sortingOrder = order;
            r.color = color;
            return r;
        }

        /// <summary>A node at the canonical world-rest position of part <paramref name="id"/>, relative to the parent's
        /// own rest position (all parents are unrotated at rest except the shoulder plates, which are leaves).</summary>
        private Node Make(string id, Transform parent, Vector2 parentRest, int order, string variant = null)
        {
            var p = parts[id];
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(p.x - parentRest.x, p.y - parentRest.y, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = LoadSprite(p.file, new Vector2(p.pivotX, p.pivotY), p.height);
            r.flipX = p.flipX;
            r.sortingOrder = order;
            all.Add(r);
            Pieces++;
            var n = new Node { T = go.transform, R = r, Pos = go.transform.localPosition, Rot = p.rot, Order = order };
            if (variant != null && parts.TryGetValue(variant, out var v))
            {
                var vgo = new GameObject(variant);
                vgo.transform.SetParent(go.transform, false);
                vgo.transform.localPosition = new Vector3(v.x - p.x, v.y - p.y, 0f);
                var vr = vgo.AddComponent<SpriteRenderer>();
                vr.sprite = LoadSprite(v.file, new Vector2(v.pivotX, v.pivotY), v.height);
                vr.flipX = v.flipX;
                vr.sortingOrder = order + 1;
                vr.color = new Color(1f, 1f, 1f, 0f);
                vr.enabled = false;
                n.Variant = vr;
                all.Add(vr);
                Pieces++;
            }
            return n;
        }

        private static Vector2 Rest(GuardianRigPart2D p) => new Vector2(p.x, p.y);

        private Transform Side(string name, Transform parent, float sign)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localScale = new Vector3(sign, 1f, 1f);
            return t;
        }

        private void Build()
        {
            var visualT = transform;
            pelvis = Make("pelvis", visualT, Vector2.zero, 40);
            pelvisY = pelvis.Pos.y;
            Vector2 pr = Rest(parts["pelvis"]);
            torso = Make("torso", pelvis.T, pr, 42);
            Vector2 tr = Rest(parts["torso"]);
            cracks = Make("cracks", torso.T, tr, 43);
            cracks.R.color = new Color(1f, 1f, 1f, 0f);
            core = Make("core", torso.T, tr, 44, "core_p2");
            head = Make("head", torso.T, tr, 46);
            visor = Make("visor", head.T, Rest(parts["head"]), 47, "visor_p2");

            sideWingsR = Side("Wings R", torso.T, 1f); sideWingsL = Side("Wings L", torso.T, -1f);
            sideArmsR = Side("Arms R", torso.T, 1f); sideArmsL = Side("Arms L", torso.T, -1f);
            sideLegsR = Side("Legs R", pelvis.T, 1f); sideLegsL = Side("Legs L", pelvis.T, -1f);
            foreach (var (wing, side, back) in new[] { (wingR, sideWingsR, 0), (wingL, sideWingsL, 1) })
            {
                wing[0] = Make("wing_root", side, tr, 20 - back * 3, null);
                wing[0].T.localScale = Vector3.one * WingScale;
                wing[1] = Make("wing_mid", wing[0].T, Rest(parts["wing_root"]), 19 - back * 3);
                wing[2] = Make("wing_tip", wing[1].T, Rest(parts["wing_mid"]), 18 - back * 3, "wing_tip_damaged");
            }
            foreach (var (arm, side) in new[] { (armR, sideArmsR), (armL, sideArmsL) })
            {
                arm[0] = Make("upper_arm", side, tr, 36);
                arm[1] = Make("forearm", arm[0].T, Rest(parts["upper_arm"]), 35);
                arm[2] = Make("hand", arm[1].T, Rest(parts["forearm"]), 34);
            }
            plateR = Make("shoulder_plate", sideArmsR, tr, 45);
            plateL = Make("shoulder_plate", sideArmsL, tr, 45);
            foreach (var (leg, side) in new[] { (legR, sideLegsR), (legL, sideLegsL) })
            {
                leg[0] = Make("thigh", side, pr, 32);
                leg[1] = Make("shin", leg[0].T, Rest(parts["thigh"]), 31);
                leg[2] = Make("foot", leg[1].T, Rest(parts["shin"]), 30);
            }
            var foot = parts["foot"];
            ankleRestR = new Vector2(foot.x, foot.y);
            ankleRestL = new Vector2(-foot.x, foot.y);
            foreach (var n in new[] { torso, pelvis, head, wingR[0], wingR[1], wingR[2], wingL[0], wingL[1], wingL[2], armR[0], armR[1], armL[0], armL[1] })
                silhouette.Add(n.R);

            // supporting effects that follow the existing telegraphs (never replace them)
            guardGlow = Fx("fx_brillo_guardia", transform, 1.7f, 60, new Color(1f, .75f, .8f, 0f));
            guardGlow.transform.localPosition = new Vector3(.75f, 2.0f, 0f);
            fallMark = Fx("fx_marca_caida", null, 2.0f, 4, new Color(1f, .4f, .5f, 0f));
            lane = Fx("fx_carril_ejecucion", null, 1f, 4, new Color(1f, .3f, .4f, 0f));
            lastX = transform.position.x;
        }

        private void OnDestroy()
        {
            if (boss != null && boss.TryGetComponent(out CombatHealth2D health)) health.Damaged -= OnDamaged;
            if (fallMark != null) Destroy(fallMark.gameObject);
            if (lane != null) Destroy(lane.gameObject);
        }

        // ------------------------------------------------------------------ events
        /// <summary>A hit that landed: a flinch when the current action can be interrupted, only a flash when it cannot
        /// (a committed cut, the riposte, the Execution, the transformation, the fall).</summary>
        private void OnDamaged(CombatHealth2D h, int amount, DamageContext2D context)
        {
            if (amount <= 0 || boss == null) return;
            bool heavy = amount >= 2 || boss.State == GuardianState2D.Stunned || boss.State == GuardianState2D.GuardOpen;
            flash = 1f;
            crackBoost = Mathf.Max(crackBoost, heavy ? .75f : .45f);
            bool committed = boss.State == GuardianState2D.Active || boss.State == GuardianState2D.Riposte || boss.State == GuardianState2D.PhaseShift
                             || boss.State == GuardianState2D.Dying || (boss.State == GuardianState2D.Telegraph && boss.Attack == GuardianAttack2D.Execution);
            if (!committed)
            {
                flinch = 1f;
                flinchHeavy = heavy ? 1f : .55f;
            }
            Vector2 at = core != null ? (Vector2)core.T.position : (Vector2)transform.position + Vector2.up * 2f;
            Fx2D.Play("fx_sparks", at, heavy ? 1.6f : 1.1f, new Color(1f, .45f, .5f, .95f), order: 62);
        }

        // ------------------------------------------------------------------ helpers
        private static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        private static float Bump(float a, float b, float x) => x <= a || x >= b ? 0f : Mathf.Sin(Mathf.PI * (x - a) / (b - a));

        private static void Ease(float[] cur, float a, float b, float c, float k)
        {
            cur[0] = Mathf.Lerp(cur[0], a, k);
            cur[1] = Mathf.Lerp(cur[1], b, k);
            cur[2] = Mathf.Lerp(cur[2], c, k);
        }

        private static void SetBlend(Node n, float w)
        {
            n.Blend = Mathf.Clamp01(w);
            if (n.Variant == null) return;
            n.Variant.enabled = n.Blend > .001f;
            var c = n.Variant.color;
            n.Variant.color = new Color(c.r, c.g, c.b, n.Blend);
            n.R.enabled = n.Blend < .999f;
        }

        /// <summary>Two-bone IK in the side group's space: the ankle reaches <paramref name="targetVisual"/> (Visual space),
        /// the knee bends outward, the foot stays level.</summary>
        private void SolveLeg(Node[] leg, Vector2 targetVisual, float footTilt)
        {
            var side = leg[0].T.parent;
            Vector2 target = side.InverseTransformPoint(transform.TransformPoint(targetVisual));
            Vector2 hip = leg[0].T.localPosition;
            Vector2 knee0 = leg[1].Pos, ankle0 = leg[2].Pos;
            float l1 = knee0.magnitude, l2 = ankle0.magnitude;
            float r1 = Mathf.Atan2(knee0.y, knee0.x) * Mathf.Rad2Deg, r2 = Mathf.Atan2(ankle0.y, ankle0.x) * Mathf.Rad2Deg;
            Vector2 v = target - hip;
            float d = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + .01f, l1 + l2 - .002f);
            float baseA = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float thighDir = baseA + Mathf.Acos(cosA) * Mathf.Rad2Deg;   // the knee bends outward
            float thighRot = thighDir - r1;
            Vector2 knee = hip + new Vector2(Mathf.Cos(thighDir * Mathf.Deg2Rad), Mathf.Sin(thighDir * Mathf.Deg2Rad)) * l1;
            Vector2 toAnkle = (hip + v.normalized * d) - knee;
            float shinDir = Mathf.Atan2(toAnkle.y, toAnkle.x) * Mathf.Rad2Deg;
            float shinRot = shinDir - r2 - thighRot;
            leg[0].T.localRotation = Quaternion.Euler(0f, 0f, thighRot);
            leg[1].T.localRotation = Quaternion.Euler(0f, 0f, shinRot);
            leg[2].T.localRotation = Quaternion.Euler(0f, 0f, -(thighRot + shinRot) + footTilt);
        }

        // ------------------------------------------------------------------ the pose, every frame
        public void Tick(float dt)
        {
            if (boss == null) return;
            var state = boss.State;
            var attack = boss.Attack;
            float tau = boss.StateTime;
            bool two = boss.IsPhaseTwo;
            float t = Time.time;
            if (state != lastState)
            {
                if (state == GuardianState2D.Riposte && lastState == GuardianState2D.Guard) { flash = Mathf.Max(flash, .6f); guardFlare = 1f; }
                if (state == GuardianState2D.Stunned) Fx2D.Play("fx_sparks", CorePosition, 1.8f, new Color(.7f, 1f, 1f, .95f), order: 62);
                if (state == GuardianState2D.Active && attack == GuardianAttack2D.Execution)
                    Fx2D.Play("fx_flash", CorePosition, 1.2f, new Color(1f, .45f, .5f, .6f), order: 62);
                lastState = state;
            }
            guardFlare = Mathf.MoveTowards(guardFlare, 0f, dt * 2.5f);
            flinch = Mathf.MoveTowards(flinch, 0f, dt / .38f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
            crackBoost = Mathf.MoveTowards(crackBoost, 0f, dt * .9f);
            float vx = dt > 0f ? (transform.position.x - lastX) / dt : 0f;
            lastX = transform.position.x;

            // ---------------- targets by state (R = front side, L = back side; + = outward / upward)
            float tLean = two ? 6f : 3f, tCrouch = two ? .08f : .04f, tHead = 0f, tGlow = two ? 1.3f : .9f, tCore = 1f;
            float flutter = two ? .6f : 1f, flutterRate = two ? 1.4f : 1f;
            Vector3 wingRest = two ? new Vector3(24f, -30f, -28f) : new Vector3(14f, -38f, -34f);
            Vector3 tWR = wingRest, tWL = wingRest;
            Vector3 tAR = new Vector3(6f, -10f, 0f), tAL = new Vector3(6f, -10f, 0f);
            float tStride = 0f;
            bool armsFront = false;
            float tele = state == GuardianState2D.Telegraph ? S(0f, Mathf.Max(.15f, boss.StateDuration), tau) : 0f;
            switch (state)
            {
                case GuardianState2D.Dormant:
                    tCrouch = .12f; tWR = tWL = new Vector3(-40f, -42f, -22f); tAR = tAL = new Vector3(2f, -4f, 0f); tGlow = .35f; flutter = .3f; break;
                case GuardianState2D.Intro:
                {
                    float u = S(0f, Mathf.Max(.2f, boss.StateDuration), tau);
                    float flare = Bump(.15f, .85f, u);
                    tWR = tWL = Vector3.Lerp(new Vector3(-40f, -42f, -22f), wingRest, u) + new Vector3(38f, 20f, 12f) * flare;
                    tCrouch = Mathf.Lerp(.12f, .04f, u); tGlow = 1.6f; tCore = 1f + .3f * flare;
                    break;
                }
                case GuardianState2D.Stalk:
                    tStride = Mathf.Clamp(vx / 3f, -1f, 1f);
                    break;
                case GuardianState2D.Telegraph:
                    switch (attack)
                    {
                        case GuardianAttack2D.DashCut:
                            tLean = -14f * tele; tCrouch = .18f * tele; tGlow = 1.6f;
                            tWR = Vector3.Lerp(wingRest, new Vector3(55f, -10f, -12f), tele);      // the front blade-wing drawn high and back
                            tWL = Vector3.Lerp(wingRest, new Vector3(-22f, -42f, -30f), tele);
                            tAR = Vector3.Lerp(tAR, new Vector3(-48f, -40f, -10f), tele);
                            tStride = .5f * tele;
                            break;
                        case GuardianAttack2D.PiercingFall:
                            tLean = 0f; tGlow = 1.4f;
                            tWR = tWL = Vector3.Lerp(wingRest, new Vector3(72f, 22f, 12f), tele);  // wings point up
                            tAR = tAL = Vector3.Lerp(tAR, new Vector3(140f, 10f, 0f), tele);
                            break;
                        case GuardianAttack2D.CrossCuts:
                            tLean = -6f * tele; tCrouch = .1f * tele; tGlow = 1.3f;
                            tWR = Vector3.Lerp(wingRest, new Vector3(-20f, -22f, -12f), tele);     // low, ready to sweep forward
                            tWL = Vector3.Lerp(wingRest, new Vector3(52f, -8f, -10f), tele);       // high behind, the second cut
                            tAR = Vector3.Lerp(tAR, new Vector3(-30f, -20f, 0f), tele);
                            break;
                        case GuardianAttack2D.Execution:
                            // the wings close a corridor, the core swells and burns: the longest, clearest tell
                            tLean = -6f * tele; tCrouch = .26f * tele; tGlow = 2.6f + .8f * Mathf.Sin(t * 18f);
                            tWR = tWL = Vector3.Lerp(wingRest, new Vector3(-2f, 2f, 0f), S(0f, .5f, tele));
                            tCore = 1f + .7f * tele + .12f * Mathf.Sin(t * 22f) * tele;
                            tAR = Vector3.Lerp(tAR, new Vector3(-60f, -30f, 0f), tele);
                            flutter = .25f;
                            break;
                    }
                    break;
                case GuardianState2D.Active:
                    switch (attack)
                    {
                        case GuardianAttack2D.DashCut:
                            tLean = 18f; tCrouch = .1f; tGlow = 1.4f; tStride = 1f;
                            tWR = new Vector3(-46f, -26f, -16f);   // the front blade sweeps down and forward with the lunge
                            tWL = new Vector3(-12f, -52f, -40f);
                            tAR = new Vector3(86f, 8f, 10f); tAL = new Vector3(-20f, -30f, 0f);
                            flutter = .2f;
                            break;
                        case GuardianAttack2D.Execution:
                            tLean = 24f; tCrouch = .12f; tGlow = 2.4f; tStride = 1.2f; tCore = 1.5f;
                            tWR = tWL = new Vector3(-36f, -46f, -30f);   // streamlined behind the lunge
                            tAR = new Vector3(92f, 2f, 0f); tAL = new Vector3(-26f, -30f, 0f);
                            flutter = .1f;
                            break;
                        case GuardianAttack2D.PiercingFall:
                            tLean = 0f; tGlow = 1.6f;
                            tWR = tWL = new Vector3(84f, 30f, 22f);      // swept up while it drops
                            tAR = tAL = new Vector3(24f, -12f, 0f);
                            flutter = .2f;
                            break;
                        case GuardianAttack2D.CrossCuts:
                            tGlow = 1.3f; flutter = .2f;
                            if (!boss.SecondCut) { tLean = 10f; tWR = new Vector3(-62f, -22f, -10f); tWL = new Vector3(50f, -10f, -10f); tAR = new Vector3(64f, -6f, 0f); }
                            else { tLean = -8f; tWR = new Vector3(-30f, -36f, -24f); tWL = new Vector3(78f, 32f, 26f); tAL = new Vector3(104f, 10f, 0f); tAR = new Vector3(20f, -14f, 0f); }
                            break;
                    }
                    break;
                case GuardianState2D.Guard:
                    // a very visible guard: forearms crossed before the core, blade-wings wrapped in front
                    tCrouch = .12f; tLean = 0f; tGlow = 1.2f; armsFront = true;
                    tWR = tWL = new Vector3(-24f, -56f, -46f);
                    tAR = tAL = new Vector3(-26f, -118f, -10f);
                    flutter = .3f;
                    break;
                case GuardianState2D.Riposte:
                {
                    bool cut = tau >= .22f;
                    tLean = cut ? 16f : 4f; tGlow = 1.8f; tCrouch = .08f; flutter = .2f;
                    tWR = cut ? new Vector3(-52f, -22f, -10f) : new Vector3(44f, -6f, -8f);
                    tWL = new Vector3(-16f, -44f, -34f);
                    tAR = cut ? new Vector3(82f, 10f, 8f) : new Vector3(-40f, -60f, 0f);
                    break;
                }
                case GuardianState2D.GuardOpen:
                case GuardianState2D.Recover:
                {
                    bool desperate = boss.DesperateActive && state == GuardianState2D.Recover;
                    tLean = desperate ? 14f : 9f; tCrouch = desperate ? .22f : .12f; tGlow = desperate ? .35f : .55f;
                    tWR = tWL = two ? new Vector3(-6f, -36f, -34f) : new Vector3(-14f, -40f, -38f);   // lowered: exposed
                    tAR = tAL = new Vector3(2f, -4f, 4f);
                    flutter = .5f;
                    break;
                }
                case GuardianState2D.Stunned:
                    tLean = 16f; tCrouch = .18f; tHead = -14f; tGlow = .3f;
                    tWR = tWL = new Vector3(-32f, -44f, -34f) + new Vector3(4f, 3f, 0f) * Mathf.Sin(t * 11f);
                    tAR = tAL = new Vector3(-2f, 0f, 8f);
                    flutter = .2f;
                    break;
                case GuardianState2D.PhaseShift:
                {
                    // it stops; the core pulses hard; the wings fold round it; the limbs tremble; cracks and the new
                    // visor, core and torn tips come through; it opens again in a lower, tenser stance
                    float fold = S(.2f, .8f, tau) * (1f - S(1.3f, 1.85f, tau));
                    tWR = tWL = Vector3.Lerp(new Vector3(24f, -30f, -28f), new Vector3(-46f, -62f, -40f), fold);
                    tCrouch = .08f + .1f * fold; tLean = 6f * S(1.3f, 1.85f, tau); tHead = -10f * fold;
                    tCore = 1f + .38f * Mathf.Abs(Mathf.Sin(tau * 14f)) * (1f - S(1.6f, 1.9f, tau));
                    tGlow = 2.2f;
                    float tremble = S(.3f, .5f, tau) * (1f - S(1.2f, 1.5f, tau));
                    tAR += new Vector3(4f, 5f, 3f) * tremble * Mathf.Sin(t * 41f);
                    tAL += new Vector3(4f, 5f, 3f) * tremble * Mathf.Sin(t * 37f + 1f);
                    flutter = 0f;
                    if (cracks != null) cracks.Blend = Mathf.Max(cracks.Blend, S(.45f, 1.25f, tau));
                    SetBlend(visor, Mathf.Max(visor.Blend, S(.7f, 1.1f, tau)));
                    SetBlend(core, Mathf.Max(core.Blend, S(.6f, 1.2f, tau)));
                    SetBlend(wingR[2], Mathf.Max(wingR[2].Blend, S(.9f, 1.3f, tau)));
                    SetBlend(wingL[2], Mathf.Max(wingL[2].Blend, S(1.0f, 1.4f, tau)));
                    if (!phaseFx1 && tau >= .9f) { phaseFx1 = true; Fx2D.Play("fx_sparks", CorePosition, 2f, new Color(1f, .35f, .4f, .95f), order: 62); }
                    if (!phaseFx2 && tau >= 1.35f) { phaseFx2 = true; Sfx2D.PlayAt("boss.dash", CorePosition, .8f, .8f); }
                    break;
                }
                case GuardianState2D.Dying:
                case GuardianState2D.Dead:
                {
                    float u = state == GuardianState2D.Dead ? 9f : tau;
                    // the core loses its rhythm, the wings fold joint by joint, the arms give, it tries to stand,
                    // one last pulse, it collapses, the energy goes
                    tWR = tWL = new Vector3(Mathf.Lerp(wingRest.x, -50f, S(.1f, .7f, u)), Mathf.Lerp(wingRest.y, -66f, S(.3f, .9f, u)),
                                            Mathf.Lerp(wingRest.z, -42f, S(.5f, 1.1f, u)));
                    tAR = tAL = Vector3.Lerp(tAR, new Vector3(-2f, 0f, 12f), S(.2f, .8f, u));
                    float tryStand = Bump(.8f, 1.45f, u);
                    float collapse = S(1.5f, 2.2f, u);
                    tCrouch = Mathf.Lerp(.22f, .05f, tryStand) * (1f - collapse) + 1.25f * collapse;
                    tLean = 10f * (1f - tryStand) + 34f * collapse;
                    tHead = -6f - 18f * collapse;
                    float pulse = u > 1.35f && u < 1.6f ? 2.6f : .25f + .6f * Mathf.PerlinNoise(t * 9f, 3f);
                    tGlow = pulse * (1f - S(1.7f, 2.3f, u));
                    tCore = 1f + (u > 1.35f && u < 1.6f ? .5f : 0f);
                    flutter = 0f;
                    if (!deathFlash && u >= 1.4f) { deathFlash = true; Fx2D.Play("fx_flash", CorePosition, 1.5f, new Color(1f, .45f, .5f, .75f), order: 62); }
                    if (!deathDust && u >= 1.9f)
                    {
                        // the energy leaves it: red motes rise from the fallen body and a last soft ring
                        deathDust = true;
                        Vector2 at = (Vector2)transform.position + Vector2.up * .8f;
                        for (int i = 0; i < 5; i++) BossVfx2D.Sparks(at + new Vector2(UnityEngine.Random.Range(-.9f, .9f), UnityEngine.Random.Range(0f, 1.2f)), new Color(1f, .4f, .5f, .8f), 4);
                        BossVfx2D.Ring(at, new Color(1f, .5f, .6f, .45f), 3.2f, .9f, false);
                    }
                    fade = 1f - .85f * S(1.85f, 2.4f, u);
                    break;
                }
            }

            // ---------------- reactions on top (never on a committed action: OnDamaged already filtered those)
            if (flinch > 0f)
            {
                float f = flinch * flinchHeavy;
                tLean -= 14f * f; tHead -= 10f * f; tCrouch += .06f * f;
                tWR += new Vector3(-16f, -8f, 0f) * f; tWL += new Vector3(-16f, -8f, 0f) * f;
            }

            // ---------------- smooth and apply
            float k = 1f - Mathf.Exp(-dt * (state == GuardianState2D.Active || state == GuardianState2D.Riposte ? 22f : two ? 13f : 10f));
            lean = Mathf.Lerp(lean, tLean, k);
            crouch = Mathf.Lerp(crouch, tCrouch, k);
            headTilt = Mathf.Lerp(headTilt, tHead, k);
            glow = Mathf.Lerp(glow, tGlow, k);
            coreScale = Mathf.Lerp(coreScale, tCore, 1f - Mathf.Exp(-dt * 14f));
            stride = Mathf.Lerp(stride, tStride, k);
            Ease(wR, tWR.x, tWR.y, tWR.z, k);
            Ease(wL, tWL.x, tWL.y, tWL.z, k);
            Ease(aR, tAR.x, tAR.y, tAR.z, k);
            Ease(aL, tAL.x, tAL.y, tAL.z, k);
            Glow = glow;

            // breath: torso and core; the wings flutter on their own rhythms (never mirror images of each other)
            bool alive = state != GuardianState2D.Dead && state != GuardianState2D.Dying;
            float breath = alive ? Mathf.Sin(t * (two ? 2.6f : 2.0f)) : 0f;
            pelvis.T.localPosition = pelvis.Pos + new Vector3(0f, -crouch + .012f * breath, 0f);
            pelvis.T.localRotation = Quaternion.Euler(0f, 0f, -lean * .25f);
            torso.T.localRotation = Quaternion.Euler(0f, 0f, -lean * .75f);
            torso.T.localScale = new Vector3(1f + .012f * breath, 1f + .018f * breath, 1f);
            head.T.localRotation = Quaternion.Euler(0f, 0f, headTilt - .35f * lean * .3f + LookAtProtagonist());
            for (int i = 0; i < 3; i++)
            {
                float fr = flutter * (3f + 2.5f * i) * Mathf.Sin(t * (1.7f + .25f * i) * flutterRate - .5f * i);
                float fl = flutter * (3.4f + 2.2f * i) * Mathf.Sin(t * (1.93f + .21f * i) * flutterRate - .55f * i + 1.3f);
                wingR[i].T.localRotation = Quaternion.Euler(0f, 0f, wR[i] + fr);
                wingL[i].T.localRotation = Quaternion.Euler(0f, 0f, wL[i] + fl);
                float sway = alive ? (i == 0 ? 2f : 1.2f) * Mathf.Sin(t * 1.6f + i * .7f) : 0f;
                armR[i].T.localRotation = Quaternion.Euler(0f, 0f, aR[i] + sway);
                armL[i].T.localRotation = Quaternion.Euler(0f, 0f, aL[i] - sway * .8f);
            }
            // guard: the crossed forearms and hands come in front of the core
            int frontBoost = armsFront ? 16 : 0;
            for (int i = 1; i < 3; i++)
            {
                armR[i].R.sortingOrder = armR[i].Order + frontBoost;
                armL[i].R.sortingOrder = armL[i].Order + frontBoost - (armsFront ? 1 : 0);
            }
            // legs: planted feet (two-bone IK), a stride when it moves or lunges, tucked while it hovers
            float hover = boss.Hover;
            float tuck = Mathf.Clamp01(hover / 1.2f);
            float walk = state == GuardianState2D.Stalk ? Mathf.Sin(t * 7f) * Mathf.Abs(stride) * .18f : 0f;
            Vector2 ar = ankleRestR + new Vector2(.32f * stride + walk, Mathf.Max(0f, walk) * .4f + .55f * tuck);
            Vector2 al = ankleRestL + new Vector2(-.28f * stride - walk, Mathf.Max(0f, -walk) * .4f + .55f * tuck);
            if (tuck > 0f) { ar.x -= .12f * tuck; al.x += .12f * tuck; }
            SolveLeg(legR, ar, 0f);
            SolveLeg(legL, al, 0f);

            // core: a red pulse that follows its state (brighter tells, unstable when it falls)
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * (two ? 5.2f : 3.6f))), 5f);
            float cs = coreScale * (1f + .08f * beat);
            core.T.localScale = new Vector3(cs, cs, 1f);
            var coreTint = Color.Lerp(new Color(.62f, .5f, .54f, 1f), Color.white, Mathf.Clamp01(glow / 1.4f));
            if (two && state != GuardianState2D.PhaseShift)
            {
                // phase II reached without the scene (tests, a load): the variants are simply on
                cracks.Blend = Mathf.MoveTowards(cracks.Blend, 1f, dt * 2f);
                foreach (var n in new[] { visor, core, wingR[2], wingL[2] }) if (n.Blend < 1f) SetBlend(n, Mathf.MoveTowards(n.Blend, 1f, dt * 2f));
            }
            if (cracks != null) cracks.R.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(cracks.Blend * (.7f + .2f * beat), crackBoost)) * fade);
            float phaseSum = visor.Blend + core.Blend + wingR[2].Blend + wingL[2].Blend + (cracks != null ? cracks.Blend : 0f);
            PhaseBlend = phaseSum / 5f;

            // colour: a brief red flash on a landed hit, the tell glow, the final fade
            var tint = Color.Lerp(Color.white, new Color(1f, .62f, .66f, 1f), flash * .7f);
            if (state == GuardianState2D.Telegraph) tint = Color.Lerp(tint, new Color(1f, .78f, .82f, 1f), .18f + .12f * Mathf.Sin(t * 16f));
            if (state == GuardianState2D.Dying || state == GuardianState2D.Dead) tint = Color.Lerp(tint, new Color(.5f, .44f, .5f, 1f), S(.6f, 2.2f, tau));
            foreach (var r in all)
            {
                if (r == null || r == cracks.R) continue;
                float a = r == visor.Variant || r == core.Variant || r == wingR[2].Variant || r == wingL[2].Variant
                    ? (r == visor.Variant ? visor.Blend : r == core.Variant ? core.Blend : r == wingR[2].Variant ? wingR[2].Blend : wingL[2].Blend) : 1f;
                var c = r == core.R || r == core.Variant ? tint * coreTint : tint;
                r.color = new Color(c.r, c.g, c.b, a * fade);
            }

            // supporting telegraph art (follows the existing markers, which stay the authority)
            UpdateSupportFx(state, attack, tau, dt, t);
        }

        private float guardFlare;

        /// <summary>Back to the phase I look at once (the protagonists respawned: the fight starts over).</summary>
        public void ResetVisuals()
        {
            foreach (var n in new[] { visor, core, wingR[2], wingL[2] }) SetBlend(n, 0f);
            if (cracks != null) cracks.Blend = 0f;
            phaseFx1 = phaseFx2 = deathFlash = deathDust = false;
            fade = 1f;
            flinch = flash = crackBoost = guardFlare = 0f;
        }

        private float LookAtProtagonist()
        {
            var d = GameplayDirector2D.Instance;
            if (d == null || d.Active == null) return 0f;
            float dy = d.Active.transform.position.y + 1.2f - (head.T.position.y);
            return Mathf.Clamp(dy * 4f, -8f, 8f);   // the mask follows the protagonist's height, discreetly
        }

        private void UpdateSupportFx(GuardianState2D state, GuardianAttack2D attack, float tau, float dt, float t)
        {
            // guard glow (Brillo_Guardia): clear while guarding, flares when the guard is struck (the riposte)
            float g = state == GuardianState2D.Guard ? .75f + .2f * Mathf.Sin(t * 12f) : 0f;
            g = Mathf.Max(g, guardFlare);
            var gc = guardGlow.color;
            guardGlow.color = new Color(gc.r, gc.g, gc.b, Mathf.MoveTowards(gc.a, g, dt * 5f));
            // the fall mark (Marca_Caida) rides the existing floor marker, brighter once it locks
            bool falling = (state == GuardianState2D.Telegraph || state == GuardianState2D.Active) && attack == GuardianAttack2D.PiercingFall;
            if (falling) fallMark.transform.position = new Vector3(boss.FallMarkX, boss.FloorY + .08f, 0f);
            float fm = falling ? (boss.FallMarkLocked ? 1f : .55f) : 0f;
            fallMark.color = new Color(1f, .4f, .5f, Mathf.MoveTowards(fallMark.color.a, fm, dt * 6f));
            // the Execution lane (Carril_Ejecucion) across the whole arena during its tell
            bool exec = state == GuardianState2D.Telegraph && attack == GuardianAttack2D.Execution;
            if (exec)
            {
                // a low band along the floor of the whole arena (sprite is 1 u wide at scale 1)
                float w = boss.ArenaMaxX - boss.ArenaMinX;
                float h1 = lane.sprite.rect.height / Mathf.Max(1f, lane.sprite.rect.width);
                lane.transform.position = new Vector3((boss.ArenaMinX + boss.ArenaMaxX) * .5f, boss.FloorY + .32f, 0f);
                lane.transform.localScale = new Vector3(w, .5f / Mathf.Max(.01f, h1), 1f);
            }
            lane.color = new Color(1f, .3f, .4f, Mathf.MoveTowards(lane.color.a, exec ? .45f + .25f * Mathf.Sin(t * 14f) : 0f, dt * 4f));
        }

        // ------------------------------------------------------------------ effects asked by the controller
        /// <summary>A fading copy of the silhouette (torso, pelvis, head, wings, upper limbs) left by the fast cuts.</summary>
        public void Afterimage(Color tint)
        {
            var root = new GameObject("Guardian afterimage");
            foreach (var r in silhouette)
            {
                if (r == null || !r.enabled) continue;
                var go = new GameObject("ghost");
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                var c = go.AddComponent<SpriteRenderer>();
                c.sprite = r.sprite;
                c.flipX = r.flipX;
                c.sortingOrder = 12;
                c.color = tint;
                go.AddComponent<GuardianAfterimage2D>();
            }
            root.AddComponent<GuardianAfterimage2D>();
        }

        /// <summary>The painted cut arc (Arco_Corte), centred where the controller draws its cut, oriented like it.</summary>
        public static void SlashArc(Vector2 at, float angle, float size, Color tint, int facing)
        {
            var r = Fx("fx_arco_corte", null, size, 18, tint);
            r.transform.position = at;
            r.transform.rotation = Quaternion.Euler(0f, 0f, angle * facing);
            r.flipX = facing < 0;
            r.gameObject.AddComponent<GuardianAfterimage2D>();
        }

        /// <summary>The dash trail (Estela_Desplazamiento) stretched along the line it crossed.</summary>
        public static void Streak(float fromX, float toX, float y, Color tint, float thickness)
        {
            var r = Fx("fx_estela_desplazamiento", null, 1f, 17, tint);
            r.transform.position = new Vector3((fromX + toX) * .5f, y, 0f);
            var b = r.sprite.bounds.size;
            r.transform.localScale = new Vector3(Mathf.Max(.5f, Mathf.Abs(toX - fromX)) / Mathf.Max(.01f, b.x), thickness / Mathf.Max(.01f, b.y), 1f);
            r.flipX = toX < fromX;
            r.gameObject.AddComponent<GuardianAfterimage2D>();
        }

        /// <summary>A red burst where the piercing fall really lands (with the existing dust, waves and shake). The
        /// package's Impacto_Rojo is a flat vector star: it read as a placeholder in Game View, so the project's animated
        /// burst is used instead.</summary>
        public static void Impact(Vector2 at)
        {
            Fx2D.Play("fx_burst", at + Vector2.up * .5f, 2.2f, new Color(1f, .4f, .48f, .9f), order: 61);
        }
    }
}
