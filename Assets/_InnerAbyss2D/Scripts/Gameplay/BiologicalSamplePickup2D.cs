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
