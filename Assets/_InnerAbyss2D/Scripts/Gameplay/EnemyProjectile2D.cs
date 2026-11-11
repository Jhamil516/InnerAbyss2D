using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        private float lifetime = 5f;

        public void Launch(Rigidbody2D body, Vector2 target, int damageAmount, float speed)
        {
            damage = Mathf.Max(1, damageAmount);
            body.gravityScale = .12f;
            Vector2 direction = (target - body.position).normalized;
            body.linearVelocity = direction * speed;
            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<CombatHealth2D>();
            if (health == null) return;
            if (health.Team == CombatTeam2D.Protagonists)
            {
                // Push the hit protagonist away from the projectile (previous vector pointed toward it).
                float side = Mathf.Sign(health.transform.position.x - transform.position.x);
                if (side == 0f) side = 1f;
                health.ApplyDamage(damage, CombatTeam2D.Hostile, new Vector2(side * 1.2f, .55f), this);
            }
            if (health.Team == CombatTeam2D.Protagonists || health.Team == CombatTeam2D.Hostile)
                Destroy(gameObject);
        }
    }
}
