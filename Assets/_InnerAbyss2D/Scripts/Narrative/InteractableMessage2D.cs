using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class InteractableMessage2D : MonoBehaviour
    {
        [SerializeField, TextArea] private string message = "El tejido conserva un pulso tenue.";
        [SerializeField] private bool oneShot = true;
        private bool used;

        public bool CanInteract => !oneShot || !used;

        public void Interact(Act1Hud2D hud)
        {
            if (!CanInteract) return;
            used = true;
            if (hud != null) hud.ShowMessage(message, 4f);
        }
    }
}
