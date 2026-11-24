using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Core
{
    /// <summary>
    /// Exactly one active AudioListener in every scene. SC_Boot and SC_MainMenu have a camera but no listener (the
    /// console filled with «There are no audio listeners in the scene» on every menu frame), while the gameplay scenes
    /// carry their own on the camera. A persistent fallback listener follows the main camera and switches on only
    /// while the scene has none; if a scene ever brings more than one, the extras are switched off (the one on the main
    /// camera is kept). Scenes are not edited: this runs at load and every quarter second (menus, cinematics, gameplay).
    /// </summary>
    public sealed class AudioListenerGuard2D : MonoBehaviour
    {
        private static AudioListenerGuard2D instance;
        private AudioListener fallback;
        private float poll;

        public static AudioListenerGuard2D Instance => instance;
        /// <summary>True while the guard's own listener is the one in use (the scene brought none).</summary>
        public bool UsingFallback => fallback != null && fallback.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[INNER ABYSS] Audio listener guard");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioListenerGuard2D>();
            instance.fallback = go.AddComponent<AudioListener>();
            instance.fallback.enabled = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => instance?.Enforce();

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void LateUpdate()
        {
            poll -= Time.unscaledDeltaTime;
            if (poll > 0f && fallback.enabled) { Follow(); return; }
            if (poll > 0f) return;
            poll = .25f;
            Enforce();
        }

        /// <summary>Keeps one listener: the scene's (the main camera's first), else the fallback.</summary>
        public void Enforce()
        {
            if (fallback == null) return;
            var cam = Camera.main;
            AudioListener keep = null;
            var all = FindObjectsByType<AudioListener>();
            foreach (var l in all)
            {
                if (l == fallback || !l.isActiveAndEnabled) continue;
                if (keep == null || (cam != null && l.gameObject == cam.gameObject)) keep = l;
            }
            foreach (var l in all)
                if (l != fallback && l != keep && l.isActiveAndEnabled) l.enabled = false;
            fallback.enabled = keep == null;
            if (fallback.enabled) Follow();
        }

        private void Follow()
        {
            var cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position;
        }
    }
}
