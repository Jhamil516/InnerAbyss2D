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
        /// The chamber of a point; outside every chamber (a doorway, the gap of a wall between two chambers, the body a
        /// little under a floor line) the nearest chamber within <paramref name="reach"/>. Without it the guide pointed
        /// straight at the final destination, through the rock, every time the protagonist crossed from one chamber to
        /// the next.
        /// </summary>
        public static LayoutRoom2D RoomNear(LevelLayout2D layout, Vector2 p, float reach = 4f)
        {
            var inside = RoomAt(layout, p);
            if (inside != null || layout?.rooms == null) return inside;
            LayoutRoom2D best = null;
            float bestDistance = reach;
            foreach (var r in layout.rooms)
            {
                if (r == null) continue;
                var rect = r.Rect;
                var nearest = new Vector2(Mathf.Clamp(p.x, rect.xMin, rect.xMax), Mathf.Clamp(p.y, rect.yMin, rect.yMax));
                float d = Vector2.Distance(p, nearest);
                if (d < bestDistance) { bestDistance = d; best = r; }
            }
            return best;
        }

        /// <summary>
        /// The chamber the protagonist is in, for the route to <paramref name="there"/>. Where chambers overlap, a hall
        /// that encloses other chambers (the great hall of the Derrumbe Cian around its stages) gives way to the chamber
        /// inside it, and among the rest the one with the shortest route onward wins.
        /// </summary>
        public static LayoutRoom2D RoomOnTheWay(LevelLayout2D layout, Vector2 p, LayoutRoom2D there)
        {
            if (layout?.rooms == null) return null;
            LayoutRoom2D best = null;
            float bestCost = float.MaxValue;
            bool bestHall = true;
            int inside = 0;
            foreach (var r in layout.rooms)
            {
                if (r == null || !r.Rect.Contains(p)) continue;
                inside++;
                bool hall = IsHall(layout, r);
                if (r == there && !hall) return r;
                float cost = there == null ? 0f : r == there ? 0f : RouteCost(layout, r, there);
                if (best == null || (bestHall && !hall) || (hall == bestHall && cost < bestCost)) { best = r; bestCost = cost; bestHall = hall; }
            }
            if (inside == 0) return RoomNear(layout, p);
            return best;
        }

        private static LevelLayout2D hallLayout;
        private static readonly HashSet<LayoutRoom2D> halls = new HashSet<LayoutRoom2D>();

        /// <summary>A chamber whose rectangle wholly encloses another chamber (a hall around stages).</summary>
        public static bool IsHall(LevelLayout2D layout, LayoutRoom2D room)
        {
            if (hallLayout != layout)
            {
                hallLayout = layout;
                halls.Clear();
                if (layout?.rooms != null)
                    foreach (var outer in layout.rooms)
                        foreach (var inner in layout.rooms)
                        {
                            if (outer == null || inner == null || outer == inner) continue;
                            Rect o = outer.Rect, i = inner.Rect;
                            if (i.xMin >= o.xMin && i.xMax <= o.xMax && i.yMin >= o.yMin && i.yMax <= o.yMax) { halls.Add(outer); break; }
                        }
            }
            return halls.Contains(room);
        }

        /// <summary>Length of the route between two chambers (passages still closed by the story count heavily).</summary>
        public static float RouteCost(LevelLayout2D layout, LayoutRoom2D from, LayoutRoom2D to)
        {
            Route(layout, from, to, true, out float cost);
            return cost;
        }

        // ------------------------------------------------------------------ orientation help (QA 2026-12-09)
        /// <summary>
        /// The chambers of the shortest route from the chamber of <paramref name="from"/> to the chamber of
        /// <paramref name="goal"/> (the current chamber excluded, the goal's included), open passages first; when only a
        /// passage still closed by the story leads on, <paramref name="firstLocked"/> is the first such passage on it.
        /// </summary>
        public static List<LayoutRoom2D> RouteRooms(LevelLayout2D layout, Vector2 from, Vector2 goal, out LayoutLink2D firstLocked)
        {
            firstLocked = null;
            var rooms = new List<LayoutRoom2D>();
            var there = RoomNear(layout, goal);
            var here = RoomOnTheWay(layout, from, there);
            if (here == null || there == null || here == there) return rooms;
            BuildGraph(layout);
            for (int pass = 0; pass < 2 && rooms.Count == 0; pass++)
            {
                bool ignoreLocks = pass == 1;
                var dist = new Dictionary<LayoutRoom2D, float> { [here] = 0f };
                var prev = new Dictionary<LayoutRoom2D, (LayoutRoom2D room, LayoutLink2D link)>();
                var open = new List<LayoutRoom2D> { here };
                var closed = new HashSet<LayoutRoom2D>();
                while (open.Count > 0)
                {
                    int bi = 0;
                    for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i;
                    var cur = open[bi];
                    open.RemoveAt(bi);
                    if (!closed.Add(cur)) continue;
                    if (cur == there) break;
                    if (!graph.TryGetValue(cur.id, out var edges)) continue;
                    foreach (var (room, link) in edges)
                    {
                        if (closed.Contains(room) || link.kind == "secret") continue;
                        bool locked = !string.IsNullOrEmpty(link.requiresFlag) && !GameSession.HasFlag(link.requiresFlag);
                        if (locked && !ignoreLocks) continue;
                        float d = dist[cur] + Vector2.Distance(cur.Rect.center, room.Rect.center) + (locked ? LockedPassageCost : 0f);
                        if (dist.TryGetValue(room, out var known) && known <= d) continue;
                        dist[room] = d;
                        prev[room] = (cur, link);
                        open.Add(room);
                    }
                }
                if (!prev.ContainsKey(there)) continue;
                for (var step = there; step != here && prev.TryGetValue(step, out var back); step = back.room)
                {
                    rooms.Insert(0, step);
                    bool locked = !string.IsNullOrEmpty(back.link.requiresFlag) && !GameSession.HasFlag(back.link.requiresFlag);
                    if (locked) firstLocked = back.link;   // walking back: the last one kept is the first on the way
                }
            }
            return rooms;
        }

        /// <summary>A chamber's name without its code («C18 — Conducto…» → «Conducto…»).</summary>
        public static string RoomTitle(LayoutRoom2D room)
        {
            if (room == null || string.IsNullOrEmpty(room.name)) return "una cámara";
            int dash = room.name.IndexOf('—');
            return dash >= 0 && dash + 1 < room.name.Length ? room.name.Substring(dash + 1).Trim() : room.name.Trim();
        }

        /// <summary>What still keeps a passage closed, in the words of its own door or gate when the level has them.</summary>
        public static string LockReason(LevelLayout2D layout, LayoutLink2D link)
        {
            string flag = link?.requiresFlag;
            if (string.IsNullOrEmpty(flag)) return null;
            var geo = layout?.geometry;
            if (geo?.doors != null)
                foreach (var d in geo.doors)
                    if (d?.flags != null && Array.IndexOf(d.flags, flag) >= 0 && !string.IsNullOrEmpty(d.label)) return d.label;
            if (geo?.gates != null)
                foreach (var g in geo.gates)
                    if (g != null && (g.id == flag || (!string.IsNullOrEmpty(g.requires) && g.requires.Contains(flag))) && !string.IsNullOrEmpty(g.hint))
                        return g.hint;
            if (flag.Contains("boss")) return "un guardián cierra el paso: hay que vencerlo.";
            return "la historia aún no lo ha abierto: completa antes el objetivo en curso.";
        }

        /// <summary>The ability an objective names in brackets («… (Infiltración · 2)»), or null.</summary>
        public static string AbilityOf(LayoutObjective2D objective)
        {
            string t = objective?.text;
            if (string.IsNullOrEmpty(t)) return null;
            int a = t.LastIndexOf('('), b = t.LastIndexOf(')');
            if (a < 0 || b <= a + 1) return null;
            string inner = t.Substring(a + 1, b - a - 1).Trim();
            int dot = inner.IndexOf('·');
            return dot > 0 ? inner.Substring(0, dot).Trim() + " (tecla " + inner.Substring(dot + 1).Trim() + ")" : inner;
        }

        /// <summary>
        /// Orientation help for an objective, from what the level already knows (QA 2026-12-09): where (region and chamber),
        /// which way and how far, the ability it asks for, what keeps the way closed if anything, and — only when
        /// <paramref name="detailed"/> — the chambers of the route. Chambers the player has not visited yet are never named
        /// (no spoilers, no hidden rooms): they read «una cámara sin explorar».
        /// </summary>
        public static string Explain(LevelLayout2D layout, Vector2 at, LayoutObjective2D objective, bool detailed, Func<LayoutRoom2D, bool> visited)
        {
            if (layout == null || objective == null)
                return "No hay ningún paso de la historia pendiente aquí: explora libremente, o marca un punto en el mapa para seguirlo.";
            var goal = new Vector2(objective.x, objective.y);
            var there = RoomNear(layout, goal);
            var here = RoomOnTheWay(layout, at, there);
            string Name(LayoutRoom2D r) => r != null && !r.secret && (visited == null || visited(r)) ? RoomTitle(r) : "una cámara sin explorar";
            var sb = new System.Text.StringBuilder();
            string area = layout.AreaNameAt(goal.x);
            sb.Append("Dónde: ");
            if (here != null && here == there) sb.Append("en esta misma cámara");
            else
            {
                if (!string.IsNullOrEmpty(area)) sb.Append(area).Append(" · ");
                sb.Append(Name(there));
            }
            float metres = Vector2.Distance(at, goal);
            sb.Append("\nHacia dónde: ").Append(AbyssHud.Heading(goal - at));
            if (metres >= 4f) sb.Append($", a unos {Mathf.RoundToInt(metres)} m en línea recta");
            string ability = AbilityOf(objective);
            if (!string.IsNullOrEmpty(ability)) sb.Append("\nNecesitas: ").Append(ability);
            var rooms = RouteRooms(layout, at, goal, out var locked);
            if (locked != null) sb.Append("\nCamino cerrado: ").Append(LockReason(layout, locked));
            if (detailed && rooms.Count > 0)
            {
                sb.Append("\nRuta: ");
                int shown = Mathf.Min(4, rooms.Count);
                for (int i = 0; i < shown; i++) sb.Append(i == 0 ? string.Empty : " → ").Append(Name(rooms[i]));
                if (rooms.Count > shown) sb.Append(" → …");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Where the guide points to reach <paramref name="objective"/>: see <see cref="Waypoint(LevelLayout2D, Vector2, Vector2)"/>.
        /// </summary>
        public static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, LayoutObjective2D objective) =>
            Waypoint(layout, from, new Vector2(objective.x, objective.y));

        /// <summary>
        /// Where to head now to reach <paramref name="goal"/>: the goal itself inside its chamber, otherwise the open
        /// doorway to the next chamber of the shortest route (links locked by a story flag and secret passages are not
        /// routes while another exists). The doorway is the free point (no rock) of the passage between the two chambers
        /// that is nearest to the protagonist, and a vein that carries to that chamber is its own doorway. Standing in the
        /// doorway already, the guide looks one chamber further, so it never spins on the spot.
        /// </summary>
        public static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, Vector2 goal)
        {
            LayoutRoom2D room = null;
            return Waypoint(layout, from, goal, ref room);
        }

        /// <summary>
        /// As <see cref="Waypoint(LevelLayout2D, Vector2, Vector2)"/>, remembering the chamber of the previous call in
        /// <paramref name="room"/>: while the protagonist is still inside it, it stays the chamber of the route. Where
        /// chambers overlap (the first and the last stage of the Derrumbe Cian share the shaft to the Último Respiro) the
        /// chamber is the one the protagonist came through, not a guess.
        /// </summary>
        public static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, Vector2 goal, ref LayoutRoom2D room)
        {
            var there = RoomNear(layout, goal);
            if (room != null && !room.Rect.Contains(from))
            {
                // crossing the passage toward the next chamber: still the chamber it came from until inside the next one
                var next = room == there ? null : NextRoom(layout, room, there) ?? NextRoom(layout, room, there, true);
                bool crossing = next != null && !next.Rect.Contains(from) && PassageBand(room.Rect, next.Rect).Contains(from);
                if (!crossing) room = null;
            }
            if (room == null) room = RoomOnTheWay(layout, from, there);
            return Waypoint(layout, from, goal, room, 0);
        }

        private static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, Vector2 goal, int depth) =>
            Waypoint(layout, from, goal, RoomOnTheWay(layout, from, RoomNear(layout, goal)), depth);

        private static Vector2 Waypoint(LevelLayout2D layout, Vector2 from, Vector2 goal, LayoutRoom2D here, int depth)
        {
            var there = RoomNear(layout, goal);
            if (here == null || there == null || here == there) return goal;
            // a passage still closed by the story (a talk, a guardian) can stand between here and there: the chambers
            // still show the way better than a straight line through the rock
            var next = NextRoom(layout, here, there) ?? NextRoom(layout, here, there, true);
            if (next == null) return goal;
            Vector2 door = Doorway(layout, here, next, from);
            if (depth < 2 && (door - from).sqrMagnitude < 1.6f * 1.6f)
            {
                // already at the doorway: step through it in thought and point at the following one
                Vector2 through = door + (next.Rect.center - door).normalized * 2.2f;
                if (next.Rect.Contains(through)) return Waypoint(layout, through, goal, next, depth + 1);
                // a chamber nested inside the next one (the stages of the Derrumbe Cian lie within its great hall):
                // there is no doorway to cross, the next step is already the following passage
                if (next.Rect.Contains(from))
                {
                    if (next == there) return goal;
                    var after = NextRoom(layout, next, there) ?? NextRoom(layout, next, there, true);
                    if (after != null) return Doorway(layout, next, after, from);
                }
                // standing inside the passage itself (a tall shaft between two chambers): on into the next chamber
                if ((door - from).sqrMagnitude < .25f)
                {
                    Rect r = next.Rect;
                    var inner = Rect.MinMaxRect(r.xMin + .5f, r.yMin + .5f, r.xMax - .5f, r.yMax - .5f);
                    var into = NearestFree(inner, from);
                    return (into - from).sqrMagnitude > .25f ? into : r.center;
                }
            }
            return door;
        }

        /// <summary>The band joining two chambers on each axis: their overlap, or the gap between them (half a unit of air around).</summary>
        public static Rect PassageBand(Rect a, Rect b)
        {
            float x0 = Mathf.Max(a.xMin, b.xMin), x1 = Mathf.Min(a.xMax, b.xMax);
            if (x0 > x1) { float t = x0; x0 = x1; x1 = t; }
            float y0 = Mathf.Max(a.yMin, b.yMin), y1 = Mathf.Min(a.yMax, b.yMax);
            if (y0 > y1) { float t = y0; y0 = y1; y1 = t; }
            return Rect.MinMaxRect(x0 - .5f, y0 - .5f, x1 + .5f, y1 + .5f);
        }

        private static float DistanceToRect(Rect r, Vector2 p) =>
            Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax)));

        /// <summary>The mouth of an open vein (vein_conduit) at <paramref name="at"/>, or null: the guide treats it as a doorway.</summary>
        public static LayoutEntry2D VeinAt(LevelLayout2D layout, Vector2 at)
        {
            if (layout?.entries == null) return null;
            foreach (var e in layout.entries)
                if (e != null && e.type == "vein_conduit" && Mathf.Abs(e.x - at.x) < .01f && Mathf.Abs(e.y - at.y) < .01f) return e;
            return null;
        }

        /// <summary>Tests: solid ground at a point (rock, closed gates), not a body or a trigger.</summary>
        public static Func<Vector2, bool> SolidAt = DefaultSolidAt;

        private static readonly Collider2D[] solidHits = new Collider2D[8];

        private static bool DefaultSolidAt(Vector2 p)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.NoFilter();
            filter.useTriggers = false;
            int n = Physics2D.OverlapPoint(p, filter, solidHits);
            for (int i = 0; i < n; i++)
            {
                var c = solidHits[i];
                if (c == null || c.isTrigger) continue;
                var body = c.attachedRigidbody;
                if (body != null && body.bodyType == RigidbodyType2D.Dynamic) continue;   // a creature or a protagonist
                return true;
            }
            return false;
        }

        /// <summary>
        /// The passage from <paramref name="here"/> into <paramref name="next"/> nearest to <paramref name="from"/>: a vein
        /// that leads there, else the free point of the band joining the two chambers (their shared edge, or the gap of
        /// the wall between them). Rock inside the band is skipped, so the guide finds the real opening of a long shared
        /// wall instead of pointing level with the protagonist into it.
        /// </summary>
        public static Vector2 Doorway(LevelLayout2D layout, LayoutRoom2D here, LayoutRoom2D next, Vector2 from)
        {
            Rect a = here.Rect, b = next.Rect;
            if (layout?.entries != null)
            {
                Vector2? vein = null;
                float best = float.MaxValue;
                foreach (var e in layout.entries)
                {
                    if (e == null || e.type != "vein_conduit") continue;
                    if (!string.IsNullOrEmpty(e.requiresFlag) && !GameSession.HasFlag(e.requiresFlag)) continue;
                    if (!string.IsNullOrEmpty(e.hideFlag) && GameSession.HasFlag(e.hideFlag)) continue;
                    var at = new Vector2(e.x, e.y);
                    // the mouth of a vein can sit just past the edge of its chamber (the Aldea's lies in the slope beside it)
                    if (DistanceToRect(here.Rect, at) > 2.5f || RoomNear(layout, new Vector2(e.tx, e.ty), 1.5f) != next) continue;
                    float d = (at - from).sqrMagnitude;
                    if (d < best) { best = d; vein = at; }
                }
                if (vein.HasValue) return vein.Value;
            }
            return NearestFree(PassageBand(a, b), from);
        }

        /// <summary>The point of <paramref name="area"/> nearest to <paramref name="from"/> that is not rock.</summary>
        private static Vector2 NearestFree(Rect area, Vector2 from)
        {
            float x0 = area.xMin, x1 = area.xMax, y0 = area.yMin, y1 = area.yMax;
            var nearest = new Vector2(Mathf.Clamp(from.x, x0, x1), Mathf.Clamp(from.y, y0, y1));
            if (SolidAt == null || !SolidAt(nearest)) return nearest;
            // the nearest free point of the band (a grid of at most ~900 probes, every .4 s while the guide runs)
            float step = Mathf.Max(.5f, Mathf.Sqrt((x1 - x0) * (y1 - y0) / 900f));
            Vector2 found = nearest;
            float bestFree = float.MaxValue;
            for (float y = y0; y <= y1 + .001f; y += step)
                for (float x = x0; x <= x1 + .001f; x += step)
                {
                    var p = new Vector2(x, y);
                    float d = (p - from).sqrMagnitude;
                    if (d >= bestFree || SolidAt(p)) continue;
                    bestFree = d;
                    found = p;
                }
            return found;
        }

        /// <summary>First chamber after <paramref name="from"/> on the shortest open route to <paramref name="to"/> (Dijkstra
        /// over chamber centres; the world has about a hundred chambers). With <paramref name="ignoreStoryLocks"/>, passages
        /// still closed by the story may be crossed, each at a heavy cost: the route that needs the fewest of them wins (the
        /// last passage of Kael's chase opens when he arrives; the shortcut through Cero's route, locked twice, is not
        /// the way).</summary>
        public static LayoutRoom2D NextRoom(LevelLayout2D layout, LayoutRoom2D from, LayoutRoom2D to, bool ignoreStoryLocks = false) =>
            Route(layout, from, to, ignoreStoryLocks, out _);

        private static LayoutRoom2D Route(LevelLayout2D layout, LayoutRoom2D from, LayoutRoom2D to, bool ignoreStoryLocks, out float cost)
        {
            cost = float.MaxValue;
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
                    bool locked = !string.IsNullOrEmpty(link.requiresFlag) && !GameSession.HasFlag(link.requiresFlag);
                    if (locked && !ignoreStoryLocks) continue;
                    float d = dist[cur] + Vector2.Distance(cur.Rect.center, room.Rect.center) + (locked ? LockedPassageCost : 0f);
                    if (dist.TryGetValue(room, out var known) && known <= d) continue;
                    dist[room] = d;
                    prev[room] = cur;
                    open.Add(room);
                }
            }
            if (from == to) { cost = 0f; return null; }
            if (!prev.ContainsKey(to)) return null;
            cost = dist[to];
            var step = to;
            while (prev.TryGetValue(step, out var back) && back != from) step = back;
            return step;
        }

        private const float LockedPassageCost = 2000f;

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
            hallLayout = null;
            halls.Clear();
        }
    }

    /// <summary>
    /// Guide arrows orbiting the active protagonist, each following the route through the chambers, with a column of
    /// light over its destination once it is on screen:
    /// · golden — the current story objective;
    /// · cyan — the destination the player marked on the map and chose to follow (a sanctuary, a secret to come back
    ///   to, anywhere): the guide is not only for the main story.
    /// Automatic mode (default): an arrow appears when its destination changes, after closing the map or respawning,
    /// while standing still and briefly every so often while the destination is far; "always" keeps them; "off" hides
    /// them (Options · FLECHA AL OBJETIVO). An arrow fades when its destination is close; reaching a followed mark ends
    /// the following (the mark stays on the map).
    /// </summary>
    public sealed class ObjectiveGuide2D : MonoBehaviour
    {
        /// <summary>One arrow, its halo and the light over its destination.</summary>
        private sealed class Pointer
        {
            public SpriteRenderer Arrow, Glow, Beacon, BeaconCore;
            public Transform Root, BeaconRoot;
            public Color Tint;
            public float Radius;
            public string Key;
            public float ShowTimer, Alpha, BeaconAlpha, RouteTimer, ReminderTimer = ReminderEvery;
            public Vector2 Waypoint, Goal;
            public LayoutRoom2D Room;   // the chamber of the route the protagonist is in (kept while still inside it)
            public bool HasGoal;
        }

        private Pointer story, mark;
        private float idleTimer;
        private Vector3 lastPos;
        private GameplayDirector2D subscribed;
        private const float ReminderEvery = 18f, ReachedDistance = 2.2f;

        /// <summary>Tests: where the story arrow points now, its opacity and the destination light's.</summary>
        public Vector2 CurrentWaypoint => story.Waypoint;
        public float ArrowAlpha => story.Alpha;
        public float BeaconAlpha => story.BeaconAlpha;
        /// <summary>Tests: the arrow toward the followed map mark.</summary>
        public Vector2 MarkWaypoint => mark.Waypoint;
        public float MarkArrowAlpha => mark.Alpha;
        public bool FollowingMark => mark.HasGoal;
        /// <summary>The followed mark was reached (HUD / tests); cleared when a new mark is followed.</summary>
        public event System.Action MarkReached;

        public static ObjectiveGuide2D Ensure()
        {
            var existing = FindAnyObjectByType<ObjectiveGuide2D>();
            if (existing != null) return existing;
            var go = new GameObject("[INNER ABYSS] Objective guide");
            var g = go.AddComponent<ObjectiveGuide2D>();
            g.story = CreatePointer("Story arrow", go.transform, new Color(1f, .88f, .58f), 1.3f, 42);
            g.mark = CreatePointer("Mark arrow", go.transform, new Color(.55f, 1f, .94f), 1.0f, 43);
            return g;
        }

        private static Pointer CreatePointer(string name, Transform parent, Color tint, float radius, int order)
        {
            var p = new Pointer { Tint = tint, Radius = radius };
            p.Root = new GameObject(name).transform;
            p.Root.SetParent(parent, false);
            p.Glow = WorldArt2D.CreateSprite("glow_soft", p.Root, Vector3.zero, 1.05f, new Color(tint.r, tint.g, tint.b, 0f), order - 1);
            var arrowObject = new GameObject("Arrow");
            arrowObject.transform.SetParent(p.Root, false);
            p.Arrow = arrowObject.AddComponent<SpriteRenderer>();
            p.Arrow.sprite = ArrowSprite();
            p.Arrow.sortingOrder = order;
            arrowObject.transform.localScale = Vector3.one * (.52f / Mathf.Max(.01f, p.Arrow.sprite.bounds.size.y));
            // the destination: a soft pillar of light rising from it (not parented to the orbiting arrow)
            p.BeaconRoot = new GameObject("[INNER ABYSS] " + name + " beacon").transform;
            p.Beacon = WorldArt2D.CreateSprite("glow_soft", p.BeaconRoot, Vector3.up * 1.6f, 4.2f, new Color(tint.r, tint.g, tint.b, 0f), 40);
            p.Beacon.transform.localScale = new Vector3(p.Beacon.transform.localScale.x * .32f, p.Beacon.transform.localScale.y, 1f);
            p.BeaconCore = WorldArt2D.CreateSprite("glow_soft", p.BeaconRoot, Vector3.up * .3f, 1.3f, new Color(tint.r, tint.g, tint.b, 0f), 40);
            return p;
        }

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

        /// <summary>Shows the arrows for a few seconds (map closed, checkpoint, etc.).</summary>
        public void Pulse(float seconds = 3.5f)
        {
            story.ShowTimer = Mathf.Max(story.ShowTimer, seconds);
            mark.ShowTimer = Mathf.Max(mark.ShowTimer, seconds);
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.PlayerRespawned -= OnRespawned;
            foreach (var p in new[] { story, mark })
                if (p?.BeaconRoot != null) Destroy(p.BeaconRoot.gameObject);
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
            float dt = Time.deltaTime;
            int mode = AccessibilitySettings.GuideMode;
            bool hidden = active == null || director.IsLocked || director.IsDeathSequence || mode == AccessibilitySettings.GuideOff;

            // the destinations: the story step, and the mark the player follows
            var objective = director != null ? StoryObjectives2D.Current(director.Layout) : null;
            story.HasGoal = objective != null;
            if (objective != null) story.Goal = new Vector2(objective.x, objective.y);
            var followed = director != null && director.Map != null ? director.Map.FollowedMarker : null;
            mark.HasGoal = followed != null;
            if (followed != null) mark.Goal = new Vector2(followed.x, followed.y);

            Vector3 p = active != null ? active.transform.position : Vector3.zero;
            if (!hidden)
            {
                idleTimer = (p - lastPos).sqrMagnitude < .0004f ? idleTimer + dt : 0f;
                lastPos = p;
            }
            Step(story, objective != null ? objective.id : null, director, p, dt, mode, hidden);
            Step(mark, followed != null ? $"{followed.x:0.0},{followed.y:0.0}" : null, director, p, dt, mode, hidden);

            // a followed mark that is reached has done its work: the guide stops leading there (the mark stays)
            if (!hidden && followed != null && Vector2.Distance(mark.Goal, p) < ReachedDistance)
            {
                director.Map.Follow(null);
                director.ShowMessage("Has llegado a tu marca. Abre el mapa (M / Select) para seguir otra.", 3f);
                MarkReached?.Invoke();
            }
        }

        private void Step(Pointer ptr, string key, GameplayDirector2D director, Vector3 p, float dt, int mode, bool hidden)
        {
            if (hidden || !ptr.HasGoal)
            {
                ptr.Alpha = Mathf.MoveTowards(ptr.Alpha, 0f, dt * 3f);
                ptr.BeaconAlpha = Mathf.MoveTowards(ptr.BeaconAlpha, 0f, dt * 2f);
                Apply(ptr, (Vector2)p + Vector2.up * .9f, Vector2.right);
                ApplyBeacon(ptr);
                if (!ptr.HasGoal) ptr.Key = null;
                return;
            }
            if (key != ptr.Key)
            {
                ptr.Key = key;
                ptr.Room = null;
                ptr.ShowTimer = 8f;
                ptr.RouteTimer = 0f;
            }
            if (idleTimer > 2.5f) ptr.ShowTimer = Mathf.Max(ptr.ShowTimer, .5f);
            float remaining = Vector2.Distance(ptr.Goal, p);
            // a brief reminder now and then while the destination is far (the report: "no sé qué hacer aquí")
            ptr.ReminderTimer -= dt;
            if (ptr.ReminderTimer <= 0f)
            {
                ptr.ReminderTimer = ReminderEvery;
                if (remaining > 12f) ptr.ShowTimer = Mathf.Max(ptr.ShowTimer, 3f);
            }
            ptr.ShowTimer -= dt;
            ptr.RouteTimer -= dt;
            if (ptr.RouteTimer <= 0f)
            {
                ptr.RouteTimer = .4f;
                ptr.Waypoint = StoryObjectives2D.Waypoint(director.Layout, p, ptr.Goal, ref ptr.Room);
            }
            Vector2 to = ptr.Waypoint - (Vector2)p;
            bool near = remaining < 4.5f;
            bool wantedOn = (mode == AccessibilitySettings.GuideAlways || ptr.ShowTimer > 0f) && !near;
            ptr.Alpha = Mathf.MoveTowards(ptr.Alpha, wantedOn ? 1f : 0f, dt * 2.5f);
            Apply(ptr, (Vector2)p + Vector2.up * .9f, to.sqrMagnitude > .01f ? to.normalized : Vector2.right);
            // the destination itself glows once it is on screen
            bool onScreen = ViewCull2D.InView(ptr.Goal, -.5f);
            ptr.BeaconAlpha = Mathf.MoveTowards(ptr.BeaconAlpha, onScreen && remaining > 1.5f ? 1f : 0f, dt * 1.6f);
            ApplyBeacon(ptr);
        }

        private static void Apply(Pointer ptr, Vector2 center, Vector2 dir)
        {
            float bob = .08f * Mathf.Sin(Time.time * 4f);
            ptr.Root.position = center + dir * (ptr.Radius + bob);
            ptr.Root.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            if (ptr.Arrow != null) ptr.Arrow.color = new Color(ptr.Tint.r, ptr.Tint.g, ptr.Tint.b, ptr.Alpha);
            if (ptr.Glow != null) ptr.Glow.color = new Color(ptr.Tint.r, ptr.Tint.g * .95f, ptr.Tint.b * .9f, ptr.Alpha * .55f);
        }

        private static void ApplyBeacon(Pointer ptr)
        {
            if (ptr.BeaconRoot == null) return;
            if (ptr.HasGoal) ptr.BeaconRoot.position = new Vector3(ptr.Goal.x, ptr.Goal.y - .4f, 0f);
            float breathe = .75f + .25f * Mathf.Sin(Time.time * 2.4f);
            if (ptr.Beacon != null) ptr.Beacon.color = new Color(ptr.Tint.r, ptr.Tint.g * .93f, ptr.Tint.b * .86f, ptr.BeaconAlpha * .42f * breathe);
            if (ptr.BeaconCore != null) ptr.BeaconCore.color = new Color(ptr.Tint.r, ptr.Tint.g, ptr.Tint.b, ptr.BeaconAlpha * .6f * breathe);
        }
    }
}
