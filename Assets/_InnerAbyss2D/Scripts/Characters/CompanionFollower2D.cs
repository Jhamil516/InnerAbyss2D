using UnityEngine;

namespace InnerAbyss2D.Characters
{
    public enum CompanionFollowState { Follow, Wait, Jump, Stuck, Recover }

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

        private readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
        private readonly Collider2D[] overlapHits = new Collider2D[12];
        private CharacterMotor2D motor;
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private Transform followTarget;
        private CharacterMotor2D targetMotor;
        private ContactFilter2D groundFilter;
        private ContactFilter2D obstacleFilter;
        private CompanionFollowState state;
        private float jumpCooldownRemaining;
        private float jumpDecisionRemaining;
        private float stuckTimer;
        private float recoveryCooldownRemaining;
        private float stateTimer;
        private float obstructionTimer;
        private Vector2 lastProgressPosition;
        private bool attemptedObstacleJump;

        public Transform FollowTarget => followTarget;
        public CompanionFollowState State => state;

        private void Awake()
        {
            motor = GetComponent<CharacterMotor2D>();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            lastProgressPosition = body.position;
            RefreshFilters();
        }

        private void OnValidate()
        {
            startFollowingDistance = Mathf.Max(stopFollowingDistance + 0.1f, startFollowingDistance);
            maximumJumpHeight = Mathf.Max(0.1f, maximumJumpHeight);
            RefreshFilters();
        }

        private void RefreshFilters()
        {
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(groundLayers);
            obstacleFilter = new ContactFilter2D { useTriggers = false };
            obstacleFilter.SetLayerMask(obstacleLayers);
        }

        private void OnDisable()
        {
            if (motor != null && !motor.ReceivesInput) motor.SetAutomatedInput(0f);
            stuckTimer = 0f;
            state = CompanionFollowState.Wait;
        }

        public void SetFollowTarget(Transform target, CharacterMotor2D targetCharacter)
        {
            followTarget = target;
            targetMotor = targetCharacter;
            stuckTimer = 0f;
            attemptedObstacleJump = false;
            state = CompanionFollowState.Wait;
            if (body != null) lastProgressPosition = body.position;
        }

        private void Update()
        {
            if (motor == null || body == null || followTarget == null || targetMotor == null || motor.ReceivesInput)
            {
                if (motor != null && !motor.ReceivesInput) motor.SetAutomatedInput(0f);
                return;
            }

            float dt = Time.deltaTime;
            jumpCooldownRemaining = Mathf.Max(0f, jumpCooldownRemaining - dt);
            jumpDecisionRemaining = Mathf.Max(0f, jumpDecisionRemaining - dt);
            recoveryCooldownRemaining = Mathf.Max(0f, recoveryCooldownRemaining - dt);
            stateTimer += dt;

            Vector2 delta = (Vector2)followTarget.position - body.position;
            float separation = delta.magnitude;
            if (state == CompanionFollowState.Wait && separation > startFollowingDistance)
                SetState(CompanionFollowState.Follow);
            else if ((state == CompanionFollowState.Follow || state == CompanionFollowState.Jump) && separation <= stopFollowingDistance)
                SetState(CompanionFollowState.Wait);

            if (state == CompanionFollowState.Wait)
            {
                motor.SetAutomatedInput(0f);
                TrackProgress(false, separation, dt);
                return;
            }

            float horizontal = delta.x;
            float distanceX = Mathf.Abs(horizontal);
            float direction = distanceX > desiredDistance ? Mathf.Sign(horizontal) : 0f;
            bool grounded = motor.IsGrounded;
            bool obstacleAhead = direction != 0f && HasObstacleAhead(direction);
            bool safeLanding = direction != 0f && HasGroundAhead(direction, obstacleProbeDistance + ledgeProbeDistance);
            bool targetGrounded = targetMotor.IsGrounded;
            float verticalDelta = followTarget.position.y - transform.position.y;
            bool targetPlatformReachable = targetGrounded
                && verticalDelta <= maximumJumpHeight
                && verticalDelta >= -maximumJumpHeight
                && distanceX <= maximumJumpHorizontalDistance;
            bool targetHigher = targetPlatformReachable && verticalDelta > 0.35f;
            bool gapToTarget = targetPlatformReachable && !safeLanding && verticalDelta >= -0.35f;

            if (grounded && verticalDelta < -0.8f && distanceX <= maximumJumpHorizontalDistance * 1.5f
                && motor.TryDropThrough())
            {
                SetState(CompanionFollowState.Follow);
                motor.SetAutomatedInput(direction, false, catchUpSpeedMultiplier);
                TrackProgress(true, separation, dt);
                return;
            }

            bool dangerousLedge = direction != 0f && grounded
                && !HasGroundAhead(direction, ledgeProbeDistance) && !targetPlatformReachable;
            bool canJump = grounded && jumpCooldownRemaining <= 0f && jumpDecisionRemaining <= 0f
                && HasHeadroom() && distanceX <= maximumJumpHorizontalDistance
                && (obstacleAhead || targetHigher || gapToTarget);

            if (state == CompanionFollowState.Recover)
            {
                motor.SetAutomatedInput(0f);
                TrackProgress(false, separation, dt);
                if (recoveryCooldownRemaining <= 0f && separation >= maximumFollowDistance)
                    TrySafeRejoin();
                else if (separation <= startFollowingDistance)
                    SetState(CompanionFollowState.Wait);
                return;
            }

            if (state == CompanionFollowState.Stuck)
            {
                if (!obstacleAhead && !dangerousLedge)
                {
                    SetState(CompanionFollowState.Follow);
                }
                else if (canJump && !attemptedObstacleJump)
                {
                    RequestJump(direction);
                    motor.SetAutomatedInput(direction, true, catchUpSpeedMultiplier);
                    TrackProgress(true, separation, dt);
                    return;
                }
                else
                {
                    motor.SetAutomatedInput(0f);
                    TrackProgress(false, separation, dt);
                    if (separation >= maximumFollowDistance && recoveryCooldownRemaining <= 0f)
                        SetState(CompanionFollowState.Recover);
                    return;
                }
            }

            if (canJump)
            {
                RequestJump(direction);
                motor.SetAutomatedInput(direction, true, catchUpSpeedMultiplier);
                TrackProgress(true, separation, dt);
                return;
            }

            if (obstacleAhead)
                obstructionTimer += dt;
            else
            {
                obstructionTimer = 0f;
                attemptedObstacleJump = false;
            }

            if (dangerousLedge && !safeLanding)
            {
                SetState(CompanionFollowState.Wait);
                motor.SetAutomatedInput(0f);
                TrackProgress(false, separation, dt);
                return;
            }

            if (direction != 0f && !obstacleAhead)
                state = CompanionFollowState.Follow;
            else if (obstacleAhead && obstructionTimer >= jumpDecisionInterval)
                SetState(CompanionFollowState.Stuck);

            motor.SetAutomatedInput(state == CompanionFollowState.Follow ? direction : 0f, false, catchUpSpeedMultiplier);
            TrackProgress(state == CompanionFollowState.Follow && direction != 0f, separation, dt);

            if (stuckTimer >= stuckDetectionTime)
            {
                SetState(CompanionFollowState.Stuck);
            }
            if (separation >= maximumFollowDistance && recoveryCooldownRemaining <= 0f)
                SetState(CompanionFollowState.Recover);
        }

        private void RequestJump(float direction)
        {
            if (!motor.IsGrounded || jumpCooldownRemaining > 0f) return;
            jumpCooldownRemaining = jumpCooldown;
            jumpDecisionRemaining = jumpDecisionInterval;
            attemptedObstacleJump = true;
            obstructionTimer = 0f;
            SetState(CompanionFollowState.Jump);
        }

        private bool HasObstacleAhead(float direction)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 origin = new Vector2(direction > 0 ? b.max.x : b.min.x, b.min.y + Mathf.Min(b.extents.y * 0.55f, 0.3f));
            return Physics2D.Raycast(origin, Vector2.right * direction, obstacleProbeDistance, obstacleLayers).collider != null;
        }

        private bool HasGroundAhead(float direction, float distance)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + distance), b.min.y + 0.12f);
            return Physics2D.Raycast(origin, Vector2.down, 0.35f, groundLayers).collider != null;
        }

        private bool HasHeadroom()
        {
            Bounds b = bodyCollider.bounds;
            Vector2 size = new Vector2(Mathf.Max(0.1f, b.size.x * 0.8f), headroom);
            Vector2 center = new Vector2(b.center.x, b.max.y + headroom * 0.5f);
            return Physics2D.OverlapBox(center, size, 0f, obstacleLayers) == null;
        }

        private void TrackProgress(bool tryingToMove, float separation, float dt)
        {
            if (Vector2.Distance(body.position, lastProgressPosition) >= stuckProgressDistance)
            {
                lastProgressPosition = body.position;
                stuckTimer = 0f;
            }
            else if (tryingToMove && separation > minimumStuckDistance)
                stuckTimer += dt;
            else
                stuckTimer = 0f;
        }

        [SerializeField, Min(0.5f)] private float minimumStuckDistance = 3f;

        /// <summary>
        /// Warps the companion beside its follow target even when visible. Used by hazards so a
        /// companion AI mistake never ends the run. Returns false if no clear ground was found.
        /// </summary>
        public bool ForceSafeRejoin()
        {
            if (followTarget == null || targetMotor == null || motor == null || bodyCollider == null)
                return false;
            return TrySafeRejoin(ignoreVisibility: true);
        }

        private bool TrySafeRejoin(bool ignoreVisibility = false)
        {
            if (!ignoreVisibility && onlyRejoinWhenOffscreen && IsVisibleToCamera()) return false;
            recoveryCooldownRemaining = recoveryCooldown;
            float behind = targetMotor.FacingDirection == 0 ? -1f : -targetMotor.FacingDirection;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? behind : -behind;
                float x = followTarget.position.x + side * recoverySpacing;
                Vector2 origin = new Vector2(x, followTarget.position.y + recoveryGroundSearch);
                RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, recoveryGroundSearch * 2f, groundLayers);
                if (hit.collider == null || hit.collider.isTrigger) continue;
                float bottomOffset = transform.position.y - bodyCollider.bounds.min.y;
                Vector2 candidate = new Vector2(x, hit.point.y + bottomOffset + 0.04f);
                if (!HasClearRecoverySpace(candidate, hit.point.y)) continue;
                if (motor.TryWarpTo(candidate))
                {
                    stuckTimer = 0f;
                    lastProgressPosition = candidate;
                    SetState(CompanionFollowState.Wait);
                    return true;
                }
            }
            return false;
        }

        private bool IsVisibleToCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 p = cam.WorldToViewportPoint(transform.position);
            return p.z > 0f && p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;
        }

        private bool HasClearRecoverySpace(Vector2 position, float groundY)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 size = new Vector2(b.size.x * 0.8f, b.size.y * 0.8f);
            Vector2 center = position + (Vector2)(bodyCollider.bounds.center - transform.position);
            int count = Physics2D.OverlapBox(center, size, 0f, obstacleFilter, overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit != null && hit != bodyCollider && !hit.isTrigger && hit.bounds.max.y > groundY + 0.12f)
                    return false;
            }
            return true;
        }

        private void SetState(CompanionFollowState next)
        {
            if (state == next) return;
            state = next;
            stateTimer = 0f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, desiredDistance);
            if (followTarget != null) Gizmos.DrawLine(transform.position, followTarget.position);
        }
    }
}
