using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        /// <summary>Gravity of a spore: a slight arc the launch compensates for.</summary>
        public const float Gravity = .12f;
        /// <summary>How long a spore lives (s): at its launch speed it outreaches the farthest distance it is fired from.</summary>
        public const float Lifetime = 2.6f;
        /// <summary>Where it was launched, when, and how it ended (tests and the AI metrics).</summary>
        public Vector2 LaunchedFrom { get; private set; }
        public float LaunchedAt { get; private set; }
        public float Speed { get; private set; }
        public static int StoppedByTerrain { get; private set; }
        /// <summary>Spores in flight (the companion reads them to guard or dodge; no scene search per frame).</summary>
        public static readonly System.Collections.Generic.List<EnemyProjectile2D> Live = new System.Collections.Generic.List<EnemyProjectile2D>();

        private void OnEnable() => Live.Add(this);
        private void OnDisable() => Live.Remove(this);

        /// <summary>
        /// Launches toward <paramref name="target"/> (fixed at the launch: never steered afterwards). The slight gravity is
        /// compensated by aiming a little higher, so a target that stays put is reached; one that moves, jumps or ducks
        /// behind cover is missed.
        /// </summary>
        public void Launch(Rigidbody2D body, Vector2 target, int damageAmount, float speed)
        {
            damage = Mathf.Max(1, damageAmount);
            Speed = speed;
            LaunchedFrom = body.position;
            LaunchedAt = Time.time;
            body.gravityScale = Gravity;
            float g = Mathf.Abs(Physics2D.gravity.y) * Gravity;
            float flight = Vector2.Distance(target, body.position) / Mathf.Max(.1f, speed);
            Vector2 aim = target + Vector2.up * (.5f * g * flight * flight);
            Vector2 direction = (aim - body.position).normalized;
            body.linearVelocity = direction * speed;
            Destroy(gameObject, Lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<CombatHealth2D>();
            if (health == null)
            {
                // solid terrain stops it (walls, floors, closed doors); one-way platforms and other triggers do not
                if (other.isTrigger || other.usedByEffector || other.GetComponentInParent<InnerAbyss2D.Characters.CharacterMotor2D>() != null) return;
                StoppedByTerrain++;
                BossVfx2D.Sparks(transform.position, new Color(1f, .35f, .6f, .9f), 4);
                Destroy(gameObject);
                return;
            }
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
