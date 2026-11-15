using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Ambient life for the organism: luminous polyps growing on tissue tops (swaying, a few with
    /// light), drifting glow-mites that shy away from the protagonists, and slow light shafts.
    /// Purely visual; budgets keep it light (shared counters for lights and creatures).
    /// </summary>
    public static class AmbientLife2D
    {
        private const int LightBudget = 28;
        private static int lightsUsed;
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { lightsUsed = 0; sprites.Clear(); }

        internal static Sprite LayerSprite(string name, Vector2 pivot)
        {
            string key = name + pivot;
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("World/Layers/" + name);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100f);
            sprites[key] = s;
            return s;
        }

        /// <summary>Polyps rooted along a walkable tissue top (deterministic per block).</summary>
        public static void GrowPolyps(Transform parent, float x0, float x1, float top, int seed)
        {
            var rnd = new System.Random(seed * 31 + 7);
            float w = x1 - x0;
            int count = Mathf.FloorToInt(w / 2.6f);
            for (int i = 0; i < count; i++)
            {
                if (rnd.NextDouble() < .35) continue;
                float x = Mathf.Lerp(x0 + .5f, x1 - .5f, (float)rnd.NextDouble());
                int variant = rnd.Next(0, 3);
                var sprite = LayerSprite("polyp_" + variant, new Vector2(.5f, 0f));
                if (sprite == null) return;
                var go = new GameObject("Polyp");
                go.transform.SetParent(parent, true);
                go.transform.position = new Vector3(x, top - .04f, 0f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = rnd.NextDouble() < .7 ? -4 : 12;   // a few grow in front of the characters
                float h = .45f + (float)rnd.NextDouble() * .5f;
                go.transform.localScale = Vector3.one * (h / sprite.bounds.size.y) * (rnd.NextDouble() < .5 ? 1f : -1f);
                go.transform.localScale = new Vector3(go.transform.localScale.x, Mathf.Abs(go.transform.localScale.y), 1f);
                go.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Sway, .6f + (float)rnd.NextDouble() * .6f, r);
                if (lightsUsed < LightBudget && rnd.NextDouble() < .3)
                {
                    lightsUsed++;
                    var lightColor = variant == 1 ? new Color(1f, .55f, .62f) : new Color(.45f, 1f, .8f);
                    var light = WorldPickup2D.AddGlow(go, lightColor, 1.4f, .55f);
                    go.AddComponent<DecorAnimator2D>().SetupLight(light, .7f);
                }
            }
        }

        /// <summary>Soft slanted light shaft (purely decorative).</summary>
        public static void Shaft(Transform parent, Vector2 at, float width, float height, float rot, Color tint)
        {
            var sprite = LayerSprite("light_shaft", new Vector2(.5f, 1f));
            if (sprite == null) return;
            var go = new GameObject("Light shaft");
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rot);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = tint;
            r.sortingOrder = -12;
            go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
            go.AddComponent<ShaftShimmer2D>().Base = tint;
        }
    }

    public sealed class ShaftShimmer2D : MonoBehaviour
    {
        public Color Base;
        private SpriteRenderer r;
        private float phase;
        private void Start() { r = GetComponent<SpriteRenderer>(); phase = Random.value * 10f; }
        private void Update()
        {
            if (r == null) return;
            var c = Base;
            c.a *= .75f + .25f * Mathf.Sin(Time.time * .6f + phase) * Mathf.Sin(Time.time * .23f + phase * 2f);
            r.color = c;
        }
    }

    /// <summary>Small luminous creatures drifting inside a box; they dart away from the protagonists.</summary>
    public sealed class AmbientCritters2D : MonoBehaviour
    {
        private struct Mite { public Transform t; public Vector2 v; public float phase; }
        private readonly List<Mite> mites = new List<Mite>();
        private Rect area;

        public void Setup(Vector2 size, int count, Color tint, int order)
        {
            area = new Rect((Vector2)transform.position - size * .5f, size);
            var sprite = AmbientLife2D.LayerSprite("glow_mite", new Vector2(.6f, .5f));
            if (sprite == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Glow mite");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax), 0f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.color = tint;
                r.sortingOrder = order;
                go.transform.localScale = Vector3.one * (.32f / sprite.bounds.size.x);
                if (i % 4 == 0) WorldPickup2D.AddGlow(go, tint, .9f, .5f);
                mites.Add(new Mite { t = go.transform, v = Random.insideUnitCircle * .5f, phase = Random.value * 10f });
            }
        }

        private void Update()
        {
            var active = GameplayDirector2D.Instance != null ? GameplayDirector2D.Instance.Active : null;
            Vector2 player = active != null ? (Vector2)active.transform.position + Vector2.up * .8f : new Vector2(1e6f, 1e6f);
            float dt = Time.deltaTime, time = Time.time;
            for (int i = 0; i < mites.Count; i++)
            {
                var m = mites[i];
                if (m.t == null) continue;
                Vector2 p = m.t.position;
                Vector2 wander = new Vector2(Mathf.PerlinNoise(time * .4f + m.phase, 0f) - .5f, Mathf.PerlinNoise(0f, time * .4f + m.phase) - .5f) * 2.2f;
                Vector2 away = p - player;
                if (away.sqrMagnitude < 2.4f) wander += away.normalized * 4f;             // shy creatures
                if (!area.Contains(p)) wander += (area.center - p).normalized * 1.5f;
                m.v = Vector2.Lerp(m.v, wander, dt * 2f);
                p += m.v * dt;
                m.t.position = p;
                if (Mathf.Abs(m.v.x) > .05f) m.t.localScale = new Vector3(Mathf.Abs(m.t.localScale.x) * Mathf.Sign(m.v.x), m.t.localScale.y, 1f);
                mites[i] = m;
            }
        }
    }
}
