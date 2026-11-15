using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    [Serializable] public sealed class GeoSolid2D { public float x0, x1, top, bottom; public string style = "tissue"; }
    [Serializable] public sealed class GeoPlatform2D { public float x0, x1, top; }
    [Serializable] public sealed class GeoBridge2D { public string id; public float x0, x1, top, leverX, leverY; public string label; }
    [Serializable]
    public sealed class GeoDecor2D
    {
        public string type;          // conduit | sac | hut | lantern | tendrils | motes | drips | light | glow
        public float x, y, w = 2f, h = 1f, rot;
        public float scale = 1f;
        public string color;
        public int order = -10;
        public float speed = 1f;
        public int count = 10;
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
        public GeoKill2D[] killZones;
        public GeoKill2D[] acid;        // permanent acid channels (x0..x1 at ground y)
        public bool backdrop = true;
        /// <summary>Scene-authored ground left of this x is re-dressed in the living-organism language.</summary>
        public float restyleMaxX = float.NegativeInfinity;
        /// <summary>Areas whose rooms get an anatomical cavity wall (polished areas first).</summary>
        public string[] chamberAreas;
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

        public static void Build(GeoSet2D set, Transform root)
        {
            if (set == null) return;
            if (set.disable != null)
                foreach (var name in set.disable)
                {
                    var go = GameObject.Find(name);
                    if (go == null) { Debug.LogWarning($"[LevelGeometry2D] '{name}' not found to disable."); continue; }
                    foreach (var c in go.GetComponents<Collider2D>()) c.enabled = false;
                }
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
            if (set.platforms != null) foreach (var p in set.platforms) Platform(p.x0, p.x1, p.top, root, "Membrane platform");
            if (set.bridges != null) foreach (var b in set.bridges) ShortcutBridge2D.Create(b, root);
            if (set.movers != null) foreach (var m in set.movers) MovingPlatform2D.Create(m, root);
            if (set.gates != null) foreach (var g in set.gates) AbilityGate2D.Create(g, root);
            if (set.pulses != null) foreach (var p in set.pulses) PulseMembrane2D.Create(p, root);
            if (set.killZones != null) foreach (var k in set.killZones) KillZone(k, root);
            if (set.acid != null)
                foreach (var a in set.acid)
                    for (float x = Mathf.Min(a.x0, a.x1) + .8f; x <= Mathf.Max(a.x0, a.x1) - .6f; x += 1.4f)
                        AcidPuddle2D.CreatePermanent(new Vector2(x, a.y)).transform.SetParent(root, true);
            if (set.decor != null) foreach (var d in set.decor) Decor(d, root);
            if (set.backdrop) DeepBackdrop2D.Ensure();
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
            OrganicTerrain2D.BuildSolid(go.transform, Mathf.Min(s.x0, s.x1), Mathf.Max(s.x0, s.x1), Mathf.Max(s.top, s.bottom), Mathf.Min(s.top, s.bottom), seed, h < 2.6f);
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
                        merged[i] = Rect.MinMaxRect(Mathf.Min(m.xMin, r.xMin), Mathf.Min(m.yMin, r.yMin), Mathf.Max(m.xMax, r.xMax), m.yMax);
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
            OrganicTerrain2D.BuildSurface(go.transform, Mathf.Min(x0, x1), Mathf.Max(x0, x1), top, seed, kind, supports);
            return go;
        }

        private static Color ParseColor(string hex, Color fallback) =>
            !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        public static void Decor(GeoDecor2D d, Transform root)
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
                case "sac":
                case "hut":
                case "lantern":
                case "tendrils":
                case "glow":
                {
                    string sprite = d.type == "glow" ? "glow_soft" : "deco_" + d.type;
                    var r = WorldArt2D.CreateSprite(sprite, go.transform, Vector3.zero, d.h * d.scale, tint, d.order);
                    var mode = d.type == "sac" ? DecorAnimator2D.Mode.Pulse : d.type == "tendrils" || d.type == "lantern" ? DecorAnimator2D.Mode.Sway : DecorAnimator2D.Mode.Breathe;
                    go.AddComponent<DecorAnimator2D>().Setup(mode, d.speed, r);
                    if (d.type == "lantern") WorldPickup2D.AddGlow(go, new Color(1f, .78f, .5f), 2.4f * d.scale, .9f).transform.localPosition = new Vector3(0f, -d.h * .3f, 0f);
                    if (d.type == "hut") WorldPickup2D.AddGlow(go, new Color(1f, .75f, .5f), 2.2f * d.scale, .7f);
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
