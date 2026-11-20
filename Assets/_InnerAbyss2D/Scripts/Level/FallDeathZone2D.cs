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
            if (health == null) return;
            if (health.Team == CombatTeam2D.Hostile)
            {
                // a ground enemy that falls into the abyss dies (it used to fall forever, and an unfinished
                // wave could wait for it); flying parasites only hover over the void
                bool flyer = health.TryGetComponent(out WaveEnemy2D wave) && wave.IsAerial;
                if (!flyer && !health.IsDead && health.GetComponent<BossEncounter2D>() == null)
                {
                    health.ClearInvulnerability();
                    health.ApplyDamage(health.CurrentHealth, CombatTeam2D.Protagonists);
                }
                return;
            }
            if (health.Team != CombatTeam2D.Protagonists) return;
            if (gameFlow != null) gameFlow.HandleProtagonistFell(health);
        }
    }
}
