using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Automatic retry checkpoint (temporary snapshot, not a disk save). Activated when the active
    /// protagonist walks through it; death respawns both protagonists here without reloading.
    /// </summary>
    public sealed class Checkpoint2D : MonoBehaviour
    {
        public string Id { get; private set; }
        private SpriteRenderer visual;
        private Light2D glow;
        private bool lit;

        public static Checkpoint2D Create(string id, Vector2 position)
        {
            var go = new GameObject($"Checkpoint [{id}]");
            go.transform.position = position;
            var checkpoint = go.AddComponent<Checkpoint2D>();
            checkpoint.Id = id;
            checkpoint.visual = WorldArt2D.CreateSprite("checkpoint", go.transform, new Vector3(0f, .55f, 0f), .9f, new Color(1f, 1f, 1f, .55f), 4);
            checkpoint.glow = WorldPickup2D.AddGlow(go, new Color(1f, .45f, .4f), 1.3f, .35f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 3f);
            trigger.offset = new Vector2(0f, 1f);
            return checkpoint;
        }

        private void Update()
        {
            var director = GameplayDirector2D.Instance;
            bool current = director != null && Core.GameSession.RetryCheckpoint.valid && Core.GameSession.RetryCheckpoint.id == Id;
            if (current == lit) return;
            lit = current;
            if (visual != null) visual.color = lit ? Color.white : new Color(1f, 1f, 1f, .55f);
            if (glow != null) glow.intensity = lit ? 1.1f : .35f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var director = GameplayDirector2D.Instance;
            if (director == null || director.IsDeathSequence || !director.IsActiveProtagonist(other)) return;
            director.SetRetryCheckpoint(Id, (Vector2)transform.position + Vector2.up * .1f, true);
        }
    }
}
