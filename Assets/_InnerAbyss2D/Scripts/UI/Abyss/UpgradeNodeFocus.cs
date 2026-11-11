using UnityEngine;
using UnityEngine.EventSystems;

namespace InnerAbyss2D.UI
{
    /// <summary>Reports pointer hover / keyboard selection of an upgrade node.</summary>
    public sealed class UpgradeNodeFocus : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public System.Action OnFocus;
        public void OnPointerEnter(PointerEventData eventData) => OnFocus?.Invoke();
        public void OnSelect(BaseEventData eventData) => OnFocus?.Invoke();
    }
}
