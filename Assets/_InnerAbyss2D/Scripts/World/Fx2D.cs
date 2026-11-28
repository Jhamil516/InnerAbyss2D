using System.Collections.Generic;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Sprite effects from the CC0 effect library (Resources/Fx, white sheets tinted in game: green for Cero,
    /// crimson/cyan for Kael, the colour of each enemy and boss). Two kinds, described in Resources/Fx/fx_bank.json:
    /// flipbooks (a sheet played frame by frame: rings, bursts, sparks, slashes) and variants (one random cell that
    /// grows and fades: dust puffs, flashes, blasts). All effects share one pooled updater, are never spawned out of
    /// the camera's view, respect «Reducir destellos» and stay under a budget so they never bury the play.
    /// Procedural particles of the bosses remain in <see cref="BossVfx2D"/>.
    /// </summary>
    public static class Fx2D
    {
        public const int Budget = 80;
        public const string CharactersLayer = "Characters";

        /// <summary>Effects alive now and started since load (tests, diagnostics).</summary>
        public static int Alive => FxRunner2D.Instance != null ? FxRunner2D.Instance.Count : 0;
        public static int Started { get; internal set; }

        public sealed class Sheet
        {
            public Sprite[] Frames;
            public int Fps;
            public bool Flipbook;
        }

        private static Dictionary<string, Sheet> sheets;
        private static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { sheets = null; material = null; Started = 0; }

        internal static Material Material
        {
            get
            {
                if (material == null)
                {
                    var shader = Shader.Find("Sprites/Default");   // unlit: effects glow the same under every 2D light
                    if (shader != null) material = new Material(shader) { name = "Fx2D (unlit)" };
                }
                return material;
            }
        }

        public static Sheet Get(string name)
        {
            if (sheets == null) Load();
            return sheets.TryGetValue(name, out var s) ? s : null;
        }

        public static bool Has(string name) => Get(name) != null;

        private static void Load()
        {
            sheets = new Dictionary<string, Sheet>();
            var bank = Resources.Load<TextAsset>("Fx/fx_bank");
            if (bank == null || !(MiniJson.Parse(bank.text) is Dictionary<string, object> root) || !(root.TryGetValue("fx", out var f) && f is Dictionary<string, object> fx)) return;
            foreach (var kv in fx)
            {
                if (!(kv.Value is Dictionary<string, object> d)) continue;
                var tex = Resources.Load<Texture2D>("Fx/" + kv.Key);
                if (tex == null) continue;
                int cols = Num(d, "cols"), rows = Num(d, "rows"), count = Num(d, "frames"), cw = Num(d, "cellW"), ch = Num(d, "cellH");
                var frames = new Sprite[count];
                for (int i = 0; i < count; i++)
                {
                    int c = i % cols, r = i / cols;
                    // sheets are written top row first; texture space starts at the bottom
                    var rect = new Rect(c * cw, tex.height - (r + 1) * ch, cw, ch);
                    frames[i] = Sprite.Create(tex, rect, new Vector2(.5f, .5f), ch, 0, SpriteMeshType.FullRect);
                    frames[i].name = kv.Key + "_" + i;
                }
                sheets[kv.Key] = new Sheet { Frames = frames, Fps = Mathf.Max(1, Num(d, "fps")), Flipbook = (d.TryGetValue("mode", out var m) ? m as string : "") == "flipbook" };
            }
        }

        private static int Num(Dictionary<string, object> d, string k) =>
            d.TryGetValue(k, out var v) ? System.Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture) : 0;

        /// <summary>
        /// Plays an effect. <paramref name="height"/> is the world height of one cell; <paramref name="life"/> the
        /// duration of a variant (a flipbook lasts its frames); <paramref name="grow"/> the scale reached at the end;
        /// <paramref name="drift"/> a slow velocity (units/s); <paramref name="follow"/> keeps it on a moving actor.
        /// Returns false when skipped (off screen, over budget, missing sheet).
        /// </summary>
        public static bool Play(string sheet, Vector2 at, float height, Color tint, float rotation = 0f, bool flipX = false,
            float life = .45f, float grow = 1f, int order = 60, Vector2 drift = default, Transform follow = null, float speed = 1f,
            string layer = CharactersLayer, bool flash = false)
        {
            var s = Get(sheet);
            if (s == null || s.Frames.Length == 0) return false;
            if (!ViewCull2D.InView(at, 3f)) return false;
            var runner = FxRunner2D.Ensure();
            if (runner.Count >= Budget) return false;
            if (flash && AccessibilitySettings.ReduceFlashes) { tint.a *= .4f; height *= .8f; }
            Started++;
            runner.Spawn(s, at, height, tint, rotation, flipX, life, grow, order, drift, follow, speed, layer);
            return true;
        }
    }

    /// <summary>The one updater of every <see cref="Fx2D"/> effect (pooled renderers, no per-effect component).</summary>
    public sealed class FxRunner2D : MonoBehaviour
    {
        private sealed class Fx
        {
            public SpriteRenderer R;
            public Fx2D.Sheet Sheet;
            public float T, Life, Height, Grow, Speed, Alpha;
            public int Frame;
            public Vector2 Drift, Offset;
            public Transform Follow;
            public Color Tint;
        }

        public static FxRunner2D Instance { get; private set; }
        private readonly List<Fx> live = new List<Fx>();
        private readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
        public int Count => live.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static FxRunner2D Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[INNER ABYSS] Effects");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FxRunner2D>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => { if (Instance != null) Instance.Clear(); };
            return Instance;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Effects end with their scene (an effect never survives into the next one).</summary>
        public void Clear()
        {
            for (int i = live.Count - 1; i >= 0; i--) Recycle(live[i]);
            live.Clear();
        }

        internal void Spawn(Fx2D.Sheet sheet, Vector2 at, float height, Color tint, float rotation, bool flipX, float life, float grow,
            int order, Vector2 drift, Transform follow, float speed, string layer)
        {
            SpriteRenderer r;
            if (free.Count > 0) r = free.Pop();
            else
            {
                var go = new GameObject("fx");
                go.transform.SetParent(transform, false);
                r = go.AddComponent<SpriteRenderer>();
                var m = Fx2D.Material;
                if (m != null) r.sharedMaterial = m;
            }
            r.gameObject.SetActive(true);
            r.sortingLayerName = layer;
            r.sortingOrder = order;
            r.flipX = flipX;
            var t = r.transform;
            t.position = new Vector3(at.x, at.y, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, rotation);
            t.localScale = Vector3.one * height;
            int frame = sheet.Flipbook ? 0 : Random.Range(0, sheet.Frames.Length);
            r.sprite = sheet.Frames[frame];
            r.color = new Color(tint.r, tint.g, tint.b, sheet.Flipbook ? tint.a : 0f);
            float duration = sheet.Flipbook ? sheet.Frames.Length / (sheet.Fps * Mathf.Max(.1f, speed)) : Mathf.Max(.05f, life);
            live.Add(new Fx
            {
                R = r, Sheet = sheet, T = 0f, Life = duration, Height = height, Grow = grow, Speed = Mathf.Max(.1f, speed), Alpha = tint.a,
                Frame = frame, Drift = drift, Follow = follow, Offset = follow != null ? at - (Vector2)follow.position : Vector2.zero, Tint = tint,
            });
        }

        private void Recycle(Fx f)
        {
            if (f.R == null) return;
            f.R.gameObject.SetActive(false);
            f.R.sprite = null;
            free.Push(f.R);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var f = live[i];
                f.T += dt;
                if (f.R == null || f.T >= f.Life) { Recycle(f); live.RemoveAt(i); continue; }
                float u = f.T / f.Life;
                var tr = f.R.transform;
                if (f.Follow != null) tr.position = (Vector3)((Vector2)f.Follow.position + f.Offset);
                if (f.Drift != Vector2.zero) tr.position += (Vector3)(f.Drift * dt);
                float a;
                if (f.Sheet.Flipbook)
                {
                    int frame = Mathf.Min(f.Sheet.Frames.Length - 1, (int)(f.T * f.Sheet.Fps * f.Speed));
                    if (frame != f.Frame) { f.Frame = frame; f.R.sprite = f.Sheet.Frames[frame]; }
                    a = u < .7f ? 1f : 1f - (u - .7f) / .3f;
                }
                else a = u < .15f ? u / .15f : 1f - (u - .15f) / .85f;
                tr.localScale = Vector3.one * (f.Height * Mathf.Lerp(1f, f.Grow, u));
                f.R.color = new Color(f.Tint.r, f.Tint.g, f.Tint.b, f.Alpha * Mathf.Clamp01(a));
            }
        }
    }
}
