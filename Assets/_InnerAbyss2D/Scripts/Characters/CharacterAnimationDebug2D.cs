using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Characters
{
    /// <summary>Temporary visual-only attack trigger for the character animation test scene.</summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAnimationDebug2D : MonoBehaviour
    {
        [SerializeField] private CharacterMotor2D motor;
        [SerializeField] private Animator animator;
        [SerializeField] private Key triggerKey = Key.F8;
        [SerializeField] private bool logAnimatorStateChanges;

        private static readonly int Attack1 = Animator.StringToHash("Attack1");
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
        private static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int IsDashing = Animator.StringToHash("IsDashing");
        private int lastLoggedStateHash = int.MinValue;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<CharacterMotor2D>();
            if (animator == null)
            {
                var visualRoot = transform.Find("VisualRoot") ?? transform.Find("CharacterVisualRoot");
                if (visualRoot != null) animator = visualRoot.GetComponent<Animator>();
            }
        }

        private void Update()
        {
            if (animator == null) return;

            if (logAnimatorStateChanges && animator.isActiveAndEnabled)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.fullPathHash != lastLoggedStateHash)
                {
                    lastLoggedStateHash = state.fullPathHash;
                    Debug.Log($"[{name}] Animator state={state.shortNameHash}, Speed={animator.GetFloat(Speed):0.00}, " +
                        $"VerticalSpeed={animator.GetFloat(VerticalSpeed):0.00}, IsGrounded={animator.GetBool(IsGrounded)}, " +
                        $"IsDashing={animator.GetBool(IsDashing)}", this);
                }
            }

            if (motor == null || !motor.ReceivesInput || Keyboard.current == null) return;

            if (Keyboard.current[triggerKey].wasPressedThisFrame)
                animator.SetTrigger(Attack1);
        }
    }
}
