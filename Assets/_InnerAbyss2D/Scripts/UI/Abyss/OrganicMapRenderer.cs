using System.Collections.Generic;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using UnityEngine;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Paints the explored organism as a topological record (no platforms, no collision boxes):
    /// visited rooms become irregular chambers tinted by region with a membrane rim and a glowing
    /// interior, connections become curved veins (main passages thick, vertical passages, shortcuts
    /// with pulses once opened, secret passages dotted once found), and chambers that are known to
    /// exist but not entered appear as faint dashed outlines. Rendered on the CPU into one texture.
    /// </summary>
    public static class OrganicMapRenderer
    {
        private static Color32[] background;
        private static int bgW, bgH;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { background = null; }

        public struct Chamber
        {
            public LayoutRoom2D Room;
            public Vector2 Center;     // pixels
            public Vector2 Radius;     // pixels
            public Color Tint;
            public bool Visited;
            public int Seed;
        }

        private static float Hash(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }

        private static float ValueNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static Color32[] Background(int w, int h)
        {
            if (background != null && bgW == w && bgH == h) return (Color32[])background.Clone();
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = ValueNoise(x * .012f, y * .012f) * .6f + ValueNoise(x * .04f, y * .04f) * .4f;
                    float vein = Mathf.Pow(1f - Mathf.Abs(ValueNoise(x * .02f + 9f, y * .02f) * 2f - 1f), 14f);
                    float v = .05f + n * .05f + vein * .08f;
                    px[y * w + x] = new Color(v * 1.4f, v * .38f, v * .55f, 1f);
                }
            background = px; bgW = w; bgH = h;
            return (Color32[])px.Clone();
        }

        public static Texture2D Build(GameplayDirector2D director, int w, int h, out List<Chamber> chambers)
        {
            chambers = new List<Chamber>();
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Organic map", wrapMode = TextureWrapMode.Clamp };
            var px = Background(w, h);
            var layout = director?.Layout;
            var map = director?.Map;
            if (layout?.rooms == null || map == null) { tex.SetPixels32(px); tex.Apply(); return tex; }

            var byId = new Dictionary<string, int>();
            for (int i = 0; i < layout.rooms.Length; i++)
            {
                var r = layout.rooms[i];
                Vector2 n0 = map.WorldToNormalized(r.Rect.min), n1 = map.WorldToNormalized(r.Rect.max);
                var c = new Chamber
                {
                    Room = r,
                    Center = new Vector2((n0.x + n1.x) * .5f * w, (n0.y + n1.y) * .5f * h),
                    // chambers drawn smaller than their rooms so the veins between them stay readable
                    Radius = new Vector2(Mathf.Abs(n1.x - n0.x) * .5f * w * .74f, Mathf.Abs(n1.y - n0.y) * .5f * h * .7f),
                    Tint = AreaColor(layout, r),
                    Visited = map.IsRoomVisited(r),
                    Seed = 13 + i * 7,
                };
                byId[r.id] = chambers.Count;
                chambers.Add(c);
            }
            // which unvisited chambers are known (a discovered passage leads there)
            var known = new HashSet<int>();
            if (layout.links != null)
                foreach (var l in layout.links)
                {
                    if (!byId.TryGetValue(l.a, out int a) || !byId.TryGetValue(l.b, out int b)) continue;
                    bool secret = l.kind == "secret";
                    if (secret) continue;
                    if (chambers[a].Visited && !chambers[b].Visited) known.Add(b);
                    if (chambers[b].Visited && !chambers[a].Visited) known.Add(a);
                }

            // veins first (chambers cover their ends)
            if (layout.links != null)
                foreach (var l in layout.links)
                {
                    if (!byId.TryGetValue(l.a, out int ia) || !byId.TryGetValue(l.b, out int ib)) continue;
                    var A = chambers[ia]; var B = chambers[ib];
                    bool flagOk = string.IsNullOrEmpty(l.requiresFlag) || GameSession.HasFlag(l.requiresFlag);
                    bool bothVisited = A.Visited && B.Visited;
                    string kind = string.IsNullOrEmpty(l.kind) ? "path" : l.kind;
                    if (kind == "secret" && !(flagOk && bothVisited)) continue;
                    if (kind == "shortcut" && !(flagOk && bothVisited)) continue;
                    bool faint = !bothVisited;
                    if (faint && !(A.Visited || B.Visited)) continue;
                    DrawVein(px, w, h, Edge(A, B.Center), Edge(B, A.Center), kind, faint, l.a.GetHashCode());
                }

            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                if (c.Visited) DrawChamber(px, w, h, c, false);
                else if (known.Contains(i) && !c.Room.secret) DrawChamber(px, w, h, c, true);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Color AreaColor(LevelLayout2D layout, LayoutRoom2D room)
        {
            var hex = layout.AreaColorAt(room.Rect.center.x);
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : AbyssTheme.Ivory;
        }

        /// <summary>Organic chamber outline distance: 1 on the membrane, &lt;1 inside.</summary>
        private static float ChamberDistance(Chamber c, float x, float y)
        {
            float u = (x - c.Center.x) / Mathf.Max(4f, c.Radius.x), v = (y - c.Center.y) / Mathf.Max(4f, c.Radius.y);
            float ang = Mathf.Atan2(v, u);
            const float k = 2.6f;
            float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), k) + Mathf.Pow(Mathf.Abs(v), k), 1f / k);
            float wobble = 1f + (ValueNoise(Mathf.Cos(ang) * 2.2f + c.Seed, Mathf.Sin(ang) * 2.2f + c.Seed) - .5f) * .22f;
            return d / wobble;
        }

        private static Vector2 Edge(Chamber c, Vector2 toward)
        {
            Vector2 dir = (toward - c.Center).normalized;
            float r = 1f / Mathf.Sqrt(Mathf.Pow(dir.x / Mathf.Max(4f, c.Radius.x), 2f) + Mathf.Pow(dir.y / Mathf.Max(4f, c.Radius.y), 2f));
            return c.Center + dir * r * .85f;
        }

        private static void DrawChamber(Color32[] px, int w, int h, Chamber c, bool ghost)
        {
            int x0 = Mathf.Max(0, (int)(c.Center.x - c.Radius.x * 1.35f - 6)), x1 = Mathf.Min(w - 1, (int)(c.Center.x + c.Radius.x * 1.35f + 6));
            int y0 = Mathf.Max(0, (int)(c.Center.y - c.Radius.y * 1.35f - 6)), y1 = Mathf.Min(h - 1, (int)(c.Center.y + c.Radius.y * 1.35f + 6));
            float rimWidth = Mathf.Clamp(3.5f / Mathf.Max(6f, Mathf.Min(c.Radius.x, c.Radius.y)), .03f, .2f);
            Color tint = c.Tint;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = ChamberDistance(c, x, y);
                    if (d > 1.3f) continue;
                    int i = y * w + x;
                    Color baseCol = px[i];
                    Color col = baseCol;
                    if (ghost)
                    {
                        // dashed faint outline of a chamber known to exist
                        float ang = Mathf.Atan2(y - c.Center.y, x - c.Center.x);
                        bool dash = Mathf.Repeat(ang * 9f, 1f) < .55f;
                        if (Mathf.Abs(d - 1f) < rimWidth * .8f && dash) col = Color.Lerp(baseCol, tint * .7f, .45f);
                        else if (d < 1f) col = Color.Lerp(baseCol, tint * .25f, .18f);
                    }
                    else if (d < 1f)
                    {
                        float depth = 1f - d;
                        float cells = Mathf.Pow(1f - Mathf.Abs(ValueNoise(x * .09f + c.Seed, y * .09f) * 2f - 1f), 8f);
                        Color inner = tint * (.22f + .3f * Mathf.Pow(depth, .6f)) + tint * cells * .12f;
                        inner.a = 1f;
                        col = Color.Lerp(baseCol, inner, .92f);
                        if (d > 1f - rimWidth) col = Color.Lerp(col, Color.Lerp(tint, Color.white, .35f), Mathf.Clamp01((d - (1f - rimWidth)) / rimWidth) * .9f);
                    }
                    else
                    {
                        float glow = Mathf.Clamp01(1f - (d - 1f) / .3f);
                        col = Color.Lerp(baseCol, tint * .5f, glow * glow * .5f);
                    }
                    col.a = 1f;
                    px[i] = col;
                }
        }

        private static void DrawVein(Color32[] px, int w, int h, Vector2 a, Vector2 b, string kind, bool faint, int seed)
        {
            Vector2 mid = (a + b) * .5f, dir = b - a;
            Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
            float bend = ((seed & 1) == 0 ? 1f : -1f) * dir.magnitude * .12f;
            Vector2 ctrl = mid + perp * bend;
            float len = dir.magnitude * 1.1f;
            int steps = Mathf.Max(8, (int)len);
            float radius = kind == "shortcut" ? 2.6f : kind == "secret" ? 2f : kind == "vertical" ? 3.6f : 4.2f;
            Color core = kind == "shortcut" ? new Color(1f, .82f, .55f) : kind == "secret" ? new Color(.75f, 1f, .85f) : new Color(.95f, .45f, .52f);
            float alpha = faint ? .35f : 1f;
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps;
                if (kind == "secret" && (s % 9) > 3) continue;
                Vector2 p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctrl + t * t * b;
                float pulse = kind == "shortcut" ? .65f + .35f * Mathf.Sin(t * len * .35f) : 1f;
                float r = radius * (.85f + .15f * Mathf.Sin(t * 12f + seed));
                Stamp(px, w, h, p, r + 2.2f, core * .45f, alpha * .55f);
                Stamp(px, w, h, p, r, core * pulse, alpha);
            }
        }

        private static void Stamp(Color32[] px, int w, int h, Vector2 p, float r, Color col, float alpha)
        {
            int x0 = Mathf.Max(0, (int)(p.x - r - 1)), x1 = Mathf.Min(w - 1, (int)(p.x + r + 1));
            int y0 = Mathf.Max(0, (int)(p.y - r - 1)), y1 = Mathf.Min(h - 1, (int)(p.y + r + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), p);
                    if (d > r) continue;
                    float k = alpha * Mathf.Clamp01(r - d);   // soft edge
                    int i = y * w + x;
                    Color c = Color.Lerp(px[i], col, k);
                    c.a = 1f;
                    px[i] = c;
                }
        }
    }
}
