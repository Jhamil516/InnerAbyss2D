using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum WaveEnemyKind2D { CorruptedFragment, MacrophageTracker, SporeWisp }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(CombatHealth2D))]
    public sealed class WaveEnemy2D : MonoBehaviour, IStaggerable2D
    {
        [SerializeField] private WaveEnemyKind2D kind;
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField] private Sprite projectileSprite;
        [SerializeField, Min(.2f)] private float patrolSpeed = 1.05f;
        [SerializeField, Min(.2f)] private float chaseSpeed = 2.1f;
        [SerializeField, Min(1f)] private float detectRange = 8f;
        [SerializeField, Min(.5f)] private float attackRange = 1.25f;
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField, Min(.1f)] private float attackCooldown = 1.5f;
        [SerializeField, Min(.05f)] private float telegraphTime = .28f;

        private Rigidbody2D body;
        private CombatHealth2D health;
        private Transform visual;
        private Vector3 visualScale;
        private Vector2 home;
        private float nextAttackTime;
        private float windupRemaining;
        private float hurtRemaining;
        private float hoverPhase;
        private float patrolDirection = 1f;
        private float chargeRemaining;
        private CharacterMotor2D windupTarget;
        private int attackDirection;
        private int facingDirection = 1;
        private bool dead;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth2D>();
            visual = transform.Find("Visual");
            if (visual != null) visualScale = visual.localScale;
            home = transform.position;
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            bool aerial = kind != WaveEnemyKind2D.CorruptedFragment;
            body.gravityScale = aerial ? 0f : 2.6f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            health.Died += OnDied;
            health.HealthChanged += OnHealthChanged;
            hoverPhase = Random.Range(0f, 6.28f);
        }

        private void OnDestroy()
        {
            if (health == null) return;
            health.Died -= OnDied;
            health.HealthChanged -= OnHealthChanged;
        }

        private void FixedUpdate()
        {
            if (dead) return;
            if (hurtRemaining > 0f)
            {
                hurtRemaining = Mathf.Max(0f, hurtRemaining - Time.fixedDeltaTime);
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (hurtRemaining <= 0f) FlashTelegraph(false);
                return;
            }
            if (chargeRemaining > 0f)
            {
                chargeRemaining = Mathf.Max(0f, chargeRemaining - Time.fixedDeltaTime);
                if (chargeRemaining <= 0f) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }

            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target == null) { Patrol(); AnimateVisual(false); return; }

            Vector2 delta = target.transform.position - transform.position;
            float distance = delta.magnitude;
            if (distance > detectRange || Mathf.Abs(delta.y) > 6f)
            {
                windupRemaining = 0f;
                windupTarget = null;
                Patrol();
                AnimateVisual(false);
                return;
            }

            int direction = delta.x >= 0f ? 1 : -1;
            Face(direction);
            if (kind == WaveEnemyKind2D.SporeWisp)
            {
                UpdateSporeWisp(target, delta, distance);
                AnimateVisual(false);
                return;
            }

            float desiredRange = kind == WaveEnemyKind2D.MacrophageTracker ? 1.1f : attackRange;
            if (distance <= desiredRange && Mathf.Abs(delta.y) < 1.5f)
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (windupRemaining > 0f)
                {
                    if (windupTarget != target) { windupRemaining = 0f; return; }
                    windupRemaining = Mathf.Max(0f, windupRemaining - Time.fixedDeltaTime);
                    if (windupRemaining <= 0f)
                    {
                        nextAttackTime = Time.time + attackCooldown;
                        var targetHealth = target.GetComponent<CombatHealth2D>();
                        if (targetHealth != null)
                            targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(attackDirection * 1.4f, .65f), this);
                        if (kind == WaveEnemyKind2D.MacrophageTracker)
                        {
                            body.linearVelocity = new Vector2(attackDirection * chaseSpeed * 2.2f, .4f);
                            chargeRemaining = .24f;
                        }
                        FlashTelegraph(false);
                    }
                }
                else if (Time.time >= nextAttackTime)
                {
                    windupTarget = target;
                    attackDirection = direction;
                    windupRemaining = telegraphTime;
                    FlashTelegraph(true);
                }
                AnimateVisual(windupRemaining > 0f);
                return;
            }

            windupRemaining = 0f;
            FlashTelegraph(false);
            if (kind == WaveEnemyKind2D.MacrophageTracker)
            {
                Vector2 desired = new Vector2(target.transform.position.x - direction * 3f,
                    target.transform.position.y + Mathf.Sin(Time.time * 1.4f + hoverPhase) * .32f);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 2.4f, chaseSpeed);
            }
            else
                body.linearVelocity = new Vector2(direction * chaseSpeed, body.linearVelocity.y);
            AnimateVisual(false);
        }

        private void Patrol()
        {
            if (kind == WaveEnemyKind2D.MacrophageTracker)
            {
                Vector2 desired = home + new Vector2(Mathf.Sin(Time.time * .48f + hoverPhase) * 1.25f,
                    Mathf.Sin(Time.time * .9f + hoverPhase) * .35f);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, patrolSpeed);
                return;
            }
            if (kind == WaveEnemyKind2D.SporeWisp)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            float offset = body.position.x - home.x;
            if (offset >= 1.8f) patrolDirection = -1f;
            else if (offset <= -1.8f) patrolDirection = 1f;
            body.linearVelocity = new Vector2(patrolDirection * patrolSpeed, body.linearVelocity.y);
            Face(patrolDirection > 0f ? 1 : -1);
        }

        private void UpdateSporeWisp(CharacterMotor2D target, Vector2 delta, float distance)
        {
            Vector2 desired = new Vector2(target.transform.position.x - Mathf.Sign(delta.x) * 4.5f,
                target.transform.position.y + 1.1f + Mathf.Sin(Time.time * 1.6f + hoverPhase) * .35f);
            body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, chaseSpeed * .8f);
            if (distance < 3f || distance > detectRange || Time.time < nextAttackTime) return;
            nextAttackTime = Time.time + attackCooldown * 1.55f;
            var projectileObject = new GameObject("Spore Wisp - hostile spore");
            projectileObject.transform.position = transform.position + new Vector3(Mathf.Sign(delta.x) * .45f, -.05f, 0f);
            var renderer = projectileObject.AddComponent<SpriteRenderer>();
            renderer.sprite = projectileSprite;
            renderer.color = new Color(1f, .26f, .54f, 1f);
            renderer.sortingOrder = 12;
            projectileObject.transform.localScale = Vector3.one * .2f;
            var projectileBody = projectileObject.AddComponent<Rigidbody2D>();
            projectileBody.gravityScale = .18f;
            projectileBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            projectileBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = projectileObject.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = .48f;
            var projectile = projectileObject.AddComponent<EnemyProjectile2D>();
            projectile.Launch(projectileBody, target.transform.position, contactDamage, .95f);
        }

        private void Face(int direction)
        {
            if (visual == null) return;
            facingDirection = direction >= 0 ? -1 : 1; // Source art faces left.
            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * facingDirection, visualScale.y, visualScale.z);
        }

        private void AnimateVisual(bool telegraph)
        {
            if (visual == null) return;
            float bob = kind == WaveEnemyKind2D.CorruptedFragment ? 0f : Mathf.Sin(Time.time * 3.1f + hoverPhase) * .045f;
            visual.localPosition = new Vector3(0f, bob, 0f);
            float pulse = telegraph ? 1.075f : 1f + Mathf.Sin(Time.time * 5f + hoverPhase) * .025f;
            visual.localScale = new Vector3(facingDirection * Mathf.Abs(visualScale.x) * pulse, visualScale.y * pulse, visualScale.z);
        }

        private void FlashTelegraph(bool active)
        {
            if (visual == null) return;
            foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>())
                renderer.color = active ? new Color(1f, .48f, .56f, 1f) : Color.white;
        }

        public void Stagger(float seconds)
        {
            if (dead) return;
            hurtRemaining = Mathf.Max(hurtRemaining, seconds);
            windupRemaining = 0f;
            windupTarget = null;
            chargeRemaining = 0f;
            FlashTelegraph(true);
        }

        private void OnHealthChanged(CombatHealth2D source)
        {
            if (source.IsDead) return;
            hurtRemaining = .15f;
            FlashTelegraph(true);
        }

        private void OnDied(CombatHealth2D source)
        {
            dead = true;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            Destroy(gameObject, .24f);
        }
    }
}
