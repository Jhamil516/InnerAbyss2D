using System;
using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · the escape of Kael (ruta «El ciclo continúa»): a pod of diseased tissue that spits organic projectiles at the
    /// active character while its section of the collapse runs. Each shot is announced (the pod swells and glows, a hiss,
    /// a line marks the aim for <see cref="Tell"/> s). Kael's guard blocks it; a parry sends it back (and, as every parry,
    /// gives energy). Unguarded, it hurts 1. Never fires during dialogue or scenes.
    /// </summary>
    public sealed class SpitPod2D : MonoBehaviour
    {
        public const float Tell = .85f, ShotSpeed = 8.5f;
        public const string Hint = "Proyectiles orgánicos: mantén la guardia (K) de cara para bloquearlos; un parry justo los devuelve y te da energía.";
        private static bool hinted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hinted = false;
        private string section;
        private float period, timer, range;
        private SpriteRenderer body;
        private Vector3 bodyScale;
        private bool aiming;

        public string Section => section;
        public int Shots { get; private set; }
        public int Blocked { get; private set; }
        public int Parried { get; private set; }
        public int Hits { get; private set; }
        public float TimeToNextShot => timer;

        public static SpitPod2D Create(string section, Vector2 at, float period, float range)
        {
            var go = new GameObject($"Spitting pod [{section}]");
            go.transform.position = at;
            var p = go.AddComponent<SpitPod2D>();
            p.section = section;
            p.period = period > .6f ? period : 2.8f;
            p.range = range > 2f ? range : 16f;
            p.timer = p.period * UnityEngine.Random.Range(.4f, 1f);
            p.body = NpcArt2D.Part("Village/act4/pod_cluster", go.transform, new Vector2(.5f, .5f), Vector2.zero, 100f, 1f, -2);
            if (p.body != null)
            {
                p.body.transform.localScale = Vector3.one * 1.5f / Mathf.Max(.1f, p.body.sprite.bounds.size.x);
                p.body.color = new Color(.95f, .55f, .62f);
                p.body.sortingLayerName = "Characters";
                p.bodyScale = p.body.transform.localScale;
            }
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            WorldPickup2D.AddGlow(glowGo, new Color(1f, .45f, .5f), 1.6f, .45f);
            return p;
        }

        private void Update()
        {
            var chase = CollapseChase2D.Find(section);
            bool live = chase != null && chase.Current == CollapseChase2D.Phase.Running;
            var d = GameplayDirector2D.Instance;
            if (body != null && !aiming) body.transform.localScale = bodyScale * (1f + .04f * Mathf.Sin(Time.time * 3.1f));
            if (!live || d == null || d.IsLocked || aiming) return;
            var a = d.Active;
            if (a == null || ((Vector2)a.transform.position - (Vector2)transform.position).sqrMagnitude > range * range) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = period;
            StartCoroutine(Shoot(a));
        }

        private IEnumerator Shoot(CharacterMotor2D target)
        {
            aiming = true;
            if (!hinted) { hinted = true; GameplayDirector2D.Instance?.ShowMessage(Hint, 4.5f); }
            BossAudio2D.Play(BossCue2D.Hiss);
            Vector2 aim = (Vector2)target.transform.position + Vector2.up * 1f;
            for (float t = 0f; t < Tell; t += Time.deltaTime)
            {
                float u = t / Tell;
                if (body != null)
                {
                    body.transform.localScale = bodyScale * (1f + .35f * u);
                    body.color = Color.Lerp(new Color(.95f, .55f, .62f), new Color(1f, .9f, .6f), u);
                }
                if (target != null) aim = Vector2.Lerp(aim, (Vector2)target.transform.position + Vector2.up * 1f, Time.deltaTime * 4f);
                yield return null;
            }
            if (body != null) { body.transform.localScale = bodyScale; body.color = new Color(.95f, .55f, .62f); }
            Shots++;
            Vector2 dir = (aim - (Vector2)transform.position).normalized;
            SpitShot2D.Create(this, (Vector2)transform.position + dir * .5f, dir * ShotSpeed);   // out of the pod's wall
            BossAudio2D.Play(BossCue2D.Orb);
            aiming = false;
        }

        internal void Report(string how)
        {
            if (how == "parry") Parried++;
            else if (how == "block") Blocked++;
            else Hits++;
        }
    }

    /// <summary>The organic projectile of a <see cref="SpitPod2D"/>.</summary>
    public sealed class SpitShot2D : MonoBehaviour
    {
        private SpitPod2D owner;
        private Vector2 velocity;
        private float life = 4f;
        private bool spent, reflected;

        public static SpitShot2D Create(SpitPod2D owner, Vector2 at, Vector2 velocity)
        {
            var go = new GameObject("Spit");
            go.transform.position = at;
            var s = go.AddComponent<SpitShot2D>();
            s.owner = owner;
            s.velocity = velocity;
            var r = WorldArt2D.CreateSprite("orb_energy", go.transform, Vector3.zero, .55f, new Color(1f, .5f, .55f), 40);
            r.sortingLayerName = "Characters";
            var core = WorldArt2D.CreateSprite("orb_energy", go.transform, Vector3.zero, .3f, new Color(1f, .9f, .75f), 41);
            core.sortingLayerName = "Characters";
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            WorldPickup2D.AddGlow(glowGo, new Color(1f, .45f, .5f), 1.2f, .6f);
            return s;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            if (life <= 0f) { Destroy(gameObject); return; }
            if (Physics2D.OverlapCircle(transform.position, .12f, 1 << LevelGeometry2D.GroundLayer) != null) { Splash(); return; }
            if (spent || reflected) return;
            var d = GameplayDirector2D.Instance;
            var a = d != null ? d.Active : null;
            if (a == null || d.IsDeathSequence) return;
            Vector2 p = (Vector2)a.transform.position + Vector2.up * .95f;
            if (((Vector2)transform.position - p).sqrMagnitude > .7f * .7f) return;
            spent = true;
            var defense = a.GetComponent<ProtagonistDefense2D>();
            string how = null;
            Action<string, Vector2> listen = (kind, _) => how = kind;
            if (defense != null) defense.DefenseEvent += listen;
            a.GetComponent<CombatHealth2D>()?.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(velocity.x) * 3.5f, 2f), this);
            if (defense != null) defense.DefenseEvent -= listen;
            owner?.Report(how);
            if (how == "parry")
            {
                reflected = true;                       // sent back the way it came
                velocity = -velocity * 1.2f;
                spent = false;
                WorldArt2D.Flash("ring_cyan", transform.position, Color.white, 1.6f, .25f);
                return;
            }
            Splash();
        }

        private void Splash()
        {
            BossVfx2D.Sparks(transform.position, new Color(1f, .55f, .6f), 6);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// A wave of the collapse sweeping a corridor (the pressure wave of the containment membranes, without a membrane):
    /// announced by a glow at its origin, a growl and a mark along the floor; only Kael's guard (barrier) stops it, a parry
    /// breaks it. A «great» wave is taller and brighter, with a camera shake and a one-time hint. Active while its section runs.
    /// </summary>
    public sealed class CollapseWave2D : MonoBehaviour
    {
        public const float Tell = 1.1f;
        private string section, hint;
        private float period, timer, height, range;
        private int direction;
        private bool great, hinted, telling;
        private UnityEngine.Rendering.Universal.Light2D glow;

        public int Waves { get; private set; }
        public string Section => section;

        public static CollapseWave2D Create(string section, Vector2 origin, float height, float range, string facing, float period, bool great, string hint)
        {
            var go = new GameObject($"Collapse wave [{section}]");
            go.transform.position = origin;
            var w = go.AddComponent<CollapseWave2D>();
            w.section = section;
            w.height = height > .5f ? height : 4f;
            w.range = range > 2f ? range : 14f;
            w.direction = facing == "west" ? -1 : 1;
            w.period = period > 1f ? period : 4f;
            w.great = great;
            w.hint = hint;
            w.timer = great ? 1.6f : w.period * .6f;
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, w.height * .5f, 0f);
            w.glow = WorldPickup2D.AddGlow(glowGo, new Color(.39f, .87f, .84f), great ? 4f : 2.4f, .2f);
            return w;
        }

        private void Update()
        {
            var chase = CollapseChase2D.Find(section);
            bool live = chase != null && chase.Current == CollapseChase2D.Phase.Running;
            var d = GameplayDirector2D.Instance;
            if (glow != null && !telling) glow.intensity = Mathf.MoveTowards(glow.intensity, live ? .35f : .1f, Time.deltaTime);
            if (!live || d == null || d.IsLocked || telling) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = period;
            StartCoroutine(Emit());
        }

        private IEnumerator Emit()
        {
            telling = true;
            var d = GameplayDirector2D.Instance;
            if (!hinted && !string.IsNullOrEmpty(hint) && d != null) { hinted = true; d.ShowMessage(hint, 4f); }
            BossAudio2D.Play(great ? BossCue2D.Roar : BossCue2D.Growl);
            TelegraphMarker2D.Zone((Vector2)transform.position + new Vector2(direction * Mathf.Min(range, 8f) * .5f, 0f), Mathf.Min(range, 8f), Tell,
                                   new Color(.55f, 1f, 1f));
            if (great) BossCamera2D.Shake(.22f, Tell);
            for (float t = 0f; t < Tell; t += Time.deltaTime)
            {
                if (glow != null) glow.intensity = Mathf.Lerp(.4f, great ? 2.8f : 1.8f, t / Tell);
                yield return null;
            }
            Waves++;
            var wave = PressureWave2D.Create(null, transform.position, great ? height * 1.15f : height, direction, range);
            if (great) wave.transform.localScale = new Vector3(1f, 1f, 1f);
            BossVfx2D.Ring((Vector2)transform.position + Vector2.up * height * .5f, new Color(.55f, 1f, 1f), great ? 6f : 3.4f, .5f, false);
            telling = false;
        }
    }
}
