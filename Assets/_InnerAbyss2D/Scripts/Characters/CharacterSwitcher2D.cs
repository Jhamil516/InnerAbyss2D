using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Characters
{
    [DisallowMultipleComponent]
    public sealed class CharacterSwitcher2D : MonoBehaviour
    {
        [Header("Characters")]
        [SerializeField] private CharacterMotor2D cero;
        [SerializeField] private CharacterMotor2D kael;
        [SerializeField] private CompanionFollower2D ceroFollower;
        [SerializeField] private CompanionFollower2D kaelFollower;
        [SerializeField] private CharacterActiveIndicator ceroIndicator;
        [SerializeField] private CharacterActiveIndicator kaelIndicator;

        [Header("Input and camera")]
        [SerializeField] private InputActionAsset gameplayActions;
        [SerializeField] private CharacterCameraTarget2D cameraTarget;
        [SerializeField] private bool switchingAllowed = true;

        private InputAction switchAction;
        private CharacterMotor2D activeCharacter;
        private bool initialized;

        public CharacterMotor2D ActiveCharacter => activeCharacter;
        public CharacterMotor2D Companion => activeCharacter == cero ? kael : cero;
        public bool SwitchingAllowed => switchingAllowed;
        public event Action<CharacterMotor2D> ActiveCharacterChanged;

        /// <summary>Why the last switch was refused (QA 2026-12-09: a refused Tab must never look like a dead key).</summary>
        public enum Refusal { None, Disabled, CompanionDowned, ActiveDowned }
        public Refusal LastRefusal { get; private set; }
        /// <summary>The player pressed Tab / RB and the switch was refused (the HUD explains why).</summary>
        public event Action<Refusal> SwitchRefused;
        /// <summary>The player pressed Tab / RB and control changed hands (not scripted changes).</summary>
        public event Action<CharacterMotor2D> SwitchedByPlayer;

        private void OnEnable()
        {
            if (gameplayActions == null) return;
            switchAction = gameplayActions.FindAction("Gameplay/SwitchCharacter", false);
            if (switchAction == null)
            {
                Debug.LogError("CharacterSwitcher2D requires Gameplay/SwitchCharacter in InnerAbyss2D.inputactions.", this);
                return;
            }

            switchAction.performed += OnSwitchPerformed;
            switchAction.Enable();
        }

        private void Start()
        {
            Initialize();
        }

        private void OnDisable()
        {
            if (switchAction == null) return;
            switchAction.performed -= OnSwitchPerformed;
            switchAction.Disable();
        }

        public void SetSwitchingAllowed(bool allowed)
        {
            switchingAllowed = allowed;
        }

        public bool TrySwitchCharacter()
        {
            Initialize();
            LastRefusal = Refusal.Disabled;
            if (!switchingAllowed || cero == null || kael == null) return false;

            CharacterMotor2D next = activeCharacter == cero ? kael : cero;
            // never hand control to a downed body, and a downed active character waits for the death sequence
            if (activeCharacter != null && activeCharacter.IsDowned) { LastRefusal = Refusal.ActiveDowned; return false; }
            if (next.IsDowned) { LastRefusal = Refusal.CompanionDowned; return false; }
            LastRefusal = Refusal.None;
            SetActiveCharacter(next);
            return true;
        }

        public void SetActiveCharacter(CharacterMotor2D character)
        {
            if (character != cero && character != kael)
            {
                Debug.LogError("The active character must be Cero or Kael assigned to this switcher.", this);
                return;
            }

            if (activeCharacter == character && initialized) return;

            activeCharacter?.SetPlayerInputEnabled(false);
            activeCharacter = character;
            cero.SetPlayerInputEnabled(activeCharacter == cero);
            kael.SetPlayerInputEnabled(activeCharacter == kael);

            bool ceroIsActive = activeCharacter == cero;
            if (ceroFollower != null)
            {
                ceroFollower.SetFollowTarget(ceroIsActive ? null : kael.transform, ceroIsActive ? null : kael);
                ceroFollower.enabled = !ceroIsActive;
            }
            if (kaelFollower != null)
            {
                kaelFollower.SetFollowTarget(ceroIsActive ? cero.transform : null, ceroIsActive ? cero : null);
                kaelFollower.enabled = ceroIsActive;
            }

            if (ceroIndicator != null) ceroIndicator.SetActive(ceroIsActive);
            if (kaelIndicator != null) kaelIndicator.SetActive(!ceroIsActive);
            if (cameraTarget != null) cameraTarget.SetTarget(activeCharacter.transform);

            initialized = true;
            ActiveCharacterChanged?.Invoke(activeCharacter);
        }

        private void Initialize()
        {
            if (initialized) return;
            if (cero == null || kael == null)
            {
                Debug.LogError("Assign both Cero and Kael motors to CharacterSwitcher2D.", this);
                return;
            }

            SetActiveCharacter(cero);
        }

        private void OnSwitchPerformed(InputAction.CallbackContext context)
        {
            if (TrySwitchCharacter()) SwitchedByPlayer?.Invoke(activeCharacter);
            else SwitchRefused?.Invoke(LastRefusal);
        }
    }
}
