using System;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · route of Kael (guion IV-K01, K02, K05): a containment membrane that exhales a pressure wave on a readable
    /// rhythm (it swells and glows, a rising cue, then the wave). Kael's barrier or parry against the wave makes the membrane
    /// recoil: a block opens a short window, a parry a longer one. An unguarded wave costs one point of health and pushes
    /// back. The membrane never closes on someone standing in it (no crushing, no softlock).
    /// </summary>
    public sealed class PressureGate2D : MonoBehaviour
    {
        public const float BlockWindow = 1.5f, ParryWindow = 2.8f, Telegraph = .8f;

        private string id, hint;
        private float baseY, height, period, range, timer, openLeft;
        private int direction = -1;                 // the way the wave travels
        private BoxCollider2D wall;
        private SpriteRenderer visual;
        private Light2D glow;
        private Vector3 visualScale;
        private bool hinted, telegraphing;

        public string Id => id;
        public bool IsOpen => wall != null && !wall.enabled;
        public float Period => period;
        public int Direction => direction;
        public string LastOpenedBy { get; private set; }
        public int WavesEmitted { get; private set; }
        public event Action<string> Opened;

        public static PressureGate2D Create(string id, Vector2 ground, float height, float period, float range, string facing, string hint)
        {
            var go = new GameObject($"Pressure membrane [{id}]");
            go.transform.position = ground;
            go.layer = LevelGeometry2D.GroundLayer;
            var g = go.AddComponent<PressureGate2D>();
            g.id = id;
            g.hint = hint;
            g.baseY = ground.y;
            g.height = height > .5f ? height : 4f;
            g.period = period > .8f ? period : 2.2f;
            g.range = range > 1f ? range : 9f;
            g.direction = facing == "east" ? 1 : -1;
            g.timer = g.period * .5f;
            g.wall = go.AddComponent<BoxCollider2D>();
            g.wall.size = new Vector2(.9f, g.height);
            g.wall.offset = new Vector2(0f, g.height * .5f);
            g.visual = WorldArt2D.CreateSprite("membrane_gate", go.transform, new Vector3(0f, g.height * .5f, 0f), g.height, new Color(.7f, 1f, 1f, .95f), 4);
            g.visualScale = g.visual.transform.localScale;
            var glowGo = new GameObject("Glow");                       // AddGlow puts the light on the object it is given:
            glowGo.transform.SetParent(go.transform, false);           // a child, so placing it never moves the membrane
            glowGo.transform.localPosition = new Vector3(0f, g.height * .5f, 0f);
            g.glow = WorldPickup2D.AddGlow(glowGo, new Color(.39f, .87f, .84f), 2.6f, .5f);
            return g;
        }

        private void Update()
        {
            var d = GameplayDirector2D.Instance;
            var active = d != null ? d.Active : null;
            if (active == null) return;
            Vector2 p = active.transform.position;
            bool near = Mathf.Abs(p.x - transform.position.x) < 14f && p.y > baseY - 6f && p.y < baseY + height + 4f;

            if (!hinted && !string.IsNullOrEmpty(hint) && Mathf.Abs(p.x - transform.position.x) < 6f && Mathf.Abs(p.y - baseY) < 3f && !d.IsLocked)
            {
                hinted = true;
                d.ShowMessage(hint, 5f);
            }

            if (openLeft > 0f)
            {
                openLeft -= Time.deltaTime;
                if (openLeft <= 0f && !Overlaps(active)) Close();
                else if (openLeft <= 0f) openLeft = .1f;   // wait for him to step out
                return;
            }
            if (!near || d.IsLocked) { telegraphing = false; Relax(); return; }

            timer -= Time.deltaTime;
            if (timer <= Telegraph)
            {
                if (!telegraphing) { telegraphing = true; BossAudio2D.Play(BossCue2D.Swell); }
                float k = 1f - Mathf.Clamp01(timer / Telegraph);
                visual.transform.localScale = new Vector3(visualScale.x * (1f + .35f * k), visualScale.y, 1f);
                visual.color = Color.Lerp(new Color(.7f, 1f, 1f, .95f), new Color(1f, .55f, .85f, 1f), k);
                if (glow != null) glow.intensity = .5f + 1.6f * k;
            }
            if (timer <= 0f)
            {
                Emit();
                timer = period;
                telegraphing = false;
                Relax();
            }
        }

        private void Relax()
        {
            if (visual == null || IsOpen) return;
            visual.transform.localScale = visualScale;
            visual.color = new Color(.7f, 1f, 1f, .95f);
            if (glow != null) glow.intensity = .5f;
        }

        private void Emit()
        {
            WavesEmitted++;
            BossAudio2D.Play(BossCue2D.Burst);
            PressureWave2D.Create(this, new Vector2(transform.position.x + direction * .6f, baseY), height, direction, range);
        }

        private bool Overlaps(CharacterMotor2D m)
        {
            float x = m.transform.position.x;
            return Mathf.Abs(x - transform.position.x) < .9f && m.transform.position.y > baseY - .5f && m.transform.position.y < baseY + height;
        }

        /// <summary>The wave was blocked ("block") or parried ("parry"): the membrane recoils open.</summary>
        public void Recoil(string how)
        {
            LastOpenedBy = how;
            openLeft = how == "parry" ? ParryWindow : BlockWindow;
            wall.enabled = false;
            visual.transform.localScale = new Vector3(visualScale.x * .45f, visualScale.y * .2f, 1f);
            visual.transform.localPosition = new Vector3(0f, height - .3f, 0f);
            visual.color = new Color(.6f, 1f, 1f, .45f);
            if (glow != null) glow.intensity = how == "parry" ? 1.6f : 1f;
            WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up * height * .5f, new Color(.7f, 1f, 1f, 1f), 2.6f, .35f);
            BossAudio2D.Play(how == "parry" ? BossCue2D.Parry : BossCue2D.GuardRing);
            timer = period;
            Opened?.Invoke(how);
        }

        private void Close()
        {
            wall.enabled = true;
            visual.transform.localPosition = new Vector3(0f, height * .5f, 0f);
            Relax();
            BossAudio2D.Play(BossCue2D.Step);
        }
    }

    /// <summary>A travelling wave of pressure (visible, slower than a projectile: 7 u/s), defendable by Kael's guard.</summary>
    public sealed class PressureWave2D : MonoBehaviour, IStaggerable2D
    {
        public const float Speed = 7f;
        private PressureGate2D owner;
        private float baseY, height, travelled, range;
        private int direction;
        private bool spent;
        private SpriteRenderer arc;

        public static PressureWave2D Create(PressureGate2D owner, Vector2 start, float height, int direction, float range)
        {
            var go = new GameObject("Pressure wave");
            go.transform.position = start;
            var w = go.AddComponent<PressureWave2D>();
            w.owner = owner; w.baseY = start.y; w.height = height; w.direction = direction; w.range = range;
            w.arc = WorldArt2D.CreateSprite("shield_arc", go.transform, new Vector3(0f, height * .5f, 0f), height * .95f, new Color(.55f, 1f, 1f, .85f), 30);
            var s = w.arc.transform.localScale;
            w.arc.transform.localScale = new Vector3(Mathf.Abs(s.x) * direction, s.y, 1f);
            w.arc.sortingLayerName = "Characters";
            var core = WorldArt2D.CreateSprite("shield_arc", go.transform, new Vector3(-direction * .15f, height * .5f, 0f), height * .7f, new Color(.95f, .45f, .8f, .7f), 31);
            core.transform.localScale = new Vector3(Mathf.Abs(core.transform.localScale.x) * direction, core.transform.localScale.y, 1f);
            core.sortingLayerName = "Characters";
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, height * .5f, 0f);
            WorldPickup2D.AddGlow(glowGo, new Color(.39f, .87f, .84f), 2.2f, .9f);
            return w;
        }

        public void Stagger(float seconds) => spent = true;   // a parry breaks it (handled below)

        private void Update()
        {
            float step = Speed * Time.deltaTime;
            transform.position += new Vector3(direction * step, 0f, 0f);
            travelled += step;
            if (arc != null) arc.color = new Color(.55f, 1f, 1f, .85f * Mathf.Clamp01((range - travelled) / 2f));
            if (travelled >= range) { Destroy(gameObject); return; }
            if (spent) return;
            var d = GameplayDirector2D.Instance;
            var active = d != null ? d.Active : null;
            if (active == null || d.IsDeathSequence) return;
            Vector2 p = active.transform.position;
            float ahead = (transform.position.x - p.x) * -direction;   // > 0 while the wave has not reached him yet
            if (ahead > .55f || ahead < -.4f || p.y < baseY - 1.2f || p.y > baseY + height) return;
            spent = true;
            Strike(active);
        }

        private void Strike(CharacterMotor2D target)
        {
            var health = target.GetComponent<CombatHealth2D>();
            var defense = target.GetComponent<ProtagonistDefense2D>();
            string how = null;
            Action<string, Vector2> listen = (kind, _) => how = kind;
            if (defense != null) defense.DefenseEvent += listen;
            health?.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(direction * 5f, 3f), this);
            if (defense != null) defense.DefenseEvent -= listen;
            if (how == "parry" || how == "block")
            {
                if (owner != null) owner.Recoil(how);
                WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up * height * .5f, Color.white, 2f, .25f);
                Destroy(gameObject);
                return;
            }
            // unguarded: the hit lands (health applies the knockback); the wave dissolves on him
            Destroy(gameObject, .15f);
        }
    }
}
