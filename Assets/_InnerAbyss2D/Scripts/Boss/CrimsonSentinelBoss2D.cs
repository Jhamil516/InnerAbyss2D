using System;
using System.Collections.Generic;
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

    public enum BossState2D { Intro, Idle, Evaluate, Approach, Telegraph, Attack, Recovery, Stunned, PhaseTransition, Dying, Dead }
    public enum SentinelAttack2D { None, Slam, Charge, Jump, Burst, Orbs }

    /// <summary>
    /// Centinela Carmesí — Act I boss. Explicit state machine:
    /// Intro → Idle → Evaluate → (Approach) → Telegraph → Attack → Recovery → Idle …, plus Stunned,
    /// PhaseTransition (once, at half health), Enraged (phase II flag), Dying and Dead.
    /// Attacks: ground slam with travelling jumpable waves, locked-direction charge (wall or parry →
    /// stun), heavy jump to a marked spot with landing wave, defensive burst when crowded or
    /// pressured, and in phase II arcing organic orbs that leave a capped number of temporary acid
    /// puddles. Damage only happens inside each attack's active window; every attack is announced
    /// by a wind-up pose, a floor marker, light and sound. Selection uses distance, position,
    /// cooldowns and a repetition penalty — never the player's input. The Sentinel hunts the protagonist:
    /// during each wind-up its jump, orbs, slam and charge keep re-aiming at where the protagonist is
    /// going (the marker moves with it) and lock only for the last instant, so standing still or
    /// hiding on a ledge is never safe; in phase II it chains a slam into a follow-up.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrimsonSentinelBoss2D : MonoBehaviour, IBossPhases2D, IAnimatedEnemy2D, IStaggerable2D, IDamageModifier2D
    {
        // ------------------------------------------------------------------ tuning (seconds / units)
        private const float SlamTelegraph = .62f, ChargeTelegraph = .66f, JumpTelegraph = .5f, BurstTelegraph = .55f, OrbTelegraph = .6f;
        private const float ChargeSpeed = 10.5f, ChargeMaxTime = 1.25f;
        private const float JumpAirTime = .9f;
        private const float StunWall = 2.1f, StunParry = 1.6f, StunImmunity = 5f;
        private const int MaxPuddles = 4;
        private const float PuddleSeconds = 3.6f;

        private Rigidbody2D body;
        private CombatHealth2D health;
        private CharacterSwitcher2D switcher;
        private Transform visual;
        private Vector2 origin;
        private int facing = -1;
        private float stateTime, stateDuration;
        private float crowdTimer;
        private int recentHits;
        private float recentHitsTimer;
        private float stunImmuneUntil;
        private bool hitDone;
        private float attackTime;
        private Vector2 jumpTarget;
        private readonly float[] orbTargets = new float[5];
        private readonly TelegraphMarker2D[] orbMarkers = new TelegraphMarker2D[5];
        private int orbCount = 3;
        private float orbY;
        private TelegraphMarker2D aimMarker;      // jump landing / slam / charge lane marker that follows the aim
        private SentinelAttack2D comboNext = SentinelAttack2D.None;
        /// <summary>Last aim of the current attack's wind-up lock (tests/diagnostics).</summary>
        public const float AimLockSeconds = .18f;
        public int OrbCount => orbCount;
        private readonly Dictionary<SentinelAttack2D, float> cooldownUntil = new Dictionary<SentinelAttack2D, float>();
        private SentinelAttack2D last, beforeLast;
        // 2026-12-08 boss AI: the shell hardens against blows that do not come in an opening, close attacks that keep
        // missing make it step back (a lane for the charge and the jump), and phase II chains more pairs (each announced)
        private float shellHardUntil, outsideHitsTimer, retreatReadyAt, wallLessonUntil;
        private int outsideHits, missStreak;
        private bool retreating, inCombo, attackLanded;
        private SentinelAttack2D answerNext = SentinelAttack2D.None;
        private readonly Dictionary<SentinelAttack2D, int> misses = new Dictionary<SentinelAttack2D, int>();
        /// <summary>Damage it takes outside its recoveries and stuns (within 3 s) before the shell hardens.</summary>
        public const int FreeDamage = 2;
        public const float ShellSeconds = 2.5f;
        /// <summary>Tests and metrics.</summary>
        public int Combos { get; private set; }
        public int ShellDeflections { get; private set; }
        public int Retreats { get; private set; }
        public bool ShellHardened => Time.time < shellHardUntil;
        private bool introFull;
        private bool introDone;
        private bool phaseTransitionDone;
        private bool landed;
        private float approachTime;

        public BossState2D State { get; private set; } = BossState2D.Idle;
        public SentinelAttack2D Attack { get; private set; }
        /// <summary>Sub-moment of the current attack used by the animator ("windup", "active", "air", "land", "wall", "end").</summary>
        public string AttackStage { get; private set; } = string.Empty;
        public bool Engaged { get; set; }
        /// <summary>Test/debug: when false the boss waits instead of choosing attacks (ForceAttack still works).</summary>
        public bool AutoAttacks { get; set; } = true;
        public bool IsPhaseTwo { get; private set; }
        public bool Enraged => IsPhaseTwo;
        public bool IsTelegraphing => State == BossState2D.Telegraph;
        public bool Invulnerable => State == BossState2D.Intro || State == BossState2D.PhaseTransition || State == BossState2D.Dying || State == BossState2D.Dead;
        public bool IntroDone => introDone;
        public int Facing => facing;
        public float StateTime => stateTime;
        public int PhaseTransitions { get; private set; }
        public string DebugState => State == BossState2D.Stunned ? "Stunned" : $"{State}/{Attack}/{AttackStage}";
        public Vector2 JumpTarget => jumpTarget;
        public float ArenaMinX { get; set; } = float.NegativeInfinity;
        public float ArenaMaxX { get; set; } = float.PositiveInfinity;

        public event Action<BossState2D> StateEntered;
        public event Action<SentinelAttack2D, string> AttackMoment;   // telegraph, impact, wall, land, launch…
        public event Action PhaseTwoRevealed;
        public event Action DeathFinished;

        /// <summary>Animator contract (legacy name kept for tests/tools).</summary>
        public string AnimationState
        {
            get
            {
                switch (State)
                {
                    case BossState2D.Intro: return stateTime < .5f ? "detect" : "roar";
                    case BossState2D.Approach: return Enraged ? "walk_enraged" : "walk";
                    case BossState2D.Telegraph:
                        return Attack switch
                        {
                            SentinelAttack2D.Slam => "slam_windup",
                            SentinelAttack2D.Charge => "charge_windup",
                            SentinelAttack2D.Jump => "jump_windup",
                            SentinelAttack2D.Burst => "burst_windup",
                            SentinelAttack2D.Orbs => "shoot_windup",
                            _ => "idle"
                        };
                    case BossState2D.Attack:
                        return Attack switch
                        {
                            SentinelAttack2D.Slam => "slam",
                            SentinelAttack2D.Charge => AttackStage == "wall" ? "wall_hit" : "charge",
                            SentinelAttack2D.Jump => AttackStage == "land" ? "land" : body != null && body.linearVelocity.y > 0f ? "jump" : "fall",
                            SentinelAttack2D.Burst => "burst",
                            SentinelAttack2D.Orbs => "shoot",
                            _ => "idle"
                        };
                    case BossState2D.Recovery:
                        return Attack == SentinelAttack2D.Jump ? "land" : Attack == SentinelAttack2D.Charge && AttackStage == "wall" ? "wall_hit" : "recover";
                    case BossState2D.Stunned: return "stunned";
                    case BossState2D.PhaseTransition: return "phase";
                    case BossState2D.Dying: return "dying";
                    case BossState2D.Dead: return "dead";
                    default: return hurtFlash > 0f ? "hurt" : Enraged ? "idle_enraged" : "idle";
                }
            }
        }

        private float hurtFlash;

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
                // world-size hurtbox matching the body (not the blade tips) of the ~4.4 u concept-art
                // Sentinel (GDD v4.0: about 2.5x the protagonists), independent of the prefab's scale
                var s = transform.lossyScale;
                float sx = Mathf.Max(.01f, Mathf.Abs(s.x)), sy = Mathf.Max(.01f, Mathf.Abs(s.y));
                bool conceptArt = Resources.Load<Texture2D>(BossRigAnimator2D.ConceptArtPath) != null;
                float w = conceptArt ? 1.6f : 1.3f, h = conceptArt ? 3.3f : 2.75f;
                capsule.size = new Vector2(w / sx, h / sy);
                capsule.offset = new Vector2(0f, h * .5f / sy);
            }
            visual = transform.Find("Visual");
            // bodies never block each other: the protagonists cannot stop a charge by standing in
            // it and the boss cannot pin them; hits use explicit overlap checks
            foreach (var motor in FindObjectsByType<CharacterMotor2D>())
                foreach (var mine in GetComponents<Collider2D>())
                    foreach (var theirs in motor.GetComponents<Collider2D>())
                        Physics2D.IgnoreCollision(mine, theirs, true);
            // one-way membranes are the protagonists' refuges: the boss passes through them
            foreach (var c in FindObjectsByType<Collider2D>())
                if (c.usedByEffector)
                    foreach (var mine in GetComponents<Collider2D>()) Physics2D.IgnoreCollision(mine, c, true);
            health.Died += OnDied;
            health.Damaged += OnDamaged;
            var rigAnimator = BossRigAnimator2D.Attach(this);
            if (rigAnimator == null) EnemyAnimator2D.Attach(gameObject, this, "boss");   // fallback when rig data is missing
            BossAudio2D.Ensure();
            Enter(BossState2D.Idle, 0f);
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

        /// <summary>Starts the presentation: full (first time) or a short roar (retries).</summary>
        public void BeginIntro(bool full)
        {
            if (introDone || State == BossState2D.Dying || State == BossState2D.Dead) return;
            introFull = full;
            FaceTarget();
            Enter(BossState2D.Intro, full ? 2.3f : 1.1f);
            BossAudio2D.Play(BossCue2D.SentinelRoar, .2f + (full ? .45f : .05f));
        }

        /// <summary>Test/debug hook: starts a specific attack now (faces the target first).</summary>
        public void ForceAttack(SentinelAttack2D attack)
        {
            if (Invulnerable || State == BossState2D.Stunned || attack == SentinelAttack2D.None) return;
            introDone = true;
            comboNext = SentinelAttack2D.None;
            cooldownUntil.Remove(attack);
            FaceTarget();
            StartTelegraph(attack);
        }

        public void EnterPhaseTwo()
        {
            if (phaseTransitionDone || State == BossState2D.Dying || State == BossState2D.Dead) return;
            phaseTransitionDone = true;
            PhaseTransitions++;
            IsPhaseTwo = true;   // phase II has begun; the reveal happens during the transformation
            ClearHazards();
            body.linearVelocity = new Vector2(0f, Mathf.Min(0f, body.linearVelocity.y));
            Attack = SentinelAttack2D.None;
            Enter(BossState2D.PhaseTransition, 2.1f);
            BossAudio2D.Play(BossCue2D.PhaseShift);
        }

        public void ResetEncounter()
        {
            IsPhaseTwo = false;
            phaseTransitionDone = false;
            introDone = false;
            Engaged = false;
            Attack = SentinelAttack2D.None;
            cooldownUntil.Clear();
            last = beforeLast = comboNext = answerNext = SentinelAttack2D.None;
            misses.Clear();
            missStreak = outsideHits = 0;
            shellHardUntil = outsideHitsTimer = retreatReadyAt = wallLessonUntil = 0f;
            retreating = inCombo = attackLanded = false;
            ClearHazards();
            SetOrigin(origin);
            Enter(BossState2D.Idle, 0f);
            GetComponent<BossRigAnimator2D>()?.SetPhaseTwo(false, false);
            BossAudio2D.SetCombatMusic(0);
        }

        public void Stagger(float seconds)
        {
            // A parry only stuns at the moments where the boss is committed and exposed.
            bool parryable = (State == BossState2D.Attack && Attack == SentinelAttack2D.Charge && AttackStage == "active")
                             || (State == BossState2D.Telegraph && (Attack == SentinelAttack2D.Slam || Attack == SentinelAttack2D.Charge) && stateTime > stateDuration * .5f);
            if (!parryable) return;
            if (Time.time < stunImmuneUntil)
            {
                // immune: the parry still deflects, the boss only recoils (no stun-lock)
                AttackMoment?.Invoke(Attack, "parry_deflect");
                EndAttack(.5f);
                return;
            }
            AttackMoment?.Invoke(Attack, "parry");
            BossVfx2D.Sparks((Vector2)transform.position + new Vector2(facing * .8f, 1.4f), new Color(.75f, 1f, 1f), 14);
            BossAudio2D.Play(BossCue2D.Parry);
            EnterStun(Mathf.Max(StunParry, seconds));
        }

        public int ModifyIncomingDamage(int amount, in Gameplay.DamageContext2D context)
        {
            if (Invulnerable) return 0;
            if (State == BossState2D.Stunned) amount = Mathf.CeilToInt(amount * 1.5f);   // clear punish window
            bool opening = State == BossState2D.Recovery || State == BossState2D.Stunned;
            if (!opening && context.SourceTeam == CombatTeam2D.Protagonists && amount > 0)
            {
                // blows that come outside its openings: a couple land, then the shell hardens for a moment (sparks and a
                // clang) and it answers the protagonist at its side — attacking without reading stops paying
                if (Time.time < shellHardUntil)
                {
                    ShellDeflections++;
                    BossVfx2D.Sparks((Vector2)transform.position + new Vector2(facing * .6f, 1.6f), new Color(1f, .85f, .6f), 8);
                    BossAudio2D.Play(BossCue2D.Parry);
                    AttackMoment?.Invoke(Attack, "shell");
                    return 0;
                }
                outsideHitsTimer = 3f;
                outsideHits += amount;
                if (outsideHits >= FreeDamage)
                {
                    outsideHits = 0;
                    shellHardUntil = Time.time + ShellSeconds;
                    BossVfx2D.Ring((Vector2)transform.position + Vector2.up * 1.6f, new Color(1f, .7f, .5f, .8f), 3.2f, .3f, true);
                    answerNext = Ready(SentinelAttack2D.Burst) ? SentinelAttack2D.Burst : SentinelAttack2D.Slam;
                }
            }
            // GDD v4.0 §11.2: the AI companion helps in safe windows but never wins the fight on its own —
            // damage from the inactive protagonist cannot take the Sentinel's last point of health.
            var attacker = context.Source != null ? context.Source.GetComponentInParent<CharacterMotor2D>() : null;
            if (attacker != null && switcher != null && attacker != switcher.ActiveCharacter && TryGetComponent(out CombatHealth2D health))
                amount = Mathf.Min(amount, Mathf.Max(0, health.CurrentHealth - 1));
            return amount;
        }

        // ------------------------------------------------------------------ target helpers
        private CharacterMotor2D Target
        {
            get
            {
                var t = switcher != null ? switcher.ActiveCharacter : null;
                if (t != null && t.TryGetComponent(out CombatHealth2D h) && h.IsDead) return null;
                return t;
            }
        }

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[6];

        private bool Grounded
        {
            get
            {
                var filter = new ContactFilter2D { useTriggers = false };
                filter.SetLayerMask(1 << 8);
                int n = Physics2D.Raycast((Vector2)transform.position + Vector2.up * .1f, Vector2.down, filter, groundHits, .25f);
                for (int i = 0; i < n; i++) if (groundHits[i].collider != null && !groundHits[i].collider.usedByEffector) return true;
                return false;
            }
        }

        private void FaceTarget()
        {
            var t = Target;
            if (t != null) Face(t.transform.position.x - transform.position.x);
        }

        private void Face(float dx)
        {
            if (Mathf.Abs(dx) < .05f) return;
            facing = dx > 0f ? 1 : -1;
            if (visual != null)
            {
                var s = visual.localScale;
                visual.localScale = new Vector3(Mathf.Abs(s.x) * facing, s.y, s.z);
            }
        }

        private readonly Queue<string> history = new Queue<string>();
        /// <summary>Diagnostics: the last state transitions with their cause.</summary>
        public string History => string.Join(" > ", history);

        private void Enter(BossState2D next, float duration)
        {
            history.Enqueue($"{next}:{Attack}@{Time.time:0.00}{(Engaged ? "" : "(!eng)")}");
            while (history.Count > 14) history.Dequeue();
            State = next;
            stateTime = 0f;
            stateDuration = duration;
            StateEntered?.Invoke(next);
        }

        // ------------------------------------------------------------------ main loop
        private void FixedUpdate()
        {
            if (health == null || body == null) return;
            float dt = Time.fixedDeltaTime;
            stateTime += dt;
            hurtFlash = Mathf.Max(0f, hurtFlash - dt);
            recentHitsTimer -= dt;
            if (recentHitsTimer <= 0f) recentHits = 0;
            outsideHitsTimer -= dt;
            if (outsideHitsTimer <= 0f) outsideHits = 0;
            var target = Target;
            float dx = target != null ? target.transform.position.x - transform.position.x : 0f;
            float dist = Mathf.Abs(dx);
            crowdTimer = target != null && dist < 2.2f && Engaged ? crowdTimer + dt : Mathf.Max(0f, crowdTimer - dt * 2f);
            bool done = stateDuration > 0f && stateTime >= stateDuration;

            switch (State)
            {
                case BossState2D.Dead:
                case BossState2D.Dying:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (State == BossState2D.Dying && done) FinishDeath();
                    return;
                case BossState2D.Intro:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (introFull && stateTime > .55f && stateTime - dt <= .55f) AttackMoment?.Invoke(SentinelAttack2D.None, "roar");
                    if (!introFull && stateTime > .2f && stateTime - dt <= .2f) AttackMoment?.Invoke(SentinelAttack2D.None, "roar");
                    if (done) { introDone = true; Enter(BossState2D.Idle, .4f); }
                    return;
                case BossState2D.PhaseTransition:
                    UpdatePhaseTransition(dt);
                    return;
            }

            if (!Engaged || target == null)
            {
                if (State != BossState2D.Stunned) { body.linearVelocity = new Vector2(0f, body.linearVelocity.y); if (State != BossState2D.Idle) Enter(BossState2D.Idle, 0f); }
                return;
            }
            if (!introDone) { BeginIntro(!Core.GameSession.HasFlag(BossArena2D.IntroSeenFlag)); return; }

            switch (State)
            {
                case BossState2D.Idle:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (stateTime > .15f) Face(dx);
                    if (done || stateDuration <= 0f) Enter(BossState2D.Evaluate, 0f);
                    break;
                case BossState2D.Evaluate:
                    Evaluate(target, dx, dist);
                    break;
                case BossState2D.Approach:
                    Face(dx);
                    approachTime += dt;
                    float speed = Enraged ? 3.3f : 2.6f;
                    if (retreating)
                    {
                        // a heavy step back, still facing the protagonist: it makes room for the charge or the jump
                        body.linearVelocity = new Vector2(-facing * speed, body.linearVelocity.y);
                        if (approachTime > .75f || dist > 5.2f || OutsideArena(-facing)) { retreating = false; Enter(BossState2D.Evaluate, 0f); }
                        break;
                    }
                    body.linearVelocity = new Vector2(facing * speed, body.linearVelocity.y);
                    if (StepTimer(ref stepTimer, Enraged ? .4f : .55f, dt)) { BossAudio2D.Play(BossCue2D.Step); BossVfx2D.Dust((Vector2)transform.position + new Vector2(-facing * .3f, .05f), 3, .6f); BossCamera2D.Shake(.05f, .12f); }
                    if (dist < 2.6f || approachTime > 1.4f || OutsideArena(facing)) Enter(BossState2D.Evaluate, 0f);
                    break;
                case BossState2D.Telegraph:
                    UpdateTelegraph(target, dx, done);
                    break;
                case BossState2D.Attack:
                    attackTime += dt;
                    UpdateAttack(target, dt);
                    break;
                case BossState2D.Recovery:
                    body.linearVelocity = new Vector2(body.linearVelocity.x * .85f, body.linearVelocity.y);
                    if (done) Enter(BossState2D.Idle, Enraged ? .12f : .25f);
                    break;
                case BossState2D.Stunned:
                    body.linearVelocity = new Vector2(body.linearVelocity.x * .9f, body.linearVelocity.y);
                    if (done)
                    {
                        stunImmuneUntil = Time.time + StunImmunity;
                        Attack = SentinelAttack2D.None;
                        Enter(BossState2D.Recovery, .45f);
                    }
                    break;
            }
        }

        private float stepTimer;
        private static bool StepTimer(ref float timer, float period, float dt)
        {
            timer -= dt;
            if (timer > 0f) return false;
            timer = period;
            return true;
        }

        private bool OutsideArena(int dir)
        {
            float x = transform.position.x + dir * 1.2f;
            return x < ArenaMinX + .8f || x > ArenaMaxX - .8f;
        }

        // ------------------------------------------------------------------ attack selection
        private bool Ready(SentinelAttack2D a) => !cooldownUntil.TryGetValue(a, out float t) || Time.time >= t;

        private void Evaluate(CharacterMotor2D target, float dx, float dist)
        {
            Face(dx);
            if (!AutoAttacks) { Enter(BossState2D.Idle, .3f); return; }
            float dy = target.transform.position.y - transform.position.y;
            // phase II combo: a slam is followed at once by the chained attack (still telegraphed)
            if (comboNext != SentinelAttack2D.None)
            {
                var next = comboNext;
                comboNext = SentinelAttack2D.None;
                if (Ready(next) && !inCombo) { inCombo = true; Combos++; StartTelegraph(next); return; }
            }
            inCombo = false;
            // the hardened shell answers the protagonist still at its side (announced like any attack)
            if (answerNext != SentinelAttack2D.None)
            {
                var answer = answerNext;
                answerNext = SentinelAttack2D.None;
                if (Ready(answer) && dist < 3.4f) { StartTelegraph(answer); return; }
            }
            // two close attacks in a row found nothing: step back and open a lane (not more often than every 6 s)
            if (missStreak >= 2 && dist < 3.1f && Time.time >= retreatReadyAt && !OutsideArena(-facing))
            {
                missStreak = 0;
                retreatReadyAt = Time.time + 6f;
                retreating = true;
                Retreats++;
                approachTime = 0f;
                Enter(BossState2D.Approach, 0f);
                return;
            }
            // reactive rule first: crowded or pressured → defensive burst (announced)
            if (Ready(SentinelAttack2D.Burst) && (crowdTimer > 1.3f || recentHits >= 4))
            {
                StartTelegraph(SentinelAttack2D.Burst);
                return;
            }
            var scores = new List<(SentinelAttack2D attack, float score)>();
            void Consider(SentinelAttack2D a, float s)
            {
                if (!Ready(a) || s <= 0f) return;
                if (a == last) s -= 1.4f;
                if (a == last && a == beforeLast) s -= 3f;
                if (misses.TryGetValue(a, out int m) && m >= 2) s *= .6f;   // it keeps missing: less of it
                if (s > 0f) scores.Add((a, s));
            }
            Consider(SentinelAttack2D.Slam, dist < 3.1f ? 3.2f : 0f);
            float lane = LaneLength(facing);
            // after crashing into a wall it only charges down a long lane for a while (the lesson is not repeated at once)
            float laneNeeded = Time.time < wallLessonUntil ? 7f : 3.5f;
            Consider(SentinelAttack2D.Charge, dist >= 3.4f && dist <= 11.5f && Mathf.Abs(dy) < 1.3f && lane > laneNeeded ? 2.4f + (dist > 6f ? 1f : 0f) : 0f);
            Consider(SentinelAttack2D.Jump, dist >= 2.4f || dy > 1f ? 2f + (dy > 1f ? 1.6f : 0f) : 0f);
            // orbs answer a protagonist out of reach on a ledge in any phase, and pressure at range in phase II
            Consider(SentinelAttack2D.Orbs, dy > 1.3f ? 3.4f : Enraged && dist >= 3f ? 2.3f : 0f);
            // a protagonist up on a ledge right beside it: the burst reaches the ledge, the slam does not
            Consider(SentinelAttack2D.Burst, dy > 1.3f && dist < 3f ? 3.2f : 0f);
            // the slam keeps missing a protagonist at its side: the burst covers every side
            Consider(SentinelAttack2D.Burst, dist < 2.6f && misses.TryGetValue(SentinelAttack2D.Slam, out int sm) && sm >= 2 ? 2.6f : 0f);
            if (scores.Count == 0)
            {
                if (dist > 2.6f && !OutsideArena(facing)) { approachTime = 0f; Enter(BossState2D.Approach, 0f); }
                else Enter(BossState2D.Idle, .3f);
                return;
            }
            float total = 0f;
            foreach (var s in scores) total += s.score * s.score;
            float roll = UnityEngine.Random.value * total;
            foreach (var s in scores)
            {
                roll -= s.score * s.score;
                if (roll <= 0f) { StartTelegraph(s.attack); return; }
            }
            StartTelegraph(scores[scores.Count - 1].attack);
        }

        private float LaneLength(int dir)
        {
            float edge = dir > 0 ? ArenaMaxX : ArenaMinX;
            return Mathf.Abs(edge - transform.position.x);
        }

        private float TelegraphFor(SentinelAttack2D a)
        {
            float t = a switch
            {
                SentinelAttack2D.Slam => SlamTelegraph,
                SentinelAttack2D.Charge => ChargeTelegraph,
                SentinelAttack2D.Jump => JumpTelegraph,
                SentinelAttack2D.Burst => BurstTelegraph,
                SentinelAttack2D.Orbs => OrbTelegraph,
                _ => .5f
            };
            return Enraged ? Mathf.Max(.42f, t * .85f) : t;   // faster in phase II, never unreadable
        }

        private void StartTelegraph(SentinelAttack2D a)
        {
            beforeLast = last;
            last = a;
            Attack = a;
            AttackStage = "windup";
            hitDone = false;
            attackLanded = false;
            float duration = TelegraphFor(a);
            var target = Target;
            float groundY = transform.position.y + .05f;
            switch (a)
            {
                case SentinelAttack2D.Slam:
                    aimMarker = TelegraphMarker2D.Zone(new Vector2(transform.position.x + facing * 1.5f, groundY), 3.2f, duration, new Color(1f, .3f, .32f, .55f));
                    BossAudio2D.Play(BossCue2D.Windup);
                    break;
                case SentinelAttack2D.Charge:
                {
                    float length = Mathf.Min(LaneLength(facing), ChargeSpeed * ChargeMaxTime);
                    aimMarker = TelegraphMarker2D.Zone(new Vector2(transform.position.x + facing * length * .5f, groundY), length, duration + .3f, new Color(1f, .45f, .3f, .45f));
                    BossAudio2D.Play(BossCue2D.Growl);
                    break;
                }
                case SentinelAttack2D.Jump:
                {
                    float tx = target != null ? PredictX(target, duration * .5f, 1.4f) : transform.position.x;
                    jumpTarget = new Vector2(tx, groundY);
                    aimMarker = TelegraphMarker2D.Zone(jumpTarget, 3.6f, duration + JumpAirTime, new Color(1f, .3f, .32f, .55f));
                    BossAudio2D.Play(BossCue2D.Windup);
                    break;
                }
                case SentinelAttack2D.Burst:
                    TelegraphMarker2D.Zone(new Vector2(transform.position.x, groundY), 5.6f, duration, new Color(1f, .25f, .25f, .5f));
                    BossVfx2D.Ring((Vector2)transform.position + Vector2.up * 1.3f, new Color(1f, .35f, .35f, .55f), 5.4f, duration, true);
                    BossAudio2D.Play(BossCue2D.Charge);
                    break;
                case SentinelAttack2D.Orbs:
                {
                    // three orbs (five in phase II) bracket where the protagonist is heading, on the floor it stands on
                    orbCount = Enraged ? 5 : 3;
                    float tx = target != null ? PredictX(target, duration + 1.15f, .8f) : transform.position.x + facing * 4f;
                    orbY = target != null ? Mathf.Max(groundY, target.transform.position.y + .05f) : groundY;
                    AimOrbs(tx);
                    for (int i = 0; i < orbCount; i++)
                        orbMarkers[i] = TelegraphMarker2D.Zone(new Vector2(orbTargets[i], orbY), 1.3f, duration + 1.15f, new Color(.7f, 1f, .45f, .5f));
                    BossAudio2D.Play(BossCue2D.Charge);
                    break;
                }
            }
            AttackMoment?.Invoke(a, "telegraph");
            Enter(BossState2D.Telegraph, duration);
        }

        private float PredictX(CharacterMotor2D target, float seconds, float margin)
        {
            float vx = Mathf.Clamp(target.Velocity.x, -7f, 7f);
            float x = target.transform.position.x + vx * seconds * .7f;
            return Mathf.Clamp(x, ArenaMinX + margin, ArenaMaxX - margin);
        }

        private void AimOrbs(float centre)
        {
            float spacing = orbCount > 3 ? 1.7f : 1.9f;
            for (int i = 0; i < orbCount; i++)
                orbTargets[i] = Mathf.Clamp(centre + (i - (orbCount - 1) * .5f) * spacing, ArenaMinX + .8f, ArenaMaxX - .8f);
        }

        /// <summary>
        /// The wind-up keeps tracking the protagonist (the marker moves with the aim) and locks for the last
        /// <see cref="AimLockSeconds"/>: readable, but never a fixed spot to stand beside.
        /// </summary>
        private void TrackDuringTelegraph(CharacterMotor2D target, float dx)
        {
            if (target == null) return;
            float left = stateDuration - stateTime;
            if (left <= AimLockSeconds) return;
            float dt = Time.fixedDeltaTime;
            switch (Attack)
            {
                case SentinelAttack2D.Jump:
                    jumpTarget.x = Mathf.MoveTowards(jumpTarget.x, PredictX(target, left + JumpAirTime * .5f, 1.4f), 11f * dt);
                    if (aimMarker != null) aimMarker.transform.position = new Vector3(jumpTarget.x, aimMarker.transform.position.y, 0f);
                    break;
                case SentinelAttack2D.Orbs:
                {
                    float centre = Mathf.Lerp(orbTargets[(orbCount - 1) / 2], PredictX(target, left + 1.15f, .8f), 6f * dt);
                    orbY = Mathf.Lerp(orbY, Mathf.Max(transform.position.y + .05f, target.transform.position.y + .05f), 6f * dt);
                    AimOrbs(centre);
                    for (int i = 0; i < orbCount; i++)
                        if (orbMarkers[i] != null) orbMarkers[i].transform.position = new Vector3(orbTargets[i], orbY + .12f, 0f);
                    break;
                }
                case SentinelAttack2D.Slam:
                case SentinelAttack2D.Charge:
                    // the protagonist slipped behind it early in the wind-up: it turns (and its marker with it)
                    if (stateTime < stateDuration * .55f && Mathf.Abs(dx) > .6f && Mathf.Sign(dx) != facing)
                    {
                        Face(dx);
                        if (aimMarker != null)
                        {
                            var p = aimMarker.transform.position;
                            float off = p.x - transform.position.x;
                            aimMarker.transform.position = new Vector3(transform.position.x - off, p.y, 0f);
                            if (Attack == SentinelAttack2D.Charge)
                            {
                                float length = Mathf.Min(LaneLength(facing), ChargeSpeed * ChargeMaxTime);
                                aimMarker.transform.position = new Vector3(transform.position.x + facing * length * .5f, p.y, 0f);
                            }
                        }
                    }
                    break;
            }
        }

        private void UpdateTelegraph(CharacterMotor2D target, float dx, bool done)
        {
            TrackDuringTelegraph(target, dx);
            switch (Attack)
            {
                case SentinelAttack2D.Charge:
                    body.linearVelocity = new Vector2(-facing * .5f, body.linearVelocity.y);
                    if (StepTimer(ref stepTimer, .12f, Time.fixedDeltaTime)) BossVfx2D.Dust((Vector2)transform.position + new Vector2(-facing * .6f, .05f), 2, .5f);
                    break;
                default:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    break;
            }
            if (!done) return;
            attackTime = 0f;
            AttackStage = "active";
            Enter(BossState2D.Attack, 0f);
            switch (Attack)
            {
                case SentinelAttack2D.Slam: DoSlamImpact(); break;
                case SentinelAttack2D.Charge: BossAudio2D.Play(BossCue2D.SentinelRoar, .1f); break;
                case SentinelAttack2D.Jump: Launch(); break;
                case SentinelAttack2D.Burst: DoBurst(); break;
                case SentinelAttack2D.Orbs: for (int i = 0; i < orbCount; i++) LaunchOrb(orbTargets[i], i * .06f); BossAudio2D.Play(BossCue2D.Orb); break;
            }
        }

        private void UpdateAttack(CharacterMotor2D target, float dt)
        {
            switch (Attack)
            {
                case SentinelAttack2D.Slam:
                case SentinelAttack2D.Burst:
                case SentinelAttack2D.Orbs:
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    if (attackTime >= .42f)
                    {
                        // phase II: half of the slams chain straight into a jump or a charge (each still announced)
                        if (Attack == SentinelAttack2D.Slam && Enraged && UnityEngine.Random.value < .5f)
                        {
                            comboNext = UnityEngine.Random.value < .5f ? SentinelAttack2D.Jump : SentinelAttack2D.Charge;
                            EndAttack(.32f);
                        }
                        else EndAttack(Attack == SentinelAttack2D.Slam ? (Enraged ? .6f : .8f) : .65f);
                    }
                    break;
                case SentinelAttack2D.Charge:
                    if (AttackStage == "wall") return;
                    body.linearVelocity = new Vector2(facing * ChargeSpeed, body.linearVelocity.y);
                    if (StepTimer(ref stepTimer, .07f, dt)) BossVfx2D.Debris((Vector2)transform.position + new Vector2(-facing * .4f, .1f), -facing, 3);
                    if (!hitDone && target != null && OverlapsTarget(target, new Vector2(facing * .5f, 1.2f), new Vector2(1.6f, 2.4f)))
                    {
                        hitDone = true;
                        Damage(target, 1, new Vector2(facing * 6f, 3.5f));
                    }
                    DamageCompanionIn(new Vector2(facing * .5f, 1.2f), new Vector2(1.6f, 2.4f), 1, new Vector2(facing * 6f, 3.5f));
                    // phase II: the protagonist already went over it and the wall is close — it digs in and skids instead
                    if (Enraged && target != null && Mathf.Sign(target.transform.position.x - transform.position.x) != facing && LaneLength(facing) < 2.6f)
                    {
                        AttackStage = "end";
                        AttackMoment?.Invoke(Attack, "brake");
                        EndAttack(.9f);
                        break;
                    }
                    if (WallAhead(out Vector2 wall))
                    {
                        AttackStage = "wall";
                        body.linearVelocity = new Vector2(-facing * 2.2f, 3f);
                        BossVfx2D.Shards(wall + Vector2.up * 1.2f, -facing, 16);
                        BossVfx2D.Sparks(wall + Vector2.up * 1.2f, new Color(1f, .85f, .6f), 12);
                        BossCamera2D.Shake(.35f, .35f);
                        BossAudio2D.Play(BossCue2D.WallImpact);
                        AttackMoment?.Invoke(Attack, "wall");
                        wallLessonUntil = Time.time + 15f;
                        EnterStun(StunWall);
                    }
                    else if (attackTime >= ChargeMaxTime)
                    {
                        AttackStage = "end";
                        EndAttack(.9f);   // missed charge: long skid, clear opening
                    }
                    break;
                case SentinelAttack2D.Jump:
                    if (attackTime > .12f && Grounded && body.linearVelocity.y <= .01f && !landed)
                    {
                        landed = true;
                        AttackStage = "land";
                        body.linearVelocity = Vector2.zero;
                        Vector2 p = transform.position;
                        if (target != null && OverlapsTarget(target, new Vector2(0f, .8f), new Vector2(2.6f, 1.8f)))
                            Damage(target, 1, new Vector2(Mathf.Sign(target.transform.position.x - p.x) * 5f, 4f));
                        DamageCompanionIn(new Vector2(0f, .8f), new Vector2(2.6f, 1.8f), 1, new Vector2(0f, 4f));
                        GroundWave2D.Spawn(this, p, 1, Enraged ? 4.5f : 3.6f);
                        GroundWave2D.Spawn(this, p, -1, Enraged ? 4.5f : 3.6f);
                        BossVfx2D.Dust(p, 14, 1.6f);
                        BossCamera2D.Shake(.4f, .3f);
                        BossAudio2D.Play(BossCue2D.Impact);
                        AttackMoment?.Invoke(Attack, "land");
                        if (Enraged && CountPuddles() < MaxPuddles - 1) { SpawnPuddle(p + Vector2.right * 2.2f); SpawnPuddle(p + Vector2.left * 2.2f); }
                        EndAttack(Enraged ? .7f : .9f);   // heavy landing: punish window
                    }
                    else if (attackTime > 3f) EndAttack(.5f);   // safety: never stuck airborne
                    break;
            }
        }

        private void EndAttack(float recovery)
        {
            if (Attack == SentinelAttack2D.Slam || Attack == SentinelAttack2D.Charge || Attack == SentinelAttack2D.Jump)
            {
                misses[Attack] = attackLanded ? 0 : (misses.TryGetValue(Attack, out int m) ? m + 1 : 1);
                missStreak = attackLanded ? 0 : missStreak + 1;
            }
            // phase II pairs (each still announced, never longer than two): orbs that pinned a protagonist on a ledge
            // are followed by the jump; a charge that slid past a protagonist close behind it turns into a slam
            var target = Target;
            if (Enraged && !inCombo && comboNext == SentinelAttack2D.None && target != null)
            {
                float tdx = Mathf.Abs(target.transform.position.x - transform.position.x);
                float tdy = target.transform.position.y - transform.position.y;
                if (Attack == SentinelAttack2D.Orbs && tdy > 1.3f && Ready(SentinelAttack2D.Jump)) { comboNext = SentinelAttack2D.Jump; recovery = Mathf.Min(recovery, .4f); }
                else if (Attack == SentinelAttack2D.Charge && AttackStage == "end" && !attackLanded && tdx < 3.2f) { comboNext = SentinelAttack2D.Slam; recovery = Mathf.Min(recovery, .45f); }
            }
            cooldownUntil[Attack] = Time.time + Attack switch
            {
                SentinelAttack2D.Slam => 1.8f,
                SentinelAttack2D.Charge => 4.2f,
                SentinelAttack2D.Jump => 3.8f,
                SentinelAttack2D.Burst => 7f,
                SentinelAttack2D.Orbs => 5f,
                _ => 1f
            } * (Enraged ? .65f : .85f);
            if (Attack == SentinelAttack2D.Burst) { crowdTimer = 0f; recentHits = 0; }
            Enter(BossState2D.Recovery, recovery);
        }

        private void EnterStun(float seconds)
        {
            cooldownUntil[SentinelAttack2D.Charge] = Time.time + 4.2f;
            Enter(BossState2D.Stunned, seconds);
            BossAudio2D.Play(BossCue2D.Stun);
        }

        // ------------------------------------------------------------------ attack bodies
        private void DoSlamImpact()
        {
            var target = Target;
            Vector2 impact = (Vector2)transform.position + new Vector2(facing * 1.5f, .05f);
            if (target != null && OverlapsTarget(target, new Vector2(facing * 1.5f, .8f), new Vector2(2.8f, 1.7f)))
                Damage(target, 1, new Vector2(facing * 4f, 4f));
            DamageCompanionIn(new Vector2(facing * 1.5f, .8f), new Vector2(2.8f, 1.7f), 1, new Vector2(facing * 4f, 4f));
            GroundWave2D.Spawn(this, impact, facing, Enraged ? 7.5f : 6.2f);
            GroundWave2D.Spawn(this, impact, -facing, Enraged ? 4f : 2.6f);
            BossVfx2D.Dust(impact, 12, 1.3f);
            BossVfx2D.Shards(impact + Vector2.up * .2f, facing, 8);
            BossCamera2D.Shake(.3f, .28f);
            BossAudio2D.Play(BossCue2D.Impact);
            AttackMoment?.Invoke(SentinelAttack2D.Slam, "impact");
        }

        private void Launch()
        {
            landed = false;
            float g = Mathf.Abs(Physics2D.gravity.y) * body.gravityScale;
            float vx = (jumpTarget.x - transform.position.x) / JumpAirTime;
            float vy = .5f * g * JumpAirTime;
            Face(vx);
            body.linearVelocity = new Vector2(vx, vy);
            BossVfx2D.Dust(transform.position, 8, 1f);
            BossAudio2D.Play(BossCue2D.Swoosh);
            AttackStage = "air";
            AttackMoment?.Invoke(SentinelAttack2D.Jump, "launch");
        }

        private void DoBurst()
        {
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.2f;
            BossVfx2D.Ring(c, new Color(1f, .4f, .38f, .95f), 6f, .35f, false);
            BossVfx2D.Shards(c, 0, 18);
            BossCamera2D.Shake(.3f, .25f);
            BossAudio2D.Play(BossCue2D.Burst);
            var target = Target;
            if (target != null)
            {
                Vector2 d = (Vector2)target.transform.position + Vector2.up * .7f - c;
                if (d.magnitude <= 2.9f) Damage(target, 1, new Vector2(Mathf.Sign(d.x == 0f ? facing : d.x) * 7f, 4f));
            }
            var mate = ProtagonistBodies2D.ExposedCompanion();
            if (mate != null && Time.time >= companionHitAt + .9f)
            {
                Vector2 dm = (Vector2)mate.transform.position + Vector2.up * .7f - c;
                if (dm.magnitude <= 2.9f && mate.TryGetComponent(out CombatHealth2D mh)
                    && mh.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(dm.x == 0f ? facing : dm.x) * 7f, 4f), this))
                    companionHitAt = Time.time;
            }
            AttackMoment?.Invoke(SentinelAttack2D.Burst, "impact");
        }

        private void UpdatePhaseTransition(float dt)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            if (stateTime > .4f && stateTime - dt <= .4f) BossCamera2D.Shake(.18f, .9f);
            if (stateTime > 1.0f && stateTime - dt <= 1.0f)
            {
                Vector2 c = (Vector2)transform.position + Vector2.up * 1.6f;
                BossVfx2D.Shards(c, 0, 28);
                BossVfx2D.Ring(c, new Color(1f, .55f, .45f, 1f), 7f, .5f, false);
                BossCamera2D.Shake(.5f, .45f);
                BossAudio2D.Play(BossCue2D.SentinelRoar, .35f);
                BossAudio2D.SetCombatMusic(2);
                GetComponent<BossRigAnimator2D>()?.SetPhaseTwo(true, true);
                PhaseTwoRevealed?.Invoke();
                // push the protagonists back (no damage): space to breathe after the reveal
                var target = Target;
                if (target != null && target.TryGetComponent(out Rigidbody2D rb))
                {
                    float side = Mathf.Sign(target.transform.position.x - transform.position.x);
                    if (Mathf.Abs(target.transform.position.x - transform.position.x) < 4f) rb.linearVelocity = new Vector2(side * 7f, 4f);
                }
            }
            if (stateTime >= stateDuration) Enter(BossState2D.Idle, .5f);
        }

        // ------------------------------------------------------------------ hits
        private bool OverlapsTarget(CharacterMotor2D target, Vector2 offset, Vector2 size)
        {
            var col = target.GetComponent<Collider2D>();
            Bounds b = col != null ? col.bounds : new Bounds(target.transform.position + Vector3.up * .7f, new Vector3(.7f, 1.4f, 1f));
            Vector2 c = (Vector2)transform.position + offset;
            return Mathf.Abs(b.center.x - c.x) <= (b.extents.x + size.x * .5f) && Mathf.Abs(b.center.y - c.y) <= (b.extents.y + size.y * .5f);
        }

        // the companion standing in a blow is hurt too (ProtagonistBodies2D); never counted as the attack landing on the
        // player, so the boss's own reading of the fight is unchanged; one hit per blow (≥ 0.9 s apart)
        private float companionHitAt = -10f;

        private void DamageCompanionIn(Vector2 offset, Vector2 size, int amount, Vector2 knockback)
        {
            var c = ProtagonistBodies2D.ExposedCompanion();
            if (c == null || Time.time < companionHitAt + .9f || !OverlapsTarget(c, offset, size)) return;
            if (c.TryGetComponent(out CombatHealth2D h) && h.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this)) companionHitAt = Time.time;
        }

        private void Damage(CharacterMotor2D target, int amount, Vector2 knockback)
        {
            if (target != null && target.TryGetComponent(out CombatHealth2D h) && h.ApplyDamage(amount, CombatTeam2D.Hostile, knockback, this))
                attackLanded = true;
        }

        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[8];

        /// <summary>Any solid static collider (arena gate, boundary) in front of the charge.</summary>
        private bool WallAhead(out Vector2 point)
        {
            point = default;
            int n = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 1f, Vector2.right * facing, ContactFilter2D.noFilter, wallHits, .95f);
            for (int i = 0; i < n; i++)
            {
                var c = wallHits[i].collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform) || c.usedByEffector) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue;
                point = wallHits[i].point;
                return true;
            }
            float x = transform.position.x + facing * .9f;
            if (x <= ArenaMinX || x >= ArenaMaxX) { point = new Vector2(x, transform.position.y); return true; }
            return false;
        }

        // ------------------------------------------------------------------ orbs & puddles
        private void LaunchOrb(float targetX, float delay)
        {
            var go = new GameObject("Crimson Sentinel orb");
            go.transform.position = transform.position + new Vector3(facing * .6f, 2.3f, 0f);
            var orb = go.AddComponent<BossOrb2D>();
            orb.Launch(this, new Vector2(targetX, Attack == SentinelAttack2D.Orbs ? orbY : transform.position.y), 1.15f - delay);
        }

        internal int CountPuddles()
        {
            int n = 0;
            foreach (var p in FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) n++;
            return n;
        }

        internal void SpawnPuddle(Vector2 position)
        {
            if (CountPuddles() >= MaxPuddles) return;   // never flood the arena
            var hit = Physics2D.Raycast(position + Vector2.up * 1.5f, Vector2.down, 4f, 1 << 8);
            if (hit.collider == null) return;
            AcidPuddle2D.Create(new Vector2(position.x, hit.point.y), PuddleSeconds);
            BossAudio2D.Play(BossCue2D.Hiss);
        }

        private void ClearHazards()
        {
            foreach (var p in FindObjectsByType<AcidPuddle2D>()) if (!p.Permanent) Destroy(p.gameObject);
            foreach (var o in FindObjectsByType<BossOrb2D>()) Destroy(o.gameObject);
            foreach (var w in FindObjectsByType<GroundWave2D>()) Destroy(w.gameObject);
            foreach (var m in FindObjectsByType<TelegraphMarker2D>()) Destroy(m.gameObject);
        }

        // ------------------------------------------------------------------ damage reactions & death
        private void OnDamaged(CombatHealth2D h, int amount, Gameplay.DamageContext2D context)
        {
            recentHits++;
            recentHitsTimer = 2.5f;
            hurtFlash = .22f;   // visible flinch layer; never interrupts an attack (no stun-lock)
            Vector2 at = context.Source != null ? (Vector2)context.Source.transform.position : (Vector2)transform.position;
            BossVfx2D.Shards((Vector2)transform.position + new Vector2(Mathf.Sign(at.x - transform.position.x) * .5f, 1.4f), (int)Mathf.Sign(at.x - transform.position.x), 5);
            BossAudio2D.Play(BossCue2D.Hurt, .15f);
        }

        private void OnDied(CombatHealth2D h)
        {
            ClearHazards();
            body.linearVelocity = Vector2.zero;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            body.bodyType = RigidbodyType2D.Kinematic;
            Attack = SentinelAttack2D.None;
            Enter(BossState2D.Dying, 2.4f);
            BossCamera2D.Shake(.25f, 1.2f);
            BossAudio2D.Play(BossCue2D.Death);
            BossAudio2D.SetCombatMusic(0);
            FindAnyObjectByType<Act1ObjectiveController2D>()?.RegisterEnemyDefeated();
        }

        private void FinishDeath()
        {
            Enter(BossState2D.Dead, 0f);
            Vector2 c = (Vector2)transform.position + Vector2.up * .6f;
            BossVfx2D.Shards(c, 0, 26);
            BossVfx2D.Dust(transform.position, 18, 2f);
            BossVfx2D.Ring(c, new Color(1f, .6f, .55f, .9f), 6f, .6f, false);
            // GDD: a small green anomaly remains where the Sentinel fell (foreshadows the infection)
            var anomaly = new GameObject("Green anomaly (Act I foreshadowing)");
            anomaly.transform.position = transform.position + Vector3.up * .45f;
            anomaly.AddComponent<GreenAnomaly2D>();
            DeathFinished?.Invoke();
            GetComponent<BossRigAnimator2D>()?.FadeOut(1.4f);
            Destroy(gameObject, 1.6f);
        }
    }

    /// <summary>The green anomaly left by the Sentinel: a small pulsing light with drifting motes.</summary>
    public sealed class GreenAnomaly2D : MonoBehaviour
    {
        private SpriteRenderer core;
        private float t;

        private bool painted;

        private void Start()
        {
            core = gameObject.AddComponent<SpriteRenderer>();
            // the painted anomaly of the articulated Sentinel (Codex's Green_Anomaly, its dark halo cleaned) when present
            var tex = Resources.Load<Texture2D>(CrimsonSentinelRig2D.ArtPath + "green_anomaly");
            painted = tex != null;
            core.sprite = painted ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), tex.height / .85f) : WorldArt2D.Get("glow_soft");
            core.color = painted ? Color.white : new Color(.45f, 1f, .55f, .9f);
            core.sortingOrder = 22;
            if (!painted) transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, core.sprite.bounds.size.x));
            WorldPickup2D.AddGlow(gameObject, new Color(.4f, 1f, .5f), 1.6f, 1.1f);
            var motes = new GameObject("Anomaly motes");
            motes.transform.SetParent(transform.parent, false);
            motes.transform.position = transform.position;
            motes.AddComponent<AmbientMotes2D>().Setup(new Vector2(1.6f, 1.4f), 8, new Color(.55f, 1f, .65f, .9f), 21, false);
        }

        private void Update()
        {
            t += Time.deltaTime;
            float pulse = .85f + .15f * Mathf.Sin(t * 3.1f) + .06f * Mathf.Sin(t * 11f);
            if (core == null) return;
            if (painted)
            {
                // it grows in over a second, then breathes slowly
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.1f));
                core.color = new Color(1f, 1f, 1f, grow * (.85f + .15f * pulse));
                transform.localScale = Vector3.one * (grow * (1f + .04f * Mathf.Sin(t * 2.2f)));
            }
            else core.color = new Color(.45f, 1f, .55f, .9f * pulse);
        }
    }
}
