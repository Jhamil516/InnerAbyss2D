using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    public enum MeleeDirection2D { Forward, Up, Down }

    /// <summary>World objects that react to a sword cut (tendril veils, fibrous seals).</summary>
    public interface ISwordCuttable2D
    {
        void OnSwordCut(MeleeAttack2D attacker, Vector2 direction);
    }

    /// <summary>
    /// Single readable sword strikes (no long combos). Each swing has a short wind-up, an active
    /// window in which the hitbox is tested every frame (one hit per target per swing), and the
    /// remaining cooldown as recovery. Holding up attacks upward; holding down while airborne
    /// performs a down-strike that rebounds the attacker when it connects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeAttack2D : MonoBehaviour
    {
        [SerializeField] private InputActionAsset gameplayActions;
        [SerializeField] private CharacterMotor2D motor;
        [SerializeField] private Animator animator;
        [SerializeField, Min(1)] private int damage = 2;
        [SerializeField, Min(.05f)] private float cooldown = .42f;
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.15f, .9f);
        [SerializeField] private Vector2 hitboxOffset = new Vector2(.65f, .15f);

        [Header("Timing (proposed values, tune in Play Mode)")]
        [Tooltip("Delay between the press and the first frame that can hit, so damage matches the visible cut.")]
        [SerializeField, Min(0f)] private float windupSeconds = .08f;
        [SerializeField, Min(.02f)] private float activeSeconds = .1f;

        [Header("Directional strikes")]
        [SerializeField, Range(.2f, .95f)] private float verticalInputThreshold = .5f;
        [SerializeField] private Vector2 verticalHitboxSize = new Vector2(1f, 1.2f);
        [SerializeField, Min(0f)] private float verticalHitboxDistance = .95f;
        [SerializeField, Min(0f)] private float downStrikeBounceSpeed = 9f;

        private InputAction attackAction;
        private InputAction moveAction;
        private float nextAttackTime;
        private float windupRemaining;
        private float activeRemaining;
        private MeleeDirection2D swingDirection;
        private int swingFacing = 1;
        private bool bouncedThisSwing;
        private readonly HashSet<CombatHealth2D> hitThisSwing = new HashSet<CombatHealth2D>();
        private readonly HashSet<ISwordCuttable2D> cutThisSwing = new HashSet<ISwordCuttable2D>();
        private static readonly int AttackTrigger = Animator.StringToHash("Attack1");

        public bool IsSwinging => windupRemaining > 0f || activeRemaining > 0f;
        /// <summary>
        /// False while the character has no weapon (Cero before Kael hands him a sister sword).
        /// Attacks are refused at the source, so no animation, hitbox or energy gain can happen.
        /// </summary>
        public bool WeaponAvailable { get; set; } = true;
        /// <summary>Raised when the player presses attack without a weapon (HUD feedback).</summary>
        public event System.Action AttackRefusedNoWeapon;
        /// <summary>Damage multiplier for AI-driven swings (companion assist).</summary>
        public float AutomatedDamageScale { get; set; } = .5f;
        private bool automatedSwing;
        /// <summary>Mutagen upgrade bonus (Kael Combat branch).</summary>
        public int DamageBonus { get; set; }
        public event System.Action<CombatHealth2D> HitLanded;
        /// <summary>Raised when a swing begins (animation sync).</summary>
        public event System.Action<MeleeDirection2D> SwingStarted;
        public float WindupSeconds => windupSeconds;
        public float ActiveSeconds => activeSeconds;

        /// <summary>Aligns the forward hitbox with the articulated sword reach (feet-origin units).</summary>
        public void ConfigureHitbox(Vector2 size, Vector2 offset, Vector2 verticalSize, float verticalDistance)
        {
            hitboxSize = size;
            hitboxOffset = offset;
            verticalHitboxSize = verticalSize;
            verticalHitboxDistance = verticalDistance;
        }
        public MeleeDirection2D SwingDirection => swingDirection;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<CharacterMotor2D>();
            if (animator == null)
            {
                var root = transform.Find("VisualRoot") ?? transform.Find("CharacterVisualRoot");
                if (root != null) animator = root.GetComponent<Animator>();
            }
            if (gameplayActions == null)
                gameplayActions = Resources.Load<InputActionAsset>("InnerAbyss2D");
        }

        private void OnEnable()
        {
            if (gameplayActions == null) return;
            attackAction = gameplayActions.FindAction("Gameplay/Attack", false);
            moveAction = gameplayActions.FindAction("Gameplay/Move", false);
            if (attackAction == null)
            {
                Debug.LogError("MeleeAttack2D requires Gameplay/Attack in InnerAbyss2D.inputactions.", this);
                return;
            }
            attackAction.performed += OnAttackPerformed;
            attackAction.Enable();
        }

        private void OnDisable()
        {
            if (attackAction != null) attackAction.performed -= OnAttackPerformed;
            windupRemaining = 0f;
            activeRemaining = 0f;
        }

        public bool TryAttack()
        {
            if (motor == null || !motor.ReceivesInput || motor.ControlLocked || Time.time < nextAttackTime)
                return false;
            if (!WeaponAvailable)
            {
                AttackRefusedNoWeapon?.Invoke();
                return false;
            }
            automatedSwing = false;
            return BeginSwing(ReadDirection());
        }

        /// <summary>
        /// AI swing used by the companion. Same wind-up/active timing and hitbox as the player's,
        /// reduced damage, never available without a weapon.
        /// </summary>
        public bool TryAutomatedAttack(MeleeDirection2D direction = MeleeDirection2D.Forward)
        {
            if (motor == null || motor.ReceivesInput || !WeaponAvailable || Time.time < nextAttackTime) return false;
            automatedSwing = true;
            return BeginSwing(direction);
        }

        private bool BeginSwing(MeleeDirection2D direction)
        {
            if (TryGetComponent(out ProtagonistDefense2D defense) && defense.IsGuarding) return false;
            var ownHealth = GetComponent<CombatHealth2D>();
            if (ownHealth != null && ownHealth.IsDead) return false;

            nextAttackTime = Time.time + Mathf.Max(cooldown, windupSeconds + activeSeconds);
            hitThisSwing.Clear();
            cutThisSwing.Clear();
            bouncedThisSwing = false;
            swingFacing = motor.FacingDirection == 0 ? 1 : motor.FacingDirection;
            swingDirection = direction;
            windupRemaining = windupSeconds;
            activeRemaining = activeSeconds;
            if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(AttackTrigger);
            SwingStarted?.Invoke(swingDirection);
            if (windupRemaining <= 0f) ResolveHits();
            return true;
        }

        private void Update()
        {
            if (windupRemaining > 0f)
            {
                windupRemaining -= Time.deltaTime;
                if (windupRemaining > 0f) return;
            }
            if (activeRemaining > 0f)
            {
                ResolveHits();
                activeRemaining -= Time.deltaTime;
            }
        }

        private MeleeDirection2D ReadDirection()
        {
            if (moveAction == null) return MeleeDirection2D.Forward;
            float y = moveAction.ReadValue<Vector2>().y;
            if (y >= verticalInputThreshold) return MeleeDirection2D.Up;
            if (y <= -verticalInputThreshold && !motor.IsGrounded) return MeleeDirection2D.Down;
            return MeleeDirection2D.Forward;
        }

        private void GetHitbox(MeleeDirection2D direction, int facing, out Vector2 center, out Vector2 size)
        {
            Vector2 origin = transform.position;
            switch (direction)
            {
                case MeleeDirection2D.Up:
                    center = origin + new Vector2(0f, hitboxOffset.y + verticalHitboxDistance);
                    size = verticalHitboxSize;
                    break;
                case MeleeDirection2D.Down:
                    center = origin + new Vector2(0f, -verticalHitboxDistance * .75f);
                    size = verticalHitboxSize;
                    break;
                default:
                    center = origin + new Vector2(hitboxOffset.x * facing, hitboxOffset.y);
                    size = hitboxSize;
                    break;
            }
        }

        private void ResolveHits()
        {
            GetHitbox(swingDirection, swingFacing, out Vector2 center, out Vector2 size);
            var hits = Physics2D.OverlapBoxAll(center, size, 0f);
            foreach (var hit in hits)
            {
                if (hit != null && hit.GetComponentInParent<ISwordCuttable2D>() is ISwordCuttable2D cuttable && cutThisSwing.Add(cuttable))
                {
                    cuttable.OnSwordCut(this, new Vector2(swingFacing, 0f));
                    continue;
                }
                var health = hit != null ? hit.GetComponentInParent<CombatHealth2D>() : null;
                if (health == null || health.Team == CombatTeam2D.Protagonists || !hitThisSwing.Add(health)) continue;

                Vector2 push = swingDirection switch
                {
                    MeleeDirection2D.Up => new Vector2(swingFacing * .4f, 1.4f),
                    MeleeDirection2D.Down => new Vector2(swingFacing * .4f, -.6f),
                    _ => new Vector2(swingFacing * 1.6f, .55f)
                };
                int amount = damage + DamageBonus;
                if (automatedSwing) amount = Mathf.Max(1, Mathf.RoundToInt(amount * AutomatedDamageScale));
                bool landed = health.ApplyDamage(amount, CombatTeam2D.Protagonists, push, this);
                if (landed && !automatedSwing)
                {
                    // the hit charges the reserve of whoever swung (a swing begun just before a Tab stays theirs)
                    var who = GetComponent<CharacterIdentity2D>();
                    GameSession.AddEnergyCharge(BalanceConfig.EnergyPerHit, who != null && who.Id == CharacterId.Kael ? GameSession.KaelId : GameSession.CeroId);
                    HitLanded?.Invoke(health);
                }
                if (landed && automatedSwing) HitLanded?.Invoke(health);
                if (landed && swingDirection == MeleeDirection2D.Down && !bouncedThisSwing)
                {
                    bouncedThisSwing = true;
                    motor.ApplyBounce(downStrikeBounceSpeed);
                }
            }
        }

        private void OnAttackPerformed(InputAction.CallbackContext context) => TryAttack();

        private void OnDrawGizmosSelected()
        {
            int facing = motor != null ? motor.FacingDirection : 1;
            Gizmos.color = new Color(1f, .2f, .2f, .35f);
            GetHitbox(MeleeDirection2D.Forward, facing == 0 ? 1 : facing, out var c, out var s);
            Gizmos.DrawCube(c, s);
            Gizmos.color = new Color(1f, .6f, .2f, .25f);
            GetHitbox(MeleeDirection2D.Up, 1, out c, out s);
            Gizmos.DrawWireCube(c, s);
            GetHitbox(MeleeDirection2D.Down, 1, out c, out s);
            Gizmos.DrawWireCube(c, s);
        }
    }
}
