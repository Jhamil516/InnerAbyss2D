using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>One step of the story route (data: level JSON "objectives").</summary>
    [Serializable]
    public sealed class LayoutObjective2D
    {
        public string id;
        public string text;          // HUD / map line
        public float x, y;           // where to go (map marker, guide arrow)
        public string doneFlag;      // completed once this flag exists
        public string requires;      // only offered after this flag
        public bool parallel;        // one of several preparations of the same goal, done in any order (twin sphincters)
    }

    /// <summary>
    /// Ori-style guidance: the first objective of the level whose prerequisite is met and whose flag is
    /// not yet set is "where to go now". It drives the HUD objective line, the pulsing marker on the map
    /// and the guide arrow next to the protagonist. Pure data, no extra save state.
    /// </summary>
    public static class StoryObjectives2D
    {
        public static LayoutObjective2D Current(LevelLayout2D layout)
        {
            var list = layout?.objectives;
            if (list == null) return null;
            // a step the story has already moved past (a later step is done) is no longer "where to go now": the optional
            // climb up the Pozo stayed on the HUD after the meeting with Kael and sent the player back to the start.
            // Parallel preparations (the tasks before a twin sphincter) never pass over one another: doing the valve
            // before the veil leaves the veil as the next step.
            int start = 0;
            for (int i = list.Length - 1; i >= 0; i--)
            {
                var o = list[i];
                if (o == null || o.parallel || string.IsNullOrEmpty(o.doneFlag) || !GameSession.HasFlag(o.doneFlag)) continue;
                start = i + 1;
                break;
            }
            for (int i = start; i < list.Length; i++)
            {
                var o = list[i];
                if (o == null) continue;
                if (!string.IsNullOrEmpty(o.requires) && !GameSession.HasFlag(o.requires)) continue;
                if (!string.IsNullOrEmpty(o.doneFlag) && GameSession.HasFlag(o.doneFlag)) continue;
                return o;
            }
            return null;
        }

        // ------------------------------------------------------------------ route through the chambers
        private static LevelLayout2D graphLayout;
        private static readonly Dictionary<string, List<(LayoutRoom2D room, LayoutLink2D link)>> graph =
            new Dictionary<string, List<(LayoutRoom2D, LayoutLink2D)>>();

        /// <summary>The chamber holding a point (the smallest one where chambers overlap).</summary>
        public static LayoutRoom2D RoomAt(LevelLayout2D layout, Vector2 p)
        {
            if (layout?.rooms == null) return null;
            LayoutRoom2D best = null;
            float bestArea = float.MaxValue;
            foreach (var r in layout.rooms)
            {
                if (r == null) continue;
                var rect = r.Rect;
                if (!rect.Contains(p)) continue;
                float area = rect.width * rect.height;
                if (area < bestArea) { bestArea = area; best = r; }
            }
            return best;
        }

        /// <summary>
        /// Where to head now to reach the objective: the objective itself inside its chamber, otherwise the nearest point
        /// of the doorway to the next chamber of the shortest open route (links locked by a story flag and secret
        /// passages are not routes). A straight arrow pointed through rock at an objective three chambers away; this
        /// one follows the caves.
        /// </summary>
        public static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, LayoutObjective2D objective)
        {
            var goal = new Vector2(objective.x, objective.y);
            var here = RoomAt(layout, from);
            var there = RoomAt(layout, goal);
            if (here == null || there == null || here == there) return goal;
            // a passage still closed by the story (a talk, a guardian) can stand between here and there: the chambers
            // still show the way better than a straight line through the rock
            var next = NextRoom(layout, here, there) ?? NextRoom(layout, here, there, true);
            if (next == null) return goal;
            Rect a = here.Rect, b = next.Rect;
            float x0 = Mathf.Max(a.xMin, b.xMin - .5f), x1 = Mathf.Min(a.xMax, b.xMax + .5f);
            float y0 = Mathf.Max(a.yMin, b.yMin - .5f), y1 = Mathf.Min(a.yMax, b.yMax + .5f);
            if (x0 <= x1 && y0 <= y1)
                return new Vector2(Mathf.Clamp(from.x, x0, x1), Mathf.Clamp(from.y, y0, y1));   // the shared doorway
            return new Vector2(Mathf.Clamp(from.x, b.xMin, b.xMax), Mathf.Clamp(from.y, b.yMin, b.yMax));
        }

        /// <summary>First chamber after <paramref name="from"/> on the shortest open route to <paramref name="to"/> (Dijkstra
        /// over chamber centres; the world has about a hundred chambers).</summary>
        public static LayoutRoom2D NextRoom(LevelLayout2D layout, LayoutRoom2D from, LayoutRoom2D to, bool ignoreStoryLocks = false)
        {
            BuildGraph(layout);
            var dist = new Dictionary<LayoutRoom2D, float> { [from] = 0f };
            var prev = new Dictionary<LayoutRoom2D, LayoutRoom2D>();
            var open = new List<LayoutRoom2D> { from };
            var closed = new HashSet<LayoutRoom2D>();
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i;
                var cur = open[bi];
                open.RemoveAt(bi);
                if (!closed.Add(cur)) continue;
                if (cur == to) break;
                if (!graph.TryGetValue(cur.id, out var edges)) continue;
                foreach (var (room, link) in edges)
                {
                    if (closed.Contains(room)) continue;
                    if (link.kind == "secret") continue;
                    if (!ignoreStoryLocks && !string.IsNullOrEmpty(link.requiresFlag) && !GameSession.HasFlag(link.requiresFlag)) continue;
                    float d = dist[cur] + Vector2.Distance(cur.Rect.center, room.Rect.center);
                    if (dist.TryGetValue(room, out var known) && known <= d) continue;
                    dist[room] = d;
                    prev[room] = cur;
                    open.Add(room);
                }
            }
            if (!prev.ContainsKey(to)) return null;
            var step = to;
            while (prev.TryGetValue(step, out var back) && back != from) step = back;
            return step;
        }

        private static void BuildGraph(LevelLayout2D layout)
        {
            if (graphLayout == layout) return;
            graphLayout = layout;
            graph.Clear();
            if (layout?.rooms == null || layout.links == null) return;
            var byId = new Dictionary<string, LayoutRoom2D>();
            foreach (var r in layout.rooms) if (r != null && !string.IsNullOrEmpty(r.id)) byId[r.id] = r;
            foreach (var l in layout.links)
            {
                if (l == null || !byId.TryGetValue(l.a ?? string.Empty, out var a) || !byId.TryGetValue(l.b ?? string.Empty, out var b)) continue;
                if (!graph.TryGetValue(a.id, out var la)) graph[a.id] = la = new List<(LayoutRoom2D, LayoutLink2D)>();
                if (!graph.TryGetValue(b.id, out var lb)) graph[b.id] = lb = new List<(LayoutRoom2D, LayoutLink2D)>();
                la.Add((b, l));
                lb.Add((a, l));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            graphLayout = null;
            graph.Clear();
        }
    }

    /// <summary>
    /// Guide arrow orbiting the active protagonist toward the current objective, following the route through the
    /// chambers, plus a column of golden light over the destination once it is on screen. Automatic mode (default):
    /// it appears when the objective changes, after closing the map or respawning, while standing still and briefly
    /// every so often while the destination is far; "always" keeps it; "off" hides it (Options · GUÍA EN PANTALLA).
    /// It fades when the objective is close (no permanent HUD clutter, GDD v4.0 §8.1).
    /// </summary>
    public sealed class ObjectiveGuide2D : MonoBehaviour
    {
        private SpriteRenderer arrow, glow, beacon, beaconCore;
        private string lastObjective;
        private float showTimer, idleTimer, alpha, beaconAlpha, routeTimer, reminderTimer = ReminderEvery;
        private Vector3 lastPos;
        private Vector2 waypoint;
        private GameplayDirector2D subscribed;
        private const float ReminderEvery = 18f;

        /// <summary>Tests: where the arrow points now, its opacity and the destination light's.</summary>
        public Vector2 CurrentWaypoint => waypoint;
        public float ArrowAlpha => alpha;
        public float BeaconAlpha => beaconAlpha;

        public static ObjectiveGuide2D Ensure()
        {
            var existing = FindAnyObjectByType<ObjectiveGuide2D>();
            if (existing != null) return existing;
            var go = new GameObject("[INNER ABYSS] Objective guide");
            var g = go.AddComponent<ObjectiveGuide2D>();
            g.glow = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, 1.05f, new Color(1f, .85f, .55f, 0f), 41);
            var arrowObject = new GameObject("Arrow");
            arrowObject.transform.SetParent(go.transform, false);
            g.arrow = arrowObject.AddComponent<SpriteRenderer>();
            g.arrow.sprite = ArrowSprite();
            g.arrow.sortingOrder = 42;
            arrowObject.transform.localScale = Vector3.one * (.52f / Mathf.Max(.01f, g.arrow.sprite.bounds.size.y));
            // the destination: a soft pillar of light rising from the objective (not parented to the orbiting arrow)
            var beaconRoot = new GameObject("[INNER ABYSS] Objective beacon").transform;
            beaconRoot.SetParent(go.transform.parent, false);
            g.beacon = WorldArt2D.CreateSprite("glow_soft", beaconRoot, Vector3.up * 1.6f, 4.2f, new Color(1f, .82f, .5f, 0f), 40);
            g.beacon.transform.localScale = new Vector3(g.beacon.transform.localScale.x * .32f, g.beacon.transform.localScale.y, 1f);
            g.beaconCore = WorldArt2D.CreateSprite("glow_soft", beaconRoot, Vector3.up * .3f, 1.3f, new Color(1f, .9f, .65f, 0f), 40);
            g.beaconRootTransform = beaconRoot;
            return g;
        }

        private Transform beaconRootTransform;
        private static Sprite arrowSprite;

        /// <summary>Soft-edged organic arrowhead pointing up (+Y), generated once.</summary>
        private static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Objective arrow", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n - .5f, v = (y + .5f) / n;
                    float half = .42f * (1f - v);                       // triangle narrowing to the tip
                    float notch = v < .32f ? Mathf.Abs(u) * .9f : 0f;   // swallow-tail base
                    float edge = Mathf.Min(half - Mathf.Abs(u), v - notch);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge * 30f)));
                }
            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
            return arrowSprite;
        }

        /// <summary>Shows the arrow for a few seconds (map closed, checkpoint, etc.).</summary>
        public void Pulse(float seconds = 3.5f) => showTimer = Mathf.Max(showTimer, seconds);

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.PlayerRespawned -= OnRespawned;
            if (beaconRootTransform != null) Destroy(beaconRootTransform.gameObject);
        }

        private void OnRespawned() => Pulse(5f);

        private void LateUpdate()
        {
            var director = GameplayDirector2D.Instance;
            if (director != subscribed)
            {
                if (subscribed != null) subscribed.PlayerRespawned -= OnRespawned;
                subscribed = director;
                if (director != null) director.PlayerRespawned += OnRespawned;
            }
            var active = director != null ? director.Active : null;
            var objective = director != null ? StoryObjectives2D.Current(director.Layout) : null;
            float dt = Time.deltaTime;
            int mode = AccessibilitySettings.GuideMode;
            if (active == null || objective == null || director.IsLocked || director.IsDeathSequence || mode == AccessibilitySettings.GuideOff)
            {
                alpha = Mathf.MoveTowards(alpha, 0f, dt * 3f);
                beaconAlpha = Mathf.MoveTowards(beaconAlpha, 0f, dt * 2f);
                Apply(active != null ? (Vector2)active.transform.position : Vector2.zero, Vector2.right);
                ApplyBeacon(objective);
                return;
            }
            if (objective.id != lastObjective)
            {
                lastObjective = objective.id;
                showTimer = 8f;
                routeTimer = 0f;
            }
            Vector3 p = active.transform.position;
            idleTimer = (p - lastPos).sqrMagnitude < .0004f ? idleTimer + dt : 0f;
            lastPos = p;
            if (idleTimer > 2.5f) showTimer = Mathf.Max(showTimer, .5f);
            Vector2 target = new Vector2(objective.x, objective.y);
            float remaining = Vector2.Distance(target, p);
            // a brief reminder now and then while the destination is far (the report: "no sé qué hacer aquí")
            reminderTimer -= dt;
            if (reminderTimer <= 0f)
            {
                reminderTimer = ReminderEvery;
                if (remaining > 12f) showTimer = Mathf.Max(showTimer, 3f);
            }
            showTimer -= dt;
            routeTimer -= dt;
            if (routeTimer <= 0f)
            {
                routeTimer = .4f;
                waypoint = StoryObjectives2D.Waypoint(director.Layout, p, objective);
            }
            Vector2 to = waypoint - (Vector2)p;
            bool near = remaining < 4.5f;
            bool wantedOn = (mode == AccessibilitySettings.GuideAlways || showTimer > 0f) && !near;
            alpha = Mathf.MoveTowards(alpha, wantedOn ? 1f : 0f, dt * 2.5f);
            Apply((Vector2)p + Vector2.up * .9f, to.sqrMagnitude > .01f ? to.normalized : Vector2.right);
            // the destination itself glows once it is on screen
            bool onScreen = ViewCull2D.InView(target, -.5f);
            beaconAlpha = Mathf.MoveTowards(beaconAlpha, onScreen && remaining > 1.5f ? 1f : 0f, dt * 1.6f);
            ApplyBeacon(objective);
        }

        private void Apply(Vector2 center, Vector2 dir)
        {
            float bob = .08f * Mathf.Sin(Time.time * 4f);
            transform.position = center + dir * (1.3f + bob);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            if (arrow != null) arrow.color = new Color(1f, .9f, .62f, alpha);
            if (glow != null) glow.color = new Color(1f, .85f, .55f, alpha * .55f);
        }

        private void ApplyBeacon(LayoutObjective2D objective)
        {
            if (beaconRootTransform == null) return;
            if (objective != null) beaconRootTransform.position = new Vector3(objective.x, objective.y - .4f, 0f);
            float breathe = .75f + .25f * Mathf.Sin(Time.time * 2.4f);
            if (beacon != null) beacon.color = new Color(1f, .82f, .5f, beaconAlpha * .42f * breathe);
            if (beaconCore != null) beaconCore.color = new Color(1f, .9f, .65f, beaconAlpha * .6f * breathe);
        }
    }
}
