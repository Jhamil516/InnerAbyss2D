using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class BiologicalSamplePickup2D : MonoBehaviour
    {
        [SerializeField] private Act1ObjectiveController2D objectives;
        [SerializeField] private Act1Hud2D hud;
        private bool collected;

        private void Awake()
        {
            if (objectives == null) objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            if (hud == null) hud = FindAnyObjectByType<Act1Hud2D>();
            ReplacePlaceholderArt();
        }

        /// <summary>The scene authored this pickup with a temporary white block: draw a living sample crystal instead.</summary>
        private void ReplacePlaceholderArt()
        {
            foreach (var flat in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (flat.sprite == null || !flat.sprite.name.StartsWith("TEMP_")) continue;
                float height = Mathf.Clamp(flat.bounds.size.y, .5f, 1.1f);
                int order = flat.sortingOrder;
                flat.enabled = false;
                var crystal = WorldArt2D.CreateSprite("shard", transform, Vector3.up * .05f, height, new Color(1f, .62f, .74f, 1f), order + 1);
                crystal.gameObject.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Breathe, 1.1f, crystal);
                WorldPickup2D.AddGlow(gameObject, new Color(1f, .45f, .6f), 1.6f, .8f);
                break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);

        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        private void TryCollect(Collider2D other)
        {
            if (collected) return;
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null || !motor.ReceivesInput || objectives == null) return;
            collected = true;
            objectives.RegisterSample();
            if (hud != null) hud.ShowMessage("Muestra biológica registrada. El rastro continúa hacia el centinela.", 3.5f);
            Destroy(gameObject);
        }
    }
}
