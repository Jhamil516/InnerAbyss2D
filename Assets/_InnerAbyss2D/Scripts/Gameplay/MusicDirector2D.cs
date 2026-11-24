using System.Collections.Generic;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Silence: the Distrito del Silencio after the healing attempt (no track, the procedural ambience almost gone).</summary>
    public enum MusicContext2D { None, Menu, ActOne, ForestBreath, ForestWithered, BossSentinel, BossMother, CityOfFlesh, Silence, Sanctuary }

    /// <summary>
    /// Licensed music (CC0 tracks from OpenGameArt, credits in 09_docs/CREDITOS_MUSICA.md) chosen by context:
    /// main menu, Act I, Bosque Respirante, Membranas Marchitas / Corazón de Esporas, and each boss. Tracks live in
    /// Resources/Audio/Music; a missing track leaves the original procedural music playing (nothing breaks). When a
    /// track plays, the procedural exploration ambience and the procedural boss loops are silenced. Crossfades
    /// between contexts and follows the MÚSICA volume of the options.
    /// </summary>
    public sealed class MusicDirector2D : MonoBehaviour
    {
        public const float FadeSeconds = 1.6f;
        public const float BaseVolume = .7f;

        // several accepted file names per track (as saved from the browser or renamed)
        private static readonly Dictionary<MusicContext2D, string[]> Tracks = new Dictionary<MusicContext2D, string[]>
        {
            { MusicContext2D.Menu, new[] { "echoes_of_the_past", "menu" } },
            { MusicContext2D.ActOne, new[] { "dark_cavern_ambient_002", "act1" } },
            { MusicContext2D.ForestBreath, new[] { "forest_2_0", "forest_2", "act2_forest" } },
            { MusicContext2D.ForestWithered, new[] { "Insistent", "insistent", "act2_withered" } },
            { MusicContext2D.CityOfFlesh, new[] { "act3_city" } },
            { MusicContext2D.Sanctuary, new[] { "act4_sanctuary" } },
            { MusicContext2D.BossSentinel, new[] { "heavy_boss_battle_1_bpm200_0", "heavy_boss_battle_1_bpm200", "boss_sentinel" } },
            { MusicContext2D.BossMother, new[] { "determined_pursuit_loop", "boss_mother" } },
        };

        public static MusicDirector2D Instance { get; private set; }
        public MusicContext2D Context { get; private set; } = MusicContext2D.None;
        public bool PlayingTrack => current != null && current.clip != null && current.isPlaying;
        public string CurrentTrack => current != null && current.clip != null ? current.clip.name : null;

        private readonly Dictionary<MusicContext2D, AudioClip> cache = new Dictionary<MusicContext2D, AudioClip>();
        private AudioSource current, previous;
        private float fade = 1f, poll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("[INNER ABYSS] Music director");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MusicDirector2D>();
        }

        public static AudioClip Load(MusicContext2D context)
        {
            if (!Tracks.TryGetValue(context, out var names)) return null;
            foreach (var n in names)
            {
                var clip = Resources.Load<AudioClip>("Audio/Music/" + n);
                if (clip != null) return clip;
            }
            return null;
        }

        private AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        private void Awake()
        {
            current = NewSource("Music A");
            previous = NewSource("Music B");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            BossAudio2D.ExternalMusic = false;
        }

        private static MusicContext2D Decide()
        {
            var director = GameplayDirector2D.Instance;
            if (director == null || !director.isActiveAndEnabled)
                return SceneManager.GetActiveScene().name.Contains("Menu") ? MusicContext2D.Menu : MusicContext2D.None;
            var boss = director.ActiveBoss;
            if (boss != null && boss.Health != null && !boss.Health.IsDead)
                return boss.BossId != null && boss.BossId.Contains("spore_mother") ? MusicContext2D.BossMother : MusicContext2D.BossSentinel;
            var active = director.Active;
            var area = active != null && director.Layout != null ? director.Layout.AreaAt(active.transform.position.x) : null;
            if (area == null || string.IsNullOrEmpty(area.id) || area.id.StartsWith("act1")) return MusicContext2D.ActOne;
            if (area.id == "act2.area.roots") return MusicContext2D.ForestBreath;
            if (area.id == "act3.area.silence" && Core.GameSession.HasFlag(HealingAttempt2D.DisasterFlag)) return MusicContext2D.Silence;
            if (area.id.StartsWith("act3")) return MusicContext2D.CityOfFlesh;
            if (area.id.StartsWith("act4")) return MusicContext2D.Sanctuary;   // Santuario del Pulso (procedural until a track is added)   // Ciudad de Carne (procedural until a track is added)
            return MusicContext2D.ForestWithered;
        }

        private AudioClip Clip(MusicContext2D context)
        {
            if (!cache.TryGetValue(context, out var clip) || clip == null)
            {
                clip = Load(context);
                cache[context] = clip;
            }
            return clip;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            poll -= dt;
            if (poll <= 0f)
            {
                poll = .3f;
                var next = Decide();
                if (next != Context) SwitchTo(next);
            }
            fade = Mathf.MoveTowards(fade, 1f, dt / FadeSeconds);
            float music = AudioSettingsStore.Music * BaseVolume;
            if (current.clip != null) current.volume = fade * music;
            if (previous.isPlaying)
            {
                previous.volume = (1f - fade) * music;
                if (fade >= 1f) { previous.Stop(); previous.clip = null; }
            }
            bool external = current.clip != null;
            bool silence = Context == MusicContext2D.Silence;
            BossAudio2D.ExternalMusic = external || silence;
            if (external) Act1ProceduralAudio2D.Instance?.SetAmbienceLevel(0f);
            else if (silence) Act1ProceduralAudio2D.Instance?.SetAmbienceLevel(.06f);   // «música casi ausente»
        }

        private void SwitchTo(MusicContext2D next)
        {
            Context = next;
            var clip = next == MusicContext2D.None ? null : Clip(next);
            if (clip == current.clip) return;
            // swap: the playing track fades out on the other source
            (current, previous) = (previous, current);
            current.Stop();
            current.clip = clip;
            current.volume = 0f;
            fade = 0f;
            if (clip != null) current.Play();
            else if (!previous.isPlaying) fade = 1f;
            if (clip == null && next != MusicContext2D.Silence) Act1ProceduralAudio2D.Instance?.SetAmbienceLevel(1f);
        }
    }
}
