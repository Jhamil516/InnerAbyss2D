using InnerAbyss2D.Characters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class CharacterInteraction2D : MonoBehaviour
    {
        [SerializeField] private InputActionAsset gameplayActions;
        [SerializeField] private CharacterMotor2D motor;
        [SerializeField] private Act1Hud2D hud;
        [SerializeField, Min(.1f)] private float radius = 1.25f;
        private InputAction interactAction;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<CharacterMotor2D>();
            if (gameplayActions == null) gameplayActions = Resources.Load<InputActionAsset>("InnerAbyss2D");
            if (hud == null) hud = FindAnyObjectByType<Act1Hud2D>();
        }

        private void OnEnable()
        {
            if (gameplayActions == null) return;
            interactAction = gameplayActions.FindAction("Gameplay/Interact", false);
            if (interactAction == null)
            {
                Debug.LogError("CharacterInteraction2D requires Gameplay/Interact in InnerAbyss2D.inputactions.", this);
                return;
            }
            interactAction.performed += OnInteractPerformed;
            interactAction.Enable();
        }

        private void OnDisable()
        {
            if (interactAction != null) interactAction.performed -= OnInteractPerformed;
        }

        private void Interact()
        {
            if (motor == null || !motor.ReceivesInput) return;
            var colliders = Physics2D.OverlapCircleAll(transform.position, radius);
            InteractableMessage2D nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var collider in colliders)
            {
                var candidate = collider.GetComponentInParent<InteractableMessage2D>();
                if (candidate == null || !candidate.CanInteract) continue;
                float distance = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = candidate;
            }
            if (nearest != null) nearest.Interact(hud);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context) => Interact();
    }
}
