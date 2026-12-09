using System.Collections;
using InnerAbyss2D.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class Act1GameFlow2D : MonoBehaviour
    {
        [SerializeField] private CharacterSwitcher2D switcher;
        [SerializeField] private Act1ObjectiveController2D objectives;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private TMP_Text victoryBody;
        [SerializeField] private TMP_Text defeatBody;

        [Header("Companion safety (AI mistakes never cause Game Over)")]
        [SerializeField, Min(.5f)] private float companionRecoverySeconds = Core.BalanceConfig.CompanionRecoverySeconds;

        /// <summary>The companion currently incapacitated (kneeling), or null.</summary>
        public CombatHealth2D IncapacitatedCompanion => downedCompanion;
        /// <summary>Diagnostics: times a companion has risen after an encounter.</summary>
        public int CompanionRecoveries { get; private set; }

        private bool ended;
        // results shown once; play may continue afterwards ("Seguir explorando"), so deaths must still count
        private bool resultsShown;
        private Act1Hud2D hud;
        private CombatHealth2D downedCompanion;
        private bool switchingAllowedBeforeDowned = true;

        private void Awake()
        {
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher2D>();
            if (objectives == null) objectives = FindAnyObjectByType<Act1ObjectiveController2D>();
            hud = FindAnyObjectByType<Act1Hud2D>();
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (defeatPanel != null) defeatPanel.SetActive(false);
        }

        private void Start()
        {
            foreach (var health in FindObjectsByType<CombatHealth2D>())
                if (health.Team == CombatTeam2D.Protagonists) health.Died += OnProtagonistDied;
        }

        private void OnDestroy()
        {
            foreach (var health in FindObjectsByType<CombatHealth2D>())
                health.Died -= OnProtagonistDied;
        }

        public bool CanExit => objectives != null && objectives.IsComplete;

        public void CompleteLevel()
        {
            if (ended || resultsShown || !CanExit) return;
            var director = GameplayDirector2D.Instance;
            if (director != null)
            {
                // GDD v4 §5 P8: the Act I closes on a small unease, not on an abrupt «act completed» screen.
                // The way east into the Bosque Respirante stays open: no lock, no menu, just a quiet milestone.
                resultsShown = true;
                Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Victory);
                Core.GameSession.SetFlag("act1.complete");
                director.SnapshotHealthToSave();
                Core.GameSession.Save("act1.complete");
                director.ShowMessage("ACTO I · MAR CARMESÍ — EL DESPERTAR. El aire del Bosque Respirante llega desde el este.", 4.5f);
                return;
            }
            ended = true;
            Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Victory);
            LockCharacters();
            if (victoryBody != null) victoryBody.text = "La muestra está a salvo y el centinela ha caído. El sendero se abre hacia el interior del organismo.";
            if (victoryPanel != null) victoryPanel.SetActive(true);
            SelectDefaultButton(victoryPanel);
        }

        public void RestartLevel()
        {
            var director = GameplayDirector2D.Instance;
            if (director != null && director.IsDeathSequence)
            {
                director.RespawnAtCheckpoint();
                return;
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMenu()
        {
            if (Application.CanStreamedLevelBeLoaded("SC_MainMenu")) SceneManager.LoadScene("SC_MainMenu");
            else RestartLevel();
        }

        private bool IsCompanion(CombatHealth2D health)
        {
            if (health == null || switcher == null || switcher.ActiveCharacter == null) return false;
            return health.GetComponent<CharacterMotor2D>() != switcher.ActiveCharacter;
        }

        /// <summary>
        /// Fall hazard entry point: the active protagonist falling is a defeat; the AI companion
        /// falling is recovered beside the active character instead.
        /// </summary>
        public void HandleProtagonistFell(CombatHealth2D health)
        {
            if (ended) return;
            if (GameplayDirector2D.Instance != null)
            {
                GameplayDirector2D.Instance.HandleProtagonistFell(health);
                return;
            }
            if (!IsCompanion(health))
            {
                TriggerFallDefeat();
                return;
            }

            var follower = health.GetComponent<CompanionFollower2D>();
            var motor = health.GetComponent<CharacterMotor2D>();
            bool rejoined = follower != null && follower.ForceSafeRejoin();
            if (!rejoined && motor != null && switcher.ActiveCharacter != null && switcher.ActiveCharacter.IsGrounded)
                motor.TryWarpTo((Vector2)switcher.ActiveCharacter.transform.position + Vector2.up * .05f);
        }

        /// <summary>
        /// The companion at 0 health is incapacitated, not gone: it kneels where it fell (its own rig, "kneel_pain"), stops
        /// following, fighting and using abilities, takes no further damage (a downed body ignores hits) and never causes
        /// Game Over. Tab refuses a downed body (CharacterSwitcher2D). It rises only once the encounter is verifiably over —
        /// no engaged boss and no living hostile near it or the player for a few seconds in a row, after a minimum time
        /// down — with 1 health and a slow rise, then follows again (any regroup goes through the validated spot). A retry
        /// or a sanctuary that restores it ends the incapacitation too. If the player falls meanwhile, the usual defeat
        /// and checkpoint restart apply.
        /// </summary>
        private IEnumerator RecoverCompanion(CombatHealth2D health)
        {
            downedCompanion = health;
            switchingAllowedBeforeDowned = switcher.SwitchingAllowed;
            switcher.SetSwitchingAllowed(false);
            var motor = health.GetComponent<CharacterMotor2D>();
            var follower = health.GetComponent<CompanionFollower2D>();
            var anim = health.GetComponent<CutoutAnimator2D>();
            if (follower != null) follower.enabled = false;
            if (motor != null) motor.SetAutomatedInput(0f);
            var identity = health.GetComponent<CharacterIdentity2D>();
            string displayName = identity != null ? identity.Id.ToString() : health.name.Replace("PF_", string.Empty);
            if (hud != null) hud.ShowMessage($"{displayName} ha caído. Se levantará cuando pase el peligro.", 2.5f);

            float downTime = 0f, calm = 0f;
            while (!ended && health != null && health.IsDead && (motor == null || motor != switcher.ActiveCharacter))
            {
                float dt = Time.deltaTime;
                downTime += dt;
                var services = CompanionFollower2D.Context as CompanionServices2D;
                bool fight = services != null && motor != null && services.FightAround(motor.transform.position, 9f);
                calm = fight ? 0f : calm + dt;
                if (downTime >= companionRecoverySeconds && calm >= Core.BalanceConfig.CompanionCalmBeforeRising)
                {
                    health.Revive(Core.BalanceConfig.CompanionRiseHealth, 1.5f);
                    CompanionRecoveries++;
                    switcher.SetSwitchingAllowed(switchingAllowedBeforeDowned);   // standing again: selectable
                    if (anim != null) anim.Play("rise_slow", .15f);
                    if (hud != null) hud.ShowMessage($"{displayName} se levanta.", 2f);
                    float until = Time.time + 1.6f;
                    while (Time.time < until && !ended)
                    {
                        if (motor != null && !motor.ReceivesInput) motor.SetAutomatedInput(0f);
                        yield return null;
                    }
                    break;
                }
                yield return null;
            }
            if (ended) yield break;
            if (anim != null) anim.DownedClip = "death";
            switcher.SetSwitchingAllowed(switchingAllowedBeforeDowned);
            var director = GameplayDirector2D.Instance;
            bool absent = director != null && director.CompanionAbsent;
            if (follower != null && motor != null && switcher.Companion == motor && !absent && health != null && !health.IsDead)
                follower.enabled = true;
            downedCompanion = null;
        }

        private void OnProtagonistDied(CombatHealth2D health)
        {
            if (ended) return;
            if (IsCompanion(health))
            {
                // kneel, not the death fall: the incapacitated companion stays a body on the field
                if (health.TryGetComponent(out CutoutAnimator2D anim)) anim.DownedClip = "kneel_pain";
                if (downedCompanion == null) StartCoroutine(RecoverCompanion(health));
                return;
            }
            if (GameplayDirector2D.Instance != null)
            {
                Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Defeat);
                GameplayDirector2D.Instance.HandleActiveDeath();
                return;
            }
            ended = true;
            LockCharacters();
            Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Defeat);
            if (defeatPanel != null) defeatPanel.SetActive(true);
            SelectDefaultButton(defeatPanel);
        }

        public void TriggerFallDefeat()
        {
            if (ended) return;
            ended = true;
            LockCharacters();
            Act1ProceduralAudio2D.Instance?.Play(Act1AudioCue2D.Defeat);
            if (defeatPanel != null) defeatPanel.SetActive(true);
            if (defeatBody != null) defeatBody.text = "La caída los separa del camino. Reagrúpate en el último punto seguro e inténtalo otra vez.";
            SelectDefaultButton(defeatPanel);
        }

        private void LockCharacters()
        {
            if (switcher != null)
            {
                switcher.SetSwitchingAllowed(false);
                foreach (var motor in FindObjectsByType<CharacterMotor2D>())
                {
                    motor.SetPlayerInputEnabled(false);
                    motor.SetAutomatedInput(0f);
                }
                foreach (var follower in FindObjectsByType<CompanionFollower2D>())
                    follower.enabled = false;
            }
        }

        private static void SelectDefaultButton(GameObject panel)
        {
            if (panel == null || EventSystem.current == null) return;
            var button = panel.GetComponentInChildren<Button>(true);
            if (button != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
