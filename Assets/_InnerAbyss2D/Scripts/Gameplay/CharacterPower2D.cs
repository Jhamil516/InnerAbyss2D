using InnerAbyss2D.Characters;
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
        private PowerVfx2D wardEffect;

        public float CooldownNormalized => cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f;
        public bool IsWardActive => wardRemaining > 0f;
        public string AbilityName => identity != null && identity.Id == CharacterId.Kael ? "Velo de contención" : "Pulso mutagénico";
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
            wardRemaining = Mathf.Max(0f, wardRemaining - Time.deltaTime);
            if (wardRemaining <= 0f && wardEffect != null)
            {
                Destroy(wardEffect.gameObject);
                wardEffect = null;
            }
        }

        public int ModifyIncomingDamage(int amount, CombatTeam2D sourceTeam)
        {
            if (sourceTeam == CombatTeam2D.Hostile && IsWardActive) return 0;
            return amount;
        }

        private void OnAbilityPerformed(InputAction.CallbackContext context)
        {
            if (motor == null || !motor.ReceivesInput || cooldownRemaining > 0f || identity == null) return;
            cooldownRemaining = cooldown;
            if (identity.Id == CharacterId.Cero) TriggerPulse();
            else TriggerWard();
        }

        private void TriggerPulse()
        {
            PlayEffect(ceroPulseSprite, new Color(.7f, 1f, .75f), Vector2.one * pulseRadius * 2f, .42f, transform.position, false);
            var hits = Physics2D.OverlapCircleAll(transform.position, pulseRadius, hostileLayers);
            foreach (var hit in hits)
            {
                if (hit == null) continue;
                var health = hit.GetComponentInParent<CombatHealth2D>();
                if (health == null || health.Team != CombatTeam2D.Hostile) continue;
                Vector2 push = ((Vector2)health.transform.position - (Vector2)transform.position).normalized * 2.8f + Vector2.up * .5f;
                health.ApplyDamage(pulseDamage, CombatTeam2D.Protagonists, push);
            }
        }

        private void TriggerWard()
        {
            wardRemaining = wardDuration;
            var effectObject = new GameObject("Kael - Protective Ward VFX");
            effectObject.transform.SetParent(transform, false);
            effectObject.transform.localPosition = new Vector3(0f, .65f, .15f);
            wardEffect = effectObject.AddComponent<PowerVfx2D>();
            wardEffect.Play(kaelWardSprite, new Color(1f, .68f, .76f, .8f), new Vector2(2.4f, 2.4f), wardDuration, true);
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
