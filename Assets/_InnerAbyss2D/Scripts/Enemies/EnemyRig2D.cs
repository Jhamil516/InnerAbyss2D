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
    }

    [Serializable]
    public sealed class EnemyRigDef2D
    {
        public string id;
        public float worldHeight, figurePx, width;
        public EnemyRigPart2D[] parts;
    }

    [Serializable]
    public sealed class EnemyRigLibrary2D
    {
        public EnemyRigDef2D[] rigs;
    }

    /// <summary>
    /// The articulated body of a common enemy of the Act I (2026-12-06), built from Codex's separated pieces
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

        private static EnemyRigLibrary2D library;
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            library = null;
            sprites.Clear();
        }

        public static EnemyRigDef2D Def(string id)
        {
            if (library == null)
            {
                var asset = Resources.Load<TextAsset>(ArtPath + "enemy_rigs");
                library = asset != null ? JsonUtility.FromJson<EnemyRigLibrary2D>(asset.text) : new EnemyRigLibrary2D();
            }
            if (library.rigs == null || string.IsNullOrEmpty(id)) return null;
            foreach (var r in library.rigs) if (r.id == id) return r;
            return null;
        }

        public static bool Available(string id)
        {
            var def = Def(id);
            return def?.parts != null && def.parts.Length > 0 && Resources.Load<Texture2D>(ArtPath + id + "/" + def.parts[0].id) != null;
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

        // ------------------------------------------------------------------ construction

        public static EnemyRig2D Create(Transform visual, string rigId, float worldHeight, Material material, int sortingLayerId, int order,
                                        WaveEnemy2D owner, float baseY, string variant)
        {
            if (!Available(rigId)) return null;
            var go = new GameObject("Rig (" + rigId + ")");
            go.transform.SetParent(visual, false);
            // Codex's art faces right; gameplay mirrors the Visual for left-facing art (WaveEnemy2D.Face): mirror once here
            go.transform.localPosition = new Vector3(0f, baseY, 0f);
            go.transform.localScale = new Vector3(-1f, 1f, 1f);
            var group = go.AddComponent<SortingGroup>();
            group.sortingLayerID = sortingLayerId;
            group.sortingOrder = order;
            var rig = go.AddComponent<EnemyRig2D>();
            rig.def = Def(rigId);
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
            var tex = Resources.Load<Texture2D>(ArtPath + def.id + "/" + p.id);
            if (tex == null) return null;
            var normal = Resources.Load<Texture2D>(ArtPath + def.id + "/" + p.id + "_n");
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
            if (Resources.Load<Texture2D>(ArtPath + def.id + "/" + p.id + "_n") != null) NormalMappedPieces++;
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
            tellPulse = telegraph ? .5f + .5f * Mathf.Sin(Time.time * 26f) : 0f;
            Pose(dt, state, telegraph);
            Apply(dt);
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
            }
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

        // ---------------------------------------------------------------- death: the body leaves the enemy and wilts
        private void Die()
        {
            if (Dying) return;
            Dying = true;
            deathT = 0f;
            deathSeconds = def.id == "spore" ? 2.1f : def.id == "parasite" ? 1.5f : 1.6f;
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
            Apply(dt);
            // the colour drains, then it fades
            float drain = Mathf.Clamp01(u * 1.6f);
            tint = Color.Lerp(Color.white, new Color(.42f, .32f, .34f), drain);
            fadeMul = 1f - Mathf.Clamp01((u - .55f) / .45f);
            ApplyColors(false);
        }
    }
}
