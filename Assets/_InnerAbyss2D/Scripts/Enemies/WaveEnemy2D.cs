using System;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    // Values are serialized in prefabs: append only.
    public enum WaveEnemyKind2D { CorruptedFragment, MacrophageTracker, SporeWisp, ImmuneSentinel, FloatingParasite }

    /// <summary>Readable AI states shared with the enemy animator.</summary>
    public enum EnemyState2D { Idle, Patrol, Detect, Chase, Windup, Attack, Recover, Hurt, Stunned, Dead, Return, Block, Turn, Exposed }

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
        // where it was placed: a fall never makes a pit its territory for good (it leaps back out, see UpdateTrapped)
        private Vector2 spawnHome;
        private float trappedTime, leapCooldown;
        private int leaps;
        /// <summary>Leaps out of a pit it fell into (tests).</summary>
        public int TrapLeaps { get; private set; }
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

        // behaviour polish (increment 5)
        private float speedScale = 1f, telegraphScale = 1f, cooldownScale = 1f, recoverScale = 1f;
        private int adaptLevel;               // Fragmento Adaptativo: grows faster after each wound
        private float patrolPause;            // ground patrol: short stop at each end
        private float turnTimer;              // Inmunológico: slow turn exposes its back
        private const float TurnDelay = .7f;
        private float blockRemaining;         // Inmunológico: shield recoil after a blocked hit
        private int blocksInRow;
        private float blockStreakTimer;
        private bool bashQueued;
        private float exposedRemaining;       // Inmunológico: shield lowered after its bash
        private float chaseTimer;             // Parásito: short pursuit, then back home
        private float disengageRemaining;
        private bool lungeHitDone;
        private static bool shieldHintShown;

        // ---------------------------------------------------------------- perception and decisions (2026-12-08)
        // Built on the audit 09_docs/AUDITORIA_IA_ENEMIGOS_2026-12-08.md: sight is blocked by solid terrain (not by the
        // one-way platforms), a lost target is remembered for a moment and its last known spot investigated within the
        // enemy's reach, a switch to the other protagonist gives nothing away that the enemy could not see, a melee
        // attack starts only when it can land, at most two melee attacks are wound up on the same target at once, and the
        // spores reach the targets they are fired at (and stop at walls).
        private struct Tuning
        {
            public float memory;            // seconds a lost target is remembered
            public float investigateReach;  // how far from home a ground enemy follows the last known spot
            public float lungeRange;        // Macrófago family: distance it lunges from
            public float turnDelay;         // Centinela family: seconds to turn the shield around
            public float shotSpeed;         // spore launch speed (u/s)
            public float shotLead;          // share of the target's motion the shooter leads by (0 = aims at where it is)
            public float shotTell;          // wind-up of a single shot (s)
            public float detectBonus;       // extra sight range (u)
            public bool guardStance;        // Centinela family: the shield is raised while it waits close in front
            public bool waitsForLanding;    // Fragmento family: holds its leap while the target is in the air
            public bool repositions;        // Parásito family: climbs above the target before it dives
        }

        private Tuning tune;
        private bool tuned;
        private Vector2 lastSeenAt;
        private CharacterMotor2D lastSeenTarget;
        private float memoryRemaining;
        private bool investigating;
        private CharacterMotor2D sightTarget;
        private float sightCheckAt;
        private bool sightCache;

        /// <summary>The enemy has the target in sight (terrain blocks it; one-way platforms do not). Updated ten times a second.</summary>
        public bool SeesTarget => sightCache && sightTarget != null && sightTarget == engagedTarget;
        /// <summary>Lost from sight but remembered: it goes to (or watches) the last spot it saw the target at.</summary>
        public bool Investigating => investigating;
        public float MemoryRemaining => memoryRemaining;
        public Vector2 LastKnownPosition => lastSeenAt;
        /// <summary>Farthest distance at which a spore is fired (the spore reaches it before it fades).</summary>
        public float ShotRange => Mathf.Min(DetectRange, 8.5f);
        public float ShotSpeed => tuned ? tune.shotSpeed : 5f;
        /// <summary>Attacks wound up, held back by the coordination, and shots not fired for want of a clear line (tests).</summary>
        public int AttacksStarted { get; private set; }
        public int AttacksDeferred { get; private set; }
        public int ShotsHeld { get; private set; }
        /// <summary>Melee attacks that may be wound up together against the same target, by enemies close to each other.</summary>
        public const int MaxMeleeTogether = 2;
        private float DetectRange => detectRange + (tuned ? tune.detectBonus : 0f);

        public string Variant { get; private set; }
        // Acto III · E34 Nexo Infeccioso (rooted, "nexus") and E35 Autómata de Contención (heavy warden, "warden")
        public bool IsNexus => Variant == "nexus";
        public bool IsWarden => Variant == "warden";
        private int burstLeft, hpAtTell;
        private float burstTimer;
        private bool nexusPulse, wardenStompNext;
        /// <summary>Nexo: bursts cut short by a hit during the tell or the burst (counterplay of the script).</summary>
        public int InterruptedBursts { get; private set; }
        /// <summary>Autómata: stomps raised (each sends a floor wave both ways that must be jumped).</summary>
        public int Stomps { get; private set; }
        /// <summary>Optional enemy_profiles.json profile to animate with (set before Start); default by kind.</summary>
        public string AnimationProfile { get; set; }
        public int AdaptLevel => adaptLevel;
        public bool ShieldLowered => exposedRemaining > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { shieldHintShown = false; allBodies.Clear(); }

        // enemies never block each other physically (a fragment pressing into an Immune Sentinel's body
        // stood "chasing" forever); they still collide with the protagonists and the terrain
        private static readonly List<Collider2D> allBodies = new List<Collider2D>();
        private Collider2D[] ownColliders;

        /// <summary>
        /// Regional variation of the same species: "armored" (Conductos: slower, longer tells and
        /// recoveries) or "agile" (Barrera: faster pursuit, shorter cooldown; tells stay readable).
        /// </summary>
        public void SetVariant(string variant)
        {
            Variant = variant;
            switch (variant)
            {
                case "armored": speedScale = .85f; telegraphScale = 1.3f; cooldownScale = 1.1f; recoverScale = 1.3f; break;
                case "agile": speedScale = 1.22f; telegraphScale = .9f; cooldownScale = .78f; recoverScale = .9f; break;
                // Acto II · Cazador de Corrientes: faster dives, but a longer, readable wind-up and a longer recovery
                case "hunter": speedScale = 1.4f; telegraphScale = 1.2f; cooldownScale = .95f; recoverScale = 1.25f; break;
                // Acto III · Nexo Infeccioso: a rooted organism; slow, long readable tells, bursts and contagious zones
                case "nexus":
                    speedScale = 1f; telegraphScale = 1f; cooldownScale = 1.1f; recoverScale = 1f; Resize(new Vector2(1.1f, 2.3f));
                    if (body != null) body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;   // rooted: no knockback
                    break;
                // Acto III · Autómata de Contención: heavy, slow to turn, strong from the front, a stomp that must be jumped
                case "warden": speedScale = .72f; telegraphScale = 1.35f; cooldownScale = 1.1f; recoverScale = 1.35f; Resize(new Vector2(1.2f, 2.1f)); break;
                default: speedScale = telegraphScale = cooldownScale = recoverScale = 1f; break;
            }
        }

        private void Resize(Vector2 size)
        {
            if (!TryGetComponent(out CapsuleCollider2D capsule)) return;
            capsule.size = size;
            capsule.offset = new Vector2(0f, size.y * .5f);
        }

        private float ChaseSpeed => chaseSpeed * speedScale * (1f + .12f * adaptLevel);
        private float Telegraph => Mathf.Max(.22f, telegraphTime * telegraphScale);
        private float Cooldown => attackCooldown * cooldownScale * (1f - .1f * adaptLevel);

        public WaveEnemyKind2D Kind => kind;
        public EnemyState2D State { get; private set; } = EnemyState2D.Idle;
        /// <summary>World facing (+1 right, -1 left).</summary>
        public int Facing => -facingDirection;
        public Vector2 Home => home;
        public float ZoneRadius => zoneRadius;
        // GDD v4.0 §11.1: the Macrophage hunts on the ground and the Spore Entity is rooted; only the Parasite flies
        public bool IsAerial => kind == WaveEnemyKind2D.FloatingParasite;
        public bool ExternalVisuals { get; set; }
        public string AnimationState => (ScriptedState ?? State).ToString().ToLowerInvariant();
        /// <summary>Cinematic control: while set, the AI is paused and this state drives the animation.</summary>
        public EnemyState2D? ScriptedState { get; set; }
        public bool IsTelegraphing { get; private set; }
        /// <summary>Seconds until the next attack may start (0 = ready). Read-only: the articulated rigs show a charge with it.</summary>
        public float NextAttackIn => Mathf.Max(0f, nextAttackTime - Time.time);
        /// <summary>Read-only, for the articulated rigs (2026-12-06): the Nexo's current tell is the close pulse (not the
        /// burst), spores left in its burst, the Autómata's next strike is the stomp, and whom it is engaged with.</summary>
        public bool NexusPulseTell => nexusPulse;
        public int NexusShotsLeft => burstLeft;
        public bool NextIsStomp => IsWarden && wardenStompNext;
        public Transform EngagedTarget => engagedTarget != null ? engagedTarget.transform : null;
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
                case WaveEnemyKind2D.CorruptedFragment:
                    telegraphTime = .4f; attackRange = 1.5f; break;
                case WaveEnemyKind2D.MacrophageTracker:
                    telegraphTime = .55f; break;
            }
            MakeFlyerNonBlocking();
            ApplyBodySettings();
        }

        /// <summary>Beyond these distances from the active character, and out of the camera's view, an enemy sleeps.</summary>
        public const float WakeDistanceX = 34f, WakeDistanceY = 22f;
        /// <summary>Asleep: far from the player and unseen (see <see cref="WakeDistanceX"/>).</summary>
        public bool Dormant { get; private set; }

        private bool CheckDormant()
        {
            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target == null || hurtRemaining > 0f || chargeRemaining > 0f) { Dormant = false; return false; }
            Vector2 d = (Vector2)(target.transform.position - transform.position);
            Dormant = (Mathf.Abs(d.x) > WakeDistanceX || Mathf.Abs(d.y) > WakeDistanceY) && !ViewCull2D.InView(transform.position, 6f);
            return Dormant;
        }

        /// <summary>Enabled enemies: the music director asks a few times a second whether a fight is on nearby.</summary>
        public static readonly List<WaveEnemy2D> Enabled = new List<WaveEnemy2D>();
        private void OnEnable() { if (!Enabled.Contains(this)) Enabled.Add(this); }
        private void OnDisable() => Enabled.Remove(this);

        private void Awake()
        {
            EnemyFeedback2D.Attach(gameObject, false);   // sound of its tells, hits and defeat
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<CombatHealth2D>();
            visual = transform.Find("Visual");
            if (visual != null) visualScale = visual.localScale;
            home = transform.position;
            spawnHome = home;
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            ApplyBodySettings();
            MakeFlyerNonBlocking();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            health.Died += OnDied;
            health.HealthChanged += OnHealthChanged;
            hoverPhase = UnityEngine.Random.Range(0f, 6.28f);
        }

        private void Start()
        {
            ownColliders = GetComponents<Collider2D>();
            allBodies.RemoveAll(c => c == null);
            foreach (var mine in ownColliders)
                foreach (var other in allBodies)
                    if (other != null) Physics2D.IgnoreCollision(mine, other, true);
            allBodies.AddRange(ownColliders);
            home = transform.position;
            if (IsAerial) home = LiftedAboveFloor(home);   // a flyer placed low hovered in the hollow like a fallen one
            spawnHome = home;
            ApplyTuning();
            EnemyAnimator2D.AttachTo(this);
            // the animator may re-seat the Visual (Resources art in body space): read it again
            visual = transform.Find("Visual");
            if (visual != null) visualScale = visual.localScale;
            respawnDirector = GameplayDirector2D.Instance;
            if (respawnDirector != null) respawnDirector.PlayerRespawned += ResetForRespawn;
        }

        /// <summary>The family's defaults, then the regional profile's own character (see <see cref="ApplyProfileTuning"/>).</summary>
        private void ApplyTuning()
        {
            tune = new Tuning
            {
                memory = kind == WaveEnemyKind2D.SporeWisp ? 1.2f : IsAerial ? 1.6f : 2f,
                investigateReach = Mathf.Max(zoneRadius + 4f, 6f),
                lungeRange = 2.4f,
                turnDelay = TurnDelay,
                shotSpeed = 5f,
                shotLead = 0f,
                shotTell = .4f,
                guardStance = kind == WaveEnemyKind2D.ImmuneSentinel,
            };
            ApplyProfileTuning(AnimationProfile);
            tuned = true;
        }

        /// <summary>
        /// Regional profiles that behave as more than a new look. Act I teaches the five families with the defaults; the
        /// Act II enemies control space (flyers that climb before they dive, a longer reach for the forest lunge, a shot
        /// with a longer, readable tell); the Act III ones are tactical (an alert, persistent fragment, a defensive
        /// patroller that turns its shield fast, a Nexo with quicker spores); the Act IV ones read the player (a guard that
        /// faces the threat at once, a crawler that lunges from farther, a defender that waits for the landing, a drifter
        /// that always dives from above, a sprout that leads a walk a little). Health and damage are never touched here.
        /// </summary>
        private void ApplyProfileTuning(string profile)
        {
            switch (profile)
            {
                // ---- Act II · Bosque Respirante
                case "a2_sporeling": tune.repositions = true; tune.memory = 1.2f; break;
                case "a2_volatile": tune.repositions = true; tune.memory = 1.8f; break;
                case "a2_guardian": tune.turnDelay = .62f; break;
                case "a2_tracker": tune.lungeRange = 2.8f; tune.memory = 2.4f; break;
                case "a2_burst": tune.shotSpeed = 5.6f; tune.shotTell = .5f; break;
                case "a2_mushroom": tune.memory = 2.2f; break;
                // ---- Act III · Ciudad de Carne
                case "a3_fragment": tune.memory = 2.6f; tune.detectBonus = .5f; break;
                case "a3_blade": tune.memory = 2.6f; tune.detectBonus = .5f; break;
                case "a3_patroller": tune.turnDelay = .55f; tune.memory = 2.6f; break;
                case "a3_nexus": tune.shotSpeed = 5.4f; tune.memory = 1.6f; break;
                case "a3_automaton": tune.memory = 2.6f; break;
                // ---- Act IV · Santuario del Pulso
                case "a4_echo": tune.turnDelay = .5f; tune.detectBonus = 1f; tune.memory = 3f; break;
                case "a4_crawler": tune.lungeRange = 2.8f; tune.detectBonus = 1f; tune.memory = 3f; break;
                case "a4_defender": tune.waitsForLanding = true; tune.detectBonus = 1f; tune.memory = 3f; break;
                case "a4_drifter": tune.repositions = true; tune.detectBonus = .5f; tune.memory = 2.2f; break;
                case "a4_sprout": tune.shotSpeed = 5.6f; tune.shotLead = .55f; tune.memory = 1.6f; break;
            }
        }

        private GameplayDirector2D respawnDirector;
        private bool resetting;
        /// <summary>Times this enemy was put back on its beat after the player respawned (tests).</summary>
        public int RespawnResets { get; private set; }

        /// <summary>
        /// The player came back at a checkpoint: a living enemy returns to its beat, whole, with nothing wound up and a
        /// moment before it engages — it never waits beside the checkpoint half-dead and mid-attack (only the bosses and
        /// the co-op puzzle listened to the respawn before). The fallen stay fallen: no farming.
        /// </summary>
        public void ResetForRespawn()
        {
            if (dead || this == null || health == null || health.IsDead) return;
            RespawnResets++;
            windupRemaining = chargeRemaining = recoverRemaining = detectRemaining = hurtRemaining = 0f;
            blockRemaining = exposedRemaining = turnTimer = chaseTimer = 0f;
            burstLeft = 0;
            memoryRemaining = 0f;
            investigating = false;
            lastSeenTarget = sightTarget = null;
            bashQueued = pendingContact = stunned = false;
            windupTarget = engagedTarget = null;
            SetTelegraph(false);
            adaptLevel = 0;
            resetting = true;
            health.RestoreFull(0f);   // whole again (not a wound: no sparks, no flinch)
            resetting = false;
            home = spawnHome;   // a pit it adopted after a fall is not where it belongs
            trappedTime = 0f;
            leaps = 0;
            body.position = home;
            transform.position = home;
            body.linearVelocity = Vector2.zero;
            disengageRemaining = 1.5f;
            State = EnemyState2D.Idle;
        }

        /// <summary>Parasites glide through membranes so they never get stuck on platforms.</summary>
        private void MakeFlyerNonBlocking()
        {
            if (kind != WaveEnemyKind2D.FloatingParasite) return;
            foreach (var c in GetComponents<Collider2D>()) c.isTrigger = true;
        }

        private void ApplyBodySettings()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.gravityScale = IsAerial ? 0f : 2.6f;
        }

        private void OnDestroy()
        {
            if (respawnDirector != null) respawnDirector.PlayerRespawned -= ResetForRespawn;
            if (ownColliders != null) foreach (var c in ownColliders) allBodies.Remove(c);
            if (health == null) return;
            health.Died -= OnDied;
            health.HealthChanged -= OnHealthChanged;
        }

        private void FixedUpdate()
        {
            if (dead) { State = EnemyState2D.Dead; return; }
            if (ScriptedState.HasValue)
            {
                // a scripted scene moves this enemy: it still looks where it goes (the Fragmento of the meeting with
                // Kael advanced on Cero with its back turned, the tail first)
                if (body != null && Mathf.Abs(body.linearVelocity.x) > .2f) Face(body.linearVelocity.x > 0f ? 1 : -1);
                return;
            }
            if (!IsAerial && body.position.y < home.y - 30f)
            {
                // fell out of the level (no kill zone below): die so waves and gates still complete
                health.ClearInvulnerability();
                health.ApplyDamage(health.CurrentHealth, CombatTeam2D.Protagonists);
                return;
            }
            // far from the active character and out of the camera's reach: asleep (no patrol, no senses) until the
            // player comes near. Nothing it does could be seen or felt from there, and the whole world's enemies
            // thinking every physics step cost about 2 ms per frame. It wakes far beyond its senses (≤ 8 u).
            if (CheckDormant())
            {
                body.linearVelocity = IsAerial ? Vector2.zero : new Vector2(0f, body.linearVelocity.y);
                return;
            }
            // a scene or a dialogue holds the protagonists (the meeting with Kael, a conversation, a revelation): no enemy
            // winds up, lunges or strikes meanwhile — it holds its ground until the player has control again
            if (respawnDirector != null && respawnDirector.IsLocked && !respawnDirector.IsDeathSequence)
            {
                if (windupRemaining > 0f) { windupRemaining = 0f; SetTelegraph(false); }
                chargeRemaining = 0f;
                pendingContact = false;
                State = EnemyState2D.Idle;
                body.linearVelocity = IsAerial ? Vector2.MoveTowards(body.linearVelocity, Vector2.zero, 10f * Time.fixedDeltaTime) : new Vector2(0f, body.linearVelocity.y);
                return;
            }
            float dt = Time.fixedDeltaTime;
            if (UpdateTrapped(dt)) return;
            if (hurtRemaining > 0f)
            {
                hurtRemaining = Mathf.Max(0f, hurtRemaining - dt);
                State = stunned ? EnemyState2D.Stunned : EnemyState2D.Hurt;
                body.linearVelocity = IsAerial ? body.linearVelocity * .85f : new Vector2(0f, body.linearVelocity.y);
                if (hurtRemaining <= 0f) { stunned = false; SetTelegraph(false); }
                return;
            }
            blockStreakTimer -= dt;
            if (blockStreakTimer <= 0f) blocksInRow = 0;
            disengageRemaining = Mathf.Max(0f, disengageRemaining - dt);
            exposedRemaining = Mathf.Max(0f, exposedRemaining - dt);
            if (blockRemaining > 0f)
            {
                blockRemaining = Mathf.Max(0f, blockRemaining - dt);
                State = EnemyState2D.Block;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (blockRemaining <= 0f && blocksInRow >= 2) bashQueued = true;   // answers pressure with a shield bash
                return;
            }
            if (chargeRemaining > 0f)
            {
                chargeRemaining = Mathf.Max(0f, chargeRemaining - dt);
                State = EnemyState2D.Attack;
                LungeHitCheck();
                if (chargeRemaining <= 0f)
                {
                    pendingContact = false;
                    body.linearVelocity = IsAerial ? body.linearVelocity * .3f : new Vector2(0f, body.linearVelocity.y);
                }
                return;
            }
            if (recoverRemaining > 0f)
            {
                recoverRemaining = Mathf.Max(0f, recoverRemaining - dt);
                State = exposedRemaining > 0f ? EnemyState2D.Exposed : EnemyState2D.Recover;
                body.linearVelocity = IsAerial ? body.linearVelocity * .9f : new Vector2(body.linearVelocity.x * .8f, body.linearVelocity.y);
                return;
            }

            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target != null && target.TryGetComponent(out CombatHealth2D targetHealth) && targetHealth.IsDead) target = null;
            Vector2 delta = target != null ? (Vector2)(target.transform.position - transform.position) : Vector2.zero;
            float distance = delta.magnitude;
            float leash = kind == WaveEnemyKind2D.FloatingParasite ? zoneRadius + .4f : zoneRadius + 1.5f;
            bool inZone = target == null || !IsAerial || Vector2.Distance(target.transform.position, home) <= leash;
            // in range, in its height band and its territory — and in sight: solid terrain hides the target
            bool sees = target != null && distance <= DetectRange && Mathf.Abs(delta.y) < (IsAerial ? 6f : 2.6f) && inZone
                        && disengageRemaining <= 0f && Sees(target);
            if (kind == WaveEnemyKind2D.FloatingParasite && sees)
            {
                chaseTimer += dt;
                if (chaseTimer > 3.5f && windupRemaining <= 0f)
                {
                    // short pursuit only: give up, return to the territory and rest before re-engaging
                    chaseTimer = 0f;
                    disengageRemaining = 2.5f;
                    memoryRemaining = 0f;
                    sees = false;
                }
            }
            else if (!sees) chaseTimer = 0f;

            if (!sees)
            {
                windupRemaining = 0f;
                windupTarget = null;
                SetTelegraph(false);
                burstLeft = 0;   // a Nexo burst never waits, suspended, for the target to come back (audit §3)
                // lost from sight: for a moment it goes to (or watches) the last spot it saw the target at, then gives up
                if (memoryRemaining > 0f && disengageRemaining <= 0f && target != null)
                {
                    memoryRemaining = Mathf.Max(0f, memoryRemaining - dt);
                    Investigate(dt);
                    return;
                }
                engagedTarget = null;
                investigating = false;
                Patrol();
                return;
            }

            bool recalled = investigating && lastSeenTarget == target;
            investigating = false;
            lastSeenAt = target.transform.position;
            lastSeenTarget = target;
            memoryRemaining = tune.memory;
            if (engagedTarget != target)
            {
                // a new target (or the other protagonist after a switch) is a new alert; the one it was looking for is
                // recognised at once
                engagedTarget = target;
                detectRemaining = recalled ? .12f : .45f;
                ShowAlert();
            }
            // hysteresis: a target almost straight above/below keeps the current facing (no flicker)
            int direction = Mathf.Abs(delta.x) < .6f ? Facing : delta.x >= 0f ? 1 : -1;
            if (kind == WaveEnemyKind2D.ImmuneSentinel && direction != Facing && windupRemaining <= 0f && !bashQueued)
            {
                // the shield turns slowly: a quick dash or jump over it opens the back
                turnTimer += dt;
                State = EnemyState2D.Turn;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (turnTimer < (IsWarden ? 1.15f : tune.turnDelay)) return;
                turnTimer = 0f;
            }
            else turnTimer = 0f;
            Face(windupRemaining > 0f ? attackDirection : direction);
            if (bashQueued && kind == WaveEnemyKind2D.ImmuneSentinel)
            {
                bashQueued = false;
                blocksInRow = 0;
                windupTarget = target;
                attackDirection = direction;
                windupRemaining = Telegraph;
                nextAttackTime = 0f;
                State = EnemyState2D.Windup;
                SetTelegraph(true);
                return;
            }
            if (detectRemaining > 0f)
            {
                detectRemaining -= dt;
                State = EnemyState2D.Detect;
                // the alert stops it where it stands — not in the middle of a leap (it fell back into the hollow it was
                // leaping out of when it spotted the player in the air)
                if (IsAerial) body.linearVelocity = Vector2.zero;
                else if (Grounded) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }

            if (kind == WaveEnemyKind2D.SporeWisp) { UpdateSporeWisp(target, delta, distance); return; }

            // Macrófago: stops at lunge distance (clearly separate from pursuit), then crouches.
            float desiredRange = kind == WaveEnemyKind2D.MacrophageTracker ? tune.lungeRange : IsWarden && wardenStompNext ? 3.6f : attackRange;
            bool canStrike = distance <= desiredRange && (IsAerial || Mathf.Abs(delta.y) < 1.5f) && StrikeCanLand(target, delta, direction);
            if (canStrike || windupRemaining > 0f)
            {
                if (windupRemaining > 0f)
                {
                    State = EnemyState2D.Windup;
                    // anticipation: a small step back while tensing (direction locked at the start)
                    float back = kind == WaveEnemyKind2D.MacrophageTracker ? .7f : kind == WaveEnemyKind2D.CorruptedFragment ? .55f : 0f;
                    if (!CanAdvance(-attackDirection)) back = 0f;   // never step back off a ledge
                    Vector2 hold = new Vector2(-attackDirection * back, IsAerial ? 0f : body.linearVelocity.y);
                    body.linearVelocity = IsAerial ? Vector2.MoveTowards(body.linearVelocity, hold, 10f * dt) : hold;
                    if (windupTarget != target) { windupRemaining = 0f; SetTelegraph(false); return; }
                    windupRemaining = Mathf.Max(0f, windupRemaining - dt);
                    if (windupRemaining <= 0f) Strike(target);
                }
                else if (Time.time >= nextAttackTime && !MayStartMelee(target))
                {
                    // two others are already winding up on this target close by: it keeps the pressure without striking
                    // together with them, and tries again after a short, uneven moment (never a fixed beat)
                    AttacksDeferred++;
                    nextAttackTime = Time.time + UnityEngine.Random.Range(.3f, .7f);
                    HoldAt(target, delta, dt);
                }
                else if (Time.time >= nextAttackTime)
                {
                    windupTarget = target;
                    attackDirection = direction;
                    windupRemaining = Telegraph;
                    State = EnemyState2D.Windup;
                    AttacksStarted++;
                    SetTelegraph(true);
                    body.linearVelocity = IsAerial ? body.linearVelocity * .5f : new Vector2(0f, body.linearVelocity.y);
                }
                else HoldAt(target, delta, dt);
                return;
            }

            State = EnemyState2D.Chase;
            if (!IsAerial && Mathf.Abs(delta.y) >= 1.5f && Mathf.Abs(delta.x) < 1.6f)
            {
                // the target is above or below, out of its reach: it waits close by, facing it, for the target to come down
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, 0f, 20f * dt), body.linearVelocity.y);
                chaseStallTimer = chaseBlockedTimer = 0f;
                return;
            }
            if (IsAerial)
            {
                Vector2 desired = kind == WaveEnemyKind2D.FloatingParasite
                    ? (Vector2)target.transform.position + new Vector2(-direction * 2.2f, 2.2f)
                    : new Vector2(target.transform.position.x - direction * 2f, target.transform.position.y + Mathf.Sin(Time.time * 1.4f + hoverPhase) * .32f);
                desired = ClampToZone(desired);
                Vector2 wanted = Vector2.ClampMagnitude((desired - body.position) * 2.4f, ChaseSpeed);
                // smooth acceleration: no instant direction flips that read as AI glitches
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, wanted, (kind == WaveEnemyKind2D.MacrophageTracker ? 7f : 11f) * dt);
            }
            else if (!CanAdvance(direction))
            {
                // ledge or wall between it and the target: hold the edge facing the threat for a moment,
                // then give up and go back to its patrol (never stands pressing against a wall forever)
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, 0f, 20f * dt), body.linearVelocity.y);
                chaseBlockedTimer += dt;
                if (chaseBlockedTimer > 1.4f)
                {
                    chaseBlockedTimer = 0f;
                    disengageRemaining = 2.5f;
                    patrolDirection = -direction;
                    patrolPause = .4f;
                }
            }
            else
            {
                chaseBlockedTimer = 0f;
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, direction * ChaseSpeed, 14f * dt), body.linearVelocity.y);
                // safety net for any unforeseen obstacle: wanting to run but not moving -> give up
                if (Mathf.Abs(body.position.x - lastChaseX) < .01f) chaseStallTimer += dt; else chaseStallTimer = 0f;
                lastChaseX = body.position.x;
                if (chaseStallTimer > 1.2f)
                {
                    chaseStallTimer = 0f;
                    disengageRemaining = 2.5f;
                    patrolDirection = -direction;
                    patrolPause = .4f;
                }
            }
        }

        private float chaseStallTimer, lastChaseX;

        private float chaseBlockedTimer;

        /// <summary>Lunges damage once when the body actually reaches the target in front.</summary>
        private void LungeHitCheck()
        {
            if (!pendingContact || lungeHitDone || switcher == null) return;
            // the lunge lands on the first protagonist body it reaches (the companion too: ProtagonistBodies2D)
            if (!LungeReaches(switcher.ActiveCharacter, out var target) && !LungeReaches(ProtagonistBodies2D.ExposedCompanion(), out target)) return;
            lungeHitDone = true;
            pendingContact = false;
            if (target.TryGetComponent(out CombatHealth2D targetHealth))
                targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(attackDirection * 1.6f, .8f), this);
        }

        private bool LungeReaches(CharacterMotor2D candidate, out CharacterMotor2D target)
        {
            target = candidate;
            if (candidate == null) return false;
            Vector2 d = candidate.transform.position - transform.position;
            float reach = kind == WaveEnemyKind2D.FloatingParasite ? .8f : 1f;
            if (Mathf.Abs(d.x) > reach || Mathf.Abs(d.y) > 1.3f) return false;
            if (kind != WaveEnemyKind2D.FloatingParasite && Mathf.Sign(d.x) != attackDirection && Mathf.Abs(d.x) > .25f) return false;
            return true;
        }

        // ---------------------------------------------------------------- ground awareness (no walking off ledges / into walls)
        private readonly RaycastHit2D[] probeHits = new RaycastHit2D[8];
        private Collider2D bodyCollider;

        /// <summary>
        /// A ground enemy knocked or fallen into a hollow below its beat, or standing in a hollow walled on both sides
        /// (the report: it fell into a pit and stayed there forever, the pit adopted as its territory): after a moment at
        /// rest it leaps back toward where it was placed, or out over the lower rim; after three failed leaps it returns
        /// there once nobody is looking. Watching the protagonist on the ledge above (chase or detect without moving)
        /// does not count as fighting: that was exactly the case of the second report, the player above the pit.
        /// </summary>
        private bool UpdateTrapped(float dt)
        {
            if (IsAerial || dead || IsNexus || kind == WaveEnemyKind2D.SporeWisp) return false;
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider == null) return false;
            Bounds b = bodyCollider.bounds;
            if (!SolidHit(new Vector2(b.center.x, b.min.y + .05f), Vector2.down, .2f))
            {
                // a leap out of a hollow is carried through: nothing else steers the body until it lands (the search for
                // the player's last spot slowed it against the rim's face and left it hanging on the corner)
                if (leapAir > 0f)
                {
                    leapAir -= dt;
                    body.linearVelocity = new Vector2(leapVx, body.linearVelocity.y);
                    State = EnemyState2D.Patrol;
                    return true;
                }
                return false;   // still falling
            }
            leapAir = 0f;
            bool below = body.position.y <= spawnHome.y - 1.4f;
            bool boxed = WalledIn(b);
            if (!below && !boxed)
            {
                if (leaps > 0)
                {
                    // out of a hollow it was placed in: the rim it reached is its beat from now on
                    if (spawnBoxed) home = spawnHome = body.position;
                    else if (Mathf.Abs(body.position.x - spawnHome.x) < 6f && Mathf.Abs(body.position.y - spawnHome.y) < 1.4f) home = spawnHome;   // back on its beat
                    else home = body.position;
                }
                trappedTime = 0f;
                leaps = 0;
                spawnBoxed = false;
                return false;
            }
            // really fighting (struck, winding up, striking, recovering) is not being stuck
            if (hurtRemaining > 0f || chargeRemaining > 0f || windupRemaining > 0f
                || State is EnemyState2D.Attack or EnemyState2D.Recover or EnemyState2D.Windup or EnemyState2D.Block)
            {
                trappedTime = 0f;
                return false;
            }
            // chasing that makes progress is not being stuck either
            if (State == EnemyState2D.Chase && Mathf.Abs(body.linearVelocity.x) > .6f && !boxed) { trappedTime = 0f; return false; }
            if (trappedTime <= 0f) spawnBoxed = boxed && Vector2.Distance(body.position, spawnHome) < 2.5f;
            trappedTime += dt;
            leapCooldown -= dt;
            if (trappedTime < 1.8f || leapCooldown > 0f) return false;
            bool homeOutside = !spawnBoxed && (below || Vector2.Distance(body.position, spawnHome) > 2.5f);
            if (leaps >= 3 && homeOutside)
            {
                if (!ViewCull2D.InView(transform.position, 2f) && !ViewCull2D.InView(spawnHome, 2f))
                {
                    body.position = spawnHome + Vector2.up * .05f;
                    body.linearVelocity = Vector2.zero;
                    home = spawnHome;
                    trappedTime = 0f;
                    leaps = 0;
                }
                return false;
            }
            if (leaps >= 6) { leapCooldown = 6f; leaps = 3; return false; }   // a pit it cannot leave: rest, then try again
            float g = Mathf.Abs(Physics2D.gravity.y) * Mathf.Max(.1f, body.gravityScale);
            float vx, vy;
            if (homeOutside)
            {
                // a ballistic leap that peaks 1.2 u above its home ledge and comes down on it
                float rise = Mathf.Max(.5f, spawnHome.y - body.position.y + 1.2f);
                vy = Mathf.Sqrt(2f * g * rise);
                float flight = vy / g + Mathf.Sqrt(2f * 1.2f / g);
                vx = Mathf.Clamp((spawnHome.x - body.position.x) / Mathf.Max(.2f, flight), -8f, 8f);
            }
            else
            {
                // placed in the hollow: out over the lower rim (toward the protagonist first, then the other side)
                int side = LowerRimSide(b);
                if (leaps % 2 == 1) side = -side;
                float rim = RimHeight(b, side);
                float rise = Mathf.Clamp(rim - b.min.y + 1f, 1.2f, 4.5f);
                vy = Mathf.Sqrt(2f * g * rise);
                vx = side * 3.4f;
            }
            body.linearVelocity = new Vector2(vx, vy);
            leapVx = vx;
            leapAir = 1.5f;
            Face(vx >= 0f ? 1 : -1);
            State = EnemyState2D.Patrol;
            leaps++;
            TrapLeaps++;
            leapCooldown = 1.8f;
            return true;
        }

        private bool spawnBoxed;
        private float leapVx, leapAir;

        /// <summary>
        /// A pit: rising terrain at knee height on both sides within ~2 u (still true when it presses against one wall of
        /// a flat-bottomed hollow) whose lower rim is within a leap (≤ 4.5 u). Drops on both sides are a small ledge and
        /// stay its beat; a tall shaft is a room, not a pit.
        /// </summary>
        private bool WalledIn(Bounds b)
        {
            float reach = b.extents.x + 1.7f;
            Vector2 knee = new Vector2(b.center.x, b.min.y + .35f);
            if (!SolidHit(knee, Vector2.right, reach) || !SolidHit(knee, Vector2.left, reach)) return false;
            return Mathf.Min(RimHeight(b, 1), RimHeight(b, -1)) - b.min.y <= 4.5f;
        }

        /// <summary>Highest solid point within 3 u to one side (probed from above), relative to world y.</summary>
        private float RimHeight(Bounds b, int side)
        {
            float best = b.min.y;
            for (int i = 1; i <= 4; i++)
            {
                Vector2 from = new Vector2(b.center.x + side * (b.extents.x + .6f * i), b.min.y + 5f);
                int count = Physics2D.RaycastNonAlloc(from, Vector2.down, probeHits, 5.5f);
                for (int h = 0; h < count; h++)
                {
                    var c = probeHits[h].collider;
                    if (c == null || c.isTrigger || c.attachedRigidbody == body || c.GetComponentInParent<CombatHealth2D>() != null) continue;
                    best = Mathf.Max(best, probeHits[h].point.y);
                    break;
                }
            }
            return best;
        }

        /// <summary>The side to leave a hollow by: toward the protagonist when one is near, else over the lower rim.</summary>
        private int LowerRimSide(Bounds b)
        {
            var target = switcher != null ? switcher.ActiveCharacter : null;
            if (target != null && Mathf.Abs(target.transform.position.x - b.center.x) < 10f && Mathf.Abs(target.transform.position.x - b.center.x) > .5f)
                return target.transform.position.x > b.center.x ? 1 : -1;
            return RimHeight(b, 1) <= RimHeight(b, -1) ? 1 : -1;
        }

        /// <summary>A flyer's resting point keeps air under it (≥ 1.6 u above the floor) when the ceiling allows.</summary>
        private Vector2 LiftedAboveFloor(Vector2 p)
        {
            const float clearance = 1.6f;
            int count = Physics2D.RaycastNonAlloc(p + Vector2.up * .2f, Vector2.down, probeHits, clearance + .2f);
            float floor = float.NegativeInfinity;
            for (int h = 0; h < count; h++)
            {
                var c = probeHits[h].collider;
                if (c == null || c.isTrigger || c.attachedRigidbody == body || c.GetComponentInParent<CombatHealth2D>() != null) continue;
                floor = probeHits[h].point.y;
                break;
            }
            if (float.IsNegativeInfinity(floor)) return p;
            float lift = floor + clearance - p.y;
            if (lift <= 0f) return p;
            count = Physics2D.RaycastNonAlloc(p, Vector2.up, probeHits, lift + .8f);
            for (int h = 0; h < count; h++)
            {
                var c = probeHits[h].collider;
                if (c == null || c.isTrigger || c.attachedRigidbody == body || c.GetComponentInParent<CombatHealth2D>() != null) continue;
                lift = Mathf.Max(0f, probeHits[h].distance - .8f);   // a low ceiling: as high as it allows
                break;
            }
            return p + Vector2.up * lift;
        }

        private bool SolidHit(Vector2 origin, Vector2 direction, float distance)
        {
            int count = Physics2D.RaycastNonAlloc(origin, direction, probeHits, distance);
            for (int i = 0; i < count; i++)
            {
                var c = probeHits[i].collider;
                if (c == null || c.isTrigger || c.attachedRigidbody == body) continue;
                if (c.GetComponentInParent<CombatHealth2D>() != null) continue;   // actors are not terrain
                return true;
            }
            return false;
        }

        /// <summary>
        /// Ground enemies only: is there floor under the next step (<paramref name="ahead"/> units past the
        /// body edge, small step-downs allowed) and no wall in front? Airborne bodies are never blocked.
        /// </summary>
        public bool CanAdvance(int direction, float ahead = .15f)
        {
            if (IsAerial || dead) return true;
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider == null) return true;
            Bounds b = bodyCollider.bounds;
            if (!SolidHit(new Vector2(b.center.x, b.min.y + .05f), Vector2.down, .2f)) return true;   // mid-air: physics decides
            bool floor = SolidHit(new Vector2(b.center.x + direction * (b.extents.x + ahead), b.min.y + .1f), Vector2.down, 1.1f);
            bool wall = SolidHit(new Vector2(b.center.x, b.min.y + .35f), new Vector2(direction, 0f), b.extents.x + .2f);
            return floor && !wall;
        }

        private Vector2 ClampToZone(Vector2 p)
        {
            Vector2 o = p - home;
            return o.magnitude > zoneRadius ? home + o.normalized * zoneRadius : p;
        }

        private void Strike(CharacterMotor2D target)
        {
            nextAttackTime = Time.time + Cooldown;
            SetTelegraph(false);
            State = EnemyState2D.Attack;
            lungeHitDone = false;
            switch (kind)
            {
                case WaveEnemyKind2D.MacrophageTracker:
                    // committed ground lunge in the direction locked at the start of the crouch
                    // (it stops at a ledge instead of charging into the void)
                    body.linearVelocity = new Vector2(CanAdvance(attackDirection, 1.6f) ? attackDirection * 7.2f * speedScale : 0f, .3f);
                    chargeRemaining = .32f;
                    pendingContact = true;
                    recoverRemaining = .7f * recoverScale;
                    break;
                case WaveEnemyKind2D.FloatingParasite:
                {
                    // diagonal dive that always ends inside the territory
                    Vector2 aim = (Vector2)target.transform.position + Vector2.up * .6f;
                    Vector2 dir = (aim - body.position).normalized;
                    float duration = .38f;
                    for (int i = 0; i < 6 && Vector2.Distance(body.position + dir * 7.5f * duration, home) > zoneRadius; i++) duration *= .8f;
                    body.linearVelocity = dir * 7.5f;
                    chargeRemaining = duration;
                    pendingContact = true;
                    recoverRemaining = .55f * recoverScale;   // the hunter's longer recovery (it was always .55 s)
                    break;
                }
                case WaveEnemyKind2D.CorruptedFragment:
                    // short readable hop-lunge; the long recovery is the punish window.
                    // At a ledge it snaps in place instead of hopping into the void.
                    body.linearVelocity = new Vector2(CanAdvance(attackDirection, 1.1f) ? attackDirection * 4.6f * speedScale : 0f, 1.6f);
                    chargeRemaining = .2f;
                    pendingContact = true;
                    recoverRemaining = .6f * recoverScale;
                    break;
                case WaveEnemyKind2D.ImmuneSentinel when IsWarden && wardenStompNext:
                {
                    // Autómata: the stomp — a floor wave both ways (jump it or dash through), then a long exposed recovery
                    wardenStompNext = false;
                    Stomps++;
                    Vector2 feet = new Vector2(transform.position.x, GetComponent<Collider2D>().bounds.min.y + .05f);
                    GroundWave2D.SpawnFor(feet, 1, 5.5f, this);
                    GroundWave2D.SpawnFor(feet, -1, 5.5f, this);
                    BossVfx2D.Dust(feet, 10, 1.2f);
                    BossCamera2D.Shake(.16f, .3f);
                    BossAudio2D.Play(BossCue2D.Step);
                    chargeRemaining = .15f;
                    exposedRemaining = 1.4f;
                    recoverRemaining = 1.4f * recoverScale;
                    break;
                }
                case WaveEnemyKind2D.ImmuneSentinel:
                    // shield bash: hits in front, then the shield drops for a moment (clear opening)
                    if (IsWarden) wardenStompNext = true;   // the warden alternates bash and stomp
                    chargeRemaining = .12f;
                    TryHit(target, attackRange + .25f);
                    // the armored and the warden keep their shield down longer after the bash (they always used 1.05 s)
                    exposedRemaining = 1.05f * recoverScale;
                    recoverRemaining = 1.05f * recoverScale;
                    break;
                default:
                    chargeRemaining = .12f;
                    TryHit(target, attackRange + .25f);
                    recoverRemaining = .35f;
                    break;
            }
        }

        private bool pendingContact;

        private void TryHit(CharacterMotor2D target, float reach)
        {
            HitIfReached(target, reach);
            // the same blow reaches the companion's body if it stands in it (ProtagonistBodies2D)
            var companion = ProtagonistBodies2D.ExposedCompanion();
            if (companion != null && companion != target) HitIfReached(companion, reach);
        }

        private void HitIfReached(CharacterMotor2D target, float reach)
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
            if (!pendingContact || chargeRemaining <= 0f || dead || lungeHitDone) return;
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor == null) return;
            if (motor != (switcher != null ? switcher.ActiveCharacter : null) && motor != ProtagonistBodies2D.ExposedCompanion()) return;
            pendingContact = false;
            lungeHitDone = true;
            if (motor.TryGetComponent(out CombatHealth2D targetHealth))
                targetHealth.ApplyDamage(contactDamage, CombatTeam2D.Hostile, new Vector2(attackDirection * 1.6f, .8f), this);
        }

        // ---------------------------------------------------------------- perception helpers
        private Vector2 Eye
        {
            get
            {
                if (kind == WaveEnemyKind2D.SporeWisp) return (Vector2)transform.position + Vector2.up * (IsNexus ? 1.6f : 1.25f);
                if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
                var b = bodyCollider != null ? bodyCollider.bounds : new Bounds(transform.position, Vector3.one);
                return new Vector2(b.center.x, b.center.y + Mathf.Min(.3f, b.extents.y * .5f));
            }
        }

        private static Vector2 BodyOf(CharacterMotor2D target) => (Vector2)target.transform.position + Vector2.up * .8f;

        /// <summary>The target in sight from the eye (rechecked ten times a second; a new target is checked at once).</summary>
        private bool Sees(CharacterMotor2D target)
        {
            if (target != sightTarget || Time.time >= sightCheckAt)
            {
                sightTarget = target;
                sightCheckAt = Time.time + .1f;
                sightCache = ClearLine(Eye, BodyOf(target));
            }
            return sightCache;
        }

        /// <summary>Nothing solid between two points: terrain, walls and closed doors block; one-way platforms, triggers
        /// and the actors (enemies, protagonists) do not.</summary>
        public bool ClearLine(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            float length = d.magnitude;
            if (length < .05f) return true;
            int count = Physics2D.RaycastNonAlloc(from, d / length, probeHits, length);
            for (int i = 0; i < count; i++)
            {
                var c = probeHits[i].collider;
                if (c == null || c.isTrigger || c.usedByEffector || c.attachedRigidbody == body) continue;
                if (c.GetComponentInParent<CombatHealth2D>() != null || c.GetComponentInParent<CharacterMotor2D>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>The spore's way from the muzzle to the target is open.</summary>
        private bool ShotLaneClear(CharacterMotor2D target)
        {
            int side = target.transform.position.x >= transform.position.x ? 1 : -1;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(side * .45f, 1.25f);
            return ClearLine(muzzle, (Vector2)target.transform.position + Vector2.up * .6f);
        }

        /// <summary>
        /// Can the attack it is about to wind up land? A lunge needs an open lane (no wall, no drop) for its length; a dive
        /// needs a clear line and a target that is not above it; a Fragmento that waits for landings holds while the target
        /// is in the air. Otherwise it keeps closing in or repositioning instead of striking at nothing.
        /// </summary>
        private bool StrikeCanLand(CharacterMotor2D target, Vector2 delta, int direction)
        {
            if (windupRemaining > 0f) return true;   // committed
            switch (kind)
            {
                case WaveEnemyKind2D.MacrophageTracker:
                    // no wall between it and the target (a drop is fine: the lunge already stops at a ledge, and the
                    // organic floor's dips made a floor probe refuse lunges at a target standing right there)
                    return !WallBetween(direction, Mathf.Abs(delta.x));
                case WaveEnemyKind2D.FloatingParasite:
                    return delta.y < .4f && ClearLine(body.position, (Vector2)target.transform.position + Vector2.up * .6f)
                           && (!tune.repositions || delta.y < -.8f);
                case WaveEnemyKind2D.CorruptedFragment:
                    return !tune.waitsForLanding || target.IsGrounded;
                default:
                    return true;
            }
        }

        private bool Grounded
        {
            get
            {
                if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
                if (bodyCollider == null) return true;
                Bounds b = bodyCollider.bounds;
                return SolidHit(new Vector2(b.center.x, b.min.y + .05f), Vector2.down, .2f);
            }
        }

        /// <summary>A wall at knee height between the body and a point <paramref name="distance"/> ahead.</summary>
        private bool WallBetween(int direction, float distance)
        {
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider == null) return false;
            Bounds b = bodyCollider.bounds;
            return SolidHit(new Vector2(b.center.x, b.min.y + .35f), new Vector2(direction, 0f), Mathf.Max(.2f, distance - .2f));
        }

        private bool MeleeBusy => !dead && (windupRemaining > 0f || chargeRemaining > 0f) && kind != WaveEnemyKind2D.SporeWisp;

        /// <summary>At most <see cref="MaxMeleeTogether"/> melee attacks wound up on the same target by enemies close to
        /// each other (the same encounter: enemies in another room never hold each other back).</summary>
        private bool MayStartMelee(CharacterMotor2D target)
        {
            if (kind == WaveEnemyKind2D.SporeWisp) return true;
            int busy = 0;
            Vector2 me = body.position;
            for (int i = 0; i < Enabled.Count; i++)
            {
                var e = Enabled[i];
                if (e == null || e == this || !e.MeleeBusy || e.engagedTarget != target) continue;
                if ((e.body.position - me).sqrMagnitude > 100f) continue;
                busy++;
            }
            return busy < MaxMeleeTogether;
        }

        /// <summary>Close enough to strike but waiting (its cooldown, or its turn): it holds its ground facing the target;
        /// a shield bearer close in front keeps its shield raised meanwhile.</summary>
        private void HoldAt(CharacterMotor2D target, Vector2 delta, float dt)
        {
            bool guard = tune.guardStance && kind == WaveEnemyKind2D.ImmuneSentinel && Mathf.Abs(delta.x) < 2.2f && Mathf.Sign(delta.x) == Facing;
            State = guard ? EnemyState2D.Block : EnemyState2D.Chase;
            body.linearVelocity = IsAerial ? Vector2.MoveTowards(body.linearVelocity, Vector2.zero, 8f * dt) : new Vector2(0f, body.linearVelocity.y);
        }

        /// <summary>
        /// The target is out of sight but remembered: a ground enemy walks to the last spot it saw it at (within its reach
        /// from home, never off a ledge) and looks around there; a flyer drifts over it inside its territory; a rooted
        /// shooter keeps watching that way. When the memory runs out it goes back to its beat.
        /// </summary>
        private void Investigate(float dt)
        {
            investigating = true;
            int dir = lastSeenAt.x >= body.position.x ? 1 : -1;
            if (kind == WaveEnemyKind2D.SporeWisp || IsNexus)
            {
                State = EnemyState2D.Detect;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (Mathf.Abs(lastSeenAt.x - body.position.x) > .6f) Face(dir);
                return;
            }
            if (IsAerial)
            {
                Vector2 desired = ClampToZone(lastSeenAt + Vector2.up * 1.8f);
                Vector2 wanted = Vector2.ClampMagnitude((desired - body.position) * 2f, ChaseSpeed * .6f);
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, wanted, 8f * dt);
                State = EnemyState2D.Chase;
                if (Mathf.Abs(body.linearVelocity.x) > .1f) Face(body.linearVelocity.x > 0f ? 1 : -1);
                return;
            }
            float dx = lastSeenAt.x - body.position.x;
            bool tooFar = Mathf.Abs(body.position.x + dir * .3f - home.x) > tune.investigateReach;
            if (Mathf.Abs(dx) < .5f || tooFar || !CanAdvance(dir))
            {
                State = EnemyState2D.Detect;   // arrived (or can go no further): it looks around
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, 0f, 20f * dt), body.linearVelocity.y);
                return;
            }
            State = EnemyState2D.Chase;
            Face(dir);
            body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, dir * ChaseSpeed * .75f, 14f * dt), body.linearVelocity.y);
        }

        private void Patrol()
        {
            if (IsNexus)
            {
                // rooted: the Nexo never walks, it only sways in place until something comes in range
                State = EnemyState2D.Idle;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            if (Vector2.Distance(body.position, home) > zoneRadius * .8f && IsAerial)
            {
                State = EnemyState2D.Return;
                body.linearVelocity = Vector2.ClampMagnitude((home - body.position) * 1.5f, patrolSpeed * 1.5f);
                Face(home.x >= body.position.x ? 1 : -1);
                return;
            }
            State = EnemyState2D.Patrol;
            if (kind == WaveEnemyKind2D.FloatingParasite)
            {
                float rx = kind == WaveEnemyKind2D.FloatingParasite ? Mathf.Min(zoneRadius * .6f, 2.4f) : 1.25f;
                Vector2 desired = home + new Vector2(Mathf.Sin(Time.time * .48f + hoverPhase) * rx, Mathf.Sin(Time.time * .9f + hoverPhase) * .35f);
                body.linearVelocity = Vector2.ClampMagnitude((desired - body.position) * 1.5f, patrolSpeed);
                if (Mathf.Abs(body.linearVelocity.x) > .05f) Face(body.linearVelocity.x > 0f ? 1 : -1);
                return;
            }
            if (kind == WaveEnemyKind2D.SporeWisp)
            {
                // rooted fungal body: it never walks, it only breathes and watches
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                State = EnemyState2D.Idle;
                return;
            }
            float range = kind == WaveEnemyKind2D.ImmuneSentinel ? 1.4f : 1.8f;
            float offset = body.position.x - home.x;
            // Displaced far from its beat (it chased the player, was pushed or fell) and the way back is cut
            // by a ledge or a wall: it adopts this spot as its territory instead of turning and pausing on
            // the spot forever (it read as an enemy stuck in place).
            if (Mathf.Abs(offset) > range + .6f && !CanAdvance(offset > 0f ? -1 : 1))
            {
                home = body.position;
                offset = 0f;
            }
            if (patrolPause > 0f)
            {
                // pauses at each end of the beat (sniffing / scanning) before turning around
                patrolPause -= Time.fixedDeltaTime;
                State = EnemyState2D.Idle;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            if ((offset >= range && patrolDirection > 0f) || (offset <= -range && patrolDirection < 0f)
                || !CanAdvance(patrolDirection > 0f ? 1 : -1))
            {
                patrolDirection = -patrolDirection;
                patrolPause = kind == WaveEnemyKind2D.ImmuneSentinel ? 1.1f : .8f;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            body.linearVelocity = new Vector2(patrolDirection * patrolSpeed * speedScale, body.linearVelocity.y);
            Face(patrolDirection > 0f ? 1 : -1);
        }

        /// <summary>
        /// E34 Nexo Infeccioso: rooted. At range a long glowing tell, then a burst of three spores and a contagious zone
        /// where the target stood; up close a pulse that infects the floor on both sides. A hit during the tell or the
        /// burst cuts it short and leaves it reeling (the script's counterplay: break the burst).
        /// </summary>
        private void UpdateNexus(CharacterMotor2D target, Vector2 delta, float distance)
        {
            float dt = Time.fixedDeltaTime;
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            bool hurt = health != null && health.CurrentHealth < hpAtTell;
            if (burstLeft > 0)
            {
                State = EnemyState2D.Attack;
                if (hurt) { InterruptNexus(); return; }
                burstTimer -= dt;
                if (burstTimer > 0f) return;
                if (ShotLaneClear(target)) Shoot(target, delta);
                else ShotsHeld++;
                burstLeft--;
                burstTimer = .26f;
                if (burstLeft == 0)
                {
                    Contagion(target.transform.position, 3.6f);
                    recoverRemaining = .9f * recoverScale;
                }
                return;
            }
            if (windupRemaining > 0f)
            {
                State = EnemyState2D.Windup;
                if (hurt) { InterruptNexus(); return; }
                windupRemaining -= dt;
                if (windupRemaining > 0f) return;
                SetTelegraph(false);
                if (nexusPulse)
                {
                    State = EnemyState2D.Attack;
                    BossVfx2D.Ring((Vector2)transform.position + Vector2.up * .4f, new Color(.5f, 1f, .45f), 4.5f, .5f, false);
                    Contagion((Vector2)transform.position + Vector2.left * 1.7f, 3f);
                    Contagion((Vector2)transform.position + Vector2.right * 1.7f, 3f);
                    recoverRemaining = 1f * recoverScale;
                }
                else { burstLeft = 3; burstTimer = 0f; }
                return;
            }
            State = EnemyState2D.Detect;
            if (distance > DetectRange || Time.time < nextAttackTime) return;
            if (distance >= 2.6f && (distance > ShotRange || !ShotLaneClear(target))) { ShotsHeld++; return; }
            nexusPulse = distance < 2.6f;
            AttacksStarted++;
            nextAttackTime = Time.time + attackCooldown * 1.8f * cooldownScale;
            windupRemaining = (nexusPulse ? .6f : .8f) * telegraphScale;
            hpAtTell = health != null ? health.CurrentHealth : 0;
            SetTelegraph(true);
        }

        private void InterruptNexus()
        {
            InterruptedBursts++;
            burstLeft = 0;
            windupRemaining = 0f;
            SetTelegraph(false);
            BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * 1.8f, new Color(.6f, 1f, .5f), 10);
            recoverRemaining = 1.2f;
            State = EnemyState2D.Recover;
        }

        /// <summary>A temporary pool of green contagion on the floor under <paramref name="at"/>.</summary>
        private static void Contagion(Vector2 at, float seconds)
        {
            var hit = Physics2D.Raycast(at + Vector2.up * .5f, Vector2.down, 4f, 1 << LevelGeometry2D.GroundLayer);
            if (hit.collider == null) return;
            AcidPuddle2D.CreateContagion(hit.point, seconds);
        }

        private void UpdateSporeWisp(CharacterMotor2D target, Vector2 delta, float distance)
        {
            if (IsNexus) { UpdateNexus(target, delta, distance); return; }
            State = windupRemaining > 0f ? EnemyState2D.Windup : EnemyState2D.Detect;
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);   // rooted: turns toward the target, fires spores
            if (windupRemaining > 0f)
            {
                windupRemaining -= Time.fixedDeltaTime;
                if (windupRemaining <= 0f)
                {
                    SetTelegraph(false);
                    if (ShotLaneClear(target)) Shoot(target, delta);
                    else ShotsHeld++;
                    recoverRemaining = .45f;
                }
                return;
            }
            if (distance < 3f || distance > ShotRange || Time.time < nextAttackTime) return;
            if (!ShotLaneClear(target)) { ShotsHeld++; return; }   // no shot it could see would be blocked by the rock
            nextAttackTime = Time.time + attackCooldown * 1.55f;
            windupRemaining = tune.shotTell;
            AttacksStarted++;
            SetTelegraph(true);
        }

        private void Shoot(CharacterMotor2D target, Vector2 delta)
        {
            State = EnemyState2D.Attack;
            Sfx2D.PlayAt("enemy.shot", (Vector2)transform.position + Vector2.up * .8f);
            var projectileObject = new GameObject("Spore Wisp - hostile spore");
            // spores burst from the glowing canopy of the rooted body
            projectileObject.transform.position = transform.position + new Vector3(Mathf.Sign(delta.x) * .45f, 1.25f, 0f);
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
            // the spore is born inside the canopy, overlapping the shooter's own body: without this it touched that
            // Hostile collider on its first physics step and EnemyProjectile2D destroyed it (no spore ever flew)
            foreach (var own in ownColliders ?? GetComponents<Collider2D>())
                if (own != null) Physics2D.IgnoreCollision(collider, own, true);
            var projectile = projectileObject.AddComponent<EnemyProjectile2D>();
            projectile.Launch(projectileBody, AimPoint(target, projectileObject.transform.position), contactDamage, ShotSpeed);
        }

        /// <summary>
        /// Where a spore is sent: the target's body as it is at the shot (never followed after the launch). A shooter with
        /// a lead adds part of the target's present motion, capped, so a walk is anticipated but a turn or a jump beats it.
        /// </summary>
        private Vector2 AimPoint(CharacterMotor2D target, Vector2 from) =>
            AimPointFor((Vector2)target.transform.position + Vector2.up * .6f, target.Velocity, from);

        /// <summary>The aim for a target body at <paramref name="at"/> moving at <paramref name="velocity"/> (public for the tests).</summary>
        public Vector2 AimPointFor(Vector2 at, Vector2 velocity, Vector2 from)
        {
            Vector2 aim = at;
            if (tune.shotLead > 0f)
            {
                float flight = Vector2.Distance(from, aim) / Mathf.Max(.5f, ShotSpeed);
                aim.x += Mathf.Clamp(velocity.x * flight * tune.shotLead, -1.6f, 1.6f);
            }
            return aim;
        }

        /// <summary>Scripted scenes: turn toward a world x (the meeting with Kael keeps the Fragmento facing Cero).</summary>
        public void FaceTowardX(float worldX)
        {
            if (Mathf.Abs(worldX - transform.position.x) > .05f) Face(worldX > transform.position.x ? 1 : -1);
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
            if (exposedRemaining > 0f) return amount;                       // shield lowered after its bash
            Vector2 p = transform.position;
            Vector2 s = context.Source.transform.position;
            if (s.y > p.y + 1.1f) return amount;                           // down-strike from above
            int side = s.x >= p.x ? 1 : -1;
            if (side != Facing) return amount;                             // flanked from behind
            ShieldBlocked?.Invoke();
            blockRemaining = .32f;
            blocksInRow++;
            blockStreakTimer = 2.5f;
            windupRemaining = 0f;
            SetTelegraph(false);
            if (context.Source.TryGetComponent(out Rigidbody2D attacker))
                attacker.AddForce(new Vector2(side * 2.2f, .6f), ForceMode2D.Impulse);
            // readable feedback: a shield arc spark exactly where the blade met the membrane
            Vector2 contact = p + new Vector2(side * .55f, .75f);
            WorldArt2D.Flash("shield_arc", contact, new Color(.65f, 1f, 1f, 1f), 1.3f, .3f);
            WorldArt2D.Flash("ring_cyan", contact, new Color(.6f, 1f, 1f, .9f), 1.2f, .2f);
            if (!shieldHintShown)
            {
                shieldHintShown = true;
                GameplayDirector2D.Instance?.ShowMessage("¡Bloqueado por el escudo frontal! Golpea por la espalda, desde arriba, con poderes o tras su embestida.", 4f);
            }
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
            if (source.IsDead || resetting) return;
            if (kind == WaveEnemyKind2D.CorruptedFragment && source.CurrentHealth < source.MaximumHealth)
                adaptLevel = Mathf.Min(2, adaptLevel + 1);
            BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * .6f, new Color(1f, .7f, .65f, .9f), 5);
            hurtRemaining = Mathf.Max(hurtRemaining, .15f);
            // Nexo: a wound during the tell or the burst breaks it (counted, and it reels for a moment)
            if (IsNexus && (windupRemaining > 0f || burstLeft > 0) && source.CurrentHealth < hpAtTell) InterruptNexus();
            windupRemaining = 0f;
            SetTelegraph(false);
        }

        private void OnDied(CombatHealth2D source)
        {
            dead = true;
            State = EnemyState2D.Dead;
            // readable death: membrane shards and organic dust burst from the body
            Vector2 c = (Vector2)transform.position + Vector2.up * (IsAerial ? .4f : .5f);
            BossVfx2D.Shards(c, 0, kind == WaveEnemyKind2D.ImmuneSentinel ? 14 : 9);
            BossVfx2D.Dust(c, 8, .9f);
            BossVfx2D.Ring(c, kind == WaveEnemyKind2D.SporeWisp ? new Color(1f, .45f, .7f, .8f) : new Color(1f, .5f, .5f, .7f), 1.8f, .3f, false);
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
