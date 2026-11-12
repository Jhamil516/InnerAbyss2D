using System;
using InnerAbyss2D.Characters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Generic interactable (sanctuaries, memory cores, NPCs...).</summary>
    public interface IInteractable2D
    {
        bool CanInteract { get; }
        string Prompt { get; }
        void Interact(CharacterMotor2D actor);
    }

    /// <summary>Interactables that yield to any other one in range (companion commands).</summary>
    public interface ILowPriorityInteractable2D { }

    [DisallowMultipleComponent]
    public sealed class CharacterInteraction2D : MonoBehaviour
    {
        [SerializeField] private InputActionAsset gameplayActions;
        [SerializeField] private CharacterMotor2D motor;
        [SerializeField] private Act1Hud2D hud;
        [SerializeField, Min(.1f)] private float radius = 1.25f;
        private InputAction interactAction;
        private static readonly Collider2D[] buffer = new Collider2D[24];

        public float Radius => radius;
        public event Action Interacted;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<CharacterMotor2D>();
            if (gameplayActions == null) gameplayActions = Resources.Load<InputActionAsset>("InnerAbyss2D");
            if (gameplayActions == null && motor != null) gameplayActions = motor.GameplayActions;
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

        /// <summary>Nearest usable interactable in range: a generic one or a legacy message.</summary>
        public Component FindNearest(out string prompt)
        {
            prompt = null;
            int count = Physics2D.OverlapCircle(transform.position, radius, ContactFilter2D.noFilter, buffer);
            Component nearest = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var collider = buffer[i];
                if (collider == null) continue;
                Component candidate = null;
                string candidatePrompt = null;
                foreach (var behaviour in collider.GetComponentsInParent<MonoBehaviour>())
                {
                    if (behaviour is IInteractable2D interactable && interactable.CanInteract)
                    {
                        candidate = behaviour;
                        candidatePrompt = interactable.Prompt;
                        break;
                    }
                    if (behaviour is InteractableMessage2D message && message.CanInteract)
                    {
                        candidate = message;
                        candidatePrompt = "Examinar";
                        break;
                    }
                }
                if (candidate == null) continue;
                float distance = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (candidate is ILowPriorityInteractable2D) distance += 100f;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = candidate;
                prompt = candidatePrompt;
            }
            return nearest;
        }

        public bool HasInteractableInRange => FindNearest(out _) != null;

        private void Interact()
        {
            if (motor == null || !motor.ReceivesInput || motor.ControlLocked) return;
            var nearest = FindNearest(out _);
            if (nearest is IInteractable2D interactable) interactable.Interact(motor);
            else if (nearest is InteractableMessage2D message) message.Interact(hud);
            else return;
            Interacted?.Invoke();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context) => Interact();
    }
}
