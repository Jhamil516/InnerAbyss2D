using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Act1ZoneIntro2D : MonoBehaviour
    {
        [TextArea, SerializeField] private string message;
        [SerializeField, Min(.1f)] private float displaySeconds = 4f;
        private bool shown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown) return;
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null || !motor.ReceivesInput) return;
            var hud = FindAnyObjectByType<Act1Hud2D>();
            if (hud != null) hud.ShowMessage(message, displaySeconds);
            shown = true;
        }
    }
}
