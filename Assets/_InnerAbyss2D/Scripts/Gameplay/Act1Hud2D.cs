using InnerAbyss2D.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class Act1Hud2D : MonoBehaviour
    {
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField] private Act1ObjectiveController2D objectives;
        [SerializeField] private TMP_Text characterLabel;
        [SerializeField] private TMP_Text healthLabel;
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text objectiveLabel;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private TMP_Text companionHealthLabel;
        [SerializeField] private Image companionHealthFill;
        [SerializeField] private TMP_Text abilityLabel;
        [SerializeField] private Image abilityFill;
        [SerializeField] private Image abilityIcon;
        [SerializeField] private Sprite ceroAbilityIcon;
        [SerializeField] private Sprite kaelAbilityIcon;
        private float messageRemaining;

        /// <summary>Lets the themed HUD mirror legacy messages (the legacy widgets are hidden at runtime).</summary>
        public static event System.Action<string, float> MessageRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => MessageRequested = null;
        private float nextRefresh;

        private void Awake()
        {
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            if (objectives == null) objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            ShowMessage("Cero despierta entre los pliegues del Mar Carmesí. Kael vigila a su lado.", 5f);
        }

        private void Update()
        {
            if (messageRemaining > 0f)
            {
                messageRemaining -= Time.deltaTime;
                if (messageRemaining <= 0f && messageLabel != null) messageLabel.text = string.Empty;
            }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .12f;
            if (switcher != null && switcher.ActiveCharacter != null)
            {
                var active = switcher.ActiveCharacter;
                var identity = active.GetComponent<CharacterIdentity2D>();
                var health = active.GetComponent<CombatHealth2D>();
                bool isKael = identity != null && identity.Id == CharacterId.Kael;
                if (characterLabel != null) characterLabel.text = isKael ? "KAEL" : "CERO";
                if (health != null)
                {
                    if (healthLabel != null) healthLabel.text = $"SALUD  {health.CurrentHealth}/{health.MaximumHealth}";
                    if (healthFill != null) healthFill.fillAmount = (float)health.CurrentHealth / health.MaximumHealth;
                }
                var companionHealth = switcher.Companion != null ? switcher.Companion.GetComponent<CombatHealth2D>() : null;
                if (companionHealth != null)
                {
                    if (companionHealthLabel != null) companionHealthLabel.text = $"COMPAÑERO  {companionHealth.CurrentHealth}/{companionHealth.MaximumHealth}";
                    if (companionHealthFill != null) companionHealthFill.fillAmount = (float)companionHealth.CurrentHealth / companionHealth.MaximumHealth;
                }
                var power = active.GetComponent<CharacterPower2D>();
                if (power != null)
                {
                    if (abilityLabel != null) abilityLabel.text = $"Q  ·  {power.AbilityName.ToUpperInvariant()}";
                    if (abilityFill != null) abilityFill.fillAmount = 1f - power.CooldownNormalized;
                    if (abilityIcon != null) abilityIcon.sprite = isKael ? kaelAbilityIcon : ceroAbilityIcon;
                }
            }
            if (objectives != null && objectiveLabel != null) objectiveLabel.text = objectives.CurrentObjective;
        }

        public void ShowMessage(string message, float seconds = 3f)
        {
            MessageRequested?.Invoke(message, seconds);
            if (messageLabel == null) return;
            messageLabel.text = message;
            messageRemaining = Mathf.Max(.1f, seconds);
        }
    }
}
