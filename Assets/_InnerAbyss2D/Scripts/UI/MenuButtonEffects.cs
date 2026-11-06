using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace InnerAbyss2D.UI
{
    public sealed class MenuButtonEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] float hoverScale = 1.035f;
        public void OnPointerEnter(PointerEventData eventData) => transform.DOScale(hoverScale, .14f).SetEase(Ease.OutQuad);
        public void OnPointerExit(PointerEventData eventData) => transform.DOScale(1f, .16f).SetEase(Ease.OutQuad);
        void OnDisable() => transform.DOKill();
    }
}
