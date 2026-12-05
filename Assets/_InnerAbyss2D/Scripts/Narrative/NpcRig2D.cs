using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class NpcRigPart2D
    {
        public string id, kind, of, parent, source;
        public float x, y, pivotX, pivotY, h, rot;
        public int order;
    }

    [Serializable]
    public sealed class NpcRigDef2D
    {
        public string id;
        public float figurePx, width, referenceHeight;
        public NpcRigPart2D[] parts;
    }

    [Serializable]
    public sealed class NpcRigLibrary2D
    {
        public NpcRigDef2D[] rigs;
    }

    /// <summary>
    /// The articulated body of an inhabitant (2026-12-05), built from Codex's separated pieces
    /// (09_docs/NPC_Redesign → Resources/Npcs/Rig, prepared by .claude/skills/character-rig/tools/prepare_npc_rigs.py).
    /// One component serves every person: the rig definition (Resources/Npcs/Rig/npc_rigs.json) gives the bones, and a
    /// family of procedural poses animates them — the four villagers each have their own, the Ciudad de Carne shares the
    /// Citizen, Healer and Guard anatomies with a behaviour per role. Purely visual: <see cref="NpcSpeaker2D"/> keeps the
    /// trigger, the dialogue, the routes and every flag; this only reads its state (moving, near, talking, the emotion of
    /// the line on screen). Poses have two layers: a posture that eases toward its target (emotions, gestures) and an
    /// oscillation added on top (breath, sway, walking), so a change of mood never snaps.
    /// </summary>
    public sealed class NpcRig2D : MonoBehaviour
    {
        public const string ArtPath = "Npcs/Rig/";

        public enum Kind { Luma, Daren, Sira, Orven, Citizen, Healer, Guard }
        public enum Emotion { Neutral, Joy, Sad, Worry, Curious, Firm, Serene, Memory, Explain, Tired, Weak }
        public enum Gesture { None, Point, Memory, Flower, Protect, Wave, Offer }

        private static NpcRigLibrary2D library;
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            library = null;
            sprites.Clear();
        }

        public static NpcRigDef2D Def(string id)
        {
            if (library == null)
            {
                var asset = Resources.Load<TextAsset>(ArtPath + "npc_rigs");
                library = asset != null ? JsonUtility.FromJson<NpcRigLibrary2D>(asset.text) : new NpcRigLibrary2D();
            }
            if (library.rigs == null || string.IsNullOrEmpty(id)) return null;
            foreach (var r in library.rigs) if (r.id == id) return r;
            return null;
        }

        /// <summary>True when the rig and its art are in the build (otherwise the NPC keeps its illustrated warp).</summary>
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
            public float restRot, tgt, post, osc, angle;
            public Vector2 tgtOff, postOff, oscOff, scale = Vector2.one;
        }

        private static readonly Bone Sink = new Bone();
        private readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        private readonly List<Bone> chain = new List<Bone>();
        private readonly Dictionary<string, SpriteRenderer> variants = new Dictionary<string, SpriteRenderer>();
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private NpcRigDef2D def;
        private float height;

        public Kind RigKind { get; private set; }
        /// <summary>Behaviour of a city inhabitant: guard, porter, citizen, weaver, merchant, healer, carer, patient,
        /// sleeper, family, child, refugee (villagers: their own name).</summary>
        public string Behaviour { get; private set; } = string.Empty;
        public int PieceCount => renderers.Count;
        public Emotion CurrentEmotion { get; private set; }
        public Gesture CurrentGesture { get; private set; }
        public bool Speaking => speakTimer > 0f;
        public bool Listening { get; private set; }
        /// <summary>Luma's illness (Act III return, art only: nothing in the story turns it on yet).</summary>
        public bool Ill { get; private set; }
        /// <summary>Daren shielding the others (Act III return, art only).</summary>
        public bool Protective { get; private set; }
        public bool HoldsFlower { get; private set; }
        /// <summary>The visible variant of a face / body slot (Citizen: Face_Neutral | Face_Alert | Face_Ill).</summary>
        public string Face { get; private set; } = string.Empty;

        // inputs from the speaker
        private float stride, air, squash, landKick, lift;
        private bool near;
        // internal clocks
        private float phase, walkPhase, speakTimer, gestureW, illW, flowerW, careTimer, lastLift, liftVel, blink;
        private Light2D glow;
        private float glowBase;
        private SpriteRenderer[] motes;
        private SpriteRenderer flowerGlow;

        // ------------------------------------------------------------------ construction

        public static NpcRig2D Create(Transform parent, string rigId, float worldHeight, int sortingOrder, Material material,
                                      IList<string> accessories, string behaviour)
        {
            if (!Available(rigId)) return null;
            var go = new GameObject("Rig (" + rigId + ")");
            go.transform.SetParent(parent, false);
            var group = go.AddComponent<SortingGroup>();
            group.sortingLayerID = SortingLayer.NameToID("Default");
            group.sortingOrder = sortingOrder;
            var rig = go.AddComponent<NpcRig2D>();
            rig.def = Def(rigId);
            rig.height = worldHeight;
            rig.RigKind = Enum.TryParse(rigId, out Kind k) ? k : Kind.Citizen;
            rig.Behaviour = string.IsNullOrEmpty(behaviour) ? rigId.ToLowerInvariant() : behaviour;
            rig.phase = UnityEngine.Random.Range(0f, 20f);
            rig.Build(material, accessories);
            return rig;
        }

        private Sprite SpriteOf(string id, float worldH, float pivotX, float pivotY)
        {
            string key = def.id + "/" + id + "@" + Mathf.RoundToInt(worldH * 1000f);
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>(ArtPath + def.id + "/" + id);
            if (tex == null) return null;
            var normal = Resources.Load<Texture2D>(ArtPath + def.id + "/" + id + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(pivotX, pivotY), tex.height / Mathf.Max(.01f, worldH), 0,
                SpriteMeshType.FullRect, Vector4.zero, false, secondary);
            s.name = def.id + " " + id;
            sprites[key] = s;
            return s;
        }

        private SpriteRenderer MakeRenderer(GameObject go, NpcRigPart2D p, Material material, int order)
        {
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = SpriteOf(p.id, p.h * height, p.pivotX, p.pivotY);
            if (material != null) r.sharedMaterial = material;
            r.sortingOrder = order;
            renderers.Add(r);
            return r;
        }

        private void Build(Material material, IList<string> accessories)
        {
            var defs = new Dictionary<string, NpcRigPart2D>();
            foreach (var p in def.parts) defs[p.id] = p;
            // bases first (parents precede children in Codex's back-to-front order only partly: resolve recursively)
            foreach (var p in def.parts)
                if (p.kind == "base") MakeBone(p, defs, material);
            foreach (var p in def.parts)
            {
                if (p.kind == "variant")
                {
                    if (!bones.TryGetValue(p.of, out var host) || host.t == null) continue;
                    var go = new GameObject(p.id);
                    go.transform.SetParent(host.t, false);
                    var r = MakeRenderer(go, p, material, p.order * 2 + 1);
                    r.color = new Color(1f, 1f, 1f, 0f);
                    go.SetActive(false);
                    variants[p.id] = r;
                }
                else if (p.kind == "prop" || (p.kind == "accessory" && accessories != null && accessories.Contains(p.id)))
                {
                    var b = MakeBone(p, defs, material);
                    if (p.kind == "prop")
                    {
                        b.r.color = new Color(1f, 1f, 1f, 0f);
                        b.t.gameObject.SetActive(false);
                        if (p.id == "Lumen_Flower")   // the bloom's own soft light, behind it
                            flowerGlow = WorldArt2D.CreateSprite("glow_soft", b.t, new Vector3(0f, p.h * height * .78f, 0f), height * .32f,
                                                                 new Color(.7f, 1f, .95f, 0f), 39);
                    }
                }
            }
            if (RigKind == Kind.Sira)
            {
                // the motes of a memory (Sira's gesture): pale lights that rise between her hands
                motes = new SpriteRenderer[4];
                for (int i = 0; i < motes.Length; i++)
                {
                    motes[i] = WorldArt2D.CreateSprite("glow_soft", transform, Vector3.zero, height * .09f, new Color(.7f, 1f, .95f, 0f), 60);
                    motes[i].gameObject.SetActive(false);
                }
            }
        }

        private Bone MakeBone(NpcRigPart2D p, Dictionary<string, NpcRigPart2D> defs, Material material)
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
            var b = new Bone
            {
                t = go.transform,
                rest = new Vector3((p.x - parentAt.x) * height, (p.y - parentAt.y) * height, 0f),
                restRot = p.rot
            };
            b.t.localPosition = b.rest;
            b.t.localRotation = Quaternion.Euler(0f, 0f, b.restRot);
            b.r = MakeRenderer(go, p, material, p.kind == "base" ? p.order * 2 : 40 + p.order);
            bones[p.id] = b;
            chain.Add(b);
            return b;
        }

        // ------------------------------------------------------------------ state from the speaker / the story

        public void SetMotion(float strideAmount, float airborne, float squashAmount)
        {
            stride = Mathf.Clamp01(strideAmount);
            air = Mathf.Clamp01(airborne);
            squash = squashAmount;
        }

        public void Land() => landKick = 1f;

        public void SetNear(bool value) => near = value;

        /// <summary>A line of the conversation is on screen: this person says it (<paramref name="own"/>) or hears it.</summary>
        public void Cue(Emotion emotion, Gesture gesture, bool own, float seconds)
        {
            if (own)
            {
                CurrentEmotion = emotion;
                CurrentGesture = gesture;
                speakTimer = Mathf.Max(.8f, seconds);
                Listening = false;
            }
            else
            {
                speakTimer = 0f;
                Listening = true;
            }
        }

        public void ClearCue()
        {
            CurrentEmotion = Emotion.Neutral;
            CurrentGesture = Gesture.None;
            speakTimer = 0f;
            Listening = false;
        }

        public void SetIll(bool value) => Ill = value && variants.ContainsKey("Head_Ill");
        public void SetProtective(bool value) => Protective = value && RigKind == Kind.Daren;
        public void SetHoldingFlower(bool value) => HoldsFlower = value && bones.ContainsKey("Lumen_Flower");

        /// <summary>Shows one face of the Citizen anatomy ("Face_Alert", "Face_Ill"; empty = the neutral face).</summary>
        public void SetFace(string face)
        {
            Face = face ?? string.Empty;
            foreach (var kv in variants)
            {
                if (!kv.Key.StartsWith("Face_")) continue;
                bool on = kv.Key == Face;
                kv.Value.gameObject.SetActive(on);
                SetAlpha(kv.Value, on ? 1f : 0f);
            }
            if (bones.TryGetValue("Face_Neutral", out var body)) SetAlpha(body.r, variants.ContainsKey(Face) ? 0f : 1f);
        }

        public void AttachGlow(Light2D light)
        {
            glow = light;
            glowBase = light != null ? light.intensity : 0f;
        }

        public Transform BoneTransform(string id) => bones.TryGetValue(id, out var b) ? b.t : null;
        public float BoneAngle(string id) => bones.TryGetValue(id, out var b) ? b.angle : 0f;
        /// <summary>The posture part of a bone's angle (emotion, gesture), without breath or sway.</summary>
        public float BonePosture(string id) => bones.TryGetValue(id, out var b) ? b.post : 0f;
        public bool IsShown(string id) => (variants.TryGetValue(id, out var v) ? v : bones.TryGetValue(id, out var b) ? b.r : null) is SpriteRenderer r
                                          && r.gameObject.activeInHierarchy && r.color.a > .5f;

        public static Emotion EmotionOf(string mood)
        {
            switch ((mood ?? string.Empty).ToLowerInvariant())
            {
                case "joy": case "hope": return Emotion.Joy;
                case "sadness": case "sad": return Emotion.Sad;
                case "worry": case "worried": return Emotion.Worry;
                case "curiosity": case "curious": return Emotion.Curious;
                case "vigilant": case "determined": case "angry": return Emotion.Firm;
                case "calm": case "serene": return Emotion.Serene;
                case "nostalgic": return Emotion.Memory;
                case "explaining": return Emotion.Explain;
                case "tired": return Emotion.Tired;
                case "illness": case "weakness": return Emotion.Weak;
                default: return Emotion.Neutral;
            }
        }

        public static Gesture GestureOf(string gesture) =>
            Enum.TryParse(gesture ?? string.Empty, true, out Gesture g) ? g : Gesture.None;

        // ------------------------------------------------------------------ animation

        private Bone B(string id) => bones.TryGetValue(id, out var b) ? b : Sink;

        /// <summary>Posture (eases toward it).</summary>
        private void P(string id, float rot, float ox = 0f, float oy = 0f)
        {
            var b = B(id);
            b.tgt += rot;
            b.tgtOff += new Vector2(ox, oy);
        }

        /// <summary>Oscillation (applied as is).</summary>
        private void O(string id, float rot, float ox = 0f, float oy = 0f)
        {
            var b = B(id);
            b.osc += rot;
            b.oscOff += new Vector2(ox, oy);
        }

        private void S(string id, float sx, float sy)
        {
            var b = B(id);
            b.scale = new Vector2(b.scale.x * sx, b.scale.y * sy);
        }

        private static void SetAlpha(SpriteRenderer r, float a)
        {
            if (r == null) return;
            var c = r.color;
            if (Mathf.Abs(c.a - a) > .001f) r.color = new Color(c.r, c.g, c.b, a);
        }

        /// <summary>Advances the pose (the speaker calls it only while the person is on screen).</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            speakTimer -= dt;
            landKick = Mathf.MoveTowards(landKick, 0f, dt * 2.5f);
            float t = Time.time + phase;
            walkPhase += dt * Mathf.Lerp(3f, 9f, stride) * (stride > .02f ? 1f : 0f);
            bool gestured = CurrentGesture != Gesture.None || Protective || HoldsFlower;
            gestureW = Mathf.MoveTowards(gestureW, gestured ? 1f : 0f, dt * 2.5f);
            lift = 0f;
            float lean = 0f;

            switch (RigKind)
            {
                case Kind.Luma: PoseLuma(t, dt); break;
                case Kind.Daren: PoseDaren(t); break;
                case Kind.Sira: lean = PoseSira(t, dt); break;
                case Kind.Orven: PoseOrven(t); break;
                case Kind.Citizen: lean = PoseCitizen(t); break;
                case Kind.Healer: lean = PoseHealer(t, dt); break;
                case Kind.Guard: PoseGuard(t); break;
            }

            // the root: floating height, lean and the squash of a hop or a pulse (about the feet)
            liftVel = Mathf.Lerp(liftVel, (lift - lastLift) / dt, .2f);
            lastLift = lift;
            transform.localPosition = new Vector3(0f, lift, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, lean);
            transform.localScale = new Vector3(1f - squash * .7f, 1f + squash, 1f);

            float k = 1f - Mathf.Exp(-dt * 7f);
            for (int i = 0; i < chain.Count; i++)
            {
                var b = chain[i];
                b.post = Mathf.Lerp(b.post, b.tgt, k);
                b.postOff = Vector2.Lerp(b.postOff, b.tgtOff, k);
                b.t.localPosition = b.rest + (Vector3)((b.postOff + b.oscOff) * height);
                b.angle = b.post + b.osc;
                b.t.localRotation = Quaternion.Euler(0f, 0f, b.restRot + b.angle);
                b.t.localScale = new Vector3(b.scale.x, b.scale.y, 1f);
                b.tgt = 0f;
                b.osc = 0f;
                b.tgtOff = b.oscOff = Vector2.zero;
                b.scale = Vector2.one;
            }
            Sink.tgt = Sink.osc = 0f;
            Sink.tgtOff = Sink.oscOff = Vector2.zero;
            Sink.scale = Vector2.one;
        }

        private float Talk(float t, float amount) => Speaking ? amount * Mathf.Sin(t * 5.5f) : 0f;

        // ---------------------------------------------------------------- Luma: the child, curious and bouncy
        private static readonly (string, string)[] IllPieces =
        {
            ("Head", "Head_Ill"), ("Torso", "Torso_Ill"), ("Mantle", "Mantle_Wilted"), ("Antenna_L", "Antenna_L_Droop"), ("Antenna_R", "Antenna_R_Droop")
        };

        private void PoseLuma(float t, float dt)
        {
            // illness (prepared for the Act III return): the five wilted pieces cross-fade over the healthy ones
            illW = Mathf.MoveTowards(illW, Ill ? 1f : 0f, dt * .8f);
            foreach (var (healthy, sick) in IllPieces)
            {
                if (!variants.TryGetValue(sick, out var v)) continue;
                v.gameObject.SetActive(illW > 0f);
                SetAlpha(v, illW);
                SetAlpha(B(healthy).r, illW >= 1f ? 0f : 1f);
            }
            float rate = Mathf.Lerp(1f, .55f, illW);
            float tt = t * rate;
            float br = Mathf.Sin(tt * 2.6f);

            // idle life: breath through head and arms, the mantle and front petal lagging, antennae always alive
            O("Head", 2.5f * Mathf.Sin(tt * .9f) + Talk(t, 4f), 0f, .006f * br);
            O("Arm_L", -2.5f * br);
            O("Arm_R", 2.5f * br);
            O("Mantle", 2.2f * Mathf.Sin(tt * 1.3f - .8f));
            O("Front_Petal", 2.5f * Mathf.Sin(tt * 2.6f + .6f));
            float kick = landKick * 12f * Mathf.Sin(t * 18f);
            O("Antenna_L", 6f * Mathf.Sin(tt * 3.1f) + kick + Talk(t * 1.3f, 5f));
            O("Antenna_R", 6f * Mathf.Sin(tt * 3.1f + .8f) - kick + Talk(t * 1.3f, 5f));
            // hops: legs tuck and spread, arms fly up, the mantle trails
            O("Leg_L", 14f * air);
            O("Leg_R", -12f * air);
            O("Arm_R", 32f * air);
            O("Arm_L", -28f * air);
            O("Mantle", -9f * air);
            if (Speaking) P("Arm_R", 16f + 8f * Mathf.Sin(t * 3f));

            switch (Ill ? Emotion.Weak : CurrentEmotion)
            {
                case Emotion.Joy: P("Arm_R", 38f); P("Arm_L", -34f); P("Head", 6f); P("Antenna_L", -8f); P("Antenna_R", 8f); break;
                case Emotion.Sad: P("Head", -9f); P("Arm_R", 5f); P("Arm_L", -5f); P("Antenna_L", 16f); P("Antenna_R", -16f); P("Front_Petal", -4f); break;
                case Emotion.Worry:
                    P("Arm_R", 26f); P("Arm_L", 22f); P("Head", -4f);
                    O("Head", 1.4f * Mathf.Sin(t * 13f)); O("Antenna_L", 5f * Mathf.Sin(t * 11f)); O("Antenna_R", 5f * Mathf.Sin(t * 11f + 1f));
                    break;
                case Emotion.Curious: P("Head", 10f); P("Arm_R", 14f); P("Antenna_R", -10f); break;
                case Emotion.Serene: P("Head", 4f); P("Arm_R", 10f); P("Arm_L", 8f); break;
                case Emotion.Weak: case Emotion.Tired: P("Head", 9f, 0f, -.012f); P("Arm_L", 17f); P("Arm_R", 17f); P("Mantle", 4f); break;
            }
            if (CurrentGesture == Gesture.Point) P("Arm_R", 55f);
            if (CurrentGesture == Gesture.Wave) O("Arm_R", 40f + 14f * Mathf.Sin(t * 9f));

            // the lumen flower: held in her right hand once Cero has brought it; she looks after it now and then
            bool flower = HoldsFlower || CurrentGesture == Gesture.Flower;
            flowerW = Mathf.MoveTowards(flowerW, flower ? 1f : 0f, dt * 1.6f);
            var fb = B("Lumen_Flower");
            if (fb.t != null)
            {
                fb.t.gameObject.SetActive(flowerW > 0f);
                SetAlpha(fb.r, flowerW);
                if (flowerW > 0f)
                {
                    careTimer += dt;
                    float care = Mathf.Repeat(careTimer, 7f);
                    float cupping = care > 4.2f ? Mathf.Sin((care - 4.2f) / 2.8f * Mathf.PI) : 0f;   // every 7 s: cups it and leans in
                    P("Arm_R", flowerW * 30f);
                    P("Head", flowerW * -6f);
                    O("Arm_L", flowerW * cupping * 38f);
                    O("Head", flowerW * cupping * -6f);
                    P("Lumen_Flower", -24f - B("Arm_R").post);                  // the stem stays upright in her hand
                    O("Lumen_Flower", 4f * Mathf.Sin(t * 1.6f) - 6f * air);    // its own sway, lagging the hand
                    float bloom = 1f + .035f * Mathf.Sin(t * 2.1f);
                    S("Lumen_Flower", bloom, bloom);
                }
                if (flowerGlow != null) SetAlpha(flowerGlow, flowerW * (.5f + .15f * Mathf.Sin(t * 2.1f)));
            }
            PulseGlow(t, 1.8f, .25f);
        }

        // ---------------------------------------------------------------- Daren: the guard of the village
        private void PoseDaren(float t)
        {
            float s = stride, ph = walkPhase, br = Mathf.Sin(t * 1.9f);
            Walk(s, ph, "Leg_L_Upper", "Leg_L_Foot", "Leg_R_Upper", "Leg_R_Foot", 18f);
            O("Arm_L_Upper", -10f * s * Mathf.Sin(ph));
            O("Arm_R_Upper", 10f * s * Mathf.Sin(ph));
            O("Arm_L_Hand", -6f * s * Mathf.Max(0f, Mathf.Sin(ph)));
            O("Arm_R_Hand", 6f * s * Mathf.Max(0f, -Mathf.Sin(ph)));
            lift = Mathf.Abs(Mathf.Sin(ph)) * .025f * s * height;
            // breath: neck, shoulders and arms rise a little; the cape breathes and trails the walk
            O("Neck", 0f, 0f, .004f * br);
            O("Shoulder_L", 0f, 0f, .003f * br);
            O("Shoulder_R", 0f, 0f, .003f * br);
            O("Cape", 1.6f * Mathf.Sin(t * 1.2f) - 7f * s + 2.5f * s * Mathf.Sin(ph * 2f));
            // vigilant: the head scans the dark pipe, and turns to whoever comes
            O("Head", (near ? 0f : 4f * Mathf.Sin(t * .35f)) + Talk(t, 2.6f));
            if (near) P("Head", 3f);
            if (Speaking) { P("Arm_R_Upper", 18f); P("Arm_R_Hand", 10f); O("Arm_R_Upper", 4f * Mathf.Sin(t * 2.6f)); }

            switch (CurrentEmotion)
            {
                case Emotion.Firm: P("Head", 3f); P("Arm_L_Upper", -6f); P("Shoulder_L", 0f, 0f, .006f); P("Shoulder_R", 0f, 0f, .006f); break;
                case Emotion.Worry:
                    // danger: a guarded half-crouch, the near arm up, the cape drawn in
                    P("Head", -5f); P("Arm_R_Upper", 34f); P("Arm_R_Hand", 26f); P("Cape", -9f);
                    P("Leg_L_Upper", -5f); P("Leg_R_Upper", 5f);
                    break;
                case Emotion.Sad: P("Head", -8f); P("Arm_R_Upper", 3f); P("Arm_L_Upper", -3f); break;
                case Emotion.Joy: P("Head", 5f); P("Arm_R_Upper", 20f); break;
            }
            if (CurrentGesture == Gesture.Point) { P("Arm_R_Upper", 70f); P("Arm_R_Hand", 14f); P("Head", 4f); }
            if (Protective || CurrentGesture == Gesture.Protect)
            {
                // shielding the others: cape and far arm open across them, the stance widens
                P("Arm_L_Upper", 58f); P("Arm_L_Hand", 18f); P("Cape", 24f); P("Arm_R_Upper", 28f); P("Arm_R_Hand", 20f);
                P("Leg_L_Upper", -6f); P("Leg_R_Upper", 6f); P("Head", -3f);
            }
            PulseGlow(t, 1.9f, .2f);
        }

        // ---------------------------------------------------------------- Sira: the memory keeper, always floating
        private float PoseSira(float t, float dt)
        {
            lift = (.1f + .055f * Mathf.Sin(t * 1.1f)) * height;
            float rise = liftVel / Mathf.Max(.1f, height);                   // the veils trail the float
            // three veils, each at its own pace, never in step (asymmetric)
            O("Veil_L", 4f * Mathf.Sin(t * .9f) + 2.5f * Mathf.Sin(t * 1.7f + 1f) + 18f * rise);
            O("Veil_Mid", 2.4f * Mathf.Sin(t * .72f + 2f) + 9f * rise);
            O("Veil_R", -5f * Mathf.Sin(t * 1.13f + .5f) - 1.5f * Mathf.Sin(t * 2.3f) - 15f * rise);
            float pulse = 1f + .012f * Mathf.Sin(t * 2f);
            S("Torso", pulse, pulse);
            O("Arm_L", 3f * Mathf.Sin(t * .8f));
            O("Hand_L", 4f * Mathf.Sin(t * .8f - .7f));
            O("Arm_R", -3f * Mathf.Sin(t * .8f + .4f));
            O("Hand_R", -4f * Mathf.Sin(t * .8f - .3f));
            O("Neck_Petal", 2f * Mathf.Sin(t * .45f));
            O("Head", 1.5f * Mathf.Sin(t * .45f - .6f) + Talk(t, 2.2f));
            if (Speaking) { P("Arm_R", 16f); P("Hand_R", 12f); O("Hand_R", 5f * Mathf.Sin(t * 2.4f)); }

            switch (CurrentEmotion)
            {
                case Emotion.Sad: P("Head", -8f); P("Veil_L", -6f); P("Veil_R", 6f); P("Arm_R", -4f); P("Arm_L", 4f); break;
                case Emotion.Worry: P("Arm_R", 24f); P("Arm_L", 28f); P("Hand_R", 18f); P("Hand_L", 20f); P("Head", -3f); break;
                case Emotion.Curious: P("Head", 8f); P("Arm_R", 10f); break;
                case Emotion.Serene: P("Head", 3f); break;
                case Emotion.Joy: P("Arm_R", 28f); P("Arm_L", -14f); P("Veil_L", 6f); P("Veil_R", -6f); break;
            }
            bool memory = CurrentGesture == Gesture.Memory || CurrentEmotion == Emotion.Memory;
            if (memory)
            {
                // recalling: both hands lift as if holding a light, the veils open, the head rises toward it
                P("Arm_R", 34f); P("Hand_R", 20f); P("Arm_L", 26f); P("Hand_L", 16f);
                P("Veil_L", 12f); P("Veil_R", -10f); P("Head", 6f);
            }
            if (motes != null)
            {
                var hand = B("Hand_R").t;
                Vector3 at = hand != null ? transform.InverseTransformPoint(hand.position) + new Vector3(.05f, .12f, 0f) * height : new Vector3(0f, .6f * height, 0f);
                for (int i = 0; i < motes.Length; i++)
                {
                    var m = motes[i];
                    float a = memory ? Mathf.Clamp01(m.color.a + dt * .8f) : Mathf.Clamp01(m.color.a - dt * 1.2f);
                    m.gameObject.SetActive(a > 0f);
                    if (a <= 0f) { m.color = new Color(m.color.r, m.color.g, m.color.b, 0f); continue; }
                    float u = Mathf.Repeat(t * .35f + i * .25f, 1f);
                    m.transform.localPosition = at + new Vector3(Mathf.Sin(t * 1.3f + i * 1.7f) * .09f, u * .32f, 0f) * height;
                    m.color = new Color(m.color.r, m.color.g, m.color.b, a * Mathf.Sin(u * Mathf.PI) * .85f);
                }
            }
            PulseGlow(t, 2f, .35f);
            return 0f;
        }

        // ---------------------------------------------------------------- Orven: the elder, slow and warm
        private void PoseOrven(float t)
        {
            bool tired = CurrentEmotion == Emotion.Tired;
            float tt = t * (tired ? .6f : 1f);
            float br = Mathf.Sin(tt * 1.1f);
            // deep breaths: the head (and beard) lags the chest; the four cloak leaves breathe out of step
            O("Head_Beard", 1.3f * Mathf.Sin(tt * 1.1f - .6f) + Talk(t * .8f, 2.4f), 0f, .005f * br);
            O("Cloak_L", 1.8f * Mathf.Sin(tt * 1.1f));
            O("Cloak_MidL", 1.3f * Mathf.Sin(tt * 1.1f + .7f));
            O("Cloak_MidR", -1.3f * Mathf.Sin(tt * 1.1f + 1.4f));
            O("Cloak_R", -1.8f * Mathf.Sin(tt * 1.1f + 2.1f));
            O("Belt_Scrolls", 1f * Mathf.Sin(tt * 1.1f + 1f));
            O("Arm_L", -1.8f * br);
            O("Arm_R", 1.8f * br);
            O("Antenna_L", 4f * Mathf.Sin(tt * 1.4f) - 2f * Mathf.Sin(tt * 1.1f - .6f));
            O("Antenna_R", 4f * Mathf.Sin(tt * 1.4f + .9f) - 2f * Mathf.Sin(tt * 1.1f - .6f));
            if (Speaking) { P("Arm_R", 24f); O("Arm_R", 9f * Mathf.Sin(t * 2.2f)); }
            switch (CurrentEmotion)
            {
                case Emotion.Explain: P("Arm_R", 16f); P("Arm_L", 12f); O("Arm_L", 4f * Mathf.Sin(t * 2.2f + 1.5f)); P("Head_Beard", 2f); break;
                case Emotion.Worry: P("Head_Beard", -4f); P("Arm_L", 15f); P("Arm_R", 15f); break;
                case Emotion.Joy: P("Head_Beard", 5f); P("Arm_R", 18f); break;
                case Emotion.Serene: P("Head_Beard", 2f); break;
                case Emotion.Tired: P("Head_Beard", -6f, 0f, -.01f); P("Antenna_L", 10f); P("Antenna_R", -10f); break;
            }
            PulseGlow(t * .6f, 1.1f, .2f);
        }

        // ---------------------------------------------------------------- the city: a floating cell with fins
        private float PoseCitizen(float t)
        {
            string b = Behaviour;
            bool patient = b == "patient" || b == "sleeper";
            bool child = b == "child";
            float rate = b == "sleeper" ? .55f : patient ? .75f : child ? 1.35f : 1f;
            float tt = t * rate;
            float s = stride, ph = walkPhase;
            // hover a hand above the floor (the sick rest on it), bobbing; a porter strains with its load
            lift = patient ? .004f * height * (1f + Mathf.Sin(tt * 1.2f))
                           : (.06f + .035f * Mathf.Sin(tt * 2.2f) + (child ? .05f * Mathf.Max(0f, Mathf.Sin(tt * 3.4f)) : 0f)) * height;
            squash += patient ? .025f * Mathf.Sin(tt * 1.2f) : .02f * Mathf.Sin(tt * 2.2f + 1f);
            O("Fin_L", 9f * Mathf.Sin(tt * 2.2f) + 20f * s * Mathf.Sin(ph));
            O("Fin_R", -9f * Mathf.Sin(tt * 2.2f + .5f) - 20f * s * Mathf.Sin(ph));
            O("Arm_L", 6f * Mathf.Sin(tt * 2.2f + 1f) - 12f * s * Mathf.Sin(ph));
            O("Arm_R", -6f * Mathf.Sin(tt * 2.2f + 1.4f) + 12f * s * Mathf.Sin(ph));
            O("Antenna_L", 7f * Mathf.Sin(tt * 2.8f) + 9f * s * Mathf.Sin(ph * 2f) + Talk(t * 1.2f, 6f));
            O("Antenna_R", 7f * Mathf.Sin(tt * 2.8f + .9f) + 9f * s * Mathf.Sin(ph * 2f + .5f) + Talk(t * 1.2f, 6f));
            if (near && !patient) { P("Antenna_L", -6f); P("Antenna_R", 6f); }   // perks up
            float lean = -6f * s;
            switch (b)
            {
                case "porter":
                    // both hands on the harness, leaning into the load
                    P("Arm_R", 26f); P("Arm_L", -14f); lean -= 4f * s; lift *= .8f;
                    break;
                case "weaver":
                    // working filaments: the hands turn in small alternate circles
                    O("Arm_R", 16f * Mathf.Sin(t * 3.6f)); O("Arm_L", 16f * Mathf.Sin(t * 3.6f + Mathf.PI));
                    break;
                case "merchant":
                {
                    // every few seconds (and while talking) it offers a nodule with the near hand
                    float c = Mathf.Repeat(t, 6.5f);
                    float offer = Speaking ? 1f : c > 4.8f ? Mathf.Sin((c - 4.8f) / 1.7f * Mathf.PI) : 0f;
                    O("Arm_R", 42f * offer);
                    lean -= 3f * offer;
                    break;
                }
                case "family":
                    P("Arm_R", 14f); lean -= 3f;   // turned protectively toward the little one
                    break;
                case "child":
                    O("Arm_R", 10f * Mathf.Sin(t * 4.4f)); O("Arm_L", -10f * Mathf.Sin(t * 4.4f));
                    break;
                case "patient":
                case "sleeper":
                    P("Antenna_L", b == "sleeper" ? 28f : 18f); P("Antenna_R", b == "sleeper" ? -28f : -18f);
                    P("Arm_L", -8f); P("Arm_R", 8f);
                    lean += b == "sleeper" ? 9f : 3f;
                    break;
                case "refugee":
                    // huddled in the shawl, a small shiver, glancing back now and then
                    P("Arm_R", 22f); P("Arm_L", 18f); P("Antenna_L", 10f); P("Antenna_R", -10f);
                    O("Face_Neutral", 0f, .0035f * Mathf.Sin(t * 31f));
                    lean += 4f * Mathf.Max(0f, Mathf.Sin(t * .5f)) - 2f;
                    break;
            }
            if (Speaking) { P("Arm_R", 30f); O("Arm_R", 10f * Mathf.Sin(t * 6f)); }
            else if (Listening) { P("Antenna_L", -4f); P("Antenna_R", 4f); }
            return lean;
        }

        // ---------------------------------------------------------------- the healers / carers: a jelly bell
        private float PoseHealer(float t, float dt)
        {
            bool carer = Behaviour == "carer";
            // jellyfish pulse: a quick contraction, then a long glide (about the base)
            float c = Mathf.Repeat(t / 1.7f, 1f);
            float contract = c < .25f ? Mathf.Sin(c / .25f * Mathf.PI) : 0f;
            lift = (.07f + .03f * Mathf.Sin(t * 1.1f) + .02f * contract) * height;
            squash += .035f * contract - .012f;
            for (int i = 1; i <= 4; i++)
                O("Tendril_" + i, 6f * Mathf.Sin(t * 1.8f + i * 1.1f) - 8f * contract * (i <= 2 ? 1f : -1f));
            float tend = Speaking ? 1f : .5f + .5f * Mathf.Sin(t * .5f);
            O("Hand_Tendril_R", 22f * tend + 7f * Mathf.Sin(t * 2f));
            O("Hand_Tendril_L", 10f * tend + 6f * Mathf.Sin(t * 2f + 1.2f));
            float core = 1f + .08f * Mathf.Sin(t * 3f) + .06f * contract;
            S("Core", core, core);
            O("Frill", 2f * Mathf.Sin(t * 1.6f));
            S("Frill", 1f + .025f * contract, 1f);
            blink -= dt;
            if (blink < -4f - Mathf.Repeat(phase, 2f)) blink = .14f;
            if (blink > 0f) S("Eyes", 1f, .25f);
            if (Speaking) O("Hand_Tendril_R", 10f * Mathf.Sin(t * 5f));
            PulseGlow(t, 3f, .3f);
            return carer ? -5f - 2f * Mathf.Sin(t * .6f) : 0f;   // the carer leans over the patients
        }

        // ---------------------------------------------------------------- the city guards
        private void PoseGuard(float t)
        {
            float s = stride, ph = walkPhase, br = Mathf.Sin(t * 1.5f);
            Walk(s, ph, "Leg_L_Upper", "Leg_L_Foot", "Leg_R_Upper", "Leg_R_Foot", 16f);
            lift = Mathf.Abs(Mathf.Sin(ph)) * .02f * s * height;
            O("Arm_L_Upper", -8f * s * Mathf.Sin(ph));
            O("Arm_R_Upper", 8f * s * Mathf.Sin(ph));
            O("Shoulder_L", 0f, 0f, .003f * br);
            O("Shoulder_R", 0f, 0f, .003f * br);
            O("Head_Dome", (near ? 0f : 3.5f * Mathf.Sin(t * .4f)) + Talk(t, 2.2f), 0f, .003f * br);
            O("Back_Plates", 1.4f * Mathf.Sin(t * .9f));
            O("Arm_L_Claw", 3f * Mathf.Sin(t * 1.5f + 1f));
            O("Arm_R_Claw", -3f * Mathf.Sin(t * 1.5f + 1.6f));
            if (near) { P("Head_Dome", 3f); P("Arm_R_Upper", 6f); P("Shoulder_L", 0f, 0f, .004f); P("Shoulder_R", 0f, 0f, .004f); }   // straightens up
            if (Speaking) { P("Arm_R_Upper", 20f); P("Arm_R_Claw", 12f); }
        }

        private void Walk(float s, float ph, string upperL, string lowerL, string upperR, string lowerR, float swing)
        {
            if (s <= .01f) return;
            O(upperL, swing * s * Mathf.Sin(ph));
            O(upperR, -swing * s * Mathf.Sin(ph));
            O(lowerL, -14f * s * Mathf.Max(0f, Mathf.Sin(ph + 1.2f)));
            O(lowerR, -14f * s * Mathf.Max(0f, Mathf.Sin(ph + 1.2f + Mathf.PI)));
        }

        private void PulseGlow(float t, float speed, float amount)
        {
            if (glow == null) return;
            float talk = Speaking ? .25f : 0f;
            glow.intensity = glowBase * (1f + amount * Mathf.Sin(t * speed) + talk);
        }
    }
}
