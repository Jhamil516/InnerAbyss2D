using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Characters
{
    /// <summary>Ground that moves (bladder platforms, lifts): characters standing on it are carried.</summary>
    public interface IMovingGround2D
    {
        Vector2 Velocity { get; }
    }

    public enum CharacterMovementState
    {
        Idle,
        Run,
        Jump,
        Fall,
        Dash
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(CharacterIdentity2D))]
    public sealed class CharacterMotor2D : MonoBehaviour
    {
        [Header("Input System")]
        [SerializeField] private InputActionAsset gameplayActions;
        [Tooltip("Temporary test selector. Enable this on only one character while testing movement.")]
        [SerializeField] private bool receivesInput;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float maxSpeed = 6f;
        [SerializeField, Min(0f)] private float acceleration = 45f;
        [SerializeField, Min(0f)] private float deceleration = 60f;
        [SerializeField, Min(0.1f)] private float gravityScale = 3.2f;
        [SerializeField, Min(0f)] private float maxFallSpeed = 18f;
        [SerializeField, Min(0f)] private float jumpHeight = 2.5f;

        [Header("Jump feel (forgiving, fluid platforming)")]
        [Tooltip("Seconds after leaving a ledge during which a jump still counts as grounded.")]
        [SerializeField, Range(0f, .3f)] private float coyoteTime = .11f;
        [Tooltip("Seconds a jump pressed just before landing is remembered.")]
        [SerializeField, Range(0f, .3f)] private float jumpBufferTime = .13f;
        [Tooltip("Upward speed kept when the jump button is released early (short hop). Full press keeps full height.")]
        [SerializeField, Range(.1f, 1f)] private float jumpCutMultiplier = .5f;
        [Tooltip("Gravity multiplier near the apex while the button is held (brief hang for air control).")]
        [SerializeField, Range(.2f, 1f)] private float apexGravityMultiplier = .65f;
        [SerializeField, Min(0f)] private float apexSpeedThreshold = 1.4f;

        [Header("Dash")]
        [SerializeField, Min(0f)] private float dashSpeed = 12f;
        [SerializeField, Min(0.01f)] private float dashDuration = 0.16f;
        [SerializeField, Min(0f)] private float dashCooldown = 0.65f;

        [Header("Grounding")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.08f;
        [SerializeField, Range(0f, 1f)] private float minimumGroundNormalY = 0.55f;

        [Header("Visuals and animation")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private InputActionMap gameplayMap;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction dashAction;
        private ContactFilter2D groundFilter;
        private Vector2 moveInput;
        private bool jumpQueued;
        private bool dropThroughQueued;
        private bool dashQueued;
        private bool isGrounded;
        private Collider2D groundedCollider;
        private Collider2D ignoredOneWayCollider;
        private float ignoreOneWayRemaining;
        private bool inputBound;
        private float dashRemaining;
        private float dashCooldownRemaining;
        private float automatedSpeedMultiplier = 1f;
        private int facingDirection = 1;
        private Vector3 visualBaseScale = Vector3.one;

        public CharacterMovementState CurrentState { get; private set; }
        public bool IsGrounded => isGrounded;
        public bool ReceivesInput => receivesInput;
        public int FacingDirection => facingDirection;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public InputActionAsset GameplayActions => gameplayActions;

        /// <summary>When true, player input is ignored (dialogue, pause, death sequence). A downed character is always locked.</summary>
        public bool ControlLocked { get => controlLocked || IsDowned; set => controlLocked = value; }
        private bool controlLocked;
        private InnerAbyss2D.Gameplay.CombatHealth2D ownHealth;
        /// <summary>True while this character's health is at zero (downed): no movement, jumps, dashes, attacks or powers.</summary>
        public bool IsDowned => ownHealth != null && ownHealth.IsDead;
        /// <summary>Extra jumps allowed in the air (Act II double jump = 1, Cero Act III triple = 2).</summary>
        public int ExtraAirJumps { get; set; }
        /// <summary>Upgrade multipliers for the dash (Mutagen tree).</summary>
        public float DashCooldownMultiplier { get; set; } = 1f;
        public float DashSpeedMultiplier { get; set; } = 1f;
        public bool IsDashing => dashRemaining > 0f;

        // feedback only (sound, effects): the movement itself never depends on who listens
        /// <summary>A jump left the ground (0) or used the n-th air jump (1 = double, 2 = Cero's triple jump).</summary>
        public event System.Action<int> Jumped;
        public event System.Action Dashed;
        /// <summary>Back on the ground after a fall; the argument is the fastest fall speed of that flight (units/s).</summary>
        public event System.Action<float> Landed;
        private bool wasGroundedForFeedback = true;
        private float flightTopY;
        private int airJumpsUsed;
        private float carriedVelocityX;
        /// <summary>The collider currently supporting the character (null when airborne).</summary>
        public Collider2D GroundCollider => groundedCollider;
        public float JumpHeight => jumpHeight;
        public float MaxSpeed => maxSpeed;
        private bool airDashUsed;
        private float coyoteRemaining;
        private float jumpBufferRemaining;
        private bool jumpFromInput;
        private bool playerJumpRising;
        private float playerJumpTime;

        private void Awake()
        {
            CacheComponents();
            ConfigureBody();
            CacheVisuals();
            ConfigureGroundFilter();
            ResolveActions();
        }

        private void OnEnable()
        {
            if (body == null) CacheComponents();
            ResolveActions();
            RefreshInputOwnership();
        }

        private void OnDisable()
        {
            UnbindInput();
            if (bodyCollider != null && ignoredOneWayCollider != null)
                Physics2D.IgnoreCollision(bodyCollider, ignoredOneWayCollider, false);
            ignoredOneWayCollider = null;
        }

        private void OnValidate()
        {
            maxSpeed = Mathf.Max(0f, maxSpeed);
            acceleration = Mathf.Max(0f, acceleration);
            deceleration = Mathf.Max(0f, deceleration);
            gravityScale = Mathf.Max(0.1f, gravityScale);
            maxFallSpeed = Mathf.Max(0f, maxFallSpeed);
            jumpHeight = Mathf.Max(0f, jumpHeight);
            dashSpeed = Mathf.Max(0f, dashSpeed);
            dashDuration = Mathf.Max(0.01f, dashDuration);
            dashCooldown = Mathf.Max(0f, dashCooldown);
            groundCheckDistance = Mathf.Max(0.01f, groundCheckDistance);

            if (Application.isPlaying && isActiveAndEnabled)
                RefreshInputOwnership();
        }

        private void Update()
        {
            if (receivesInput && ControlLocked)
                moveInput = Vector2.zero;
            else if (receivesInput && moveAction != null)
            {
                moveInput = moveAction.ReadValue<Vector2>();
                moveInput.y = 0f;
                moveInput.x = Mathf.Clamp(moveInput.x, -1f, 1f);
            }

            if (dashCooldownRemaining > 0f)
                dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - Time.deltaTime);

            UpdateFacing();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            if (IsDowned)
            {
                // a downed body never acts on input that was queued before the blow (buffered jump, dash, drop)
                jumpQueued = false;
                jumpBufferRemaining = 0f;
                dashQueued = false;
                dropThroughQueued = false;
                moveInput = Vector2.zero;
            }
            UpdateDroppedCollision();
            UpdateGrounded();
            // the fall is measured by the height dropped since the top of the flight (the speed at the impact)
            if (!isGrounded)
            {
                if (wasGroundedForFeedback) flightTopY = body.position.y;
                else flightTopY = Mathf.Max(flightTopY, body.position.y);
            }
            else if (!wasGroundedForFeedback)
            {
                float drop = flightTopY - body.position.y;
                float g = Mathf.Abs(Physics2D.gravity.y) * gravityScale;
                if (drop > .3f) Landed?.Invoke(Mathf.Min(Mathf.Sqrt(2f * g * drop), maxFallSpeed));
            }
            wasGroundedForFeedback = isGrounded;
            if (isGrounded && body.linearVelocity.y <= .01f) coyoteRemaining = coyoteTime;
            else coyoteRemaining = Mathf.Max(0f, coyoteRemaining - Time.fixedDeltaTime);

            if (dropThroughQueued)
            {
                dropThroughQueued = false;
                jumpBufferRemaining = 0f;
                TryDropThrough();
            }
            else if (jumpQueued || jumpBufferRemaining > 0f)
            {
                if (jumpQueued)
                {
                    jumpQueued = false;
                    jumpBufferRemaining = Mathf.Max(jumpBufferTime, Time.fixedDeltaTime * 1.5f);
                }
                if (isGrounded || coyoteRemaining > 0f)
                {
                    PerformJump();
                    Jumped?.Invoke(0);
                }
                else if (airJumpsUsed < ExtraAirJumps)
                {
                    airJumpsUsed++;
                    PerformJump();
                    Jumped?.Invoke(airJumpsUsed);
                }
                else
                {
                    jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - Time.fixedDeltaTime);
                    if (jumpBufferRemaining <= 0f) jumpFromInput = false;
                }
            }

            UpdateJumpShape();

            if (dashQueued)
            {
                dashQueued = false;
                if (dashCooldownRemaining <= 0f && dashRemaining <= 0f && (isGrounded || !airDashUsed))
                {
                    if (!isGrounded) airDashUsed = true;
                    BeginDash();
                }
            }

            if (dashRemaining > 0f)
            {
                dashRemaining = Mathf.Max(0f, dashRemaining - Time.fixedDeltaTime);
                body.linearVelocity = new Vector2(facingDirection * dashSpeed * DashSpeedMultiplier, LimitFallSpeed(body.linearVelocity.y));
                carriedVelocityX = 0f;
                return;
            }

            var velocity = body.linearVelocity;
            float targetSpeed = moveInput.x * maxSpeed * (receivesInput ? 1f : automatedSpeedMultiplier);
            float rate = Mathf.Abs(targetSpeed) > 0.001f ? acceleration : deceleration;
            Vector2 carry = isGrounded && groundedCollider != null && groundedCollider.TryGetComponent(out IMovingGround2D ground)
                ? ground.Velocity : Vector2.zero;
            velocity.x = Mathf.MoveTowards(velocity.x - carriedVelocityX, targetSpeed, rate * Time.fixedDeltaTime) + carry.x;
            carriedVelocityX = carry.x;
            if (carry.y < 0f && velocity.y <= .01f) velocity.y = carry.y; // stay on descending lifts
            velocity.y = LimitFallSpeed(velocity.y);
            body.linearVelocity = velocity;
        }

        private void CacheComponents()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            ownHealth = GetComponent<InnerAbyss2D.Gameplay.CombatHealth2D>();
        }

        private void ConfigureBody()
        {
            if (body == null || bodyCollider == null) return;
            body.gravityScale = gravityScale;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        private void CacheVisuals()
        {
            if (visualRoot == null)
            {
                var found = transform.Find("VisualRoot") ?? transform.Find("CharacterVisualRoot");
                if (found != null) visualRoot = found;
            }
            if (visualRoot != null) visualBaseScale = visualRoot.localScale;
            if (animator == null && visualRoot != null) animator = visualRoot.GetComponent<Animator>();
        }

        private void ConfigureGroundFilter()
        {
            groundFilter = new ContactFilter2D();
            groundFilter.useTriggers = false;
            groundFilter.SetLayerMask(groundLayers);
        }

        private void ResolveActions()
        {
            if (gameplayActions == null) return;
            gameplayMap = gameplayActions.FindActionMap("Gameplay", false);
            if (gameplayMap == null) return;
            moveAction = gameplayMap.FindAction("Move", false);
            jumpAction = gameplayMap.FindAction("Jump", false);
            dashAction = gameplayMap.FindAction("Dash", false);
        }

        private void RefreshInputOwnership()
        {
            if (gameplayMap == null) ResolveActions();
            if (gameplayMap == null) return;

            if (receivesInput && !inputBound)
            {
                if (moveAction == null || jumpAction == null || dashAction == null)
                {
                    Debug.LogError($"{name}: InputActionAsset must contain Gameplay/Move, Gameplay/Jump, and Gameplay/Dash.", this);
                    return;
                }
                moveAction.Enable();
                jumpAction.performed += OnJumpPerformed;
                dashAction.performed += OnDashPerformed;
                jumpAction.Enable();
                dashAction.Enable();
                inputBound = true;
            }
            else if (!receivesInput && inputBound)
            {
                UnbindInput();
            }
        }

        public void SetPlayerInputEnabled(bool enabled)
        {
            if (receivesInput == enabled)
            {
                RefreshInputOwnership();
                return;
            }

            receivesInput = enabled;
            moveInput = Vector2.zero;
            jumpQueued = false;
            jumpBufferRemaining = 0f;
            playerJumpRising = false;
            dashQueued = false;
            automatedSpeedMultiplier = 1f;
            RefreshInputOwnership();
        }

        public void SetAutomatedInput(float horizontal, bool requestJump = false, float speedMultiplier = 1f)
        {
            if (receivesInput) return;
            moveInput = new Vector2(Mathf.Clamp(horizontal, -1f, 1f), 0f);
            automatedSpeedMultiplier = Mathf.Max(1f, speedMultiplier);
            if (requestJump && isGrounded) jumpQueued = true;
        }

        /// <summary>
        /// AI air jump (double / triple jump of the companion): queued like the player's, only while airborne and with an
        /// air jump left. SetAutomatedInput only queues jumps from the ground, so the companion used to plan with a reach
        /// it could never use.
        /// </summary>
        public bool TryAutomatedAirJump()
        {
            if (receivesInput || isGrounded || jumpQueued || airJumpsUsed >= ExtraAirJumps) return false;
            jumpQueued = true;
            return true;
        }

        /// <summary>Automated vertical intent (AI / scripted): e.g. hold down to sink inside an air current.</summary>
        public void SetAutomatedVertical(float vertical)
        {
            if (receivesInput) return;
            moveInput = new Vector2(moveInput.x, Mathf.Clamp(vertical, -1f, 1f));
        }

        /// <summary>Turns the character without moving it (scripted scenes, AI waiting).</summary>
        public void FaceDirection(int direction)
        {
            if (direction == 0) return;
            facingDirection = direction > 0 ? 1 : -1;
            if (visualRoot != null)
                visualRoot.localScale = new Vector3(Mathf.Abs(visualBaseScale.x) * facingDirection, visualBaseScale.y, visualBaseScale.z);
        }

        public bool TryWarpTo(Vector2 position)
        {
            if (body == null) CacheComponents();
            if (body == null) return false;

            body.position = position;
            body.linearVelocity = Vector2.zero;
            moveInput = Vector2.zero;
            dashQueued = false;
            jumpQueued = false;
            jumpBufferRemaining = 0f;
            playerJumpRising = false;
            dashRemaining = 0f;
            Physics2D.SyncTransforms();
            UpdateGrounded();
            return true;
        }

        /// <summary>Overrides the body velocity once (evade hop, knock-up). Cancels an active dash.</summary>
        public void ApplyImpulseVelocity(Vector2 velocity)
        {
            if (body == null) CacheComponents();
            if (body == null) return;
            dashRemaining = 0f;
            playerJumpRising = false;
            body.linearVelocity = velocity;
        }

        /// <summary>Current move input (player or automated), e.g. to read "hold down" inside an air current.</summary>
        public Vector2 MoveInput => moveInput;

        /// <summary>
        /// Air current (Acto II): eases the vertical speed toward <paramref name="targetVy"/> while inside the
        /// column, keeping horizontal control. A dash is never interrupted.
        /// </summary>
        public void ApplyAirCurrent(float targetVy, float acceleration, float dt)
        {
            if (body == null) CacheComponents();
            if (body == null || dashRemaining > 0f) return;
            var v = body.linearVelocity;
            // the column holds the body against its own gravity, then eases it toward the current's speed
            v.y += Mathf.Abs(Physics2D.gravity.y) * body.gravityScale * dt;
            v.y = Mathf.MoveTowards(v.y, targetVy, acceleration * dt);
            body.linearVelocity = v;
        }

        /// <summary>Sets an upward velocity (e.g. down-strike rebound) without touching horizontal control.</summary>
        public void ApplyBounce(float upwardSpeed)
        {
            if (body == null) CacheComponents();
            if (body == null || upwardSpeed <= 0f) return;
            dashRemaining = 0f;
            playerJumpRising = false;
            body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(body.linearVelocity.y, upwardSpeed));
        }

        public bool TryDropThrough()
        {
            if (!isGrounded || bodyCollider == null || groundedCollider == null)
                return false;

            var effector = groundedCollider.GetComponent<PlatformEffector2D>();
            if (effector == null || !effector.useOneWay)
                return false;

            if (ignoredOneWayCollider != null && ignoredOneWayCollider != groundedCollider)
                Physics2D.IgnoreCollision(bodyCollider, ignoredOneWayCollider, false);

            ignoredOneWayCollider = groundedCollider;
            Physics2D.IgnoreCollision(bodyCollider, ignoredOneWayCollider, true);
            ignoreOneWayRemaining = .9f;
            groundedCollider = null;
            isGrounded = false;
            body.linearVelocity = new Vector2(body.linearVelocity.x, -1.2f);
            return true;
        }

        private void UpdateDroppedCollision()
        {
            if (ignoredOneWayCollider == null) return;
            ignoreOneWayRemaining -= Time.fixedDeltaTime;
            if (bodyCollider.bounds.max.y < ignoredOneWayCollider.bounds.min.y - .04f || ignoreOneWayRemaining <= 0f)
            {
                Physics2D.IgnoreCollision(bodyCollider, ignoredOneWayCollider, false);
                ignoredOneWayCollider = null;
            }
        }

        private void UnbindInput()
        {
            if (!inputBound) return;
            jumpAction.performed -= OnJumpPerformed;
            dashAction.performed -= OnDashPerformed;
            moveAction.Disable();
            jumpAction.Disable();
            dashAction.Disable();
            inputBound = false;
            moveInput = Vector2.zero;
            jumpQueued = false;
            jumpBufferRemaining = 0f;
            playerJumpRising = false;
            dashQueued = false;
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (!receivesInput || ControlLocked) return;
            if (moveAction != null && moveAction.ReadValue<Vector2>().y < -.5f)
                dropThroughQueued = true;
            else
            {
                jumpQueued = true;
                jumpFromInput = true;
            }
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            if (receivesInput && !ControlLocked) dashQueued = true;
        }

        private void UpdateGrounded()
        {
            if (bodyCollider == null) return;
            int hitCount = bodyCollider.Cast(Vector2.down, groundFilter, groundHits, groundCheckDistance);
            isGrounded = false;
            groundedCollider = null;
            for (int i = 0; i < hitCount; i++)
            {
                if (groundHits[i].normal.y >= minimumGroundNormalY)
                {
                    isGrounded = true;
                    groundedCollider = groundHits[i].collider;
                    break;
                }
            }
            if (isGrounded && body != null && body.linearVelocity.y <= .01f)
            {
                airJumpsUsed = 0;
                airDashUsed = false;
            }
        }

        private void PerformJump()
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y) * gravityScale;
            float jumpVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpVelocity);
            isGrounded = false;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            playerJumpRising = jumpFromInput && receivesInput;
            playerJumpTime = 0f;
            jumpFromInput = false;
        }

        /// <summary>
        /// Player jumps only: releasing the button early cuts the rise (short hop) and holding it gives a
        /// brief low-gravity hang at the apex. A fully held jump keeps the authored jumpHeight, so level
        /// reachability (tests use jumpHeight) is unchanged; AI/automated jumps are always full ballistic.
        /// </summary>
        private void UpdateJumpShape()
        {
            float scale = gravityScale;
            if (playerJumpRising)
            {
                bool held = receivesInput && !ControlLocked && jumpAction != null && jumpAction.IsPressed();
                float vy = body.linearVelocity.y;
                playerJumpTime += Time.fixedDeltaTime;
                if (isGrounded && vy <= .01f) playerJumpRising = false;
                else if (!held && playerJumpTime >= .07f) // a minimum hop even for a single-frame tap
                {
                    if (vy > 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, vy * jumpCutMultiplier);
                    playerJumpRising = false;
                }
                else if (Mathf.Abs(vy) < apexSpeedThreshold) scale *= apexGravityMultiplier;
                else if (vy < -apexSpeedThreshold) playerJumpRising = false;
            }
            if (!Mathf.Approximately(body.gravityScale, scale)) body.gravityScale = scale;
        }

        private void BeginDash()
        {
            if (moveInput.x != 0f)
                facingDirection = moveInput.x > 0f ? 1 : -1;
            dashRemaining = dashDuration;
            dashCooldownRemaining = dashCooldown * Mathf.Max(.1f, DashCooldownMultiplier);
            body.linearVelocity = new Vector2(facingDirection * dashSpeed * DashSpeedMultiplier, body.linearVelocity.y);
            Dashed?.Invoke();
        }

        private float LimitFallSpeed(float verticalSpeed)
        {
            return Mathf.Max(verticalSpeed, -maxFallSpeed);
        }

        private void UpdateFacing()
        {
            if (dashRemaining > 0f || Mathf.Abs(moveInput.x) < 0.01f || visualRoot == null) return;
            facingDirection = moveInput.x > 0f ? 1 : -1;
            visualRoot.localScale = new Vector3(Mathf.Abs(visualBaseScale.x) * facingDirection, visualBaseScale.y, visualBaseScale.z);
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;
            float horizontalSpeed = body != null ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float verticalSpeed = body != null ? body.linearVelocity.y : 0f;
            bool dashing = dashRemaining > 0f;

            animator.SetFloat("Speed", horizontalSpeed);
            animator.SetFloat("VerticalSpeed", verticalSpeed);
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetBool("IsDashing", dashing);

            if (dashing) CurrentState = CharacterMovementState.Dash;
            else if (!isGrounded) CurrentState = verticalSpeed > 0.05f ? CharacterMovementState.Jump : CharacterMovementState.Fall;
            else if (horizontalSpeed > 0.05f) CurrentState = CharacterMovementState.Run;
            else CurrentState = CharacterMovementState.Idle;
        }

        private void OnCollisionEnter2D(Collision2D collision) => CheckCollisionGround(collision);
        private void OnCollisionStay2D(Collision2D collision) => CheckCollisionGround(collision);

        private void CheckCollisionGround(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (contact.normal.y >= minimumGroundNormalY && ((1 << collision.gameObject.layer) & groundLayers.value) != 0)
                {
                    isGrounded = true;
                    groundedCollider = collision.otherCollider;
                    return;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            var capsule = GetComponent<Collider2D>();
            if (capsule == null) return;
            Gizmos.color = isGrounded ? Color.green : Color.yellow;
            var bounds = capsule.bounds;
            Gizmos.DrawLine(new Vector3(bounds.min.x, bounds.min.y, transform.position.z), new Vector3(bounds.min.x, bounds.min.y - groundCheckDistance, transform.position.z));
            Gizmos.DrawLine(new Vector3(bounds.max.x, bounds.min.y, transform.position.z), new Vector3(bounds.max.x, bounds.min.y - groundCheckDistance, transform.position.z));
        }
    }
}
