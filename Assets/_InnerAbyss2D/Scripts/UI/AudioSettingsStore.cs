using UnityEngine;

namespace InnerAbyss2D.UI
{
    public static class AudioSettingsStore
    {
        const string MasterKey = "settings.volume.master";
        const string MusicKey = "settings.volume.music";
        const string SfxKey = "settings.volume.sfx";
        public static float Master => PlayerPrefs.GetFloat(MasterKey, 1f);
        public static float Music => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        public static float Sfx => PlayerPrefs.GetFloat(SfxKey, 1f);
        public static void SetMaster(float value) { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); AudioListener.volume = Master; }
        public static void SetMusic(float value) { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); ApplySources(); }
        public static void SetSfx(float value) { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); ApplySources(); }
        public static void Apply() { AudioListener.volume = Master; ApplySources(); }
        static void ApplySources()
        {
            foreach (var source in Object.FindObjectsByType<AudioBusSource>()) source.Apply();
        }
    }

    public enum AudioBus { Music, Sfx }

}
