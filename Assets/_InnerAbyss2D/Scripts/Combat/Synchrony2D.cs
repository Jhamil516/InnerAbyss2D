using System;
using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>A double mechanism that only answers to Cero and Kael acting together (Sincronía).</summary>
    public interface ISyncTarget2D
    {
        /// <summary>True when this target reacted to a synchrony released at <paramref name="origin"/>.</summary>
        bool TrySynchronize(Vector2 origin);
    }

    /// <summary>
    /// Sincronía (F, GDD §10.4): a joint action of both protagonists. It needs both close together
    /// and free (no cinematic, dialogue or incapacitated companion), has a short preparation where both
    /// turn to each other and gather energy, then releases a shared wave that opens nearby double
    /// mechanisms (<see cref="ISyncTarget2D"/>) and, in a fight, damages and staggers the enemies
    /// around them. A visible recharge keeps it from being a universal button. It awakens once the
    /// pair has cooperated for the first time (act1.coop.first_steps) and persists in the save.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Synchrony2D : MonoBehaviour
    {
        public const string UnlockFlag = "synchrony.unlocked";
        public const string AwakensAfterFlag = "act1.coop.first_steps";
        public const float Range = 3.2f;
        public const float Cooldown = 14f;
        public const float Preparation = .45f;
        public const float WaveRadius = 3.4f;
        public const int WaveDamage = 3;
        public const int BossWaveDamage = 2;

        private const string LockReason = "synchrony";
        private GameplayDirector2D director;
        private InputAction action;
        private float cooldownRemaining;

        public static Synchrony2D Instance { get; private set; }
        public bool IsUnlocked => GameSession.HasFlag(UnlockFlag);
        public bool IsPerforming { get; private set; }
        public float CooldownNormalized => Mathf.Clamp01(cooldownRemaining / Cooldown);
        /// <summary>Both protagonists are close enough to synchronize right now.</summary>
        public bool PartnersInRange => PartnersClose(out _, out _);

        /// <summary>Reason text when F cannot be used (shown by the HUD).</summary>
        public event Action<string> Rejected;
        public event Action Performed;

        public static Synchrony2D Install(GameplayDirector2D owner, InputActionAsset actions)
        {
            var sync = UnityObjectExtensions2D.GetOrAdd<Synchrony2D>(owner.gameObject);
            sync.director = owner;
            if (actions != null && sync.action == null)
            {
                sync.action = actions.FindAction("Gameplay/Synchrony", false);
                if (sync.action != null)
                {
                    sync.action.performed += sync.OnPerformed;
                    sync.action.Enable();
                }
                else Debug.LogWarning("[Synchrony2D] Gameplay/Synchrony is missing from the input actions.");
            }
            return sync;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (action != null) action.performed -= OnPerformed;
            if (director != null) director.Unlock(LockReason);
        }

        private void Update()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            if (!IsUnlocked && GameSession.HasSession && GameSession.HasFlag(AwakensAfterFlag))
            {
                GameSession.SetFlag(UnlockFlag);
                director?.ShowMessage("Sincronía despertada: junto a tu compañero, pulsa F (LB en el mando) para actuar a la vez.", 5f);
            }
        }

        private void OnPerformed(InputAction.CallbackContext context) => TryPerform();

        /// <summary>Starts the synchrony if every condition holds (also used by tests).</summary>
        public bool TryPerform()
        {
            if (director == null || IsPerforming || !IsUnlocked) return false;
            if (director.CompanionAbsent) return false;   // Acto IV: the Synchrony exists only before the decision D2
            var active = director.Active;
            var partner = director.Companion;
            if (active == null || partner == null || director.IsLocked || active.ControlLocked) return false;
            var partnerHealth = director.HealthOf(partner);
            if (partnerHealth != null && partnerHealth.IsDead)
            {
                Rejected?.Invoke($"{NameOf(partner)} necesita recuperarse antes de sincronizar.");
                return false;
            }
            if (!PartnersClose(out _, out _))
            {
                Rejected?.Invoke($"Acércate a {NameOf(partner)} para sincronizaros (F / LB).");
                return false;
            }
            if (cooldownRemaining > 0f)
            {
                Rejected?.Invoke("La Sincronía aún se está recuperando.");
                return false;
            }
            StartCoroutine(Perform(active, partner));
            return true;
        }

        /// <summary>Tests only: ends the recharge immediately.</summary>
        public void ResetCooldown() => cooldownRemaining = 0f;

        private bool PartnersClose(out CharacterMotor2D active, out CharacterMotor2D partner)
        {
            active = director != null ? director.Active : null;
            partner = director != null ? director.Companion : null;
            if (active == null || partner == null) return false;
            Vector2 d = partner.transform.position - active.transform.position;
            return d.magnitude <= Range && Mathf.Abs(d.y) <= 1.6f;
        }

        private string NameOf(CharacterMotor2D motor) => motor == director.Kael ? "Kael" : "Cero";

        private IEnumerator Perform(CharacterMotor2D active, CharacterMotor2D partner)
        {
            IsPerforming = true;
            cooldownRemaining = Cooldown;
            director.Lock(LockReason);
            // the companion AI pauses for the joint pose and resumes only if it was running before
            bool followerWasEnabled = partner.TryGetComponent(out CompanionFollower2D follower) && follower.enabled;
            if (follower != null) follower.enabled = false;
            partner.SetAutomatedInput(0f, false);

            // preparation: both turn to each other, reach out and gather their energies
            Vector2 a = active.transform.position, b = partner.transform.position;
            if (Mathf.Abs(b.x - a.x) > .2f)
            {
                active.FaceDirection(b.x > a.x ? 1 : -1);
                partner.FaceDirection(a.x > b.x ? 1 : -1);
            }
            foreach (var motor in new[] { active, partner })
                if (motor.TryGetComponent(out CutoutAnimator2D anim)) anim.Play("synchrony", .06f);
            var cero = director.Cero; var kael = director.Kael;
            if (cero != null) WorldArt2D.Flash("ring_green", cero.transform.position + Vector3.up * .8f, new Color(.55f, 1f, .7f, .9f), 1.6f, Preparation);
            if (kael != null) WorldArt2D.Flash("ring_cyan", kael.transform.position + Vector3.up * .8f, new Color(1f, .55f, .62f, .9f), 1.6f, Preparation);
            yield return new WaitForSeconds(Preparation);

            // release: a single shared wave between them
            Vector2 center = ((Vector2)active.transform.position + (Vector2)partner.transform.position) * .5f + Vector2.up * .6f;
            WorldArt2D.Flash("ring_cyan", center, new Color(.75f, 1f, 1f, 1f), WaveRadius * 2f, .5f);
            WorldArt2D.Flash("ring_green", center, new Color(1f, .8f, .85f, .8f), WaveRadius * 1.3f, .35f);
            Sfx2D.PlayAt("synchrony", center);
            Fx2D.Play("fx_wave", center, WaveRadius * 2f, new Color(.45f, 1f, 1f, .9f), speed: 1.2f, order: 61);
            Fx2D.Play("fx_ringspark", center + Vector2.down * .5f, WaveRadius * 1.6f, new Color(.55f, 1f, .5f, .85f), speed: 1.4f, order: 61);
            Release(center);
            Performed?.Invoke();
            if (!GameSession.HasFlag("synchrony.first_use")) GameSession.SetFlag("synchrony.first_use");

            yield return new WaitForSeconds(.35f);
            if (follower != null && followerWasEnabled) follower.enabled = true;
            director.Unlock(LockReason);
            IsPerforming = false;
        }

        private void Release(Vector2 center)
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>())
                if (behaviour is ISyncTarget2D target && behaviour.isActiveAndEnabled
                    && Vector2.Distance(behaviour.transform.position, center) <= WaveRadius + 1.5f)
                    target.TrySynchronize(center);

            foreach (var hit in Physics2D.OverlapCircleAll(center, WaveRadius))
            {
                var health = hit != null ? hit.GetComponentInParent<CombatHealth2D>() : null;
                if (health == null || health.Team != CombatTeam2D.Hostile || health.IsDead) continue;
                bool boss = health.GetComponent<BossEncounter2D>() != null;
                Vector2 push = ((Vector2)health.transform.position - center).normalized * 3f + Vector2.up * .8f;
                // the boss feels it but is never stunned by it: the fight is not won by one button
                health.ApplyDamage(boss ? BossWaveDamage : WaveDamage, CombatTeam2D.Protagonists, push, this);
                if (!boss && health.TryGetComponent(out IStaggerable2D stagger)) stagger.Stagger(.9f);
            }
        }
    }
}
