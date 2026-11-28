using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// The ambient life of each act around the camera, from the CC0 effect sheets (Fx2D): Act I bubbles rising in the
    /// fluid, Act II spores drifting on the breath of the forest, Act III dust of decay falling (cold sparks in the
    /// buried labs), Act IV core energy rising and faint pulse waves far behind. One pooled emitter of a few dozen
    /// small, translucent sprites behind the characters: depth without hiding the play. Each particle fades in and out
    /// (never pops), lives only inside the view, stops during the endings.
    /// </summary>
    public sealed class ActAmbience2D : MonoBehaviour
    {
        public const int Count = 24;
        private enum Style { None, Bubbles, Spores, Dust, Labs, Core }

        private struct P { public SpriteRenderer R; public Vector2 V; public float Life, Max, Alpha, Phase; }
        private readonly P[] parts = new P[Count];
        private Style style = Style.None;
        private float poll, pulse;
        private GameplayDirector2D director;

        /// <summary>The style of the act playing now (tests).</summary>
        public string Current => style.ToString();
        public static ActAmbience2D Instance { get; private set; }

        public static ActAmbience2D Ensure(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Act ambience");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<ActAmbience2D>();
            return Instance;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Awake()
        {
            director = GetComponentInParent<GameplayDirector2D>();
            var mat = Fx2D.Material;
            for (int i = 0; i < Count; i++)
            {
                var go = new GameObject("ambient");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                if (mat != null) r.sharedMaterial = mat;
                r.sortingLayerName = Fx2D.CharactersLayer;
                r.sortingOrder = -20;   // behind the characters
                r.enabled = false;
                parts[i] = new P { R = r };
            }
        }

        private Style StyleFor()
        {
            if (director == null) director = GameplayDirector2D.Instance;
            if (director == null || FinalEnding2D.Instance != null) return Style.None;
            var active = director.Active;
            var area = active != null && director.Layout != null ? director.Layout.AreaAt(active.transform.position.x) : null;
            string id = area?.id ?? string.Empty;
            if (id.StartsWith("act2")) return Style.Spores;
            if (id == "act3.area.labs") return Style.Labs;
            if (id.StartsWith("act3")) return Style.Dust;
            if (id.StartsWith("act4")) return Style.Core;
            return Style.Bubbles;
        }

        private void Spawn(int i, Rect view, bool anywhere)
        {
            var p = parts[i];
            Fx2D.Sheet sheet; Color c; float size; Vector2 v; Vector2 at;
            float x = Random.Range(view.xMin, view.xMax);
            switch (style)
            {
                case Style.Bubbles:
                    sheet = Fx2D.Get("fx_bubbles"); c = new Color(1f, .78f, .82f, .32f); size = Random.Range(.35f, .7f);
                    v = new Vector2(Random.Range(-.08f, .08f), Random.Range(.35f, .75f));
                    at = new Vector2(x, anywhere ? Random.Range(view.yMin, view.yMax) : view.yMin - .5f); break;
                case Style.Spores:
                    sheet = Fx2D.Get("fx_glow"); c = new Color(.85f, 1f, .55f, .38f); size = Random.Range(.16f, .3f);
                    v = new Vector2(Random.Range(.15f, .45f), Random.Range(-.08f, .12f));
                    at = new Vector2(anywhere ? x : view.xMin - .3f, Random.Range(view.yMin, view.yMax)); break;
                case Style.Dust:
                    sheet = Fx2D.Get("fx_puff"); c = new Color(.72f, .62f, .64f, .22f); size = Random.Range(.08f, .16f);
                    v = new Vector2(Random.Range(-.1f, .1f), Random.Range(-.55f, -.25f));
                    at = new Vector2(x, anywhere ? Random.Range(view.yMin, view.yMax) : view.yMax + .3f); break;
                case Style.Labs:
                    sheet = Fx2D.Get("fx_glow"); c = new Color(.55f, .95f, 1f, .35f); size = Random.Range(.1f, .2f);
                    v = new Vector2(Random.Range(-.12f, .12f), Random.Range(-.2f, .25f));
                    at = new Vector2(x, Random.Range(view.yMin, view.yMax)); break;
                default:
                    sheet = Fx2D.Get("fx_glow"); c = new Color(1f, .6f, .85f, .34f); size = Random.Range(.14f, .28f);
                    v = new Vector2(Random.Range(-.1f, .1f), Random.Range(.25f, .6f));
                    at = new Vector2(x, anywhere ? Random.Range(view.yMin, view.yMax) : view.yMin - .3f); break;
            }
            if (sheet == null) { p.R.enabled = false; parts[i] = p; return; }
            p.R.sprite = sheet.Frames[Random.Range(0, sheet.Frames.Length)];
            p.R.color = new Color(c.r, c.g, c.b, 0f);
            p.R.transform.position = at;
            p.R.transform.localScale = Vector3.one * size;
            p.R.enabled = true;
            p.V = v;
            p.Max = Random.Range(5f, 9f);
            p.Life = anywhere ? Random.Range(.2f, 1f) * p.Max : p.Max;
            p.Alpha = c.a;
            p.Phase = Random.Range(0f, 6.28f);
            parts[i] = p;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            poll -= Time.unscaledDeltaTime;
            if (poll <= 0f)
            {
                poll = .5f;
                var next = StyleFor();
                if (next != style)
                {
                    style = next;
                    for (int i = 0; i < Count; i++) parts[i].Life = Mathf.Min(parts[i].Life, 1f);   // fade the old style out
                }
            }
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector2 c0 = cam.transform.position;
            var view = new Rect(c0.x - w, c0.y - h, w * 2f, h * 2f);
            float dt = Time.deltaTime;
            for (int i = 0; i < Count; i++)
            {
                var p = parts[i];
                if (style == Style.None)
                {
                    if (p.R.enabled) { p.Life -= dt; if (p.Life <= 0f) p.R.enabled = false; }
                    parts[i] = p;
                    continue;
                }
                var t = p.R.transform;
                bool outside = !p.R.enabled || Mathf.Abs(t.position.x - c0.x) > w + 2f || Mathf.Abs(t.position.y - c0.y) > h + 2f;
                if (p.Life <= 0f || outside) { Spawn(i, view, !p.R.enabled); continue; }
                p.Life -= dt;
                float wobble = Mathf.Sin(Time.time * 1.3f + p.Phase) * .12f;
                t.position += (Vector3)((p.V + new Vector2(wobble, 0f)) * dt);
                float u = 1f - p.Life / p.Max;
                float a = u < .15f ? u / .15f : p.Life < 1f ? p.Life : 1f;   // fades in and out
                var col = p.R.color;
                p.R.color = new Color(col.r, col.g, col.b, p.Alpha * Mathf.Clamp01(a));
                parts[i] = p;
            }
            // Act IV: the heart of the organism beats far behind (a faint ring, every few seconds)
            if (style == Style.Core && director != null && !director.IsLocked)
            {
                pulse -= dt;
                if (pulse <= 0f)
                {
                    pulse = Random.Range(3.2f, 4.6f);
                    Fx2D.Play("fx_wave", c0 + new Vector2(Random.Range(-w * .5f, w * .5f), Random.Range(-h * .2f, h * .4f)), h * 1.6f,
                        new Color(1f, .55f, .75f, .12f), speed: .5f, order: -21);
                }
            }
        }
    }
}
