using System;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Level data for an air current (geometry "currents").</summary>
    [Serializable]
    public sealed class GeoCurrent2D
    {
        public string id;
        public float x0, x1, y0, y1;   // the column (world units)
        public float lift = 6.5f;      // upward speed reached inside the column
        public float descend = -1.6f;  // gentle sink while holding down (the current also lets you go down)
    }

    /// <summary>
    /// Corriente de aire del Bosque Respirante (Acto II): a breathing column of air that carries Cero,
    /// Kael and the companion upward. It supports the jump, never replaces it: inside the column the
    /// vertical speed eases toward a lift, holding down sinks gently, and leaving sideways restores
    /// normal physics. Visible as rising motes and a soft glow that swell with a slow breath.
    /// </summary>
    public sealed class AirCurrent2D : MonoBehaviour
    {
        private GeoCurrent2D def;
        private readonly List<Transform> motes = new List<Transform>();
        private readonly List<float> moteSeeds = new List<float>();
        private SpriteRenderer glow;
        private const float Acceleration = 26f;

        public Rect Area => Rect.MinMaxRect(def.x0, def.y0, def.x1, def.y1);
        /// <summary>0..1 slow breathing of the current (lift and visuals follow it).</summary>
        public float Breath => .82f + .18f * Mathf.Sin(Time.time * 1.1f);

        public static AirCurrent2D Create(GeoCurrent2D def, Transform root)
        {
            var go = new GameObject($"Air current [{def.id}]");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((def.x0 + def.x1) * .5f, (def.y0 + def.y1) * .5f, 0f);
            var current = go.AddComponent<AirCurrent2D>();
            current.def = def;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(Mathf.Abs(def.x1 - def.x0), Mathf.Abs(def.y1 - def.y0));
            float w = Mathf.Abs(def.x1 - def.x0), h = Mathf.Abs(def.y1 - def.y0);
            current.glow = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, h, new Color(.45f, 1f, .95f, .16f), -6);
            var gs = current.glow.transform.localScale;
            current.glow.transform.localScale = new Vector3(gs.x * (w / Mathf.Max(.01f, h)) * 1.6f, gs.y, 1f);
            int count = Mathf.Clamp(Mathf.RoundToInt(w * h * .9f), 10, 46);
            var rnd = new System.Random(Mathf.Abs(Mathf.RoundToInt(def.x0 * 13f + def.y0 * 7f)));
            for (int i = 0; i < count; i++)
            {
                var m = WorldArt2D.CreateSprite("fx_mote", go.transform, Vector3.zero, .16f + (float)rnd.NextDouble() * .14f, new Color(.75f, 1f, .97f, .7f), 4);
                current.motes.Add(m.transform);
                current.moteSeeds.Add((float)rnd.NextDouble());
            }
            return current;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null) return;
            bool sink = motor.MoveInput.y < -.5f;
            motor.ApplyAirCurrent(sink ? def.descend : def.lift * Breath, Acceleration, Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (def == null) return;
            float w = Mathf.Abs(def.x1 - def.x0), h = Mathf.Abs(def.y1 - def.y0);
            float speed = def.lift * .35f * Breath;
            for (int i = 0; i < motes.Count; i++)
            {
                float s = moteSeeds[i];
                float t = Mathf.Repeat(s * 37f + Time.time * speed / h, 1f);      // 0 bottom .. 1 top
                float x = (s - .5f) * w * .9f + Mathf.Sin(Time.time * (1.3f + s) + s * 20f) * .18f;
                motes[i].localPosition = new Vector3(x, (t - .5f) * h, 0f);
                var r = motes[i].GetComponent<SpriteRenderer>();
                var c = r.color; c.a = .75f * Mathf.Sin(t * Mathf.PI); r.color = c;
            }
            if (glow != null) { var c = glow.color; c.a = .1f + .08f * Breath; glow.color = c; }
        }
    }
}
