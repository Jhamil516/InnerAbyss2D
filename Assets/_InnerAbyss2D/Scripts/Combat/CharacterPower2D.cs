using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor2D), typeof(CharacterIdentity2D))]
    public sealed class CharacterPower2D : MonoBehaviour, IDamageModifier2D
    {
        [SerializeField] private InputActionAsset gameplayActions;
        [SerializeField] private CharacterMotor2D motor;
        [SerializeField] private CharacterIdentity2D identity;
        [SerializeField] private Sprite ceroPulseSprite;
        [SerializeField] private Sprite kaelWardSprite;
        [SerializeField, Min(.1f)] private float cooldown = 4f;
        [SerializeField, Min(.1f)] private float wardDuration = 1.35f;
        [SerializeField, Min(.1f)] private float pulseRadius = 2.65f;
        [SerializeField, Min(1)] private int pulseDamage = 2;
        [SerializeField] private LayerMask hostileLayers = ~0;

        private InputAction abilityAction;
        private float cooldownRemaining;
        private float wardRemaining;
        private KaelWardVfx2D wardEffect;

        public float CooldownNormalized => cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f;
        public bool IsWardActive => wardRemaining > 0f;
        /// <summary>The barrier's look while it lasts (null when the ward is off). Tests read it.</summary>
        public KaelWardVfx2D WardEffect => wardEffect;
        public string AbilityName => PowerIds.DisplayName(PowerId);
        public string PowerId => identity != null && identity.Id == CharacterId.Kael ? PowerIds.KaelBarrier : PowerIds.CeroPulse;
        public float CooldownRemaining => cooldownRemaining;

        // Upgrade modifiers (Mutagen tree), applied by GameplayDirector2D.
        public int PulseDamageBonus { get; set; }
        public float PulseRadiusMultiplier { get; set; } = 1f;
        public float WardDurationBonus { get; set; }

        /// <summary>Raised when Q is pressed but the power cannot fire (reason text for the HUD).</summary>
        public event System.Action<string> ActivationRejected;
        public event System.Action Activated;
        /// <summary>
        /// Feedback moments of the powers (sound, effects), with the world point they happen at: "pulse", "ward.on",
        /// "ward.off", "purify", "rupture.charge", "rupture", "impact.fall", "impact". Gameplay never depends on it.
        /// </summary>
        public event System.Action<string, Vector2> PowerEvent;
        private string Owner => identity != null && identity.Id == CharacterId.Kael ? GameSession.KaelId : GameSession.CeroId;

        public Color AbilityColor => identity != null && identity.Id == CharacterId.Kael ? new Color(1f, .48f, .58f) : new Color(.35f, 1f, .72f);

        private void Awake()
        {
            if (motor == null) motor = GetComponent<CharacterMotor2D>();
            if (identity == null) identity = GetComponent<CharacterIdentity2D>();
        }

        private void OnEnable()
        {
            if (gameplayActions == null) return;
            abilityAction = gameplayActions.FindAction("Gameplay/Ability", false);
            if (abilityAction == null)
            {
                Debug.LogError("CharacterPower2D requires Gameplay/Ability in InnerAbyss2D.inputactions.", this);
                return;
            }
            abilityAction.performed += OnAbilityPerformed;
            abilityAction.Enable();
        }

        private void OnDisable()
        {
            if (abilityAction != null) abilityAction.performed -= OnAbilityPerformed;
            wardRemaining = 0f;
            if (wardEffect != null) Destroy(wardEffect.gameObject);
        }

        private void Update()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            bool wardWasOn = wardRemaining > 0f;
            wardRemaining = Mathf.Max(0f, wardRemaining - Time.deltaTime);
            if (wardWasOn && wardRemaining <= 0f) PowerEvent?.Invoke("ward.off", (Vector2)transform.position + Vector2.up * .65f);
            if (wardRemaining <= 0f && wardEffect != null)
            {
                Destroy(wardEffect.gameObject);
                wardEffect = null;
            }
        }

        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (context.SourceTeam == CombatTeam2D.Hostile && IsWardActive) return 0;
            return amount;
        }

        private void OnAbilityPerformed(InputAction.CallbackContext context)
        {
            TryActivate();
        }

        /// <summary>Fires the equipped power if it is the implemented one, unlocked, ready and affordable.</summary>
        public bool TryActivate()
        {
            if (motor == null || !motor.ReceivesInput || motor.ControlLocked || identity == null) return false;
            if (TryGetComponent(out PowerLoadout2D loadout) && loadout.SelectedPowerId != PowerId)
            {
                string selected = loadout.SelectedPowerId;
                bool awake = !GameSession.HasSession || GameSession.IsPowerUnlocked(selected);
                if (selected == PowerIds.KaelPurifyingCut && identity.Id == CharacterId.Kael && awake) return TryPurifyingCut();
                if (selected == PowerIds.CeroRupture && identity.Id == CharacterId.Cero && awake) return TryOrganicRupture();
                if (selected == PowerIds.KaelContainmentImpact && identity.Id == CharacterId.Kael && awake) return TryContainmentImpact();
                if (selected == PowerIds.CeroInfiltration && identity.Id == CharacterId.Cero && awake)
                {
                    ActivationRejected?.Invoke("La Infiltración actúa sola: acércate a un velo infectado marcado.");
                    return false;
                }
                ActivationRejected?.Invoke($"{PowerIds.DisplayName(selected)} aún no ha despertado.");
                return false;
            }
            if (GameSession.HasSession && !GameSession.IsPowerUnlocked(PowerId))
            {
                ActivationRejected?.Invoke($"{AbilityName} aún no ha despertado.");
                return false;
            }
            if (cooldownRemaining > 0f) return false;
            if (GameSession.HasSession && !GameSession.TrySpendEnergy(BalanceConfig.PowerEnergyCost, Owner))
            {
                ActivationRejected?.Invoke("Energía insuficiente.");
                return false;
            }
            cooldownRemaining = cooldown;
            Activated?.Invoke();
            if (identity.Id == CharacterId.Cero) TriggerPulse();
            else TriggerWard();
            return true;
        }

        /// <summary>
        /// Corte purificador (Kael, Acto II): a controlled cyan slash in front that cleans infected crusts
        /// (gates of kind «cyst») and hurts the enemies it crosses. Costs 2 shared energy; shares the
        /// power cooldown. It does not break every wall nor every creature: only what it reaches in front.
        /// </summary>
        public bool TryPurifyingCut()
        {
            if (cooldownRemaining > 0f) return false;
            if (GameSession.HasSession && !GameSession.TrySpendEnergy(BalanceConfig.PurifyingCutEnergyCost, Owner))
            {
                ActivationRejected?.Invoke("Energía insuficiente para el Corte purificador.");
                return false;
            }
            cooldownRemaining = cooldown;
            int facing = motor.FacingDirection == 0 ? 1 : motor.FacingDirection;
            Vector2 origin = (Vector2)transform.position + new Vector2(facing * 1.1f, .9f);
            if (TryGetComponent(out CutoutAnimator2D anim)) anim.Play("attack_fwd", .04f);
            PowerEvent?.Invoke("purify", origin);
            WorldArt2D.Flash("shield_arc", origin, new Color(.55f, 1f, 1f, 1f), 2.8f, .32f);
            WorldArt2D.Flash("ring_cyan", origin, new Color(.75f, 1f, 1f, .9f), 2.2f, .28f);
            foreach (var gate in FindObjectsByType<AbilityGate2D>())
                gate.TryPurify(origin, 2.6f);
            SporeMotherBoss2D.Purify(origin, 2.6f);   // open nodules of the Madre de las Esporas, toxic clouds
            DiseasedRoot2D.PurifyAll(origin, 2.6f);   // Raíces Enfermas wither for good
            foreach (var hit in Physics2D.OverlapBoxAll(origin, new Vector2(2.6f, 2.0f), 0f, hostileLayers))
            {
                var health = hit != null ? hit.GetComponentInParent<CombatHealth2D>() : null;
                if (health == null || health.Team != CombatTeam2D.Hostile || health.IsDead) continue;
                health.ApplyDamage(2, CombatTeam2D.Protagonists, new Vector2(facing * 2.6f, .6f), this);
            }
            return true;
        }

        // ------------------------------------------------------------------ Acto III
        public const float RuptureCharge = .38f, RuptureRadius = 2.7f;
        public const float ImpactRadius = 2.5f;
        /// <summary>True while a Ruptura is charging or a Containment Impact is falling (tests, HUD).</summary>
        public bool IsCasting { get; private set; }

        /// <summary>
        /// Ruptura orgánica (Cero, Acto III · C16): a short charge (green veins gather in the body) and a burst
        /// around him that breaks fragile tissue (gates of kind «fragile»), hurts and throws back the creatures it
        /// reaches, and leaves a small green mark on the tissue: it opens the way, and it damages. Costs 2 energy.
        /// </summary>
        public bool TryOrganicRupture()
        {
            if (cooldownRemaining > 0f || IsCasting) return false;
            if (GameSession.HasSession && !GameSession.TrySpendEnergy(BalanceConfig.RuptureEnergyCost, Owner))
            {
                ActivationRejected?.Invoke("Energía insuficiente para la Ruptura orgánica.");
                return false;
            }
            cooldownRemaining = cooldown;
            Activated?.Invoke();
            StartCoroutine(RuptureRoutine());
            return true;
        }

        private System.Collections.IEnumerator RuptureRoutine()
        {
            IsCasting = true;
            TryGetComponent(out CutoutAnimator2D anim);
            if (anim != null) anim.Play("rupture_charge", .06f);   // hunched, hands gathered at the chest
            PowerEvent?.Invoke("rupture.charge", (Vector2)transform.position + Vector2.up * .9f);
            var charge = WorldArt2D.CreateSprite("glow_soft", transform, new Vector3(0f, .9f, 0f), .6f, new Color(.55f, 1f, .45f, .9f), 30);
            float t = 0f;
            while (t < RuptureCharge)
            {
                t += Time.deltaTime;
                float u = t / RuptureCharge;
                charge.transform.localScale = Vector3.one * (.4f + 2.2f * u) / Mathf.Max(.01f, charge.sprite.bounds.size.y);
                charge.color = new Color(.55f, 1f, .45f, .5f + .45f * u);
                yield return null;
            }
            Destroy(charge.gameObject);
            if (anim != null) anim.Play("rupture_burst", .03f);    // the body opens: arms flung wide
            Vector2 origin = (Vector2)transform.position + Vector2.up * .8f;
            PowerEvent?.Invoke("rupture", origin);
            WorldArt2D.Flash("ring_green", origin, new Color(.6f, 1f, .5f, 1f), RuptureRadius * 2.2f, .42f);
            WorldArt2D.Flash("glow_soft", origin, new Color(.75f, 1f, .55f, .9f), RuptureRadius * 1.6f, .3f);
            BossCamera2D.Shake(.18f, .25f);
            foreach (var gate in FindObjectsByType<AbilityGate2D>()) gate.TryRupture(origin, RuptureRadius);
            foreach (var hit in Physics2D.OverlapCircleAll(origin, RuptureRadius, hostileLayers))
            {
                var health = hit != null ? hit.GetComponentInParent<CombatHealth2D>() : null;
                if (health == null || health.Team != CombatTeam2D.Hostile || health.IsDead) continue;
                Vector2 push = ((Vector2)health.transform.position - origin).normalized * 4f + Vector2.up * 1.6f;
                health.ApplyDamage(3, CombatTeam2D.Protagonists, push, this);
            }
            // the mark it leaves: a small green stain on the tissue under Cero (it opened the way, and it hurt it)
            var floor = Physics2D.Raycast((Vector2)transform.position + Vector2.up * .3f, Vector2.down, 2f, 1 << LevelGeometry2D.GroundLayer);
            if (floor.collider != null)
            {
                var stain = WorldArt2D.CreateSprite("glow_soft", null, Vector3.zero, .55f, new Color(.62f, .95f, .38f, .75f), -4);
                stain.transform.position = new Vector3(floor.point.x, floor.point.y + .04f, 0f);
                stain.transform.localScale = new Vector3(stain.transform.localScale.x * 3.2f, stain.transform.localScale.y * .5f, 1f);
                stain.name = "Rupture mark";
            }
            IsCasting = false;
        }

        /// <summary>
        /// Impacto de contención (Kael, Acto III · C17): from the air Kael dives straight down; on the ground he
        /// strikes it. The cyan shock pushes creatures away (and hurts them), breaks fracturable floors (gates of
        /// kind «fracture») and wakes containment anchors (kind «anchor») without harming healthy tissue. Costs 2 energy.
        /// </summary>
        public bool TryContainmentImpact()
        {
            if (cooldownRemaining > 0f || IsCasting) return false;
            if (GameSession.HasSession && !GameSession.TrySpendEnergy(BalanceConfig.ContainmentImpactEnergyCost, Owner))
            {
                ActivationRejected?.Invoke("Energía insuficiente para el Impacto de contención.");
                return false;
            }
            cooldownRemaining = cooldown;
            Activated?.Invoke();
            StartCoroutine(ImpactRoutine());
            return true;
        }

        private System.Collections.IEnumerator ImpactRoutine()
        {
            IsCasting = true;
            if (TryGetComponent(out CutoutAnimator2D anim)) anim.Play("attack_down", .04f);
            PowerEvent?.Invoke("impact.fall", transform.position);
            float fall = 0f;
            while (!motor.IsGrounded && fall < 1.4f)
            {
                fall += Time.deltaTime;
                motor.ApplyImpulseVelocity(new Vector2(0f, -17f));
                yield return null;
            }
            Vector2 origin = (Vector2)transform.position + Vector2.up * .2f;
            PowerEvent?.Invoke("impact", origin);
            WorldArt2D.Flash("ring_cyan", origin + Vector2.up * .3f, new Color(.55f, 1f, 1f, 1f), ImpactRadius * 2.2f, .38f);
            WorldArt2D.Flash("shield_arc", origin + Vector2.up * .5f, new Color(.7f, 1f, 1f, .9f), ImpactRadius * 1.4f, .3f);
            BossCamera2D.Shake(.25f, .28f);
            foreach (var gate in FindObjectsByType<AbilityGate2D>()) gate.TryImpact(origin, ImpactRadius);
            foreach (var hit in Physics2D.OverlapCircleAll(origin + Vector2.up * .6f, ImpactRadius, hostileLayers))
            {
                var health = hit != null ? hit.GetComponentInParent<CombatHealth2D>() : null;
                if (health == null || health.Team != CombatTeam2D.Hostile || health.IsDead) continue;
                float side = Mathf.Sign(health.transform.position.x - origin.x);
                health.ApplyDamage(2, CombatTeam2D.Protagonists, new Vector2(side * 6.5f, 3f), this);
                if (health.TryGetComponent(out IStaggerable2D stagger)) stagger.Stagger(.8f);
            }
            IsCasting = false;
        }

        private void TriggerPulse()
        {
            float radius = pulseRadius * Mathf.Max(.1f, PulseRadiusMultiplier);
            PowerEvent?.Invoke("pulse", transform.position);
            PlayEffect(ceroPulseSprite, new Color(.7f, 1f, .75f), Vector2.one * radius * 2f, .42f, transform.position, false);
            var hits = Physics2D.OverlapCircleAll(transform.position, radius, hostileLayers);
            foreach (var hit in hits)
            {
                if (hit == null) continue;
                var health = hit.GetComponentInParent<CombatHealth2D>();
                if (health == null || health.Team != CombatTeam2D.Hostile) continue;
                Vector2 push = ((Vector2)health.transform.position - (Vector2)transform.position).normalized * 2.8f + Vector2.up * .5f;
                health.ApplyDamage(pulseDamage + PulseDamageBonus, CombatTeam2D.Protagonists, push, this);
            }
        }

        private void TriggerWard()
        {
            float duration = wardDuration + WardDurationBonus;
            wardRemaining = duration;
            PowerEvent?.Invoke("ward.on", (Vector2)transform.position + Vector2.up * .65f);
            var effectObject = new GameObject("Kael - Protective Ward VFX");
            effectObject.transform.SetParent(transform, false);
            effectObject.transform.localPosition = new Vector3(0f, .65f, .15f);
            wardEffect = effectObject.AddComponent<KaelWardVfx2D>();   // the cyan bubble for the whole duration
            wardEffect.Play(kaelWardSprite, duration);
        }

        private void PlayEffect(Sprite sprite, Color tint, Vector2 size, float duration, Vector3 position, bool attached)
        {
            if (sprite == null) return;
            var effectObject = new GameObject("Cero - Mutagenic Pulse VFX");
            effectObject.transform.position = position + new Vector3(0f, .55f, .1f);
            var effect = effectObject.AddComponent<PowerVfx2D>();
            effect.Play(sprite, tint, size, duration, attached);
        }

        private void OnDrawGizmosSelected()
        {
            if (identity == null || identity.Id != CharacterId.Cero) return;
            Gizmos.color = new Color(.3f, 1f, .6f, .25f);
            Gizmos.DrawWireSphere(transform.position, pulseRadius);
        }
    }
}
