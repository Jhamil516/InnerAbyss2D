using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace InnerAbyss2D.UI
{
    /// <summary>Reports selection / hover of a menu button (moves the selection marker).</summary>
    public sealed class MenuSelectionReporter : MonoBehaviour, ISelectHandler, IPointerEnterHandler
    {
        public Action<GameObject> Selected;
        public void OnSelect(BaseEventData eventData) => Selected?.Invoke(gameObject);
        public void OnPointerEnter(PointerEventData eventData)
        {
            Selected?.Invoke(gameObject);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
