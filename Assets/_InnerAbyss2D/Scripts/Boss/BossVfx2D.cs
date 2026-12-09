using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Lightweight combat VFX for the Crimson Sentinel (and reusable by other enemies): organic dust,
    /// tissue debris, carapace shards, sparks and rings. One pooled particle renderer per burst,
    /// a global particle budget keeps the fight stable, and nothing here affects gameplay.
    /// </summary>
    public static class BossVfx2D
    {
        public const int ParticleBudget = 220;
        internal static int Alive;
        public static int AliveParticles => Alive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Alive = 0;

        public static void Dust(Vector2 at, int count, float spread) =>
            Burst(at, count, "glow_soft", new Color(.42f, .2f, .24f, .7f), new Vector2(-spread * 2.2f, spread * 2.2f), new Vector2(.4f, 1.6f), .9f, .35f, .75f, -1.2f, 9);

        public static void Debris(Vector2 at, int dir, int count) =>
            Burst(at, count, "fx_drop", new Color(.75f, .2f, .28f, .95f), dir >= 0 ? new Vector2(.5f, 3.5f) : new Vector2(-3.5f, -.5f), new Vector2(1.2f, 3.2f), .55f, .14f, .22f, 9f, 13);

        public static void Shards(Vector2 at, int dir, int count)
        {
            var range = dir == 0 ? new Vector2(-5f, 5f) : dir > 0 ? new Vector2(.6f, 6f) : new Vector2(-6f, -.6f);
            Burst(at, count, "shard", new Color(.95f, .32f, .38f, 1f), range, new Vector2(2f, 6f), .8f, .16f, .3f, 16f, 24, spin: true);
        }

        public static void Sparks(Vector2 at, Color color, int count) =>
            Burst(at, count, "glow_soft", color, new Vector2(-6f, 6f), new Vector2(-1f, 6f), .35f, .08f, .14f, 10f, 30, additive: true);

        /// <summary>Expanding ring; <paramref name="implode"/> shrinks inward (charging tell).</summary>
        public static void Ring(Vector2 at, Color color, float size, float seconds, bool implode)
        {
            var go = new GameObject("FX - boss ring");
            go.transform.position = at;
            var ring = go.AddComponent<BossRingFx2D>();
            ring.Begin(color, size, seconds, implode);
        }

        private static void Burst(Vector2 at, int count, string sprite, Color color, Vector2 vx, Vector2 vy, float life, float sizeMin, float sizeMax,
            float gravity, int order, bool spin = false, bool additive = false)
        {
            count = Mathf.Min(count, ParticleBudget - Alive);
            if (count <= 0) return;
            var go = new GameObject("FX - boss particles");
            go.transform.position = at;
            go.AddComponent<BossParticles2D>().Begin(count, WorldArt2D.Get(sprite), color, vx, vy, life, sizeMin, sizeMax, gravity, order, spin);
        }
    }

    public sealed class BossParticles2D : MonoBehaviour
    {
        private struct P { public Transform t; public SpriteRenderer r; public Vector2 v; public float life, max, size, spin; }
        private readonly List<P> parts = new List<P>();
        private float gravity;
        private Color color;

        public void Begin(int count, Sprite sprite, Color tint, Vector2 vx, Vector2 vy, float life, float sizeMin, float sizeMax, float g, int order, bool spin)
        {
            gravity = g;
            color = tint;
            float unit = sprite != null ? Mathf.Max(.01f, sprite.bounds.size.x) : 1f;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("p");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = order;
                r.color = tint;
                float size = Random.Range(sizeMin, sizeMax);
                go.transform.localScale = Vector3.one * (size / unit);
                go.transform.localPosition = Random.insideUnitCircle * .2f;
                parts.Add(new P { t = go.transform, r = r, v = new Vector2(Random.Range(vx.x, vx.y), Random.Range(vy.x, vy.y)), life = life * Random.Range(.7f, 1.2f), max = life, size = size, spin = spin ? Random.Range(-720f, 720f) : 0f });
            }
            BossVfx2D.Alive += count;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.life -= dt;
                if (p.life <= 0f || p.t == null)
                {
                    if (p.t != null) Destroy(p.t.gameObject);
                    parts.RemoveAt(i);
                    BossVfx2D.Alive = Mathf.Max(0, BossVfx2D.Alive - 1);
                    continue;
                }
                p.v.y -= gravity * dt;
                p.v *= 1f - 1.6f * dt;
                p.t.localPosition += (Vector3)(p.v * dt);
                if (p.spin != 0f) p.t.Rotate(0f, 0f, p.spin * dt);
                var c = color;
                c.a *= Mathf.Clamp01(p.life / (p.max * .5f));
                p.r.color = c;
                parts[i] = p;
            }
            if (parts.Count == 0) Destroy(gameObject);
        }

        private void OnDestroy() => BossVfx2D.Alive = Mathf.Max(0, BossVfx2D.Alive - parts.Count);
    }

    public sealed class BossRingFx2D : MonoBehaviour
    {
        private SpriteRenderer r;
        private float age, life, size;
        private bool implode;
        private Color color;

        public void Begin(Color tint, float worldSize, float seconds, bool inward)
        {
            r = gameObject.AddComponent<SpriteRenderer>();
            r.sprite = WorldArt2D.Get("ring_cyan");
            r.sortingOrder = 18;
            color = tint;
            size = worldSize / Mathf.Max(.01f, r.sprite.bounds.size.x);
            life = Mathf.Max(.05f, seconds);
            implode = inward;
            Update();
        }

        private void Update()
        {
            age += Time.deltaTime;
            float u = Mathf.Clamp01(age / life);
            float k = implode ? Mathf.Lerp(1f, .25f, u * u) : Mathf.Lerp(.25f, 1f, 1f - (1f - u) * (1f - u));
            transform.localScale = Vector3.one * size * k;
            var c = color;
            c.a *= implode ? Mathf.Lerp(.3f, 1f, u) : 1f - u;
            r.color = c;
            if (age >= life) Destroy(gameObject);
        }
    }

    /// <summary>Flat pulsing warning on the floor matching an attack's real area; fades out by itself.</summary>
    public sealed class TelegraphMarker2D : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private float life, age;
        private Color color;

        public static TelegraphMarker2D Zone(Vector2 groundCenter, float width, float seconds, Color color)
        {
            var go = new GameObject("Boss telegraph");
            go.transform.position = groundCenter + Vector2.up * .12f;
            var marker = go.AddComponent<TelegraphMarker2D>();
            marker.sprite = go.AddComponent<SpriteRenderer>();
            marker.sprite.sprite = WorldArt2D.Get("glow_soft");
            marker.sprite.sortingOrder = 8;
            color.a = Mathf.Max(color.a, .8f);   // must read clearly on the crimson floor
            var size = marker.sprite.sprite.bounds.size;
            go.transform.localScale = new Vector3(width / Mathf.Max(.01f, size.x) * 1.15f, .55f / Mathf.Max(.01f, size.y), 1f);
            marker.life = Mathf.Max(.1f, seconds);
            marker.color = color;
            marker.sprite.color = new Color(color.r, color.g, color.b, 0f);
            return marker;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float u = age / life;
            float pulse = .65f + .35f * Mathf.Sin(age * (14f + 14f * u));   // quickens as the hit approaches
            float a = Mathf.Min(1f, color.a * 1.15f) * Mathf.Clamp01(age / .08f) * pulse * (u > .85f ? Mathf.Clamp01((1f - u) / .15f) : 1f);
            sprite.color = new Color(color.r, color.g, color.b, a);
            if (age >= life) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Ground shockwave that travels along the floor from an impact. It hurts the active protagonist
    /// once if their feet are below the crest when it passes — jump or dash through it.
    /// </summary>
    public sealed class GroundWave2D : MonoBehaviour
    {
        private const float Speed = 8.5f, Crest = .6f;
        private int dir;
        private float travelled, range;
        private bool hit;
        private SpriteRenderer visual;
        private Component owner;

        public static GroundWave2D Spawn(CrimsonSentinelBoss2D boss, Vector2 origin, int direction, float range) => SpawnFor(origin, direction, range, boss);

        /// <summary>A shockwave raised by any boss (the owner is the source of the hit: parries and blocks apply to it).</summary>
        public static GroundWave2D SpawnFor(Vector2 origin, int direction, float range, Component boss)
        {
            var go = new GameObject("Boss ground wave");
            go.transform.position = origin;
            var w = go.AddComponent<GroundWave2D>();
            w.owner = boss;
            w.dir = direction >= 0 ? 1 : -1;
            w.range = range;
            w.visual = go.AddComponent<SpriteRenderer>();
            w.visual.sprite = EnemyArt2D.Get("shockwave");
            w.visual.sortingOrder = 17;
            w.visual.color = new Color(1f, .5f, .45f, .95f);
            float h = w.visual.sprite != null ? Mathf.Max(.01f, w.visual.sprite.bounds.size.y) : 1f;
            go.transform.localScale = new Vector3(w.dir * .9f / h, 1.1f / h, 1f);
            return w;
        }

        private void Update()
        {
            float step = Speed * Time.deltaTime;
            // stop at walls / ledges: the wave rides the floor
            Vector2 p = transform.position;
            Vector2 next = p + new Vector2(dir * step, 0f);
            var ground = Physics2D.Raycast(next + Vector2.up * .4f, Vector2.down, .9f, 1 << LevelGeometry2D.GroundLayer);
            var wall = Physics2D.Raycast(p + Vector2.up * .3f, Vector2.right * dir, step + .1f, 1 << LevelGeometry2D.GroundLayer);
            if (ground.collider == null || (wall.collider != null && !wall.collider.usedByEffector)) range = travelled;
            transform.position = next;
            travelled += step;
            float u = travelled / Mathf.Max(.01f, range);
            visual.color = new Color(1f, .5f, .45f, .95f * Mathf.Clamp01(1.2f - u));
            if (Random.value < .35f) BossVfx2D.Dust(next, 1, .4f);
            TryHit(next);
            if (travelled >= range) Destroy(gameObject);
        }

        private void TryHit(Vector2 at)
        {
            var switcher = owner != null ? FindAnyObjectByType<CharacterSwitcher2D>() : null;
            if (switcher == null) return;
            if (HitBody(switcher.ActiveCharacter, at)) hit = true;
            // the wave rolls on through the companion's feet too (ProtagonistBodies2D); one hit per body
            var companion = ProtagonistBodies2D.ExposedCompanion();
            if (companion != null && companion != companionHit && HitBody(companion, at)) companionHit = companion;
        }

        private CharacterMotor2D companionHit;

        private bool HitBody(CharacterMotor2D target, Vector2 at)
        {
            if (target == null || !target.TryGetComponent(out CombatHealth2D h) || h.IsDead) return false;
            if (target.ReceivesInput && hit) return false;
            var col = target.GetComponent<Collider2D>();
            float feet = col != null ? col.bounds.min.y : target.transform.position.y;
            float x = target.transform.position.x;
            if (Mathf.Abs(x - at.x) > .5f || feet > at.y + Crest) return false;   // above the crest: jumped it
            if (target.IsDashing) return false;                                    // dashed through it
            h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(dir * 3f, 5f), owner);
            return true;
        }
    }

    /// <summary>
    /// Camera support for the boss fight: framing zoom on the Cinemachine lens and short shakes
    /// applied to the camera target offset. Both settle back automatically.
    /// </summary>
    public static class BossCamera2D
    {
        private static float shakeUntil, shakeAmplitude;
        internal static float ZoomTarget = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { shakeUntil = 0f; shakeAmplitude = 0f; ZoomTarget = -1f; ZoomSpeed = 1.6f; }

        public static void Shake(float amplitude, float seconds)
        {
            if (AccessibilityReducesFlashes()) amplitude *= .35f;
            shakeAmplitude = Mathf.Max(amplitude, Time.time < shakeUntil ? shakeAmplitude : 0f);
            shakeUntil = Mathf.Max(shakeUntil, Time.time + seconds);
            BossCameraDriver2D.Ensure();
        }

        public static void Frame(float orthographicSize, float unitsPerSecond = 1.6f) { ZoomTarget = orthographicSize; ZoomSpeed = unitsPerSecond; BossCameraDriver2D.Ensure(); }
        /// <summary>Immediate zoom (cinematic cuts).</summary>
        public static void SetZoomInstant(float orthographicSize) { ZoomTarget = orthographicSize; ZoomSpeed = 999f; BossCameraDriver2D.Ensure(); }
        internal static float ZoomSpeed = 1.6f;
        public static void Release() => ZoomTarget = -1f;

        internal static Vector2 CurrentShake()
        {
            if (Time.time >= shakeUntil) return Vector2.zero;
            float k = Mathf.Clamp01((shakeUntil - Time.time) / .25f);
            return new Vector2(Mathf.PerlinNoise(Time.time * 30f, 1f) - .5f, Mathf.PerlinNoise(1f, Time.time * 30f) - .5f) * 2f * shakeAmplitude * k;
        }

        private static bool AccessibilityReducesFlashes() => PlayerPrefs.GetInt("a11y.reduceFlashes", 0) != 0;
    }

    public sealed class BossCameraDriver2D : MonoBehaviour
    {
        private static BossCameraDriver2D instance;
        private Unity.Cinemachine.CinemachineCamera vcam;
        private float baseSize = -1f;
        private CharacterCameraTarget2D cameraTarget;

        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("[INNER ABYSS] Boss camera").AddComponent<BossCameraDriver2D>();
        }

        private void Awake()
        {
            vcam = FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
            if (vcam != null) baseSize = vcam.Lens.OrthographicSize;
            cameraTarget = FindAnyObjectByType<CharacterCameraTarget2D>();
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        private void LateUpdate()
        {
            if (cameraTarget != null) cameraTarget.ExtraOffset = BossCamera2D.CurrentShake();
            if (vcam == null || baseSize <= 0f) return;
            var lens = vcam.Lens;
            float target = BossCamera2D.ZoomTarget > 0f ? BossCamera2D.ZoomTarget : baseSize;
            lens.OrthographicSize = Mathf.MoveTowards(lens.OrthographicSize, target, Time.deltaTime * BossCamera2D.ZoomSpeed);
            vcam.Lens = lens;
        }
    }
}
