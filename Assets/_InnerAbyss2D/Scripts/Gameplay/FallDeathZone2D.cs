using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class FallDeathZone2D : MonoBehaviour
    {
        [SerializeField] private Act1GameFlow2D gameFlow;

        private void Awake()
        {
            var trigger = GetComponent<Collider2D>();
            trigger.isTrigger = true;
            if (gameFlow == null) gameFlow = FindAnyObjectByType<Act1GameFlow2D>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<CombatHealth2D>();
            if (health == null || health.Team != CombatTeam2D.Protagonists) return;
            if (gameFlow != null) gameFlow.HandleProtagonistFell(health);
        }
    }
}
