using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// The articulated body of the Raíz Enferma (Act II, 2026-12-06), from Codex's package
    /// (09_docs/Enemies_Act2_Redesign → Resources/Enemies/act2_rig/a2_root, prepare_act2_enemy_rigs.py). Codex's stalk
    /// segments are hollow curved tubes: stacked as rigid pieces they showed their open mouths and broke at every bend.
    /// The stalk is therefore one continuous skinned strip (its texture is a segment unrolled along its centre line) bent
    /// by five joints whose bends are spread along it, so every curve is continuous, the thickness tapers smoothly and
    /// nothing telescopes: the stalk slides out of its anchored base and back in. Base, horn, warning bud, membranes,
    /// fissures, impact flash and withered fragment are Codex's own pieces riding on it. Purely visual:
    /// <see cref="DiseasedRoot2D"/> keeps its states, timings, trigger, damage lane and purification and drives this.
    /// </summary>
    public sealed class DiseasedRootRig2D : MonoBehaviour
    {
        public const string RigId = "a2_root";
        private const int Rows = 32;
        /// <summary>Where the joints sit along the stalk (0 base .. 1 tip), and how far each bend spreads.</summary>
        private static readonly float[] JointAt = { .08f, .3f, .52f, .72f, .92f };
        private const float Spread = .2f;
        public static readonly string[] JointNames = { "Segmento_Proximal", "Segmento_Medio_A", "Segmento_Medio_B", "Segmento_Distal", "Punta" };
        // bends (degrees, + leans toward the facing side) of each pose
        private static readonly float[] RestShape = { 3f, 9f, -12f, 10f, -5f };
        private static readonly float[] Coiled = { -4f, -12f, -16f, -18f, -20f };
        private static readonly float[] Strike = { 4f, 8f, 10f, 12f, 16f };
        private static readonly float[] Withered = { 12f, 20f, 26f, 22f, 18f };

        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static Texture2D stalkTex, stalkNormal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            sprites.Clear();
            stalkTex = stalkNormal = null;
        }

        private static string Folder => EnemyRig2D.PathOf(RigId) + RigId + "/";

        public static bool Available => EnemyRig2D.Available(RigId) && Resources.Load<Texture2D>(Folder + "Tallo_Continuo") != null;

        private sealed class Piece
        {
            public Transform t;
            public SpriteRenderer r;
            public float alpha = 1f, alphaTarget = 1f;
        }

        private EnemyRigDef2D def;
        private readonly Dictionary<string, EnemyRigPart2D> parts = new Dictionary<string, EnemyRigPart2D>();
        private readonly List<Piece> pieces = new List<Piece>();
        private Piece baseP, horn, bud, membL, membR, fissures, impact, fragment;
        private float H, length, halfBase, halfTip, y0;
        private Mesh mesh;
        private MeshRenderer stalk;
        private Vector3[] verts;
        private Vector4[] tangents;
        private Color32[] colors;
        private readonly float[] rowTheta = new float[Rows], rowHalf = new float[Rows];
        private readonly Vector2[] rowPos = new Vector2[Rows];
        private readonly float[] bend = new float[5];
        private float phase, impactT = 9f, tint = 1f, flash;
        private DiseasedRootState2D lastState;
        private Color32 rowColor = new Color32(255, 255, 255, 255);

        /// <summary>The current bend of each joint (degrees), the extension it shows (0..1) and its withered state.</summary>
        public IReadOnlyList<float> Bends => bend;
        public float Extension { get; private set; }
        public bool IsWithered { get; private set; }
        /// <summary>Largest change of direction between two neighbouring rows of the stalk (degrees): continuity.</summary>
        public float MaxRowTurn { get; private set; }
        /// <summary>Largest ratio of thickness between two neighbouring visible rows: no abrupt thickness change.</summary>
        public float MaxWidthStep { get; private set; }
        /// <summary>The horn's tip (world), the warning bud (world) and the top of the visible stalk above the floor.</summary>
        public Vector3 HornPosition => horn.t.position;
        public Vector3 BudPosition => bud.t.position;
        public float StalkTop { get; private set; }
        public bool ImpactShown => impact.alpha > .3f;
        public int PieceCount => pieces.Count + 1;
        public MeshRenderer StalkRenderer => stalk;
        public IEnumerable<SpriteRenderer> Renderers { get { foreach (var p in pieces) yield return p.r; } }

        public static DiseasedRootRig2D Create(Transform parent, int facing, float reach, Material material, int order)
        {
            if (!Available) return null;
            var go = new GameObject("Rig (" + RigId + ")");
            go.transform.SetParent(parent, false);
            // Codex's art faces right: the root leans toward its facing side
            go.transform.localScale = new Vector3(facing < 0 ? -1f : 1f, 1f, 1f);
            var group = go.AddComponent<SortingGroup>();
            group.sortingOrder = order;
            var rig = go.AddComponent<DiseasedRootRig2D>();
            rig.Build(reach, material);
            return rig;
        }

        private Sprite SpriteOf(EnemyRigPart2D p, Vector2? pivot = null)
        {
            float worldH = p.h * H;
            string key = p.id + "@" + Mathf.RoundToInt(worldH * 1000f);
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>(Folder + p.id);
            if (tex == null) return null;
            var normal = Resources.Load<Texture2D>(Folder + p.id + "_n");
            var secondary = normal != null ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } } : Array.Empty<SecondarySpriteTexture>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot ?? new Vector2(p.pivotX, p.pivotY), tex.height / Mathf.Max(.01f, worldH), 0,
                SpriteMeshType.FullRect, Vector4.zero, false, secondary);
            s.name = RigId + " " + p.id;
            sprites[key] = s;
            return s;
        }

        private Piece Add(string id, Transform parent, Vector3 local, int order, Material material, float rot = 0f)
        {
            if (!parts.TryGetValue(id, out var p)) return new Piece { t = new GameObject(id).transform };
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            var piece = new Piece { t = go.transform, r = go.AddComponent<SpriteRenderer>() };
            piece.r.sprite = SpriteOf(p);
            if (material != null) piece.r.sharedMaterial = material;
            piece.r.sortingOrder = order;
            pieces.Add(piece);
            return piece;
        }

        private void Build(float reach, Material material)
        {
            def = EnemyRig2D.Def(RigId);
            foreach (var p in def.parts) parts[p.id] = p;
            H = reach;
            length = .74f * H;
            y0 = .04f * H;
            halfBase = .072f * H;                                                   // close to Codex's tube thickness
            halfTip = .04f * H;
            phase = UnityEngine.Random.Range(0f, 20f);
            Vector2 At(string id) => parts.TryGetValue(id, out var q) ? new Vector2(q.x, q.y) * H : Vector2.zero;
            // the anchored base (in front: the stalk slides out of it), the stalk, the horn on its end
            baseP = Add("Base_Anclada", transform, new Vector3(0f, At("Base_Anclada").y, 0f), 10, material);
            BuildStalk(material);
            // the horn: its mouth's centre on the stalk's end, turned so the stalk enters the mouth from below
            horn = Add("Punta", transform, Vector3.zero, 8, material);
            Vector2 hornAt = At("Punta");
            bud = Add("Brote_Advertencia", horn.t, At("Brote_Advertencia") - hornAt, 12, material, -90f);
            impact = Add("Destello_Impacto", horn.t, At("Destello_Impacto") - hornAt, 20, material);
            membL = Add("Membrana_Izq", transform, Vector3.zero, -3, material);
            membR = Add("Membrana_Der", transform, Vector3.zero, 9, material);
            // the diseased fissures glow on the anchored base where the stalk leaves it (on the thin stalk they overhung)
            fissures = Add("Fisuras_Enfermas", transform, new Vector3(0f, .12f * H, 0f), 11, material);
            fissures.t.localScale = new Vector3(.6f, .6f, 1f);
            fragment = Add("Fragmento_Tejido", transform, At("Fragmento_Tejido"), 19, material);
            impact.alpha = impact.alphaTarget = 0f;
            fragment.alpha = fragment.alphaTarget = 0f;
            for (int j = 0; j < bend.Length; j++) bend[j] = RestShape[j];
            Pose(0f, .18f);
            ApplyColors();
        }

        private void BuildStalk(Material material)
        {
            if (stalkTex == null)
            {
                stalkTex = Resources.Load<Texture2D>(Folder + "Tallo_Continuo");
                stalkNormal = Resources.Load<Texture2D>(Folder + "Tallo_Continuo_n");
            }
            var go = new GameObject("Tallo (continuo)");
            go.transform.SetParent(transform, false);
            var filter = go.AddComponent<MeshFilter>();
            stalk = go.AddComponent<MeshRenderer>();
            stalk.sharedMaterial = material;
            stalk.sortingOrder = 5;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", stalkTex);
            if (stalkNormal != null) block.SetTexture("_NormalMap", stalkNormal);
            stalk.SetPropertyBlock(block);
            int count = Rows * 3;
            verts = new Vector3[count];
            tangents = new Vector4[count];
            colors = new Color32[count];
            var uvs = new Vector2[count];
            var normals = new Vector3[count];
            for (int i = 0; i < Rows; i++)
                for (int c = 0; c < 3; c++)
                {
                    int k = i * 3 + c;
                    uvs[k] = new Vector2(c * .5f, (float)i / (Rows - 1));
                    normals[k] = new Vector3(0f, 0f, -1f);
                    colors[k] = rowColor;
                }
            var tris = new int[(Rows - 1) * 12];
            int t = 0;
            for (int i = 0; i < Rows - 1; i++)
                for (int c = 0; c < 2; c++)
                {
                    int a = i * 3 + c, b = a + 3;
                    tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                }
            mesh = new Mesh { name = "Raíz Enferma stalk" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.colors32 = colors;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(0f, H * .5f, 0f), new Vector3(H * 2f, H * 2f, 1f));
            filter.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>
        /// One frame, from the hazard's own state: rest sways; the warning coils the stalk back (contraction and
        /// anticipation) and swells the bud; the eruption whips it up and toward the lane, bend by bend from the base to the
        /// tip (extension); the hold keeps it lashed forward, trembling (attack, impact flash at the horn); the retraction
        /// lets it fall back with the tip lagging (recovery).
        /// </summary>
        public void Drive(float dt, DiseasedRootState2D state, float stateTime, float extension)
        {
            if (IsWithered || dt <= 0f) return;
            float t = Time.time + phase;
            float rate = 14f;
            for (int j = 0; j < bend.Length; j++)
            {
                float sway = (2.5f + 1.2f * j) * Mathf.Sin(t * 1.3f - j * .9f);
                float target;
                switch (state)
                {
                    case DiseasedRootState2D.Warn:
                    {
                        float u = Smooth(stateTime / DiseasedRoot2D.WarnSeconds);
                        target = Mathf.Lerp(RestShape[j] + sway, Coiled[j], u) + 2f * u * Mathf.Sin(t * 38f + j);
                        break;
                    }
                    case DiseasedRootState2D.Erupt:
                    {
                        float u = stateTime / DiseasedRoot2D.RiseSeconds;
                        target = Mathf.Lerp(Coiled[j], Strike[j], Smooth(u * 1.6f - j * .15f));
                        rate = 45f;
                        break;
                    }
                    case DiseasedRootState2D.Hold:
                        target = Strike[j] + (1.5f + .6f * j) * Mathf.Sin(t * 18f - j * .8f);
                        rate = 30f;
                        break;
                    case DiseasedRootState2D.Retract:
                    {
                        float u = stateTime / DiseasedRoot2D.RetractSeconds;
                        target = Mathf.Lerp(Strike[j], RestShape[j], Smooth(u * 1.5f - (4 - j) * .12f));
                        rate = 20f;
                        break;
                    }
                    default:
                        target = RestShape[j] + sway;
                        break;
                }
                bend[j] = Mathf.Lerp(bend[j], target, 1f - Mathf.Exp(-dt * rate));
            }
            // the bud swells in the warning; the impact flashes as the eruption ends
            float warnU = state == DiseasedRootState2D.Warn ? Mathf.Clamp01(stateTime / DiseasedRoot2D.WarnSeconds) : 0f;
            float budScale = 1f + .35f * warnU * (.7f + .3f * Mathf.Sin(t * (10f + 14f * warnU))) + .04f * Mathf.Sin(t * 2.4f);
            bud.t.localScale = new Vector3(budScale, budScale, 1f);
            if (state == DiseasedRootState2D.Hold && lastState != DiseasedRootState2D.Hold) impactT = 0f;
            lastState = state;
            fissures.alpha = Mathf.Clamp01(.72f + .18f * Mathf.Sin(t * 2.2f) + .25f * warnU);
            impactT += dt;
            impact.alphaTarget = impact.alpha = impactT < .22f ? 1f - impactT / .22f : 0f;
            float s = 1f + impactT * 2.5f;
            impact.t.localScale = new Vector3(s, s, 1f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            // off camera the hazard keeps working (DiseasedRoot2D), its body keeps its last pose
            if (!ViewCull2D.InView(transform.position + Vector3.up * H * .5f, H)) return;
            Pose(t, extension);
            ApplyColors();
        }

        /// <summary>A sword cut lands on the stalk: a short pale flash.</summary>
        public void Flash() => flash = 1f;

        /// <summary>Kael's Corte purificador: the root withers for good (bent over, grey, a dead fragment on the floor).</summary>
        public void Wither(float extension)
        {
            IsWithered = true;
            for (int j = 0; j < bend.Length; j++) bend[j] = Withered[j];
            bud.t.localScale = new Vector3(.8f, .8f, 1f);
            impact.alpha = impact.alphaTarget = 0f;
            fragment.alpha = fragment.alphaTarget = 1f;
            tint = .55f;
            Pose(0f, Mathf.Max(extension, .3f));
            ApplyColors();
        }

        private float Theta(float m)
        {
            float th = 0f;
            for (int j = 0; j < bend.Length; j++) th += bend[j] * Smooth((m - JointAt[j]) / Spread + .5f);
            return th;
        }

        private void Pose(float t, float extension)
        {
            Extension = extension;
            // the stalk slides out of the base: the hidden length stays collapsed inside it (never below the floor)
            float hidden = (1f - Mathf.Clamp01(extension)) * length;
            Vector2 p0 = new Vector2(0f, y0);
            Vector2 prev = p0;
            float prevS = 0f, prevTh = 0f, prevHalf = 0f;
            bool started = false;
            MaxRowTurn = 0f;
            MaxWidthStep = 1f;
            for (int i = 0; i < Rows; i++)
            {
                float v = (float)i / (Rows - 1);
                float s = v * length - hidden;
                float th = Theta(v);
                float half = Mathf.Lerp(halfBase, halfTip, Smooth(v)) * 1.14f;
                Vector2 pos;
                if (s <= 0f) pos = p0;
                else if (!started) { pos = p0 + Dir(th) * s; started = true; }
                else
                {
                    pos = prev + Dir((prevTh + th) * .5f) * (s - prevS);
                    MaxRowTurn = Mathf.Max(MaxRowTurn, Mathf.Abs(th - prevTh));
                    MaxWidthStep = Mathf.Max(MaxWidthStep, Mathf.Max(half / prevHalf, prevHalf / half));
                }
                if (s > 0f) { prev = pos; prevS = s; }
                prevTh = th;
                prevHalf = half;
                rowPos[i] = pos;
                rowTheta[i] = th;
                rowHalf[i] = s > 0f ? half : 0f;
                float r = th * Mathf.Deg2Rad;
                Vector2 n = new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
                for (int c = 0; c < 3; c++)
                {
                    verts[i * 3 + c] = pos + n * (rowHalf[i] * (c - 1));
                    tangents[i * 3 + c] = new Vector4(n.x, n.y, 0f, -1f);
                }
            }
            StalkTop = rowPos[Rows - 1].y;
            mesh.vertices = verts;
            mesh.tangents = tangents;
            // the horn on the stalk's end, turned with it; the membranes and fissures ride on their places of the stalk
            float topTh = rowTheta[Rows - 1];
            horn.t.localPosition = rowPos[Rows - 1];
            horn.t.localRotation = Quaternion.Euler(0f, 0f, 90f - topTh + 4f * Mathf.Sin(t * 1.7f));
            Ride(membL, .48f, -1f, 18f + 7f * Mathf.Sin(t * 2.1f));
            Ride(membR, .64f, 1f, -14f - 6f * Mathf.Sin(t * 1.8f + 1.1f));
        }

        private static Vector2 Dir(float thetaDeg)
        {
            float r = thetaDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        /// <summary>A piece fixed on the stalk at a fraction of its length (side -1 left, +1 right), hidden while that place is underground.</summary>
        private void Ride(Piece piece, float at, float side, float flutter)
        {
            if (piece.r == null) return;
            float f = at * (Rows - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Rows - 2);
            float w = f - i;
            Vector2 pos = Vector2.Lerp(rowPos[i], rowPos[i + 1], w);
            float th = Mathf.Lerp(rowTheta[i], rowTheta[i + 1], w);
            float half = Mathf.Lerp(rowHalf[i], rowHalf[i + 1], w);
            float r = th * Mathf.Deg2Rad;
            Vector2 n = new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
            piece.t.localPosition = pos + n * (half * .55f * side);
            piece.t.localRotation = Quaternion.Euler(0f, 0f, -th + flutter);
            piece.alphaTarget = half > 0f && pos.y > y0 + .12f * H ? 1f : 0f;
            piece.alpha = Mathf.MoveTowards(piece.alpha, piece.alphaTarget, .2f);
        }

        private void ApplyColors()
        {
            float k = tint;
            var c = new Color(Mathf.Lerp(k, 1.35f, flash), Mathf.Lerp(k * (IsWithered ? .92f : 1f), 1.3f, flash), Mathf.Lerp(k, 1.3f, flash), 1f);
            var c32 = (Color32)new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
            if (c32.r != rowColor.r || c32.g != rowColor.g || c32.b != rowColor.b)
            {
                rowColor = c32;
                for (int i = 0; i < colors.Length; i++) colors[i] = rowColor;
                mesh.colors32 = colors;
            }
            foreach (var p in pieces)
            {
                var pc = new Color(c.r, c.g, c.b, p.alpha);
                if (p.r.color != pc) p.r.color = pc;
                bool on = p.alpha > .01f;
                if (p.r.enabled != on) p.r.enabled = on;
            }
        }
    }
}
