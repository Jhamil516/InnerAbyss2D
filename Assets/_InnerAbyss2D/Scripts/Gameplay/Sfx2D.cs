using System.Collections.Generic;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Sound effects from the CC0 libraries (Kenney, bart, EZduzziteh; Resources/Audio/Sfx, described by
    /// sfx_bank.json: files, volume, pitch variation, minimum gap, voices and bus). One pool of voices for the whole
    /// game: a cue never plays twice in the same instant, never exceeds its voices (the oldest is taken over), varies
    /// its pitch slightly so repeats do not sound mechanical, and pans with its place on screen. Buses: EFECTOS,
    /// INTERFAZ and AMBIENTE (options); the music is MusicDirector2D's and is never touched here. Also plays the quiet
    /// ambience bed of each act. The procedural cues of BossAudio2D / Act1ProceduralAudio2D play their sample here when
    /// the bank has one (one effects pipeline, procedural sound as the fallback).
    /// </summary>
    public static class Sfx2D
    {
        public sealed class Cue
        {
            public string Id;
            public AudioClip[] Clips;
            public string[] Files;
            public float Volume, Pitch, Gap;
            public int Voices;
            public string Bus;
            public int Last = -1;
            public float LastTime = -99f;
        }

        private static Dictionary<string, Cue> cues;

        /// <summary>Plays started since load and the last cue (tests, diagnostics).</summary>
        public static int Played { get; internal set; }
        public static string LastCue { get; internal set; }
        public static readonly List<string> History = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cues = null; Played = 0; LastCue = null; History.Clear(); }

        public static IEnumerable<string> Ids { get { Load(); return cues.Keys; } }

        public static Cue Get(string id)
        {
            Load();
            return id != null && cues.TryGetValue(id, out var c) ? c : null;
        }

        public static bool Has(string id) => Get(id) != null;

        private static void Load()
        {
            if (cues != null) return;
            cues = new Dictionary<string, Cue>();
            var bank = Resources.Load<TextAsset>("Audio/Sfx/sfx_bank");
            if (bank == null || !(MiniJson.Parse(bank.text) is Dictionary<string, object> root) || !(root.TryGetValue("cues", out var c) && c is Dictionary<string, object> all)) return;
            foreach (var kv in all)
            {
                if (!(kv.Value is Dictionary<string, object> d)) continue;
                var files = new List<string>();
                if (d.TryGetValue("files", out var f) && f is List<object> list) foreach (var o in list) files.Add(o as string);
                cues[kv.Key] = new Cue
                {
                    Id = kv.Key, Files = files.ToArray(), Volume = F(d, "volume", .5f), Pitch = F(d, "pitch", 0f), Gap = F(d, "gap", .05f),
                    Voices = Mathf.Max(1, (int)F(d, "voices", 1f)), Bus = d.TryGetValue("bus", out var b) ? b as string : "sfx",
                };
            }
        }

        private static float F(Dictionary<string, object> d, string k, float fallback) =>
            d.TryGetValue(k, out var v) ? System.Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture) : fallback;

        /// <summary>The clip a cue plays next (never the same file twice in a row when it has variants).</summary>
        internal static AudioClip NextClip(Cue cue)
        {
            if (cue.Clips == null)
            {
                cue.Clips = new AudioClip[cue.Files.Length];
                for (int i = 0; i < cue.Files.Length; i++) cue.Clips[i] = Resources.Load<AudioClip>("Audio/Sfx/" + cue.Files[i]);
            }
            int n = cue.Clips.Length;
            if (n == 0) return null;
            int pick = n == 1 ? 0 : Random.Range(0, n - 1);
            if (n > 1 && pick >= cue.Last) pick++;
            cue.Last = pick;
            return cue.Clips[pick];
        }

        public static float BusVolume(string bus) =>
            bus == "ui" ? AudioSettingsStore.Ui : bus == "ambient" ? AudioSettingsStore.Ambient : AudioSettingsStore.Sfx;

        /// <summary>A non-positional cue (interface, the active character's own body).</summary>
        public static bool Play(string id, float volume = 1f, float pitch = 1f) => SfxPlayer2D.Ensure().PlayCue(Get(id), volume, pitch, null);

        /// <summary>A cue at a world point: skipped well off screen, quieter and panned toward the side it comes from.</summary>
        public static bool PlayAt(string id, Vector2 at, float volume = 1f, float pitch = 1f)
        {
            if (!ViewCull2D.InView(at, 8f)) return false;
            return SfxPlayer2D.Ensure().PlayCue(Get(id), volume, pitch, at);
        }

        /// <summary>Stops every effect voice (not the interface): a scene change or the return to the menu.</summary>
        public static void StopGameplay() { if (SfxPlayer2D.Instance != null) SfxPlayer2D.Instance.StopGameplay(); }
    }

    /// <summary>The pooled voices and the ambience beds of <see cref="Sfx2D"/>.</summary>
    public sealed class SfxPlayer2D : MonoBehaviour
    {
        public const int EffectVoices = 14, UiVoices = 3;
        public static SfxPlayer2D Instance { get; private set; }

        private sealed class Voice
        {
            public AudioSource Source;
            public Sfx2D.Cue Cue;
            public float Started, Base;
        }

        private readonly List<Voice> effects = new List<Voice>(), ui = new List<Voice>();
        private AudioSource bedA, bedB, accent;
        private string bed;
        private float bedFade = 1f, bedVolume, nextAccent, poll;

        /// <summary>The ambience bed playing now (tests, diagnostics).</summary>
        public string Bed => bed;
        /// <summary>Volume given to the last voice started (bus included; tests check the options reach it).</summary>
        public float LastVolume { get; private set; }
        public int ActiveVoices { get { int n = 0; foreach (var v in effects) if (v.Source.isPlaying) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static SfxPlayer2D Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[INNER ABYSS] Sound effects");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SfxPlayer2D>();
            return Instance;
        }

        private AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.priority = loop ? 200 : 96;
            return s;
        }

        private void Awake()
        {
            for (int i = 0; i < EffectVoices; i++) effects.Add(new Voice { Source = NewSource("Effect voice " + i, false) });
            for (int i = 0; i < UiVoices; i++) ui.Add(new Voice { Source = NewSource("Interface voice " + i, false) });
            bedA = NewSource("Ambience bed A", true);
            bedB = NewSource("Ambience bed B", true);
            accent = NewSource("Ambience accent", false);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => StopGameplay();

        public void StopGameplay()
        {
            foreach (var v in effects) { v.Source.Stop(); v.Cue = null; }
            accent.Stop();
        }

        internal bool PlayCue(Sfx2D.Cue cue, float volume, float pitch, Vector2? at)
        {
            if (cue == null) return false;
            float now = Time.unscaledTime;
            if (now - cue.LastTime < cue.Gap) return false;     // the same cue twice in one blow
            var pool = cue.Bus == "ui" ? ui : effects;
            // its own voices first: over its limit the oldest of them is taken over; otherwise a free voice, else the oldest
            Voice pick = null, oldestOwn = null, oldest = null;
            int own = 0;
            foreach (var v in pool)
            {
                bool busy = v.Source.isPlaying;
                if (busy && v.Cue == cue) { own++; if (oldestOwn == null || v.Started < oldestOwn.Started) oldestOwn = v; }
                if (!busy && pick == null) pick = v;
                if (oldest == null || v.Started < oldest.Started) oldest = v;
            }
            if (own >= cue.Voices) pick = oldestOwn;
            if (pick == null) pick = oldest;
            var clip = Sfx2D.NextClip(cue);
            if (clip == null) return false;
            cue.LastTime = now;
            float gain = cue.Volume * Mathf.Clamp(volume, 0f, 2f);
            float pan = 0f;
            if (at.HasValue)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    float halfW = (cam.orthographic ? cam.orthographicSize : 6f) * cam.aspect;
                    float dx = at.Value.x - cam.transform.position.x;
                    pan = Mathf.Clamp(dx / Mathf.Max(1f, halfW), -1f, 1f) * .45f;
                    float outside = Mathf.Max(0f, Mathf.Abs(dx) - halfW);
                    gain *= 1f - Mathf.Clamp01(outside / 8f) * .7f;
                }
            }
            var s = pick.Source;
            s.Stop();
            s.clip = clip;
            s.pitch = pitch * (1f + Random.Range(-cue.Pitch, cue.Pitch));
            s.panStereo = pan;
            pick.Base = gain;
            s.volume = gain * Sfx2D.BusVolume(cue.Bus);
            LastVolume = s.volume;
            pick.Cue = cue;
            pick.Started = now;
            s.Play();
            Sfx2D.Played++;
            Sfx2D.LastCue = cue.Id;
            Sfx2D.History.Add(cue.Id);
            if (Sfx2D.History.Count > 64) Sfx2D.History.RemoveAt(0);
            return true;
        }

        // ------------------------------------------------------------------ ambience
        private static string BedFor(GameplayDirector2D director)
        {
            if (director == null || !director.isActiveAndEnabled || FinalEnding2D.Instance != null) return null;
            var active = director.Active;
            var area = active != null && director.Layout != null ? director.Layout.AreaAt(active.transform.position.x) : null;
            string id = area?.id ?? string.Empty;
            if (id.StartsWith("act2")) return "amb.act2";
            if (id == "act3.area.labs") return "amb.labs";
            if (id.StartsWith("act3")) return "amb.act3";
            if (id.StartsWith("act4")) return "amb.act4";
            return "amb.act1";
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // live bus volumes (the options can change while a long cue plays)
            foreach (var v in effects) if (v.Source.isPlaying && v.Cue != null) v.Source.volume = v.Base * Sfx2D.BusVolume(v.Cue.Bus);
            var director = GameplayDirector2D.Instance;
            poll -= dt;
            if (poll <= 0f)
            {
                poll = .5f;
                string next = BedFor(director);
                if (next != bed) SwitchBed(next);
            }
            bedFade = Mathf.MoveTowards(bedFade, 1f, dt / 2.5f);
            float amb = AudioSettingsStore.Ambient;
            bool quiet = director != null && (director.IsDeathSequence || director.ActiveBoss != null);
            float target = bedVolume * amb * (quiet ? .45f : 1f);
            if (bedA.clip != null) bedA.volume = target * bedFade;
            if (bedB.isPlaying) { bedB.volume = target * (1f - bedFade); if (bedFade >= 1f) bedB.Stop(); }
            accent.volume = Mathf.Min(accent.volume, 1f);
            if (bed != null && Time.unscaledTime >= nextAccent)
            {
                nextAccent = Time.unscaledTime + Random.Range(8f, 15f);
                var cue = Sfx2D.Get("accent." + bed.Substring(4).Replace("labs", "act3"));
                var clip = cue != null && !quiet ? Sfx2D.NextClip(cue) : null;
                if (clip != null)
                {
                    accent.pitch = 1f + Random.Range(-cue.Pitch, cue.Pitch);
                    accent.volume = cue.Volume * amb;
                    accent.clip = clip;
                    accent.Play();
                }
            }
        }

        private void SwitchBed(string next)
        {
            bed = next;
            (bedA, bedB) = (bedB, bedA);
            var cue = Sfx2D.Get(next);
            var clip = cue != null ? Sfx2D.NextClip(cue) : null;
            bedA.Stop();
            bedA.clip = clip;
            bedVolume = cue != null ? cue.Volume : 0f;
            bedA.volume = 0f;
            if (clip != null) bedA.Play();
            bedFade = 0f;
            nextAccent = Time.unscaledTime + Random.Range(4f, 9f);
        }
    }
}
