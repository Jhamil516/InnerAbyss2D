using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>One tentacle definition (Visual-local units of the source art, art facing left).</summary>
    public struct TentacleDef2D
    {
        public Vector2 Root;
        public float Length;
        public bool Back;   // back row: drawn behind and slightly darker (depth)
    }

    /// <summary>
    /// Articulated tentacles for the Floating Parasite: rope chains simulated with Verlet integration in
    /// world space, pinned to the bell, rendered as tapered strips with the original stroke colours and
    /// green tips. They trail behind the body, sway while swimming, curl up during the dive wind-up,
    /// flail when hit and fade with the death. Replaces the old single-sprite tentacles (the bell is
    /// a separate warp mesh), so the design stays the same while the motion becomes physical.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParasiteTentacles2D : MonoBehaviour
    {
        private const int Nodes = 9;
        private const int Iterations = 6;
        private static readonly Color Stroke = new Color(179 / 255f, 117 / 255f, 212 / 255f, 1f);
        private static readonly Color TipColor = new Color(118 / 255f, 249 / 255f, 197 / 255f, 1f);
        private static Texture2D tipTexture;

        private sealed class Rope
        {
            public TentacleDef2D Def;
            public Vector2[] P = new Vector2[Nodes], Prev = new Vector2[Nodes];
            public float Segment, Phase;
            public Mesh Mesh;
            public Vector3[] Verts = new Vector3[Nodes * 2];
            public Color32[] Colors = new Color32[Nodes * 2];
            public MeshRenderer Renderer;
            public GameObject Root;
            public Transform Tip;
            public SpriteRenderer TipRenderer;
        }

        private readonly List<Rope> ropes = new List<Rope>();
        private Transform visual;
        private IAnimatedEnemy2D source;
        private CombatHealth2D health;
        private Vector2 lastBody;
        private float fade = 1f, flail, lastFacingSign;

        public int Count => ropes.Count;
        /// <summary>World position of a tentacle tip (tests / VFX).</summary>
        public Vector2 TipPosition(int i) => ropes[i].P[Nodes - 1];
        /// <summary>World position where a tentacle grows from the bell.</summary>
        public Vector2 RootPosition(int i) => ropes[i].P[0];

        public static ParasiteTentacles2D Attach(GameObject owner, Transform visual, IAnimatedEnemy2D source,
            IList<TentacleDef2D> defs, Material material, int sortingLayer, int bellOrder)
        {
            var t = owner.AddComponent<ParasiteTentacles2D>();
            t.visual = visual;
            t.source = source;
            t.health = owner.GetComponent<CombatHealth2D>();
            if (t.health != null) t.health.Damaged += (_, _, _) => t.flail = 1f;
            for (int i = 0; i < defs.Count; i++) t.ropes.Add(t.BuildRope(defs[i], i, material, sortingLayer, bellOrder));
            t.lastBody = owner.transform.position;
            return t;
        }

        private Rope BuildRope(TentacleDef2D def, int index, Material material, int layer, int bellOrder)
        {
            var rope = new Rope { Def = def, Segment = def.Length / (Nodes - 1), Phase = index * 1.37f };
            Vector2 root = visual.TransformPoint(def.Root);
            for (int i = 0; i < Nodes; i++) rope.P[i] = rope.Prev[i] = root + Vector2.down * rope.Segment * i;

            // Unparented at the origin: vertices are written in world space (a parented strip would be
            // moved twice). Destroyed together with the enemy in OnDestroy.
            var go = new GameObject($"{name} - tentacle {index}");
            go.transform.position = Vector3.zero;
            rope.Root = go;
            var filter = go.AddComponent<MeshFilter>();
            rope.Renderer = go.AddComponent<MeshRenderer>();
            rope.Renderer.sharedMaterial = material;
            rope.Renderer.sortingLayerID = layer;
            rope.Renderer.sortingOrder = bellOrder - (def.Back ? 2 : 1);
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", Texture2D.whiteTexture);
            rope.Renderer.SetPropertyBlock(block);

            rope.Mesh = new Mesh { name = "Tentacle" };
            rope.Mesh.MarkDynamic();
            var uv = new Vector2[Nodes * 2];
            var normals = new Vector3[Nodes * 2];
            var tangents = new Vector4[Nodes * 2];
            var tris = new List<int>();
            for (int i = 0; i < Nodes; i++)
            {
                uv[i * 2] = new Vector2(0f, i / (Nodes - 1f));
                uv[i * 2 + 1] = new Vector2(1f, i / (Nodes - 1f));
                normals[i * 2] = normals[i * 2 + 1] = new Vector3(0f, 0f, -1f);
                tangents[i * 2] = tangents[i * 2 + 1] = new Vector4(1f, 0f, 0f, -1f);
                if (i < Nodes - 1)
                {
                    int a = i * 2;
                    tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
            rope.Mesh.vertices = rope.Verts;
            rope.Mesh.uv = uv;
            rope.Mesh.normals = normals;
            rope.Mesh.tangents = tangents;
            rope.Mesh.SetTriangles(tris, 0);
            filter.sharedMesh = rope.Mesh;

            var tip = new GameObject("Tip");
            tip.transform.SetParent(go.transform, false);
            rope.Tip = tip.transform;
            rope.TipRenderer = tip.AddComponent<SpriteRenderer>();
            rope.TipRenderer.sprite = TipSprite();
            rope.TipRenderer.sharedMaterial = material;
            rope.TipRenderer.sortingLayerID = layer;
            rope.TipRenderer.sortingOrder = rope.Renderer.sortingOrder;
            tip.transform.localScale = Vector3.one * .055f / Mathf.Max(.001f, rope.TipRenderer.sprite.bounds.size.x);
            return rope;
        }

        private static Sprite TipSprite()
        {
            if (tipTexture == null)
            {
                const int n = 32;
                tipTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Tentacle tip", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                        tipTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f)));
                    }
                tipTexture.Apply();
            }
            return Sprite.Create(tipTexture, new Rect(0, 0, tipTexture.width, tipTexture.height), new Vector2(.5f, .5f), 100f);
        }

        private void OnDestroy()
        {
            foreach (var r in ropes)
            {
                if (r.Mesh != null) Destroy(r.Mesh);
                if (r.Root != null) Destroy(r.Root);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || visual == null) return;
            dt = Mathf.Min(dt, 1f / 30f);
            string state = source?.AnimationState ?? "idle";
            bool dead = state == "dead";
            fade = dead ? Mathf.MoveTowards(fade, 0f, dt * 1.4f) : 1f;
            flail = Mathf.MoveTowards(flail, 0f, dt * 2.2f);
            bool windup = state == "windup";

            Vector2 body = transform.position;
            Vector2 bodyVel = (body - lastBody) / dt;
            lastBody = body;
            float facing = Mathf.Sign(visual.lossyScale.x) * -1f;   // art faces left: +scale = facing left
            // turning round mirrors the bell, so the roots jump to the other side in one frame; Verlet read that
            // jump as speed (jump / dt: ~25 u/s at 200 fps) and flung the tentacles out sideways. Mirror the
            // ropes with the sprite instead.
            float sign = Mathf.Sign(visual.lossyScale.x);
            if (lastFacingSign != 0f && sign != lastFacingSign)
            {
                float pivot = visual.position.x;
                foreach (var r in ropes)
                    for (int i = 0; i < Nodes; i++)
                    {
                        r.P[i].x = 2f * pivot - r.P[i].x;
                        r.Prev[i].x = 2f * pivot - r.Prev[i].x;
                    }
            }
            lastFacingSign = sign;

            foreach (var rope in ropes)
            {
                Vector2 root = visual.TransformPoint(rope.Def.Root);
                // teleport (spawn placement, respawn, scripted move): carry the whole rope along instead of
                // letting the length constraint yank the chain across the gap into a long whip
                Vector2 jump = root - rope.P[0];
                if (jump.sqrMagnitude > 1f)
                    for (int i = 0; i < Nodes; i++) { rope.P[i] += jump; rope.Prev[i] += jump; }
                rope.P[0] = rope.Prev[0] = root;
                // buoyant medium: weak gravity, viscous drag, a swimming undulation that grows toward
                // the tip and calms down when the body moves fast (the motion drags the tentacles)
                float calm = 1f - Mathf.Clamp01(bodyVel.magnitude / 6f);
                for (int i = 1; i < Nodes; i++)
                {
                    float along = i / (Nodes - 1f);
                    Vector2 velocity = (rope.P[i] - rope.Prev[i]) * (1f - Mathf.Clamp01(4.5f * dt));
                    Vector2 force = new Vector2(0f, -4.4f);
                    // each tentacle fans out from where it grows (no crossing at rest) and undulates.
                    // The swim wave runs at 1.6 rad/s, far below the tentacle's pendulum frequency
                    // (sqrt(4.4 / 0.45) ≈ 3.1 rad/s): driving it at resonance made tips swing up to the bell.
                    float spread = rope.Def.Root.x * Mathf.Sign(visual.lossyScale.x);
                    force.x += spread * 6f * along;
                    force.x += Mathf.Sin(Time.time * 1.6f + rope.Phase - along * 2.6f) * .9f * along * (.35f + calm);
                    if (windup) force += new Vector2(-facing * 1.1f, 4.6f) * along;   // gather up, ready to strike
                    if (flail > 0f) force += new Vector2(Mathf.Sin(Time.time * 37f + i + rope.Phase) * 14f, Mathf.Cos(Time.time * 29f + i) * 9f) * flail * along;
                    rope.Prev[i] = rope.P[i];
                    rope.P[i] += velocity + force * dt * dt;
                }
                for (int k = 0; k < Iterations; k++)
                {
                    rope.P[0] = root;
                    // bending stiffness: each node leans toward the straight continuation of the two
                    // before it (elastic tube), so a sharp tug never leaves a folded hairpin behind
                    for (int i = 2; i < Nodes; i++)
                    {
                        Vector2 straight = rope.P[i - 1] + (rope.P[i - 1] - rope.P[i - 2]);
                        rope.P[i] += (straight - rope.P[i]) * .06f;
                    }
                    for (int i = 0; i < Nodes - 1; i++)
                    {
                        Vector2 d = rope.P[i + 1] - rope.P[i];
                        float len = d.magnitude;
                        if (len < 1e-5f) continue;
                        Vector2 corr = d * (1f - rope.Segment / len);
                        if (i == 0) rope.P[i + 1] -= corr;
                        else { rope.P[i] += corr * .5f; rope.P[i + 1] -= corr * .5f; }
                    }
                }
                WriteMesh(rope);
            }
        }

        private void WriteMesh(Rope rope)
        {
            float shade = rope.Def.Back ? .72f : 1f;
            Color c = new Color(Stroke.r * shade, Stroke.g * shade, Stroke.b * shade, fade);
            Color32 c32 = c;
            for (int i = 0; i < Nodes; i++)
            {
                Vector2 a = rope.P[Mathf.Max(0, i - 1)], b = rope.P[Mathf.Min(Nodes - 1, i + 1)];
                Vector2 dir = (b - a).sqrMagnitude > 1e-8f ? (b - a).normalized : Vector2.down;
                Vector2 n = new Vector2(-dir.y, dir.x);
                float along = i / (Nodes - 1f);
                float half = Mathf.Lerp(.016f, .009f, along);
                rope.Verts[i * 2] = rope.P[i] - n * half;
                rope.Verts[i * 2 + 1] = rope.P[i] + n * half;
                rope.Colors[i * 2] = rope.Colors[i * 2 + 1] = c32;
            }
            rope.Mesh.vertices = rope.Verts;
            rope.Mesh.colors32 = rope.Colors;
            rope.Mesh.RecalculateBounds();
            rope.Tip.position = rope.P[Nodes - 1];
            rope.TipRenderer.color = new Color(TipColor.r * shade, TipColor.g * shade, TipColor.b * shade, fade);
        }
    }
}
