using UnityEngine;
using DG.Tweening;

namespace InnerAbyss2D.UI
{
    /// <summary>Reusable display transition for pause, defeat, dialogue, boss, and act panels.</summary>
    public sealed class UIOverlayPanel : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] bool startsVisible;
        void Awake() { if (!group) group = GetComponent<CanvasGroup>(); if (group) { group.alpha = startsVisible ? 1 : 0; group.interactable = group.blocksRaycasts = startsVisible; } }
        public void Show() { gameObject.SetActive(true); if (!group) group = GetComponent<CanvasGroup>(); if (group) { group.interactable = group.blocksRaycasts = true; group.DOFade(1,.22f).SetUpdate(true); } }
        public void Hide() { if (!group) group = GetComponent<CanvasGroup>(); if (group) { group.interactable = group.blocksRaycasts = false; group.DOFade(0,.18f).SetUpdate(true).OnComplete(()=>gameObject.SetActive(false)); } else gameObject.SetActive(false); }
    }
}
