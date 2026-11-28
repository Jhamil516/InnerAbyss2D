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
        public void Configure(AudioBus audioBus, float defaultVolume)
        {
            bus = audioBus;
            baseVolume = Mathf.Clamp01(defaultVolume);
            if (source == null) source = GetComponent<AudioSource>();
            Apply();
        }
        public void Apply()
        {
            if (!source) source = GetComponent<AudioSource>();
            if (!source) return;
            source.volume = baseVolume * (bus == AudioBus.Music ? AudioSettingsStore.Music : bus == AudioBus.Ui ? AudioSettingsStore.Ui
                : bus == AudioBus.Ambient ? AudioSettingsStore.Ambient : AudioSettingsStore.Sfx);
        }
    }
}
