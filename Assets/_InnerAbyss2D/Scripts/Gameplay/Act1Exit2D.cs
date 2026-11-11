using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Act1Exit2D : MonoBehaviour
    {
        [SerializeField] private Act1GameFlow2D gameFlow;
        [SerializeField] private Act1Hud2D hud;
        private void Awake()
        {
            if (gameFlow == null) gameFlow = FindAnyObjectByType<Act1GameFlow2D>();
            if (hud == null) hud = FindAnyObjectByType<Act1Hud2D>();
        }

        private void OnTriggerEnter2D(Collider2D other) => TryExit(other);

        private void OnTriggerStay2D(Collider2D other) => TryExit(other);

        private void TryExit(Collider2D other)
        {
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null || !motor.ReceivesInput || gameFlow == null) return;
            if (gameFlow.CanExit) gameFlow.CompleteLevel();
            else if (hud != null) hud.ShowMessage("El acceso permanece sellado. Recupera la muestra y derrota al centinela.", 3f);
        }
    }
}
