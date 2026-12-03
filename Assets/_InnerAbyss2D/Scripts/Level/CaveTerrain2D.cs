using System;
using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>A carved tunnel: polyline (x,y pairs) swept by a circle of radius w/2.</summary>
    [Serializable] public sealed class GeoTunnel2D { public float[] pts; public float w = 3f; }

    /// <summary>A carved chamber (rounded box). floorFlat keeps the bottom tidy (no noise below the floor).</summary>
    [Serializable] public sealed class GeoCarve2D { public float x0, x1, y0, y1; public float round = 1f; public bool floorFlat = true; }

    /// <summary>
    /// Cave definition. The level becomes living rock hollowed only where play happens: headroom above
    /// every walkable surface, the jumps and drops between neighbouring surfaces, small pockets around
    /// pickups/NPCs/flyers and the paths of moving platforms. The result is enclosed corridors, shafts and
    /// chambers that follow the real routes (Ori-like topology) instead of open sky. Hand-authored
    /// carves add vistas and big rooms (village, arena, capsule); fills put rock back.
    /// </summary>
    [Serializable]
    public sealed class GeoCave2D
    {
        public bool enabled;              // JsonUtility may create this object for levels without "cave"
        public float headroom = 4.4f;     // carved height above walkable surfaces (jump + body + margin)
        public float pad = 1.6f;          // carved width beyond a surface's ends
        public float maxGap = 7f;         // horizontal neighbours closer than this are joined (jumps)
        public float dropWidth = 1.1f;    // width of the fall column carved past a surface's edge
        public float maxDrop = 9f;        // deepest landing searched under an edge (else a shallow pit)
        public float flyerZone = .5f;     // flyer territory pocket radius = zone * this
        public float pocket = 1.7f;       // radius of the pocket around pickups / sanctuaries / NPCs
        public float wobble = .9f;        // outward organic irregularity of walls and ceilings (units)
        public float cell = .25f;         // field resolution
        public float margin = 7f;         // solid rock around the whole map
        /// <summary>
        /// Lattice anchor of the field grid. Without it the grid starts at the map's lower-left corner, so
        /// growing the map (Acto IV's Kael escape went down to y -80) slid every sample of the whole world by a
        /// fraction of a cell and reshaped rock edges in other acts. NaN = no anchor (old behaviour).
        /// </summary>
        public float anchorX = float.NaN, anchorY = float.NaN;
        public GeoCarve2D[] carves;
        public GeoTunnel2D[] tunnels;
        public GeoCarve2D[] fills;        // rock added back (pillars, partitions)
    }

    /// <summary>
    /// Living-rock terrain carved from a signed distance field. Marching squares produce the filled mesh
    /// (lit flesh at the surface, deep shadow inside), the closed contours give the colliders
    /// (EdgeCollider2D on the ground layer) and the fleshy rim/glow bands; ceilings get hanging tendrils.
    /// Irregularity only grows the hollow outward, so authored floors, platforms and pickups stay
    /// reachable. <see cref="IsRock"/> exposes the field (reachability tests, AI).
    /// </summary>
    public static class CaveTerrain2D
    {
        private const int ChunkCells = 48;

        /// <summary>Per-region rock tint (area "rockTint"; Bosque Respirante lilac), blended at borders.</summary>
        private static LevelLayout2D tintLayout;
        private static Color RegionTint(Vector2 p) => tintLayout != null ? tintLayout.RockTintAt(p.x) : Color.white;

        /// <summary>Ceiling tendrils take the region colour (area "tendrils"), crimson by default.</summary>
        private static string TendrilColor(float x)
        {
            var area = tintLayout != null ? tintLayout.AreaAt(x) : null;
            return area != null && !string.IsNullOrEmpty(area.tendrils) ? area.tendrils : "#C77A86";
        }
        private const int RockOrder = -4, GlowOrder = -3, RimOrder = -2;

        private enum Kind { Box, Capsule }

        private struct Shape
        {
            public Kind Kind;
            public Rect R;            // box (or bounds)
            public float Round;
            public bool FloorFlat;
            public Vector2 A, B;      // capsule
            public float Radius;
            public float Noise;       // wobble weight
        }

        // last built field (one cave per level)
        private static float[,] field;
        private static Vector2 fieldOrigin;
        private static float fieldCell;
        private static int fieldNx, fieldNy;

        // The field and the rock meshes depend only on the shapes carved (rooms, solids, scene ground): a later load with the
        // same shapes (Continue, an act from the menu, back to the menu and in again) reuses them — ~5 s of every load.
        private static int cachedKey;
        private static float[,] cachedField;
        private static List<(Mesh mesh, Material material, string name)> cachedChunks;
        /// <summary>True when the last build reused the field and meshes of an earlier one (tests).</summary>
        public static bool LastBuildReused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { field = null; cachedField = null; cachedChunks = null; cachedKey = 0; }

        private static int FieldKey(List<Shape> shapes, List<Rect> fills, List<float> fillRound, List<Rect> solidRock, List<Rect> wallRock,
            GeoCave2D cave, Rect bounds, float cell, int nx, int ny)
        {
            // order-independent (the scene's colliders come in no guaranteed order): a sum of per-item hashes
            unchecked
            {
                int sum = 0;
                foreach (var s in shapes) sum += System.HashCode.Combine(s.Kind, s.R, s.A, s.B, s.Radius, s.Round, s.Noise, s.FloorFlat) * 31;
                for (int k = 0; k < fills.Count; k++) sum += System.HashCode.Combine(fills[k], fillRound[k]) * 37;
                foreach (var r in solidRock) sum += r.GetHashCode() * 41;
                foreach (var r in wallRock) sum += r.GetHashCode() * 43;
                return System.HashCode.Combine(sum, shapes.Count, fills.Count, solidRock.Count, wallRock.Count,
                    System.HashCode.Combine(cave.wobble, cave.margin, bounds, cell, nx, ny));
            }
        }

        /// <summary>True inside the carved cave's rock (false where hollow or when no cave exists).</summary>
        public static bool IsRock(Vector2 p)
        {
            if (field == null) return false;
            float gx = (p.x - fieldOrigin.x) / fieldCell, gy = (p.y - fieldOrigin.y) / fieldCell;
            if (gx < 0f || gy < 0f || gx >= fieldNx - 1 || gy >= fieldNy - 1) return true;
            return Sample(field, fieldNx, fieldNy, fieldOrigin, fieldCell, p) > 0f;
        }

        public static bool HasCave => field != null;

        private struct Surface { public float X0, X1, Top; }

        public static GameObject Build(GeoCave2D cave, IList<LayoutRoom2D> rooms, LevelLayout2D layout, Transform parent)
        {
            tintLayout = layout;
            field = null;
            if (cave == null || !cave.enabled) return null;
            var shapes = new List<Shape>();
            var roomRects = new List<Rect>();
            if (rooms != null) foreach (var r in rooms) roomRects.Add(r.Rect);
            bool InRooms(Vector2 p, float m)
            {
                foreach (var r in roomRects) if (p.x >= r.xMin - m && p.x <= r.xMax + m && p.y >= r.yMin - m && p.y <= r.yMax + m) return true;
                return roomRects.Count == 0;
            }

            // 1) walkable surfaces = tops of every ground-layer collider (scene ground, data solids, platforms, bridges, pulses)
            var surfaces = new List<Surface>();
            var solidRock = new List<Rect>();   // crust of solid (non one-way) ground: always rock in the field
            var wallRock = new List<Rect>();    // tall thin solids (walls, pillars): rock along their whole height
            foreach (var box in UnityEngine.Object.FindObjectsByType<BoxCollider2D>())
            {
                if (box.isTrigger || box.gameObject.layer != LevelGeometry2D.GroundLayer) continue;
                if (box.GetComponentInParent<CombatHealth2D>() != null || box.GetComponentInParent<Characters.CharacterMotor2D>() != null) continue;
                if (box.GetComponent<FlowDoor2D>() != null) continue;   // doors are walls, not floors
                if (box.GetComponent<AbilityGate2D>() != null) continue; // so are veils / dense membranes (their top is not a floor)
                if (!box.enabled && box.GetComponent<PulseMembrane2D>() == null) continue;
                var b = box.bounds;
                if (b.size.x < .4f) continue;
                if (!InRooms(new Vector2(b.center.x, b.max.y + .5f), 1.5f)) continue;
                if (!box.usedByEffector && box.enabled && box.GetComponent<PulseMembrane2D>() == null && box.GetComponentInParent<MovingPlatform2D>() == null)
                {
                    if (b.size.y > 4f && b.size.x < 2.5f) wallRock.Add(Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y - .01f));
                    else solidRock.Add(Rect.MinMaxRect(b.min.x, Mathf.Max(b.min.y, b.max.y - 1f), b.max.x, b.max.y - .01f));   // the crust band only: the mass below keeps its organic outline
                }
                if (IsBuried(box, b)) continue;   // e.g. a pillar's top under the slab it supports
                surfaces.Add(new Surface { X0 = b.min.x, X1 = b.max.x, Top = b.max.y });
            }
            var movers = UnityEngine.Object.FindObjectsByType<MovingPlatform2D>();
            foreach (var m in movers)
            {
                float hw = m.Width * .5f;
                shapes.Add(Capsule(m.PointA + Vector2.up * 1.6f, m.PointB + Vector2.up * 1.6f, 2.6f + hw * .3f, .6f));
                foreach (var end in new[] { m.PointA, m.PointB })
                    surfaces.Add(new Surface { X0 = end.x - hw, X1 = end.x + hw, Top = end.y });
            }

            float H = cave.headroom;
            float SurfaceBelow(float x0, float x1, float y)
            {
                float best = float.NegativeInfinity;
                foreach (var s in surfaces)
                    if (s.X1 > x0 && s.X0 < x1 && s.Top < y - .05f && s.Top > y - cave.maxDrop && s.Top > best) best = s.Top;
                // nothing to land on: a shallow pit closed by living rock (escapable, never a bottomless shaft)
                return float.IsNegativeInfinity(best) ? y - 1.8f : best;
            }

            foreach (var s in surfaces)
            {
                // headroom corridor over the surface (floor kept: carve starts at the walkable top)
                shapes.Add(Box(Rect.MinMaxRect(s.X0 - cave.pad, s.Top - .02f, s.X1 + cave.pad, s.Top + H), 1.5f, true, 1f));
                // drops off both edges down to whatever lies below
                foreach (int side in new[] { -1, 1 })
                {
                    float edge = side < 0 ? s.X0 : s.X1;
                    // the ground continues at (about) the same height past this edge: a seam, not a drop
                    bool seam = false;
                    foreach (var o in surfaces)
                        if (Mathf.Abs(o.Top - s.Top) < .35f && (side < 0 ? o.X0 < edge - .05f && o.X1 >= edge - .3f : o.X1 > edge + .05f && o.X0 <= edge + .3f)) { seam = true; break; }
                    if (seam) continue;
                    float cx0 = side < 0 ? edge - cave.dropWidth : edge, cx1 = side < 0 ? edge : edge + cave.dropWidth;
                    float below = SurfaceBelow(cx0, cx1, s.Top);
                    if (s.Top - below > .3f)
                        shapes.Add(Box(Rect.MinMaxRect(cx0, below - .02f, cx1, s.Top + H * .7f), .6f, true, .5f));
                }
            }
            // jumps between horizontal neighbours (gap open down to the floor beneath it)
            for (int i = 0; i < surfaces.Count; i++)
                for (int j = 0; j < surfaces.Count; j++)
                {
                    var a = surfaces[i]; var b = surfaces[j];
                    float gap = b.X0 - a.X1;
                    if (gap <= 0f || gap > cave.maxGap || Mathf.Abs(a.Top - b.Top) > H) continue;
                    float low = Mathf.Min(a.Top, b.Top), high = Mathf.Max(a.Top, b.Top);
                    if (GapIsSolid(a.X1, b.X0, low)) continue;   // ground fills the gap: no jump, and never carve through it
                    // the jump arc only needs air above the lower take-off; drops are carved by the edge columns
                    shapes.Add(Box(Rect.MinMaxRect(a.X1 - .2f, low - .6f, b.X0 + .2f, high + H), .7f, true, .6f));
                }

            // 2) pockets around content: pickups, sanctuaries, checkpoints, NPCs, nodes; flyer territories
            if (layout?.entries != null)
                foreach (var e in layout.entries)
                {
                    if (e == null || e.type == "blocked") continue;
                    float r = e.type == "sanctuary" || e.type == "npc" || e.type == "memory_core" ? cave.pocket * 1.5f : cave.pocket;
                    // the pocket sits on the content's floor line: it never hollows the ground under it
                    // (that showed as a second, parallel floor band beneath sanctuaries and pickups)
                    var p = new Vector2(e.x, e.y + Mathf.Max(.6f, r - .05f));
                    shapes.Add(Capsule(p, p + Vector2.up * .8f, r, .8f));
                }
            if (layout?.enemies != null)
                foreach (var e in layout.enemies)
                    if (e.kind == "parasite" || e.kind == "spore" || e.kind == "macrophage")
                        shapes.Add(Capsule(new Vector2(e.x - e.zone * .35f, e.y + .5f), new Vector2(e.x + e.zone * .35f, e.y + .5f), Mathf.Max(1.5f, e.zone * cave.flyerZone), 1f));

            // 3) authored chambers, tunnels and fills
            if (cave.carves != null)
                foreach (var c in cave.carves)
                    shapes.Add(Box(Rect.MinMaxRect(Mathf.Min(c.x0, c.x1), Mathf.Min(c.y0, c.y1), Mathf.Max(c.x0, c.x1), Mathf.Max(c.y0, c.y1)), c.round, c.floorFlat, 1f));
            if (cave.tunnels != null)
                foreach (var t in cave.tunnels)
                {
                    if (t?.pts == null || t.pts.Length < 4) continue;
                    for (int i = 0; i + 3 < t.pts.Length; i += 2)
                        shapes.Add(Capsule(new Vector2(t.pts[i], t.pts[i + 1]), new Vector2(t.pts[i + 2], t.pts[i + 3]), t.w * .5f, .8f));
                }
            if (shapes.Count == 0) return null;
            var fills = new List<Rect>();
            var fillRound = new List<float>();
            if (cave.fills != null)
                foreach (var f in cave.fills)
                {
                    var fr = Rect.MinMaxRect(Mathf.Min(f.x0, f.x1), Mathf.Min(f.y0, f.y1), Mathf.Max(f.x0, f.x1), Mathf.Max(f.y0, f.y1));
                    fills.Add(fr);
                    fillRound.Add(Mathf.Clamp(f.round, .4f, Mathf.Min(fr.width, fr.height) * .45f));
                }

            LoadTiming2D.Mark("cave:shapes");
            // 4) field: each shape is rasterised only around itself (fast), rock everywhere else
            Rect bounds = shapes[0].R;
            foreach (var s in shapes) bounds = Union(bounds, s.R);
            bounds = Rect.MinMaxRect(bounds.xMin - cave.margin, bounds.yMin - cave.margin, bounds.xMax + cave.margin, bounds.yMax + cave.margin);
            float cell = Mathf.Clamp(cave.cell, .1f, 1f);
            if (!float.IsNaN(cave.anchorX) && !float.IsNaN(cave.anchorY))
            {
                // snap the grid origin down onto the anchored lattice: samples sit at the same world points whatever the map's extent
                float sx = cave.anchorX + Mathf.Floor((bounds.xMin - cave.anchorX) / cell + .001f) * cell;
                float sy = cave.anchorY + Mathf.Floor((bounds.yMin - cave.anchorY) / cell + .001f) * cell;
                bounds = Rect.MinMaxRect(sx, sy, bounds.xMax, bounds.yMax);
            }
            int nx = Mathf.CeilToInt(bounds.width / cell) + 1, ny = Mathf.CeilToInt(bounds.height / cell) + 1;
            int key = FieldKey(shapes, fills, fillRound, solidRock, wallRock, cave, bounds, cell, nx, ny);
            bool reuse = cachedField != null && key == cachedKey && cachedField.GetLength(0) == nx && cachedField.GetLength(1) == ny;
            LastBuildReused = reuse;
            var f2 = reuse ? cachedField : new float[nx, ny];
            if (!reuse)
            {
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) f2[i, j] = 3f;
            float reach = 3f + cave.wobble;
            // the lobes depend on the point only: sampled once per cell and shared by every shape that reaches it
            var lobeCache = new float[nx, ny];
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) lobeCache[i, j] = float.NaN;
            foreach (var s in shapes)
            {
                int i0 = Mathf.Max(0, Mathf.FloorToInt((s.R.xMin - reach - bounds.xMin) / cell)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((s.R.xMax + reach - bounds.xMin) / cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((s.R.yMin - reach - bounds.yMin) / cell)), j1 = Mathf.Min(ny - 1, Mathf.CeilToInt((s.R.yMax + reach - bounds.yMin) / cell));
                // the lobes (Perlin noise) only ever dig deeper, by at most this much: where the plain distance minus it
                // cannot beat the value already in the field, the noise is never sampled (most of each shape's margin)
                float maxDig = cave.wobble * s.Noise * (s.Kind == Kind.Box ? 1f : .6f) * LobesMax;
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        var p = new Vector2(bounds.xMin + i * cell, bounds.yMin + j * cell);
                        float plain = PlainDistance(s, p);
                        if (plain - maxDig >= f2[i, j]) continue;
                        float lobes = lobeCache[i, j];
                        if (float.IsNaN(lobes)) lobeCache[i, j] = lobes = Lobes(p);
                        float d = DistanceFrom(s, p, plain, cave.wobble, lobes);
                        if (d < f2[i, j]) f2[i, j] = d;
                    }
            }
            LoadTiming2D.Mark("cave:field");
            for (int k = 0; k < fills.Count; k++)
            {
                var fr = fills[k];
                float fround = fillRound[k];
                int i0 = Mathf.Max(0, Mathf.FloorToInt((fr.xMin - 1f - bounds.xMin) / cell)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((fr.xMax + 1f - bounds.xMin) / cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((fr.yMin - 1f - bounds.yMin) / cell)), j1 = Mathf.Min(ny - 1, Mathf.CeilToInt((fr.yMax + 1f - bounds.yMin) / cell));
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        // authored rock: rounded corners + a living irregularity that only eats inward
                        // (never grows over the walkable tops of surfaces embedded in it)
                        var p = new Vector2(bounds.xMin + i * cell, bounds.yMin + j * cell);
                        f2[i, j] = Mathf.Max(f2[i, j], -(BoxDistance(p, fr, fround) + cave.wobble * .3f * Noise(p)));
                    }
            }
            // the crust of solid ground is rock: the cave contour follows walkable tops exactly, so the
            // floor's own lip and the cave lip are one edge (no thin hollow just under floors)
            foreach (var sr in solidRock)
            {
                int i0 = Mathf.Max(0, Mathf.FloorToInt((sr.xMin - 1f - bounds.xMin) / cell)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((sr.xMax + 1f - bounds.xMin) / cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((sr.yMin - 1f - bounds.yMin) / cell)), j1 = Mathf.Min(ny - 1, Mathf.CeilToInt((sr.yMax + 1f - bounds.yMin) / cell));
                float sround = Mathf.Min(.3f, sr.width * .4f, sr.height * .4f);
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        var p = new Vector2(bounds.xMin + i * cell, bounds.yMin + j * cell);
                        f2[i, j] = Mathf.Max(f2[i, j], -BoxDistance(p, sr, sround));
                    }
            }
            // walls: lit rock faces instead of a tissue mesh shaded dark by depth; a slight living
            // irregularity eats at most .2 u into the collider
            foreach (var wr in wallRock)
            {
                int i0 = Mathf.Max(0, Mathf.FloorToInt((wr.xMin - 1f - bounds.xMin) / cell)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((wr.xMax + 1f - bounds.xMin) / cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((wr.yMin - 1f - bounds.yMin) / cell)), j1 = Mathf.Min(ny - 1, Mathf.CeilToInt((wr.yMax + 1f - bounds.yMin) / cell));
                float wround = Mathf.Min(.4f, wr.width * .4f);
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        var p = new Vector2(bounds.xMin + i * cell, bounds.yMin + j * cell);
                        float topKeep = Mathf.Clamp01((wr.yMax - p.y) / .8f);   // the walkable top stays exact
                        f2[i, j] = Mathf.Max(f2[i, j], -(BoxDistance(p, wr, wround) + .2f * topKeep * Noise(p)));
                    }
            }
            LoadTiming2D.Mark("cave:fills+rock");
            for (int i = 0; i < nx; i++) { f2[i, 0] = Mathf.Max(f2[i, 0], .5f); f2[i, ny - 1] = Mathf.Max(f2[i, ny - 1], .5f); }
            for (int j = 0; j < ny; j++) { f2[0, j] = Mathf.Max(f2[0, j], .5f); f2[nx - 1, j] = Mathf.Max(f2[nx - 1, j], .5f); }
            }
            if (!reuse) { cachedField = f2; cachedKey = key; cachedChunks = null; }
            field = f2; fieldOrigin = bounds.min; fieldCell = cell; fieldNx = nx; fieldNy = ny;

            var root = new GameObject("Living rock (carved caves)");
            root.transform.SetParent(parent, false);
            root.layer = LevelGeometry2D.GroundLayer;
            if (reuse && cachedChunks != null && cachedChunks.TrueForAll(c => c.mesh != null)) PlaceFill(root.transform, cachedChunks);
            else
            {
                cachedChunks = new List<(Mesh, Material, string)>();
                BuildFill(root.transform, f2, nx, ny, bounds.min, cell, cachedChunks);
            }
            LoadTiming2D.Mark($"cave:fill-mesh ({nx}x{ny})");
            var loops = Contours(f2, nx, ny, bounds.min, cell);
            LoadTiming2D.Mark("cave:contours");
            var info = root.AddComponent<CaveTerrainInfo2D>();
            info.Shapes = shapes.Count;
            foreach (var loop in loops)
            {
                if (loop.Count < 4) continue;
                var edge = new GameObject("Cave wall").AddComponent<EdgeCollider2D>();
                edge.gameObject.layer = LevelGeometry2D.GroundLayer;
                edge.transform.SetParent(root.transform, false);
                var pts = new List<Vector2>(loop) { loop[0] };
                edge.SetPoints(pts);
                edge.edgeRadius = .02f;
                info.Loops++;
                info.Length += Perimeter(loop);
                BuildRim(root.transform, loop, f2, nx, ny, bounds.min, cell);
            }
            Physics2D.SyncTransforms();
            return root;
        }

        // ------------------------------------------------------------------ shapes / distance field
        private static Shape Box(Rect r, float round, bool floorFlat, float noise) =>
            new Shape { Kind = Kind.Box, R = r, Round = Mathf.Min(round, r.width * .45f, r.height * .45f), FloorFlat = floorFlat, Noise = noise };

        private static Shape Capsule(Vector2 a, Vector2 b, float radius, float noise) =>
            new Shape { Kind = Kind.Capsule, A = a, B = b, Radius = radius, Noise = noise, R = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - radius, Mathf.Min(a.y, b.y) - radius, Mathf.Max(a.x, b.x) + radius, Mathf.Max(a.y, b.y) + radius) };

        /// <summary>
        /// A collider top covered by another solid (non one-way) ground collider is not walkable: sample
        /// just above its top at three points; buried when every sample is inside another solid.
        /// </summary>
        private static bool IsBuried(BoxCollider2D box, Bounds b)
        {
            int mask = 1 << LevelGeometry2D.GroundLayer;
            foreach (float u in new[] { .2f, .5f, .8f })
            {
                var p = new Vector2(Mathf.Lerp(b.min.x, b.max.x, u), b.max.y + .15f);
                bool covered = false;
                foreach (var c in Physics2D.OverlapPointAll(p, mask))
                    if (c != box && !c.isTrigger && !c.usedByEffector && c is BoxCollider2D && c.GetComponent<AbilityGate2D>() == null && c.GetComponent<FlowDoor2D>() == null)
                    { covered = true; break; }
                if (!covered) return false;
            }
            return true;
        }

        /// <summary>True when a solid ground collider occupies the jump gap just above the lower take-off.</summary>
        private static bool GapIsSolid(float x0, float x1, float low)
        {
            int mask = 1 << LevelGeometry2D.GroundLayer;
            foreach (float u in new[] { .25f, .5f, .75f })
                foreach (var c in Physics2D.OverlapPointAll(new Vector2(Mathf.Lerp(x0, x1, u), low + .4f), mask))
                    if (!c.isTrigger && !c.usedByEffector && c is BoxCollider2D && c.GetComponent<AbilityGate2D>() == null && c.GetComponent<FlowDoor2D>() == null)
                        return true;
            return false;
        }

        private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private static float Noise(Vector2 p) =>
            Mathf.PerlinNoise(p.x * .23f + 11.3f, p.y * .23f - 4.7f) * .65f + Mathf.PerlinNoise(p.x * .71f - 2.9f, p.y * .71f + 8.1f) * .35f;

        /// <summary>
        /// High-contrast outward growth for carved hollows: broad lobes plus a fine tissue ripple, so
        /// walls and ceilings read as organic masses instead of offset rectangles. Always &gt;= 0
        /// (the hollow only ever grows).
        /// </summary>
        private static float Lobes(Vector2 p)
        {
            float n = Noise(p);
            float fine = Mathf.PerlinNoise(p.x * 1.9f + 3.3f, p.y * 1.9f - 7.1f);
            return Mathf.Pow(n, 1.5f) * 1.7f + fine * .18f;
        }

        private static float BoxDistance(Vector2 p, Rect r, float round)
        {
            Vector2 c = r.center, h = Vector2.Max(r.size * .5f - Vector2.one * round, Vector2.zero);
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - h;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        /// <summary>Upper bound of <see cref="Lobes"/> (1.7 · n^1.5 + .18 · fine, n and fine about 0..1).</summary>
        private const float LobesMax = 2.2f;   // Unity's Perlin can overshoot 1 a little: a safe margin

        private static float PlainDistance(Shape s, Vector2 p)
        {
            if (s.Kind == Kind.Box) return BoxDistance(p, s.R, s.Round);
            Vector2 ab = s.B - s.A;
            float t = Mathf.Clamp01(Vector2.Dot(p - s.A, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return Vector2.Distance(p, s.A + ab * t) - s.Radius;
        }

        /// <summary><see cref="Distance"/> from a plain distance and lobes already computed (same result).</summary>
        private static float DistanceFrom(Shape s, Vector2 p, float plain, float wobble, float lobes)
        {
            if (s.Kind == Kind.Box)
            {
                float w = s.FloorFlat ? Mathf.Clamp01((p.y - s.R.yMin) / 1.4f) : 1f;
                return plain - wobble * s.Noise * w * lobes;
            }
            return plain - wobble * s.Noise * .6f * lobes;
        }

        private static float Distance(Shape s, Vector2 p, float wobble)
        {
            if (s.Kind == Kind.Box)
            {
                float d = BoxDistance(p, s.R, s.Round);
                // irregularity only enlarges the hollow; never below a flat floor
                float w = s.FloorFlat ? Mathf.Clamp01((p.y - s.R.yMin) / 1.4f) : 1f;
                return d - wobble * s.Noise * w * Lobes(p);
            }
            Vector2 ab = s.B - s.A;
            float t = Mathf.Clamp01(Vector2.Dot(p - s.A, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return Vector2.Distance(p, s.A + ab * t) - s.Radius - wobble * s.Noise * .6f * Lobes(p);
        }

        // ------------------------------------------------------------------ marching squares
        private static Vector2 Node(Vector2 origin, float cell, int i, int j) => origin + new Vector2(i * cell, j * cell);

        private static Vector2 Cross(Vector2 pa, Vector2 pb, float fa, float fb) => Vector2.Lerp(pa, pb, Mathf.Clamp01(fa / (fa - fb)));

        private static float Sample(float[,] f, int nx, int ny, Vector2 origin, float cell, Vector2 p)
        {
            float gx = Mathf.Clamp((p.x - origin.x) / cell, 0f, nx - 1.001f), gy = Mathf.Clamp((p.y - origin.y) / cell, 0f, ny - 1.001f);
            int i = (int)gx, j = (int)gy;
            float u = gx - i, v = gy - j;
            return Mathf.Lerp(Mathf.Lerp(f[i, j], f[i + 1, j], u), Mathf.Lerp(f[i, j + 1], f[i + 1, j + 1], u), v);
        }

        /// <summary>The rock meshes of an earlier identical build, placed again.</summary>
        private static void PlaceFill(Transform root, List<(Mesh mesh, Material material, string name)> chunks)
        {
            foreach (var (mesh, material, name) in chunks)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.sortingOrder = RockOrder;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static void BuildFill(Transform root, float[,] f, int nx, int ny, Vector2 origin, float cell,
            List<(Mesh mesh, Material material, string name)> record = null)
        {
            var material = OrganicTerrain2D.Mat("mass");
            var poly = new List<(Vector2 p, float d)>(8);
            // the region tint depends on x only: once per column, not per vertex (it parsed the colour of every area
            // for ~20 million vertices: 17 s of every start)
            var columnTint = new Color[nx];
            for (int i = 0; i < nx; i++) columnTint[i] = RegionTint(Node(origin, cell, i, 0));
            Color TintAt(Vector2 p) => columnTint[Mathf.Clamp(Mathf.RoundToInt((p.x - origin.x) / cell), 0, nx - 1)];
            // deep inside the mass every corner has the same darkness: a column of such cells is one quad
            const float Deep = 2.2f;
            bool IsDeep(int i, int j) => f[i, j] > Deep && f[i + 1, j] > Deep && f[i, j + 1] > Deep && f[i + 1, j + 1] > Deep;
            for (int ci = 0; ci < nx - 1; ci += ChunkCells)
                for (int cj = 0; cj < ny - 1; cj += ChunkCells)
                {
                    var verts = new List<Vector3>();
                    var colors = new List<Color>();
                    var uvs = new List<Vector2>();
                    var tris = new List<int>();
                    int jEnd = Mathf.Min(cj + ChunkCells, ny - 1);
                    for (int i = ci; i < Mathf.Min(ci + ChunkCells, nx - 1); i++)
                        for (int j = cj; j < jEnd; j++)
                        {
                            if (IsDeep(i, j))
                            {
                                int j1 = j;
                                while (j1 + 1 < jEnd && IsDeep(i, j1 + 1)) j1++;
                                int q = verts.Count;
                                foreach (var c in new[] { Node(origin, cell, i, j), Node(origin, cell, i + 1, j), Node(origin, cell, i + 1, j1 + 1), Node(origin, cell, i, j1 + 1) })
                                {
                                    verts.Add(c);
                                    uvs.Add(c / 5.5f);
                                    colors.Add(new Color(.14f, .14f * .95f, .14f * .97f, 1f) * TintAt(c));
                                }
                                tris.Add(q); tris.Add(q + 2); tris.Add(q + 1);
                                tris.Add(q); tris.Add(q + 3); tris.Add(q + 2);
                                j = j1;
                                continue;
                            }
                            poly.Clear();
                            for (int k = 0; k < 4; k++)
                            {
                                int ai = i + (k == 1 || k == 2 ? 1 : 0), aj = j + (k >= 2 ? 1 : 0);
                                int k2 = (k + 1) & 3;
                                int bi = i + (k2 == 1 || k2 == 2 ? 1 : 0), bj = j + (k2 >= 2 ? 1 : 0);
                                float fa = f[ai, aj], fb = f[bi, bj];
                                Vector2 pa = Node(origin, cell, ai, aj), pb = Node(origin, cell, bi, bj);
                                if (fa > 0f) poly.Add((pa, fa));
                                if ((fa > 0f) != (fb > 0f)) poly.Add((Cross(pa, pb, fa, fb), 0f));
                            }
                            if (poly.Count < 3) continue;
                            int baseIndex = verts.Count;
                            foreach (var (p, d) in poly)
                            {
                                verts.Add(p);
                                uvs.Add(p / 5.5f);
                                // lit flesh at the surface falling into deep shadow inside the mass
                                float v = Mathf.Lerp(1f, .14f, Mathf.Clamp01(d / 2.2f));
                                colors.Add(new Color(v, v * .95f, v * .97f, 1f) * TintAt(p));
                            }
                            for (int k = 1; k < poly.Count - 1; k++) { tris.Add(baseIndex); tris.Add(baseIndex + k + 1); tris.Add(baseIndex + k); }
                        }
                    if (tris.Count == 0) continue;
                    var go = new GameObject($"Rock chunk {ci / ChunkCells},{cj / ChunkCells}");
                    go.transform.SetParent(root, false);
                    var mf = go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    // the rock takes the texture set of the region its chunk sits in (Bosque Respirante: lilac)
                    float chunkX = origin.x + (ci + ChunkCells * .5f) * cell;
                    OrganicTerrain2D.Variant = tintLayout != null ? tintLayout.TerrainVariantAt(chunkX) : null;
                    mr.sharedMaterial = string.IsNullOrEmpty(OrganicTerrain2D.Variant) ? material : OrganicTerrain2D.Mat("mass");
                    OrganicTerrain2D.Variant = null;
                    mr.sortingOrder = RockOrder;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var mesh = new Mesh { name = go.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.SetVertices(verts);
                    mesh.SetColors(colors);
                    mesh.SetUVs(0, uvs);
                    mesh.SetTriangles(tris, 0);
                    var normals = new Vector3[verts.Count];
                    var tangents = new Vector4[verts.Count];
                    for (int k = 0; k < normals.Length; k++) { normals[k] = new Vector3(0f, 0f, -1f); tangents[k] = new Vector4(1f, 0f, 0f, -1f); }
                    mesh.normals = normals;
                    mesh.tangents = tangents;
                    mesh.RecalculateBounds();
                    mf.sharedMesh = mesh;
                    record?.Add((mesh, mr.sharedMaterial, go.name));
                }
        }

        /// <summary>Closed iso-contours (rock/hollow boundary) chained from per-cell segments.</summary>
        private static List<List<Vector2>> Contours(float[,] f, int nx, int ny, Vector2 origin, float cell)
        {
            long Key(int i0, int j0, int i1, int j1)
            {
                long a = (long)i0 * ny + j0, b = (long)i1 * ny + j1;
                return a < b ? a * nx * ny + b : b * nx * ny + a;
            }
            var points = new Dictionary<long, Vector2>();
            var next = new Dictionary<long, long>();
            var walk = new List<(bool crossing, long key)>(8);
            for (int i = 0; i < nx - 1; i++)
                for (int j = 0; j < ny - 1; j++)
                {
                    walk.Clear();
                    bool any = false, all = true;
                    for (int k = 0; k < 4; k++)
                    {
                        int ai = i + (k == 1 || k == 2 ? 1 : 0), aj = j + (k >= 2 ? 1 : 0);
                        bool r = f[ai, aj] > 0f; any |= r; all &= r;
                    }
                    if (!any || all) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int ai = i + (k == 1 || k == 2 ? 1 : 0), aj = j + (k >= 2 ? 1 : 0);
                        int k2 = (k + 1) & 3;
                        int bi = i + (k2 == 1 || k2 == 2 ? 1 : 0), bj = j + (k2 >= 2 ? 1 : 0);
                        float fa = f[ai, aj], fb = f[bi, bj];
                        if (fa > 0f) walk.Add((false, 0));
                        if ((fa > 0f) != (fb > 0f))
                        {
                            long key = Key(ai, aj, bi, bj);
                            if (!points.ContainsKey(key)) points[key] = Cross(Node(origin, cell, ai, aj), Node(origin, cell, bi, bj), fa, fb);
                            walk.Add((true, key));
                        }
                    }
                    for (int k = 0; k < walk.Count; k++)
                    {
                        var a = walk[k];
                        var b = walk[(k + 1) % walk.Count];
                        if (a.crossing && b.crossing) next[a.key] = b.key;
                    }
                }
            var loops = new List<List<Vector2>>();
            var visited = new HashSet<long>();
            foreach (var start in next.Keys)
            {
                if (visited.Contains(start)) continue;
                var loop = new List<Vector2>();
                long k = start;
                int guard = 0;
                while (!visited.Contains(k) && guard++ < 400000)
                {
                    visited.Add(k);
                    loop.Add(points[k]);
                    if (!next.TryGetValue(k, out k)) break;
                }
                loops.Add(Simplify(loop, .03f));
            }
            return loops;
        }

        private static List<Vector2> Simplify(List<Vector2> loop, float tolerance)
        {
            if (loop.Count < 8) return loop;
            var result = new List<Vector2> { loop[0] };
            for (int i = 1; i < loop.Count - 1; i++)
            {
                Vector2 a = result[result.Count - 1], b = loop[i], c = loop[i + 1];
                float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y));
                if (area > tolerance * Vector2.Distance(a, c) || Vector2.Distance(a, b) > .9f) result.Add(b);
            }
            result.Add(loop[loop.Count - 1]);
            return result;
        }

        private static float Perimeter(List<Vector2> loop)
        {
            float s = 0f;
            for (int i = 0; i < loop.Count; i++) s += Vector2.Distance(loop[i], loop[(i + 1) % loop.Count]);
            return s;
        }

        // ------------------------------------------------------------------ fleshy rim + ceiling life
        private static void BuildRim(Transform root, List<Vector2> loop, float[,] f, int nx, int ny, Vector2 origin, float cell)
        {
            int n = loop.Count;
            var intoRock = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 p = loop[i];
                const float e = .08f;
                var g = new Vector2(Sample(f, nx, ny, origin, cell, p + Vector2.right * e) - Sample(f, nx, ny, origin, cell, p - Vector2.right * e),
                                    Sample(f, nx, ny, origin, cell, p + Vector2.up * e) - Sample(f, nx, ny, origin, cell, p - Vector2.up * e));
                intoRock[i] = g.sqrMagnitude > 1e-8f ? g.normalized : Vector2.down;
            }
            Band(root, "Cave glow", "surface_glow", GlowOrder, loop, intoRock, 0f, 1.05f, true);
            Band(root, "Cave flesh lip", "flesh_rim", RimOrder, loop, intoRock, .06f, .32f, false);

            float run = 0f;
            for (int i = 1; i < n; i++)
            {
                run += Vector2.Distance(loop[i], loop[i - 1]);
                if (run < 3.1f || intoRock[i].y < .8f) continue;
                run = 0f;
                int seed = Mathf.Abs(Mathf.RoundToInt(loop[i].x * 13f + loop[i].y * 7f));
                if (seed % 3 == 0) continue;
                var d = new GeoDecor2D { type = "tendrils", x = loop[i].x, y = loop[i].y - .55f, h = 1.1f + (seed % 5) * .12f, order = RimOrder + 1, speed = .6f + (seed % 4) * .15f, color = TendrilColor(loop[i].x) };
                LevelGeometry2D.Decor(d, root);
            }
        }

        /// <summary>
        /// Lit surface band along a cave contour. The band is split wherever the region's texture set
        /// changes (Mar Carmesí / Bosque Respirante), sharing the boundary point so the strip stays continuous.
        /// </summary>
        private static void Band(Transform root, string name, string texture, int order, List<Vector2> loop, Vector2[] intoRock,
            float outward, float depth, bool shadeByFacing)
        {
            int n = loop.Count;
            if (n < 2) return;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            string segVariant = null;
            float length = 0f;
            int part = 0;

            void AddPoint(int k, float len)
            {
                Vector2 p = loop[k], into = intoRock[k];
                verts.Add(p - into * outward);
                verts.Add(p + into * depth);
                float u = len / 3.2f;
                uvs.Add(new Vector2(u, 1f));
                uvs.Add(new Vector2(u, 0f));
                // floors (rock below) catch the light; ceilings and overhangs stay dim
                float facing = Mathf.Clamp01(-into.y * .5f + .5f);
                float lit = shadeByFacing ? Mathf.Lerp(.4f, 1f, facing) : Mathf.Lerp(.68f, 1f, facing);
                var col = new Color(lit, lit, lit, 1f) * RegionTint(p);
                colors.Add(col);
                colors.Add(col);
                int count = verts.Count / 2;
                if (count > 1)
                {
                    int b = (count - 1) * 2;
                    tris.AddRange(new[] { b - 2, b, b - 1, b - 1, b, b + 1, b - 2, b - 1, b, b - 1, b + 1, b });
                }
            }

            void Flush()
            {
                if (tris.Count > 0)
                {
                    OrganicTerrain2D.Variant = segVariant;
                    var material = OrganicTerrain2D.Mat(texture);
                    OrganicTerrain2D.Variant = null;
                    var go = new GameObject(part == 0 ? name : $"{name} ({part})");
                    go.transform.SetParent(root, false);
                    var mf = go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    mr.sortingOrder = order;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var mesh = new Mesh { name = go.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.SetVertices(verts);
                    mesh.SetUVs(0, uvs);
                    mesh.SetColors(colors);
                    mesh.SetTriangles(tris, 0);
                    mesh.RecalculateBounds();
                    mf.sharedMesh = mesh;
                    part++;
                }
                verts.Clear(); uvs.Clear(); colors.Clear(); tris.Clear();
            }

            for (int i = 0; i <= n; i++)
            {
                int k = i % n;
                if (i > 0) length += Vector2.Distance(loop[k], loop[(i - 1) % n]);
                string variant = tintLayout != null ? tintLayout.TerrainVariantAt(loop[k].x) : null;
                if (i == 0) segVariant = variant;
                else if (variant != segVariant)
                {
                    // close this region's strip at the boundary and start the next one from the same point
                    AddPoint(k, length);
                    Flush();
                    segVariant = variant;
                }
                AddPoint(k, length);
            }
            Flush();
        }
    }

    /// <summary>Runtime facts about the carved cave (tests, debugging).</summary>
    public sealed class CaveTerrainInfo2D : MonoBehaviour
    {
        public int Shapes;
        public int Loops;
        public float Length;
    }
}
