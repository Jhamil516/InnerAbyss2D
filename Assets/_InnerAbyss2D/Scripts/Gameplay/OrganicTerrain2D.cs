using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Builds living-tissue terrain visuals as meshes: irregular silhouettes (rounded lips, bulging
    /// flanks, hanging lobes) filled with a tileable cellular tissue texture with volume shading,
    /// a glossy membrane rim along the walkable top, and a translucent webbed belly under floating
    /// shelves. Colliders stay simple boxes: the walkable top of the mesh matches the collider top
    /// within a few centimetres, so platforming precision is unchanged.
    /// </summary>
    public static class OrganicTerrain2D
    {
        private static Material fillMaterial, rimMaterial, bellyMaterial;
        private const float FillTile = 2.6f, RimTile = 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { fillMaterial = rimMaterial = bellyMaterial = null; }

        private static Material Mat(ref Material cache, string texture)
        {
            if (cache != null) return cache;
            var tex = Resources.Load<Texture2D>("World/Terrain/" + texture);
            Material source = null;
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Sprite")) { source = r.sharedMaterial; break; }
            cache = source != null ? new Material(source) : new Material(Shader.Find("Sprites/Default"));
            cache.name = "Organic " + texture;
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                cache.mainTexture = tex;
            }
            return cache;
        }

        private static float Noise(float x, int seed, float freq) => Mathf.PerlinNoise(x * freq + seed * 13.37f, seed * 7.1f) * 2f - 1f;

        // ------------------------------------------------------------------ solids
        /// <summary>Tissue mass for a solid block. <paramref name="hangingBottom"/> adds lobes under overhangs.</summary>
        public static GameObject BuildSolid(Transform parent, float x0, float x1, float top, float bottom, int seed, bool hangingBottom)
        {
            var root = new GameObject("Organic tissue");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            float w = x1 - x0, h = top - bottom;
            float round = Mathf.Min(.45f, w * .25f, h * .35f);
            var outline = new List<Vector2>();
            var topLine = new List<Vector2>();

            // top: almost flat (walkable), rounded lips at both ends
            int nTop = Mathf.Max(3, Mathf.CeilToInt(w / .35f));
            for (int i = 0; i <= nTop; i++)
            {
                float t = (float)i / nTop;
                float x = Mathf.Lerp(x0, x1, t);
                float edge = Mathf.Min(x - x0, x1 - x);
                float lip = edge < round ? -(round - Mathf.Sqrt(Mathf.Max(0f, round * round - (round - edge) * (round - edge)))) : 0f;
                float y = top + Noise(x, seed, 1.7f) * .035f + lip;
                var p = new Vector2(x, y);
                outline.Add(p);
                topLine.Add(p);
            }
            // right flank: bulges, overhanging shapes
            int nSide = Mathf.Max(2, Mathf.CeilToInt(h / .45f));
            for (int i = 1; i < nSide; i++)
            {
                float t = (float)i / nSide;
                float y = Mathf.Lerp(top - round, bottom, t);
                float bulge = Noise(y, seed + 3, .9f) * .22f + Mathf.Sin(t * Mathf.PI) * .12f;
                outline.Add(new Vector2(x1 + bulge, y));
            }
            // bottom: hanging lobes when visible, otherwise a soft irregular base
            int nBottom = Mathf.Max(3, Mathf.CeilToInt(w / .4f));
            for (int i = 0; i <= nBottom; i++)
            {
                float t = (float)i / nBottom;
                float x = Mathf.Lerp(x1, x0, t);
                float lobe = hangingBottom ? Mathf.Max(0f, Noise(x, seed + 5, .8f)) * .45f + Mathf.Max(0f, Noise(x, seed + 9, 2.6f)) * .18f : Noise(x, seed + 5, .8f) * .12f;
                outline.Add(new Vector2(x, bottom - lobe));
            }
            for (int i = nSide - 1; i >= 1; i--)
            {
                float t = (float)i / nSide;
                float y = Mathf.Lerp(top - round, bottom, t);
                float bulge = Noise(y, seed + 7, .9f) * .22f + Mathf.Sin(t * Mathf.PI) * .12f;
                outline.Add(new Vector2(x0 - bulge, y));
            }

            var fill = MeshObject("Tissue fill", root.transform, Mat(ref fillMaterial, "tissue_fill"), -6);
            fill.filter.sharedMesh = FanMesh(outline, top, bottom, o);
            var rim = MeshObject("Membrane rim", root.transform, Mat(ref rimMaterial, "tissue_rim"), -5);
            rim.filter.sharedMesh = StripMesh(topLine, .07f, .6f, o);
            root.AddComponent<OrganicSurface2D>().Register(fill.renderer, rim.renderer);
            if (w >= 3f && h >= 1.2f) AmbientLife2D.GrowPolyps(root.transform, x0, x1, top, seed);
            return root;
        }

        // ------------------------------------------------------------------ floating shelves
        /// <summary>Fleshy floating shelf for one-way platforms: flat top, lobed belly and translucent webbing.</summary>
        public static GameObject BuildShelf(Transform parent, float x0, float x1, float top, int seed)
        {
            var root = new GameObject("Organic shelf");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            float w = x1 - x0;
            var outline = new List<Vector2>();
            var topLine = new List<Vector2>();
            int n = Mathf.Max(4, Mathf.CeilToInt(w / .3f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(x0 - .12f, x1 + .12f, t);
                float y = top + Noise(x, seed, 2.1f) * .025f - Mathf.Pow(Mathf.Abs(t * 2f - 1f), 6f) * .12f;
                var p = new Vector2(x, y);
                outline.Add(p);
                topLine.Add(p);
            }
            for (int i = n; i >= 0; i--)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(x0 - .12f, x1 + .12f, t);
                float thickness = .22f + .34f * Mathf.Sin(t * Mathf.PI) + Mathf.Max(0f, Noise(x, seed + 4, 1.9f)) * .16f;
                outline.Add(new Vector2(x, top - thickness));
            }
            var belly = MeshObject("Webbed belly", root.transform, Mat(ref bellyMaterial, "tissue_belly"), -7);
            var bellyLine = new List<Vector2>();
            for (int i = 0; i <= n; i++) bellyLine.Add(outline[outline.Count - 1 - i] + Vector2.up * .05f);
            belly.filter.sharedMesh = StripMesh(bellyLine, 0f, Mathf.Clamp(w * .28f, .5f, 1.1f), o);
            var fill = MeshObject("Shelf tissue", root.transform, Mat(ref fillMaterial, "tissue_fill"), -6);
            fill.filter.sharedMesh = FanMesh(outline, top, top - .6f, o);
            var rim = MeshObject("Shelf rim", root.transform, Mat(ref rimMaterial, "tissue_rim"), -5);
            rim.filter.sharedMesh = StripMesh(topLine, .06f, .4f, o);
            root.AddComponent<OrganicSurface2D>().Register(fill.renderer, rim.renderer, belly.renderer);
            return root;
        }

        /// <summary>Living vessel: a gently undulating tube (decor, no collider) with glossy rims.</summary>
        public static GameObject BuildVessel(Transform parent, Vector2 a, Vector2 b, float thickness, int seed, int order, Color tint)
        {
            var root = new GameObject("Organic vessel");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            var line = new List<Vector2>();
            int n = Mathf.Max(6, Mathf.CeilToInt(Vector2.Distance(a, b) / .3f));
            Vector2 dir = (b - a).normalized, nrm = new Vector2(-dir.y, dir.x);
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                line.Add(Vector2.Lerp(a, b, t) + nrm * Noise(t * 6f, seed, 1f) * thickness * .6f);
            }
            var body = MeshObject("Vessel", root.transform, Mat(ref rimMaterial, "tissue_rim"), order);
            body.filter.sharedMesh = StripMesh(line, thickness * .5f, thickness * .5f, o);
            var surface = root.AddComponent<OrganicSurface2D>();
            surface.Register(body.renderer);
            surface.SetTint(tint);
            return root;
        }

        // ------------------------------------------------------------------ mesh helpers
        private static (MeshRenderer renderer, MeshFilter filter) MeshObject(string name, Transform parent, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return (renderer, filter);
        }

        /// <summary>Triangle fan from the centroid, world-space UVs, vertex shading for volume.</summary>
        private static Mesh FanMesh(List<Vector2> outline, float top, float bottom, Vector2 origin)
        {
            var c = Vector2.zero;
            foreach (var p in outline) c += p;
            c /= outline.Count;
            var verts = new List<Vector3> { c - origin };
            var uvs = new List<Vector2> { c / FillTile };
            float span = Mathf.Max(.5f, top - bottom);
            var colors = new List<Color> { new Color(.5f, .45f, .48f, 1f) };
            foreach (var p in outline)
            {
                verts.Add(p - origin);
                uvs.Add(p / FillTile);
                float k = Mathf.Clamp01((p.y - bottom) / span);          // lighter toward the living surface
                float v = Mathf.Lerp(.42f, 1f, Mathf.Pow(k, .7f));
                colors.Add(new Color(v, v * .94f, v * .96f, 1f));
            }
            var tris = new List<int>();
            for (int i = 1; i <= outline.Count; i++)
            {
                int a = i, b = i % outline.Count + 1;
                tris.Add(0); tris.Add(a); tris.Add(b);   // clockwise = front face for sprite shaders
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Band that follows a polyline: lifted by <paramref name="above"/>, hanging <paramref name="depth"/> below.</summary>
        private static Mesh StripMesh(List<Vector2> line, float above, float depth, Vector2 origin)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            float length = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) length += Vector2.Distance(line[i], line[i - 1]);
                Vector2 dir = i < line.Count - 1 ? line[i + 1] - line[i] : line[i] - line[i - 1];
                Vector2 normal = new Vector2(-dir.y, dir.x).normalized;
                if (normal.y < 0f) normal = -normal;
                verts.Add(line[i] + normal * above - origin);
                verts.Add(line[i] - normal * depth - origin);
                float u = length / RimTile;
                uvs.Add(new Vector2(u, 1f));
                uvs.Add(new Vector2(u, 0f));
                colors.Add(Color.white);
                colors.Add(Color.white);
                if (i > 0)
                {
                    int b = i * 2;
                    tris.AddRange(new[] { b - 2, b, b - 1, b - 1, b, b + 1 });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Tint/alpha control for organic terrain meshes (pulsing membranes, slack bridges) via vertex colours.</summary>
    public sealed class OrganicSurface2D : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Color[]> baseColors = new List<Color[]>();
        private Color current = Color.white;

        public void Register(params MeshRenderer[] parts)
        {
            foreach (var r in parts)
            {
                if (r == null || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                meshes.Add(f.sharedMesh);
                baseColors.Add(f.sharedMesh.colors);
            }
        }

        public void SetTint(Color tint)
        {
            if (tint == current) return;
            current = tint;
            for (int m = 0; m < meshes.Count; m++)
            {
                var src = baseColors[m];
                var dst = new Color[src.Length];
                for (int i = 0; i < src.Length; i++) dst[i] = src[i] * tint;
                meshes[m].colors = dst;
            }
        }

        private void OnDestroy()
        {
            foreach (var m in meshes) if (m != null) Destroy(m);
        }
    }
}
