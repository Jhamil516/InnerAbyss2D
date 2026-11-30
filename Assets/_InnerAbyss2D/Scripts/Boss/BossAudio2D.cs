using System.Collections.Generic;
using InnerAbyss2D.UI;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum BossCue2D { Roar, Growl, Windup, Impact, WallImpact, Swoosh, Step, Charge, Burst, Orb, Hiss, Hurt, Parry, Stun, PhaseShift, Death, Heartbeat, Swell, Chime,
                            BladeShing, BladeWhoosh, GuardianVoice, GuardianCry, GuardRing, GuardianDeath,
                            HopeChord, FriendshipPhrase, SentinelRoar }

    /// <summary>
    /// Original procedural audio for the Crimson Sentinel (no third-party samples): every cue is
    /// synthesised at load from filtered noise, sub-bass, formant-like growls and pitch sweeps, and
    /// two combat loops (Guardián de la Barrera / Núcleo Desestabilizado) crossfade with the Act I
    /// ambience. Volumes follow the player's Music/SFX settings through <see cref="AudioBusSource"/>.
    /// </summary>
    public sealed class BossAudio2D : MonoBehaviour
    {
        private const int Rate = 22050;
        private static BossAudio2D instance;
        private readonly Dictionary<BossCue2D, AudioClip> cues = new Dictionary<BossCue2D, AudioClip>();
        private readonly Dictionary<BossCue2D, float> lastPlayed = new Dictionary<BossCue2D, float>();
        private AudioSource sfx, musicA, musicB;
        private AudioClip loopOne, loopTwo;
        private int musicLevel;
        private float musicWeight;

        public static int MusicLevel => instance != null ? instance.musicLevel : 0;
        public static int CueCount => instance != null ? instance.cues.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("[INNER ABYSS] Boss audio").AddComponent<BossAudio2D>();
        }

        public static void Play(BossCue2D cue, float delay = 0f)
        {
            Ensure();
            instance.PlayInternal(cue, delay);
        }

        /// <summary>0 = exploration ambience, 1 = phase I loop, 2 = phase II loop.</summary>
        /// <summary>True while a licensed track plays (MusicDirector2D): the procedural loops stay silent.</summary>
        public static bool ExternalMusic { get; set; }

        /// <summary>The synthesised clip of a cue (tests export them to WAV for listening).</summary>
        public static AudioClip Cue(BossCue2D cue)
        {
            Ensure();
            return instance != null && instance.cues.TryGetValue(cue, out var c) ? c : null;
        }

        public static void SetCombatMusic(int level)
        {
            Ensure();
            instance.musicLevel = Mathf.Clamp(level, 0, 2);
        }

        private void Awake()
        {
            sfx = Source("Boss SFX", AudioBus.Sfx, .8f, false);
            musicA = Source("Boss music I", AudioBus.Music, .55f, true);
            musicB = Source("Boss music II", AudioBus.Music, .55f, true);
            Build();
            musicA.clip = loopOne; musicB.clip = loopTwo;
            musicA.volume = musicB.volume = 0f;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            foreach (var c in cues.Values) if (c != null) Destroy(c);
            if (loopOne != null) Destroy(loopOne);
            if (loopTwo != null) Destroy(loopTwo);
        }

        private AudioSource Source(string n, AudioBus bus, float volume, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            go.AddComponent<AudioBusSource>().Configure(bus, volume);
            return s;
        }

        // recorded samples of the CC0 library (Sfx2D) for the cues that have one: «replace» drops the synthesised
        // sound, otherwise the sample is layered on it (voices, roars and chords stay the original synthesis)
        private static readonly Dictionary<BossCue2D, (string id, float volume, float pitch, bool replace)> Samples =
            new Dictionary<BossCue2D, (string, float, float, bool)>
            {
                { BossCue2D.Step, ("boss.step", 1f, 1f, true) },
                { BossCue2D.Impact, ("boss.slam", 1f, 1f, true) },
                { BossCue2D.WallImpact, ("boss.crash", 1f, 1f, true) },
                { BossCue2D.Parry, ("parry", 1f, .95f, true) },
                { BossCue2D.Heartbeat, ("heartbeat.slow", 1f, 1f, true) },
                { BossCue2D.BladeWhoosh, ("sword.swing", 1f, .9f, true) },
                { BossCue2D.BladeShing, ("clash", .8f, 1f, false) },
                { BossCue2D.GuardRing, ("boss.guard", 1f, 1f, false) },
                { BossCue2D.Orb, ("enemy.shot", .9f, .8f, false) },
                { BossCue2D.Burst, ("boss.crash", .6f, 1.1f, false) },
                { BossCue2D.Hiss, ("boss.spores", 1f, 1f, false) },
                { BossCue2D.Swoosh, ("boss.dash", .8f, 1f, false) },
                { BossCue2D.Hurt, ("hit.flesh", .7f, .8f, false) },
                { BossCue2D.Stun, ("hit.armor", .8f, .8f, false) },
                { BossCue2D.Charge, ("energy.surge", .6f, .9f, false) },
                { BossCue2D.PhaseShift, ("boss.phase", 1f, 1f, false) },
                { BossCue2D.Death, ("boss.death", 1f, 1f, false) },
                { BossCue2D.SentinelRoar, ("boss.roar.sentinel", 1f, .9f, false) },   // a creature roar over the synthesised one
            };

        /// <summary>The library sample a cue plays (null: synthesised only). Tests read it.</summary>
        public static string SampleOf(BossCue2D cue) => Samples.TryGetValue(cue, out var s) && Sfx2D.Has(s.id) ? s.id : null;

        private System.Collections.IEnumerator Delayed(string id, float delay, float volume, float pitch)
        {
            yield return new WaitForSecondsRealtime(delay);
            Sfx2D.Play(id, volume, pitch);
        }

        private void PlayInternal(BossCue2D cue, float delay)
        {
            if (!cues.TryGetValue(cue, out var clip) || clip == null) return;
            // avoid machine-gun repeats of the same cue in one frame burst
            if (lastPlayed.TryGetValue(cue, out float t) && Time.unscaledTime - t < .06f) return;
            lastPlayed[cue] = Time.unscaledTime;
            if (Samples.TryGetValue(cue, out var sample) && Sfx2D.Has(sample.id))
            {
                if (delay <= 0f) Sfx2D.Play(sample.id, sample.volume, sample.pitch);
                else StartCoroutine(Delayed(sample.id, delay, sample.volume, sample.pitch));
                if (sample.replace) return;
            }
            if (delay <= 0f) { sfx.pitch = 1f; sfx.PlayOneShot(clip); return; }
            var go = new GameObject("Boss cue (delayed)");
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.spatialBlend = 0f;
            s.volume = sfx.volume;
            s.PlayDelayed(delay);
            Destroy(go, delay + clip.length + .1f);
        }

        private void Update()
        {
            // crossfade the combat loops and duck the exploration ambience
            float target = musicLevel == 0 ? 0f : 1f;
            musicWeight = Mathf.MoveTowards(musicWeight, target, Time.unscaledDeltaTime / 1.5f);
            float baseVol = ExternalMusic ? 0f : musicA.GetComponent<AudioBusSource>() != null ? AudioSettingsStore.Music * .55f : .55f;
            SetLoop(musicA, musicLevel == 1 ? musicWeight * baseVol : Mathf.MoveTowards(musicA.volume, 0f, Time.unscaledDeltaTime * .5f));
            SetLoop(musicB, musicLevel == 2 ? musicWeight * baseVol : Mathf.MoveTowards(musicB.volume, 0f, Time.unscaledDeltaTime * .5f));
            if (!ExternalMusic) Act1ProceduralAudio2D.Instance?.SetAmbienceLevel(1f - musicWeight * .85f);
        }

        private static void SetLoop(AudioSource s, float volume)
        {
            s.volume = volume;
            if (volume > .001f && !s.isPlaying) s.Play();
            else if (volume <= .001f && s.isPlaying) s.Stop();
        }

        // ------------------------------------------------------------------ synthesis
        private void Build()
        {
            cues[BossCue2D.Roar] = Roar("Sentinel roar", 1.6f, 70f, 1f);
            cues[BossCue2D.SentinelRoar] = cues[BossCue2D.Roar];
            cues[BossCue2D.Growl] = Roar("Sentinel growl", .7f, 55f, .55f);
            cues[BossCue2D.Windup] = Rise("Wind-up creak", .55f, 90f, 260f, .5f);
            cues[BossCue2D.Charge] = Rise("Energy gather", .6f, 140f, 520f, .55f);
            cues[BossCue2D.Impact] = Thump("Heavy impact", .7f, 95f, 32f, 1f);
            cues[BossCue2D.WallImpact] = Thump("Wall impact", .9f, 120f, 28f, 1f, crack: true);
            cues[BossCue2D.Step] = Thump("Heavy step", .3f, 70f, 38f, .5f);
            cues[BossCue2D.Swoosh] = Noise("Leap swoosh", .45f, 900f, 300f, .45f);
            cues[BossCue2D.Burst] = Thump("Defensive burst", .8f, 160f, 40f, .9f, crack: true);
            cues[BossCue2D.Orb] = Rise("Orb launch", .4f, 220f, 680f, .45f);
            cues[BossCue2D.Hiss] = Noise("Acid hiss", .9f, 3000f, 1800f, .25f);
            cues[BossCue2D.Hurt] = Thump("Carapace hit", .22f, 300f, 140f, .45f, crack: true);
            cues[BossCue2D.Parry] = Bell("Parry clang", .55f, 880f, .7f);
            cues[BossCue2D.Stun] = Bell("Stunned ring", .9f, 520f, .45f, wobble: true);
            cues[BossCue2D.PhaseShift] = Rise("Core destabilises", 2f, 45f, 180f, .8f, rumble: true);
            cues[BossCue2D.Death] = Roar("Sentinel death", 2.6f, 85f, 1f, falling: true);
            cues[BossCue2D.Heartbeat] = Heartbeat();
            cues[BossCue2D.Swell] = Rise("Organism swell", 4f, 38f, 110f, .7f, rumble: true);
            cues[BossCue2D.Chime] = Bell("Awakening chime", 2.2f, 660f, .35f, wobble: true);
            // Guardián del Umbral (Acto III): a duelist of blade and core — metallic, airy, a higher resonant voice
            cues[BossCue2D.BladeShing] = Bell("Blade shing", .42f, 1760f, .42f, wobble: true);
            cues[BossCue2D.BladeWhoosh] = Noise("Blade whoosh", .28f, 5200f, 1400f, .5f);
            cues[BossCue2D.GuardianVoice] = Roar("Guardian voice", 1.1f, 150f, .6f);
            cues[BossCue2D.GuardianCry] = Rise("Execution gather", 1.3f, 320f, 1500f, .55f);
            cues[BossCue2D.GuardRing] = Bell("Guard ring", .7f, 1320f, .4f, wobble: true);
            cues[BossCue2D.GuardianDeath] = Roar("Guardian death", 2.2f, 170f, .8f, falling: true);
            // Distrito del Silencio (Acto III): the brief hope of the healing attempt, and the friendship theme left unfinished
            cues[BossCue2D.HopeChord] = Chord("Hope chord", 4.2f, new[] { 261.6f, 329.6f, 392f, 523.3f }, .5f);
            cues[BossCue2D.FriendshipPhrase] = Melody("Friendship phrase (unfinished)", new[] { 392f, 440f, 493.9f, 587.3f, 523.3f, 493.9f, 440f }, .62f, .5f);
            loopOne = CombatLoop("Boss loop I - Guardián de la Barrera", 92f, false);
            loopTwo = CombatLoop("Boss loop II - Núcleo Desestabilizado", 112f, true);
        }

        private static AudioClip Make(string name, float[] data, int channels = 1)
        {
            var clip = AudioClip.Create(name, data.Length / channels, channels, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Env(float u, float attack, float release) =>
            Mathf.Clamp01(u / Mathf.Max(.001f, attack)) * Mathf.Clamp01((1f - u) / Mathf.Max(.001f, release));

        /// <summary>Organic roar: band-limited noise shaped by a formant-like resonance plus AM growl.</summary>
        private static AudioClip Roar(string name, float seconds, float baseHz, float gain, bool falling = false)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float lp = 0f, bp = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, t = (float)i / Rate;
                float pitch = baseHz * (falling ? Mathf.Lerp(1.15f, .55f, u) : (1f + .25f * Mathf.Sin(u * Mathf.PI)));
                phase += pitch / Rate;
                float growl = .55f + .45f * Mathf.Sin(2f * Mathf.PI * (pitch * .5f) * t);
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                float cutoff = Mathf.Lerp(.05f, .16f, Mathf.Sin(u * Mathf.PI));
                lp += (noise - lp) * cutoff;
                bp += (lp - bp) * .3f;
                float body = Mathf.Sin(2f * Mathf.PI * phase) * .6f + Mathf.Sin(4f * Mathf.PI * phase) * .25f;
                float s = (bp * 2.2f * growl + body * .5f * growl) * Env(u, .12f, .35f);
                d[i] = Mathf.Clamp(s * .55f * gain, -.9f, .9f);
            }
            return Make(name, d);
        }

        private static AudioClip Thump(string name, float seconds, float startHz, float endHz, float gain, bool crack = false)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float hz = Mathf.Lerp(startHz, endHz, Mathf.Sqrt(u));
                phase += hz / Rate;
                float sub = Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-u * 5f);
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                lp += (noise - lp) * .25f;
                float click = lp * Mathf.Exp(-u * (crack ? 14f : 30f)) * (crack ? 1.2f : .6f);
                d[i] = Mathf.Clamp((sub * .9f + click) * gain * .7f, -.95f, .95f);
            }
            return Make(name, d);
        }

        private static AudioClip Rise(string name, float seconds, float fromHz, float toHz, float gain, bool rumble = false)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float hz = Mathf.Lerp(fromHz, toHz, u * u);
                phase += hz / Rate;
                float tone = Mathf.Sin(2f * Mathf.PI * phase) + .35f * Mathf.Sin(2f * Mathf.PI * phase * 1.5f + Mathf.Sin(u * 30f));
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                lp += (noise - lp) * Mathf.Lerp(.02f, .2f, u);
                float rum = rumble ? Mathf.Sin(2f * Mathf.PI * 38f * i / Rate) * .6f : 0f;
                d[i] = Mathf.Clamp((tone * .45f + lp * .9f + rum) * Env(u, .5f, .12f) * gain * .5f, -.9f, .9f);
            }
            return Make(name, d);
        }

        private static AudioClip Noise(string name, float seconds, float fromCut, float toCut, float gain)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float k = Mathf.Clamp01(Mathf.Lerp(fromCut, toCut, u) / Rate * 6.28f);
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * k;
                d[i] = lp * Env(u, .2f, .5f) * gain * 1.4f;
            }
            return Make(name, d);
        }

        private static AudioClip Bell(string name, float seconds, float hz, float gain, bool wobble = false)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, t = (float)i / Rate;
                float w = wobble ? 1f + .03f * Mathf.Sin(t * 18f) : 1f;
                float s = Mathf.Sin(2f * Mathf.PI * hz * w * t) * .6f + Mathf.Sin(2f * Mathf.PI * hz * 2.76f * t) * .25f + Mathf.Sin(2f * Mathf.PI * hz * 5.4f * t) * .12f;
                d[i] = s * Mathf.Exp(-u * 6f) * Mathf.Clamp01(u * 200f) * gain * .6f;
            }
            return Make(name, d);
        }

        /// <summary>A warm swelling chord (soft attack, long release, gentle vibrato).</summary>
        private static AudioClip Chord(string name, float seconds, float[] hz, float gain)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, t = (float)i / Rate;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 3.2f)) * Mathf.Clamp01((1f - u) * 2.4f);
                float s = 0f;
                for (int k = 0; k < hz.Length; k++)
                {
                    float f = hz[k] * (1f + .004f * Mathf.Sin(t * 5.1f + k));
                    s += Mathf.Sin(2f * Mathf.PI * f * t) * .7f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * .12f;
                }
                d[i] = s / hz.Length * env * gain;
            }
            return Make(name, d);
        }

        /// <summary>A soft bell-voiced melody; the last note fades without resolving (an unfinished phrase).</summary>
        private static AudioClip Melody(string name, float[] notes, float noteSeconds, float gain)
        {
            int per = (int)(noteSeconds * Rate), n = per * notes.Length + Rate;
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                bool last = k == notes.Length - 1;
                int len = last ? per + Rate : (int)(per * 1.6f);
                for (int j = 0; j < len && k * per + j < n; j++)
                {
                    float t = (float)j / Rate, u = (float)j / len;
                    float env = Mathf.Clamp01(t * 30f) * Mathf.Exp(-u * (last ? 2.2f : 3.5f)) * (last ? .8f : 1f);
                    float s = Mathf.Sin(2f * Mathf.PI * notes[k] * t) * .65f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * t) * .18f
                              + Mathf.Sin(2f * Mathf.PI * notes[k] * .5f * t) * .12f;
                    d[k * per + j] += s * env * gain * .6f;
                }
            }
            return Make(name, d);
        }

        /// <summary>Lub-dub heartbeat: two muffled low thumps (one second).</summary>
        private static AudioClip Heartbeat()
        {
            int n = Rate;
            var d = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float a = t < .32f ? Mathf.Exp(-t * 18f) : 0f;
                float b = t >= .28f ? Mathf.Exp(-(t - .28f) * 14f) * .75f : 0f;
                float env = a + b;
                float hz = 48f + 30f * env;
                phase += hz / Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * phase) * env * .8f;
            }
            return Make("Heartbeat", d);
        }

        /// <summary>Stereo combat loop: drum-like membrane hits, sub drone and (phase II) tense tremolo.</summary>
        private static AudioClip CombatLoop(string name, float bpm, bool enraged)
        {
            float beat = 60f / bpm;
            int bars = 4;
            float seconds = beat * 4f * bars;
            int n = (int)(seconds * Rate);
            var d = new float[n * 2];
            int[] pattern = enraged ? new[] { 0, 3, 4, 6, 8, 11, 12, 14 } : new[] { 0, 6, 8, 14 };   // sixteenth-note grid per bar
            var rnd = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float barPos = (t % (beat * 4f)) / (beat / 4f);   // in sixteenths
                float drum = 0f;
                foreach (int p in pattern)
                {
                    float dt = (barPos - p) * beat / 4f;
                    if (dt < 0f || dt > .5f) continue;
                    float hz = 60f + 45f * Mathf.Exp(-dt * 30f);
                    drum += Mathf.Sin(2f * Mathf.PI * hz * dt) * Mathf.Exp(-dt * 9f);
                }
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                lp += (noise - lp) * .02f;
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * .35f + Mathf.Sin(2f * Mathf.PI * 41.2f * t) * .25f;
                drone *= .7f + .3f * Mathf.Sin(2f * Mathf.PI * t / (beat * 4f));
                float tension = 0f;
                if (enraged)
                {
                    float trem = .5f + .5f * Mathf.Sin(2f * Mathf.PI * t * 12f);
                    tension = (Mathf.Sin(2f * Mathf.PI * 220f * t) + Mathf.Sin(2f * Mathf.PI * 233f * t) * .7f + Mathf.Sin(2f * Mathf.PI * 329.6f * t) * .4f) * .12f * trem;
                }
                float s = drum * .55f + drone * .22f + lp * .4f + tension;
                float pan = Mathf.Sin(t * .7f) * .15f;
                d[i * 2] = Mathf.Clamp(s * (1f - pan) * .5f, -.9f, .9f);
                d[i * 2 + 1] = Mathf.Clamp(s * (1f + pan) * .5f, -.9f, .9f);
            }
            return Make(name, d, 2);
        }
    }
}
