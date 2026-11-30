using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// What the music follows. Silence: the Distrito del Silencio after the healing attempt (no track, the procedural
    /// ambience almost gone). Tension / Tragedy: Act IV from the Atrio de la Inyección, before and after the injection.
    /// </summary>
    public enum MusicContext2D
    {
        None, Menu, ActOne, ForestBreath, ForestWithered, BossSentinel, BossMother, CityOfFlesh, Silence, Sanctuary,
        ActOneDiscovery, CityRevelation, SanctuaryTension, SanctuaryTragedy, BossGuardian, DuelPhaseOne, DuelPhaseTwo,
        EscapeCero, EscapeKael, EndingCero, EndingKael, EndingKaelEpilogue
    }

    /// <summary>
    /// The one music player of the game (a DontDestroyOnLoad object booted after the first scene load). It chooses a
    /// context from what is really happening — main menu, the act and region of the active character, a boss and its
    /// phase, the final duel, a running escape, the ending of each route — and crossfades between two sources.
    /// Tracks: Kevin MacLeod (incompetech.com), CC BY 4.0, in Resources/Audio/Music (credits in
    /// 09_docs/CREDITOS_MUSICA.md and the in-game credits). A missing track leaves the original procedural music playing.
    /// While a track plays, the procedural exploration ambience and the procedural boss loops stay silent.
    /// The music sits under dialogue and combat: it ducks while a dialogue is open, a cinematic holds the controls,
    /// enemies fight nearby, the game is paused or the character dies (the context is frozen during the death, so a
    /// retry never restarts the track). Exploration tracks resume where they were left when the player comes back
    /// (no restart on a room or region change); a boss or escape track resumes after a short interruption (a death).
    /// Follows the MÚSICA volume of the options.
    /// </summary>
    public sealed class MusicDirector2D : MonoBehaviour
    {
        public const float FadeSeconds = 1.6f;
        public const float BaseVolume = .7f;
        /// <summary>A boss/escape track interrupted for less than this resumes instead of starting over.</summary>
        public const float ResumeWindow = 30f;
        /// <summary>How long an escape keeps its music after its last section stopped running (gaps, a death).</summary>
        public const float EscapeHold = 5f;
        public const string CeroChaseGroup = "act4.chase.green", KaelChaseGroup = "act4.chase.cyan";

        // ducking (multipliers of the music volume)
        public const float PauseGain = .35f, DeathGain = .3f, DialogueGain = .6f, CinematicGain = .75f, CombatGain = .8f, PhaseDipGain = .45f;

        // accepted file names per context, first found wins (one file per track: reused tracks share the same name)
        private static readonly Dictionary<MusicContext2D, string[]> Tracks = new Dictionary<MusicContext2D, string[]>
        {
            { MusicContext2D.Menu, new[] { "km_cryptic_sorrow", "echoes_of_the_past", "menu" } },   // reused: no new download
            { MusicContext2D.ActOne, new[] { "km_long_road_ahead", "dark_cavern_ambient_002", "act1" } },
            { MusicContext2D.ActOneDiscovery, new[] { "km_ascending_the_vale" } },
            { MusicContext2D.ForestBreath, new[] { "km_ascending_the_vale", "forest_2_0", "forest_2", "act2_forest" } },
            { MusicContext2D.ForestWithered, new[] { "km_fairytale_waltz", "Insistent", "insistent", "act2_withered" } },
            { MusicContext2D.CityOfFlesh, new[] { "km_colorless_aura", "act3_city" } },
            { MusicContext2D.CityRevelation, new[] { "km_cryptic_sorrow" } },
            { MusicContext2D.Sanctuary, new[] { "km_halls_of_the_undead", "act4_sanctuary" } },
            { MusicContext2D.SanctuaryTension, new[] { "km_rising_game" } },
            { MusicContext2D.SanctuaryTragedy, new[] { "km_despair_and_triumph" } },
            { MusicContext2D.BossSentinel, new[] { "km_five_armies", "heavy_boss_battle_1_bpm200_0", "heavy_boss_battle_1_bpm200", "boss_sentinel" } },
            { MusicContext2D.BossMother, new[] { "km_the_descent", "determined_pursuit_loop", "boss_mother" } },
            { MusicContext2D.BossGuardian, new[] { "km_division" } },
            { MusicContext2D.DuelPhaseOne, new[] { "km_halls_of_the_undead" } },
            { MusicContext2D.DuelPhaseTwo, new[] { "km_rising_game" } },
            { MusicContext2D.EscapeCero, new[] { "km_feral_chase" } },
            { MusicContext2D.EscapeKael, new[] { "km_chase" } },
            { MusicContext2D.EndingCero, new[] { "km_despair_and_triumph" } },
            { MusicContext2D.EndingKael, new[] { "km_at_rest" } },
            { MusicContext2D.EndingKaelEpilogue, new[] { "km_rains_will_fall" } },
        };

        public static MusicDirector2D Instance { get; private set; }
        public MusicContext2D Context { get; private set; } = MusicContext2D.None;
        public bool PlayingTrack => current != null && current.clip != null && current.isPlaying;
        public string CurrentTrack => current != null && current.clip != null ? current.clip.name : null;
        /// <summary>Playback position of the current track (seconds).</summary>
        public float CurrentTime => current != null && current.clip != null ? current.time : 0f;
        /// <summary>Ducking applied now (1 = full music volume), and why (tests and diagnostics read it).</summary>
        public float Gain => gain;
        public string Duck { get; private set; } = string.Empty;
        /// <summary>Effective volume of the current source (after options, base volume, fade and ducking).</summary>
        public float Volume => current != null ? current.volume : 0f;
        /// <summary>Sources playing right now (1 normally, 2 only during a crossfade).</summary>
        public int PlayingSources => (current != null && current.isPlaying ? 1 : 0) + (previous != null && previous.isPlaying ? 1 : 0);
        /// <summary>How many times a track started from its beginning (a restart on a room change would show here).</summary>
        public int Starts { get; private set; }

        private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        private readonly Dictionary<AudioClip, (float time, float at)> resume = new Dictionary<AudioClip, (float, float)>();
        private AudioSource current, previous;
        private float fade = 1f, poll, gain = 1f, phaseDip, escapeCeroHold, escapeKaelHold;
        private bool lastPhaseTwo;
        private BossEncounter2D lastBoss;
        private AbyssUiRoot ui;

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

        /// <summary>The file name a context plays (null: no track for it).</summary>
        public static string TrackName(MusicContext2D context)
        {
            if (!Tracks.TryGetValue(context, out var names)) return null;
            foreach (var n in names)
                if (Resources.Load<AudioClip>("Audio/Music/" + n) != null) return n;
            return null;
        }

        public static AudioClip Load(MusicContext2D context)
        {
            string n = TrackName(context);
            return n == null ? null : Resources.Load<AudioClip>("Audio/Music/" + n);
        }

        private static bool IsExploration(MusicContext2D c) =>
            c == MusicContext2D.ActOne || c == MusicContext2D.ActOneDiscovery || c == MusicContext2D.ForestBreath
            || c == MusicContext2D.ForestWithered || c == MusicContext2D.CityOfFlesh || c == MusicContext2D.CityRevelation
            || c == MusicContext2D.Sanctuary || c == MusicContext2D.SanctuaryTension || c == MusicContext2D.SanctuaryTragedy
            || c == MusicContext2D.Menu;

        private static bool IsEnding(MusicContext2D c) =>
            c == MusicContext2D.EndingCero || c == MusicContext2D.EndingKael || c == MusicContext2D.EndingKaelEpilogue;

        private AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 0;   // never stolen by a burst of effects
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

        private MusicContext2D Decide(GameplayDirector2D director)
        {
            if (director == null || !director.isActiveAndEnabled)
                return SceneManager.GetActiveScene().name.Contains("Menu") ? MusicContext2D.Menu : MusicContext2D.None;

            // the ending of each route (the music of the separation, then the epilogue of Kael's cycle)
            var ending = FinalEnding2D.Instance;
            if (ending != null)
            {
                if (ending.Route == CharacterId.Kael)
                    return ending.Stage == "K6" || ending.Stage == "K7" || ending.Stage == "K8" ? MusicContext2D.EndingKaelEpilogue : MusicContext2D.EndingKael;
                return MusicContext2D.EndingCero;
            }

            var boss = director.ActiveBoss;
            if (boss != null && boss.Health != null && !boss.Health.IsDead)
            {
                string id = boss.BossId ?? string.Empty;
                if (id == FinalDuel2D.BossId)
                {
                    var rival = FinalDuel2D.Instance != null ? FinalDuel2D.Instance.Rival : null;
                    return rival != null && rival.IsPhaseTwo ? MusicContext2D.DuelPhaseTwo : MusicContext2D.DuelPhaseOne;
                }
                if (id.Contains("spore_mother")) return MusicContext2D.BossMother;
                if (id.Contains("threshold_guardian")) return MusicContext2D.BossGuardian;
                return MusicContext2D.BossSentinel;
            }

            // the escapes: from the reveal of the collapse to a few seconds after its last section
            if (escapeCeroHold > 0f) return MusicContext2D.EscapeCero;
            if (escapeKaelHold > 0f) return MusicContext2D.EscapeKael;

            var active = director.Active;
            var area = active != null && director.Layout != null ? director.Layout.AreaAt(active.transform.position.x) : null;
            if (area == null || string.IsNullOrEmpty(area.id) || area.id.StartsWith("act1"))
                return area != null && area.id == "act1.area.village" ? MusicContext2D.ActOneDiscovery : MusicContext2D.ActOne;
            if (area.id == "act2.area.roots") return MusicContext2D.ForestBreath;
            if (area.id == "act3.area.silence" && Core.GameSession.HasFlag(HealingAttempt2D.DisasterFlag)) return MusicContext2D.Silence;
            if (area.id == "act3.area.labs") return MusicContext2D.CityRevelation;
            if (area.id.StartsWith("act3")) return MusicContext2D.CityOfFlesh;
            if (area.id.StartsWith("act4"))
            {
                float x = active.transform.position.x;
                if (x < 802f) return MusicContext2D.Sanctuary;                                   // IV00–IV06
                if (x < 852f && Core.GameSession.HasFlag(KaelInjection2D.Flag)) return MusicContext2D.SanctuaryTragedy;   // the injection, the two thresholds
                return MusicContext2D.SanctuaryTension;                                           // the atrium, the routes, the sword chamber
            }
            return MusicContext2D.ForestWithered;
        }

        private AudioClip Clip(MusicContext2D context)
        {
            string n = TrackName(context);
            if (n == null) return null;
            if (!cache.TryGetValue(n, out var clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("Audio/Music/" + n);
                cache[n] = clip;
            }
            return clip;
        }

        private float DuckTarget(GameplayDirector2D director)
        {
            Duck = string.Empty;
            if (ui == null) ui = FindAnyObjectByType<AbyssUiRoot>();
            if (ui != null && ui.TimePaused) { Duck = "pause"; return PauseGain; }
            if (director == null) return 1f;
            if (director.IsDeathSequence) { Duck = "death"; return DeathGain; }
            bool ending = IsEnding(Context);
            if (ui != null && ui.Dialogue != null && ui.Dialogue.IsOpen) { Duck = "dialogue"; return ending ? .8f : DialogueGain; }
            if (ending) return 1f;   // the ending is told by its music: never ducked under the cinematic lock
            if (director.IsLocked) { Duck = "cinematic"; return CinematicGain; }
            if (phaseDip > 0f) { Duck = "phase"; return PhaseDipGain; }
            if (director.ActiveBoss == null && Context != MusicContext2D.EscapeCero && Context != MusicContext2D.EscapeKael && FightNearby(director))
            {
                Duck = "combat";
                return CombatGain;
            }
            return 1f;
        }

        private static bool FightNearby(GameplayDirector2D director)
        {
            var active = director.Active;
            if (active == null) return false;
            Vector2 p = active.transform.position;
            var list = WaveEnemy2D.Enabled;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i];
                if (e == null) { list.RemoveAt(i); continue; }
                var s = e.State;
                if (s != EnemyState2D.Chase && s != EnemyState2D.Windup && s != EnemyState2D.Attack && s != EnemyState2D.Recover && s != EnemyState2D.Block) continue;
                if (((Vector2)e.transform.position - p).sqrMagnitude < 110f) return true;   // within about 10.5 u
            }
            return false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var director = GameplayDirector2D.Instance;
            bool alive = director != null && director.isActiveAndEnabled;

            escapeCeroHold = alive && CollapseChase2D.AnyRunning(CeroChaseGroup) ? EscapeHold : Mathf.Max(0f, escapeCeroHold - dt);
            escapeKaelHold = alive && CollapseChase2D.AnyRunning(KaelChaseGroup) ? EscapeHold : Mathf.Max(0f, escapeKaelHold - dt);
            if (!alive) escapeCeroHold = escapeKaelHold = 0f;

            // a boss entering phase II: a short dip under its roar, then the track comes back
            var boss = alive ? director.ActiveBoss : null;
            bool phaseTwo = boss != null && boss.GetComponent<IBossPhases2D>() is IBossPhases2D phases && phases.IsPhaseTwo;
            if (boss != lastBoss) { lastBoss = boss; lastPhaseTwo = phaseTwo; }
            else if (phaseTwo && !lastPhaseTwo) { lastPhaseTwo = true; phaseDip = 1.4f; }
            else lastPhaseTwo = phaseTwo;
            if (phaseDip > 0f) phaseDip -= dt;

            poll -= dt;
            if (poll <= 0f)
            {
                poll = .25f;
                // a death freezes the music: the retry finds the same track where it was
                if (!(alive && director.IsDeathSequence))
                {
                    var next = Decide(alive ? director : null);
                    if (next != Context) SwitchTo(next);
                }
            }

            float target = DuckTarget(alive ? director : null);
            gain = Mathf.MoveTowards(gain, target, dt * (target < gain ? 2.2f : .8f));   // quick to step aside, slow to return
            fade = Mathf.MoveTowards(fade, 1f, dt / FadeSeconds);
            float music = AudioSettingsStore.Music * BaseVolume * gain;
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
            if (clip == current.clip) return;   // the same track carries on (e.g. the Sanctuary into the first phase of the duel)
            if (current.clip != null) resume[current.clip] = (current.time, Time.unscaledTime);
            // swap: the playing track fades out on the other source
            (current, previous) = (previous, current);
            current.Stop();
            current.clip = clip;
            current.volume = 0f;
            fade = 0f;
            if (clip != null)
            {
                float start = 0f;
                if (!IsEnding(next) && resume.TryGetValue(clip, out var r) && (IsExploration(next) || Time.unscaledTime - r.at < ResumeWindow))
                    start = r.time;
                if (start <= 0f || start >= clip.length - .5f) { start = 0f; Starts++; }
                current.time = start;
                current.Play();
            }
            else if (!previous.isPlaying) fade = 1f;
            if (clip == null && next != MusicContext2D.Silence) Act1ProceduralAudio2D.Instance?.SetAmbienceLevel(1f);
        }
    }
}
