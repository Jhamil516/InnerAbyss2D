using UnityEngine;
using UnityEngine.EventSystems;
using InnerAbyss2D.Gameplay;

namespace InnerAbyss2D.UI
{
    public sealed class MenuButtonAudioFeedback2D : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        public void OnPointerClick(PointerEventData eventData) => Play();
        public void OnSubmit(BaseEventData eventData) => Play();
        private static void Play() => Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Ui);
    }
}
