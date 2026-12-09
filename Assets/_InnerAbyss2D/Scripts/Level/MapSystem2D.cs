using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Automatic map discovery for the current scene. The map is rasterized from the real solid
    /// colliders, revealed by cells as the active protagonist explores, and memory-core sectors
    /// add only an outline (no secrets). Visited cells and custom markers live in the save.
    /// </summary>
    public sealed class MapSystem2D : MonoBehaviour
    {
        public const int PixelsPerUnit = 8;

        public Rect WorldBounds { get; private set; }
        public event Action MapChanged;

        private GameplayDirector2D director;
        private bool[,] solid;
        private int width, height;
        /// <summary>Raster resolution actually used: 8 px/u while the world fits 2048×1024 px, less once it grows
        /// (Acts I–III span ~640 u: a fixed 8 px/u squashed everything past x ≈ 187 onto the right edge).</summary>
        private float ppu = PixelsPerUnit;
        public float RasterPixelsPerUnit => ppu;
        private float revealTimer;
        private Texture2D texture;
        private bool dirty = true;

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 VisitedAir = new Color32(70, 20, 30, 150);
        private static readonly Color32 VisitedSolid = new Color32(236, 222, 200, 255);
        private static readonly Color32 VisitedEdge = new Color32(255, 120, 110, 255);
        private static readonly Color32 OutlineSolid = new Color32(200, 160, 150, 90);

        private void Start()
        {
            director = GetComponent<GameplayDirector2D>();
            Rasterize();
        }

        private void Rasterize()
        {
            var colliders = new List<Collider2D>();
            Bounds? total = null;
            foreach (var collider in FindObjectsByType<Collider2D>())
            {
                if (collider.isTrigger || !collider.enabled) continue;
                var body = collider.attachedRigidbody;
                if (body != null && body.bodyType != RigidbodyType2D.Static) continue;
                if (collider.GetComponentInParent<CombatHealth2D>() != null) continue;
                colliders.Add(collider);
                if (total == null) total = collider.bounds;
                else { var b = total.Value; b.Encapsulate(collider.bounds); total = b; }
            }
            Rect bounds = total.HasValue
                ? Rect.MinMaxRect(total.Value.min.x, total.Value.min.y, total.Value.max.x, total.Value.max.y)
                : new Rect(-10, -10, 20, 20);
            // Trim very tall boundary walls so the map focuses on the playable band.
            if (director != null && director.Layout != null && director.Layout.sectors != null && director.Layout.sectors.Length > 0)
            {
                // the playable band is the union of every sector (Mar Carmesí, Bosque Respirante...)
                var s0 = director.Layout.sectors[0];
                Rect band = new Rect(s0.x, s0.y, s0.w, s0.h);
                foreach (var s in director.Layout.sectors)
                    band = Rect.MinMaxRect(Mathf.Min(band.xMin, s.x), Mathf.Min(band.yMin, s.y), Mathf.Max(band.xMax, s.x + s.w), Mathf.Max(band.yMax, s.y + s.h));
                bounds = Rect.MinMaxRect(Mathf.Max(bounds.xMin, band.xMin), Mathf.Max(bounds.yMin, band.yMin),
                    Mathf.Min(bounds.xMax, band.xMax), Mathf.Min(bounds.yMax, band.yMax));
            }
            WorldBounds = bounds;
            ppu = Mathf.Min(PixelsPerUnit, 2048f / Mathf.Max(1f, bounds.width), 1024f / Mathf.Max(1f, bounds.height));
            width = Mathf.Clamp(Mathf.CeilToInt(bounds.width * ppu), 16, 2048);
            height = Mathf.Clamp(Mathf.CeilToInt(bounds.height * ppu), 16, 1024);
            solid = new bool[width, height];
            foreach (var collider in colliders)
            {
                var b = collider.bounds;
                int x0 = Mathf.Clamp(Mathf.FloorToInt((b.min.x - bounds.xMin) * ppu), 0, width - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt((b.max.x - bounds.xMin) * ppu), 0, width - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt((b.min.y - bounds.yMin) * ppu), 0, height - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt((b.max.y - bounds.yMin) * ppu), 0, height - 1);
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        solid[x, y] = true;
            }
            dirty = true;
        }

        private void Update()
        {
            if (director == null || director.Active == null) return;
            revealTimer -= Time.deltaTime;
            if (revealTimer > 0f) return;
            revealTimer = .25f;
            bool changed = MapGrid.Reveal(director.SceneName, director.Active.transform.position) > 0;
            var room = director.Layout?.RoomAt(director.Active.transform.position);
            if (room != null && GameSession.MarkCellVisited(RoomKey(room.id))) changed = true;
            if (changed)
            {
                dirty = true;
                MapChanged?.Invoke();
            }
        }

        private string RoomKey(string id) => $"room|{director.SceneName}|{id}";

        public bool IsRoomVisited(LayoutRoom2D room) => room != null && GameSession.IsCellVisited(RoomKey(room.id));

        public IEnumerable<LayoutRoom2D> VisitedRooms()
        {
            if (director?.Layout?.rooms == null) yield break;
            foreach (var room in director.Layout.rooms)
                if (IsRoomVisited(room)) yield return room;
        }

        /// <summary>Connections whose both rooms have been visited (discovered connections).</summary>
        public IEnumerable<(LayoutRoom2D a, LayoutRoom2D b)> DiscoveredLinks()
        {
            var layout = director?.Layout;
            if (layout?.links == null || layout.rooms == null) yield break;
            foreach (var link in layout.links)
            {
                LayoutRoom2D a = null, b = null;
                foreach (var r in layout.rooms) { if (r.id == link.a) a = r; if (r.id == link.b) b = r; }
                if (a != null && b != null && IsRoomVisited(a) && IsRoomVisited(b)) yield return (a, b);
            }
        }

        private Color32 AreaTint(float worldX, Color32 fallback, float strength)
        {
            var hex = director?.Layout?.AreaColorAt(worldX);
            if (string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString(hex, out var c)) return fallback;
            return Color32.Lerp(fallback, c, strength);
        }

        public Vector2 WorldToNormalized(Vector2 world) =>
            new Vector2((world.x - WorldBounds.xMin) / Mathf.Max(.01f, WorldBounds.width),
                (world.y - WorldBounds.yMin) / Mathf.Max(.01f, WorldBounds.height));

        public Vector2 NormalizedToWorld(Vector2 n) =>
            new Vector2(WorldBounds.xMin + n.x * WorldBounds.width, WorldBounds.yMin + n.y * WorldBounds.height);

        public bool IsWorldVisited(Vector2 world) =>
            GameSession.IsCellVisited(MapGrid.Key(director.SceneName, MapGrid.CellOf(world)));

        private bool IsInActivatedSector(Vector2 world)
        {
            if (director?.Layout?.sectors == null || !GameSession.HasSession) return false;
            foreach (var s in director.Layout.sectors)
                if (!string.IsNullOrEmpty(s.coreId) && GameSession.Data.memoryCores.Contains(s.coreId)
                    && new Rect(s.x, s.y, s.w, s.h).Contains(world))
                    return true;
            return false;
        }

        /// <summary>Builds (or reuses) the map texture: visited = filled, sector outline = faint edges.</summary>
        public Texture2D GetTexture()
        {
            if (solid == null) Rasterize();
            if (texture == null)
            {
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "INNER ABYSS map (runtime)", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                dirty = true;
            }
            if (!dirty) return texture;
            dirty = false;
            var pixels = new Color32[width * height];
            var visitedCache = new Dictionary<long, bool>();
            var solidTint = new Color32[width];
            var airTint = new Color32[width];
            for (int x = 0; x < width; x++)
            {
                float wx = WorldBounds.xMin + (x + .5f) / ppu;
                solidTint[x] = AreaTint(wx, VisitedSolid, .35f);
                airTint[x] = AreaTint(wx, VisitedAir, .25f);
            }
            var sectorCache = new Dictionary<long, bool>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 world = new Vector2(WorldBounds.xMin + (x + .5f) / ppu, WorldBounds.yMin + (y + .5f) / ppu);
                    Vector2Int cell = MapGrid.CellOf(world);
                    long key = ((long)cell.x << 32) ^ (uint)cell.y;
                    if (!visitedCache.TryGetValue(key, out bool visited))
                        visitedCache[key] = visited = GameSession.IsCellVisited(MapGrid.Key(director.SceneName, cell));
                    bool s = solid[x, y];
                    Color32 c = Clear;
                    if (visited)
                    {
                        if (s)
                        {
                            bool edge = y + 1 < height && !solid[x, y + 1];
                            c = edge ? VisitedEdge : solidTint[x];
                        }
                        else c = airTint[x];
                    }
                    else if (s)
                    {
                        if (!sectorCache.TryGetValue(key, out bool inSector))
                            sectorCache[key] = inSector = IsInActivatedSector(world);
                        if (inSector && IsEdge(x, y)) c = OutlineSolid;
                    }
                    pixels[y * width + x] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        private bool IsEdge(int x, int y) =>
            x == 0 || y == 0 || x == width - 1 || y == height - 1 ||
            !solid[x - 1, y] || !solid[x + 1, y] || !solid[x, y - 1] || !solid[x, y + 1];

        public void MarkDirty()
        {
            dirty = true;
            MapChanged?.Invoke();
        }

        // ------------------------------------------------------------------ markers
        public IEnumerable<MapMarkerData> Markers()
        {
            if (!GameSession.HasSession) yield break;
            foreach (var marker in GameSession.Data.markers)
                if (marker.scene == director.SceneName) yield return marker;
        }

        /// <summary>Custom markers per map: a handful of reminders, not a carpet of pins over the map.</summary>
        public const int MaxMarkers = 12;

        public int MarkerCount
        {
            get
            {
                int n = 0;
                foreach (var _ in Markers()) n++;
                return n;
            }
        }

        /// <summary>Places a marker; false when the map already holds <see cref="MaxMarkers"/>.</summary>
        public bool AddMarker(Vector2 world, int type)
        {
            if (!GameSession.HasSession || MarkerCount >= MaxMarkers) return false;
            GameSession.Data.markers.Add(new MapMarkerData { scene = director.SceneName, x = world.x, y = world.y, type = type });
            MapChanged?.Invoke();
            return true;
        }

        /// <summary>Marker type of the one destination the guide follows (the others are plain reminders, type 0).</summary>
        public const int FollowedType = 1;

        /// <summary>The marker the in-world guide leads to (at most one per map), or null.</summary>
        public MapMarkerData FollowedMarker
        {
            get
            {
                foreach (var m in Markers()) if (m.type == FollowedType) return m;
                return null;
            }
        }

        /// <summary>Makes <paramref name="marker"/> the destination the guide follows (null: follow none).</summary>
        public void Follow(MapMarkerData marker)
        {
            foreach (var m in Markers()) m.type = m == marker ? FollowedType : 0;
            MapChanged?.Invoke();
        }

        /// <summary>Places a marker and makes it the followed destination; false when the map is full.</summary>
        public bool AddFollowedMarker(Vector2 world)
        {
            if (!AddMarker(world, 0)) return false;
            var list = GameSession.Data.markers;
            Follow(list[list.Count - 1]);
            return true;
        }

        /// <summary>The marker within <paramref name="radius"/> of a point, or null.</summary>
        public MapMarkerData MarkerNear(Vector2 world, float radius)
        {
            MapMarkerData best = null;
            float bestDistance = radius;
            foreach (var m in Markers())
            {
                float d = Vector2.Distance(new Vector2(m.x, m.y), world);
                if (d <= bestDistance) { bestDistance = d; best = m; }
            }
            return best;
        }

        /// <summary>Removes every marker of this map at once; returns how many there were.</summary>
        public int ClearMarkers()
        {
            if (!GameSession.HasSession) return 0;
            int removed = GameSession.Data.markers.RemoveAll(m => m.scene == director.SceneName);
            if (removed > 0) MapChanged?.Invoke();
            return removed;
        }

        public bool RemoveMarkerNear(Vector2 world, float radius)
        {
            if (!GameSession.HasSession) return false;
            var list = GameSession.Data.markers;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].scene == director.SceneName && Vector2.Distance(new Vector2(list[i].x, list[i].y), world) <= radius)
                {
                    list.RemoveAt(i);
                    MapChanged?.Invoke();
                    return true;
                }
            return false;
        }

        /// <summary>Known points of interest that the player has already seen (visited cells only).</summary>
        public IEnumerable<(Vector2 position, string kind, string label)> KnownPoints()
        {
            if (director?.Layout?.entries == null) yield break;
            foreach (var e in director.Layout.entries)
            {
                var p = new Vector2(e.x, e.y);
                if (!IsWorldVisited(p)) continue;
                if (e.type == "sanctuary") yield return (p, "rest", e.label);
                else if (e.type == "blocked" && !GameSession.HasFlag(e.id)) yield return (p, "blocked", e.label);
                else if (e.type == "memory_core") yield return (p, "core", e.label);
            }
        }
    }
}
