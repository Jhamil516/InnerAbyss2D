using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace InnerAbyss2D.UI
{
    /// <summary>Subtle hover/selection breathing for themed buttons (unscaled time, works while paused).</summary>
    public sealed class AbyssButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private Vector3 baseScale = Vector3.one;

        private void Awake() => baseScale = transform.localScale;

        private void Highlight(bool on)
        {
            transform.DOKill();
            transform.DOScale(on ? baseScale * 1.045f : baseScale, .14f).SetUpdate(true).SetLink(gameObject);
            if (on) Gameplay.Act1ProceduralAudio2D.Instance?.Play(Gameplay.Act1AudioCue2D.Ui);
        }

        public void OnPointerEnter(PointerEventData eventData) => Highlight(true);
        public void OnPointerExit(PointerEventData eventData) => Highlight(false);
        public void OnSelect(BaseEventData eventData) => Highlight(true);
        public void OnDeselect(BaseEventData eventData) => Highlight(false);
        private void OnDisable() { transform.DOKill(); transform.localScale = baseScale; }
    }
}
