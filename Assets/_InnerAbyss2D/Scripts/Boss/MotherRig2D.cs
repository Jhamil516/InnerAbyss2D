using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable] public sealed class MotherRigPart2D { public string id, file, parent, role; public float x, y, pivotX, pivotY, height, rot; public int order; }
    [Serializable] public sealed class MotherRigSegment2D
    {
        public string file, variant;
        public float pivotX, pivotY, height, x, y, variantPivotX, variantPivotY, variantHeight;
    }
    [Serializable] public sealed class MotherRigChain2D { public string id, kind; public float x, y, droop; public int dir, order; public MotherRigSegment2D[] segments; }
    [Serializable] public sealed class MotherRigDef2D { public float upperY, noduleCanvas; public MotherRigPart2D[] parts; public MotherRigChain2D[] chains; }

    /// <summary>The eight expressions of the guardian's single face (Production_Assets/Face).</summary>
    public enum MotherFace2D { Neutral, Preparacion, Ataque, Dolor, Furia, Infeccion, Agotamiento, Derrota }

    /// <summary>
    /// Articulated rig of the Madre de las Esporas (Act II boss), built from the 48 production pieces prepared by Codex
    /// (09_docs/Boss_Act2_Redesign/Production_Assets → Resources/Npcs/Village/act2/boss_v2, mother_rig.json written by
    /// .claude/skills/enemy-boss-animation/tools/prepare_mother_v2.py). Purely visual: <see cref="SporeMotherBoss2D"/>
    /// keeps the fight (states, attacks, hitboxes, nodules' health, phases, death, D04, D1); this reads its state.
    ///
    /// Hierarchy: Roots (floor) → anchored base, two root branches and four tentacles (three segments each, every
    /// segment the child of the previous one) and the lower nodule; Upper body (0, 4.3) → rear mass, six petals,
    /// receptacle, core with its halo, crown, face (eight expressions on one anchor) and the two side nodules.
    /// Phase II never replaces the body: petals, root segments, base and core cross-fade one by one to their withered /
    /// infected variants on the same transforms, from the outside in.
    /// Motion is layered and offset per piece (no two petals share an angle or a rhythm, root tips lag their bases):
    /// breath, idle, attack anticipation/strike/recovery, pain, the transformation and the collapse.
    /// </summary>
    public sealed class MotherRig2D : MonoBehaviour
    {
        public const string ArtPath = "Village/act2/boss_v2/";
        private const int SortingOrder = 2;   // the whole guardian sorts behind the protagonists (orders 3–5)

        public Transform Upper { get; private set; }
        public Transform Roots { get; private set; }
        public Transform Crown { get; private set; }
        public float NoduleCanvas { get; private set; } = 2f;
        /// <summary>Tests: current expression, pieces built, average phase-II blend, petal angles, a segment angle.</summary>
        public MotherFace2D Face { get; private set; } = MotherFace2D.Neutral;
        public int Pieces { get; private set; }
        public float PhaseBlend { get; private set; }
        public float PetalAngle(int i) => i >= 0 && i < petals.Count ? petals[i].T.localEulerAngles.z : 0f;
        public float SegmentAngle(int chain, int segment) =>
            chain >= 0 && chain < chains.Count && segment >= 0 && segment < chains[chain].Segs.Count ? Mathf.DeltaAngle(0f, chains[chain].Segs[segment].T.localEulerAngles.z) : 0f;
        public int ChainCount => chains.Count;
        public float CoreGlow => coreGlow != null ? coreGlow.color.a : 0f;
        public Vector2 FacePosition => face != null ? (Vector2)face.position : Vector2.zero;

        private SporeMotherBoss2D boss;
        private MotherRigDef2D def;

        private sealed class Piece
        {
            public Transform T;
            public SpriteRenderer R, Variant;
            public Vector3 Pos, Scale = Vector3.one;
            public float Rot, Blend;
            public int Outward, Group;      // petals: +1 left (opening = counter-clockwise), -1 right; 0 sup, 1 lat, 2 inf
            public float Phase, Rate, Amp;
            public SpriteRenderer Tear;
        }

        private sealed class Chain
        {
            public Transform Root;
            public readonly List<Piece> Segs = new List<Piece>();
            public int Dir;
            public bool IsRoot;
            public float Droop, Phase;
        }

        private readonly List<Piece> petals = new List<Piece>();
        private readonly List<Chain> chains = new List<Chain>();
        private readonly List<Piece> variants = new List<Piece>();          // everything that withers in phase II
        private readonly Dictionary<MotherFace2D, SpriteRenderer> faces = new Dictionary<MotherFace2D, SpriteRenderer>();
        private Piece posterior, torso, core, baseP, crown;
        private Transform face;
        private Vector3 facePos;
        private SpriteRenderer coreGlow;
        private Light2D coreLight;
        private MotherFace2D facePrev = MotherFace2D.Neutral;
        private float faceBlend = 1f, painTimer, painSide, lookX, infectionFlicker, nextFlicker = 5f;
        private float open = .55f, vulnerable, sweepRaise, lean;
        private bool shiftCracks, shiftRoots, shiftGasp, shiftRoar, debrisDone;
        private float lastShiftTime = -1f;
        private readonly List<SpriteRenderer> renderersForTint = new List<SpriteRenderer>();

        // ------------------------------------------------------------------ construction
        public static MotherRig2D TryCreate(SporeMotherBoss2D boss)
        {
            var asset = Resources.Load<TextAsset>("Npcs/" + ArtPath + "mother_rig");
            if (asset == null || Resources.Load<Texture2D>("Npcs/" + ArtPath + "torso") == null) return null;
            var def = JsonUtility.FromJson<MotherRigDef2D>(asset.text);
            if (def?.parts == null || def.chains == null) return null;
            var rig = boss.gameObject.AddComponent<MotherRig2D>();
            rig.boss = boss;
            rig.def = def;
            rig.NoduleCanvas = def.noduleCanvas > 0f ? def.noduleCanvas : 2f;
            rig.Build();
            return rig;
        }

        internal static SpriteRenderer Sprite(string file, Transform parent, Vector2 pivot, float worldHeight, int order, Vector3 local = default)
        {
            var go = new GameObject(file);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>("Npcs/" + ArtPath + file);
            r.sprite = tex != null ? NpcArt2D.Get(ArtPath + file, pivot, tex.height / Mathf.Max(.01f, worldHeight)) : WorldArt2D.Get("glow_soft");
            r.sortingOrder = order;
            return r;
        }

        private void Build()
        {
            if (!TryGetComponent(out SortingGroup group)) group = gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;
            Roots = new GameObject("Roots").transform;
            Roots.SetParent(transform, false);
            Upper = new GameObject("Upper body").transform;
            Upper.SetParent(transform, false);
            Upper.localPosition = new Vector3(0f, def.upperY, 0f);
            face = new GameObject("Face").transform;
            face.SetParent(Upper, false);

            var byId = new Dictionary<string, MotherRigPart2D>();
            foreach (var p in def.parts) byId[p.id] = p;
            foreach (var p in def.parts)
            {
                Transform parent = p.parent == "roots" ? Roots : Upper;
                switch (p.role)
                {
                    case "petal":
                    {
                        int i = petals.Count;
                        var piece = MakePiece(p, parent, 30 + 10 * (p.order - 3));
                        piece.Outward = i % 2 == 0 ? 1 : -1;
                        piece.Group = i / 2;
                        piece.Phase = i * 1.37f + .4f * piece.Group;
                        piece.Rate = .82f + .09f * ((i * 7) % 5);
                        piece.Amp = 2.2f + .6f * ((i * 3) % 4);
                        if (byId.TryGetValue(p.id + "_w", out var w)) AddVariant(piece, w);
                        // a torn edge that shows through the transformation (Damage_Overlays/Desgarro_Petalo)
                        if (piece.Group == 1)
                        {
                            piece.Tear = Sprite("petal_tear", piece.T, new Vector2(.5f, .5f), .9f, piece.R.sortingOrder + 2,
                                new Vector3(-piece.Outward * .55f, 1.35f, 0f));
                            piece.Tear.color = new Color(1f, 1f, 1f, 0f);
                        }
                        petals.Add(piece);
                        break;
                    }
                    case "face":
                    {
                        if (faces.Count == 0)
                        {
                            facePos = new Vector3(p.x, p.y, 0f);
                            face.localPosition = facePos;
                        }
                        string name = p.id.Substring(5);
                        foreach (MotherFace2D f in Enum.GetValues(typeof(MotherFace2D)))
                            if (f.ToString().ToLowerInvariant() == name)
                            {
                                var r = Sprite(p.file, face, new Vector2(p.pivotX, p.pivotY), p.height, 110);
                                r.enabled = f == MotherFace2D.Neutral;
                                faces[f] = r;
                                Pieces++;
                            }
                        break;
                    }
                    case "posterior" when p.id == "posterior": posterior = MakePiece(p, parent, 20); break;
                    case "torso": torso = MakePiece(p, parent, 60); break;
                    case "core":
                        core = MakePiece(p, parent, 70);
                        if (byId.TryGetValue("core_w", out var cw)) AddVariant(core, cw);
                        coreLight = WorldPickup2D.AddGlow(core.T.gameObject, new Color(.4f, 1f, .95f), 3.6f, .6f);
                        break;
                    case "overlay" when p.id == "core_glow":
                        coreGlow = Sprite(p.file, Upper, new Vector2(p.pivotX, p.pivotY), p.height, 80, new Vector3(p.x, p.y, 0f));
                        Pieces++;
                        break;
                    case "base":
                        baseP = MakePiece(p, parent, 90);
                        if (byId.TryGetValue("base_w", out var bw)) AddVariant(baseP, bw);
                        break;
                    case "crown":
                        crown = MakePiece(p, parent, 100);
                        Crown = crown.T;
                        break;
                    default:
                        if (p.id == "posterior") posterior = MakePiece(p, parent, 20);
                        break;
                }
            }
            for (int c = 0; c < def.chains.Length; c++) BuildChain(def.chains[c], c);
            // a soft rose light of her own (the earlier .55 washed the tissue out to white highlights under the throne's red)
            WorldPickup2D.AddGlow(Upper.gameObject, new Color(1f, .6f, .82f), 5.5f, .28f);
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) renderersForTint.Add(r);
        }

        private Piece MakePiece(MotherRigPart2D p, Transform parent, int order)
        {
            var r = Sprite(p.file, parent, new Vector2(p.pivotX, p.pivotY), p.height, order, new Vector3(p.x, p.y, 0f));
            r.transform.localRotation = Quaternion.Euler(0f, 0f, p.rot);
            Pieces++;
            return new Piece { T = r.transform, R = r, Pos = r.transform.localPosition, Rot = p.rot };
        }

        /// <summary>The phase-II variant rides the same transform (same pivot spot), drawn over the healthy piece.</summary>
        private void AddVariant(Piece piece, MotherRigPart2D v)
        {
            Vector2 delta = new Vector2(v.x - piece.Pos.x, v.y - piece.Pos.y);
            delta = Quaternion.Euler(0f, 0f, -piece.Rot) * delta;
            piece.Variant = Sprite(v.file, piece.T, new Vector2(v.pivotX, v.pivotY), v.height, piece.R.sortingOrder + 1, delta);
            piece.Variant.color = new Color(1f, 1f, 1f, 0f);
            piece.Variant.enabled = false;
            variants.Add(piece);
            Pieces++;
        }

        private void BuildChain(MotherRigChain2D c, int index)
        {
            var chain = new Chain { Dir = c.dir, IsRoot = c.kind == "root", Droop = c.droop, Phase = index * 1.9f };
            chain.Root = new GameObject(c.id).transform;
            chain.Root.SetParent(Roots, false);
            chain.Root.localPosition = new Vector3(c.x, c.y, 0f);
            chain.Root.localScale = new Vector3(c.dir, 1f, 1f);           // left branches are mirrored right ones
            Transform parent = chain.Root;
            for (int i = 0; i < c.segments.Length; i++)
            {
                var s = c.segments[i];
                // each joint: the parent's tube end fades away over its child drawn just beneath it
                int order = c.order * 10 + (c.segments.Length - i);
                var r = Sprite(s.file, parent, new Vector2(s.pivotX, s.pivotY), s.height, order, new Vector3(s.x, s.y, 0f));
                r.transform.localRotation = Quaternion.Euler(0f, 0f, -c.droop);
                var piece = new Piece { T = r.transform, R = r, Pos = r.transform.localPosition, Rot = -c.droop };
                Pieces++;
                if (!string.IsNullOrEmpty(s.variant))
                {
                    var v = Sprite(s.variant, r.transform, new Vector2(s.variantPivotX, s.variantPivotY), s.variantHeight, order);
                    v.sortingOrder = order;
                    v.color = new Color(1f, 1f, 1f, 0f);
                    v.enabled = false;
                    piece.Variant = v;
                    variants.Add(piece);
                    Pieces++;
                }
                chain.Segs.Add(piece);
                parent = r.transform;
            }
            chains.Add(chain);
        }

        // ------------------------------------------------------------------ events from the fight
        /// <summary>A nodule was struck: the face winces and the body flinches away from that side.</summary>
        public void Hurt(Vector2 at)
        {
            painTimer = .5f;
            painSide = Mathf.Sign(at.x - transform.position.x);
            if (at != Vector2.zero) MotherFlash2D.Play("fx_impacto_nodulo", at, 1.6f, .32f, new Color(1f, 1f, 1f, .9f));
        }

        /// <summary>Back to the healthy phase I look at once (the protagonists respawned: the fight starts over).</summary>
        public void ResetVisuals()
        {
            foreach (var p in variants) SetBlend(p, 0f);
            foreach (var p in petals) if (p.Tear != null) p.Tear.color = new Color(1f, 1f, 1f, 0f);
            shiftCracks = shiftRoots = shiftGasp = shiftRoar = debrisDone = false;
            lastShiftTime = -1f;
            SetFace(MotherFace2D.Neutral, true);
            foreach (var r in renderersForTint) if (r != null) { var c = r.color; r.color = new Color(1f, 1f, 1f, c.a); }
            PhaseBlend = 0f;
        }

        private static void SetBlend(Piece p, float w)
        {
            p.Blend = Mathf.Clamp01(w);
            if (p.Variant == null) return;
            p.Variant.enabled = p.Blend > .001f;
            var c = p.Variant.color;
            p.Variant.color = new Color(c.r, c.g, c.b, p.Blend);
            p.R.enabled = p.Blend < .999f;       // the healthy piece stays whole beneath until the variant covers it
        }

        private void SetFace(MotherFace2D next, bool instant = false)
        {
            if (next == Face && !instant) return;
            if (instant)
            {
                foreach (var kv in faces) { kv.Value.enabled = kv.Key == next; kv.Value.color = Color.white; kv.Value.sortingOrder = 110; }
                Face = facePrev = next;
                faceBlend = 1f;
                return;
            }
            facePrev = Face;
            Face = next;
            faceBlend = 0f;
        }

        private void UpdateFace(float dt)
        {
            faceBlend = Mathf.MoveTowards(faceBlend, 1f, dt / .14f);   // a quick cross-fade, never a jump of the whole head
            foreach (var kv in faces)
            {
                var r = kv.Value;
                if (kv.Key == Face) { r.enabled = true; r.sortingOrder = 111; r.color = new Color(1f, 1f, 1f, faceBlend); }
                else if (kv.Key == facePrev && faceBlend < 1f) { r.enabled = true; r.sortingOrder = 110; r.color = Color.white; }
                else r.enabled = false;
            }
        }

        // ------------------------------------------------------------------ animation
        private static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        private static float Bump(float a, float b, float x) => x <= a || x >= b ? 0f : Mathf.Sin(Mathf.PI * (x - a) / (b - a));

        private MotherFace2D DesiredFace(MotherState2D state, float tau, bool two)
        {
            switch (state)
            {
                case MotherState2D.Dead: return MotherFace2D.Derrota;
                case MotherState2D.Dying: return tau < 1.5f ? MotherFace2D.Agotamiento : MotherFace2D.Derrota;
                case MotherState2D.PhaseShift: return tau < .9f ? MotherFace2D.Dolor : MotherFace2D.Infeccion;
            }
            if (painTimer > 0f) return MotherFace2D.Dolor;
            switch (state)
            {
                case MotherState2D.Telegraph: return MotherFace2D.Preparacion;
                case MotherState2D.Active: return MotherFace2D.Ataque;
                case MotherState2D.Vulnerable: return MotherFace2D.Agotamiento;
            }
            if (!two) return MotherFace2D.Neutral;
            return infectionFlicker > 0f ? MotherFace2D.Infeccion : MotherFace2D.Furia;
        }

        /// <summary>Called by the guardian every frame (instead of its single-image animation).</summary>
        public void Tick(float dt)
        {
            if (boss == null) return;
            var state = boss.State;
            if (state == MotherState2D.Dead) return;   // the collapsed pose stays while the farewell fades her colours
            float t = Time.time;
            var attack = boss.Attack;
            float tau = boss.StateTime;
            bool two = boss.IsPhaseTwo;
            bool shifting = state == MotherState2D.PhaseShift;
            bool dying = state == MotherState2D.Dying || state == MotherState2D.Dead;
            float dieT = state == MotherState2D.Dead ? 99f : state == MotherState2D.Dying ? tau : 0f;
            painTimer = Mathf.Max(0f, painTimer - dt);
            if (two && !shifting && !dying)
            {
                nextFlicker -= dt;
                if (nextFlicker <= 0f) { infectionFlicker = 1.2f; nextFlicker = UnityEngine.Random.Range(4f, 7f); }
                infectionFlicker = Mathf.Max(0f, infectionFlicker - dt);
            }

            // ---- where the guardian looks (the active protagonist), how open she is
            var director = GameplayDirector2D.Instance;
            float px = director != null && director.Active != null ? director.Active.transform.position.x : transform.position.x;
            lookX = Mathf.MoveTowards(lookX, Mathf.Clamp((px - transform.position.x) / 7f, -1f, 1f), dt * 1.5f);
            float targetOpen = state == MotherState2D.Dormant ? .3f : state == MotherState2D.Intro ? S(0f, Mathf.Max(.1f, boss.StateDuration), tau) : 1f;
            open = Mathf.MoveTowards(open, targetOpen, dt * 1.1f);
            vulnerable = Mathf.MoveTowards(vulnerable, state == MotherState2D.Vulnerable ? 1f : 0f, dt * 3f);

            // ---- the breath: slow and even in phase I, ragged in phase II; a short heartbeat drives the core
            float rate = two ? 1.85f : 1.2f;
            float breath = Mathf.Sin(t * rate) + (two ? .35f * Mathf.Sin(t * 3.7f + .6f * Mathf.Sin(t * .7f)) : 0f);
            float breathLate = Mathf.Sin((t - .35f) * rate) + (two ? .35f * Mathf.Sin((t - .35f) * 3.7f) : 0f);
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * (two ? 4.4f : 3.1f))), 6f);
            float calm = 1f;
            if (shifting) calm = 1f - S(0f, .25f, tau) + S(2.1f, 2.6f, tau);   // she freezes, then moves again
            if (dying) calm = 1f - S(.2f, 2.8f, dieT);
            breath *= calm; breathLate *= calm;

            // ---- attack poses (anticipation, strike, recovery)
            float side = boss.TelegraphSide;
            float rootSide = 0f;
            var targets = boss.AttackTargets;
            if (targets.Count > 0) rootSide = Mathf.Abs(targets[0] - transform.position.x) < .5f ? 0f : Mathf.Sign(targets[0] - transform.position.x);
            bool tele = state == MotherState2D.Telegraph, act = state == MotherState2D.Active;
            float teleK = tele ? S(0f, Mathf.Max(.2f, boss.StateDuration), tau) : 0f;
            float crownRise = (tele && (attack == MotherAttack2D.SporeRain || attack == MotherAttack2D.SporeVolley)) ? teleK
                : (act && (attack == MotherAttack2D.SporeRain || attack == MotherAttack2D.SporeVolley)) ? 1f - S(0f, .5f, tau) : 0f;
            float crownSquash = tele && attack == MotherAttack2D.ToxicCloud ? teleK : act && attack == MotherAttack2D.ToxicCloud ? -Bump(0f, .45f, tau) : 0f;
            float corePump = (tele && (attack == MotherAttack2D.SporeVolley || attack == MotherAttack2D.ToxicCloud)) ? teleK : 0f;
            float volleyKick = act && attack == MotherAttack2D.SporeVolley ? Mathf.Pow(Mathf.Abs(Mathf.Sin(tau * Mathf.PI / (two ? .24f : .32f))), 4f) : 0f;
            float rootCurl = tele && attack == MotherAttack2D.RootEruption ? teleK : 0f;
            float rootLash = act && attack == MotherAttack2D.RootEruption ? Bump(0f, .45f, tau) : 0f;
            float targetLean = tele && attack == MotherAttack2D.PetalSweep ? side * teleK * .6f
                : act && attack == MotherAttack2D.PetalSweep ? side * .35f : two ? lookX * .25f : lookX * .1f;
            if (dying) targetLean = 0f;
            lean = Mathf.MoveTowards(lean, targetLean, dt * 2.5f);

            // ---- transformation timeline (PhaseShift, 2.6 s): same body, cracks, writhing roots, withered pieces
            float shrink = 0f, tremble = 0f, writhe = 0f;
            if (shifting)
            {
                if (lastShiftTime < 0f) lastShiftTime = t;
                shrink = S(.15f, 1.2f, tau) * (1f - .6f * S(2.0f, 2.6f, tau));
                tremble = S(.2f, .6f, tau) * (1f - S(2.1f, 2.5f, tau));
                writhe = S(.7f, 1.1f, tau) * (1f - S(2.0f, 2.5f, tau));
                foreach (var p in petals)
                {
                    // the withering travels from the outside in: lateral petals, then the upper ones, then the lower
                    float start = p.Group == 1 ? 1.15f : p.Group == 0 ? 1.4f : 1.65f;
                    SetBlend(p, Mathf.Max(p.Blend, S(start, start + .45f, tau)));
                    if (p.Tear != null) p.Tear.color = new Color(1f, 1f, 1f, .85f * S(.55f, .95f, tau));
                }
                for (int c = 0; c < chains.Count; c++)
                    for (int i = 0; i < chains[c].Segs.Count; i++)
                        if (chains[c].Segs[i].Variant != null) SetBlend(chains[c].Segs[i], Mathf.Max(chains[c].Segs[i].Blend, S(.95f + .12f * i, 1.4f + .12f * i, tau)));
                if (baseP != null) SetBlend(baseP, Mathf.Max(baseP.Blend, S(1.05f, 1.6f, tau)));
                if (core != null) SetBlend(core, Mathf.Max(core.Blend, S(.9f, 1.8f, tau)));
                ShiftEvents(tau);
            }
            else if (two)
            {
                // phase II reached without the scene (tests, a load): the variants are simply on
                foreach (var p in variants) if (p.Blend < 1f) SetBlend(p, Mathf.MoveTowards(p.Blend, 1f, dt * 2f));
                foreach (var p in petals) if (p.Tear != null && p.Tear.color.a < .6f) p.Tear.color = new Color(1f, 1f, 1f, .6f);
            }
            float blendSum = 0f;
            foreach (var p in variants) blendSum += p.Blend;
            PhaseBlend = variants.Count > 0 ? blendSum / variants.Count : 0f;

            // ---- body: breath, posture, exposure, transformation, collapse
            float collapse = dying ? S(1.8f, 3.2f, dieT) : 0f;
            float aggressive = two && !dying ? 1f : 0f;
            float flinch = painTimer > 0f ? Mathf.Sin(painTimer / .5f * Mathf.PI) : 0f;
            if (Upper != null)
            {
                float y = def.upperY + .06f * breath - .3f * vulnerable - .28f * shrink - .12f * aggressive - 1.5f * collapse
                          + .12f * crownRise - .1f * rootCurl - .06f * flinch;
                Upper.localPosition = new Vector3(lean * .32f + .05f * flinch * -painSide, y, 0f);
                Upper.localRotation = Quaternion.Euler(0f, 0f, -lean * 7f + 6f * collapse + 2.2f * flinch * painSide
                                                               + tremble * 1.2f * Mathf.Sin(t * 47f));
                float sx = 1f + .012f * breath - .06f * shrink + .02f * crownRise;
                float sy = 1f + .022f * breath - .07f * shrink - .06f * collapse + .03f * crownRise - .03f * flinch;
                Upper.localScale = new Vector3(sx, sy, 1f);
            }
            if (posterior != null)
            {
                float s = 1f + .03f * breathLate;
                posterior.T.localScale = new Vector3(s + .01f, s, 1f);
            }
            if (torso != null)
                torso.T.localScale = new Vector3(1f + .018f * breath + .04f * corePump, 1f - .008f * breath, 1f);

            // ---- petals: each its own rhythm and amplitude; anticipation, sweep, tremble, wither, fall
            for (int i = 0; i < petals.Count; i++)
            {
                var p = petals[i];
                float o = p.Outward;
                float idle = p.Amp * Mathf.Sin(t * rate * p.Rate + p.Phase) + 1.4f * breathLate;
                if (two) idle *= 1.25f;
                if (two && !dying) idle += 2.6f * (Mathf.PerlinNoise(t * 2.7f, i * 3.1f) - .5f) * 2f;   // jerkier in phase II
                float angle = p.Rot + o * (idle * calm - 18f * (1f - open) + 8f * vulnerable + 10f * crownRise * (p.Group == 0 ? 1f : .4f)
                                           - 6f * aggressive - 5f * shrink);
                // petal sweep: the side's petals rise, then lash down and out one after another, then come back
                bool sweepSide = Mathf.Abs(side) > .1f && Mathf.Sign(-o) == Mathf.Sign(side);
                if (attack == MotherAttack2D.PetalSweep)
                {
                    float delay = p.Group == 1 ? 0f : p.Group == 2 ? .06f : .12f;
                    if (tele && sweepSide) angle -= o * 22f * S(delay, delay + .45f, tau);
                    if (act)
                    {
                        float swing = sweepSide ? Bump(delay, delay + .42f, tau) : two ? Bump(.6f + delay, 1.02f + delay, tau) : 0f;
                        float raise = sweepSide ? 1f - S(delay, delay + .12f, tau) : 0f;
                        angle += o * (58f * swing - 22f * raise);
                    }
                }
                if (painTimer > 0f && Mathf.Sign(-o) == Mathf.Sign(painSide)) angle += o * 7f * flinch;
                angle += tremble * 3.5f * Mathf.Sin(t * 38f + i * 2.1f);
                if (dying)
                {
                    // they lose their strength one by one and hang toward the ground
                    float k = S(.3f + .18f * i, 1.5f + .18f * i, dieT);
                    angle += o * 48f * k;
                }
                p.T.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // ---- roots and tentacles: a wave from base to tip (tips lag), curl before the eruption, lash, writhe, rest
            for (int c = 0; c < chains.Count; c++)
            {
                var ch = chains[c];
                bool onSide = rootSide == 0f || Mathf.Sign(ch.Dir) == Mathf.Sign(rootSide);
                float speed = (ch.IsRoot ? .9f : 1.5f) * (two ? 1.45f : 1f);
                for (int i = 0; i < ch.Segs.Count; i++)
                {
                    var seg = ch.Segs[i];
                    float amp = (ch.IsRoot ? 1.6f : 4.5f) * (1f + .55f * i) * (two ? 1.5f : 1f);
                    float wave = amp * Mathf.Sin(t * speed - i * .85f + ch.Phase) * calm;
                    float a = seg.Rot + wave;
                    float k = onSide ? 1f : .35f;
                    a += k * (10f + 6f * i) * S(i * .12f, .5f + i * .12f, rootCurl * 1.2f);     // contract (bend up), base first
                    a -= k * (14f + 5f * i) * Bump(i * .05f, .45f, rootLash > 0f ? Mathf.Clamp01(tau) : -1f);   // lash out and down
                    a += writhe * (9f + 5f * i) * Mathf.Sin(t * 9f + i * 1.3f + c);
                    if (dying) a -= (ch.IsRoot ? 6f + 6f * i : 18f + 10f * i) * S(.8f + .1f * i, 2.4f, dieT);   // curl in, settle
                    seg.T.localRotation = Quaternion.Euler(0f, 0f, a);
                }
            }
            if (Roots != null)
            {
                bool rumble = rootCurl > 0f;
                Roots.localPosition = new Vector3(rumble ? Mathf.Sin(t * 55f) * .035f * rootCurl : 0f, 0f, 0f);
            }
            if (baseP != null)
                baseP.T.localScale = new Vector3(1f + .02f * rootCurl, 1f + .012f * breath - .04f * rootCurl + .03f * rootLash - .05f * collapse, 1f);

            // ---- crown: rises and swells before spores, squeezes and expels the cloud, recoils with each shot
            if (crown != null)
            {
                float rot = crown.Rot + 2.5f * Mathf.Sin(t * .8f) * calm - lean * 4f + 22f * collapse + tremble * 2f * Mathf.Sin(t * 31f);
                crown.T.localRotation = Quaternion.Euler(0f, 0f, rot);
                crown.T.localPosition = crown.Pos + new Vector3(0f, .3f * crownRise - .12f * Mathf.Max(0f, crownSquash) - .25f * collapse, 0f);
                float cs = 1f + .03f * breathLate + .12f * crownRise + .08f * volleyKick;
                crown.T.localScale = new Vector3(cs * (1f + .12f * Mathf.Max(0f, crownSquash)), cs * (1f - .18f * crownSquash) * (1f - .25f * collapse), 1f);
            }

            // ---- core: a bioluminescent pulse with the breath; unstable in phase II; dims to nothing at the end
            float dim = dying ? S(1.0f, 3.0f, dieT) : 0f;
            float flicker = two && !dying ? (.75f + .25f * Mathf.PerlinNoise(t * 9f, 1.7f)) : 1f;
            if (core != null)
            {
                float s = 1f + .04f * beat + .025f * breath + .1f * corePump;
                core.T.localScale = new Vector3(s, s, 1f);
                var dimmed = Color.Lerp(Color.white, new Color(.42f, .45f, .5f, 1f), dim);
                core.R.color = new Color(dimmed.r, dimmed.g, dimmed.b, core.R.color.a);
                if (core.Variant != null) core.Variant.color = new Color(dimmed.r, dimmed.g, dimmed.b, core.Variant.color.a);
            }
            float green = core != null ? core.Blend : 0f;
            var glowColor = Color.Lerp(new Color(.45f, 1f, .95f), new Color(.62f, 1f, .4f), green);
            float glowA = (.35f + .35f * beat + .15f * (breath * .5f + .5f) + .4f * corePump) * flicker * (1f - dim);
            if (coreGlow != null)
            {
                coreGlow.color = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Clamp01(glowA));
                float gs = 1f + .06f * beat + .12f * corePump;
                coreGlow.transform.localScale = new Vector3(gs, gs, 1f);
            }
            if (coreLight != null) { coreLight.color = glowColor; coreLight.intensity = (.45f + .5f * beat + .5f * corePump) * flicker * (1f - dim); }

            // ---- face: discreet look toward the protagonist, breath, expressions
            if (face != null)
            {
                face.localPosition = facePos + new Vector3(lookX * .07f, .03f * breathLate - .05f * flinch, 0f);
                face.localRotation = Quaternion.Euler(0f, 0f, -lookX * 2.2f + 2f * flinch * painSide + 8f * collapse);
            }
            SetFace(DesiredFace(state, dying ? dieT : tau, two));
            UpdateFace(dt);

            // ---- the end: debris, the infection withdraws (green veins fade, no healing), particles of the spores
            if (dying) DeathEvents(dieT, two);
        }

        private void ShiftEvents(float tau)
        {
            Vector2 at = transform.position;
            if (!shiftCracks && tau >= .55f)
            {
                shiftCracks = true;
                Sfx2D.PlayAt("membrane", at + Vector2.up * 4.5f, .9f, .7f);
            }
            if (!shiftRoots && tau >= .8f)
            {
                shiftRoots = true;
                Sfx2D.PlayAt("boss.roots", at + Vector2.up * .6f, 1f, .85f);
                for (int i = 0; i < 6; i++)
                    BossVfx2D.Sparks(at + new Vector2(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(.2f, 2f)), new Color(.7f, 1f, .4f, .85f), 3);
            }
            if (!shiftGasp && tau >= 1.15f)
            {
                shiftGasp = true;
                if (!Sfx2D.PlayAt("boss.mother.gasp", at + Vector2.up * 5f, 1f, .8f)) Sfx2D.PlayAt("boss.breath", at + Vector2.up * 5f, 1f, 1.1f);
                ThrowDebris(4, new Color(.85f, .75f, .8f, 1f));
            }
            if (!shiftRoar && tau >= 2.25f)
            {
                shiftRoar = true;
                BossAudio2D.Play(BossCue2D.Growl);
                BossVfx2D.Sparks(at + Vector2.up * 4.2f, new Color(.7f, 1f, .45f, .9f), 10);
            }
        }

        private void DeathEvents(float dieT, bool two)
        {
            if (!debrisDone && dieT >= .5f)
            {
                debrisDone = true;
                ThrowDebris(6, two ? new Color(.8f, .7f, .78f, 1f) : Color.white);
            }
            if (dieT >= 2.4f && dieT < 3.3f && UnityEngine.Random.value < Time.deltaTime * 9f)
                BossVfx2D.Sparks((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(1.5f, 6f)),
                    UnityEngine.Random.value < .5f ? new Color(1f, .65f, .9f, .8f) : new Color(.5f, 1f, .95f, .8f), 2);
            // the infection withdraws: the green of the withered tissue drains away from the tips toward the roots
            float drain = S(2.2f, 3.3f, dieT);
            if (two && drain > 0f)
            {
                var drained = Color.Lerp(Color.white, new Color(.82f, .74f, .86f, 1f), drain);
                foreach (var p in variants)
                    if (p.Variant != null) { var c = p.Variant.color; p.Variant.color = new Color(drained.r, drained.g, drained.b, c.a); }
            }
        }

        private void ThrowDebris(int count, Color tint)
        {
            for (int i = 0; i < count && petals.Count > 0; i++)
            {
                var p = petals[UnityEngine.Random.Range(0, petals.Count)];
                Vector2 from = p.T.TransformPoint(new Vector3(0f, 1.6f, 0f));
                var go = new GameObject("Mother petal debris");
                go.transform.position = from;
                go.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                var r = go.AddComponent<SpriteRenderer>();
                var tex = Resources.Load<Texture2D>("Npcs/" + ArtPath + "fx_restos_petalo");
                r.sprite = tex != null ? NpcArt2D.Get(ArtPath + "fx_restos_petalo", new Vector2(.5f, .5f), tex.height / .55f) : WorldArt2D.Get("glow_soft");
                r.color = tint;
                r.sortingOrder = 61;
                go.AddComponent<SentinelShard2D>().Launch(new Vector2(-p.Outward * UnityEngine.Random.Range(1.5f, 3.5f), UnityEngine.Random.Range(1f, 3f)),
                    UnityEngine.Random.Range(-200f, 200f));
            }
        }
    }

    /// <summary>A short-lived sprite flash (nodule impact): grows a little and fades; no collider, no gameplay.</summary>
    public sealed class MotherFlash2D : MonoBehaviour
    {
        private SpriteRenderer r;
        private float age, life, size;
        private Color tint;

        public static void Play(string file, Vector2 at, float worldHeight, float seconds, Color color)
        {
            var go = new GameObject("Mother flash " + file);
            go.transform.position = at;
            var f = go.AddComponent<MotherFlash2D>();
            var tex = Resources.Load<Texture2D>("Npcs/" + MotherRig2D.ArtPath + file);
            f.r = go.AddComponent<SpriteRenderer>();
            f.r.sprite = tex != null ? NpcArt2D.Get(MotherRig2D.ArtPath + file, new Vector2(.5f, .5f), tex.height / worldHeight) : WorldArt2D.Get("glow_soft");
            f.r.sortingOrder = 63;
            f.life = Mathf.Max(.05f, seconds);
            f.tint = color;
            f.size = 1f;
            f.Tick();
        }

        private void Tick()
        {
            float u = Mathf.Clamp01(age / life);
            transform.localScale = Vector3.one * size * Mathf.Lerp(.7f, 1.15f, Mathf.Sqrt(u));
            r.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - u * u));
        }

        private void Update()
        {
            age += Time.deltaTime;
            Tick();
            if (age >= life) Destroy(gameObject);
        }
    }
}
