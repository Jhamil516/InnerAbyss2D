using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    public enum Act1AudioCue2D { Jump, Land, Dash, Attack, Interact, Pickup, Impact, Damage, Victory, Defeat, Ui }

    [DisallowMultipleComponent]
    public sealed class Act1ProceduralAudio2D : MonoBehaviour
    {
        public static Act1ProceduralAudio2D Instance { get; private set; }

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField, Range(0f, 1f)] private float musicVolume = .32f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = .65f;

        private readonly Dictionary<CombatHealth2D, int> healthValues = new Dictionary<CombatHealth2D, int>();
        private readonly Dictionary<CharacterMotor2D, bool> airborne = new Dictionary<CharacterMotor2D, bool>();
        private readonly List<CharacterMotor2D> motors = new List<CharacterMotor2D>();
        private readonly Dictionary<Act1AudioCue2D, AudioClip> cues = new Dictionary<Act1AudioCue2D, AudioClip>();
        private AudioSource musicSource;
        private AudioSource effectsSource;
        private Act1ObjectiveController2D objectives;
        private bool previousSample;
        private bool previousEnemyDefeated;
        private InputAction jumpAction, dashAction, attackAction, interactAction;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            musicSource = CreateSource("Crimson Sea - Procedural Ambience", AudioBus.Music, musicVolume, true);
            musicSource.clip = CreateAmbientLoop();
            musicSource.Play();
            effectsSource = CreateSource("Act I - Procedural Effects", AudioBus.Sfx, effectsVolume, false);
            CreateCues();
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            AudioSettingsStore.Apply();
        }

        private void OnEnable()
        {
            if (actions == null) return;
            jumpAction = actions.FindAction("Gameplay/Jump", false);
            dashAction = actions.FindAction("Gameplay/Dash", false);
            attackAction = actions.FindAction("Gameplay/Attack", false);
            interactAction = actions.FindAction("Gameplay/Interact", false);
            if (jumpAction != null) jumpAction.performed += OnJump;
            if (dashAction != null) dashAction.performed += OnDash;
            if (attackAction != null) attackAction.performed += OnAttack;
            if (interactAction != null) interactAction.performed += OnInteract;
        }

        private void Start()
        {
            if (objectives != null)
            {
                previousSample = objectives.HasSample;
                previousEnemyDefeated = objectives.EnemyDefeated;
                objectives.ProgressChanged += OnObjectiveChanged;
            }
            foreach (var health in FindObjectsByType<CombatHealth2D>())
            {
                healthValues[health] = health.CurrentHealth;
                health.HealthChanged += OnHealthChanged;
            }
            motors.Clear();
            motors.AddRange(FindObjectsByType<CharacterMotor2D>());
            foreach (var motor in motors)
                airborne[motor] = !motor.IsGrounded;
        }

        private void Update()
        {
            foreach (var motor in motors)
            {
                bool wasAirborne = airborne.TryGetValue(motor, out bool previous) && previous;
                bool isGrounded = motor.IsGrounded;
                if (wasAirborne && isGrounded) Play(Act1AudioCue2D.Land);
                airborne[motor] = !isGrounded;
            }
        }

        private void OnDestroy()
        {
            if (jumpAction != null) jumpAction.performed -= OnJump;
            if (dashAction != null) dashAction.performed -= OnDash;
            if (attackAction != null) attackAction.performed -= OnAttack;
            if (interactAction != null) interactAction.performed -= OnInteract;
            if (objectives != null) objectives.ProgressChanged -= OnObjectiveChanged;
            foreach (var health in healthValues.Keys)
                if (health != null) health.HealthChanged -= OnHealthChanged;
            if (musicSource != null && musicSource.clip != null) Destroy(musicSource.clip);
            foreach (var clip in cues.Values)
                if (clip != null) Destroy(clip);
            if (Instance == this) Instance = null;
        }

        /// <summary>Scales the exploration ambience (ducked under boss music). 1 = normal.</summary>
        public void SetAmbienceLevel(float level)
        {
            if (musicSource == null) return;
            musicSource.volume = Mathf.Clamp01(level) * musicVolume * InnerAbyss2D.UI.AudioSettingsStore.Music;
        }

        public void Play(Act1AudioCue2D cue)
        {
            // with the effect library present: the body, sword and hits are played on their real events by
            // CharacterFeedback2D / EnemyFeedback2D (never on a key press), the interface by its samples
            if (Sfx2D.Has("land"))
            {
                switch (cue)
                {
                    case Act1AudioCue2D.Jump: case Act1AudioCue2D.Land: case Act1AudioCue2D.Dash:
                    case Act1AudioCue2D.Attack: case Act1AudioCue2D.Impact: case Act1AudioCue2D.Damage:
                        return;
                    case Act1AudioCue2D.Pickup: Sfx2D.Play("ui.pickup"); return;
                    case Act1AudioCue2D.Interact: Sfx2D.Play("ui.select"); return;
                    case Act1AudioCue2D.Ui: Sfx2D.Play("ui.move"); return;
                }
            }
            if (cues.TryGetValue(cue, out AudioClip clip) && clip != null)
                effectsSource?.PlayOneShot(clip);
        }

        private AudioSource CreateSource(string sourceName, AudioBus bus, float volume, bool loop)
        {
            var sourceObject = new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);
            var source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 1f;
            sourceObject.AddComponent<AudioBusSource>().Configure(bus, volume);
            return source;
        }

        private void CreateCues()
        {
            AddCue(Act1AudioCue2D.Jump, "Jump - soft membrane", 390f, 620f, .15f);
            AddCue(Act1AudioCue2D.Land, "Land - tissue thump", 105f, 54f, .16f);
            AddCue(Act1AudioCue2D.Dash, "Dash - fluid sweep", 760f, 250f, .20f);
            AddCue(Act1AudioCue2D.Attack, "Attack - blade pulse", 560f, 180f, .14f);
            AddCue(Act1AudioCue2D.Interact, "Interact - cell chime", 680f, 820f, .22f);
            AddCue(Act1AudioCue2D.Pickup, "Sample - clear chime", 620f, 1040f, .30f);
            AddCue(Act1AudioCue2D.Impact, "Impact - muted hit", 180f, 70f, .18f);
            AddCue(Act1AudioCue2D.Damage, "Damage - low pulse", 130f, 48f, .24f);
            AddCue(Act1AudioCue2D.Victory, "Victory - resolving chord", 460f, 740f, .48f);
            AddCue(Act1AudioCue2D.Defeat, "Defeat - descending pulse", 240f, 75f, .55f);
            AddCue(Act1AudioCue2D.Ui, "UI - short click", 900f, 1080f, .07f);
        }

        private void AddCue(Act1AudioCue2D cue, string clipName, float startHz, float endHz, float seconds)
        {
            cues[cue] = CreateSweep(clipName, startHz, endHz, seconds);
        }

        private static AudioClip CreateSweep(string clipName, float startHz, float endHz, float seconds)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.CeilToInt(sampleRate * seconds));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float normalized = (float)i / (count - 1);
                float envelope = Mathf.Sin(normalized * Mathf.PI);
                float frequency = Mathf.Lerp(startHz, endHz, normalized);
                float organic = Mathf.Sin(2f * Mathf.PI * (frequency * .5f) * t) * .2f;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * frequency * t) + organic) * envelope * .2f;
            }
            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoop()
        {
            const int sampleRate = 22050;
            const int seconds = 24;
            int frames = sampleRate * seconds;
            var samples = new float[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / sampleRate;
                float pulse = .78f + .22f * Mathf.Sin(2f * Mathf.PI * .09f * t);
                float swell = .72f + .28f * Mathf.Sin(2f * Mathf.PI * .035f * t + .7f);
                float pad = (Mathf.Sin(2f * Mathf.PI * 55f * t) * .35f
                    + Mathf.Sin(2f * Mathf.PI * 82.4f * t + .4f) * .22f
                    + Mathf.Sin(2f * Mathf.PI * 110f * t + 1.1f) * .13f
                    + Mathf.Sin(2f * Mathf.PI * 164.8f * t + Mathf.Sin(t * .2f)) * .07f) * pulse * swell;
                float lfo = Mathf.Sin(t * 1.7f) * .002f;
                samples[i * 2] = Mathf.Clamp(pad * .11f + lfo, -.16f, .16f);
                samples[i * 2 + 1] = Mathf.Clamp(pad * .105f - lfo, -.16f, .16f);
            }
            var clip = AudioClip.Create("Act I - Procedural Tissue Ambience", frames, 2, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnJump(InputAction.CallbackContext context) => Play(Act1AudioCue2D.Jump);
        private void OnDash(InputAction.CallbackContext context) => Play(Act1AudioCue2D.Dash);
        private void OnAttack(InputAction.CallbackContext context) => Play(Act1AudioCue2D.Attack);
        private void OnInteract(InputAction.CallbackContext context) => Play(Act1AudioCue2D.Interact);

        private void OnHealthChanged(CombatHealth2D health)
        {
            int previous = healthValues.TryGetValue(health, out int value) ? value : health.MaximumHealth;
            healthValues[health] = health.CurrentHealth;
            if (health.CurrentHealth < previous)
                Play(health.Team == CombatTeam2D.Protagonists ? Act1AudioCue2D.Damage : Act1AudioCue2D.Impact);
        }

        private void OnObjectiveChanged()
        {
            if (objectives == null) return;
            if (!previousSample && objectives.HasSample) Play(Act1AudioCue2D.Pickup);
            if (!previousEnemyDefeated && objectives.EnemyDefeated) Play(Act1AudioCue2D.Impact);
            previousSample = objectives.HasSample;
            previousEnemyDefeated = objectives.EnemyDefeated;
        }
    }
}
