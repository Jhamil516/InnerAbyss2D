using System;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Power selector (keys 1–3) for the active protagonist. The selection is stored in the save.
    /// Locked powers can be highlighted but not equipped; the HUD shows their state.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor2D), typeof(CharacterIdentity2D))]
    public sealed class PowerLoadout2D : MonoBehaviour
    {
        private CharacterMotor2D motor;
        private CharacterIdentity2D identity;
        private readonly InputAction[] slotActions = new InputAction[3];
        private readonly Action<InputAction.CallbackContext>[] handlers = new Action<InputAction.CallbackContext>[3];

        public event Action<int> SelectionChanged;
        public event Action<string> SelectionRejected;

        public bool IsKael => identity != null && identity.Id == CharacterId.Kael;
        public string[] PowerIdsForCharacter => IsKael ? PowerIds.Kael : PowerIds.Cero;

        public int SelectedIndex
        {
            get
            {
                if (!GameSession.HasSession) return 0;
                return IsKael ? GameSession.Data.selectedPowerKael : GameSession.Data.selectedPowerCero;
            }
            private set
            {
                if (!GameSession.HasSession) return;
                if (IsKael) GameSession.Data.selectedPowerKael = value;
                else GameSession.Data.selectedPowerCero = value;
            }
        }

        public string SelectedPowerId => PowerIdsForCharacter[Mathf.Clamp(SelectedIndex, 0, 2)];

        public void Initialize(InputActionAsset actions)
        {
            motor = GetComponent<CharacterMotor2D>();
            identity = GetComponent<CharacterIdentity2D>();
            Unbind();
            if (actions == null) return;
            for (int i = 0; i < 3; i++)
            {
                slotActions[i] = actions.FindAction($"Gameplay/PowerSlot{i + 1}", false);
                if (slotActions[i] == null) continue;
                int index = i;
                handlers[i] = _ => TrySelect(index);
                slotActions[i].performed += handlers[i];
                slotActions[i].Enable();
            }
            if (!GameSession.IsPowerUnlocked(SelectedPowerId)) SelectedIndex = 0;
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            for (int i = 0; i < 3; i++)
                if (slotActions[i] != null && handlers[i] != null) slotActions[i].performed -= handlers[i];
        }

        public bool TrySelect(int index)
        {
            if (motor == null || !motor.ReceivesInput || motor.ControlLocked || index < 0 || index > 2) return false;
            string id = PowerIdsForCharacter[index];
            if (!GameSession.IsPowerUnlocked(id))
            {
                SelectionRejected?.Invoke($"{PowerIds.DisplayName(id)} despertará en el Acto {PowerIds.UnlockAct(id)}.");
                return false;
            }
            SelectedIndex = index;
            SelectionChanged?.Invoke(index);
            return true;
        }
    }
}
