using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Cheap ambient animation for decor: pulse, sway, breathe, flowing conduits, flickering lights. Thousands of pieces
    /// exist in the one-scene world, so they have no Update of their own: <see cref="ViewTicker2D"/> animates only
    /// the pieces near the camera.
    /// </summary>
    public sealed class DecorAnimator2D : MonoBehaviour, IViewTick2D
    {
        public enum Mode { Pulse, Sway, Breathe, Flow, Light }
        private Mode mode;
        private float speed = 1f, phase;
        private SpriteRenderer target;
        private Light2D light2D;
        private Vector3 baseScale;
        private float baseIntensity;
        private Vector2 baseSize;
        private bool ready;

        public void Setup(Mode animationMode, float animationSpeed, SpriteRenderer renderer)
        {
            mode = animationMode;
            speed = animationSpeed <= 0f ? 1f : animationSpeed;
            target = renderer;
            phase = Random.Range(0f, 6.28f);
            baseScale = renderer.transform.localScale;
            baseSize = renderer.size;
            Ready();
        }

        public void SetupLight(Light2D light, float animationSpeed)
        {
            mode = Mode.Light;
            light2D = light;
            speed = animationSpeed <= 0f ? 1f : animationSpeed;
            baseIntensity = light.intensity;
            phase = Random.Range(0f, 6.28f);
            Ready();
        }

        private void Ready()
        {
            ready = true;
            if (isActiveAndEnabled) ViewTicker2D.Add(this, transform.position);
        }

        private void OnEnable() { if (ready) ViewTicker2D.Add(this, transform.position); }
        private void OnDisable() => ViewTicker2D.Remove(this);

        public void ViewTick(float time)
        {
            float t = time * speed + phase;
            switch (mode)
            {
                case Mode.Pulse:
                    if (target == null) return;
                    float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.2f)), 6f);
                    target.transform.localScale = baseScale * (1f + .06f * beat + .015f * Mathf.Sin(t));
                    var pc = target.color;
                    target.color = new Color(pc.r, pc.g, pc.b, .85f + .15f * beat);
                    break;
                case Mode.Sway:
                    if (target == null) return;
                    target.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * .9f) * 4f);
                    break;
                case Mode.Breathe:
                    if (target == null) return;
                    target.transform.localScale = baseScale * (1f + .02f * Mathf.Sin(t * 1.3f));
                    break;
                case Mode.Flow:
                    if (target == null) return;
                    // travelling pulse of brightness (blood/fluid flowing through the conduit)
                    float flow = .5f + .5f * Mathf.Sin(t * 3f);
                    target.color = new Color(.82f + .18f * flow, .78f + .1f * flow, .8f + .1f * flow, 1f);
                    break;
                case Mode.Light:
                    if (light2D != null) light2D.intensity = baseIntensity * (.85f + .15f * Mathf.Sin(t * 2.7f) + .05f * Mathf.Sin(t * 7.3f));
                    break;
            }
        }
    }

    /// <summary>An ambient animation driven by <see cref="ViewTicker2D"/> only while it is near the camera.</summary>
    public interface IViewTick2D
    {
        void ViewTick(float time);
    }

    /// <summary>
    /// Drives ambient-only animation (decor, village pieces) for what the camera can see. Pieces register at their
    /// (static) position in 16 u columns; each frame only the columns around the camera are walked, so the cost
    /// follows what is on screen instead of the size of the world. Never used for gameplay.
    /// </summary>
    public sealed class ViewTicker2D : MonoBehaviour
    {
        private const float Column = 16f, Margin = 10f;

        private sealed class Entry
        {
            public IViewTick2D Tick;
            public Object Owner;
            public Vector2 Position;
        }

        private static ViewTicker2D instance;
        private static readonly Dictionary<int, List<Entry>> columns = new Dictionary<int, List<Entry>>();
        private static readonly Dictionary<IViewTick2D, int> columnOf = new Dictionary<IViewTick2D, int>();

        /// <summary>Pieces registered (tests and diagnostics).</summary>
        public static int Count => columnOf.Count;
        /// <summary>Pieces animated on the last frame.</summary>
        public static int Ticked { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            columns.Clear();
            columnOf.Clear();
            Ticked = 0;
        }

        public static void Add(IViewTick2D tick, Vector2 position)
        {
            if (tick == null || !Application.isPlaying || columnOf.ContainsKey(tick)) return;
            if (instance == null)
            {
                // lives across scene loads: pieces leave on their own when they are disabled or destroyed
                var go = new GameObject("[INNER ABYSS] View ticker");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ViewTicker2D>();
            }
            int key = Mathf.FloorToInt(position.x / Column);
            if (!columns.TryGetValue(key, out var list)) columns[key] = list = new List<Entry>();
            list.Add(new Entry { Tick = tick, Owner = tick as Object, Position = position });
            columnOf[tick] = key;
        }

        public static void Remove(IViewTick2D tick)
        {
            if (tick == null || !columnOf.TryGetValue(tick, out int key)) return;
            columnOf.Remove(tick);
            if (!columns.TryGetValue(key, out var list)) return;
            for (int i = list.Count - 1; i >= 0; i--)
                if (ReferenceEquals(list[i].Tick, tick)) { list.RemoveAt(i); break; }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            var cam = Camera.main;
            Ticked = 0;
            if (cam == null) return;
            Vector2 c = cam.transform.position;
            float h = cam.orthographic ? cam.orthographicSize : 30f;
            float hw = h * cam.aspect + Margin, hh = h + Margin;
            int k0 = Mathf.FloorToInt((c.x - hw) / Column), k1 = Mathf.FloorToInt((c.x + hw) / Column);
            float time = Time.time;
            for (int k = k0; k <= k1; k++)
            {
                if (!columns.TryGetValue(k, out var list)) continue;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var e = list[i];
                    if (e.Owner == null) { list.RemoveAt(i); columnOf.Remove(e.Tick); continue; }   // destroyed with its scene
                    if (Mathf.Abs(e.Position.y - c.y) > hh) continue;
                    e.Tick.ViewTick(time);
                    Ticked++;
                }
            }
        }
    }

    /// <summary>
    /// Whether a world point is within the main camera's view plus a margin (camera read once per frame). Ambient-only
    /// work uses it to skip the off-screen part of the world; it never gates gameplay.
    /// </summary>
    public static class ViewCull2D
    {
        private static int frame = -1;
        private static bool hasCamera;
        private static Vector2 centre, half;

        public static bool InView(Vector3 point, float margin)
        {
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                var cam = Camera.main;
                hasCamera = cam != null;
                if (hasCamera)
                {
                    centre = cam.transform.position;
                    float h = cam.orthographic ? cam.orthographicSize : 30f;
                    half = new Vector2(h * cam.aspect, h);
                }
            }
            return !hasCamera || (Mathf.Abs(point.x - centre.x) <= half.x + margin && Mathf.Abs(point.y - centre.y) <= half.y + margin);
        }
    }
}
