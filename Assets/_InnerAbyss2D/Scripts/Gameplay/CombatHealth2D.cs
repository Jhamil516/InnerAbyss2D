using System;
using System.Collections;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum CombatTeam2D { Protagonists, Hostile }

    [DisallowMultipleComponent]
    public sealed class CombatHealth2D : MonoBehaviour
    {
        [SerializeField] private CombatTeam2D team;
        [SerializeField, Min(1)] private int maximumHealth = 5;
        [SerializeField, Min(0f)] private float invulnerabilitySeconds = .45f;

        private int currentHealth;
        private float invulnerabilityRemaining;
        private SpriteRenderer[] renderers;
        private Coroutine flashRoutine;
        private Color[] colorsBeforeDowned;
        private bool initialized;
        private static readonly Color HitColor = new Color(1f, .35f, .35f, 1f);

        public CombatTeam2D Team => team;
        public int CurrentHealth => currentHealth;
        public int MaximumHealth => maximumHealth;
        public bool IsDead => currentHealth <= 0;
        public bool IsInvulnerable => invulnerabilityRemaining > 0f;
        /// <summary>Extra post-hit invulnerability granted by upgrades.</summary>
        public float InvulnerabilityBonus { get; set; }
        public event Action<CombatHealth2D> HealthChanged;
        public event Action<CombatHealth2D> Died;
        /// <summary>Raised after damage is applied: (receiver, amount, context).</summary>
        public event Action<CombatHealth2D, int, DamageContext2D> Damaged;
        /// <summary>Raised when a hit was fully negated by a modifier (block, parry, evade, ward).</summary>
        public event Action<CombatHealth2D, DamageContext2D> DamageNegated;

        private void Awake()
        {
            EnsureInitialized();
            HealthChanged?.Invoke(this);
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            currentHealth = maximumHealth;
        }

        private void Update()
        {
            if (invulnerabilityRemaining > 0f)
                invulnerabilityRemaining = Mathf.Max(0f, invulnerabilityRemaining - Time.deltaTime);
        }

        /// <summary>Configures a combatant created from code.</summary>
        public void Configure(CombatTeam2D combatTeam, int maximum)
        {
            team = combatTeam;
            SetMaximumHealth(maximum, true);
        }

        /// <summary>Re-collects child renderers (call after building a new visual rig).</summary>
        public void RefreshRenderers()
        {
            EnsureInitialized();
            var all = GetComponentsInChildren<SpriteRenderer>(true);
            var list = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (var r in all) if (r.enabled) list.Add(r);
            renderers = list.ToArray();
            colorsBeforeDowned = null;
            flashOriginal = null;
        }

        /// <summary>Sets the maximum health; optionally refills, otherwise clamps the current value.</summary>
        public void SetMaximumHealth(int maximum, bool refill)
        {
            EnsureInitialized();
            maximumHealth = Mathf.Max(1, maximum);
            if (refill) currentHealth = maximumHealth;
            else if (!IsDead) currentHealth = Mathf.Clamp(currentHealth, 1, maximumHealth);
            HealthChanged?.Invoke(this);
        }

        /// <summary>Heals a living combatant. Returns the amount actually restored.</summary>
        public int Heal(int amount)
        {
            EnsureInitialized();
            if (IsDead || amount <= 0 || currentHealth >= maximumHealth) return 0;
            int before = currentHealth;
            currentHealth = Mathf.Min(maximumHealth, currentHealth + amount);
            HealthChanged?.Invoke(this);
            return currentHealth - before;
        }

        /// <summary>Restores to a given value even if dead (respawn / load). Clears the downed look.</summary>
        public void RestoreTo(int health, float graceSeconds = 1f)
        {
            EnsureInitialized();
            currentHealth = Mathf.Clamp(health, 1, maximumHealth);
            invulnerabilityRemaining = Mathf.Max(invulnerabilityRemaining, graceSeconds);
            SetDowned(false);
            HealthChanged?.Invoke(this);
        }

        public void RestoreFull(float graceSeconds = 1f) => RestoreTo(maximumHealth, graceSeconds);

        /// <summary>Restores a downed combatant with the given health and a short grace period.</summary>
        public void Revive(int health, float graceSeconds = 1f)
        {
            if (!IsDead) return;
            RestoreTo(health, graceSeconds);
        }

        /// <summary>Ends any invulnerability window (scripted scenes that protected a character).</summary>
        public void ClearInvulnerability() => invulnerabilityRemaining = 0f;

        public void GrantInvulnerability(float seconds) =>
            invulnerabilityRemaining = Mathf.Max(invulnerabilityRemaining, seconds);

        private void SetDowned(bool downed)
        {
            if (renderers == null) return;
            if (downed)
            {
                if (colorsBeforeDowned != null) return;
                colorsBeforeDowned = new Color[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    var c = renderers[i].color;
                    colorsBeforeDowned[i] = c;
                    renderers[i].color = new Color(c.r * .42f, c.g * .42f, c.b * .48f, c.a * .85f);
                }
            }
            else if (colorsBeforeDowned != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] != null) renderers[i].color = colorsBeforeDowned[i];
                colorsBeforeDowned = null;
            }
        }

        public bool ApplyDamage(int amount, CombatTeam2D sourceTeam, Vector2 knockback = default) =>
            ApplyDamage(amount, sourceTeam, knockback, null);

        public bool ApplyDamage(int amount, CombatTeam2D sourceTeam, Vector2 knockback, Component source)
        {
            EnsureInitialized();
            if (amount <= 0 || IsDead || sourceTeam == team || invulnerabilityRemaining > 0f)
                return false;

            var context = new DamageContext2D(sourceTeam, knockback, source);
            foreach (var component in GetComponents<MonoBehaviour>())
                if (component is IDamageModifier2D modifier && component.isActiveAndEnabled)
                    amount = modifier.ModifyIncomingDamage(amount, context);
            if (amount <= 0)
            {
                DamageNegated?.Invoke(this, context);
                return false;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invulnerabilityRemaining = invulnerabilitySeconds + InvulnerabilityBonus;
            if (knockback.sqrMagnitude > 0f && TryGetComponent(out Rigidbody2D body))
                body.AddForce(knockback, ForceMode2D.Impulse);
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                RestoreFlashColors();
            }
            flashRoutine = StartCoroutine(Flash());
            HealthChanged?.Invoke(this);
            Damaged?.Invoke(this, amount, context);
            if (IsDead) Died?.Invoke(this);
            return true;
        }

        private Color[] flashOriginal;

        private void RestoreFlashColors()
        {
            if (flashOriginal == null) return;
            for (int i = 0; i < renderers.Length && i < flashOriginal.Length; i++)
                if (renderers[i] != null) renderers[i].color = flashOriginal[i];
            flashOriginal = null;
        }

        private IEnumerator Flash()
        {
            flashOriginal = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                flashOriginal[i] = renderers[i].color;
                renderers[i].color = new Color(HitColor.r, HitColor.g, HitColor.b, flashOriginal[i].a);
            }
            yield return new WaitForSeconds(.09f);
            RestoreFlashColors();
            flashRoutine = null;
            // Protagonists stay visibly downed until revived; hostiles keep their own death handling.
            if (IsDead && team == CombatTeam2D.Protagonists) SetDowned(true);
        }
    }
}
