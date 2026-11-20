using System;
using InnerAbyss2D.Core;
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
    }

    /// <summary>
    /// Ori-style guidance: the first objective of the level whose prerequisite is met and whose flag is
    /// not yet set is "where to go now". It drives the HUD objective line, the pulsing marker on the map
    /// and the discreet guide arrow next to the protagonist. Pure data, no extra save state.
    /// </summary>
    public static class StoryObjectives2D
    {
        public static LayoutObjective2D Current(LevelLayout2D layout)
        {
            if (layout?.objectives == null) return null;
            foreach (var o in layout.objectives)
            {
                if (o == null) continue;
                if (!string.IsNullOrEmpty(o.requires) && !GameSession.HasFlag(o.requires)) continue;
                if (!string.IsNullOrEmpty(o.doneFlag) && GameSession.HasFlag(o.doneFlag)) continue;
                return o;
            }
            return null;
        }
    }

    /// <summary>
    /// Discreet guide arrow orbiting the active protagonist toward the current objective. It appears when
    /// the objective changes, after closing the map, or after a few seconds standing still, and fades
    /// when the objective is close or on screen (no permanent HUD clutter, GDD v4.0 §8.1).
    /// </summary>
    public sealed class ObjectiveGuide2D : MonoBehaviour
    {
        private SpriteRenderer arrow, glow;
        private string lastObjective;
        private float showTimer, idleTimer, alpha;
        private Vector3 lastPos;

        public static ObjectiveGuide2D Ensure()
        {
            var existing = FindAnyObjectByType<ObjectiveGuide2D>();
            if (existing != null) return existing;
            var go = new GameObject("[INNER ABYSS] Objective guide");
            var g = go.AddComponent<ObjectiveGuide2D>();
            g.glow = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, .9f, new Color(1f, .85f, .55f, 0f), 41);
            var arrowObject = new GameObject("Arrow");
            arrowObject.transform.SetParent(go.transform, false);
            g.arrow = arrowObject.AddComponent<SpriteRenderer>();
            g.arrow.sprite = ArrowSprite();
            g.arrow.sortingOrder = 42;
            arrowObject.transform.localScale = Vector3.one * (.42f / Mathf.Max(.01f, g.arrow.sprite.bounds.size.y));
            return g;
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

        /// <summary>Shows the arrow for a few seconds (map closed, checkpoint, etc.).</summary>
        public void Pulse(float seconds = 3.5f) => showTimer = Mathf.Max(showTimer, seconds);

        private void LateUpdate()
        {
            var director = GameplayDirector2D.Instance;
            var active = director != null ? director.Active : null;
            var objective = director != null ? StoryObjectives2D.Current(director.Layout) : null;
            float dt = Time.deltaTime;
            if (active == null || objective == null || director.IsLocked || director.IsDeathSequence)
            {
                alpha = Mathf.MoveTowards(alpha, 0f, dt * 3f);
                Apply(active != null ? (Vector2)active.transform.position : Vector2.zero, Vector2.right);
                return;
            }
            if (objective.id != lastObjective) { lastObjective = objective.id; showTimer = 5f; }
            Vector3 p = active.transform.position;
            idleTimer = (p - lastPos).sqrMagnitude < .0004f ? idleTimer + dt : 0f;
            lastPos = p;
            if (idleTimer > 4f) showTimer = Mathf.Max(showTimer, .5f);
            showTimer -= dt;
            Vector2 target = new Vector2(objective.x, objective.y);
            Vector2 to = target - (Vector2)p;
            bool near = to.magnitude < 4.5f;
            float wanted = showTimer > 0f && !near ? 1f : 0f;
            alpha = Mathf.MoveTowards(alpha, wanted, dt * 2.5f);
            Apply((Vector2)p + Vector2.up * .9f, to.sqrMagnitude > .01f ? to.normalized : Vector2.right);
        }

        private void Apply(Vector2 center, Vector2 dir)
        {
            float bob = .08f * Mathf.Sin(Time.time * 4f);
            transform.position = center + dir * (1.25f + bob);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            if (arrow != null) arrow.color = new Color(1f, .9f, .65f, alpha);
            if (glow != null) glow.color = new Color(1f, .85f, .55f, alpha * .45f);
        }
    }
}
