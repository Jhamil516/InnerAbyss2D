using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Anatomical role of a walkable surface (chosen from its surroundings).</summary>
    public enum SurfaceKind2D { Auto, Branch, Nodule, Membrane }

    /// <summary>
    /// Living-organism terrain language (meshes, colliders unchanged):
    /// • solid tissue = dark living mass that recedes into shadow, framed by a lit fleshy lip that
    ///   wraps around corners, with hanging tendrils under overhangs;
    /// • one-way surfaces become anatomy: a vascular branch growing out of a nearby wall, a cell
    ///   nodule suspended from the ceiling by veins, or a tensed membrane between two anchor knots;
    /// • chambers: an organic cavity wall around each room so rooms read as anatomical spaces.
    /// The walkable top of every visual matches its collider top within a few centimetres.
    /// </summary>
    public static class OrganicTerrain2D
    {
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static Sprite noduleSprite;
        private const float MassTile = 5.5f, RimTile = 3.2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { materials.Clear(); variantExists.Clear(); Variant = null; noduleSprite = null; }

        /// <summary>
        /// Region texture set (e.g. "_act2" for the Bosque Respirante): while set, Mat() prefers
        /// "&lt;texture&gt;&lt;Variant&gt;" when that file exists, so the same terrain language takes the region's colours.
        /// </summary>
        internal static string Variant;
        private static readonly Dictionary<string, bool> variantExists = new Dictionary<string, bool>();

        internal static Material Mat(string texture)
        {
            if (!string.IsNullOrEmpty(Variant))
            {
                string file = texture + Variant;
                if (!variantExists.TryGetValue(file, out bool exists))
                    variantExists[file] = exists = Resources.Load<Texture2D>("World/Terrain/" + file) != null;
                if (exists) return MatFile(file, texture);
            }
            return MatFile(texture, texture);
        }

        private static Material MatFile(string file, string texture)
        {
            if (materials.TryGetValue(file, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>("World/Terrain/" + file);
            Material source = null;
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Sprite")) { source = r.sharedMaterial; break; }
            m = source != null ? new Material(source) : new Material(Shader.Find("Sprites/Default"));
            m.name = "Organic " + file;
            if (tex != null)
            {
                tex.wrapModeU = TextureWrapMode.Repeat;
                // strips sample their gradient vertically: clamp V so the edges never bleed into each other
                tex.wrapModeV = texture == "mass" || texture == "cavity" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                m.mainTexture = tex;
            }
            materials[file] = m;
            return m;
        }

        private static float Noise(float x, int seed, float freq) => Mathf.PerlinNoise(x * freq + seed * 13.37f, seed * 7.1f) * 2f - 1f;

        // ================================================================== solids
        /// <summary>Tissue mass for a solid block.</summary>
        public static GameObject BuildSolid(Transform parent, float x0, float x1, float top, float bottom, int seed, bool hangingBottom)
        {
            var root = new GameObject("Living tissue");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            float w = x1 - x0, h = top - bottom;
            float round = Mathf.Min(.55f, w * .3f, h * .4f);
            // thick masses: flanks pull in toward the bottom and the underside is lobed, so a slab
            // over a drop reads as hanging living tissue instead of a cut block
            float taper = h >= 2.6f ? Mathf.Min(.5f, w * .12f) : 0f;

            int nSide = Mathf.Max(2, Mathf.CeilToInt((h - round) / .4f));
            var leftFlank = new List<Vector2>();
            for (int i = 0; i <= nSide; i++)
            {
                float t = (float)i / nSide;
                float y = Mathf.Lerp(bottom, top - round, t);
                float bulge = Noise(y, seed + 7, .8f) * .38f + Noise(y, seed + 11, 2.4f) * .12f + Mathf.Sin(t * Mathf.PI) * .22f;
                float pullIn = taper * (1f - Mathf.Clamp01(t / .45f)) * (1f - Mathf.Clamp01(t / .45f));
                leftFlank.Add(new Vector2(x0 - bulge * (1f - t * .7f) + pullIn, y));
            }
            var topLine = new List<Vector2>();
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI - i / 6f * Mathf.PI * .5f;
                topLine.Add(new Vector2(x0 + round + Mathf.Cos(a) * round, top - round + Mathf.Sin(a) * round));
            }
            int nTop = Mathf.Max(2, Mathf.CeilToInt((w - 2f * round) / .35f));
            for (int i = 1; i < nTop; i++)
            {
                float x = Mathf.Lerp(x0 + round, x1 - round, (float)i / nTop);
                topLine.Add(new Vector2(x, top + Noise(x, seed, 1.3f) * .03f));
            }
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI * .5f - i / 6f * Mathf.PI * .5f;
                topLine.Add(new Vector2(x1 - round + Mathf.Cos(a) * round, top - round + Mathf.Sin(a) * round));
            }
            var rightFlank = new List<Vector2>();
            for (int i = 0; i <= nSide; i++)
            {
                float t = (float)i / nSide;
                float y = Mathf.Lerp(top - round, bottom, t);
                float bulge = Noise(y, seed + 3, .8f) * .38f + Noise(y, seed + 13, 2.4f) * .12f + Mathf.Sin(t * Mathf.PI) * .22f;
                float pullIn = taper * Mathf.Clamp01((t - .55f) / .45f) * Mathf.Clamp01((t - .55f) / .45f);
                rightFlank.Add(new Vector2(x1 + bulge * (.3f + t * .7f) - pullIn, y));
            }
            var bottomLine = new List<Vector2>();
            int nBottom = Mathf.Max(3, Mathf.CeilToInt(w / .4f));
            for (int i = 1; i < nBottom; i++)
            {
                float x = Mathf.Lerp(x1, x0, (float)i / nBottom);
                float lobe = hangingBottom ? Mathf.Max(0f, Noise(x, seed + 5, .7f)) * .55f + Mathf.Max(0f, Noise(x, seed + 9, 2.4f)) * .2f
                    : taper > 0f ? Mathf.Abs(Noise(x, seed + 5, .55f)) * .7f + Mathf.Max(0f, Noise(x, seed + 9, 1.8f)) * .25f - taper * .5f
                    : Noise(x, seed + 5, .7f) * .1f;
                // lobes droop toward the middle of the mass, the corners round up into the flanks
                float u = (float)i / nBottom;
                if (taper > 0f) lobe += Mathf.Sin(u * Mathf.PI) * .35f;
                bottomLine.Add(new Vector2(Mathf.Lerp(x1 - taper, x0 + taper, u), bottom - lobe));
            }
            var outline = new List<Vector2>();
            outline.AddRange(leftFlank);
            outline.AddRange(topLine.GetRange(1, topLine.Count - 2));
            outline.AddRange(rightFlank);
            outline.AddRange(bottomLine);

            var lip = new List<Vector2>();
            int wrap = Mathf.Min(1, leftFlank.Count - 1);
            for (int i = leftFlank.Count - 1 - wrap; i < leftFlank.Count; i++) lip.Add(leftFlank[i]);
            lip.AddRange(topLine.GetRange(1, topLine.Count - 2));
            for (int i = 0; i <= wrap && i < rightFlank.Count; i++) lip.Add(rightFlank[i]);

            var fill = MeshObject("Living mass", root.transform, Mat("mass"), -7);
            fill.filter.sharedMesh = MassMesh(outline, top, o, Mathf.Min(1.2f, h * .6f));
            var glow = MeshObject("Surface glow", root.transform, Mat("surface_glow"), -6);
            glow.filter.sharedMesh = StripMesh(lip, 0f, Mathf.Min(1.1f, h * .55f), o, Color.white, true);
            var rim = MeshObject("Flesh lip", root.transform, Mat("flesh_rim"), -5);
            rim.filter.sharedMesh = StripMesh(lip, .07f, Mathf.Min(.34f, h * .3f), o, Color.white, true);
            root.AddComponent<OrganicSurface2D>().Register(fill.renderer, glow.renderer, rim.renderer);
            if (hangingBottom && h < 2.6f) HangingDrips(root.transform, bottomLine, seed, o);
            if (w >= 3f && h >= 1.2f) AmbientLife2D.GrowPolyps(root.transform, x0, x1, top, seed);
            return root;
        }

        private static void HangingDrips(Transform root, List<Vector2> bottomLine, int seed, Vector2 o)
        {
            var rnd = new System.Random(seed + 101);
            for (int i = 0; i < bottomLine.Count; i += 3)
            {
                if (rnd.NextDouble() < .45) continue;
                var p = bottomLine[i];
                float len = .35f + (float)rnd.NextDouble() * .9f;
                var line = new List<Vector2>();
                for (int k = 0; k <= 6; k++) line.Add(p + new Vector2(Mathf.Sin(k * .7f + seed) * .05f, -len * k / 6f));
                var strand = MeshObject("Hanging tendril", root, Mat("flesh_rim"), -7);
                strand.filter.sharedMesh = TaperMesh(line, .07f, .015f, o, new Color(.7f, .4f, .48f, 1f));
            }
        }

        // ================================================================== walkable anatomy
        /// <summary>One-way surface drawn as anatomy chosen from its surroundings (or forced).</summary>
        public static GameObject BuildSurface(Transform parent, float x0, float x1, float top, int seed, SurfaceKind2D kind, bool supports = true)
        {
            var root = new GameObject("Anatomical surface");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            float mid = (x0 + x1) * .5f;
            float wallLeft = supports ? WallDistance(new Vector2(x0, top - .25f), -1f) : 99f;
            float wallRight = supports ? WallDistance(new Vector2(x1, top - .25f), 1f) : 99f;
            float ceiling = supports ? CeilingAbove(new Vector2(mid, top + .1f)) : 99f;
            if (kind == SurfaceKind2D.Auto)
            {
                if (Mathf.Min(wallLeft, wallRight) < 1.6f) kind = SurfaceKind2D.Branch;
                else if (ceiling < 9f) kind = SurfaceKind2D.Nodule;
                else kind = SurfaceKind2D.Membrane;
            }
            var surface = root.AddComponent<OrganicSurface2D>();
            switch (kind)
            {
                case SurfaceKind2D.Branch:
                {
                    int side = wallLeft <= wallRight ? -1 : 1;
                    float wallX = side < 0 ? x0 - Mathf.Min(wallLeft, 1.6f) : x1 + Mathf.Min(wallRight, 1.6f);
                    BranchShape(root.transform, surface, x0, x1, top, wallX, side, seed, o);
                    break;
                }
                case SurfaceKind2D.Nodule:
                    NoduleShape(root.transform, surface, x0, x1, top, seed, o);
                    if (ceiling < 9f) Veins(root.transform, x0, x1, top, top + ceiling, seed, o);
                    break;
                default:
                    MembraneShape(root.transform, surface, x0, x1, top, seed, o, supports);
                    break;
            }
            return root;
        }

        private static readonly RaycastHit2D[] probe = new RaycastHit2D[8];

        private static float Probe(Vector2 from, Vector2 dir, float max)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(1 << LevelGeometry2D.GroundLayer);
            int n = Physics2D.Raycast(from, dir, filter, probe, max);
            float best = 99f;
            for (int i = 0; i < n; i++)
                if (probe[i].collider != null && !probe[i].collider.usedByEffector) best = Mathf.Min(best, probe[i].distance);
            return best;
        }

        private static float WallDistance(Vector2 from, float dir) => Probe(from, Vector2.right * dir, 3f);
        private static float CeilingAbove(Vector2 from) => Probe(from, Vector2.up, 10f);

        /// <summary>A vascular branch growing out of the wall: thick at the root, flattened walkable top, tapered tip.</summary>
        private static void BranchShape(Transform root, OrganicSurface2D surface, float x0, float x1, float top, float wallX, int side, int seed, Vector2 o)
        {
            float far = side < 0 ? x1 + .12f : x0 - .12f;
            float len = Mathf.Abs(far - wallX);
            var topLine = new List<Vector2>();
            var under = new List<Vector2>();
            int n = Mathf.Max(6, Mathf.CeilToInt(len / .25f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(wallX, far, t);
                float droop = t > .9f ? (t - .9f) * 1.4f : 0f;
                topLine.Add(new Vector2(x, top + Noise(x, seed, 1.6f) * .02f - droop));
                float thick = Mathf.Lerp(1.15f, .28f, Mathf.Pow(t, .8f)) + Noise(x, seed + 4, 2f) * .06f;
                under.Add(new Vector2(x, top - thick));
            }
            var outline = new List<Vector2>(topLine);
            for (int i = under.Count - 1; i >= 0; i--) outline.Add(under[i]);
            var body = MeshObject("Vascular branch", root, Mat("mass"), -7);
            body.filter.sharedMesh = MassMesh(outline, top, o, .55f);
            var glow = MeshObject("Branch glow", root, Mat("surface_glow"), -6);
            glow.filter.sharedMesh = StripMesh(topLine, 0f, .5f, o, Color.white, true);
            var rim = MeshObject("Branch lip", root, Mat("flesh_rim"), -5);
            rim.filter.sharedMesh = StripMesh(topLine, .06f, .26f, o, Color.white, true);
            surface.Register(glow.renderer);
            var vessel = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                vessel.Add(new Vector2(Mathf.Lerp(wallX, far, t * .7f), top - .6f - t * .9f + Mathf.Sin(t * 3f + seed) * .08f));
            }
            var v = MeshObject("Side vessel", root, Mat("flesh_rim"), -8);
            v.filter.sharedMesh = TaperMesh(vessel, .16f, .03f, o, new Color(.62f, .32f, .4f, 1f));
            surface.Register(body.renderer, rim.renderer, v.renderer);
        }

        /// <summary>A cluster of cells with a flattened walkable top and a lobed underside with budding cells.</summary>
        private static void NoduleShape(Transform root, OrganicSurface2D surface, float x0, float x1, float top, int seed, Vector2 o)
        {
            float w = x1 - x0;
            var outline = new List<Vector2>();
            var topLine = new List<Vector2>();
            int n = Mathf.Max(6, Mathf.CeilToInt(w / .22f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(x0 - .1f, x1 + .1f, t);
                float edge = Mathf.Pow(Mathf.Abs(t * 2f - 1f), 5f);
                var p = new Vector2(x, top + Noise(x, seed, 2f) * .02f - edge * .18f);
                outline.Add(p);
                topLine.Add(p);
            }
            for (int i = n; i >= 0; i--)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(x0 - .1f, x1 + .1f, t);
                float belly = .25f + .55f * Mathf.Sin(t * Mathf.PI) + Mathf.Max(0f, Noise(x, seed + 3, 2.2f)) * .25f;
                outline.Add(new Vector2(x, top - belly));
            }
            var body = MeshObject("Cell nodule", root, Mat("mass"), -7);
            body.filter.sharedMesh = MassMesh(outline, top, o, .5f);
            var glow = MeshObject("Nodule glow", root, Mat("surface_glow"), -6);
            glow.filter.sharedMesh = StripMesh(topLine, 0f, .45f, o, Color.white, true);
            var rim = MeshObject("Nodule lip", root, Mat("flesh_rim"), -5);
            rim.filter.sharedMesh = StripMesh(topLine, .06f, .26f, o, Color.white, true);
            surface.Register(body.renderer, glow.renderer, rim.renderer);
            var rnd = new System.Random(seed);
            int cells = 1 + (int)(w / 1.6f);
            for (int i = 0; i < cells; i++)
            {
                float t = .15f + .7f * (float)rnd.NextDouble();
                float x = Mathf.Lerp(x0, x1, t);
                float r = .13f + (float)rnd.NextDouble() * .13f;
                Blob(root, new Vector2(x, top - .5f - Mathf.Sin(t * Mathf.PI) * .38f), r, seed + i, -8, new Color(.62f, .34f, .42f, 1f));
            }
        }

        /// <summary>Veins that suspend a nodule from the ceiling (they explain why the surface exists).</summary>
        private static void Veins(Transform root, float x0, float x1, float top, float ceilingY, int seed, Vector2 o)
        {
            float w = x1 - x0;
            int count = w > 2.2f ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float t = count == 2 ? (i == 0 ? .25f : .75f) : .2f + .3f * i;
                float x = Mathf.Lerp(x0, x1, t);
                var line = new List<Vector2>();
                float sway = (i % 2 == 0 ? 1f : -1f) * (.45f + .15f * i);
                for (int k = 0; k <= 12; k++)
                {
                    float u = k / 12f;
                    line.Add(new Vector2(x + Mathf.Sin(u * Mathf.PI) * sway, Mathf.Lerp(top - .15f, ceilingY + .2f, u)));
                }
                var v = MeshObject("Suspending vein", root, Mat("flesh_rim"), -9);
                v.filter.sharedMesh = TaperMesh(line, .07f, .04f, o, new Color(.42f, .2f, .26f, 1f));
            }
        }

        /// <summary>A tensed membrane between two anchor knots: thin surface with a sagging veined belly.</summary>
        private static void MembraneShape(Transform root, OrganicSurface2D surface, float x0, float x1, float top, int seed, Vector2 o, bool anchors)
        {
            var topLine = new List<Vector2>();
            var under = new List<Vector2>();
            int n = Mathf.Max(6, Mathf.CeilToInt((x1 - x0) / .2f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float x = Mathf.Lerp(x0, x1, t);
                topLine.Add(new Vector2(x, top + Noise(x, seed, 2f) * .015f));
                under.Add(new Vector2(x, top - .16f - Mathf.Sin(t * Mathf.PI) * .38f));
            }
            var outline = new List<Vector2>(topLine);
            for (int i = under.Count - 1; i >= 0; i--) outline.Add(under[i]);
            var body = MeshObject("Membrane", root, Mat("mass"), -7);
            body.filter.sharedMesh = MassMesh(outline, top, o, .3f, .85f);
            var rim = MeshObject("Membrane lip", root, Mat("flesh_rim"), -5);
            rim.filter.sharedMesh = StripMesh(topLine, .05f, .22f, o, Color.white, true);
            surface.Register(body.renderer, rim.renderer);
            if (!anchors) return;
            Blob(root, new Vector2(x0 - .02f, top - .14f), .19f, seed + 1, -6, new Color(.6f, .34f, .42f, 1f));
            Blob(root, new Vector2(x1 + .02f, top - .14f), .19f, seed + 2, -6, new Color(.6f, .34f, .42f, 1f));
            foreach (float x in new[] { x0, x1 })
            {
                var line = new List<Vector2>();
                for (int k = 0; k <= 6; k++) line.Add(new Vector2(x + Mathf.Sin(k * .8f + x) * .05f, top - .3f - k * .14f));
                var s = MeshObject("Anchor tendril", root, Mat("flesh_rim"), -7);
                s.filter.sharedMesh = TaperMesh(line, .08f, .015f, o, new Color(.7f, .4f, .48f, 1f));
            }
        }

        private static void Blob(Transform root, Vector2 c, float r, int seed, int order, Color tint)
        {
            if (noduleSprite == null)
            {
                var tex = Resources.Load<Texture2D>("World/Terrain/nodule");
                if (tex == null) return;
                noduleSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), tex.width / 2f);
            }
            var go = new GameObject("Cell");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(c.x, c.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = noduleSprite;
            sr.sortingOrder = order;
            sr.color = tint;
            go.transform.localScale = new Vector3(r * (1f + Noise(seed, seed, .3f) * .15f), r, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Noise(seed * .1f, seed, 1f) * 30f);
        }

        // ================================================================== chambers
        /// <summary>
        /// Organic cavity wall framing a room: an irregular ring of deep tissue whose opacity fades
        /// toward the interior and wherever a neighbouring room continues (doorways stay open).
        /// </summary>
        public static GameObject BuildChamber(Transform parent, Rect room, IList<Rect> neighbours, int seed)
        {
            var root = new GameObject("Anatomical chamber");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            Vector2 c = room.center;
            const int n = 80;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();
            float ex = room.width * .5f, ey = room.height * .5f;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                const float k = 4f;
                float r = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(dir.x) / ex, k) + Mathf.Pow(Mathf.Abs(dir.y) / ey, k), 1f / k);
                float wob = 1f + Noise(a * 2f, seed, 1f) * .06f;
                Vector2 inner = c + dir * (r * .9f * wob);
                Vector2 outer = c + dir * (r * 1.06f * wob + 1.8f + Mathf.Abs(Noise(a * 3f, seed + 4, 1f)) * 1f);
                bool open = false;
                foreach (var nb in neighbours)
                {
                    var grown = new Rect(nb.x - .4f, nb.y - .4f, nb.width + .8f, nb.height + .8f);
                    if (grown.Contains(inner) || grown.Contains((inner + outer) * .5f)) { open = true; break; }
                }
                verts.Add(inner - o); verts.Add(outer - o);
                uvs.Add(inner / 6f); uvs.Add(outer / 6f);
                cols.Add(new Color(.5f, .2f, .26f, 0f));
                cols.Add(new Color(.36f, .12f, .18f, open ? 0f : .9f));
                int b = i * 2, nb2 = ((i + 1) % n) * 2;
                tris.AddRange(new[] { b, nb2, b + 1, b + 1, nb2, nb2 + 1, b, b + 1, nb2, b + 1, nb2 + 1, nb2 });
            }
            var mesh = new Mesh { name = "Chamber wall" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var wall = MeshObject("Cavity wall", root.transform, Mat("cavity"), -60);
            wall.filter.sharedMesh = mesh;
            return root;
        }

        // ================================================================== vessels (decor)
        /// <summary>Living vessel crossing the space (decor): undulating tapered tube.</summary>
        public static GameObject BuildVessel(Transform parent, Vector2 a, Vector2 b, float thickness, int seed, int order, Color tint)
        {
            var root = new GameObject("Organic vessel");
            root.transform.SetParent(parent, false);
            Vector2 o = parent.position;
            var line = new List<Vector2>();
            int n = Mathf.Max(8, Mathf.CeilToInt(Vector2.Distance(a, b) / .3f));
            Vector2 dir = (b - a).normalized, nrm = new Vector2(-dir.y, dir.x);
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                line.Add(Vector2.Lerp(a, b, t) + nrm * (Noise(t * 5f, seed, 1f) * thickness * .9f + Mathf.Sin(t * Mathf.PI) * thickness * .6f));
            }
            var body = MeshObject("Vessel", root.transform, Mat("flesh_rim"), order);
            body.filter.sharedMesh = TaperMesh(line, thickness * .5f, thickness * .32f, o, tint);
            root.AddComponent<OrganicSurface2D>().Register(body.renderer);
            return root;
        }

        // ================================================================== mesh helpers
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

        /// <summary>
        /// Dark living mass: an outer ring at the outline and an inner ring toward the centroid, so
        /// the colour falls from flesh at the surface to deep shadow inside (the shape reads by its lit
        /// edge, not as a filled box). Double-sided so any outline orientation renders.
        /// </summary>
        private static Mesh MassMesh(List<Vector2> outline, float top, Vector2 origin, float lightDepth, float alpha = 1f)
        {
            var c = Vector2.zero;
            foreach (var p in outline) c += p;
            c /= outline.Count;
            var verts = new List<Vector3> { c - origin };
            var uvs = new List<Vector2> { c / MassTile };
            var colors = new List<Color> { new Color(.55f, .55f, .55f, alpha) };
            var tris = new List<int>();
            int n = outline.Count;
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < n; i++)
                {
                    var p = ring == 0 ? outline[i] : Vector2.Lerp(outline[i], c, .35f);
                    verts.Add(p - origin);
                    uvs.Add(p / MassTile);
                    float depth = Mathf.Max(0f, top - p.y);
                    float lit = Mathf.Clamp01(1f - depth / Mathf.Max(.2f, lightDepth));
                    float v = ring == 0 ? Mathf.Lerp(.72f, 1f, lit) : Mathf.Lerp(.6f, .85f, lit);
                    var col = new Color(v, v, v, 1f);
                    col.a = alpha;
                    colors.Add(col);
                }
            for (int i = 0; i < n; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % n, ia = 1 + n + i, ib = 1 + n + (i + 1) % n;
                tris.AddRange(new[] { a, ia, b, b, ia, ib, 0, ib, ia });
            }
            int count = tris.Count;
            for (int i = 0; i < count; i += 3) tris.AddRange(new[] { tris[i], tris[i + 2], tris[i + 1] });
            var mesh = new Mesh();
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Band following a polyline: lifted by <paramref name="above"/>, hanging <paramref name="depth"/> below. Double-sided.</summary>
        private static Mesh StripMesh(List<Vector2> line, float above, float depth, Vector2 origin, Color tint, bool upNormals)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            float length = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) length += Vector2.Distance(line[i], line[i - 1]);
                Vector2 dir = i == 0 ? line[1] - line[0] : i == line.Count - 1 ? line[i] - line[i - 1] : line[i + 1] - line[i - 1];
                Vector2 normal = new Vector2(-dir.y, dir.x).normalized;
                if (upNormals && normal.y < -.2f) normal = -normal;
                verts.Add(line[i] + normal * above - origin);
                verts.Add(line[i] - normal * depth - origin);
                float u = length / RimTile;
                uvs.Add(new Vector2(u, 1f)); uvs.Add(new Vector2(u, 0f));
                colors.Add(tint); colors.Add(tint);
                if (i > 0)
                {
                    int b = i * 2;
                    tris.AddRange(new[] { b - 2, b, b - 1, b - 1, b, b + 1, b - 2, b - 1, b, b - 1, b + 1, b });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Tube tapering from <paramref name="w0"/> to <paramref name="w1"/> along a polyline. Double-sided.</summary>
        private static Mesh TaperMesh(List<Vector2> line, float w0, float w1, Vector2 origin, Color tint)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            float length = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) length += Vector2.Distance(line[i], line[i - 1]);
                float t = (float)i / (line.Count - 1);
                Vector2 dir = i < line.Count - 1 ? line[i + 1] - line[i] : line[i] - line[i - 1];
                Vector2 normal = new Vector2(-dir.y, dir.x).normalized;
                float w = Mathf.Lerp(w0, w1, t);
                verts.Add(line[i] + normal * w - origin);
                verts.Add(line[i] - normal * w - origin);
                uvs.Add(new Vector2(length / RimTile, .95f)); uvs.Add(new Vector2(length / RimTile, .25f));
                colors.Add(tint); colors.Add(tint * new Color(.7f, .7f, .7f, 1f));
                if (i > 0)
                {
                    int b = i * 2;
                    tris.AddRange(new[] { b - 2, b, b - 1, b - 1, b, b + 1, b - 2, b - 1, b, b - 1, b + 1, b });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Tint/alpha control for organic terrain (pulsing membranes, slack bridges) via vertex colours and child sprites.</summary>
    public sealed class OrganicSurface2D : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Color[]> baseColors = new List<Color[]>();
        private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        private readonly List<Color> spriteBase = new List<Color>();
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
            if (sprites.Count == 0)
                foreach (var s in GetComponentsInChildren<SpriteRenderer>()) { sprites.Add(s); spriteBase.Add(s.color); }
            current = tint;
            for (int m = 0; m < meshes.Count; m++)
            {
                var src = baseColors[m];
                var dst = new Color[src.Length];
                for (int i = 0; i < src.Length; i++) dst[i] = src[i] * tint;
                meshes[m].colors = dst;
            }
            for (int i = 0; i < sprites.Count; i++) if (sprites[i] != null) sprites[i].color = spriteBase[i] * tint;
        }

        private void OnDestroy()
        {
            foreach (var m in meshes) if (m != null) Destroy(m);
        }
    }
}
