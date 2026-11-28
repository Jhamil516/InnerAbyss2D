using UnityEngine;
using UnityEngine.EventSystems;
using InnerAbyss2D.Gameplay;

namespace InnerAbyss2D.UI
{
    public sealed class MenuButtonAudioFeedback2D : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        public void OnPointerClick(PointerEventData eventData) => Play();
        public void OnSubmit(BaseEventData eventData) => Play();
        // the interface sample works in every scene (the menus have no Act I audio object)
        private static void Play() => Sfx2D.Play("ui.confirm");
    }
}
