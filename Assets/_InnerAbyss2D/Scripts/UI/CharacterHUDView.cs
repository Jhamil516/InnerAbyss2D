using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace InnerAbyss2D.UI
{
    /// <summary>Presentation-only character HUD component. Gameplay systems supply values later.</summary>
    public sealed class CharacterHUDView : MonoBehaviour
    {
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] Slider healthBar;
        [SerializeField] TMP_Text abilityLabel;
        public void SetActiveCharacter(bool active) { if (canvasGroup) canvasGroup.DOFade(active ? 1 : .48f, .18f); }
        public void SetHealth(float normalizedValue) { if (healthBar) healthBar.DOValue(Mathf.Clamp01(normalizedValue), .22f).SetEase(Ease.OutCubic); }
        public void SetAbilityLabel(string value) { if (abilityLabel) abilityLabel.text = value; }
    }
}
