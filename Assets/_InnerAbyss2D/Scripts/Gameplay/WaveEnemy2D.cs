using System;
using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    // Values are serialized in prefabs: append only.
    public enum WaveEnemyKind2D { CorruptedFragment, MacrophageTracker, SporeWisp, ImmuneSentinel, FloatingParasite }

    /// <summary>Readable AI states shared with the enemy animator.</summary>
    public enum EnemyState2D { Idle, Patrol, Detect, Chase, Windup, Attack, Recover, Hurt, Stunned, Dead, Return }

    /// <summary>
    /// Reusable enemy brain: patrol → detection (alert) → chase → wind-up (telegraph) → attack →
    /// recovery → return, with hurt/stun/death. Flying kinds are leashed to a zone around their home
    /// and never chase across the map. Kinds:
    /// Fragmento Adaptativo (ground melee), Macrófago Rastreador (air, telegraphed lunge),
    /// Entidad de Esporas (air, spore projectiles), Centinela Inmunológico (ground, frontal shield
    /// — flank it, strike from above, use powers or stagger it with a parry),
    /// Parásito Flotante (air, telegraphed dive inside its zone).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(CombatHealth2D))]
    public sealed class WaveEnemy2D : MonoBehaviour, IStaggerable2D, IDamageModifier2D, IAnimatedEnemy2D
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
        [SerializeField, Min(1f)] private float zoneRadius = 7f;

        private Rigidbody2D body;
        private CombatHealth2D health;
        private Transform visual;
        private Vector3 visualScale;
        private Vector2 home;
        private float nextAttackTime;
        private float windupRemaining;
        private float hurtRemaining;
        private float recoverRemaining;
        private float detectRemaining;
        private float hoverPhase;
        private float patrolDirection = 1f;
        private float chargeRemaining;
        private CharacterMotor2D windupTarget;
        private CharacterMotor2D engagedTarget;
        private int attackDirection;
        private int facingDirection = 1;
        private bool dead;
        private bool stunned;
        private GameObject alertMark;

        public WaveEnemyKind2D Kind => kind;
        public EnemyState2D State { get; private set; } = EnemyState2D.Idle;
        /// <summary>World facing (+1 right, -1 left).</summary>
        public int Facing => -facingDirection;
        public Vector2 Home => home;
        public float ZoneRadius => zoneRadius;
        public bool IsAerial => kind != WaveEnemyKind2D.CorruptedFragment && kind != WaveEnemyKind2D.ImmuneSentinel;
        public bool ExternalVisuals { get; set; }
        public string AnimationState => State.ToString().ToLowerInvariant();
        public bool IsTelegraphing { get; private set; }
        public event Action<bool> TelegraphChanged;
        public event Action ShieldBlocked;

        /// <summary>Configures an enemy created from code (layout-placed enemies).</summary>
        public void Configure(WaveEnemyKind2D enemyKind, float zone, Sprite projectile)
        {
            kind = enemyKind;
            zoneRadius = zone;
            projectileSprite = projectile;
            switch (kind)
            {
                case WaveEnemyKind2D.ImmuneSentinel:
                    patrolSpeed = .8f; chaseSpeed = 1.6f; attackRange = 1.35f; attackCooldown = 1.7f; telegraphTime = .42f; contactDamage = 1; detectRange = 7f; break;
                case WaveEnemyKind2D.FloatingParasite:
                    patrolSpeed = 1.2f; chaseSpeed = 2.4f; attackRange = 3.2f; attackCooldown = 2.2f; telegraphTime = .45f; contactDamage = 1; detectRange = 6.5f; break;
            }
            ApplyBodySettings();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth2D>();
            visual = transform.Find("Visual");
            if (visual != null) visualScale = visual.localScale;
            home = transform.position;
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            ApplyBodySettings();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            health.Died += OnDied;
            health.HealthChanged += OnHealthChanged;
            hoverPhase = UnityEngine.Random.Range(0f, 6.28f);
        }

        private void Start()
        {
            home = transform.position;
            EnemyAnimator2D.AttachTo(this);
            if (visual == null)
            {
                visual = transform.Find("Visual");
                if (visual != null) visualScale = visual.localScale;
            }
        }

        private void ApplyBodySettings()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.gravityScale = IsAerial ? 0f : 2.6f;
        }

        private void OnDestroy()
        {
            if (health == null) return;
            health.Died -= OnDied;
            health.HealthChanged -= OnHealthChanged;
        }

        private void FixedUpdate()
        {
            if (dead) { State = EnemyState2D.Dead; return; }
            float dt = Time.fixedDeltaTime;
            if (hurtRemaining > 0f)
            {
                hurtRemaining = Mathf.Max(0f, hurtRemaining - dt);
                State = stunned ? EnemyState2D.Stunned : EnemyState2D.Hurt;
                body.linearVelocity = IsAerial ? body.linearVelocity * .85f : new Vector2(0f, body.linearVelocity.y);
                if (hurtRemaining <= 0f) { stunned = false; SetTelegraph(false); }
                return;
            }
            if (chargeRemaining > 0f)
            {
                chargeRemaining = Mathf.Max(0f, chargeRemaining - dt);
                State = EnemyState2D.Attack;
                if (chargeRemaining <= 0f)
                {
                    pendingContact = false;
                    body.linearVelocity = IsAerial ? body.linearVelocity * .3f : new Vector2(0f, body.linearVelocity.y);
                    recoverRemaining = .4f;
                }
                return;
            }
            if (recoverRemaining > 0f)
            {
                recoverRemaining = Mathf.Max(0f, recoverRemaining - dt);
                State = EnemyState2D.Recover;
                body.linearVelocity = IsAerial ? body.linearVelocity * .9f : new Vector2(body.linearVelocity.x * .8f, body.linearVelocity.y);
                return;
            }

            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target != null && target.TryGetComponent(out CombatHealth2D targetHealth) && targetHealth.IsDead) target = null;
            Vector2 delta = target != null ? (Vector2)(target.transform.position - transform.position) : Vector2.zero;
            float distance = delta.magnitude;
            bool inZone = target == null || !IsAerial || Vector2.Distance(target.transform.position, home) <= zoneRadius + 1.5f;
            bool sees = target != null && distance <= detectRange && Mathf.Abs(delta.y) < (IsAerial ? 6f : 2.6f) && inZone;

            if (!sees)
            {
                windupRemaining = 0f;
                windupTarget = null;
                engagedTarget = null;
                SetTelegraph(false);
                Patrol();
                return;
            }

            if (engagedTarget != target)
            {
                engagedTarget = target;
                detectRemaining = .45f;
                ShowAlert();
            }
            int direction = delta.x >= 0f ? 1 : -1;
            Face(direction);
            if (detectRemaining > 0f)
            {
                detectRemaining -= dt;
                State = EnemyState2D.Detect;
                body.linearVelocity = IsAerial ? Vector2.zero : new Vector2(0f, body.linearVelocity.y);
                return;
            }

            if (kind == WaveEnemyKind2D.SporeWisp) { UpdateSporeWisp(target, delta, distance); return; }

            float desiredRange = kind == WaveEnemyKind2D.MacrophageTracker ? 1.1f : attackRange;
            bool canStrike = distance <= desiredRange && (IsAerial || Mathf.Abs(delta.y) < 1.5f);
            if (canStrike || windupRemaining > 0f)
            {
                body.linearVelocity = IsAerial ? body.linearVelocity * .8f : new Vector2(0f, body.linearVelocity.y);
                if (windupRemaining > 0f)
                {
                    State = EnemyState2D.Windup;
                    if (windupTarget != target) { windupRemaining = 0f; SetTelegraph(false); return; }
                    windupRemaining = Mathf.Max(0f, windupRemaining - dt);
                    if (windupRemaining <= 0f) Strike(target);
                }
                else if (Time.time >= nextAttackTime)
                {
                    windupTarget = target;
                    attackDirection = direction;
                    windupRemaining = telegraphTime;
                    State = EnemyState2D.Windup;
                    SetTelegraph(true);
                }
                else State = EnemyState2D.Chase;
                return;
            }

            State = EnemyState2D.Chase;
            if (IsAerial)
            {
                Vector2 desired = kind == WaveEnemyKind2D.FloatingParasite
                    ? (Vector2)target.transform.position + new Vector2(-direction * 2.2f, 2.2f)
                    : new Vector2(target.transform.position.x - direction * 3f, target.transform.position.y + Mathf.Sin(Time.time * 1.4f + hoverPhase) * .32f);
                desired = ClampToZone(desired);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 2.4f, chaseSpeed);
            }
            else body.linearVelocity = new Vector2(direction * chaseSpeed, body.linearVelocity.y);
        }

        private Vector2 ClampToZone(Vector2 p)
        {
            Vector2 o = p - home;
            return o.magnitude > zoneRadius ? home + o.normalized * zoneRadius : p;
        }

        private void Strike(CharacterMotor2D target)
        {
            nextAttackTime = Time.time + attackCooldown;
            SetTelegraph(false);
            State = EnemyState2D.Attack;
            switch (kind)
            {
                case WaveEnemyKind2D.MacrophageTracker:
                    body.linearVelocity = new Vector2(attackDirection * chaseSpeed * 2.2f, .4f);
                    chargeRemaining = .24f;
                    break;
                case WaveEnemyKind2D.FloatingParasite:
                    Vector2 dir = ((Vector2)target.transform.position + Vector2.up * .6f - body.position).normalized;
                    body.linearVelocity = dir * 7.5f;
                    chargeRemaining = .38f;
                    break;
                default:
                    chargeRemaining = .12f;
                    break;
            }
            // melee contact resolved at strike time (hitbox ≈ attack range in front)
            if (kind != WaveEnemyKind2D.FloatingParasite && kind != WaveEnemyKind2D.MacrophageTracker)
                TryHit(target, attackRange + .25f);
            else pendingContact = true;
            recoverRemaining = kind == WaveEnemyKind2D.ImmuneSentinel ? .55f : .35f;
        }

        private bool pendingContact;

        private void TryHit(CharacterMotor2D target, float reach)
        {
            if (target == null) return;
            Vector2 delta = target.transform.position - transform.position;
            if (Mathf.Abs(delta.x) > reach || Mathf.Abs(delta.y) > 1.6f) return;
            if (Mathf.Sign(delta.x) != attackDirection && Mathf.Abs(delta.x) > .3f) return;
            if (target.TryGetComponent(out CombatHealth2D targetHealth))
                targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(attackDirection * 1.4f, .65f), this);
        }

        private void OnCollisionStay2D(Collision2D collision) => ContactHit(collision.collider);
        private void OnTriggerStay2D(Collider2D other) => ContactHit(other);

        private void ContactHit(Collider2D other)
        {
            if (!pendingContact || chargeRemaining <= 0f || dead) return;
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null || motor != (switcher != null ? switcher.ActiveCharacter : null)) return;
            pendingContact = false;
            if (motor.TryGetComponent(out CombatHealth2D targetHealth))
                targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(attackDirection * 1.6f, .8f), this);
        }

        private void Patrol()
        {
            if (Vector2.Distance(body.position, home) > zoneRadius * .8f && IsAerial)
            {
                State = EnemyState2D.Return;
                body.linearVelocity = Vector2.ClampMagnitude((home - body.position) * 1.5f, patrolSpeed * 1.5f);
                Face(home.x >= body.position.x ? 1 : -1);
                return;
            }
            State = EnemyState2D.Patrol;
            if (kind == WaveEnemyKind2D.MacrophageTracker || kind == WaveEnemyKind2D.FloatingParasite)
            {
                float rx = kind == WaveEnemyKind2D.FloatingParasite ? Mathf.Min(zoneRadius * .6f, 2.4f) : 1.25f;
                Vector2 desired = home + new Vector2(Mathf.Sin(Time.time * .48f + hoverPhase) * rx, Mathf.Sin(Time.time * .9f + hoverPhase) * .35f);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, patrolSpeed);
                if (Mathf.Abs(body.linearVelocity.x) > .05f) Face(body.linearVelocity.x > 0f ? 1 : -1);
                return;
            }
            if (kind == WaveEnemyKind2D.SporeWisp)
            {
                Vector2 desired = home + new Vector2(0f, Mathf.Sin(Time.time * .9f + hoverPhase) * .25f);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, patrolSpeed);
                State = EnemyState2D.Idle;
                return;
            }
            float range = kind == WaveEnemyKind2D.ImmuneSentinel ? 1.4f : 1.8f;
            float offset = body.position.x - home.x;
            if (offset >= range) patrolDirection = -1f;
            else if (offset <= -range) patrolDirection = 1f;
            body.linearVelocity = new Vector2(patrolDirection * patrolSpeed, body.linearVelocity.y);
            Face(patrolDirection > 0f ? 1 : -1);
        }

        private void UpdateSporeWisp(CharacterMotor2D target, Vector2 delta, float distance)
        {
            State = windupRemaining > 0f ? EnemyState2D.Windup : EnemyState2D.Chase;
            Vector2 desired = ClampToZone(new Vector2(target.transform.position.x - Mathf.Sign(delta.x) * 4.5f,
                target.transform.position.y + 1.1f + Mathf.Sin(Time.time * 1.6f + hoverPhase) * .35f));
            body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, chaseSpeed * .8f);
            if (windupRemaining > 0f)
            {
                windupRemaining -= Time.fixedDeltaTime;
                if (windupRemaining <= 0f)
                {
                    SetTelegraph(false);
                    Shoot(target, delta);
                    recoverRemaining = .45f;
                }
                return;
            }
            if (distance < 3f || distance > detectRange || Time.time < nextAttackTime) return;
            nextAttackTime = Time.time + attackCooldown * 1.55f;
            windupRemaining = .4f;
            SetTelegraph(true);
        }

        private void Shoot(CharacterMotor2D target, Vector2 delta)
        {
            State = EnemyState2D.Attack;
            var projectileObject = new GameObject("Spore Wisp - hostile spore");
            projectileObject.transform.position = transform.position + new Vector3(Mathf.Sign(delta.x) * .45f, -.05f, 0f);
            var renderer = projectileObject.AddComponent<SpriteRenderer>();
            renderer.sprite = projectileSprite != null ? projectileSprite : WorldArt2D.Get("glow_soft");
            renderer.color = new Color(1f, .26f, .54f, 1f);
            renderer.sortingOrder = 12;
            projectileObject.transform.localScale = Vector3.one * (projectileSprite != null ? .2f : .35f);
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
            facingDirection = direction >= 0 ? -1 : 1; // source art faces left
            if (visual == null) return;
            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * facingDirection, visualScale.y, visualScale.z);
        }

        private void SetTelegraph(bool active)
        {
            IsTelegraphing = active;
            TelegraphChanged?.Invoke(active);
            if (ExternalVisuals || visual == null) return;
            foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>())
                renderer.color = active ? new Color(1f, .48f, .56f, 1f) : Color.white;
        }

        private void ShowAlert()
        {
            if (alertMark == null)
            {
                alertMark = new GameObject("Alert");
                alertMark.transform.SetParent(transform, false);
                var r = alertMark.AddComponent<SpriteRenderer>();
                r.sprite = EnemyArt2D.Get("alert");
                r.sortingOrder = 40;
                float h = r.sprite != null ? r.sprite.bounds.size.y : 1f;
                alertMark.transform.localScale = Vector3.one * (.45f / Mathf.Max(.01f, h));
            }
            var col = GetComponent<Collider2D>();
            alertMark.transform.position = new Vector3(transform.position.x, col.bounds.max.y + .35f, 0f);
            alertMark.SetActive(true);
            CancelInvoke(nameof(HideAlert));
            Invoke(nameof(HideAlert), .6f);
        }

        private void HideAlert() { if (alertMark != null) alertMark.SetActive(false); }

        // ---------------------------------------------------------------- shield (Centinela Inmunológico)
        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (kind != WaveEnemyKind2D.ImmuneSentinel || dead || stunned || amount <= 0) return amount;
            if (context.SourceTeam != CombatTeam2D.Protagonists || !(context.Source is MeleeAttack2D)) return amount; // powers pass
            Vector2 p = transform.position;
            Vector2 s = context.Source.transform.position;
            if (s.y > p.y + 1.1f) return amount;                           // down-strike from above
            int side = s.x >= p.x ? 1 : -1;
            if (side != Facing) return amount;                             // flanked from behind
            ShieldBlocked?.Invoke();
            if (context.Source.TryGetComponent(out Rigidbody2D attacker))
                attacker.AddForce(new Vector2(side * 2.2f, .6f), ForceMode2D.Impulse);
            WorldArt2D.Flash("ring_cyan", p + new Vector2(side * .5f, .7f), new Color(.6f, 1f, 1f, .9f), 1.2f, .2f);
            return 0;
        }

        public void Stagger(float seconds)
        {
            if (dead) return;
            stunned = seconds >= .5f;
            hurtRemaining = Mathf.Max(hurtRemaining, seconds);
            windupRemaining = 0f;
            windupTarget = null;
            chargeRemaining = 0f;
            SetTelegraph(false);
        }

        private void OnHealthChanged(CombatHealth2D source)
        {
            if (source.IsDead) return;
            hurtRemaining = Mathf.Max(hurtRemaining, .15f);
            windupRemaining = 0f;
            SetTelegraph(false);
        }

        private void OnDied(CombatHealth2D source)
        {
            dead = true;
            State = EnemyState2D.Dead;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            HideAlert();
            Destroy(gameObject, ExternalVisuals ? .9f : .24f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!IsAerial) return;
            Gizmos.color = new Color(.6f, .3f, 1f, .4f);
            Gizmos.DrawWireSphere(Application.isPlaying ? (Vector3)home : transform.position, zoneRadius);
        }
    }
}
