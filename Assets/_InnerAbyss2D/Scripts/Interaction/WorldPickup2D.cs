using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Base for floating world objects collected by the ACTIVE protagonist. Persistent ones store
    /// their unique ID in the save so they never reappear. Visuals are provisional generated sprites.
    /// </summary>
    public abstract class WorldPickup2D : MonoBehaviour
    {
        public string PersistentId { get; private set; }
        protected SpriteRenderer Visual { get; private set; }
        protected Light2D Glow { get; private set; }
        private float baseY;
        private float phase;
        private bool consumed;

        public static Light2D AddGlow(GameObject target, Color color, float radius, float intensity)
        {
            var light = target.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * .2f;
            light.falloffIntensity = .6f;
            return light;
        }

        protected void SetupVisual(string persistentId, string spriteName, float worldHeight, Color glowColor, float glowRadius = 1.6f)
        {
            PersistentId = persistentId;
            Visual = WorldArt2D.CreateSprite(spriteName, transform, Vector3.zero, worldHeight, Color.white, 8);
            Glow = AddGlow(gameObject, glowColor, glowRadius, .9f);
            var trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = Mathf.Max(.35f, worldHeight * .45f);
            baseY = transform.position.y;
            phase = Random.Range(0f, 6.28f);
        }

        protected virtual void Update()
        {
            if (Visual == null) return;
            var p = transform.position;
            transform.position = new Vector3(p.x, baseY + Mathf.Sin(Time.time * 2.2f + phase) * .08f, p.z);
            if (Glow != null) Glow.intensity = .75f + .25f * Mathf.Sin(Time.time * 3f + phase);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryConsume(other);
        private void OnTriggerStay2D(Collider2D other) => TryConsume(other);

        private void TryConsume(Collider2D other)
        {
            if (consumed) return;
            var director = GameplayDirector2D.Instance;
            if (director == null || director.IsDeathSequence || !director.IsActiveProtagonist(other)) return;
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (!CanCollect(motor)) return;
            consumed = true;
            if (!string.IsNullOrEmpty(PersistentId)) GameSession.MarkCollected(PersistentId);
            OnCollected(motor, director);
            WorldArt2D.Flash("ring_cyan", transform.position, new Color(1f, 1f, 1f, .9f), 1.4f, .3f);
            Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Pickup);
            Destroy(gameObject);
        }

        protected virtual bool CanCollect(CharacterMotor2D motor) => true;
        protected abstract void OnCollected(CharacterMotor2D motor, GameplayDirector2D director);
    }
}
