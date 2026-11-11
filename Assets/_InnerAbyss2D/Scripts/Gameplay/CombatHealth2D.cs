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
        private static readonly Color HitColor = new Color(1f, .35f, .35f, 1f);

        public CombatTeam2D Team => team;
        public int CurrentHealth => currentHealth;
        public int MaximumHealth => maximumHealth;
        public bool IsDead => currentHealth <= 0;
        public event Action<CombatHealth2D> HealthChanged;
        public event Action<CombatHealth2D> Died;

        private void Awake()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            currentHealth = maximumHealth;
            HealthChanged?.Invoke(this);
        }

        private void Update()
        {
            if (invulnerabilityRemaining > 0f)
                invulnerabilityRemaining = Mathf.Max(0f, invulnerabilityRemaining - Time.deltaTime);
        }

        /// <summary>Restores a downed combatant with the given health and a short grace period.</summary>
        public void Revive(int health, float graceSeconds = 1f)
        {
            if (!IsDead) return;
            currentHealth = Mathf.Clamp(health, 1, maximumHealth);
            invulnerabilityRemaining = Mathf.Max(invulnerabilityRemaining, graceSeconds);
            SetDowned(false);
            HealthChanged?.Invoke(this);
        }

        private Color[] colorsBeforeDowned;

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

        public bool ApplyDamage(int amount, CombatTeam2D sourceTeam, Vector2 knockback = default)
        {
            if (amount <= 0 || IsDead || sourceTeam == team || invulnerabilityRemaining > 0f)
                return false;

            foreach (var component in GetComponents<MonoBehaviour>())
                if (component is IDamageModifier2D modifier)
                    amount = modifier.ModifyIncomingDamage(amount, sourceTeam);
            if (amount <= 0) return false;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invulnerabilityRemaining = invulnerabilitySeconds;
            if (knockback.sqrMagnitude > 0f && TryGetComponent(out Rigidbody2D body))
                body.AddForce(knockback, ForceMode2D.Impulse);
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
            HealthChanged?.Invoke(this);
            if (IsDead) Died?.Invoke(this);
            return true;
        }

        private IEnumerator Flash()
        {
            var original = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                original[i] = renderers[i].color;
                renderers[i].color = new Color(HitColor.r, HitColor.g, HitColor.b, original[i].a);
            }
            yield return new WaitForSeconds(.09f);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = original[i];
            flashRoutine = null;
            // Protagonists stay visibly downed until revived; hostiles keep their own death handling.
            if (IsDead && team == CombatTeam2D.Protagonists) SetDowned(true);
        }
    }
}
