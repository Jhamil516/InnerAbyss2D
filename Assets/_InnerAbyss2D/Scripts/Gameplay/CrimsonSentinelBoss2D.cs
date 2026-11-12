using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Boss behaviours the encounter wrapper can drive.</summary>
    public interface IBossPhases2D
    {
        bool IsPhaseTwo { get; }
        void EnterPhaseTwo();
        void ResetEncounter();
        void SetOrigin(Vector2 position);
    }

    /// <summary>
    /// Centinela Carmesí — Act I boss (replaces the simple sentinel AI at runtime).
    /// Phase I: walk, ground slam (telegraphed), charge (stunned and vulnerable if it hits a wall,
    /// staggered by a parry), jump with landing shockwave, defensive burst when crowded or
    /// pressured. Phase II (≤50 %): roar, faster tempo, lobbed orbs that leave temporary acid
    /// puddles, landing puddles. Every attack has a readable wind-up; damage happens on the
    /// impact frame. Visual ~3 units tall; animated by <see cref="EnemyAnimator2D"/> ("boss").
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrimsonSentinelBoss2D : MonoBehaviour, IBossPhases2D, IAnimatedEnemy2D, IStaggerable2D, IDamageModifier2D
    {
        private enum S { Idle, Chase, SlamWindup, Slam, ChargeWindup, Charge, Stunned, JumpWindup, Jump, Fall, ShootWindup, Shoot, BurstWindup, Burst, Hurt, Phase, Recover, Dead }

        private Rigidbody2D body;
        private CombatHealth2D health;
        private CharacterSwitcher2D switcher;
        private Transform visual;
        private Vector3 visualScale;
        private Vector2 origin;
        private S state = S.Idle;
        private float stateTime, stateDuration;
        private float nextDecision;
        private int facing = -1;
        private float crowdTimer;
        private int recentHits;
        private float recentHitsTimer;
        private float tempo = 1f;
        private bool telegraph;
        private bool chargeHit;
        private float flinchCooldown;
        private readonly float[] orbTargets = new float[3];
        private GameObject stunSparks;
        private static bool stunHintShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => stunHintShown = false;

        public bool Engaged { get; set; }
        public bool IsPhaseTwo { get; private set; }
        public string AnimationState => state switch
        {
            S.Chase => "chase",
            S.SlamWindup => "windup",
            S.Slam => "slam",
            S.ChargeWindup => "charge_windup",
            S.Charge => "charge",
            S.Stunned => "stunned",
            S.JumpWindup => "jump",
            S.Jump => "jump",
            S.Fall => "fall",
            S.ShootWindup => "shoot_windup",
            S.Shoot => "shoot",
            S.BurstWindup => "burst_windup",
            S.Burst => "burst",
            S.Hurt => "hurt",
            S.Phase => "phase",
            S.Dead => "dead",
            _ => "idle"
        };
        public bool IsTelegraphing => telegraph;
        public string DebugState => state.ToString();

        public static CrimsonSentinelBoss2D Install(GameObject target)
        {
            if (target.TryGetComponent(out SentinelEnemy2D legacy)) legacy.DetachForBoss();
            var boss = UnityObjectExtensions2D.GetOrAdd<CrimsonSentinelBoss2D>(target);
            boss.Setup();
            return boss;
        }

        private void Setup()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth2D>();
            switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            origin = transform.position;
            body.gravityScale = 3f;
            body.freezeRotation = true;
            if (TryGetComponent(out CapsuleCollider2D capsule))
            {
                capsule.size = new Vector2(1.25f, 2.7f);
                capsule.offset = new Vector2(0f, 1.35f);
            }
            visual = transform.Find("Visual");
            if (visual != null && visual.TryGetComponent(out SpriteRenderer sr) && sr.sprite != null)
            {
                float current = sr.sprite.bounds.size.y * Mathf.Abs(visual.localScale.y);
                float k = 3.05f / Mathf.Max(.01f, current);
                visual.localScale *= k;
                float bottom = (sr.sprite.bounds.min.y) * visual.localScale.y;
                visual.localPosition = new Vector3(0f, -bottom - .02f, visual.localPosition.z);
                visualScale = visual.localScale;
            }
            health.Died += OnDied;
            health.Damaged += OnDamaged;
            EnemyAnimator2D.Attach(gameObject, this, "boss");
        }

        private void OnDestroy()
        {
            if (health == null) return;
            health.Died -= OnDied;
            health.Damaged -= OnDamaged;
        }

        // ------------------------------------------------------------------ IBossPhases2D
        public void SetOrigin(Vector2 position)
        {
            origin = position;
            if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
        }

        public void EnterPhaseTwo()
        {
            if (IsPhaseTwo || state == S.Dead) return;
            IsPhaseTwo = true;
            tempo = .8f;
            Enter(S.Phase, 1.3f);
            GameplayDirector2D.Instance?.ShowMessage("El Centinela libera su núcleo: orbes y charcos ácidos.", 3f);
            Shockwave(transform.position, 3.2f, 0, 7f, new Color(1f, .4f, .35f, .9f));
        }

        public void ResetEncounter()
        {
            IsPhaseTwo = false;
            tempo = 1f;
            telegraph = false;
            Engaged = false;
            Enter(S.Idle, 0f);
            SetOrigin(origin);
            foreach (var p in FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) Destroy(p.gameObject);
        }

        public void Stagger(float seconds)
        {
            if (state == S.Dead || state == S.Phase) return;
            if (state == S.Charge || state == S.ChargeWindup || state == S.SlamWindup || state == S.BurstWindup)
                Enter(S.Stunned, Mathf.Max(1f, seconds));
        }

        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (state == S.Phase) return 0;                         // roar: invulnerable
            if (state == S.Stunned) return Mathf.CeilToInt(amount * 1.5f);  // punish window
            return amount;
        }

        // ------------------------------------------------------------------ loop
        private CharacterMotor2D Target
        {
            get
            {
                var t = switcher != null ? switcher.ActiveCharacter : null;
                if (t != null && t.TryGetComponent(out CombatHealth2D h) && h.IsDead) return null;
                return t;
            }
        }

        private bool Grounded => Physics2D.Raycast((Vector2)transform.position + Vector2.up * .1f, Vector2.down, .25f, 1 << 8).collider != null;

        private void Enter(S next, float duration)
        {
            state = next;
            stateTime = 0f;
            stateDuration = duration;
            telegraph = next == S.SlamWindup || next == S.ChargeWindup || next == S.ShootWindup || next == S.BurstWindup || next == S.JumpWindup;
            ShowTelegraph(next, duration);
            SetStunSparks(next == S.Stunned);
        }

        /// <summary>
        /// Ground-level warnings that match each attack's real hit area, visible for the whole
        /// wind-up: slam zone in front, charge lane, predicted landing, orb impact points, burst ring.
        /// </summary>
        private void ShowTelegraph(S next, float duration)
        {
            float groundY = transform.position.y + .05f;
            var warn = new Color(1f, .3f, .32f, .55f);
            switch (next)
            {
                case S.SlamWindup:
                    TelegraphMarker2D.Zone(new Vector2(transform.position.x + facing * 1.4f, groundY), 3.4f, duration, warn);
                    break;
                case S.ChargeWindup:
                {
                    float length = 9.5f;
                    foreach (var hit in Physics2D.RaycastAll((Vector2)transform.position + Vector2.up, Vector2.right * facing, 12f))
                    {
                        var c = hit.collider;
                        if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                        if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue;
                        length = Mathf.Min(length, hit.distance);
                        break;
                    }
                    TelegraphMarker2D.Zone(new Vector2(transform.position.x + facing * length * .5f, groundY), length, duration, new Color(1f, .45f, .3f, .45f));
                    break;
                }
                case S.JumpWindup:
                {
                    var target = Target;
                    if (target == null) break;
                    float dx = target.transform.position.x - transform.position.x;
                    float vx = Mathf.Clamp(dx * 1.05f, -7.5f, 7.5f);
                    float air = 2f * 13f / (Mathf.Abs(Physics2D.gravity.y) * body.gravityScale);
                    TelegraphMarker2D.Zone(new Vector2(transform.position.x + vx * air, groundY), 6f, duration + air * .8f, warn);
                    break;
                }
                case S.ShootWindup:
                {
                    var target = Target;
                    if (target == null) break;
                    for (int i = -1; i <= 1; i++)
                    {
                        orbTargets[i + 1] = target.transform.position.x + i * 1.6f;
                        TelegraphMarker2D.Zone(new Vector2(orbTargets[i + 1], groundY), 1.3f, duration + 1.1f, new Color(.7f, 1f, .45f, .5f));
                    }
                    break;
                }
                case S.BurstWindup:
                    TelegraphMarker2D.Zone(new Vector2(transform.position.x, groundY), 5.6f, duration, new Color(1f, .25f, .25f, .5f));
                    WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up, new Color(1f, .35f, .35f, .7f), 3.2f, duration);
                    break;
            }
        }

        private void SetStunSparks(bool on)
        {
            if (!on)
            {
                if (stunSparks != null) Destroy(stunSparks);
                stunSparks = null;
                return;
            }
            if (stunSparks != null) return;
            stunSparks = new GameObject("Stun sparks");
            stunSparks.transform.SetParent(transform, false);
            stunSparks.transform.localPosition = new Vector3(0f, 3.15f, 0f);
            stunSparks.AddComponent<StunSparks2D>();
            if (!stunHintShown)
            {
                stunHintShown = true;
                GameplayDirector2D.Instance?.ShowMessage("¡El Centinela está aturdido! Golpéalo ahora: recibe más daño.", 3f);
            }
        }

        private void FixedUpdate()
        {
            if (state == S.Dead || health == null) return;
            float dt = Time.fixedDeltaTime;
            stateTime += dt;
            recentHitsTimer -= dt;
            if (recentHitsTimer <= 0f) recentHits = 0;
            var target = Target;
            if (!Engaged || target == null)
            {
                if (state != S.Phase) { Enter(S.Idle, 0f); body.linearVelocity = new Vector2(0f, body.linearVelocity.y); }
                return;
            }
            float dx = target.transform.position.x - transform.position.x;
            float dist = Mathf.Abs(dx);
            crowdTimer = dist < 1.8f ? crowdTimer + dt : 0f;
            bool done = stateDuration > 0f && stateTime >= stateDuration;

            switch (state)
            {
                case S.Idle:
                case S.Recover:
                case S.Hurt:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (done || state == S.Idle) Decide(target, dx, dist);
                    break;
                case S.Chase:
                    Face(dx);
                    body.linearVelocity = new Vector2(facing * 2.1f / tempo, body.linearVelocity.y);
                    if (stateTime > 1.2f || dist < 2.2f) Decide(target, dx, dist);
                    break;
                case S.SlamWindup:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (done) { Enter(S.Slam, .4f); WorldArt2D.Flash("ring_green", transform.position + new Vector3(facing * 1.4f, .2f), new Color(1f, .6f, .5f, .9f), 3.6f, .25f); HitBox(new Vector2(facing * 1.4f, .6f), new Vector2(3.4f, 1.6f), 1, new Vector2(facing * 3f, 2f)); Shockwave(transform.position + new Vector3(facing * 1.2f, .1f), 2.8f, 0, 0f, new Color(1f, .5f, .4f, .9f)); }
                    break;
                case S.Slam:
                    if (done) Enter(S.Recover, .5f * tempo);
                    break;
                case S.ChargeWindup:
                    Face(dx);
                    body.linearVelocity = new Vector2(-facing * .6f, body.linearVelocity.y);
                    if (done) { Enter(S.Charge, 1.0f); chargeHit = false; }
                    break;
                case S.Charge:
                    body.linearVelocity = new Vector2(facing * 9.5f, body.linearVelocity.y);
                    if (!chargeHit && dist < 1.3f && Mathf.Abs(target.transform.position.y - transform.position.y) < 2f && Mathf.Sign(dx) == facing)
                    {
                        chargeHit = true;
                        Damage(target, 1, new Vector2(facing * 5f, 3f));
                    }
                    if (WallAhead(out Vector2 wallPoint))
                    {
                        var wall = new { point = wallPoint };
                        body.linearVelocity = new Vector2(-facing * 2f, 3f);
                        Enter(S.Stunned, 1.8f);
                        Shockwave(wall.point, 2f, 0, 0f, new Color(1f, .9f, .6f, .9f));
                    }
                    else if (done) Enter(S.Recover, .6f * tempo);
                    break;
                case S.Stunned:
                    body.linearVelocity = new Vector2(body.linearVelocity.x * .9f, body.linearVelocity.y);
                    if (done) Enter(S.Recover, .3f);
                    break;
                case S.JumpWindup:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (done)
                    {
                        Face(dx);
                        body.linearVelocity = new Vector2(Mathf.Clamp(dx * 1.05f, -7.5f, 7.5f), 13f);
                        Enter(S.Jump, 0f);
                    }
                    break;
                case S.Jump:
                    if (body.linearVelocity.y < 0f) Enter(S.Fall, 0f);
                    break;
                case S.Fall:
                    if (Grounded && stateTime > .05f)
                    {
                        body.linearVelocity = Vector2.zero;
                        Enter(S.Slam, .4f);
                        Shockwave(transform.position, 3f, 1, 6f, new Color(1f, .45f, .35f, .9f));
                        if (IsPhaseTwo) { SpawnPuddle(transform.position + Vector3.right * 2f); SpawnPuddle(transform.position + Vector3.left * 2f); }
                    }
                    break;
                case S.ShootWindup:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    Face(dx);
                    if (done)
                    {
                        Enter(S.Shoot, .3f);
                        // orbs land exactly on the marked points shown during the wind-up
                        for (int i = 0; i < 3; i++) LaunchOrb(orbTargets[i]);
                    }
                    break;
                case S.Shoot:
                    if (done) Enter(S.Recover, .6f * tempo);
                    break;
                case S.BurstWindup:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (done) { Enter(S.Burst, .4f); crowdTimer = 0f; recentHits = 0; Shockwave(transform.position + Vector3.up, 2.8f, 1, 9f, new Color(1f, .3f, .3f, 1f)); }
                    break;
                case S.Burst:
                    if (done) Enter(S.Recover, .6f * tempo);
                    break;
                case S.Phase:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (done) Enter(S.Recover, .3f);
                    break;
            }
        }

        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[8];

        /// <summary>Any solid static collider (boundaries, membranes, floor steps) in front of the charge.</summary>
        private bool WallAhead(out Vector2 point)
        {
            point = default;
            int n = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 1f, Vector2.right * facing, ContactFilter2D.noFilter, wallHits, .95f);
            for (int i = 0; i < n; i++)
            {
                var c = wallHits[i].collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue;
                point = wallHits[i].point;
                return true;
            }
            return false;
        }

        private void Decide(CharacterMotor2D target, float dx, float dist)
        {
            if (Time.time < nextDecision && state != S.Chase) return;
            nextDecision = Time.time + .25f * tempo;
            Face(dx);
            if (crowdTimer > 1.2f || recentHits >= 3) { Enter(S.BurstWindup, .45f * tempo); return; }
            if (dist < 2.3f) { Enter(S.SlamWindup, .55f * tempo); return; }
            float roll = Random.value;
            if (dist < 8f && roll < .4f) { Enter(S.ChargeWindup, .6f * tempo); return; }
            if (IsPhaseTwo && roll < .7f) { Enter(S.ShootWindup, .5f * tempo); return; }
            if (roll < .85f) { Enter(S.JumpWindup, .3f * tempo); return; }
            Enter(S.Chase, 0f);
        }

        private void Face(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            facing = dx > 0f ? 1 : -1;
            if (visual != null) visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * facing, visualScale.y, visualScale.z);
        }

        // ------------------------------------------------------------------ attacks
        private void Damage(CharacterMotor2D target, int amount, Vector2 knockback)
        {
            if (target != null && target.TryGetComponent(out CombatHealth2D h))
                h.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this);
        }

        private void HitBox(Vector2 offset, Vector2 size, int amount, Vector2 knockback)
        {
            var target = Target;
            if (target == null) return;
            var center = (Vector2)transform.position + offset;
            var p = (Vector2)target.transform.position + Vector2.up * .7f;
            if (Mathf.Abs(p.x - center.x) <= size.x * .5f && Mathf.Abs(p.y - center.y) <= size.y * .5f) Damage(target, amount, knockback);
        }

        private void Shockwave(Vector2 position, float radius, int damage, float push, Color color)
        {
            WorldArt2D.Flash("ring_cyan", position, color, radius * 2f, .35f);
            var target = Target;
            if (target == null) return;
            Vector2 d = (Vector2)target.transform.position - position;
            bool grounded = target.IsGrounded;
            if (d.magnitude > radius || (damage > 0 && !grounded && push < 7f && Mathf.Abs(d.y) > .8f)) return; // jump over landing waves
            if (damage > 0) Damage(target, damage, new Vector2(Mathf.Sign(d.x) * push, 3f));
            else if (push > 0f && target.TryGetComponent(out Rigidbody2D rb)) rb.AddForce(new Vector2(Mathf.Sign(d.x) * push, 2f), ForceMode2D.Impulse);
        }

        private void LaunchOrb(float targetX)
        {
            var go = new GameObject("Crimson Sentinel orb");
            go.transform.position = transform.position + new Vector3(0f, 2.6f, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = EnemyArt2D.Get("boss_projectile");
            r.sortingOrder = 30;
            go.transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, r.sprite.bounds.size.x));
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.4f;
            float t = 1.1f;
            float vx = (targetX - go.transform.position.x) / t;
            float g = 9.81f * rb.gravityScale;
            float vy = (.5f * g * t * t - 2.6f) / t;
            rb.linearVelocity = new Vector2(vx, Mathf.Max(4f, vy));
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = .25f / Mathf.Max(.01f, go.transform.localScale.x);
            go.AddComponent<BossOrb2D>().Init(this, IsPhaseTwo);
        }

        internal void SpawnPuddle(Vector2 position)
        {
            var hit = Physics2D.Raycast(position + Vector2.up * 1.5f, Vector2.down, 4f, 1 << 8);
            if (hit.collider == null) return;
            AcidPuddle2D.Create(new Vector2(position.x, hit.point.y), 4f);
        }

        private void OnDamaged(CombatHealth2D h, int amount, DamageContext2D context)
        {
            recentHits++;
            recentHitsTimer = 2.5f;
            // visible flinch, but never a stun-lock: at most one flinch every 0.7 s
            if ((state == S.Idle || state == S.Chase || state == S.Recover) && Time.time >= flinchCooldown)
            {
                flinchCooldown = Time.time + .7f;
                Enter(S.Hurt, .22f);
                if (body != null) body.linearVelocity = new Vector2(-facing * 1.2f, body.linearVelocity.y);
            }
        }

        private void OnDied(CombatHealth2D h)
        {
            Enter(S.Dead, 0f);
            foreach (var m in FindObjectsByType<TelegraphMarker2D>()) Destroy(m.gameObject);
            telegraph = false;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            foreach (var p in FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) Destroy(p.gameObject);
            FindAnyObjectByType<Act1ObjectiveController2D>()?.RegisterEnemyDefeated();
            // GDD: a small green anomaly appears at the end of Act I
            var anomaly = new GameObject("Green anomaly (Act I foreshadowing)");
            anomaly.transform.position = transform.position + Vector3.up * .5f;
            var ar = anomaly.AddComponent<SpriteRenderer>();
            ar.sprite = WorldArt2D.Get("glow_soft");
            ar.color = new Color(.45f, 1f, .55f, .9f);
            ar.sortingOrder = 20;
            anomaly.transform.localScale = Vector3.one * (.6f / Mathf.Max(.01f, ar.sprite.bounds.size.x));
            WorldPickup2D.AddGlow(anomaly, new Color(.4f, 1f, .5f), 1.4f, 1f);
            Destroy(gameObject, 1.8f);
        }
    }

    /// <summary>Flat pulsing warning on the floor; fades out by itself.</summary>
    public sealed class TelegraphMarker2D : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private float life, age;
        private Color color;

        public static TelegraphMarker2D Zone(Vector2 groundCenter, float width, float seconds, Color color)
        {
            var go = new GameObject("Boss telegraph");
            go.transform.position = groundCenter + Vector2.up * .12f;
            var marker = go.AddComponent<TelegraphMarker2D>();
            marker.sprite = go.AddComponent<SpriteRenderer>();
            marker.sprite.sprite = WorldArt2D.Get("glow_soft");
            marker.sprite.sortingOrder = 8;
            var size = marker.sprite.sprite.bounds.size;
            go.transform.localScale = new Vector3(width / Mathf.Max(.01f, size.x) * 1.15f, .55f / Mathf.Max(.01f, size.y), 1f);
            marker.life = Mathf.Max(.1f, seconds);
            marker.color = color;
            marker.sprite.color = new Color(color.r, color.g, color.b, 0f);
            return marker;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float u = age / life;
            float pulse = .65f + .35f * Mathf.Sin(age * 22f);
            float a = color.a * Mathf.Clamp01(age / .08f) * pulse * (u > .85f ? Mathf.Clamp01((1f - u) / .15f) : 1f);
            sprite.color = new Color(color.r, color.g, color.b, a);
            if (age >= life) Destroy(gameObject);
        }
    }

    /// <summary>Three sparks circling over a stunned boss.</summary>
    public sealed class StunSparks2D : MonoBehaviour
    {
        private Transform[] sparks;

        private void Start()
        {
            sparks = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Spark");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = WorldArt2D.Get("glow_soft");
                r.color = new Color(1f, .95f, .55f, .95f);
                r.sortingOrder = 40;
                go.transform.localScale = Vector3.one * (.32f / Mathf.Max(.01f, r.sprite.bounds.size.x));
                sparks[i] = go.transform;
            }
        }

        private void Update()
        {
            if (sparks == null) return;
            for (int i = 0; i < sparks.Length; i++)
            {
                float a = Time.time * 5f + i * 2.094f;
                sparks[i].localPosition = new Vector3(Mathf.Cos(a) * .7f, Mathf.Sin(a) * .22f, 0f);
            }
        }
    }
}
