using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    public enum ResourceNodeKind2D { Health, Energy }

    /// <summary>
    /// Environmental nodule that restores 1 health sphere (to the active protagonist) or 1 energy
    /// sphere when touched, then regrows. Health is never restored by a spell (specification).
    /// </summary>
    public sealed class ResourceNode2D : MonoBehaviour
    {
        [SerializeField] private ResourceNodeKind2D kind;
        [SerializeField, Min(1f)] private float regrowSeconds = 40f;
        private SpriteRenderer visual;
        private Light2D glow;
        private float dormantRemaining;

        public static ResourceNode2D Create(ResourceNodeKind2D kind, Vector2 position)
        {
            var go = new GameObject($"Node - {kind}");
            go.transform.position = position;
            var node = go.AddComponent<ResourceNode2D>();
            node.kind = kind;
            node.visual = WorldArt2D.CreateSprite(kind == ResourceNodeKind2D.Health ? "node_health" : "node_energy",
                go.transform, new Vector3(0f, .35f, 0f), 1f, Color.white, 5);
            node.glow = WorldPickup2D.AddGlow(go, kind == ResourceNodeKind2D.Health ? new Color(1f, .35f, .3f) : new Color(.4f, .95f, 1f), 1.6f, .9f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(.8f, 1.2f);
            trigger.offset = new Vector2(0f, .4f);
            return node;
        }

        private void Update()
        {
            if (dormantRemaining <= 0f) return;
            dormantRemaining -= Time.deltaTime;
            if (dormantRemaining <= 0f) SetDormant(false);
        }

        private void SetDormant(bool dormant)
        {
            if (visual != null) visual.color = dormant ? new Color(.35f, .3f, .3f, .7f) : Color.white;
            if (glow != null) glow.enabled = !dormant;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (dormantRemaining > 0f) return;
            var director = GameplayDirector2D.Instance;
            if (director == null || director.IsDeathSequence || !director.IsActiveProtagonist(other)) return;
            var motor = director.Active;
            bool used;
            if (kind == ResourceNodeKind2D.Health)
            {
                var health = director.HealthOf(motor);
                used = health != null && health.Heal(1 + director.HealthNodeBonusFor(motor)) > 0;
            }
            else
            {
                used = GameSession.Energy < GameSession.MaxEnergy;
                if (used) GameSession.AddEnergy(1);
            }
            if (!used) return;
            dormantRemaining = regrowSeconds;
            SetDormant(true);
            WorldArt2D.Flash(kind == ResourceNodeKind2D.Health ? "ring_green" : "ring_cyan", transform.position + Vector3.up * .5f, Color.white, 1.6f, .35f);
            Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Pickup);
        }
    }
}
