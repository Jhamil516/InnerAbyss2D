using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum SentinelState2D { Patrol, Chase, Attack, Hurt, Dead }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(CombatHealth2D))]
    public sealed class SentinelEnemy2D : MonoBehaviour, IStaggerable2D
    {
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField] private Act1ObjectiveController2D objectives;
        [SerializeField, Min(.1f)] private float patrolDistance = 2.2f;
        [SerializeField, Min(0f)] private float patrolSpeed = 1.1f;
        [SerializeField, Min(.1f)] private float chaseRange = 7f;
        [SerializeField, Min(.1f)] private float attackRange = 1.25f;
        [SerializeField, Min(.1f)] private float chaseSpeed = 2.2f;
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField, Min(.1f)] private float attackCooldown = 1.1f;
        [SerializeField, Min(.05f)] private float attackWindup = .2f;

        private Rigidbody2D body;
        private CombatHealth2D health;
        private Vector2 origin;
        private float patrolDirection = 1f;
        private float nextAttackTime;
        private float hurtRemaining;
        private float attackWindupRemaining;
        private CharacterMotor2D windupTarget;
        private int windupDirection;
        private SpriteRenderer[] visualRenderers;
        private Color[] originalColors;
        private Transform visualRoot;
        private Vector3 originalVisualScale;
        private SentinelState2D state;
        public SentinelState2D State => state;
        public bool IsPhaseTwo { get; private set; }
        public Vector2 Origin => origin;
        private float baseChaseSpeed, baseWindup, baseCooldown;
        private bool baseCaptured;

        private void CaptureBase()
        {
            if (baseCaptured) return;
            baseCaptured = true;
            baseChaseSpeed = chaseSpeed;
            baseWindup = attackWindup;
            baseCooldown = attackCooldown;
        }

        /// <summary>Boss tuning: wider detection and stronger hits when used as Act I boss.</summary>
        public void ConfigureAsBoss(float detectionRange, int damage)
        {
            CaptureBase();
            chaseRange = Mathf.Max(chaseRange, detectionRange);
            contactDamage = Mathf.Max(contactDamage, damage);
        }

        /// <summary>Second phase: faster approach and slightly shorter (still readable) wind-up.</summary>
        public void EnterPhaseTwo()
        {
            CaptureBase();
            if (IsPhaseTwo) return;
            IsPhaseTwo = true;
            chaseSpeed = baseChaseSpeed * 1.45f;
            attackWindup = Mathf.Max(.14f, baseWindup * .8f);
            attackCooldown = baseCooldown * .75f;
            hurtRemaining = .6f; // short pause as a readable phase tell
        }

        /// <summary>Resets position and phase after the player respawns (fair retry).</summary>
        public void ResetEncounter()
        {
            CaptureBase();
            IsPhaseTwo = false;
            chaseSpeed = baseChaseSpeed;
            attackWindup = baseWindup;
            attackCooldown = baseCooldown;
            CancelTelegraph();
            hurtRemaining = 0f;
            if (body != null)
            {
                body.position = origin;
                body.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>Moves the patrol/reset origin (used when the layout relocates the boss).</summary>
        public void SetOrigin(Vector2 position)
        {
            origin = position;
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>Hands control to <see cref="CrimsonSentinelBoss2D"/>: stops this AI and its death handling.</summary>
        public void DetachForBoss()
        {
            if (health == null) health = GetComponent<CombatHealth2D>();
            if (health != null)
            {
                health.Died -= OnDied;
                health.HealthChanged -= OnHealthChanged;
            }
            CancelTelegraph();
            enabled = false;
        }

        public void Stagger(float seconds)
        {
            if (state == SentinelState2D.Dead) return;
            hurtRemaining = Mathf.Max(hurtRemaining, seconds);
            CancelTelegraph();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth2D>();
            origin = transform.position;
            visualRoot = transform.Find("Visual");
            if (visualRoot != null)
            {
                originalVisualScale = visualRoot.localScale;
                visualRenderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
                originalColors = new Color[visualRenderers.Length];
                for (int i = 0; i < visualRenderers.Length; i++) originalColors[i] = visualRenderers[i].color;
            }
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            if (objectives == null) objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            body.freezeRotation = true;
            body.gravityScale = 2.5f;
            health.Died += OnDied;
            health.HealthChanged += OnHealthChanged;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDied;
                health.HealthChanged -= OnHealthChanged;
            }
        }

        private void FixedUpdate()
        {
            if (state == SentinelState2D.Dead) return;
            if (hurtRemaining > 0f)
            {
                hurtRemaining = Mathf.Max(0f, hurtRemaining - Time.fixedDeltaTime);
                state = SentinelState2D.Hurt;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target == null)
            {
                CancelTelegraph();
                Patrol();
                return;
            }

            Vector2 delta = target.transform.position - transform.position;
            float horizontalDistance = Mathf.Abs(delta.x);
            if (Mathf.Abs(delta.y) > 2.4f || horizontalDistance > chaseRange)
            {
                CancelTelegraph();
                Patrol();
                return;
            }

            int direction = delta.x >= 0f ? 1 : -1;
            if (horizontalDistance <= attackRange)
            {
                state = SentinelState2D.Attack;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (attackWindupRemaining > 0f)
                {
                    if (windupTarget != target)
                    {
                        CancelTelegraph();
                        return;
                    }
                    attackWindupRemaining = Mathf.Max(0f, attackWindupRemaining - Time.fixedDeltaTime);
                    if (attackWindupRemaining <= 0f)
                    {
                        nextAttackTime = Time.time + attackCooldown;
                        var targetHealth = target.GetComponent<CombatHealth2D>();
                        if (targetHealth != null)
                            targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(windupDirection * 1.8f, .8f), this);
                        CancelTelegraph();
                    }
                }
                else if (Time.time >= nextAttackTime)
                {
                    windupTarget = target;
                    windupDirection = direction;
                    attackWindupRemaining = attackWindup;
                    SetTelegraph(true);
                }
                return;
            }

            if (attackWindupRemaining > 0f) CancelTelegraph();

            state = SentinelState2D.Chase;
            body.linearVelocity = new Vector2(direction * chaseSpeed, body.linearVelocity.y);
        }

        private void Patrol()
        {
            state = SentinelState2D.Patrol;
            if (transform.position.x >= origin.x + patrolDistance) patrolDirection = -1f;
            else if (transform.position.x <= origin.x - patrolDistance) patrolDirection = 1f;
            body.linearVelocity = new Vector2(patrolDirection * patrolSpeed, body.linearVelocity.y);
        }

        private void OnDied(CombatHealth2D source)
        {
            state = SentinelState2D.Dead;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            if (objectives != null) objectives.RegisterEnemyDefeated();
            Destroy(gameObject, .25f);
        }

        private void OnHealthChanged(CombatHealth2D source)
        {
            if (!source.IsDead)
            {
                hurtRemaining = .16f;
                CancelTelegraph();
            }
        }

        private void SetTelegraph(bool active)
        {
            if (visualRoot != null) visualRoot.localScale = active ? originalVisualScale * 1.08f : originalVisualScale;
            if (visualRenderers == null) return;
            for (int i = 0; i < visualRenderers.Length; i++)
                if (visualRenderers[i] != null)
                    visualRenderers[i].color = active ? new Color(1f, .32f, .28f, originalColors[i].a) : originalColors[i];
        }

        private void CancelTelegraph()
        {
            attackWindupRemaining = 0f;
            windupTarget = null;
            SetTelegraph(false);
        }
    }
}
