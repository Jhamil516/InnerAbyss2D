using System;
using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Characters
{
    // Append only: values may be inspected by tools/tests.
    public enum CompanionFollowState { Follow, Wait, Jump, Stuck, Recover, AvoidHazard, Assist, Hold, Shelter }

    /// <summary>Gameplay services the companion AI needs without depending on the Gameplay assembly code.</summary>
    public interface ICompanionContext2D
    {
        /// <summary>True when the trigger/collider is a hazard the companion must not walk into.</summary>
        bool IsHazard(Collider2D collider);
        /// <summary>True when the trigger is a lethal fall zone.</summary>
        bool IsFallZone(Collider2D collider);
        /// <summary>Nearest hostile worth helping against (null if none); out its world position.</summary>
        Transform FindAssistTarget(Vector2 companion, Vector2 active, out bool canStrikeNow);
        /// <summary>Boss arena while an encounter is engaged; returns false otherwise.</summary>
        bool TryGetBossShelter(out float arenaMin, out float arenaMax, out Vector2 bossPosition, out bool bossVulnerable);
        /// <summary>Asks the companion's weapon for a swing (false if unarmed or cooling down).</summary>
        bool TrySwing(GameObject companion);
        /// <summary>The moving platform (lift) a collider belongs to, if any.</summary>
        bool TryGetMover(Collider2D collider, out Vector2 center, out float halfWidth, out float surfaceY);
        /// <summary>An enemy within radius of the companion is winding up an attack (step out of it).</summary>
        bool ThreatNear(Vector2 companion, float radius, out Vector2 threatPosition);
        /// <summary>Plays a short idle gesture (look_around...) when the companion's body is free.</summary>
        void Gesture(GameObject companion, string clip);
        /// <summary>True when a body standing at the point is inside the playable map (a room of the layout).</summary>
        bool IsInsidePlayableArea(Vector2 point);
    }

    /// <summary>
    /// Companion AI for 2D platforming (no navmesh). The companion keeps a natural distance and
    /// follows the active protagonist's own trail of grounded footholds and take-offs, so it reuses
    /// the routes, jumps, drops and lifts the player actually used — with its own abilities.
    /// States: Follow, Wait, Jump, AvoidHazard (acid, orbs, lethal drops), Assist (strikes enemies
    /// near the player when armed), Shelter (keeps away from a boss, strikes only when it is
    /// stunned), Hold (waits at a commanded spot / keeps a plate pressed), Stuck and Recover.
    /// Recovery is exceptional: only after a long blockage or a large separation, preferably off
    /// screen, and always as a short fade — never a visible pop. Its mistakes never cause Game Over.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor2D), typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class CompanionFollower2D : MonoBehaviour
    {
        [Header("Following")]
        [SerializeField, Min(0.1f)] private float desiredDistance = 1.9f;
        [SerializeField, Min(0.1f)] private float startFollowingDistance = 2.5f;
        [SerializeField, Min(0.1f)] private float stopFollowingDistance = 1.7f;
        [SerializeField, Min(1f)] private float catchUpSpeedMultiplier = 1.35f;

        [Header("Traversal: assign only platform/obstacle layers")]
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private LayerMask obstacleLayers;
        [SerializeField, Min(0.05f)] private float obstacleProbeDistance = 0.5f;
        [SerializeField, Min(0.05f)] private float ledgeProbeDistance = 0.45f;
        [SerializeField, Min(0.05f)] private float headroom = 0.15f;
        [SerializeField, Min(0.1f)] private float maximumJumpHeight = 2.5f;
        [SerializeField, Min(0.1f)] private float maximumJumpHorizontalDistance = 4.5f;
        [SerializeField, Min(0.1f)] private float jumpCooldown = 0.8f;
        [SerializeField, Min(0.05f)] private float jumpDecisionInterval = 0.2f;

        [Header("Stuck and safe recovery")]
        [SerializeField, Min(0.1f)] private float stuckProgressDistance = 0.2f;
        [SerializeField, Min(0.5f)] private float stuckDetectionTime = 1.5f;
        [SerializeField, Min(2f)] private float maximumFollowDistance = 13f;
        [SerializeField, Min(0.5f)] private float recoveryCooldown = 3f;
        [SerializeField, Min(0.5f)] private float recoveryGroundSearch = 4f;
        [SerializeField, Min(0.1f)] private float recoverySpacing = 2.2f;
        [SerializeField] private bool onlyRejoinWhenOffscreen = true;
        [SerializeField, Min(0.5f)] private float minimumStuckDistance = 3f;

        /// <summary>Set by the gameplay layer (hazards, enemies, bosses, weapons, lifts).</summary>
        public static ICompanionContext2D Context { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Context = null;

        private struct Crumb
        {
            public Vector2 Feet;
            public bool Takeoff;
            public Collider2D Ground;
        }

        private readonly List<Crumb> trail = new List<Crumb>(96);
        // every foothold of the route, including the ones already passed: after a fall the companion goes back to the
        // last one at its new height and climbs the route again instead of staring at a crumb out of reach
        private readonly List<Crumb> history = new List<Crumb>(96);
        public int RouteRewinds { get; private set; }
        public string RewindNote { get; private set; } = string.Empty;
        private float rewindCooldown;
        // wedged against the side of a ledge (not grounded, not falling): step back, then try again from the ground
        private float backoffRemaining;
        private int backoffDir;
        // stepping off a ledge toward a foothold below: keep the chosen side until off that ground (no dithering)
        private int stepOffDir;
        private Collider2D stepOffGround;
        // the height a jump is meant to reach: near the apex, an air jump finishes the climb (double / triple jump)
        private float airJumpGoalY = float.NaN, jumpIssuedAt;
        // navigation memory belongs to one stretch of following: it is wiped when this character was the player a moment
        // ago or was moved by something else (respawn, scripted placement, Tab), or stale crumbs would lead it away
        private bool wasActive;
        private Vector2 lastSelfPosition;

        private void ResetNavigationMemory()
        {
            trail.Clear();
            history.Clear();
            airJumpGoalY = float.NaN;
            stepOffDir = 0;
            stepOffGround = null;
            backoffRemaining = 0f;
            noProgressTimer = 0f;
            bestGap = float.MaxValue;
            stuckTimer = blockedTimer = farTimer = 0f;
            jumpAttempts = 0;
            if (body != null) lastProgressPosition = body.position;
        }
        public int AirJumps { get; private set; }
        private readonly Collider2D[] overlapHits = new Collider2D[16];
        private readonly RaycastHit2D[] rayHits = new RaycastHit2D[12];
        private CharacterMotor2D motor;
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private Transform followTarget;
        private CharacterMotor2D targetMotor;
        private CutoutRig2D rig;
        private CompanionFollowState state = CompanionFollowState.Wait;
        private float jumpCooldownRemaining;
        private float recoveryCooldownRemaining;
        private float stuckTimer;
        private float blockedTimer;
        private float farTimer;
        // progress watchdog: the gap to a settled target must shrink; standing apart (5–13 u) used to last forever
        private float noProgressTimer, bestGap = float.MaxValue;
        /// <summary>Last navigation decision (diagnostics / tests).</summary>
        public string LastDecision { get; private set; } = string.Empty;
        private float assistCooldown;
        private float stateTimer;
        private Vector2 lastProgressPosition;
        private Vector2 lastTargetPosition;
        private bool targetWasGrounded = true;
        private bool following;
        private int jumpAttempts;
        // liveliness: idle gestures, glances, evading telegraphed attacks
        private float idleTime, nextGestureAt = 4f, glanceTimer, evadeTimer;
        // idle life: a few unhurried steps beside the protagonist now and then (it stood frozen while waiting)
        private float paceRemaining, hazardWaitTime;
        private int paceDirection;
        public int IdlePaces { get; private set; }
        private int evadeDir;

        // hold / command
        private bool holdActive;
        private bool holdArrived;
        private Vector2 holdPoint;
        private Action holdArrivedCallback;
        private float holdTravelTime;

        // discreet regroup fade
        private float fadeAlpha = 1f;
        private float fadeTarget = 1f;
        private Vector2? pendingWarp;

        public Transform FollowTarget => followTarget;
        public CompanionFollowState State => state;
        public bool IsHolding => holdActive;
        public bool HoldArrived => holdActive && holdArrived;
        public Vector2 HoldPoint => holdPoint;
        public int TrailLength => trail.Count;
        /// <summary>Diagnostics: how many exceptional regroups have happened.</summary>
        public int RegroupCount { get; private set; }
        public float RegroupFade => fadeAlpha;
        public event Action<CompanionFollowState> StateChanged;

        private void Awake()
        {
            motor = GetComponent<CharacterMotor2D>();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            lastProgressPosition = body.position;
            if (groundLayers.value == 0) groundLayers = 1 << 8;
            if (obstacleLayers.value == 0) obstacleLayers = groundLayers;
        }

        private void OnValidate()
        {
            startFollowingDistance = Mathf.Max(stopFollowingDistance + 0.1f, startFollowingDistance);
            maximumJumpHeight = Mathf.Max(0.1f, maximumJumpHeight);
        }

        private void OnDisable()
        {
            if (motor != null && !motor.ReceivesInput) motor.SetAutomatedInput(0f);
            stuckTimer = 0f;
            state = CompanionFollowState.Wait;
            // a Tab during the fade: the body now belongs to the player, it stays where it is
            if (pendingWarp.HasValue && motor != null && motor.ReceivesInput) pendingWarp = null;
            if (pendingWarp.HasValue) CompleteWarp();
            SetAlpha(1f);
            fadeAlpha = fadeTarget = 1f;
        }

        public void SetFollowTarget(Transform target, CharacterMotor2D targetCharacter)
        {
            followTarget = target;
            targetMotor = targetCharacter;
            trail.Clear();
            stuckTimer = blockedTimer = farTimer = 0f;
            following = false;
            ReleaseHold();
            SetState(CompanionFollowState.Wait);
            if (body != null) lastProgressPosition = body.position;
            if (target != null) lastTargetPosition = target.position;
        }

        // ------------------------------------------------------------------ commands
        /// <summary>
        /// Walks to <paramref name="point"/> and stays there (cooperative plates, "wait here").
        /// If the spot cannot be reached in a few seconds the companion regroups there discreetly.
        /// </summary>
        public void CommandHold(Vector2 point, Action onArrived = null)
        {
            holdActive = true;
            holdArrived = false;
            holdPoint = point;
            holdArrivedCallback = onArrived;
            holdTravelTime = 0f;
            SetState(CompanionFollowState.Hold);
            // far away: an exceptional regroup, but only onto a validated spot at the point (or right beside it)
            if (Vector2.Distance(body.position, point) > 14f && TryFindSafeSpot(point, 1f, true, out var spot)) BeginRegroup(spot);
        }

        public void ReleaseHold()
        {
            if (!holdActive) return;
            holdActive = false;
            holdArrived = false;
            holdArrivedCallback = null;
            trail.Clear();
            SetState(CompanionFollowState.Wait);
        }

        /// <summary>
        /// Puts the companion beside its follow target even when visible (lethal falls). Always a
        /// short fade, never a pop. Returns false if no clear ground was found.
        /// </summary>
        public bool ForceSafeRejoin()
        {
            if (followTarget == null || targetMotor == null || motor == null || bodyCollider == null) return false;
            if (!FindRejoinSpot(out var spot)) return false;
            BeginRegroup(spot, immediate: true);
            return true;
        }

        // ------------------------------------------------------------------ main loop
        private void Update()
        {
            if (motor == null || body == null || followTarget == null || targetMotor == null || motor.ReceivesInput)
            {
                if (motor != null && !motor.ReceivesInput) motor.SetAutomatedInput(0f);
                if (motor != null && motor.ReceivesInput) wasActive = true;
                return;
            }
            if (wasActive || (body.position - lastSelfPosition).sqrMagnitude > 9f) { ResetNavigationMemory(); wasActive = false; }
            lastSelfPosition = body.position;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            jumpCooldownRemaining = Mathf.Max(0f, jumpCooldownRemaining - dt);
            recoveryCooldownRemaining = Mathf.Max(0f, recoveryCooldownRemaining - dt);
            assistCooldown = Mathf.Max(0f, assistCooldown - dt);
            stateTimer += dt;

            if (UpdateFade(dt)) { motor.SetAutomatedInput(0f); return; }
            RecordTrail();

            Vector2 me = body.position;
            Vector2 target = followTarget.position;
            float separation = Vector2.Distance(me, target);

            // exceptional recovery: very far for a while, or blocked for long
            farTimer = separation > maximumFollowDistance ? farTimer + dt : 0f;
            // no progress toward a target that has settled on the ground: the companion is lost on the way
            bool settled = targetMotor.IsGrounded && Mathf.Abs(targetMotor.Velocity.x) < .5f;
            if (separation < bestGap - .75f || separation < 4.5f || !settled || holdActive) { bestGap = separation; noProgressTimer = 0f; }
            else noProgressTimer += dt;
            if (!holdActive && recoveryCooldownRemaining <= 0f && noProgressTimer > 4f)
            {
                noProgressTimer = 0f;
                bestGap = float.MaxValue;
                LastDecision = "no progress: regroup";
                if (FindRejoinSpot(out var lostSpot)) { BeginRegroup(lostSpot); return; }
                recoveryCooldownRemaining = 1f;
            }
            if (!holdActive && recoveryCooldownRemaining <= 0f && (farTimer > 2.5f || (state == CompanionFollowState.Stuck && stateTimer > 3.5f && separation > minimumStuckDistance)))
            {
                if (FindRejoinSpot(out var spot)) { BeginRegroup(spot); return; }
                recoveryCooldownRemaining = 1f;
            }

            if (holdActive) { UpdateHold(dt); return; }
            if (UpdateEvade(dt)) return;
            if (Context != null && Context.TryGetBossShelter(out float aMin, out float aMax, out Vector2 boss, out bool vulnerable))
            {
                UpdateShelter(dt, aMin, aMax, boss, vulnerable);
                return;
            }
            if (TryAssist(dt)) return;
            UpdateFollow(dt, separation);
        }

        private void UpdateFollow(float dt, float separation)
        {
            Vector2 me = body.position;
            Vector2 target = followTarget.position;
            float dy = target.y - me.y;
            bool sameLevel = Mathf.Abs(dy) < .7f;
            float targetSpeed = Mathf.Abs(targetMotor.Velocity.x);

            // hysteresis: start following beyond the start distance, settle inside the stop distance
            if (!following && (separation > startFollowingDistance || !sameLevel && separation > 1.2f)) following = true;
            if (following && sameLevel && Mathf.Abs(target.x - me.x) <= Mathf.Max(stopFollowingDistance, desiredDistance - .2f) && targetSpeed < .5f)
                following = false;

            if (!following)
            {
                Idle(CompanionFollowState.Wait);
                UpdateIdleLife(dt, target, me);
                TrailPruneReached();
                return;
            }
            idleTime = 0f;
            glanceTimer = 0f;

            // natural spacing: stand behind the target relative to its movement (or keep our side)
            int side = targetSpeed > .5f ? -(int)Mathf.Sign(targetMotor.Velocity.x) : (me.x >= target.x ? 1 : -1);
            // lead slightly with the target's motion so the companion travels with it instead of lagging
            float lead = sameLevel ? Mathf.Clamp(targetMotor.Velocity.x * .22f, -1.2f, 1.2f) : 0f;
            Vector2 goal = new Vector2(target.x + side * desiredDistance + lead, target.y);
            float speed = separation > 6f ? catchUpSpeedMultiplier : separation < 2.6f ? 1f : 1.12f;
            NavigateTowards(goal, target, speed, dt, CompanionFollowState.Follow);
        }

        // ------------------------------------------------------------------ navigation
        /// <summary>
        /// Moves toward <paramref name="goal"/>. Uses the direct path when walkable or a single
        /// safe jump; otherwise follows the recorded trail of the target. Handles hazards, lethal
        /// drops, one-way drops, lifts, jumps and stuck detection.
        /// </summary>
        private void NavigateTowards(Vector2 goal, Vector2 finalTarget, float speed, float dt, CompanionFollowState movingState)
        {
            Vector2 me = body.position;
            bool grounded = motor.IsGrounded;
            Vector2 step = goal;
            bool viaTrail = false;
            bool takeoff = false;
            Collider2D crumbGround = null;

            if (!float.IsNaN(airJumpGoalY))
            {
                if (grounded && Time.time - jumpIssuedAt > .25f) airJumpGoalY = float.NaN;
                else if (!grounded && Feet < airJumpGoalY - .2f && body.linearVelocity.y < 1.2f && motor.TryAutomatedAirJump())
                {
                    AirJumps++;
                    LastDecision = "air jump";
                }
            }
            if (backoffRemaining > 0f)
            {
                backoffRemaining -= dt;
                motor.SetAutomatedInput(backoffDir * .8f);
                LastDecision = "wedged: back off";
                return;
            }
            // fallen below the route: the next foothold is out of reach from here → climb the route again from this height
            rewindCooldown = Mathf.Max(0f, rewindCooldown - dt);
            // (once per few seconds: a route with a step nobody can climb from here must fall back to the watchdog, not loop)
            if (grounded && rewindCooldown <= 0f && trail.Count > 0 && trail[0].Feet.y - Feet >= JumpReach && !DirectlyReachable(goal))
            {
                rewindCooldown = 3f;
                RewindNote = RewindRoute() ? "rewind" : RewindFailure();
            }
            if (!DirectlyReachable(goal) && TryNextCrumb(out var crumb, out var afterCrumb))
            {
                viaTrail = true;
                step = crumb.Feet;
                crumbGround = crumb.Ground;
                takeoff = crumb.Takeoff && afterCrumb.HasValue;
                if (takeoff && Mathf.Abs(crumb.Feet.x - me.x) < .55f && Mathf.Abs(crumb.Feet.y - Feet) < .6f) step = afterCrumb.Value.Feet;
            }

            float dx = step.x - me.x;
            float dy = step.y - Feet;
            int dir = Mathf.Abs(dx) > .25f ? (dx > 0f ? 1 : -1) : 0;

            // lifts: wait for the bladder to come level instead of jumping into the shaft
            if (viaTrail && crumbGround != null && Context != null && Context.TryGetMover(crumbGround, out var moverCenter, out float halfW, out float surfaceY))
            {
                bool onIt = grounded && motor.GroundCollider == crumbGround;
                if (onIt)
                {
                    // ride: stay centred until the next foothold is level, then step off
                    TrailPopWhile(c => c.Ground == crumbGround && Mathf.Abs(c.Feet.y - Feet) > .7f);
                    float centre = moverCenter.x - me.x;
                    motor.SetAutomatedInput(Mathf.Abs(centre) > .3f ? Mathf.Sign(centre) * .6f : 0f);
                    SetState(movingState);
                    TrackProgress(false, dt);
                    return;
                }
                float level = surfaceY - Feet;
                bool aligned = Mathf.Abs(moverCenter.x - me.x) < halfW + 1.8f;
                if (!(level > -.5f && level < 1.6f && aligned))
                {
                    // stand at the boarding point and wait (safe)
                    float boardX = Mathf.Clamp(me.x, moverCenter.x - halfW - 1.4f, moverCenter.x + halfW + 1.4f);
                    float toBoard = boardX - me.x;
                    if (Mathf.Abs(toBoard) > .3f && HasGroundAhead(Mathf.Sign(toBoard), ledgeProbeDistance))
                        motor.SetAutomatedInput(Mathf.Sign(toBoard) * .6f);
                    else Idle(CompanionFollowState.Wait);
                    LastDecision = "lift: wait at boarding";
                    TrackProgress(false, dt);
                    return;
                }
                step = moverCenter;
                dx = step.x - me.x;
                dy = surfaceY - Feet;
                dir = Mathf.Abs(dx) > .25f ? (dx > 0f ? 1 : -1) : 0;
            }

            // the next foothold is (almost) straight below this ledge: drop through a membrane, or step off one safe edge
            // and keep to that side until off this ground (recomputing it every frame made it dither on the ledge)
            if (grounded && dy < -.7f && Mathf.Abs(dx) < 1.5f)
            {
                if (stepOffDir != 0 && stepOffGround == motor.GroundCollider) dir = stepOffDir;
                else
                {
                    if (motor.TryDropThrough())
                    {
                        LastDecision = "drop through (foothold below)";
                        motor.SetAutomatedInput(0f);
                        SetState(movingState);
                        return;
                    }
                    int pick = finalTarget.x >= me.x ? 1 : -1;
                    if (!SafeLandingBelow(pick, out _)) pick = -pick;
                    if (SafeLandingBelow(pick, out _))
                    {
                        dir = pick;
                        stepOffDir = pick;
                        stepOffGround = motor.GroundCollider;
                        LastDecision = "step off toward the foothold below";
                    }
                }
            }
            else if (!grounded || motor.GroundCollider != stepOffGround) stepOffDir = 0;

            if (dir == 0 && Mathf.Abs(dy) < .7f)
            {
                if (viaTrail) TrailPruneReached();
                Idle(state == CompanionFollowState.Hold ? CompanionFollowState.Hold : CompanionFollowState.Wait);
                LastDecision = viaTrail ? "crumb reached" : "arrived";
                TrackProgress(false, dt);
                return;
            }

            // hazards on the way (acid puddles, boss orbs, fall zones)
            if (dir != 0 && grounded && HazardAhead(dir, out float hazardWidth))
            {
                // a puddle it can clear is jumped (its reach is ~4.5 u; the old 3.2 u limit, measured from its own edge,
                // left it frozen in front of a 2 u puddle); land on firm ground just past it
                bool jumpable = hazardWidth < maximumJumpHorizontalDistance - .3f && HasGroundAt(me.x + dir * (hazardWidth + .9f), Feet, 1.2f) && HasHeadroom();
                if (jumpable && jumpCooldownRemaining <= 0f)
                {
                    hazardWaitTime = 0f;
                    Jump(dir, speed);
                    return;
                }
                Idle(CompanionFollowState.AvoidHazard);
                motor.FaceDirection(dir);
                LastDecision = "hazard: wait";
                TrackProgress(false, dt);
                // never frozen for long: a hazard it cannot cross (a wide pool, an orb that stays) and the protagonist moving
                // on — it rejoins discreetly instead of standing there
                hazardWaitTime += dt;
                if (hazardWaitTime > 3f && Vector2.Distance(finalTarget, me) > startFollowingDistance + 1f) { hazardWaitTime = 0f; ForceSafeRejoin(); }
                return;
            }
            hazardWaitTime = 0f;

            bool jumpNow = false;
            if (grounded && jumpCooldownRemaining <= 0f && HasHeadroom())
            {
                float reach = JumpReach;
                if (takeoff && Mathf.Abs(step.x - me.x) < maximumJumpHorizontalDistance) jumpNow = true;                  // the player jumped here
                else if (dy > .55f && dy < reach && Mathf.Abs(dx) < 3.4f) jumpNow = true;                                 // step up
                else if (dir != 0 && HasObstacleAhead(dir) && ObstacleTopReachable(dir)) jumpNow = true;                  // low wall
                else if (dir != 0 && !HasGroundAhead(dir, ledgeProbeDistance) && dy > -1.2f && Mathf.Abs(dx) > 1f
                         && Mathf.Abs(dx) < maximumJumpHorizontalDistance) jumpNow = true;                                // gap to a level ledge
            }
            if (jumpNow)
            {
                LastDecision = $"jump (dy {dy:0.0}, dx {dx:0.0})";
                Jump(dir, speed);
                if (dy > motor.JumpHeight - .4f) { airJumpGoalY = step.y; jumpIssuedAt = Time.time; }   // beyond one jump: plan the air jump
                return;
            }
            // the foothold is on top of the very ledge overhead: step out from under it, then the jump is free
            if (grounded && dy > .55f && dy < JumpReach && Mathf.Abs(dx) < 1.6f && !HasHeadroom())
            {
                dir = me.x >= step.x ? 1 : -1;
                LastDecision = "under the ledge: step out to jump";
            }

            // drop through one-way membranes when the next foothold is below
            if (grounded && dy < -.8f && Mathf.Abs(dx) < 1.4f && motor.TryDropThrough())
            {
                motor.SetAutomatedInput(dir * .4f);
                SetState(movingState);
                return;
            }

            // ledge: only walk off when the landing is safe ground (never into a lethal fall zone)
            if (grounded && dir != 0 && !HasGroundAhead(dir, ledgeProbeDistance))
            {
                bool safeDrop = SafeLandingBelow(dir, out float dropHeight) && (dy < -.4f || viaTrail);
                if (!safeDrop)
                {
                    LastDecision = $"ledge: no safe drop (dy {dy:0.0}, trail {viaTrail})";
                    Idle(CompanionFollowState.Wait);
                    motor.FaceDirection(dir);
                    blockedTimer += dt;
                    if (blockedTimer > 4f) SetState(CompanionFollowState.Stuck);
                    TrackProgress(false, dt);
                    return;
                }
            }

            // wall that cannot be jumped: wait safely (the trail or a regroup will solve it)
            if (grounded && dir != 0 && HasObstacleAhead(dir) && !ObstacleTopReachable(dir))
            {
                blockedTimer += dt;
                LastDecision = "wall: too high";
                Idle(blockedTimer > 2f ? CompanionFollowState.Stuck : CompanionFollowState.Wait);
                motor.FaceDirection(dir);
                TrackProgress(false, dt);
                return;
            }
            blockedTimer = Mathf.Max(0f, blockedTimer - dt);

            // arrive smoothly (no full-speed stop-start) but keep pace with a moving target
            float input = dir;
            if (!viaTrail && grounded && movingState == CompanionFollowState.Follow && Mathf.Abs(dy) < .7f)
            {
                float arrive = Mathf.Clamp(Mathf.Abs(dx) / 1.4f, .3f, 1f);
                float match = Mathf.Abs(targetMotor.Velocity.x) / Mathf.Max(.1f, motor.MaxSpeed) + .1f;
                input = dir * Mathf.Max(arrive, Mathf.Min(1f, match));
            }
            motor.SetAutomatedInput(input, false, speed);
            LastDecision = $"walk {input:0.0} to ({step.x:0.0},{step.y:0.0}) trail {viaTrail}";
            if (grounded) SetState(movingState);
            if (viaTrail) TrailPruneReached();
            TrackProgress(dir != 0, dt);
        }

        private float Feet => bodyCollider.bounds.min.y;

        /// <summary>Highest step the companion can climb with its real abilities (jump + air jumps).</summary>
        // each air jump restarts the jump: ~a full jump height more (a little lost at the apex)
        private float JumpReach => (motor.JumpHeight > .1f ? motor.JumpHeight : maximumJumpHeight) * (1f + .9f * motor.ExtraAirJumps) - .35f;

        private void Jump(int dir, float speed)
        {
            jumpCooldownRemaining = Mathf.Max(jumpCooldown, jumpDecisionInterval);
            jumpAttempts++;
            motor.SetAutomatedInput(dir, true, Mathf.Max(1f, speed));
            SetState(CompanionFollowState.Jump);
        }

        private void Idle(CompanionFollowState idleState)
        {
            motor.SetAutomatedInput(0f);
            SetState(idleState);
        }

        /// <summary>Walkable ground (no wall, no gap, no hazard) between us and the goal on one level.</summary>
        private bool DirectlyReachable(Vector2 goal)
        {
            Vector2 me = body.position;
            float dy = goal.y - me.y;
            float dx = goal.x - me.x;
            if (Mathf.Abs(dy) > .7f && !(dy > 0f && dy < JumpReach && Mathf.Abs(dx) < 2.8f)) return false;
            if (Mathf.Abs(dx) < .3f) return true;
            int dir = dx > 0f ? 1 : -1;
            float feet = Feet;
            float span = Mathf.Min(Mathf.Abs(dx), 9f);
            if (Physics2D.Raycast(new Vector2(me.x, feet + .45f), Vector2.right * dir, span, obstacleLayers).collider != null) return false;
            for (float s = .6f; s < span; s += .6f)
                if (!HasGroundAt(me.x + dir * s, feet, 1.1f)) return false;
            return true;
        }

        private bool HasGroundAt(float x, float feetY, float depth)
        {
            var hit = Physics2D.Raycast(new Vector2(x, feetY + .35f), Vector2.down, depth + .35f, groundLayers);
            return hit.collider != null && !hit.collider.isTrigger;
        }

        private bool HasObstacleAhead(float direction)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 origin = new Vector2(direction > 0 ? b.max.x : b.min.x, b.min.y + Mathf.Min(b.extents.y * 0.55f, 0.3f));
            var hit = Physics2D.Raycast(origin, Vector2.right * direction, obstacleProbeDistance, obstacleLayers);
            return hit.collider != null && !hit.collider.isTrigger && !hit.collider.usedByEffector;
        }

        private bool ObstacleTopReachable(float direction)
        {
            Bounds b = bodyCollider.bounds;
            float x = (direction > 0 ? b.max.x : b.min.x) + direction * (obstacleProbeDistance + .15f);
            float top = b.min.y + JumpReach;
            var hit = Physics2D.Raycast(new Vector2(x, top), Vector2.down, JumpReach, groundLayers);
            return hit.collider != null && hit.point.y < top - .1f && hit.distance > .05f;
        }

        private bool HasGroundAhead(float direction, float distance)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + distance), b.min.y + 0.12f);
            return Physics2D.Raycast(origin, Vector2.down, 0.45f, groundLayers).collider != null;
        }

        private bool HasHeadroom()
        {
            Bounds b = bodyCollider.bounds;
            Vector2 size = new Vector2(Mathf.Max(0.1f, b.size.x * 0.8f), headroom);
            Vector2 center = new Vector2(b.center.x, b.max.y + headroom * 0.5f);
            var hit = Physics2D.OverlapBox(center, size, 0f, obstacleLayers);
            return hit == null || hit.usedByEffector;
        }

        /// <summary>Ground below the next step that is not a lethal fall zone.</summary>
        private bool SafeLandingBelow(float direction, out float height)
        {
            height = 0f;
            Bounds b = bodyCollider.bounds;
            Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + .5f), b.min.y + .1f);
            var filter = new ContactFilter2D { useTriggers = true };
            int n = Physics2D.Raycast(origin, Vector2.down, filter, rayHits, 14f);
            Array.Sort(rayHits, 0, n, HitDistanceComparer.Instance);
            for (int i = 0; i < n; i++)
            {
                var c = rayHits[i].collider;
                if (c == null || c == bodyCollider) continue;
                if (c.isTrigger)
                {
                    if (Context != null && (Context.IsFallZone(c) || Context.IsHazard(c))) return false;
                    continue;
                }
                if (((1 << c.gameObject.layer) & groundLayers.value) == 0) continue;
                height = rayHits[i].distance;
                return true;
            }
            return false;
        }

        private sealed class HitDistanceComparer : IComparer<RaycastHit2D>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();
            public int Compare(RaycastHit2D a, RaycastHit2D b) => a.distance.CompareTo(b.distance);
        }

        private bool HazardAhead(int dir, out float width)
        {
            width = 0f;
            if (Context == null) return false;
            Bounds b = bodyCollider.bounds;
            var center = new Vector2(b.center.x + dir * (b.extents.x + .7f), b.min.y + .35f);
            var filter = new ContactFilter2D { useTriggers = true };
            int n = Physics2D.OverlapBox(center, new Vector2(1.3f, .8f), 0f, filter, overlapHits);
            for (int i = 0; i < n; i++)
            {
                var c = overlapHits[i];
                if (c == null || !Context.IsHazard(c)) continue;
                width = Mathf.Max(width, c.bounds.size.x + Mathf.Abs(c.bounds.center.x - b.center.x) - b.extents.x);
            }
            return width > 0f;
        }

        // ------------------------------------------------------------------ trail
        private void RecordTrail()
        {
            Vector2 t = followTarget.position;
            if ((t - lastTargetPosition).sqrMagnitude > 25f) { trail.Clear(); history.Clear(); } // the target was warped (respawn)
            lastTargetPosition = t;
            bool grounded = targetMotor.IsGrounded;
            var targetCollider = targetMotor.GetComponent<Collider2D>();
            float feet = targetCollider != null ? targetCollider.bounds.min.y : t.y;
            var here = new Vector2(t.x, feet);
            if (grounded)
            {
                var ground = targetMotor.GroundCollider;
                if (trail.Count == 0 || Vector2.Distance(trail[trail.Count - 1].Feet, here) > .7f || trail[trail.Count - 1].Ground != ground)
                    AddCrumb(new Crumb { Feet = here, Ground = ground });
            }
            else if (targetWasGrounded && targetMotor.Velocity.y > 2f)
            {
                // take-off point: the companion jumps from the same foothold
                if (trail.Count > 0)
                {
                    var last = trail[trail.Count - 1];
                    last.Takeoff = true;
                    trail[trail.Count - 1] = last;
                }
            }
            targetWasGrounded = grounded;
        }

        private void AddCrumb(Crumb crumb)
        {
            trail.Add(crumb);
            if (trail.Count > 90) trail.RemoveAt(0);
            history.Add(crumb);
            if (history.Count > 90) history.RemoveAt(0);
        }

        private string RewindFailure()
        {
            int level = 0, near = 0;
            float closest = float.MaxValue, closestY = 0f;
            foreach (var c in history)
            {
                if (Mathf.Abs(c.Feet.y - Feet) < closest) { closest = Mathf.Abs(c.Feet.y - Feet); closestY = c.Feet.y; }
                if (Mathf.Abs(c.Feet.y - Feet) > .45f) continue;
                level++;
                if (Mathf.Abs(c.Feet.x - body.position.x) <= 16f) near++;
            }
            return $"no rewind: history {history.Count}, at this height {level}, near {near}, feet {Feet:0.00}, closest crumb y {closestY:0.00}";
        }

        /// <summary>Fell below the route: restart the trail from the latest passed foothold at the current height.</summary>
        private bool RewindRoute()
        {
            float feet = Feet;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                var c = history[i];
                if (Mathf.Abs(c.Feet.y - feet) > .45f || Mathf.Abs(c.Feet.x - body.position.x) > 16f) continue;
                if (!DirectlyReachable(new Vector2(c.Feet.x, c.Feet.y + (body.position.y - feet)))) continue;
                trail.Clear();
                trail.AddRange(history.GetRange(i, history.Count - i));
                RouteRewinds++;
                return true;
            }
            return false;
        }

        private bool TryNextCrumb(out Crumb crumb, out Crumb? after)
        {
            crumb = default;
            after = null;
            if (trail.Count == 0) return false;
            // skip ahead to the latest crumb that is directly walkable from here (player backtracked)
            for (int i = trail.Count - 1; i > 0; i--)
            {
                var c = trail[i];
                if (Mathf.Abs(c.Feet.y - Feet) < .45f && Mathf.Abs(c.Feet.x - body.position.x) < 6f && DirectlyReachable(new Vector2(c.Feet.x, c.Feet.y + (body.position.y - Feet))))
                {
                    trail.RemoveRange(0, i);
                    break;
                }
            }
            crumb = trail[0];
            if (trail.Count > 1) after = trail[1];
            return true;
        }

        private void TrailPruneReached()
        {
            while (trail.Count > 0)
            {
                var c = trail[0];
                if (Mathf.Abs(c.Feet.x - body.position.x) < .55f && Mathf.Abs(c.Feet.y - Feet) < .6f && motor.IsGrounded && !c.Takeoff)
                    trail.RemoveAt(0);
                else if (c.Takeoff && motor.IsGrounded && trail.Count > 1 && Mathf.Abs(trail[1].Feet.y - Feet) < .5f
                         && Mathf.Abs(trail[1].Feet.x - body.position.x) < .8f)
                    trail.RemoveRange(0, 2); // landed where the player landed
                else break;
            }
        }

        private void TrailPopWhile(Predicate<Crumb> predicate)
        {
            while (trail.Count > 1 && predicate(trail[0])) trail.RemoveAt(0);
        }

        // ------------------------------------------------------------------ hold, shelter, assist
        private void UpdateHold(float dt)
        {
            holdTravelTime += dt;
            Vector2 me = body.position;
            if (!holdArrived)
            {
                if (Mathf.Abs(holdPoint.x - me.x) < .35f && Mathf.Abs(holdPoint.y - me.y) < 1f && motor.IsGrounded)
                {
                    holdArrived = true;
                    var callback = holdArrivedCallback;
                    holdArrivedCallback = null;
                    callback?.Invoke();
                }
                else if (holdTravelTime > 6f && recoveryCooldownRemaining <= 0f)
                {
                    // could not reach it: exceptional discreet regroup, only onto a validated spot; with none it keeps
                    // walking toward the point and tries again later (never into a wall, a hazard or off the map)
                    if (TryFindSafeSpot(holdPoint, 1f, true, out var spot)) { BeginRegroup(spot); return; }
                    recoveryCooldownRemaining = 2f;
                    LastDecision = "hold: no safe regroup spot (" + LastRegroupRejection + ")";
                }
                else
                {
                    NavigateTowards(holdPoint, holdPoint, 1.1f, dt, CompanionFollowState.Hold);
                    SetState(CompanionFollowState.Hold);
                    return;
                }
            }
            Idle(CompanionFollowState.Hold);
            if (Mathf.Abs(followTarget.position.x - me.x) > .3f) motor.FaceDirection(followTarget.position.x > me.x ? 1 : -1);
        }

        /// <summary>Boss fights: keep the far side of the arena; strike only while the boss is stunned.</summary>
        private void UpdateShelter(float dt, float arenaMin, float arenaMax, Vector2 boss, bool vulnerable)
        {
            Vector2 me = body.position;
            if (vulnerable && Mathf.Abs(boss.x - me.x) < 7f)
            {
                float side = me.x >= boss.x ? 1f : -1f;
                Vector2 strikeSpot = new Vector2(boss.x + side * 1.6f, me.y);
                if (Mathf.Abs(strikeSpot.x - me.x) > .4f) NavigateTowards(strikeSpot, strikeSpot, 1.3f, dt, CompanionFollowState.Assist);
                else
                {
                    Idle(CompanionFollowState.Assist);
                    motor.FaceDirection(boss.x > me.x ? 1 : -1);
                    if (assistCooldown <= 0f && Context.TrySwing(gameObject)) assistCooldown = 1f;
                }
                SetState(CompanionFollowState.Assist);
                return;
            }
            float left = arenaMin + 1.4f, right = arenaMax - 1.4f;
            float safeX = Mathf.Abs(boss.x - left) > Mathf.Abs(boss.x - right) ? left : right;
            if (Mathf.Abs(safeX - me.x) > .5f) NavigateTowards(new Vector2(safeX, me.y), new Vector2(safeX, me.y), 1.25f, dt, CompanionFollowState.Shelter);
            else
            {
                Idle(CompanionFollowState.Shelter);
                motor.FaceDirection(boss.x > me.x ? 1 : -1);
            }
            SetState(CompanionFollowState.Shelter);
        }

        /// <summary>
        /// Steps back out of a telegraphed enemy attack (windup) instead of standing in it, then resumes.
        /// Only on the ground, only toward safe floor.
        /// </summary>
        private bool UpdateEvade(float dt)
        {
            if (evadeTimer > 0f)
            {
                evadeTimer -= dt;
                if (motor.IsGrounded && HasGroundAhead(evadeDir, ledgeProbeDistance) && !HasObstacleAhead(evadeDir))
                {
                    motor.SetAutomatedInput(evadeDir, false, 1.15f);
                    SetState(CompanionFollowState.AvoidHazard);
                    return true;
                }
                evadeTimer = 0f;
            }
            if (Context == null || !motor.IsGrounded || !Context.ThreatNear(body.position, 1.9f, out var threat)) return false;
            evadeDir = body.position.x >= threat.x ? 1 : -1;
            if (!HasGroundAhead(evadeDir, ledgeProbeDistance) || HasObstacleAhead(evadeDir)) return false;
            evadeTimer = .38f;
            motor.FaceDirection(-evadeDir);
            return UpdateEvade(0f);
        }

        /// <summary>
        /// Waiting is not standing frozen: the companion glances around, looks back at the protagonist,
        /// shifts its weight a step, and now and then plays a look-around gesture.
        /// </summary>
        private void UpdateIdleLife(float dt, Vector2 target, Vector2 me)
        {
            idleTime += dt;
            if (paceRemaining > 0f)
            {
                paceRemaining -= dt;
                float next = Mathf.Abs(me.x + paceDirection * .4f - target.x);
                // a short walk that never leaves the follow distance, never toward a ledge, a wall or a hazard
                if (next > startFollowingDistance - .25f || next < 1.1f || !HasGroundAhead(paceDirection, ledgeProbeDistance)
                    || HasObstacleAhead(paceDirection) || HazardAhead(paceDirection, out _))
                    paceRemaining = 0f;
                else { motor.SetAutomatedInput(paceDirection * .4f); return; }
            }
            if (glanceTimer > 0f)
            {
                glanceTimer -= dt;
                return;   // keeps looking the other way for a moment
            }
            if (Mathf.Abs(target.x - me.x) > .3f) motor.FaceDirection(target.x > me.x ? 1 : -1);
            if (idleTime < nextGestureAt) return;
            nextGestureAt = idleTime + UnityEngine.Random.Range(2.5f, 5f);
            float roll = UnityEngine.Random.value;
            if (roll < .35f && motor.IsGrounded && Context?.FindAssistTarget(body.position, target, out _) == null)
            {
                // shift its weight: a step or two to the other side of its spot beside the protagonist
                float dx = me.x - target.x;
                paceDirection = Mathf.Abs(dx) > desiredDistance ? (dx > 0f ? -1 : 1) : (dx > 0f ? 1 : -1);
                paceRemaining = UnityEngine.Random.Range(.45f, .9f);
                IdlePaces++;
                return;
            }
            if (roll < .65f) Context?.Gesture(gameObject, "look_around");
            else if (roll < .9f)
            {
                glanceTimer = UnityEngine.Random.Range(1f, 1.8f);
                motor.FaceDirection(target.x > me.x ? -1 : 1);   // glance away, at the cavern
            }
        }

        private bool TryAssist(float dt)
        {
            if (Context == null || !motor.IsGrounded && state != CompanionFollowState.Assist) return false;
            var enemy = Context.FindAssistTarget(body.position, followTarget.position, out bool canStrike);
            if (enemy == null) return false;
            Vector2 me = body.position;
            Vector2 e = enemy.position;
            if (Mathf.Abs(e.y - me.y) > 1.6f || Vector2.Distance(followTarget.position, me) > 8f) return false;
            float side = me.x >= e.x ? 1f : -1f;
            Vector2 spot = new Vector2(e.x + side * 1.05f, me.y);
            // already within reach, level and grounded: strike now (a hopping enemy never lets it settle on the exact spot)
            if (canStrike && motor.IsGrounded && Mathf.Abs(e.y - me.y) < .6f && assistCooldown <= 0f)
            {
                Idle(CompanionFollowState.Assist);
                motor.FaceDirection(e.x > me.x ? 1 : -1);
                if (Context.TrySwing(gameObject)) assistCooldown = 1.15f;
                LastDecision = "assist: strike";
                return true;
            }
            if (Mathf.Abs(spot.x - me.x) > .35f)
            {
                // level with it and close: step straight in (the follow trail would lead the long way round)
                int toward = spot.x > me.x ? 1 : -1;
                if (motor.IsGrounded && Mathf.Abs(e.y - me.y) < .6f && Mathf.Abs(spot.x - me.x) < 4.5f
                    && HasGroundAhead(toward, ledgeProbeDistance) && !HazardAhead(toward, out _) && !HasObstacleAhead(toward))
                {
                    motor.SetAutomatedInput(toward * .9f, false, 1.2f);
                    SetState(CompanionFollowState.Assist);
                    LastDecision = $"assist: step in (dx {spot.x - me.x:0.0})";
                    return true;
                }
                NavigateTowards(spot, spot, 1.2f, dt, CompanionFollowState.Assist);
                SetState(CompanionFollowState.Assist);
                LastDecision = $"assist: approach (dx {spot.x - me.x:0.0}, strike {canStrike})";
                return true;
            }
            Idle(CompanionFollowState.Assist);
            motor.FaceDirection(e.x > me.x ? 1 : -1);
            LastDecision = $"assist: in place (dy {e.y - me.y:0.00}, strike {canStrike}, cd {assistCooldown:0.0})";
            // swing only from the ground and level with the enemy, so the blade can actually connect
            if (canStrike && motor.IsGrounded && Mathf.Abs(e.y - me.y) < .6f && assistCooldown <= 0f && Context.TrySwing(gameObject)) assistCooldown = 1.15f;
            return true;
        }

        // ------------------------------------------------------------------ stuck & discreet regroup
        private void TrackProgress(bool tryingToMove, float dt)
        {
            if (Vector2.Distance(body.position, lastProgressPosition) >= stuckProgressDistance)
            {
                lastProgressPosition = body.position;
                stuckTimer = 0f;
                jumpAttempts = 0;
            }
            else if (tryingToMove)
            {
                stuckTimer += dt;
                // pressed against a ledge's side, hanging on its corner: never grounded, so it would never jump
                if (!motor.IsGrounded && stuckTimer > .8f && Mathf.Abs(body.linearVelocity.y) < .2f && Mathf.Abs(motor.MoveInput.x) > .1f)
                {
                    backoffDir = motor.MoveInput.x > 0f ? -1 : 1;
                    backoffRemaining = .35f;
                    stuckTimer = 0f;
                    return;
                }
                if (stuckTimer > stuckDetectionTime && motor.IsGrounded && jumpCooldownRemaining <= 0f && jumpAttempts < 2 && HasHeadroom())
                {
                    float dir = followTarget.position.x >= body.position.x ? 1f : -1f;
                    Jump((int)dir, 1f);   // one honest attempt to free itself before waiting
                }
                else if (stuckTimer > stuckDetectionTime * 2f) SetState(CompanionFollowState.Stuck);
            }
            else stuckTimer = 0f;
        }

        private bool FindRejoinSpot(out Vector2 spot)
        {
            float behind = targetMotor.FacingDirection == 0 ? -1f : -targetMotor.FacingDirection;
            return TryFindSafeSpot(followTarget.position, behind, false, out spot);
        }

        // sides tried around the anchor, as multiples of the recovery spacing (preferred side first)
        private static readonly float[] SpotOffsets = { 1f, -1f, .55f, -.55f, 1.6f, -1.6f };

        /// <summary>Why the last candidate spot was refused (diagnostics / tests).</summary>
        public string LastRegroupRejection { get; private set; } = string.Empty;
        /// <summary>Diagnostics: regroups refused because no candidate around the anchor was safe.</summary>
        public int RefusedRegroups { get; private set; }

        /// <summary>
        /// The one gate every automatic placement of the companion goes through. A spot is valid only if it is reached
        /// from the anchor without crossing a wall, gate or closed membrane (clear line at waist height), stands on solid
        /// ground found from below the anchor's head (never on top of a ceiling or the world's outer tissue), is not a
        /// moving platform, lies inside a room of the map and has room for the whole body with no hazard or lethal fall
        /// under or beside it. Returns false (and the caller does not move the companion) when nothing around is safe.
        /// </summary>
        public bool TryFindSafeSpot(Vector2 anchor, float preferredSide, bool tryAnchorFirst, out Vector2 spot)
        {
            spot = default;
            if (bodyCollider == null || motor == null) return false;
            float side = preferredSide >= 0f ? 1f : -1f;
            int n = SpotOffsets.Length + (tryAnchorFirst ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float k = tryAnchorFirst ? (i == 0 ? 0f : SpotOffsets[i - 1]) : SpotOffsets[i];
                if (ValidateSpot(anchor, anchor.x + side * k * recoverySpacing, out spot)) return true;
            }
            RefusedRegroups++;
            return false;
        }

        private readonly RaycastHit2D[] lineHits = new RaycastHit2D[8];

        private bool ValidateSpot(Vector2 anchor, float x, out Vector2 spot)
        {
            spot = default;
            const float waist = .7f;
            Vector2 from = anchor + Vector2.up * waist;
            Vector2 to = new Vector2(x, anchor.y + waist);
            if (SolidAt(from)) { LastRegroupRejection = "anchor inside solid"; return false; }
            if (Mathf.Abs(to.x - from.x) > .05f && SolidBetween(from, to)) { LastRegroupRejection = "wall between"; return false; }
            if (SolidAt(to)) { LastRegroupRejection = "inside solid"; return false; }
            // ground below the candidate, searched downward from waist height only
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = groundLayers };
            int count = Physics2D.Raycast(to, Vector2.down, filter, rayHits, waist + recoveryGroundSearch);
            System.Array.Sort(rayHits, 0, count, HitDistanceComparer.Instance);
            Collider2D ground = null;
            float groundY = 0f;
            for (int i = 0; i < count; i++)
            {
                if (rayHits[i].collider == null || rayHits[i].distance <= 0f) continue;
                ground = rayHits[i].collider;
                groundY = rayHits[i].point.y;
                break;
            }
            if (ground == null) { LastRegroupRejection = "no ground"; return false; }
            if (Context != null && Context.TryGetMover(ground, out _, out _, out _)) { LastRegroupRejection = "moving platform"; return false; }
            float bottomOffset = transform.position.y - bodyCollider.bounds.min.y;
            Vector2 candidate = new Vector2(x, groundY + bottomOffset + 0.04f);
            if (Context != null && !Context.IsInsidePlayableArea(candidate)) { LastRegroupRejection = "outside the map"; return false; }
            if (!HasClearRecoverySpace(candidate, groundY)) { LastRegroupRejection = "no room / hazard"; return false; }
            spot = candidate;
            LastRegroupRejection = string.Empty;
            return true;
        }

        // one-way (effector) platforms are crossed from below and walked through sideways: they never block a line
        private bool SolidBetween(Vector2 from, Vector2 to)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = groundLayers | obstacleLayers };
            int count = Physics2D.Linecast(from, to, filter, lineHits);
            for (int i = 0; i < count; i++)
            {
                var c = lineHits[i].collider;
                if (c == null || c == bodyCollider || c.usedByEffector) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody == body) continue;
                return true;
            }
            return false;
        }

        private bool SolidAt(Vector2 point)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = groundLayers | obstacleLayers };
            int count = Physics2D.OverlapPoint(point, filter, overlapHits);
            for (int i = 0; i < count; i++)
            {
                var c = overlapHits[i];
                if (c == null || c == bodyCollider || c.usedByEffector) continue;
                return true;
            }
            return false;
        }

        private bool HasClearRecoverySpace(Vector2 position, float groundY)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 offset = (Vector2)(b.center - transform.position);
            Vector2 center = position + offset;
            // the whole body (a little narrower than the collider), lifted just off the floor it stands on
            Vector2 size = new Vector2(b.size.x * .92f, b.size.y - .1f);
            var solid = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapBox(center + Vector2.up * .04f, size, 0f, solid, overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit == null || hit == bodyCollider || hit.usedByEffector) continue;
                if (((1 << hit.gameObject.layer) & (obstacleLayers.value | groundLayers.value)) == 0) continue;
                if (hit.bounds.max.y > groundY + 0.12f) return false;
            }
            // hazards and lethal falls on, under or right beside the spot (a puddle lies flat on the floor)
            var triggers = new ContactFilter2D { useTriggers = true };
            Vector2 hazardCenter = new Vector2(center.x, (groundY - .2f + center.y + size.y * .5f) * .5f);
            Vector2 hazardSize = new Vector2(b.size.x + .5f, center.y + size.y * .5f - (groundY - .2f));
            count = Physics2D.OverlapBox(hazardCenter, hazardSize, 0f, triggers, overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit == null || !hit.isTrigger) continue;
                if (Context != null && (Context.IsHazard(hit) || Context.IsFallZone(hit))) return false;
            }
            return true;
        }

        /// <summary>
        /// Exceptional regroup: fade out (skipped when already off-screen), move, fade back in.
        /// </summary>
        private void BeginRegroup(Vector2 spot, bool immediate = false)
        {
            recoveryCooldownRemaining = Mathf.Max(recoveryCooldown, 4f);
            pendingWarp = spot;
            RegroupCount++;
            SetState(CompanionFollowState.Recover);
            motor.SetAutomatedInput(0f);
            fadeTarget = 0f;
            // off screen nobody sees the move; a fall-out is already a disappearance: move at once
            if (immediate || (onlyRejoinWhenOffscreen && !IsVisibleToCamera()))
            {
                fadeAlpha = 0f;
                SetAlpha(0f);
                CompleteWarp();
            }
        }

        private void CompleteWarp()
        {
            if (!pendingWarp.HasValue) return;
            var spot = pendingWarp.Value;
            pendingWarp = null;
            motor.TryWarpTo(spot);
            lastProgressPosition = spot;
            stuckTimer = blockedTimer = farTimer = 0f;
            jumpAttempts = 0;
            trail.Clear();
            history.Clear();
            fadeTarget = 1f;
            if (holdActive && Mathf.Abs(spot.x - holdPoint.x) < .35f && Mathf.Abs(spot.y - holdPoint.y) < 1f)
            {
                holdArrived = true;
                var callback = holdArrivedCallback;
                holdArrivedCallback = null;
                callback?.Invoke();
            }
            else SetState(CompanionFollowState.Wait);
        }

        /// <summary>Returns true while a regroup fade owns the companion.</summary>
        private bool UpdateFade(float dt)
        {
            if (Mathf.Approximately(fadeAlpha, fadeTarget) && !pendingWarp.HasValue)
            {
                if (fadeAlpha >= 1f) return false;
            }
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, dt / .28f);
            SetAlpha(fadeAlpha);
            if (pendingWarp.HasValue && fadeAlpha <= 0f) CompleteWarp();
            return pendingWarp.HasValue || fadeAlpha < .5f;
        }

        private void SetAlpha(float alpha)
        {
            if (rig == null) rig = GetComponent<CutoutRig2D>();
            if (rig != null && rig.IsBuilt) rig.SetAlpha(alpha);
        }

        private bool IsVisibleToCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 p = cam.WorldToViewportPoint(transform.position);
            return p.z > 0f && p.x >= -0.05f && p.x <= 1.05f && p.y >= -0.05f && p.y <= 1.05f;
        }

        private void SetState(CompanionFollowState next)
        {
            if (state == next) return;
            state = next;
            stateTimer = 0f;
            StateChanged?.Invoke(next);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, desiredDistance);
            if (followTarget != null) Gizmos.DrawLine(transform.position, followTarget.position);
            Gizmos.color = new Color(1f, .7f, .2f, .8f);
            for (int i = 0; i < trail.Count; i++)
                Gizmos.DrawWireSphere(trail[i].Feet, trail[i].Takeoff ? .18f : .08f);
        }
    }
}
