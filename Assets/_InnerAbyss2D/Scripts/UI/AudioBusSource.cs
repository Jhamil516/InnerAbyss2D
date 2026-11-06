using UnityEngine;

namespace InnerAbyss2D.UI
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioBusSource : MonoBehaviour
    {
        [SerializeField] AudioBus bus;
        AudioSource source;
        float baseVolume;
        void Awake() { source = GetComponent<AudioSource>(); baseVolume = source.volume; Apply(); }
        public void Apply()
        {
            if (!source) source = GetComponent<AudioSource>();
            if (!source) return;
            source.volume = baseVolume * (bus == AudioBus.Music ? AudioSettingsStore.Music : AudioSettingsStore.Sfx);
        }
    }
}
