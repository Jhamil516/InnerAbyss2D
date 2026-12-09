using System;
using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Contextual defense on K / right mouse (Gameplay/Defend).
    /// Kael: hold to guard frontal hits; pressing just before a hit is a parry that staggers the attacker.
    /// Cero: tap to evade (short hop with invulnerability); evading at the last moment is a precise evade.
    /// Timings come from <see cref="BalanceConfig"/> (proposed values).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor2D), typeof(CharacterIdentity2D))]
    public sealed class ProtagonistDefense2D : MonoBehaviour, IDamageModifier2D, ICompanionDefence2D
    {
        private CharacterMotor2D motor;
        private CharacterIdentity2D identity;
        private InputAction defendAction;
        private float pressTime = -10f;
        private float evadeStart = -10f;
        private float evadeCooldownRemaining;
        private SpriteRenderer guardArc;
        private bool preciseRewardedThisEvade;

        public bool IsKael => identity != null && identity.Id == CharacterId.Kael;
        public bool IsGuarding => IsKael && motor != null && !motor.ControlLocked
                                  && (SimulatedGuard || (defendAction != null && motor.ReceivesInput && defendAction.IsPressed()));
        /// <summary>Holds Kael's guard without input (tests, scripted scenes, companion AI).</summary>
        public bool SimulatedGuard { get; set; }

        /// <summary>The defend button pressed now, without input: Kael's parry window opens, Cero evades.</summary>
        public void PressDefendNow()
        {
            if (motor == null || motor.ControlLocked) return;
            pressTime = Time.time;
            if (!IsKael) TryEvade();
        }
        public bool IsEvading => !IsKael && Time.time - evadeStart <= BalanceConfig.CeroEvadeDuration;

        // Upgrade modifiers
        public float ParryWindowBonus { get; set; }
        public float ParryStaggerBonus { get; set; }
        public float PreciseWindowBonus { get; set; }
        public float PreciseEnergyMultiplier { get; set; } = 1f;

        /// <summary>(kind, position) kind: "parry", "block", "evade", "precise".</summary>
        public event Action<string, Vector2> DefenseEvent;

        public void Initialize(InputActionAsset actions)
        {
            motor = GetComponent<CharacterMotor2D>();
            identity = GetComponent<CharacterIdentity2D>();
            if (defendAction != null) defendAction.performed -= OnDefendPerformed;
            defendAction = actions != null ? actions.FindAction("Gameplay/Defend", false) : null;
            if (defendAction == null)
            {
                Debug.LogError("ProtagonistDefense2D requires Gameplay/Defend.", this);
                return;
            }
            defendAction.performed += OnDefendPerformed;
            defendAction.Enable();
        }

        private void OnDestroy()
        {
            if (defendAction != null) defendAction.performed -= OnDefendPerformed;
        }

        private void Update()
        {
            evadeCooldownRemaining = Mathf.Max(0f, evadeCooldownRemaining - Time.deltaTime);
            UpdateGuardVisual();
        }

        private void OnDefendPerformed(InputAction.CallbackContext context)
        {
            if (motor == null || !motor.ReceivesInput || motor.ControlLocked) return;
            if (TryGetComponent(out CombatHealth2D health) && health.IsDead) return;
            pressTime = Time.time;
            if (!IsKael) TryEvade();
        }

        /// <summary>Cero as the companion: a dash-step evade in the given direction (no input read).</summary>
        public bool TryAutomatedEvade(int direction)
        {
            if (IsKael || motor == null || motor.ControlLocked || evadeCooldownRemaining > 0f) return false;
            if (TryGetComponent(out CombatHealth2D health) && health.IsDead) return false;
            TryEvade(direction == 0 ? -motor.FacingDirection : (direction > 0 ? 1 : -1));
            return true;
        }

        private void TryEvade(int forcedDirection = 0)
        {
            if (evadeCooldownRemaining > 0f) return;
            evadeCooldownRemaining = BalanceConfig.CeroEvadeCooldown;
            evadeStart = Time.time;
            preciseRewardedThisEvade = false;
            float input = 0f;
            if (forcedDirection == 0 && motor.GameplayActions != null && motor.ReceivesInput)
            {
                var move = motor.GameplayActions.FindAction("Gameplay/Move", false);
                if (move != null) input = move.ReadValue<Vector2>().x;
            }
            int direction = forcedDirection != 0 ? forcedDirection
                : Mathf.Abs(input) > .3f ? (input > 0f ? 1 : -1) : -motor.FacingDirection; // backstep by default
            motor.ApplyImpulseVelocity(new Vector2(direction * BalanceConfig.CeroEvadeSpeed, motor.IsGrounded ? 3.2f : Mathf.Max(motor.Velocity.y, 1.5f)));
            // No invulnerability grant here: hits during the evade reach ModifyIncomingDamage, which
            // negates them and detects the precise timing.
            StartCoroutine(Afterimage());
            DefenseEvent?.Invoke("evade", transform.position);
        }

        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (context.SourceTeam != CombatTeam2D.Hostile || amount <= 0) return amount;
            if (context.Source is GameplayDirector2D) return amount; // environmental (fall) damage is not defendable
            Vector2 position = transform.position;

            if (IsKael)
            {
                if (!IsGuarding) return amount;
                int side = context.SideRelativeTo(position);
                bool frontal = side == 0 || side == motor.FacingDirection;
                if (!frontal) return amount;
                bool parry = Time.time - pressTime <= BalanceConfig.KaelParryWindow + ParryWindowBonus;
                if (parry)
                {
                    var staggerable = context.Source != null ? context.Source.GetComponentInParent<IStaggerable2D>() : null;
                    staggerable?.Stagger(BalanceConfig.KaelParryStagger + ParryStaggerBonus);
                    // the reward of a parry belongs to the player's timing; the companion's parries give no energy
                    if (motor.ReceivesInput) GameSession.AddEnergyCharge(BalanceConfig.EnergyPerParry, GameSession.KaelId);
                    WorldArt2D.Flash("ring_cyan", position + new Vector2(motor.FacingDirection * .6f, .7f), new Color(.7f, 1f, 1f, 1f), 2.2f, .3f);
                    DefenseEvent?.Invoke("parry", position);
                }
                else
                {
                    if (TryGetComponent(out Rigidbody2D body))
                        body.AddForce(new Vector2(-motor.FacingDirection * 1.2f, .2f), ForceMode2D.Impulse);
                    DefenseEvent?.Invoke("block", position);
                }
                if (TryGetComponent(out CombatHealth2D health)) health.GrantInvulnerability(.2f);
                return 0;
            }

            if (!IsEvading) return amount;
            bool precise = Time.time - evadeStart <= BalanceConfig.CeroPreciseWindow + PreciseWindowBonus;
            if (precise && !preciseRewardedThisEvade && motor.ReceivesInput)   // slow motion and energy: the player's evades only
            {
                preciseRewardedThisEvade = true;
                GameSession.AddEnergyCharge(BalanceConfig.EnergyPerPreciseEvade * PreciseEnergyMultiplier, GameSession.CeroId);
                WorldArt2D.Flash("ring_green", position + Vector2.up * .7f, new Color(.75f, 1f, .8f, 1f), 2.4f, .35f);
                StartCoroutine(SlowMotion());
                DefenseEvent?.Invoke("precise", position);
            }
            return 0;
        }

        private void UpdateGuardVisual()
        {
            if (!IsKael) return;
            bool show = IsGuarding;
            if (show && guardArc == null)
            {
                guardArc = WorldArt2D.CreateSprite("shield_arc", transform, Vector3.zero, 1.9f, new Color(.6f, 1f, 1f, .9f), 25);
                guardArc.name = "Kael - Guard arc (provisional VFX)";
            }
            if (guardArc == null) return;
            guardArc.enabled = show;
            if (!show) return;
            guardArc.transform.localPosition = new Vector3(motor.FacingDirection * .55f, .75f, -.1f);
            var s = guardArc.transform.localScale;
            guardArc.transform.localScale = new Vector3(Mathf.Abs(s.x) * motor.FacingDirection * Mathf.Sign(transform.lossyScale.x), s.y, s.z);
            var c = guardArc.color;
            c.a = .65f + .25f * Mathf.Sin(Time.time * 18f);
            guardArc.color = c;
        }

        private IEnumerator Afterimage()
        {
            if (TryGetComponent(out CutoutRig2D rig) && rig.IsBuilt)
            {
                for (int i = 0; i < 3; i++)
                {
                    rig.SpawnAfterimage(new Color(.45f, 1f, .65f, .45f), .25f);
                    yield return new WaitForSeconds(.05f);
                }
                yield break;
            }
            var source = GetComponentInChildren<SpriteRenderer>();
            if (source == null || source.sprite == null) yield break;
            for (int i = 0; i < 3; i++)
            {
                var ghost = new GameObject("Cero - evade afterimage");
                ghost.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                ghost.transform.localScale = source.transform.lossyScale;
                var renderer = ghost.AddComponent<SpriteRenderer>();
                renderer.sprite = source.sprite;
                renderer.flipX = source.flipX;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder - 1;
                renderer.color = new Color(.45f, 1f, .65f, .5f);
                StartCoroutine(FadeAndDestroy(renderer, .25f));
                yield return new WaitForSeconds(.05f);
            }
        }

        private static IEnumerator FadeAndDestroy(SpriteRenderer renderer, float seconds)
        {
            float t = 0f;
            Color start = renderer.color;
            while (t < seconds && renderer != null)
            {
                t += Time.deltaTime;
                renderer.color = new Color(start.r, start.g, start.b, Mathf.Lerp(start.a, 0f, t / seconds));
                yield return null;
            }
            if (renderer != null) Destroy(renderer.gameObject);
        }

        private static IEnumerator SlowMotion()
        {
            if (Time.timeScale < .99f || InnerAbyss2D.UI.AccessibilitySettings.ReduceFlashes) yield break; // paused / slowed / reduced effects
            Time.timeScale = .35f;
            yield return new WaitForSecondsRealtime(.16f);
            if (Time.timeScale > 0f) Time.timeScale = 1f;
        }
    }
}
