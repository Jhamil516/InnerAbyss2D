using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>One region deformer of a <see cref="WarpSprite2D"/> (normalized uv, origin bottom-left).</summary>
    public sealed class WarpDeformer2D
    {
        public string Type = "bend";        // bend | wave | inflate | shift
        public string Channel;              // channel driving the amount
        public float U0, U1 = 1f, V0, V1 = 1f, Feather = .08f;
        public float PivotU = .5f, PivotV = .5f;
        public float Frequency = 1.5f, Speed = 6f, Radius = .2f;
        public bool Vertical;               // wave: displace along X instead of Y
        public bool TipRamp = true;         // wave: amplitude grows toward U1 (or V0 when Vertical)
        public bool TipFromStart;           // wave: ramp toward U0 instead (appendages trailing behind a right-facing head)
        public float ShiftX, ShiftY;        // shift: direction scaled by channel
    }

    /// <summary>
    /// Sprite drawn as a subdivided mesh whose vertices are deformed every frame by region
    /// deformers (Spine-like mesh deformation): bending limbs/jaws, travelling waves on tentacles,
    /// breathing/inflating cores, shifting appendages. Channels are set by an animator.
    /// Uses the original sprite's material (URP 2D Sprite-Lit) so 2D lights still apply.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WarpSprite2D : MonoBehaviour
    {
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Vector3[] baseVertices, vertices;
        private Vector2[] uv01;
        private Color32[] colors;
        private Vector2 size, pivotOffset;
        private readonly List<WarpDeformer2D> deformers = new List<WarpDeformer2D>();
        private readonly Dictionary<string, float> channels = new Dictionary<string, float>();
        private Color tint = Color.white;
        private float phaseOffset;

        public MeshRenderer Renderer => meshRenderer;
        public Vector2 Size => size;
        public IList<WarpDeformer2D> Deformers => deformers;

        public bool HasNormalMap { get; private set; }

        public static WarpSprite2D Create(Transform parent, Sprite sprite, Material material, int sortingLayerId, int sortingOrder,
            int columns = 18, int rows = 12, Texture2D normalMap = null)
        {
            var go = new GameObject("Warp mesh (" + sprite.name + ")");
            go.transform.SetParent(parent, false);
            var warp = go.AddComponent<WarpSprite2D>();
            warp.Build(sprite, material, sortingLayerId, sortingOrder, Mathf.Max(2, columns), Mathf.Max(2, rows), normalMap);
            return warp;
        }

        private void Build(Sprite sprite, Material material, int sortingLayerId, int sortingOrder, int columns, int rows, Texture2D normalMap)
        {
            phaseOffset = Random.Range(0f, 6.28f);
            var filter = gameObject.AddComponent<MeshFilter>();
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingLayerID = sortingLayerId;
            meshRenderer.sortingOrder = sortingOrder;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", sprite.texture);
            if (normalMap != null)
            {
                block.SetTexture("_NormalMap", normalMap);
                HasNormalMap = true;
            }
            meshRenderer.SetPropertyBlock(block);

            Rect r = sprite.textureRect;
            float ppu = sprite.pixelsPerUnit;
            size = new Vector2(r.width / ppu, r.height / ppu);
            pivotOffset = new Vector2(sprite.pivot.x / ppu, sprite.pivot.y / ppu);
            float tw = sprite.texture.width, th = sprite.texture.height;

            int count = (columns + 1) * (rows + 1);
            baseVertices = new Vector3[count];
            vertices = new Vector3[count];
            uv01 = new Vector2[count];
            colors = new Color32[count];
            var uvs = new Vector2[count];
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    float u = (float)x / columns, v = (float)y / rows;
                    uv01[i] = new Vector2(u, v);
                    baseVertices[i] = new Vector3(u * size.x - pivotOffset.x, v * size.y - pivotOffset.y, 0f);
                    uvs[i] = new Vector2((r.x + u * r.width) / tw, (r.y + v * r.height) / th);
                    colors[i] = Color.white;
                }
            var tris = new int[columns * rows * 6];
            int t = 0;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    tris[t++] = i; tris[t++] = i + columns + 1; tris[t++] = i + 1;
                    tris[t++] = i + 1; tris[t++] = i + columns + 1; tris[t++] = i + columns + 2;
                }
            mesh = new Mesh { name = "Warp " + sprite.name };
            mesh.MarkDynamic();
            mesh.vertices = baseVertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            // Sprite-like tangent frame (the 2D normals pass needs it): normal toward the camera,
            // tangent +X, bitangent +Y. Rotations/deformations keep it close enough for lighting.
            var normals = new Vector3[count];
            var tangents = new Vector4[count];
            for (int i = 0; i < count; i++) { normals[i] = new Vector3(0f, 0f, -1f); tangents[i] = new Vector4(1f, 0f, 0f, -1f); }
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(size.x * .5f - pivotOffset.x, size.y * .5f - pivotOffset.y, 0f), new Vector3(size.x * 2f, size.y * 2f, 1f));
            filter.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        public void SetChannel(string channel, float value) => channels[channel] = value;

        public void SetTint(Color color)
        {
            if (color == tint) return;
            tint = color;
            Color32 c = color;
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
            if (mesh != null) mesh.colors32 = colors;
        }

        /// <summary>Number of mesh vertices and their position in the sprite (0..1, v from the bottom).</summary>
        public int VertexCount => uv01 != null ? uv01.Length : 0;
        public Vector2 VertexUV(int i) => uv01[i];

        /// <summary>
        /// Tint whose alpha changes over the mesh (per vertex, interpolated across the cells): a reveal that travels
        /// through the body instead of fading the whole sprite. <paramref name="alpha"/> holds one value per vertex.
        /// </summary>
        public void SetTint(Color color, float[] alpha)
        {
            if (alpha == null || alpha.Length != colors.Length) { SetTint(color); return; }
            tint = new Color(-1f, -1f, -1f, -1f);   // the next uniform tint always applies
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(alpha[i]));
            if (mesh != null) mesh.colors32 = colors;
        }

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        private static float Mask(WarpDeformer2D d, Vector2 uv)
        {
            float f = Mathf.Max(.001f, d.Feather);
            return Smooth((uv.x - d.U0) / f) * Smooth((d.U1 - uv.x) / f) * Smooth((uv.y - d.V0) / f) * Smooth((d.V1 - uv.y) / f);
        }

        private void LateUpdate()
        {
            if (mesh == null) return;
            // off-screen culling: an enemy no camera sees keeps its last pose (the whole map lives in one scene, so
            // deforming every enemy of every act each frame cost real frame time); it resumes as soon as it is in view
            if (meshRenderer != null && !meshRenderer.isVisible) return;
            float time = Time.time + phaseOffset;
            for (int i = 0; i < baseVertices.Length; i++)
            {
                Vector2 uv = uv01[i];
                Vector2 p = baseVertices[i];
                foreach (var d in deformers)
                {
                    if (!channels.TryGetValue(d.Channel ?? string.Empty, out float amount) || Mathf.Abs(amount) < 1e-4f) continue;
                    float w = d.Type == "inflate" ? 1f : Mask(d, uv);
                    if (w <= 0f) continue;
                    switch (d.Type)
                    {
                        case "bend":
                        {
                            Vector2 pivot = new Vector2(d.PivotU * size.x - pivotOffset.x, d.PivotV * size.y - pivotOffset.y);
                            float a = amount * w * Mathf.Deg2Rad;
                            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                            Vector2 o = p - pivot;
                            p = pivot + new Vector2(o.x * cs - o.y * sn, o.x * sn + o.y * cs);
                            break;
                        }
                        case "wave":
                        {
                            float along = d.Vertical ? uv.y : uv.x;
                            float span = d.Vertical ? (d.V1 - d.V0) : (d.U1 - d.U0);
                            float ramp = d.TipRamp
                                ? Mathf.Clamp01(d.Vertical ? (d.V1 - uv.y) / Mathf.Max(.01f, span) : (uv.x - d.U0) / Mathf.Max(.01f, span))
                                : 1f;
                            if (d.TipRamp && d.TipFromStart && !d.Vertical) ramp = Mathf.Clamp01((d.U1 - uv.x) / Mathf.Max(.01f, span));
                            float s = Mathf.Sin(along * d.Frequency * Mathf.PI * 2f - time * d.Speed);
                            float disp = amount * w * ramp * s;
                            if (d.Vertical) p.x += disp * size.x; else p.y += disp * size.y;
                            break;
                        }
                        case "inflate":
                        {
                            Vector2 c = new Vector2(d.PivotU * size.x - pivotOffset.x, d.PivotV * size.y - pivotOffset.y);
                            float dist = Vector2.Distance(new Vector2(uv.x * size.x, uv.y * size.y), new Vector2(d.PivotU * size.x, d.PivotV * size.y));
                            float fall = 1f - Smooth(dist / Mathf.Max(.01f, d.Radius * Mathf.Max(size.x, size.y)));
                            p = c + (p - c) * (1f + amount * fall);
                            break;
                        }
                        case "shift":
                            p += new Vector2(d.ShiftX * size.x, d.ShiftY * size.y) * (amount * w);
                            break;
                    }
                }
                vertices[i] = p;
            }
            mesh.vertices = vertices;
        }
    }
}
