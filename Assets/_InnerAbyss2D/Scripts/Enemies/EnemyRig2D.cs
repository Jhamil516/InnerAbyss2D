using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class EnemyRigPart2D
    {
        public string id, parent, kind;
        public float x, y, pivotX, pivotY, h;
        public int order;
        /// <summary>The lowest point of the piece, in figure units (a foot's contact; Act II package).</summary>
        public float tipX, tipY;
    }

    [Serializable]
    public sealed class EnemyRigDef2D
    {
        public string id;
        public float worldHeight, figurePx, width;
        /// <summary>The body's own joint (x, figure units): the rig is centred on it so the collider sits under the body.</summary>
        public float centerX;
        public EnemyRigPart2D[] parts;
    }

    [Serializable]
    public sealed class EnemyRigLibrary2D
    {
        public EnemyRigDef2D[] rigs;
    }

    /// <summary>
    /// The articulated body of a common enemy of the Act I and the Act II (2026-12-06), built from Codex's separated pieces
    /// (09_docs/Enemies_Act1_Redesign → Resources/Enemies/act1_rig, prepare_act1_enemy_rigs.py). One component for the
    /// five species: the bones come from enemy_rigs.json and a family of procedural poses animates them. It is purely
    /// visual and reads everything from <see cref="WaveEnemy2D"/> (state, telegraph, velocity, variant, shield): it never
    /// moves the body, never decides an attack. <see cref="EnemyAnimator2D"/> builds it instead of the warped illustration
    /// when the profile names a rig, and drives it each frame. Two layers per bone: a posture that eases toward its target
    /// (states) and an oscillation on top (breath, gait, flutter). At death the body leaves the enemy and wilts on its own.
    /// </summary>
    public sealed class EnemyRig2D : MonoBehaviour
    {
        public const string ArtPath = "Enemies/act1_rig/";
        /// <summary>One library per act's package: enemy_rigs.json plus one folder of pieces per rig.</summary>
        public static readonly string[] Libraries = { ArtPath, "Enemies/act2_rig/" };

        private static Dictionary<string, EnemyRigDef2D> index;
        private static Dictionary<string, string> pathOf;
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            index = null;
            pathOf = null;
            sprites.Clear();
        }

        private static void LoadIndex()
        {
            if (index != null) return;
            index = new Dictionary<string, EnemyRigDef2D>();
            pathOf = new Dictionary<string, string>();
            foreach (var lib in Libraries)
            {
                var asset = Resources.Load<TextAsset>(lib + "enemy_rigs");
                var l = asset != null ? JsonUtility.FromJson<EnemyRigLibrary2D>(asset.text) : null;
                if (l?.rigs == null) continue;
                foreach (var r in l.rigs)
                {
                    if (r == null || string.IsNullOrEmpty(r.id) || index.ContainsKey(r.id)) continue;
                    index[r.id] = r;
                    pathOf[r.id] = lib;
                }
            }
        }

        public static EnemyRigDef2D Def(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            LoadIndex();
            return index.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>The Resources folder of a rig's library ("Enemies/act1_rig/", "Enemies/act2_rig/").</summary>
        public static string PathOf(string id)
        {
            LoadIndex();
            return id != null && pathOf.TryGetValue(id, out var p) ? p : ArtPath;
        }

        public static bool Available(string id)
        {
            var def = Def(id);
            return def?.parts != null && def.parts.Length > 0 && Resources.Load<Texture2D>(PathOf(id) + id + "/" + def.parts[0].id) != null;
        }

        private sealed class Bone
        {
            public Transform t;
            public SpriteRenderer r;
            public Vector3 rest;
            public float tgt, post, osc, angle, alpha = 1f, alphaTarget = 1f;
            public Vector2 tgtOff, postOff, oscOff, scale = Vector2.one, scalePost = Vector2.one, scaleTgt = Vector2.one;
            public string kind;
        }

        private static readonly Bone Sink = new Bone();
        private readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        private readonly List<Bone> chain = new List<Bone>();
        private EnemyRigDef2D def;
        private string art = ArtPath;
        private float height;
        private WaveEnemy2D enemy;
        private Rigidbody2D body;

        public string RigId => def != null ? def.id : string.Empty;
        public int PieceCount => chain.Count;
        public int NormalMappedPieces { get; private set; }
        public string State { get; private set; } = string.Empty;
        public float StateTime { get; private set; }
        public bool Dying { get; private set; }
        /// <summary>Openness of the Entidad de Esporas' crown (0 closed .. 1 fully open), charge of its bulb (0..1).</summary>
        public float Openness { get; private set; }
        public float Charge { get; private set; }
        /// <summary>Times the seed left the bulb toward the muzzle (Entidad de Esporas).</summary>
        public int SeedsShown { get; private set; }

        private float phase, gait, flash, tellPulse, deathT, deathSeconds = 1.6f, fadeMul = 1f;
        private Color tint = Color.white, baseColor = Color.white;
        private Vector2 vel;
        private readonly float[] tentAngle = new float[2], tentSpeed = new float[2];
        private Vector3 seedFrom, seedTo;
        private bool seedFlying;
        private float seedT;
        private Vector2 acc, prevVel;
        private readonly float[] sprA = new float[6], sprV = new float[6];

        // ------------------------------------------------------------------ construction

        public static EnemyRig2D Create(Transform visual, string rigId, float worldHeight, Material material, int sortingLayerId, int order,
                                        WaveEnemy2D owner, float baseY, string variant)
        {
            if (!Available(rigId)) return null;
            var go = new GameObject("Rig (" + rigId + ")");
            go.transform.SetParent(visual, false);
            // Codex's art faces right; gameplay mirrors the Visual for left-facing art (WaveEnemy2D.Face): mirror once here.
            // Centred on the body's joint (mirrored: a part at +x shows at -x)
            go.transform.localPosition = new Vector3(Def(rigId).centerX * worldHeight, baseY, 0f);
            go.transform.localScale = new Vector3(-1f, 1f, 1f);
            var group = go.AddComponent<SortingGroup>();
            group.sortingLayerID = sortingLayerId;
            group.sortingOrder = order;
            var rig = go.AddComponent<EnemyRig2D>();
            rig.def = Def(rigId);
            rig.art = PathOf(rigId);
            rig.height = worldHeight;
            rig.enemy = owner;
            rig.body = owner != null ? owner.GetComponent<Rigidbody2D>() : null;
            rig.phase = UnityEngine.Random.Range(0f, 20f);
            rig.Build(material, variant);
            return rig;
        }

        private Sprite SpriteOf(EnemyRigPart2D p)
        {
            float worldH = p.h * height;
            string key = def.id + "/" + p.id + "@" + Mathf.RoundToInt(worldH * 1000f);
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>(art + def.id + "/" + p.id);
            if (tex == null) return null;
            var normal = Resources.Load<Texture2D>(art + def.id + "/" + p.id + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(p.pivotX, p.pivotY), tex.height / Mathf.Max(.01f, worldH), 0,
                SpriteMeshType.FullRect, Vector4.zero, false, secondary);
            s.name = def.id + " " + p.id;
            sprites[key] = s;
            return s;
        }

        private void Build(Material material, string variant)
        {
            var defs = new Dictionary<string, EnemyRigPart2D>();
            foreach (var p in def.parts) defs[p.id] = p;
            foreach (var p in def.parts) MakeBone(p, defs, material);
            BuildLegs(defs);
            // variant layers on the same body (no second creature, no new hitbox)
            foreach (var b in chain)
            {
                bool on = b.kind == "base" || b.kind == variant;
                b.alpha = b.alphaTarget = on ? 1f : 0f;
            }
            if (variant == "agile") B("Aletas_Dorsales").alpha = B("Aletas_Dorsales").alphaTarget = 0f;
            // the regional variants read apart at a glance, same silhouette: the armored denser and darker, the agile
            // lighter and a little smaller (visual only: the hitbox and the stats are WaveEnemy2D's)
            if (variant == "armored") { baseColor = new Color(.8f, .64f, .68f); transform.localScale = new Vector3(-1.05f, 1.05f, 1f); }
            if (variant == "agile") { baseColor = new Color(1f, .93f, .96f); transform.localScale = new Vector3(-.94f, .94f, 1f); }
            ApplyColors(true);
        }

        private Bone MakeBone(EnemyRigPart2D p, Dictionary<string, EnemyRigPart2D> defs, Material material)
        {
            if (bones.TryGetValue(p.id, out var existing)) return existing;
            Transform parentT = transform;
            Vector2 parentAt = Vector2.zero;
            if (!string.IsNullOrEmpty(p.parent) && defs.TryGetValue(p.parent, out var pd))
            {
                parentT = MakeBone(pd, defs, material).t;
                parentAt = new Vector2(pd.x, pd.y);
            }
            var go = new GameObject(p.id);
            go.transform.SetParent(parentT, false);
            var b = new Bone { t = go.transform, rest = new Vector3((p.x - parentAt.x) * height, (p.y - parentAt.y) * height, 0f), kind = p.kind };
            b.t.localPosition = b.rest;
            b.r = go.AddComponent<SpriteRenderer>();
            b.r.sprite = SpriteOf(p);
            if (material != null) b.r.sharedMaterial = material;
            b.r.sortingOrder = p.order;
            if (Resources.Load<Texture2D>(art + def.id + "/" + p.id + "_n") != null) NormalMappedPieces++;
            bones[p.id] = b;
            chain.Add(b);
            return b;
        }

        public Transform BoneTransform(string id) => bones.TryGetValue(id, out var b) ? b.t : null;
        public float BoneAngle(string id) => bones.TryGetValue(id, out var b) ? b.angle : 0f;
        public float BonePosture(string id) => bones.TryGetValue(id, out var b) ? b.post : 0f;
        public bool IsShown(string id) => bones.TryGetValue(id, out var b) && b.t.gameObject.activeInHierarchy && b.alpha > .5f;
        public IEnumerable<SpriteRenderer> Renderers { get { foreach (var b in chain) yield return b.r; } }

        // ------------------------------------------------------------------ driving

        private Bone B(string id) => bones.TryGetValue(id, out var b) ? b : Sink;

        private void P(string id, float rot, float ox = 0f, float oy = 0f)
        {
            var b = B(id);
            b.tgt += rot;
            b.tgtOff += new Vector2(ox, oy);
        }

        private void O(string id, float rot, float ox = 0f, float oy = 0f)
        {
            var b = B(id);
            b.osc += rot;
            b.oscOff += new Vector2(ox, oy);
        }

        private void S(string id, float sx, float sy)
        {
            var b = B(id);
            b.scaleTgt = new Vector2(b.scaleTgt.x * sx, b.scaleTgt.y * sy);
        }

        private void Show(string id, bool on) => B(id).alphaTarget = on ? 1f : 0f;

        /// <summary>A hit lands: a short white flash.</summary>
        public void Flash() => flash = 1f;

        /// <summary>The hit flash is showing (a damage reaction every species has, heavy ones included).</summary>
        public bool Flashing => flash > .05f;

        /// <summary>
        /// One frame of the creature. <paramref name="state"/> is the AI state of WaveEnemy2D (idle, patrol, detect, chase,
        /// windup, attack, recover, hurt, stunned, block, turn, exposed, return, dead), <paramref name="telegraph"/> its tell.
        /// </summary>
        public void Tick(float dt, string state, bool telegraph)
        {
            if (Dying || dt <= 0f) return;
            if (state != State)
            {
                State = state;
                StateTime = 0f;
            }
            StateTime += dt;
            if (state == "dead")
            {
                Die();
                return;
            }
            Vector2 world = body != null ? body.linearVelocity : Vector2.zero;
            // velocity in the rig's own (right-facing) space: forward = +x whatever way it looks
            Vector3 local = transform.InverseTransformDirection(world);
            vel = Vector2.Lerp(vel, new Vector2(local.x, local.y), 1f - Mathf.Exp(-dt * 10f));
            acc = Vector2.Lerp(acc, (vel - prevVel) / dt, 1f - Mathf.Exp(-dt * 8f));
            prevVel = vel;
            tellPulse = telegraph ? .5f + .5f * Mathf.Sin(Time.time * 26f) : 0f;
            Pose(dt, state, telegraph);
            Apply(dt);
            PlantFeet(dt, state);
            flash = Mathf.MoveTowards(flash, 0f, dt * 6f);
            tint = Color.white;
            if (telegraph) tint = Color.Lerp(Color.white, new Color(1f, .55f, .6f), .25f + .25f * tellPulse);   // the pose carries most of the tell
            if (flash > 0f) tint = Color.Lerp(tint, new Color(1.4f, 1.35f, 1.35f), flash);
            ApplyColors(false);
        }

        private void Pose(float dt, string state, bool telegraph)
        {
            float t = Time.time + phase;
            float speed = Mathf.Abs(vel.x);
            // the gait advances with the ground actually covered: feet do not skate
            gait += speed * dt / Mathf.Max(.2f, .45f * height) * Mathf.PI;
            switch (def.id)
            {
                case "fragment": PoseFragment(t, state, speed); break;
                case "macrophage": PoseMacrophage(t, state, speed); break;
                case "immune": PoseImmune(t, state, speed); break;
                case "spore": PoseSpore(t, dt, state, telegraph); break;
                case "parasite": PoseParasite(t, dt, state); break;
                case "a2_sporeling": PoseSporeling(t, dt, state); break;
                case "a2_volatile": PoseVolatile(t, dt, state); break;
                case "a2_guardian": PoseGuardian(t, state, speed); break;
                case "a2_tracker": PoseTracker(t, state); break;
                case "a2_burst": PoseBurst(t, dt, state); break;
                case "a2_mushroom": PoseMushroom(t, dt, state); break;
            }
            if (legRoot != null && legRoot.t != null) legRoot.tgtOff += new Vector2(0f, -bodySink / height);
        }

        private void Apply(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 12f);
            float ka = 1f - Mathf.Exp(-dt * 10f);
            foreach (var b in chain)
            {
                b.post = Mathf.Lerp(b.post, b.tgt, k);
                b.postOff = Vector2.Lerp(b.postOff, b.tgtOff, k);
                b.scalePost = Vector2.Lerp(b.scalePost, b.scaleTgt, k);
                b.angle = b.post + b.osc;
                b.t.localPosition = b.rest + (Vector3)((b.postOff + b.oscOff) * height);
                b.t.localRotation = Quaternion.Euler(0f, 0f, b.angle);
                b.t.localScale = new Vector3(b.scalePost.x * b.scale.x, b.scalePost.y * b.scale.y, 1f);
                b.alpha = Mathf.Lerp(b.alpha, b.alphaTarget, ka);
                b.tgt = b.osc = 0f;
                b.tgtOff = b.oscOff = Vector2.zero;
                b.scaleTgt = b.scale = Vector2.one;
            }
            Sink.tgt = Sink.osc = 0f;
            Sink.tgtOff = Sink.oscOff = Vector2.zero;
            Sink.scaleTgt = Sink.scale = Vector2.one;
        }

        private void ApplyColors(bool force)
        {
            foreach (var b in chain)
            {
                var c = new Color(tint.r * baseColor.r, tint.g * baseColor.g, tint.b * baseColor.b, b.alpha * fadeMul);
                if (force || b.r.color != c) b.r.color = c;
                bool visible = c.a > .01f;
                if (b.r.enabled != visible) b.r.enabled = visible;
            }
        }

        private float Walk(float speed, float stride) => Mathf.Clamp01(speed / Mathf.Max(.1f, stride));

        // ---------------------------------------------------------------- Fragmento Adaptativo: small, quick, aggressive
        private void PoseFragment(float t, string state, float speed)
        {
            float s = Walk(speed, 2.2f), g = gait, br = Mathf.Sin(t * 2.6f);
            // breath, dorsal fins and tail lagging, jaw working
            O("Torso_Caparazon", 0f, 0f, .006f * br);
            O("Aletas_Dorsales", 3f * Mathf.Sin(t * 2.2f - 1f));
            O("Aletas_Agile", 3.5f * Mathf.Sin(t * 2.6f - 1f));
            O("Armadura_Variante", 1.2f * Mathf.Sin(t * 2.2f - 1.2f));
            O("Cola", 5f * Mathf.Sin(t * 2.4f + .5f) + 10f * s * Mathf.Sin(g * 2f));
            O("Cabeza", 2f * Mathf.Sin(t * 1.3f));
            O("Mandibula", -3f * (.5f + .5f * Mathf.Sin(t * 1.9f)));
            // gait: diagonal pairs, the lower leg folds as it swings forward
            O("Pata_Delantera_Superior", 22f * s * Mathf.Sin(g));
            O("Pata_Delantera_Inferior", -16f * s * Mathf.Max(0f, Mathf.Cos(g)));
            O("Pata_Trasera_Superior", -22f * s * Mathf.Sin(g));
            O("Pata_Trasera_Inferior", 16f * s * Mathf.Max(0f, -Mathf.Cos(g)));
            O("Torso_Caparazon", 2f * s * Mathf.Sin(g * 2f), 0f, .012f * s * Mathf.Abs(Mathf.Sin(g)));
            switch (state)
            {
                case "detect":
                case "chase":
                    P("Cabeza", -4f); P("Mandibula", -6f); P("Aletas_Dorsales", 5f); P("Aletas_Agile", 5f);
                    break;
                case "windup":
                    // crouch on the hind legs, head low, jaw open, spines up: the hop is coming
                    P("Cabeza", -9f, -.02f, -.03f); P("Cuello", -4f); P("Mandibula", -16f);
                    P("Pata_Trasera_Superior", 14f); P("Pata_Trasera_Inferior", -20f);
                    P("Pata_Delantera_Superior", -8f); P("Pata_Delantera_Inferior", 10f);
                    P("Torso_Caparazon", 3f, 0f, -.03f); P("Cola", 12f); P("Aletas_Dorsales", 9f); P("Aletas_Agile", 9f);
                    O("Torso_Caparazon", 1.2f * Mathf.Sin(t * 40f));
                    break;
                case "attack":
                    // the leap: neck out, jaw wide, forelegs reaching, hind legs thrown back, tail trailing
                    P("Cabeza", 6f, .03f, .01f); P("Cuello", 5f); P("Mandibula", -26f);
                    P("Pata_Delantera_Superior", 32f); P("Pata_Delantera_Inferior", -12f);
                    P("Pata_Trasera_Superior", -28f); P("Pata_Trasera_Inferior", 14f);
                    P("Torso_Caparazon", 6f); P("Cola", -10f); P("Aletas_Dorsales", -6f); P("Aletas_Agile", -6f);
                    break;
                case "recover":
                case "return":
                    // the landing is absorbed by the forelegs; the jaw shuts
                    P("Pata_Delantera_Superior", -10f); P("Pata_Delantera_Inferior", 16f); P("Cabeza", -6f, 0f, -.02f);
                    P("Mandibula", 2f); P("Torso_Caparazon", -3f); P("Cola", -6f);
                    break;
                case "hurt":
                case "stunned":
                    P("Cabeza", 14f, -.03f, .01f); P("Cuello", 6f); P("Torso_Caparazon", 4f, -.02f); P("Mandibula", -10f);
                    P("Cola", -14f); P("Aletas_Dorsales", -10f); P("Aletas_Agile", -10f);
                    O("Torso_Caparazon", 3f * Mathf.Sin(t * 30f));
                    break;
            }
        }

        // ---------------------------------------------------------------- Macrófago Rastreador: heavy hunter
        private void PoseMacrophage(float t, string state, float speed)
        {
            float s = Walk(speed, 2.6f), g = gait, br = Mathf.Sin(t * 1.25f);
            // deep, slow breath; jaws half open; the side appendage drags
            O("Torso_Muscular", 0f, 0f, .008f * br);
            O("Placa_Espalda", 1.5f * br, 0f, .006f * br);
            O("Craneo_Mandibula_Superior", 1.5f * Mathf.Sin(t * .9f), 0f, -.004f * br);
            P("Mandibula_Inferior", -7f);
            O("Mandibula_Inferior", -3f * (.5f + .5f * Mathf.Sin(t * 1.25f + .6f)));
            O("Apendice_Lateral", 6f * Mathf.Sin(t * 1.4f) + 8f * s * Mathf.Sin(g * 2f + 1f));
            float eye = 1f + .06f * Mathf.Sin(t * 3f);
            S("Ojo_Nucleo", eye, eye);
            // a low, prowling gait (heavier, slower swing than the Fragmento)
            O("Pata_Delantera_Superior", 16f * s * Mathf.Sin(g));
            O("Pata_Delantera_Inferior", -12f * s * Mathf.Max(0f, Mathf.Cos(g)));
            O("Pata_Trasera_Superior", -16f * s * Mathf.Sin(g));
            O("Pata_Trasera_Inferior", 12f * s * Mathf.Max(0f, -Mathf.Cos(g)));
            O("Torso_Muscular", 1.5f * s * Mathf.Sin(g * 2f), 0f, .016f * s * Mathf.Abs(Mathf.Sin(g)));
            bool alert = state == "windup" || state == "attack";
            Show("Membrana_Alerta", alert);
            switch (state)
            {
                case "detect":
                case "chase":
                    P("Cuello", -5f); P("Craneo_Mandibula_Superior", -4f, .01f, -.015f); P("Torso_Muscular", -2f);
                    break;
                case "windup":
                    // stops, sinks the shoulders, the alert membrane spreads, the maw opens wide
                    P("Torso_Muscular", -3f, -.02f, -.035f); P("Placa_Espalda", 6f);
                    P("Cuello", -8f); P("Craneo_Mandibula_Superior", -6f, -.01f, -.02f); P("Mandibula_Inferior", -14f);
                    P("Pata_Delantera_Superior", -14f); P("Pata_Delantera_Inferior", 18f);
                    P("Pata_Trasera_Superior", 10f); P("Pata_Trasera_Inferior", -14f);
                    S("Membrana_Alerta", 1.15f, 1.15f); S("Ojo_Nucleo", 1.25f, 1.25f);
                    O("Torso_Muscular", 1f * Mathf.Sin(t * 34f));
                    break;
                case "attack":
                    // the charge: low trunk, forelegs reaching, hind legs pushing, head driving forward with the maw open
                    P("Torso_Muscular", 3f, .02f, -.02f); P("Cuello", 6f); P("Craneo_Mandibula_Superior", 5f, .03f);
                    P("Mandibula_Inferior", -22f);
                    P("Pata_Delantera_Superior", 34f); P("Pata_Delantera_Inferior", -14f);
                    P("Pata_Trasera_Superior", -30f); P("Pata_Trasera_Inferior", 16f);
                    P("Apendice_Lateral", 16f); S("Membrana_Alerta", 1.05f, .85f);
                    break;
                case "recover":
                case "return":
                    // spent mass: the weight falls on the forelegs, head hangs, jaws close slowly
                    P("Torso_Muscular", -4f, 0f, -.03f); P("Cuello", -9f); P("Craneo_Mandibula_Superior", -6f, 0f, -.02f);
                    P("Mandibula_Inferior", 4f); P("Pata_Delantera_Superior", -12f); P("Pata_Delantera_Inferior", 16f);
                    O("Placa_Espalda", 2.5f * Mathf.Sin(t * 5f));
                    break;
                case "hurt":
                case "stunned":
                    P("Craneo_Mandibula_Superior", 14f, -.04f, .015f); P("Cuello", 6f); P("Torso_Muscular", 3f, -.03f);
                    P("Mandibula_Inferior", -12f); P("Apendice_Lateral", -14f);
                    O("Torso_Muscular", 2.5f * Mathf.Sin(t * 28f));
                    break;
            }
        }

        // ---------------------------------------------------------------- Centinela Inmunológico: the shield bearer
        private void PoseImmune(float t, string state, float speed)
        {
            float s = Walk(speed, 1.6f), g = gait, br = Mathf.Sin(t * 1.6f);
            O("Torso_Peto", 0f, 0f, .004f * br);
            O("Cabeza", 1.5f * Mathf.Sin(t * .8f), 0f, .003f * br);
            float core = 1f + .07f * Mathf.Sin(t * 2.4f);
            S("Nucleo", core, core);
            O("Escudo", 1.2f * Mathf.Sin(t * 1.1f));
            // heavy steps, the shield kept ready
            O("Pierna_Delantera_Superior", 14f * s * Mathf.Sin(g));
            O("Pierna_Delantera_Inferior", -10f * s * Mathf.Max(0f, Mathf.Sin(g + 1.2f)));
            O("Pierna_Trasera_Articulada", -12f * s * Mathf.Sin(g));
            O("Torso_Peto", 1.2f * s * Mathf.Sin(g), 0f, .012f * s * Mathf.Abs(Mathf.Sin(g)));
            O("Brazo_Trasero_Superior", -6f * s * Mathf.Sin(g));
            // the guard: shield arm raised before the body (its forearm level, the shield upright)
            float armU = 10f, armF = 8f, lean = 0f, shieldTilt = 0f, back = 0f;
            switch (state)
            {
                case "block":
                    armU = 20f; armF = 12f; lean = -3f;                           // braced behind the shield
                    O("Escudo", 2f * Mathf.Sin(t * 30f) * Mathf.Clamp01(1f - StateTime * 3f));
                    break;
                case "turn":
                    armU = 6f; armF = 4f; lean = 2f;                              // the slow turn
                    break;
                case "windup":
                    armU = -30f; armF = -6f; lean = 6f; back = -8f;               // the shield drawn back, shoulder loaded
                    P("Pierna_Delantera_Superior", 6f); P("Pierna_Trasera_Articulada", -6f);
                    O("Torso_Peto", .8f * Mathf.Sin(t * 30f));
                    break;
                case "attack":
                    armU = 38f; armF = 20f; lean = -8f;                           // the bash: shoulder and shield thrown forward
                    break;
                case "exposed":
                    // shield dropped and turned aside, chest open: the opening must read at a glance
                    armU = -26f; armF = -62f; lean = 7f; shieldTilt = 40f; back = 10f;
                    P("Cabeza", 6f);
                    break;
                case "recover":
                case "return":
                    armU = 2f; armF = -10f; lean = 2f;
                    break;
                case "hurt":
                case "stunned":
                    armU = -4f; armF = -18f; lean = 7f; shieldTilt = 14f;
                    P("Cabeza", 10f, -.02f);
                    O("Torso_Peto", 2f * Mathf.Sin(t * 28f));
                    break;
            }
            P("Brazo_Delantero_Superior", armU);
            P("Brazo_Delantero_Antebrazo", armF);
            P("Escudo", -(armU + armF) * .75f + shieldTilt);                       // the shield stays nearly upright in the hand
            P("Brazo_Trasero_Superior", back);
            P("Torso_Peto", lean);
            P("Cabeza", -lean * .5f);
        }

        // ---------------------------------------------------------------- Entidad de Esporas: rooted, alive, opening to shoot
        private void PoseSpore(float t, float dt, string state, bool telegraph)
        {
            // charge (0..1) and openness (0..1) follow the AI: the bulb fills as the next shot approaches, the crown opens
            // in the wind-up, is wide at the shot, closes in the recovery
            float pre = enemy != null && state == "detect" ? Mathf.Clamp01(1f - enemy.NextAttackIn / 1.2f) : 0f;
            float wind = state == "windup" ? Mathf.Clamp01(StateTime / .4f) : 0f;
            float chargeT, openT;
            switch (state)
            {
                // the shot itself lasts one physics step (WaveEnemy2D goes straight to its recovery): the crown is fully
                // open at the end of the wind-up, as the spore leaves
                case "windup": chargeT = 1f; openT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((wind - .15f) / .8f)); break;
                case "attack": chargeT = 1f; openT = 1f; break;
                case "recover": chargeT = Mathf.Clamp01(1f - StateTime / .45f); openT = Mathf.Clamp01(1f - StateTime / .45f) * .9f; break;
                case "hurt":
                case "stunned": chargeT = Charge * .5f; openT = 0f; break;
                default: chargeT = pre * .85f; openT = pre * .12f; break;
            }
            Charge = Mathf.MoveTowards(Charge, chargeT, dt * (chargeT > Charge ? 3f : 1.6f));
            Openness = Mathf.MoveTowards(Openness, openT, dt * (openT > Openness ? 8f : 2.2f));
            float o = Openness, c = Charge;
            float br = Mathf.Sin(t * 1.5f);
            float tense = Mathf.Max(c, o);
            // organic idle: the stem sways and contracts, crown halves and petals undulate out of step, roots breathe
            O("Tallo_Flexible", 2.2f * Mathf.Sin(t * .85f) * (1f - .6f * tense));
            S("Tallo_Flexible", 1f, 1f + .015f * br - .06f * c);                    // contracts as it charges
            O("Corona_Izquierda", 2.5f * Mathf.Sin(t * 1.1f) * (1f - tense * .7f));
            O("Corona_Derecha", -2.5f * Mathf.Sin(t * 1.1f + 1.3f) * (1f - tense * .7f));
            O("Petalo_Frontal", 3f * Mathf.Sin(t * 1.4f + .4f) * (1f - tense * .8f));
            O("Petalo_Posterior", -3f * Mathf.Sin(t * 1.2f + 2.1f) * (1f - tense * .8f));
            O("Raices_Principales", 1.2f * Mathf.Sin(t * .7f));
            O("Raices_Secundarias", -1.5f * Mathf.Sin(t * .9f + 1f));
            O("Base_Tronco", 0f, 0f, 0f);
            S("Base_Tronco", 1f + .01f * br, 1f - .008f * br);
            // the bulb: closed sac in rest, swollen glowing sac while charged (the same joint, cross-faded)
            B("Bulbo_Cargado").alphaTarget = c > .25f ? 1f : 0f;
            B("Nucleo_Luminoso").alphaTarget = c > .25f ? Mathf.Clamp01(.35f + c) : 0f;
            B("Bulbo_Cerrado").alphaTarget = c > .25f ? 0f : 1f;
            float pulse = 1f + .04f * Mathf.Sin(t * (2f + 8f * c));
            S("Bulbo_Cerrado", pulse, pulse);
            float swell = pulse * (1f + .08f * c + (state == "attack" ? .1f : 0f));
            S("Bulbo_Cargado", swell, swell);
            float glow = 1f + .25f * c * (.5f + .5f * Mathf.Sin(t * 14f));
            S("Nucleo_Luminoso", glow, glow);
            // the crown hinges open (its own joints), petals part; tendrils (roots, petals) tense
            float k = 1f / Mathf.Max(1f, def.figurePx);
            P("Corona_Izquierda", 18f * o, -48f * o * k, 29f * o * k);
            P("Corona_Derecha", -18f * o, 48f * o * k, 29f * o * k);
            P("Petalo_Frontal", -13f * o, 20f * o * k, 26f * o * k);
            P("Petalo_Posterior", 13f * o, -20f * o * k, 22f * o * k);
            P("Raices_Principales", -3f * tense); P("Raices_Secundarias", 3f * tense);
            P("Tallo_Flexible", -3f * c);                                               // leans toward its target
            if (state == "windup") O("Tallo_Flexible", .8f * Mathf.Sin(t * 36f) * wind);
            if (state == "attack") P("Tallo_Flexible", 5f);                            // the recoil of the shot
            if (state == "hurt" || state == "stunned")
            {
                P("Tallo_Flexible", 12f); P("Corona_Izquierda", 14f, 0f, -38f * k); P("Corona_Derecha", -14f, 0f, -38f * k);
            }
            // the seed: it leaves the bulb in the last instants of the wind-up and reaches the real muzzle at the shot
            var seed = B("Semilla_Proyectil");
            if (seed.t != null && enemy != null)
            {
                if (state == "windup" && wind > .62f && !seedFlying)
                {
                    seedFlying = true;
                    seedT = 0f;
                    SeedsShown++;
                    var bulb = B("Bulbo_Cargado").t;
                    seedFrom = transform.InverseTransformPoint(bulb != null ? bulb.position : transform.position);
                    seedFrom += new Vector3(.12f * height, 0f, 0f);
                }
                if (seedFlying)
                {
                    seedT += dt;
                    // WaveEnemy2D.Shoot spawns the spore at (facing · .45, 1.25) from the body: that is where the seed goes
                    Vector3 muzzle = enemy.transform.position + new Vector3(enemy.Facing * .45f, 1.25f, 0f);
                    seedTo = transform.InverseTransformPoint(muzzle);
                    float u = Mathf.Clamp01(seedT / .16f);
                    seed.rest = Vector3.Lerp(seedFrom, seedTo, u * u * (3f - 2f * u));
                    seed.alphaTarget = state == "windup" || (state == "attack" && StateTime < .05f) ? 1f : 0f;
                    if (state != "windup" && state != "attack") seedFlying = false;
                }
                else seed.alphaTarget = 0f;
            }
        }

        // ---------------------------------------------------------------- Parásito Flotante: hovering membranes, trailing tentacles
        private void PoseParasite(float t, float dt, string state)
        {
            float pulse = 1f + .035f * Mathf.Sin(t * 3.1f);
            S("Cuerpo_Central", pulse, 2f - pulse);
            bool dive = state == "attack";
            bool tense = state == "windup";
            float flap = dive ? 0f : tense ? .35f : 1f;
            // four fins beat out of step; the body rocks a little; the eye looks
            O("Aleta_Superior_Izquierda", 14f * flap * Mathf.Sin(t * 6.2f));
            O("Aleta_Superior_Derecha", -14f * flap * Mathf.Sin(t * 6.2f + .9f));
            O("Aleta_Inferior_Izquierda", -11f * flap * Mathf.Sin(t * 6.2f + 2.1f));
            O("Aleta_Inferior_Derecha", 11f * flap * Mathf.Sin(t * 6.2f + 3f));
            O("Cuerpo_Central", 3f * Mathf.Sin(t * 1.6f) * flap, 0f, .01f * Mathf.Sin(t * 2.2f));
            O("Cresta", 3f * Mathf.Sin(t * 2.4f + 1f));
            O("Membrana_Ventral", -4f * Mathf.Sin(t * 3.1f + .5f));
            O("Puntas_Cola", 7f * Mathf.Sin(t * 2.6f + 1.4f));
            float eye = 1f + .05f * Mathf.Sin(t * 4f) + (tense ? .18f + .08f * tellPulse : 0f);
            S("Ojo_Nucleo", eye, eye);
            // the body turns into its motion (the dive's diagonal): never more than a readable tilt
            float aim = Mathf.Atan2(vel.y, Mathf.Max(.5f, Mathf.Abs(vel.x))) * Mathf.Rad2Deg;
            if (dive) P("Cuerpo_Central", Mathf.Clamp(aim, -55f, 55f));
            if (tense)
            {
                // anticipation: fins drawn in, tentacles gathered, the core intensifies
                P("Aleta_Superior_Izquierda", -16f); P("Aleta_Superior_Derecha", 16f);
                P("Aleta_Inferior_Izquierda", 14f); P("Aleta_Inferior_Derecha", -14f);
                O("Cuerpo_Central", 1.5f * Mathf.Sin(t * 38f));
            }
            if (dive)
            {
                P("Aleta_Superior_Izquierda", -24f); P("Aleta_Inferior_Izquierda", 22f); P("Aleta_Inferior_Derecha", -20f);
                P("Puntas_Cola", -12f);
            }
            // the dive membrane replaces the front upper fin while it lasts (never both)
            Show("Membrana_Picado", dive);
            Show("Aleta_Superior_Derecha", !dive);
            if (state == "hurt" || state == "stunned")
            {
                P("Cuerpo_Central", 14f, -.02f, -.02f);
                O("Aleta_Superior_Izquierda", 10f * Mathf.Sin(t * 22f)); O("Aleta_Inferior_Derecha", -12f * Mathf.Sin(t * 19f));
            }
            // tentacles: damped springs that trail the motion (inertia), with their own slow sway
            for (int i = 0; i < 2; i++)
            {
                float sway = 7f * Mathf.Sin(t * (2.1f + .4f * i) + i * 2.3f);
                float trail = -vel.x * 6f + vel.y * (i == 0 ? 4f : -4f);
                float target = sway * (dive ? .3f : 1f) + Mathf.Clamp(trail, -40f, 40f) + (tense ? (i == 0 ? -14f : 14f) : 0f);
                tentSpeed[i] += (target - tentAngle[i]) * 70f * dt;
                tentSpeed[i] *= Mathf.Exp(-dt * 7f);
                tentAngle[i] += tentSpeed[i] * dt;
                O(i == 0 ? "Tentaculo_Izquierdo" : "Tentaculo_Derecho", tentAngle[i]);
            }
        }


        // ================================================================ Act II (Bosque Respirante, 2026-12-06)
        // Same brains as the Act I species (WaveEnemy2D kinds): the Esporita and the Medusa fly like the Parásito, the
        // Guardián blocks like the Centinela, the Rastreador lunges like the Macrófago, the Entidad shoots like the
        // Entidad de Esporas and the Hongo hops like the Fragmento. Only the bodies differ.

        /// <summary>A damped spring per channel: secondary motion that lags behind and overshoots (petals, caps, tails).</summary>
        private float Spring(int i, float target, float dt, float stiffness, float damping)
        {
            sprV[i] += (target - sprA[i]) * stiffness * dt;
            sprV[i] *= Mathf.Exp(-dt * damping);
            sprA[i] += sprV[i] * dt;
            return sprA[i];
        }

        // ---------------------------------------------------------------- Esporita Errante: a drifting seed with petal wings
        private void PoseSporeling(float t, float dt, string state)
        {
            bool dive = state == "attack", tense = state == "windup", hurt = state == "hurt" || state == "stunned";
            // the body floats on its own: a slow bob and roll (offsets only, the creature is never scaled whole)
            float bob = Mathf.Sin(t * 2.3f);
            O("Torso", 2.5f * Mathf.Sin(t * 1.15f + .6f), 0f, .018f * bob);
            // the petals trail the motion (springs on the velocity): rising pushes them down, advancing sweeps them back
            float up = Spring(0, Mathf.Clamp(vel.y * 7f + bob * 4f, -24f, 24f), dt, 38f, 5.5f);
            float fwd = Spring(1, Mathf.Clamp(vel.x * 6f, -22f, 22f), dt, 30f, 5f);
            float beat = dive ? .2f : tense ? .35f : 1f;
            O("Petalo_Superior_Der", 15f * beat * Mathf.Sin(t * 5.2f) - up + fwd);
            O("Petalo_Superior_Izq", -15f * beat * Mathf.Sin(t * 5.2f + .7f) + up + fwd);
            O("Petalo_Inferior_Der", -9f * beat * Mathf.Sin(t * 4.1f + 1.9f) - up * .6f - fwd);
            O("Petalo_Inferior_Izq", 9f * beat * Mathf.Sin(t * 4.1f + 2.8f) + up * .6f - fwd);
            // the little legs dangle, the tail and the antenna sway behind
            O("Extremidad_Der", 7f * Mathf.Sin(t * 2.7f) - fwd * .9f);
            O("Extremidad_Izq", 7f * Mathf.Sin(t * 2.7f + 1.4f) - fwd * .9f);
            O("Apendice_Izq", 9f * Mathf.Sin(t * 2.2f + 1f) + up * .5f);
            O("Apendice_Der", 6f * Mathf.Sin(t * 1.9f + .3f) + fwd * .7f);
            O("Cabeza", 2.5f * Mathf.Sin(t * 1.7f));
            // it blinks (the eyes only) and its organ breathes
            float blinkT = (t * .27f) % 1f;
            float blink = blinkT < .04f ? 1f - .85f * Mathf.Sin(blinkT / .04f * Mathf.PI) : 1f;
            S("Rostro_Ojos", 1f, blink);
            float organ = 1f + .06f * Mathf.Sin(t * 3.2f) + (tense ? .2f + .08f * tellPulse : 0f);
            S("Organo_Cian", organ, organ);
            if (tense)
            {
                // anticipation: the petals fold tight, the legs tuck, the head draws back, the eyes widen
                P("Petalo_Superior_Der", 22f); P("Petalo_Superior_Izq", -22f);
                P("Petalo_Inferior_Der", 16f); P("Petalo_Inferior_Izq", -16f);
                P("Extremidad_Der", 20f); P("Extremidad_Izq", 16f);
                P("Cabeza", 7f, -.02f); S("Rostro_Ojos", 1.08f, 1.08f);
                O("Torso", 1.4f * Mathf.Sin(t * 38f));
            }
            if (dive)
            {
                // the dive: the body leans into its path, petals swept back, legs trailing
                float aim = Mathf.Atan2(vel.y, Mathf.Max(.5f, Mathf.Abs(vel.x))) * Mathf.Rad2Deg;
                P("Torso", Mathf.Clamp(aim, -50f, 50f));
                P("Petalo_Superior_Der", 26f); P("Petalo_Superior_Izq", 12f);
                P("Petalo_Inferior_Der", -22f); P("Petalo_Inferior_Izq", -12f);
                P("Extremidad_Der", -22f); P("Extremidad_Izq", -18f); P("Cabeza", -6f, .02f);
            }
            if (hurt)
            {
                P("Torso", 14f, -.02f, .01f); P("Cabeza", 10f);
                O("Petalo_Superior_Der", 12f * Mathf.Sin(t * 24f)); O("Petalo_Inferior_Izq", -12f * Mathf.Sin(t * 21f));
            }
        }

        // ---------------------------------------------------------------- Medusa Volátil: a floral jellyfish that pulses
        private static float Pulse(float p) => p < .22f ? Mathf.SmoothStep(0f, 1f, p / .22f) : 1f - Mathf.SmoothStep(0f, 1f, (p - .22f) / .78f);

        private void PoseVolatile(float t, float dt, string state)
        {
            bool dive = state == "attack", tense = state == "windup", hurt = state == "hurt" || state == "stunned";
            // swimming pulse: a quick contraction (petals sweep back, the body is pushed) and a slow release; the rear
            // petals follow a little later
            float c = Pulse(Mathf.Repeat(t * .72f, 1f));
            float cl = Pulse(Mathf.Repeat((t - .09f) * .72f, 1f));
            if (tense) c = cl = 1f;                                                  // the tell: contracted and held
            if (dive) c = cl = .35f;
            float up = Spring(0, Mathf.Clamp(vel.y * 6f, -22f, 22f), dt, 30f, 5f);
            float fwd = Spring(1, Mathf.Clamp(vel.x * 5f, -20f, 20f), dt, 26f, 4.5f);
            O("Cuerpo_Semilla", 1.8f * Mathf.Sin(t * 1.3f), -.012f * c, .016f * c + .008f * Mathf.Sin(t * 1.9f));
            O("Petalo_Sup_Frontal", 26f * c + fwd * .6f - up * .5f);
            O("Petalo_Sup_Posterior", 20f * cl + fwd * .8f - up * .4f);
            O("Petalo_Inf_Frontal", -24f * c - fwd * .6f + up * .4f);
            O("Petalo_Inf_Posterior", -18f * cl - fwd * .8f + up * .3f);
            O("Cresta_Dorsal", 6f * cl - 3f * Mathf.Sin(t * 2.1f));
            O("Membrana_Ventral", -7f * cl + 3f * Mathf.Sin(t * 2.4f + 1f));
            // the short tentacles each on their own rhythm (never in step), trailing the motion
            float ta = Spring(2, Mathf.Clamp(-vel.x * 7f, -30f, 30f), dt, 22f, 3.5f);
            float tb = Spring(3, Mathf.Clamp(-vel.x * 7f, -30f, 30f), dt, 14f, 3f);
            O("Tentaculo_Corto_Izq", 10f * Mathf.Sin(t * 2.9f + .4f) + ta);
            O("Tentaculo_Corto_Der", 9f * Mathf.Sin(t * 3.7f + 2.2f) + tb);
            // the tail: a travelling wave, the tip one beat behind; it droops as the body rises
            float droop = Spring(4, Mathf.Clamp(vel.y * 5f, -18f, 18f), dt, 18f, 3.5f);
            float wave = dive ? .3f : 1f;
            O("Cola_Proximal", wave * 6f * Mathf.Sin(t * 1.7f) + droop * .6f + 4f * c);
            O("Cola_Punta", wave * 9f * Mathf.Sin(t * 1.7f - 1.2f) + droop * .5f + 5f * cl);
            float eye = 1f + .05f * Mathf.Sin(t * 4f) + (tense ? .2f + .08f * tellPulse : 0f);
            S("Nucleo_Ojo", eye, eye);
            if (tense)
            {
                P("Cola_Proximal", -14f); P("Cola_Punta", -20f);                    // the tail coils up, ready
                P("Cuerpo_Semilla", 4f, -.02f);
                O("Cuerpo_Semilla", 1.5f * Mathf.Sin(t * 38f));
            }
            if (dive)
            {
                float aim = Mathf.Atan2(vel.y, Mathf.Max(.5f, Mathf.Abs(vel.x))) * Mathf.Rad2Deg;
                P("Cuerpo_Semilla", Mathf.Clamp(aim, -50f, 50f));
                P("Petalo_Sup_Frontal", 30f); P("Petalo_Sup_Posterior", 26f);
                P("Petalo_Inf_Frontal", -28f); P("Petalo_Inf_Posterior", -24f);
            }
            if (hurt)
            {
                P("Cuerpo_Semilla", 12f, -.02f, .01f);
                O("Petalo_Sup_Frontal", 12f * Mathf.Sin(t * 23f)); O("Petalo_Inf_Posterior", -12f * Mathf.Sin(t * 20f));
                O("Cola_Punta", 14f * Mathf.Sin(t * 18f));
            }
        }

        // ---------------------------------------------------------------- Guardián Alveolar: the leaf-shield bearer
        /// <summary>World tilt the pose asks of the Guardián's shield (degrees, 0 = upright as painted).</summary>
        public float ShieldTilt { get; private set; }

        private void PoseGuardian(float t, string state, float speed)
        {
            float s = Walk(speed, 1.6f), g = gait, br = Mathf.Sin(t * 1.5f);
            O("Torso_Compacto", 0f, 0f, .004f * br);
            O("Coraza_Posterior", 1.5f * br);
            O("Cabeza", 2f * Mathf.Sin(t * .8f), 0f, .003f * br);
            float core = 1f + .07f * Mathf.Sin(t * 2.4f);
            S("Organo_Cian", core, core);
            // heavy steps; the foot stays flat (it counters the thigh and the calf)
            float thighF = 15f * s * Mathf.Sin(g), calfF = -18f * s * Mathf.Max(0f, Mathf.Sin(g + 1.2f));
            float thighB = -15f * s * Mathf.Sin(g), calfB = -18f * s * Mathf.Max(0f, Mathf.Sin(g + 1.2f + Mathf.PI));
            O("Pierna_Frontal_Muslo", thighF); O("Pierna_Frontal_Pantorrilla", calfF); O("Pie_Frontal", -(thighF + calfF) * .85f);
            O("Pierna_Posterior_Muslo", thighB); O("Pierna_Posterior_Inferior", calfB);
            O("Torso_Compacto", 1.2f * s * Mathf.Sin(g), 0f, .012f * s * Mathf.Abs(Mathf.Sin(g)));
            O("Brazo_Posterior_Superior", -8f * s * Mathf.Sin(g) + 2f * br);
            O("Brazo_Posterior_Antebrazo", -6f * s * Mathf.Max(0f, Mathf.Sin(g)));
            // the guard: the shield is held by its grip in the front hand (a child of the hand: it follows the arm and
            // never floats); the arm decides where it is, the wrist keeps the leaf at the pose's tilt, always in front.
            // The guard: elbow tucked, forearm raised, the leaf close before the chest (not held out like a club)
            float armU = -25f, armF = 70f, lean = 0f, tilt = 0f, back = 0f;
            switch (state)
            {
                case "block":
                    armU = -20f; armF = 85f; lean = 4f; tilt = -4f;                  // braced, the leaf raised before chest and head
                    O("Escudo_Hoja", 2.5f * Mathf.Sin(t * 30f) * Mathf.Clamp01(1f - StateTime * 3f));
                    break;
                case "turn":
                    armU = -15f; armF = 55f; lean = -2f;
                    break;
                case "windup":
                    // the bash is coming: the shield drawn in tight, the shoulder loaded, knees bent
                    armU = -30f; armF = 80f; lean = 6f; tilt = 6f; back = -10f;
                    P("Pierna_Frontal_Muslo", 8f); P("Pierna_Frontal_Pantorrilla", -12f); P("Pie_Frontal", 4f);
                    P("Pierna_Posterior_Muslo", -6f); P("Pierna_Posterior_Inferior", -6f);
                    P("Torso_Compacto", 0f, 0f, -.02f);
                    O("Torso_Compacto", .8f * Mathf.Sin(t * 30f));
                    break;
                case "attack":
                    armU = 40f; armF = -4f; lean = -9f; tilt = -12f; back = 12f;    // shoulder and leaf thrown forward
                    P("Pierna_Frontal_Muslo", 14f); P("Pie_Frontal", -10f); P("Pierna_Posterior_Muslo", -14f);
                    break;
                case "exposed":
                    // the leaf lowered and turned aside, the chest open: the opening reads at a glance
                    armU = -18f; armF = -48f; lean = 7f; tilt = -55f; back = 10f;
                    P("Cabeza", 6f);
                    break;
                case "recover":
                case "return":
                    armU = -5f; armF = 40f; lean = 3f;
                    break;
                case "hurt":
                case "stunned":
                    armU = -10f; armF = 20f; lean = 7f; tilt = -14f;
                    P("Cabeza", 10f, -.02f);
                    O("Torso_Compacto", 2f * Mathf.Sin(t * 28f));
                    break;
            }
            float hand = -armF * .3f;
            P("Brazo_Frontal_Superior", armU);
            P("Brazo_Frontal_Antebrazo", armF);
            P("Mano_Frontal", hand);
            // the leaf's world tilt = torso + arm + wrist + its own: it cancels the chain, so the tilt is the pose's
            P("Escudo_Hoja", tilt - (armU + armF + hand) - lean);
            ShieldTilt = tilt;
            P("Brazo_Posterior_Superior", back);
            P("Torso_Compacto", lean);
            P("Cabeza", -lean * .5f);
        }

        // ---------------------------------------------------------------- Rastreador del Bosque: low, wide, arachnid
        private void PoseTracker(float t, string state)
        {
            float br = Mathf.Sin(t * 1.4f);
            O("Cuerpo", .8f * br, 0f, .005f * br);
            O("Placa_Dorsal", 2f * Mathf.Sin(t * 1.4f + .5f));
            O("Cabeza_Sensor", 3f * Mathf.Sin(t * .9f) + 1.5f * Mathf.Sin(t * 2.3f));
            float eye = 1f + .07f * Mathf.Sin(t * 3f);
            S("Organo_Cian", eye, eye);
            // the body rides on the feet: it dips a little with each step taken
            O("Cuerpo", 0f, 0f, -.012f * legsLifted);
            switch (state)
            {
                case "detect":
                case "chase":
                    P("Cabeza_Sensor", -6f); P("Cuerpo", -2f, 0f, -.02f);
                    break;
                case "windup":
                    // it stops, sinks on its (planted) legs, the dorsal plate rises, the sensor flares: the lunge comes
                    P("Cuerpo", -3f, -.02f, -.07f); P("Placa_Dorsal", 10f, 0f, .01f); P("Cabeza_Sensor", -8f, 0f, -.01f);
                    S("Organo_Cian", 1.3f, 1.3f);
                    O("Cuerpo", 1f * Mathf.Sin(t * 34f));
                    break;
                case "attack":
                    // the lunge (the legs leave the floor: posed, not planted): forelegs reaching, hind legs thrown back
                    P("Cuerpo", 4f, .02f, .02f); P("Cabeza_Sensor", 6f, .02f); P("Placa_Dorsal", -6f);
                    P("Pata_Frontal_Cerca_Superior", 26f); P("Pata_Frontal_Cerca_Inferior", 18f);
                    P("Pata_Frontal_Lejos_Superior", 22f); P("Pata_Frontal_Lejos_Inferior", 16f);
                    P("Pata_Trasera_Cerca_Superior", -24f); P("Pata_Trasera_Cerca_Inferior", -14f);
                    P("Pata_Trasera_Lejos_Superior", -20f); P("Pata_Trasera_Lejos_Inferior", -12f);
                    break;
                case "recover":
                case "return":
                    P("Cuerpo", 2f, 0f, -.04f); P("Cabeza_Sensor", -8f, 0f, -.01f);
                    O("Placa_Dorsal", 2.5f * Mathf.Sin(t * 5f));
                    break;
                case "hurt":
                case "stunned":
                    P("Cuerpo", 8f, -.03f, .01f); P("Cabeza_Sensor", 12f, -.02f);
                    O("Cuerpo", 2.5f * Mathf.Sin(t * 28f));
                    break;
            }
        }

        // ---------------------------------------------------------------- Entidad Explosiva: an organ that charges and fires
        /// <summary>Contraction of the Entidad Explosiva's sac before the shot (0 relaxed .. 1 squeezed).</summary>
        public float Contraction { get; private set; }

        private void PoseBurst(float t, float dt, string state)
        {
            // the sequence follows the AI (WaveEnemy2D's spore turret: detect while the cooldown runs, a .4 s wind-up, a
            // one-step shot, then the recovery): rest → contraction → charge in the sac → glow → crown and membranes
            // open → the spore leaves the organ at the real shot → recovery → rest
            float pre = enemy != null && state == "detect" ? Mathf.Clamp01(1f - enemy.NextAttackIn / 1.4f) : 0f;
            float wind = state == "windup" ? Mathf.Clamp01(StateTime / .4f) : 0f;
            float contractT, chargeT, openT;
            switch (state)
            {
                case "windup":
                    contractT = 1f - Mathf.SmoothStep(0f, 1f, (wind - .5f) / .35f);   // squeezed, then released as it opens
                    chargeT = 1f;
                    openT = Mathf.SmoothStep(0f, 1f, (wind - .45f) / .5f);
                    break;
                case "attack": contractT = 0f; chargeT = 1f; openT = 1f; break;
                case "recover": contractT = 0f; chargeT = Mathf.Clamp01(1f - StateTime / .5f); openT = Mathf.Clamp01(1f - StateTime / .6f); break;
                case "hurt":
                case "stunned": contractT = .6f; chargeT = Charge * .5f; openT = 0f; break;
                default: contractT = pre * .55f; chargeT = pre * .75f; openT = 0f; break;
            }
            Contraction = Mathf.MoveTowards(Contraction, contractT, dt * 5f);
            Charge = Mathf.MoveTowards(Charge, chargeT, dt * (chargeT > Charge ? 3.5f : 1.6f));
            Openness = Mathf.MoveTowards(Openness, openT, dt * (openT > Openness ? 9f : 2f));
            float k = Contraction, c = Charge, o = Openness;
            float br = Mathf.Sin(t * 1.4f);
            float calm = 1f - Mathf.Max(k, o);
            // rest: the sac breathes, the petals and membranes undulate out of step
            O("Saco_Principal", .8f * Mathf.Sin(t * .9f) * calm, 0f, .006f * br);
            O("Corona_Central", 2f * Mathf.Sin(t * 1.1f + .4f) * calm);
            O("Petalo_Superior_Izq", 4f * Mathf.Sin(t * 1.3f) * calm);
            O("Petalo_Superior_Der", -4f * Mathf.Sin(t * 1.2f + 1.6f) * calm);
            O("Petalo_Inferior_Izq", 3f * Mathf.Sin(t * 1.5f + 2.4f) * calm);
            O("Petalo_Inferior_Der", -3f * Mathf.Sin(t * 1.4f + .9f) * calm);
            O("Membrana_Frontal", -3f * Mathf.Sin(t * 1.6f + .3f) * calm);
            O("Membrana_Posterior", 3f * Mathf.Sin(t * 1.7f + 2f) * calm);
            // contraction: the sac sinks into its roots, the crown presses down, petals and membranes close on it
            P("Saco_Principal", 0f, 0f, -.035f * k);
            P("Corona_Central", 0f, 0f, -.025f * k);
            P("Petalo_Superior_Izq", -16f * k); P("Petalo_Superior_Der", 16f * k);
            P("Petalo_Inferior_Izq", -12f * k); P("Petalo_Inferior_Der", 12f * k);
            P("Membrana_Frontal", 10f * k); P("Membrana_Posterior", -10f * k);
            O("Saco_Principal", 1.2f * k * Mathf.Sin(t * 34f));
            // charge and glow: the veins fill (their own layer), the organ brightens and beats faster
            B("Venas_Carga").alphaTarget = Mathf.Clamp01(c * 1.1f);
            float beat = 1f + (.03f + .1f * c) * Mathf.Sin(t * (2.2f + 11f * c));
            S("Nucleo_Brillante", beat, beat);
            // opening: the crown rises on its joint, the four petals spread on theirs, the membranes swing out
            P("Corona_Central", 0f, 0f, .04f * o);
            P("Petalo_Superior_Izq", 32f * o); P("Petalo_Superior_Der", -32f * o);
            P("Petalo_Inferior_Izq", 20f * o); P("Petalo_Inferior_Der", -20f * o);
            P("Membrana_Frontal", -16f * o); P("Membrana_Posterior", 16f * o);
            // the recoil of the shot runs through the sac and the crown
            if (state == "attack" || (state == "recover" && StateTime < .14f))
            {
                P("Saco_Principal", -2f, 0f, -.02f); P("Corona_Central", 4f, 0f, .01f);
            }
            if (state == "hurt" || state == "stunned")
            {
                P("Saco_Principal", 8f, -.02f); P("Corona_Central", 10f);
                O("Petalo_Superior_Izq", 10f * Mathf.Sin(t * 24f)); O("Petalo_Superior_Der", -10f * Mathf.Sin(t * 22f));
            }
            FlySeed(dt, state, wind, "Espora_Proyectil", "Nucleo_Brillante");
        }

        /// <summary>
        /// The projectile leaving the organ: it shows in the last instants of the wind-up and reaches the real muzzle
        /// (WaveEnemy2D.Shoot spawns the spore at facing · .45, 1.25 from the body) when the AI fires.
        /// </summary>
        private void FlySeed(float dt, string state, float wind, string seedId, string fromId)
        {
            var seed = B(seedId);
            if (seed.t == null || enemy == null) return;
            if (state == "windup" && wind > .62f && !seedFlying)
            {
                seedFlying = true;
                seedT = 0f;
                SeedsShown++;
                var from = B(fromId).t;
                seedFrom = transform.InverseTransformPoint(from != null ? from.position : transform.position);
            }
            if (seedFlying)
            {
                seedT += dt;
                Vector3 muzzle = enemy.transform.position + new Vector3(enemy.Facing * .45f, 1.25f, 0f);
                seedTo = transform.InverseTransformPoint(muzzle);
                float u = Mathf.Clamp01(seedT / .15f);
                seed.rest = Vector3.Lerp(seedFrom, seedTo, u * u * (3f - 2f * u));
                seed.alphaTarget = state == "windup" || (state == "attack" && StateTime < .05f) ? 1f : 0f;
                if (state != "windup" && state != "attack") seedFlying = false;
            }
            else seed.alphaTarget = 0f;
        }

        // ---------------------------------------------------------------- Hongo del Bosque: a walking cap that hops
        private void PoseMushroom(float t, float dt, string state)
        {
            float br = Mathf.Sin(t * 2f);
            // the cap rides on the stalk with inertia: it lags behind accelerations and bounces after a landing
            float lean = Spring(0, Mathf.Clamp(acc.x * 1.4f, -16f, 16f), dt, 45f, 5f);
            float bounce = Spring(1, Mathf.Clamp(-vel.y * .012f, -.04f, .04f), dt, 70f, 6f);
            O("Sombrero", lean + 1.5f * Mathf.Sin(t * 1.3f), 0f, bounce + .006f * br);
            O("Laminas_Inferiores", -lean * .3f, 0f, -.004f * br);
            O("Membrana_Izq", 5f * Mathf.Sin(t * 2.1f) + lean * .6f);
            O("Membrana_Der", -5f * Mathf.Sin(t * 2.1f + 1.2f) + lean * .6f);
            O("Apendice_Izq", 6f * Mathf.Sin(t * 1.8f + .5f) - lean * .4f);
            O("Apendice_Der", -6f * Mathf.Sin(t * 1.8f + 2f) - lean * .4f);
            O("Tallo_Cuerpo", 1f * Mathf.Sin(t * 1.1f), 0f, -.01f * legsLifted);
            switch (state)
            {
                case "detect":
                case "chase":
                    P("Sombrero", -4f); P("Membrana_Izq", 6f); P("Membrana_Der", -6f);
                    break;
                case "windup":
                    // it crouches on its (planted) legs, the cap pressed down, membranes flared: the hop is coming
                    P("Tallo_Cuerpo", -4f, -.01f, -.07f); P("Sombrero", -6f, 0f, -.015f);
                    P("Membrana_Izq", 14f); P("Membrana_Der", -14f); P("Apendice_Izq", 10f); P("Apendice_Der", -10f);
                    O("Tallo_Cuerpo", 1f * Mathf.Sin(t * 40f));
                    break;
                case "attack":
                    // the hop: legs thrown back and stretched, the cap lifted by its own inertia
                    P("Tallo_Cuerpo", -6f, .01f, .02f);
                    P("Pata_Frontal_Superior", 20f); P("Pata_Frontal_Inferior", -8f);
                    P("Pata_Trasera_Superior", -26f); P("Pata_Trasera_Inferior", 12f);
                    P("Membrana_Izq", -10f); P("Membrana_Der", 10f);
                    break;
                case "recover":
                case "return":
                    P("Tallo_Cuerpo", 2f, 0f, -.035f); P("Sombrero", 4f);
                    break;
                case "hurt":
                case "stunned":
                    P("Tallo_Cuerpo", 8f, -.02f); P("Sombrero", 12f, -.01f);
                    O("Sombrero", 4f * Mathf.Sin(t * 26f));
                    break;
            }
        }

        // ---------------------------------------------------------------- planted feet (two-bone IK)
        private sealed class Leg
        {
            public Bone upper, lower;
            public Bone[] ancestors;            // the bones above the upper one (their angles add up)
            public Vector2 hipToKnee, kneeToTip, restTip;
            public float l1, l2, bend;
            public int group;
            public Vector3 planted, from, to;
            public float stepT = 1f;
        }

        private readonly List<Leg> legs = new List<Leg>();
        private float ikWeight, legsLifted, facingSign, stride, bodySink;
        private Bone legRoot;

        /// <summary>Footsteps taken by the planted legs, and the largest distance a planted foot was seen to drift (world units).</summary>
        public int Footsteps { get; private set; }
        public float MaxPlantedDrift { get; private set; }
        /// <summary>Where the largest drift was seen (state, distance of the foot from its rest place): a diagnostic.</summary>
        public string MaxDriftAt { get; private set; } = string.Empty;
        public bool FeetPlanted => legs.Count > 0 && ikWeight > .98f;
        public int PlantedLegs => legs.Count;

        private void AddLeg(EnemyRigPart2D upper, EnemyRigPart2D lower, Dictionary<string, EnemyRigPart2D> defs, int group)
        {
            var leg = new Leg { upper = B(upper.id), lower = B(lower.id), group = group };
            var up = new List<Bone>();
            for (var p = upper.parent; !string.IsNullOrEmpty(p) && defs.TryGetValue(p, out var pd); p = pd.parent) up.Add(B(p));
            leg.ancestors = up.ToArray();
            leg.hipToKnee = new Vector2(lower.x - upper.x, lower.y - upper.y) * height;
            leg.kneeToTip = new Vector2(lower.tipX - lower.x, lower.tipY - lower.y) * height;
            leg.restTip = new Vector2(lower.tipX, lower.tipY) * height;
            leg.l1 = leg.hipToKnee.magnitude;
            leg.l2 = leg.kneeToTip.magnitude;
            Vector2 d = leg.hipToKnee + leg.kneeToTip;
            leg.bend = Mathf.Sign(d.x * leg.hipToKnee.y - d.y * leg.hipToKnee.x);
            legs.Add(leg);
        }

        private void BuildLegs(Dictionary<string, EnemyRigPart2D> defs)
        {
            void Pair(string a, string b, int g)
            {
                if (defs.TryGetValue(a, out var pa) && defs.TryGetValue(b, out var pb)) AddLeg(pa, pb, defs, g);
            }
            switch (def.id)
            {
                case "a2_tracker":
                    // a diagonal gait: near-front with far-hind, then far-front with near-hind
                    Pair("Pata_Frontal_Cerca_Superior", "Pata_Frontal_Cerca_Inferior", 0);
                    Pair("Pata_Trasera_Lejos_Superior", "Pata_Trasera_Lejos_Inferior", 0);
                    Pair("Pata_Frontal_Lejos_Superior", "Pata_Frontal_Lejos_Inferior", 1);
                    Pair("Pata_Trasera_Cerca_Superior", "Pata_Trasera_Cerca_Inferior", 1);
                    break;
                case "a2_mushroom":
                    Pair("Pata_Frontal_Superior", "Pata_Frontal_Inferior", 0);
                    Pair("Pata_Trasera_Superior", "Pata_Trasera_Inferior", 1);
                    break;
            }
            if (legs.Count == 0) return;
            // Codex drew these legs almost straight: planted as drawn they could not reach any further and the feet would
            // skate. The body settles a little (a resting crouch: hip-to-floor .76 of the leg) and each foot is set where
            // the leg is bent to .82 of its length, so every foot has room to stay put while the body moves over it
            const float heightRatio = .76f, plantRatio = .82f;
            float minLength = float.MaxValue;
            foreach (var leg in legs)
            {
                Vector2 hipToTip = leg.hipToKnee + leg.kneeToTip;
                bodySink = Mathf.Max(bodySink, -hipToTip.y - heightRatio * (leg.l1 + leg.l2));
                minLength = Mathf.Min(minLength, leg.l1 + leg.l2);
            }
            foreach (var leg in legs)
            {
                float l = leg.l1 + leg.l2;
                Vector2 hipToTip = leg.hipToKnee + leg.kneeToTip;
                float dy = -hipToTip.y - bodySink;
                float dx = Mathf.Sqrt(Mathf.Max(0f, plantRatio * l * plantRatio * l - dy * dy));
                leg.restTip = new Vector2(leg.restTip.x - hipToTip.x + Mathf.Sign(hipToTip.x) * dx, leg.restTip.y);
            }
            stride = .3f * minLength;
            legRoot = legs[0].ancestors.Length > 0 ? legs[0].ancestors[legs[0].ancestors.Length - 1] : null;
        }

        /// <summary>
        /// The feet stay where they were put down while the body moves over them (no skating); a foot steps when the body
        /// has left it behind, one diagonal group at a time, in an arc. Off the floor (the lunge, the hop, a fall) the
        /// legs take the posed angles instead, and land planted again.
        /// </summary>
        private void PlantFeet(float dt, string state)
        {
            if (legs.Count == 0) return;
            bool airborne = state == "attack" || (body != null && Mathf.Abs(body.linearVelocity.y) > 1.2f);
            float sign = Mathf.Sign(transform.lossyScale.x);
            bool turned = sign != facingSign;
            facingSign = sign;
            float stepTime = Mathf.Lerp(.2f, .12f, Mathf.Clamp01(Mathf.Abs(vel.x) / 3f));
            bool reset = ikWeight <= .01f || turned;
            ikWeight = Mathf.MoveTowards(ikWeight, airborne ? 0f : 1f, dt * (airborne ? 10f : 6f));
            legsLifted = 0f;
            if (ikWeight <= 0f) return;
            Vector2 lead = new Vector2(Mathf.Clamp(vel.x * .14f, -.6f * stride, .6f * stride), 0f);
            int stepping0 = 0, stepping1 = 0;
            foreach (var leg in legs) if (leg.stepT < 1f) { if (leg.group == 0) stepping0++; else stepping1++; }
            foreach (var leg in legs)
            {
                if (reset) { leg.planted = transform.TransformPoint(leg.restTip); leg.stepT = 1f; }
                Vector3 foot;
                if (leg.stepT < 1f)
                {
                    // the foot heads for where its place is now (a long frame must not land it behind the body)
                    leg.to = transform.TransformPoint(leg.restTip + lead);
                    leg.stepT = Mathf.Min(1f, leg.stepT + dt / stepTime);
                    float e = leg.stepT * leg.stepT * (3f - 2f * leg.stepT);
                    float arc = Mathf.Sin(leg.stepT * Mathf.PI);
                    foot = Vector3.Lerp(leg.from, leg.to, e) + Vector3.up * (.07f * height * arc);
                    legsLifted += arc / legs.Count;
                    if (leg.stepT >= 1f) { leg.planted = leg.to; Footsteps++; }
                }
                else
                {
                    Vector2 off = (Vector2)transform.InverseTransformPoint(leg.planted) - leg.restTip;
                    bool otherBusy = leg.group == 0 ? stepping1 > 0 : stepping0 > 0;
                    bool far = Mathf.Abs(off.x) > stride || Mathf.Abs(off.y) > .08f * height;
                    // out of the leg's reach: it steps at once, whatever the other legs do
                    Vector2 hip = transform.InverseTransformPoint(leg.upper.t.position);
                    bool unreachable = Vector2.Distance(hip, (Vector2)transform.InverseTransformPoint(leg.planted)) > .97f * (leg.l1 + leg.l2);
                    if (far && (!otherBusy || unreachable || Mathf.Abs(off.x) > 1.15f * stride))
                    {
                        leg.stepT = 0f;
                        leg.from = leg.planted;
                        leg.to = transform.TransformPoint(leg.restTip + lead);
                        if (leg.group == 0) stepping0++; else stepping1++;
                    }
                    foot = leg.planted;
                }
                SolveLeg(leg, foot);
                if (leg.stepT >= 1f && ikWeight > .98f)
                {
                    // the foot's real tip against where it was planted: a planted foot must not drift
                    Vector3 tip = leg.lower.t.TransformPoint(leg.kneeToTip);
                    float drift = Vector2.Distance(tip, leg.planted);
                    if (drift > MaxPlantedDrift)
                    {
                        MaxPlantedDrift = drift;
                        MaxDriftAt = state + " off " + ((Vector2)transform.InverseTransformPoint(leg.planted) - leg.restTip).ToString("F2") + " vel " + vel.ToString("F1");
                    }
                }
            }
        }

        private void SolveLeg(Leg leg, Vector3 footWorld)
        {
            float parent = 0f;
            foreach (var a in leg.ancestors) parent += a.angle;
            Vector2 hip = transform.InverseTransformPoint(leg.upper.t.position);
            Vector2 d = (Vector2)transform.InverseTransformPoint(footWorld) - hip;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(leg.l1 - leg.l2) + .001f, (leg.l1 + leg.l2) * .999f);
            float phi = Mathf.Atan2(d.y, d.x);
            float cosA = Mathf.Clamp((leg.l1 * leg.l1 + dist * dist - leg.l2 * leg.l2) / (2f * leg.l1 * dist), -1f, 1f);
            float knee = phi + leg.bend * Mathf.Acos(cosA);
            Vector2 u = new Vector2(Mathf.Cos(knee), Mathf.Sin(knee));
            Vector2 kneeAt = hip + u * leg.l1;
            Vector2 w = hip + d.normalized * dist - kneeAt;
            float th1 = knee * Mathf.Rad2Deg, th2 = Mathf.Atan2(w.y, w.x) * Mathf.Rad2Deg;
            float upper = Mathf.DeltaAngle(0f, th1 - Mathf.Atan2(leg.hipToKnee.y, leg.hipToKnee.x) * Mathf.Rad2Deg - parent);
            float lower = Mathf.DeltaAngle(0f, th2 - Mathf.Atan2(leg.kneeToTip.y, leg.kneeToTip.x) * Mathf.Rad2Deg - parent - upper);
            leg.upper.angle = Mathf.LerpAngle(leg.upper.angle, upper, ikWeight);
            leg.upper.t.localRotation = Quaternion.Euler(0f, 0f, leg.upper.angle);
            leg.lower.angle = Mathf.LerpAngle(leg.lower.angle, lower, ikWeight);
            leg.lower.t.localRotation = Quaternion.Euler(0f, 0f, leg.lower.angle);
            // the posture continues from where the feet put the legs (taking off, dying: no snap back)
            leg.upper.post = leg.upper.angle;
            leg.lower.post = leg.lower.angle;
        }

        // ---------------------------------------------------------------- death: the body leaves the enemy and wilts
        private void Die()
        {
            if (Dying) return;
            Dying = true;
            deathT = 0f;
            deathSeconds = def.id == "spore" || def.id == "a2_burst" ? 2.1f
                : def.id == "parasite" || def.id == "a2_sporeling" || def.id == "a2_volatile" ? 1.5f : 1.6f;
            transform.SetParent(null, true);                                       // the enemy is destroyed at .9 s: the body stays
            Destroy(gameObject, deathSeconds + .1f);
        }

        private void LateUpdate()
        {
            if (!Dying) return;
            float dt = Time.deltaTime;
            deathT += dt;
            float u = Mathf.Clamp01(deathT / deathSeconds);
            float e = u * u * (3f - 2f * u);
            float t = Time.time + phase;
            switch (def.id)
            {
                case "spore":
                    // tension lost: the crown falls on its hinges, the bulb goes dark, tendrils curl in, the stem bows
                    Charge = Mathf.MoveTowards(Charge, 0f, dt * 2f);
                    Openness = 0f;
                    B("Bulbo_Cargado").alphaTarget = 0f; B("Nucleo_Luminoso").alphaTarget = 0f; B("Bulbo_Cerrado").alphaTarget = 1f;
                    B("Semilla_Proyectil").alphaTarget = 0f;
                    P("Tallo_Flexible", 26f * e); S("Tallo_Flexible", 1f, 1f - .18f * e);
                    P("Corona_Izquierda", 34f * e, 0f, -.08f * e); P("Corona_Derecha", -30f * e, 0f, -.1f * e);
                    P("Petalo_Frontal", -24f * e); P("Petalo_Posterior", 22f * e);
                    P("Raices_Principales", 8f * e); P("Raices_Secundarias", -8f * e);
                    S("Bulbo_Cerrado", 1f - .25f * e, 1f - .3f * e);
                    break;
                case "parasite":
                    // it loses its lift: a slow fall, fins folding, a last twitch of the tentacles
                    P("Cuerpo_Central", 40f * e, 0f, -.35f * e);
                    P("Aleta_Superior_Izquierda", -30f * e); P("Aleta_Superior_Derecha", 28f * e);
                    P("Aleta_Inferior_Izquierda", 24f * e); P("Aleta_Inferior_Derecha", -24f * e);
                    O("Tentaculo_Izquierdo", 10f * (1f - e) * Mathf.Sin(t * 14f)); O("Tentaculo_Derecho", -10f * (1f - e) * Mathf.Sin(t * 13f));
                    break;
                case "immune":
                    P("Brazo_Delantero_Superior", -20f * e); P("Brazo_Delantero_Antebrazo", -40f * e); P("Escudo", 35f * e);
                    P("Torso_Peto", 10f * e, 0f, -.12f * e); P("Cabeza", -14f * e);
                    P("Pierna_Delantera_Superior", 24f * e); P("Pierna_Delantera_Inferior", -40f * e); P("Pierna_Trasera_Articulada", -18f * e);
                    break;
                case "a2_sporeling":
                    // its lift gone: it rolls over and sinks, petals folding, the little legs limp
                    P("Torso", 38f * e, 0f, -.32f * e);
                    P("Petalo_Superior_Der", 26f * e); P("Petalo_Superior_Izq", -26f * e);
                    P("Petalo_Inferior_Der", 18f * e); P("Petalo_Inferior_Izq", -18f * e);
                    P("Cabeza", -12f * e); P("Extremidad_Der", -16f * e); P("Extremidad_Izq", -10f * e);
                    S("Rostro_Ojos", 1f, 1f - .8f * e);
                    break;
                case "a2_volatile":
                    // a last contraction, then the bell goes slack and falls; the tail droops, the tentacles twitch
                    P("Cuerpo_Semilla", 30f * e, 0f, -.3f * e);
                    P("Petalo_Sup_Frontal", 34f * e); P("Petalo_Sup_Posterior", 30f * e);
                    P("Petalo_Inf_Frontal", -30f * e); P("Petalo_Inf_Posterior", -26f * e);
                    P("Cola_Proximal", 22f * e); P("Cola_Punta", 26f * e);
                    O("Tentaculo_Corto_Izq", 12f * (1f - e) * Mathf.Sin(t * 14f)); O("Tentaculo_Corto_Der", -12f * (1f - e) * Mathf.Sin(t * 12f));
                    break;
                case "a2_guardian":
                    // the guard breaks: the shield arm drops (the leaf still in the hand), the knees give
                    P("Brazo_Frontal_Superior", -20f * e); P("Brazo_Frontal_Antebrazo", -40f * e); P("Escudo_Hoja", 30f * e);
                    P("Torso_Compacto", 10f * e, 0f, -.12f * e); P("Cabeza", -14f * e);
                    P("Pierna_Frontal_Muslo", 24f * e); P("Pierna_Frontal_Pantorrilla", -40f * e); P("Pie_Frontal", 16f * e);
                    P("Pierna_Posterior_Muslo", -18f * e); P("Pierna_Posterior_Inferior", 10f * e);
                    break;
                case "a2_tracker":
                    // the legs splay, the body drops between them, the sensor goes dim
                    P("Cuerpo", -6f * e, 0f, -.16f * e); P("Cabeza_Sensor", -14f * e); P("Placa_Dorsal", 8f * e);
                    P("Pata_Frontal_Cerca_Superior", 24f * e); P("Pata_Frontal_Cerca_Inferior", -18f * e);
                    P("Pata_Frontal_Lejos_Superior", 20f * e); P("Pata_Frontal_Lejos_Inferior", -14f * e);
                    P("Pata_Trasera_Cerca_Superior", -24f * e); P("Pata_Trasera_Cerca_Inferior", 18f * e);
                    P("Pata_Trasera_Lejos_Superior", -20f * e); P("Pata_Trasera_Lejos_Inferior", 14f * e);
                    S("Organo_Cian", 1f - .4f * e, 1f - .4f * e);
                    break;
                case "a2_burst":
                    // the charge leaks away, the crown falls on its joint, petals and membranes wilt over the sac
                    Charge = Mathf.MoveTowards(Charge, 0f, dt * 2f);
                    Openness = 0f;
                    B("Venas_Carga").alphaTarget = 0f; B("Espora_Proyectil").alphaTarget = 0f;
                    P("Saco_Principal", 6f * e, 0f, -.06f * e); P("Corona_Central", 14f * e, 0f, -.05f * e);
                    P("Petalo_Superior_Izq", 40f * e); P("Petalo_Superior_Der", -36f * e);
                    P("Petalo_Inferior_Izq", 22f * e); P("Petalo_Inferior_Der", -22f * e);
                    P("Membrana_Frontal", -18f * e); P("Membrana_Posterior", 18f * e);
                    S("Nucleo_Brillante", 1f - .35f * e, 1f - .35f * e);
                    break;
                case "a2_mushroom":
                    // the stalk gives, the cap tips over on it, the legs fold under
                    P("Tallo_Cuerpo", -10f * e, 0f, -.12f * e); P("Sombrero", -24f * e, 0f, -.03f * e);
                    P("Pata_Frontal_Superior", 30f * e); P("Pata_Frontal_Inferior", -34f * e);
                    P("Pata_Trasera_Superior", -26f * e); P("Pata_Trasera_Inferior", 30f * e);
                    P("Membrana_Izq", 16f * e); P("Membrana_Der", -16f * e);
                    break;
                default:
                    // the quadrupeds: legs give, the body sinks, the head and tail lose tension
                    string torso = def.id == "fragment" ? "Torso_Caparazon" : "Torso_Muscular";
                    string head = def.id == "fragment" ? "Cabeza" : "Craneo_Mandibula_Superior";
                    P(torso, -8f * e, 0f, -.14f * e); P(head, -18f * e, 0f, -.04f * e);
                    P("Pata_Delantera_Superior", 30f * e); P("Pata_Delantera_Inferior", -30f * e);
                    P("Pata_Trasera_Superior", -26f * e); P("Pata_Trasera_Inferior", 26f * e);
                    P("Cola", -20f * e); P("Apendice_Lateral", -20f * e); P("Mandibula", -14f * e); P("Mandibula_Inferior", -14f * e);
                    break;
            }
            if (legRoot != null && legRoot.t != null) legRoot.tgtOff += new Vector2(0f, -bodySink / height);   // its resting crouch
            Apply(dt);
            // the colour drains, then it fades
            float drain = Mathf.Clamp01(u * 1.6f);
            tint = Color.Lerp(Color.white, new Color(.42f, .32f, .34f), drain);
            fadeMul = 1f - Mathf.Clamp01((u - .55f) / .45f);
            ApplyColors(false);
        }
    }
}
