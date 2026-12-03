using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable] public sealed class GeoSolid2D { public float x0, x1, top, bottom; public string style = "tissue"; }
    [Serializable]
    public sealed class GeoPlatform2D
    {
        public float x0, x1, top;
        /// <summary>Hand-authored anatomy: auto | branch | nodule | membrane (auto probes nearby solids).</summary>
        public string kind;
        /// <summary>Illustrated skin (Resources/Npcs/Village path, e.g. "act4/pad_a") drawn instead of the generated surface.</summary>
        public string art;
        /// <summary>Where the walkable top lies in the art, as a fraction of its height from the top edge (0 = the very top).</summary>
        public float artTop = .08f;
        /// <summary>Art width relative to the collider (the painted rim overhangs the walkable span a little).</summary>
        public float artScale = 1.12f;

        public SurfaceKind2D Kind => kind switch
        {
            "branch" => SurfaceKind2D.Branch,
            "nodule" => SurfaceKind2D.Nodule,
            "membrane" => SurfaceKind2D.Membrane,
            _ => SurfaceKind2D.Auto,
        };
    }
    [Serializable] public sealed class GeoBridge2D { public string id; public float x0, x1, top, leverX, leverY; public string label; }
    [Serializable]
    public sealed class GeoDecor2D
    {
        public string type;          // conduit | sac | hut | lantern | tendrils | motes | drips | light | glow | piece | landmark
        public float x, y, w = 2f, h = 1f, rot;
        public float scale = 1f;
        public string color;
        public string style;         // home: luma | daren | sira | orven | common; piece/landmark: file in Resources/Npcs/Village
        public int order = -10;
        public float speed = 1f;
        public int count = 10;
        public string requiresFlag;  // shown only once this story flag exists (the stricken version of a room)
        public string hideFlag;      // gone once this story flag exists (the clean version of a room)
    }
    [Serializable]
    public sealed class GeoSet2D
    {
        public string[] disable;
        public GeoSolid2D[] solids;
        public GeoPlatform2D[] platforms;
        public GeoBridge2D[] bridges;
        public GeoDecor2D[] decor;
        public GeoMover2D[] movers;
        public GeoGate2D[] gates;
        public GeoPulse2D[] pulses;
        public GeoCurrent2D[] currents;   // Acto II air currents
        public GeoKill2D[] killZones;
        public GeoKill2D[] acid;        // permanent acid channels (x0..x1 at ground y)
        public bool backdrop = true;
        /// <summary>Scene-authored ground left of this x is re-dressed in the living-organism language.</summary>
        public float restyleMaxX = float.NegativeInfinity;
        /// <summary>Areas whose rooms get an anatomical cavity wall (polished areas first).</summary>
        public string[] chamberAreas;
        /// <summary>Carved living-rock caves (chambers + corridors) enclosing the rooms.</summary>
        public GeoCave2D cave;
        /// <summary>Sealed organic doors opened by story/puzzle flags.</summary>
        public GeoDoor2D[] doors;
        /// <summary>Organic valves that set a flag when turned.</summary>
        public GeoValve2D[] valves;
        /// <summary>Scene objects whose renderers are hidden (art replaced by data-built terrain).</summary>
        public string[] hide;
    }

    /// <summary>
    /// Builds additional level geometry and living decoration from layout data at runtime:
    /// solid tissue blocks (ground layer 8) with tiled interior and glowing crust, one-way
    /// membrane platforms, unlockable shortcut bridges, animated decor (pulsing sacs, flowing
    /// conduits, swaying tendrils, drifting motes, fluid drips, 2D lights) and a deep tiled
    /// backdrop that follows the camera. Scene colliders can be disabled by name to open the map.
    /// </summary>
    public static class LevelGeometry2D
    {
        public const int GroundLayer = 8;
        private static readonly Dictionary<string, Sprite> tiled = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => tiled.Clear();

        private static Sprite Tiled(string name, float pixelsPerUnit)
        {
            string key = name + pixelsPerUnit;
            if (tiled.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("World/" + name);
            if (tex == null) return WorldArt2D.Get(name);
            tex.wrapMode = TextureWrapMode.Repeat;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            tiled[key] = s;
            return s;
        }

        private static SpriteRenderer TiledRenderer(string name, Transform parent, string sprite, float ppu, Vector2 size, Vector3 localPos, int order, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Tiled(sprite, ppu);
            r.drawMode = SpriteDrawMode.Tiled;
            r.tileMode = SpriteTileMode.Continuous;
            r.size = size;
            r.sortingOrder = order;
            r.color = tint ?? Color.white;
            return r;
        }

        public static void Build(GeoSet2D set, Transform root) => Build(set, root, null);

        public static void Build(GeoSet2D set, Transform root, LevelLayout2D layout)
        {
            if (set == null) return;
            tintLayout = layout;
            if (set.disable != null)
                foreach (var name in set.disable)
                {
                    var go = GameObject.Find(name);
                    if (go == null) { Debug.LogWarning($"[LevelGeometry2D] '{name}' not found to disable."); continue; }
                    foreach (var c in go.GetComponents<Collider2D>()) c.enabled = false;
                }
            if (set.hide != null)
                foreach (var name in set.hide)
                {
                    var go = GameObject.Find(name);
                    if (go == null) { Debug.LogWarning($"[LevelGeometry2D] '{name}' not found to hide."); continue; }
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                }
            // scene placeholders (TEMP_* sprites) never reach the screen; owners with real art replace them
            foreach (var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
                if (r.enabled && r.sprite != null && r.sprite.name.StartsWith("TEMP_") && r.GetComponentInParent<BiologicalSamplePickup2D>() == null)
                {
                    r.enabled = false;
                    Debug.Log($"[LevelGeometry2D] hid scene placeholder '{r.name}' ({r.sprite.name}).");
                }
            LoadTiming2D.Mark("placeholders");
            // colliders first; visuals afterwards so touching blocks fuse into one continuous mass
            var masses = new List<Rect>();
            if (set.solids != null)
                foreach (var s in set.solids)
                {
                    Solid(s, root, false);
                    masses.Add(Rect.MinMaxRect(Mathf.Min(s.x0, s.x1), Mathf.Min(s.top, s.bottom), Mathf.Max(s.x0, s.x1), Mathf.Max(s.top, s.bottom)));
                }
            Physics2D.SyncTransforms();   // surfaces probe the solids around them to choose their anatomy
            RestyleScenePlatforms(root, set.restyleMaxX, masses);
            BuildMasses(root, masses);
            Physics2D.SyncTransforms();
            LoadTiming2D.Mark("solids");
            if (set.platforms != null)
                foreach (var p in set.platforms)
                {
                    if (!string.IsNullOrEmpty(p.art) && VillagePiece2D.Exists(p.art)) ArtPlatform(p, root);
                    else Platform(p.x0, p.x1, p.top, root, "Membrane platform", p.Kind, true);
                }
            if (set.bridges != null) foreach (var b in set.bridges) ShortcutBridge2D.Create(b, root);
            if (set.movers != null) foreach (var m in set.movers) MovingPlatform2D.Create(m, root);
            if (set.gates != null) foreach (var g in set.gates) AbilityGate2D.Create(g, root);
            if (set.pulses != null) foreach (var p in set.pulses) PulseMembrane2D.Create(p, root);
            if (set.currents != null) foreach (var c in set.currents) AirCurrent2D.Create(c, root);
            if (set.killZones != null) foreach (var k in set.killZones) KillZone(k, root);
            WorldEdges(layout, root);
            LoadTiming2D.Mark("platforms+mechanisms");
            if (set.acid != null)
                foreach (var a in set.acid)
                    for (float x = Mathf.Min(a.x0, a.x1) + .8f; x <= Mathf.Max(a.x0, a.x1) - .6f; x += 1.4f)
                        AcidPuddle2D.CreatePermanent(new Vector2(x, a.y)).transform.SetParent(root, true);
            if (set.decor != null) foreach (var d in set.decor) Decor(d, root);
            LoadTiming2D.Mark("decor");
            if (set.doors != null) foreach (var d in set.doors) FlowDoor2D.Create(d, root);
            if (set.valves != null) foreach (var v in set.valves) FlowValve2D.Create(v, root);
            // last: the caves are carved around every walkable surface built above (and the scene's)
            Physics2D.SyncTransforms();
            LoadTiming2D.Mark("doors+valves");
            CaveTerrain2D.Build(set.cave, layout?.rooms, layout, root);
            LoadTiming2D.Mark("cave");
            if (set.backdrop) DeepBackdrop2D.Ensure();
            AtmosphereFx2D.Ensure(layout?.rooms);
        }

        public static GameObject Solid(GeoSolid2D s, Transform root) => Solid(s, root, true);

        public static GameObject Solid(GeoSolid2D s, Transform root, bool visual)
        {
            float w = Mathf.Abs(s.x1 - s.x0), h = Mathf.Abs(s.top - s.bottom);
            var go = new GameObject($"Tissue block [{s.x0:0.#}..{s.x1:0.#}]");
            go.layer = GroundLayer;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((s.x0 + s.x1) * .5f, (s.top + s.bottom) * .5f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, h);
            if (!visual) return go;
            // living-tissue mesh (thin slabs and ceilings get hanging lobes underneath)
            int seed = Mathf.Abs(Mathf.RoundToInt(s.x0 * 7f + s.top * 13f)) % 997;
            OrganicTerrain2D.Variant = tintLayout != null ? tintLayout.TerrainVariantAt((s.x0 + s.x1) * .5f) : null;
            OrganicTerrain2D.BuildSolid(go.transform, Mathf.Min(s.x0, s.x1), Mathf.Max(s.x0, s.x1), Mathf.Max(s.top, s.bottom), Mathf.Min(s.top, s.bottom), seed, h < 2.6f);
            OrganicTerrain2D.Variant = null;
            return go;
        }

        /// <summary>
        /// Re-dresses the scene's own ground (painted platforms, flat floors) with the living-organism
        /// language inside the polished area. Colliders are untouched; only their sprites are hidden.
        /// </summary>
        /// <summary>Fuses blocks that touch at the same height and builds one living mass per group.</summary>
        private static void BuildMasses(Transform root, List<Rect> masses)
        {
            masses.Sort((a, b) => a.xMin.CompareTo(b.xMin));
            var merged = new List<Rect>();
            foreach (var r in masses)
            {
                bool fused = false;
                for (int i = 0; i < merged.Count; i++)
                {
                    var m = merged[i];
                    if (Mathf.Abs(m.yMax - r.yMax) < .06f && r.xMin <= m.xMax + .3f && r.xMax >= m.xMin - .3f)
                    {
                        var union = Rect.MinMaxRect(Mathf.Min(m.xMin, r.xMin), Mathf.Min(m.yMin, r.yMin), Mathf.Max(m.xMax, r.xMax), m.yMax);
                        // only blocks that read as one mass fuse (floor segments); a tall wall meeting a thin vault at the
                        // same top must not become one solid rectangle hiding the whole room between them
                        if (union.width * union.height > (m.width * m.height + r.width * r.height) * 1.3f + 1f) continue;
                        merged[i] = union;
                        fused = true;
                        break;
                    }
                }
                if (!fused) merged.Add(r);
            }
            var parent = new GameObject("Living masses").transform;
            parent.SetParent(root, false);
            foreach (var r in merged)
            {
                var holder = new GameObject($"Mass [{r.xMin:0.#}..{r.xMax:0.#}]").transform;
                holder.SetParent(parent, false);
                holder.position = new Vector3(r.center.x, r.center.y, 0f);
                int seed = Mathf.Abs(Mathf.RoundToInt(r.xMin * 7f + r.yMax * 13f)) % 997;
                OrganicTerrain2D.BuildSolid(holder, r.xMin, r.xMax, r.yMax, r.yMin, seed, r.height < 2.6f);
            }
        }

        private static void RestyleScenePlatforms(Transform root, float maxX, List<Rect> masses)
        {
            if (float.IsNegativeInfinity(maxX)) return;
            foreach (var box in UnityEngine.Object.FindObjectsByType<BoxCollider2D>())
            {
                if (box.isTrigger || !box.enabled || box.gameObject.layer != GroundLayer || box.transform.IsChildOf(root)) continue;
                if (box.GetComponentInParent<Characters.CharacterMotor2D>() != null || box.GetComponentInParent<CombatHealth2D>() != null) continue;
                var b = box.bounds;
                if (b.min.x > maxX) continue;
                foreach (var sr in box.GetComponentsInChildren<SpriteRenderer>()) sr.enabled = false;
                if (box.TryGetComponent(out SpriteRenderer own)) own.enabled = false;
                var holder = new GameObject($"Restyled [{box.name}]").transform;
                holder.SetParent(root, false);
                holder.position = new Vector3(b.center.x, b.center.y, 0f);
                int seed = Mathf.Abs(Mathf.RoundToInt(b.min.x * 7f + b.max.y * 13f)) % 997;
                if (box.usedByEffector) OrganicTerrain2D.BuildSurface(holder, b.min.x, b.max.x, b.max.y, seed, SurfaceKind2D.Auto, true);
                else { UnityEngine.Object.Destroy(holder.gameObject); masses.Add(Rect.MinMaxRect(b.min.x, Mathf.Min(b.min.y, b.max.y - 2.4f), b.max.x, b.max.y)); }
            }
        }

        /// <summary>
        /// Invisible walls at both ends of the map (outside every room) and an abyss net under all of it: nothing can
        /// walk or fall out of the world. The rooms of the layout define the playable extent.
        /// </summary>
        private static void WorldEdges(LevelLayout2D layout, Transform root)
        {
            if (layout?.rooms == null || layout.rooms.Length == 0) return;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var r in layout.rooms)
            {
                var rect = r.Rect;
                x0 = Mathf.Min(x0, rect.xMin); x1 = Mathf.Max(x1, rect.xMax);
                y0 = Mathf.Min(y0, rect.yMin); y1 = Mathf.Max(y1, rect.yMax);
            }
            var edges = new GameObject("World edges").transform;
            edges.SetParent(root, false);
            float bottom = y0 - 24f, top = y1 + 14f;
            foreach (var (name, cx) in new[] { ("World edge (west)", x0 - 1.6f), ("World edge (east)", x1 + 1.6f) })
            {
                var go = new GameObject(name);
                go.layer = GroundLayer;
                go.transform.SetParent(edges, false);
                go.transform.position = new Vector3(cx, (bottom + top) * .5f, 0f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(2f, top - bottom);
            }
            var sky = new GameObject("World edge (sky)");
            sky.layer = GroundLayer;
            sky.transform.SetParent(edges, false);
            sky.transform.position = new Vector3((x0 + x1) * .5f, top + .5f, 0f);
            sky.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0 + 6f, 1f);
            KillZone(new GeoKill2D { x0 = x0 - 4f, x1 = x1 + 4f, y = y0 - 12f }, edges);
        }

        /// <summary>Safety net under the whole map: a fall here returns the protagonist to safe ground.</summary>
        public static GameObject KillZone(GeoKill2D k, Transform root)
        {
            var go = new GameObject($"Abyss fall zone [{k.x0:0.#}..{k.x1:0.#}]");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((k.x0 + k.x1) * .5f, k.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(Mathf.Abs(k.x1 - k.x0), 1.2f);
            go.AddComponent<FallDeathZone2D>();
            return go;
        }

        public static GameObject Platform(float x0, float x1, float top, Transform root, string name) =>
            Platform(x0, x1, top, root, name, SurfaceKind2D.Auto, true);

        public static GameObject Platform(float x0, float x1, float top, Transform root, string name, SurfaceKind2D kind, bool supports)
        {
            float w = Mathf.Abs(x1 - x0);
            var go = new GameObject($"{name} [{x0:0.#}..{x1:0.#}]");
            go.layer = GroundLayer;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((x0 + x1) * .5f, top - .15f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, .3f);
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            int seed = Mathf.Abs(Mathf.RoundToInt(x0 * 11f + top * 17f)) % 997;
            OrganicTerrain2D.Variant = tintLayout != null ? tintLayout.TerrainVariantAt((x0 + x1) * .5f) : null;
            OrganicTerrain2D.BuildSurface(go.transform, Mathf.Min(x0, x1), Mathf.Max(x0, x1), top, seed, kind, supports);
            OrganicTerrain2D.Variant = null;
            ApplyRegionTint(go, (x0 + x1) * .5f);
            return go;
        }

        /// <summary>
        /// A one-way platform drawn with an illustrated piece (Acto IV sheets): the same collider and effector as a generated
        /// platform; the art is scaled to the span and seated so its painted walkable top meets the collider top.
        /// </summary>
        public static GameObject ArtPlatform(GeoPlatform2D p, Transform root)
        {
            float x0 = Mathf.Min(p.x0, p.x1), x1 = Mathf.Max(p.x0, p.x1), w = x1 - x0;
            var go = new GameObject($"Art platform {p.art} [{x0:0.#}..{x1:0.#}]");
            go.layer = GroundLayer;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((x0 + x1) * .5f, p.top - .15f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, .3f);
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            var tex = Resources.Load<Texture2D>("Npcs/Village/" + p.art);
            float artWidth = w * Mathf.Max(.5f, p.artScale);
            float ppu = tex.width / Mathf.Max(.1f, artWidth);
            var r = NpcArt2D.Part("Village/" + p.art, go.transform, new Vector2(.5f, 1f - Mathf.Clamp01(p.artTop)), new Vector2(0f, .15f), ppu, 1f, -6);
            ApplyRegionTint(go, (x0 + x1) * .5f);
            return go;
        }

        /// <summary>Region colour of the level being built (area rockTint), applied to generated surfaces.</summary>
        private static LevelLayout2D tintLayout;

        /// <summary>
        /// Tints the generated meshes and sprites under <paramref name="go"/> with the region's rock tint
        /// (Bosque Respirante: lung lilac). The Mar Carmesí has no tint, so Act I is untouched.
        /// </summary>
        public static void ApplyRegionTint(GameObject go, float x)
        {
            if (tintLayout == null || go == null) return;
            Color tint = tintLayout.RockTintAt(x);
            if (tint == Color.white) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var cols = mesh.colors;
                if (cols == null || cols.Length != mesh.vertexCount) { cols = new Color[mesh.vertexCount]; for (int i = 0; i < cols.Length; i++) cols[i] = Color.white; }
                for (int i = 0; i < cols.Length; i++) cols[i] *= tint;
                mesh.colors = cols;
            }
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.color *= tint;
        }

        private static Color ParseColor(string hex, Color fallback) =>
            !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        public static void Decor(GeoDecor2D d, Transform root)
        {
            if (string.IsNullOrEmpty(d.requiresFlag) && string.IsNullOrEmpty(d.hideFlag)) { DecorCore(d, root); return; }
            var holder = FlagPresence2D.Holder(root, d.requiresFlag, d.hideFlag, d.type + " " + d.style);
            DecorCore(d, holder);
            holder.GetComponent<FlagPresence2D>().Refresh();
        }

        private static void DecorCore(GeoDecor2D d, Transform root)
        {
            var go = new GameObject($"Decor - {d.type}");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(d.x, d.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, d.rot);
            Color tint = ParseColor(d.color, Color.white);
            switch (d.type)
            {
                case "conduit":
                {
                    // living vessel along the conduit's axis (rotated by d.rot)
                    var axis = (Vector2)(Quaternion.Euler(0f, 0f, d.rot) * Vector3.right) * d.w * .5f;
                    var c = new Vector2(d.x, d.y);
                    go.transform.rotation = Quaternion.identity;
                    OrganicTerrain2D.BuildVessel(go.transform, c - axis, c + axis, Mathf.Max(.4f, d.h), Mathf.Abs(Mathf.RoundToInt(d.x * 3f + d.y * 5f)) % 997, d.order, tint * new Color(.85f, .75f, .8f, 1f));
                    break;
                }
                case "piece":
                    VillagePiece2D.Create(d, go.transform);
                    break;
                case "home" when VillageHome2D.Available:
                    VillageHome2D.Create(d, go.transform);
                    break;
                case "cord":
                {
                    // a thin living cord (Act III): hangs from y down h units with a fixed width, so a long cord stays slender
                    var r = WorldArt2D.CreateSprite("deco_tendrils", go.transform, Vector3.zero, d.h, tint, d.order);
                    float width = d.w > 0f ? d.w : .35f;
                    r.transform.localScale = new Vector3(width / Mathf.Max(.01f, r.sprite.bounds.size.x), r.transform.localScale.y, 1f);
                    go.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Sway, d.speed * .5f, r);
                    break;
                }
                case "home":
                case "sac":
                case "hut":
                case "lantern":
                case "tendrils":
                case "glow":
                {
                    string sprite = d.type == "glow" ? "glow_soft" : d.type == "home" ? "deco_hut" : "deco_" + d.type;
                    var r = WorldArt2D.CreateSprite(sprite, go.transform, Vector3.zero, d.h * d.scale, tint, d.order);
                    var mode = d.type == "sac" ? DecorAnimator2D.Mode.Pulse : d.type == "tendrils" || d.type == "lantern" ? DecorAnimator2D.Mode.Sway : DecorAnimator2D.Mode.Breathe;
                    go.AddComponent<DecorAnimator2D>().Setup(mode, d.speed, r);
                    if (d.type == "lantern") WorldPickup2D.AddGlow(go, new Color(1f, .78f, .5f), 2.4f * d.scale, .9f).transform.localPosition = new Vector3(0f, -d.h * .3f, 0f);
                    if (d.type == "hut" || d.type == "home") WorldPickup2D.AddGlow(go, new Color(1f, .75f, .5f), 2.2f * d.scale, .7f);
                    break;
                }
                case "pillar":
                {
                    // organic tissue column without collision (hides seams between scene art and data-built areas)
                    var pillar = OrganicTerrain2D.BuildSolid(go.transform, d.x - d.w * .5f, d.x + d.w * .5f, d.y + d.h * .5f, d.y - d.h * .5f, 77, false);
                    foreach (var mr in pillar.GetComponentsInChildren<MeshRenderer>()) mr.sortingOrder = d.order;
                    pillar.GetComponent<OrganicSurface2D>()?.SetTint(tint);
                    break;
                }
                case "flowers":
                {
                    // bioluminescent lumen flowers (Luma's corner): stems swaying, glowing blooms
                    int n = Mathf.Max(3, d.count);
                    for (int i = 0; i < n; i++)
                    {
                        float fx = (i - (n - 1) * .5f) * (d.w / n) + Mathf.Sin(i * 7.3f) * .12f;
                        float fh = d.h * (.7f + .3f * Mathf.Abs(Mathf.Sin(i * 3.1f)));
                        var stem = new GameObject("Lumen flower");
                        stem.transform.SetParent(go.transform, false);
                        stem.transform.localPosition = new Vector3(fx, 0f, 0f);
                        var stemRenderer = WorldArt2D.CreateSprite("deco_tendrils", stem.transform, new Vector3(0f, fh * .5f, 0f), fh, new Color(.55f, .85f, .7f, 1f), d.order);
                        var bloom = WorldArt2D.CreateSprite("glow_soft", stem.transform, new Vector3(0f, fh, 0f), .38f * d.scale, tint, d.order + 1);
                        stem.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Sway, d.speed * (.8f + .1f * i), stemRenderer);
                        bloom.gameObject.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Breathe, d.speed * 1.3f, bloom);
                    }
                    WorldPickup2D.AddGlow(go, tint, 1.6f * d.scale, .55f).transform.localPosition = new Vector3(0f, d.h * .8f, 0f);
                    break;
                }
                case "mites":
                    go.AddComponent<AmbientCritters2D>().Setup(new Vector2(d.w, d.h), d.count, tint, d.order);
                    break;
                case "shaft":
                    AmbientLife2D.Shaft(go.transform, new Vector2(d.x, d.y), d.w, d.h, d.rot, tint);
                    break;
                case "landmark":
                    LandmarkParallax2D.Create(go.transform, d);
                    break;
                case "motes":
                    go.AddComponent<AmbientMotes2D>().Setup(new Vector2(d.w, d.h), d.count, tint, d.order, false);
                    break;
                case "drips":
                    go.AddComponent<AmbientMotes2D>().Setup(new Vector2(d.w, d.h), d.count, tint, d.order, true);
                    break;
                case "light":
                {
                    var light = WorldPickup2D.AddGlow(go, tint, d.w, d.scale);
                    go.AddComponent<DecorAnimator2D>().SetupLight(light, d.speed);
                    break;
                }
            }
        }
    }
}
