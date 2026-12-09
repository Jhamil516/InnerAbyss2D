using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Cero's Infectious Link («Vínculo infeccioso»): hold E for 1 s on firm ground, away from
    /// enemies and with no interactable nearby, spending 1 energy sphere. The link saves the game
    /// and becomes the persistent respawn point (it does not restore resources). One active link.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InfectiousLinkCaster2D : MonoBehaviour
    {
        private GameplayDirector2D director;
        private InputAction interactAction;
        private Characters.CharacterMotor2D motor;
        private CharacterInteraction2D interaction;
        private float held;
        private bool reported;
        private static GameObject activeLink;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => activeLink = null;

        public void Initialize(GameplayDirector2D owner, InputActionAsset actions)
        {
            director = owner;
            motor = GetComponent<Characters.CharacterMotor2D>();
            interaction = GetComponent<CharacterInteraction2D>();
            interactAction = actions != null ? actions.FindAction("Gameplay/Interact", false) : null;
        }

        private void Update()
        {
            if (director == null || motor == null || interactAction == null) return;
            bool canChannel = motor.ReceivesInput && !motor.ControlLocked && motor.IsGrounded && interactAction.IsPressed()
                              && (interaction == null || !interaction.HasInteractableInRange);
            if (!canChannel)
            {
                if (held > 0f) director.ReportLinkChannel(-1f);
                held = 0f;
                reported = false;
                return;
            }
            held += Time.deltaTime;
            if (held < .25f) return; // ignore normal taps
            director.ReportLinkChannel(Mathf.Clamp01(held / BalanceConfig.InfectiousLinkHoldSeconds));
            if (held < BalanceConfig.InfectiousLinkHoldSeconds || reported) return;
            reported = true;
            director.ReportLinkChannel(-1f);
            TryCreateLink();
        }

        private void TryCreateLink()
        {
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 6f))
            {
                var health = hit.GetComponentInParent<CombatHealth2D>();
                if (health != null && health.Team == CombatTeam2D.Hostile && !health.IsDead)
                {
                    director.ShowMessage("El vínculo no arraiga con enemigos cerca.", 2.5f);
                    return;
                }
            }
            if (!GameSession.TrySpendEnergy(BalanceConfig.InfectiousLinkEnergyCost, GameSession.CeroId))
            {
                director.ShowMessage("Se necesita 1 esfera de energía para crear un Vínculo infeccioso.", 2.5f);
                return;
            }
            if (activeLink != null) Destroy(activeLink);
            Vector2 position = transform.position;
            activeLink = new GameObject("Infectious Link (Cero)");
            activeLink.transform.position = position;
            WorldArt2D.CreateSprite("link_vinculo", activeLink.transform, new Vector3(0f, .45f, .1f), .9f, Color.white, 4);
            WorldPickup2D.AddGlow(activeLink, new Color(.4f, 1f, .6f), 1.8f, .9f);
            WorldArt2D.Flash("ring_green", (Vector3)position + Vector3.up * .5f, Color.white, 2.6f, .45f);
            director.RestAtSanctuary("link.cero", position + Vector2.up * .1f, "Vínculo infeccioso", false, false);
        }
    }
}
