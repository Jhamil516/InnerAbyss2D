using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// What a blow sounds and looks like on its victim, at the moment it connects and at the point of contact
    /// (enemies and bosses). Regular enemies: the tell of an attack (organic creak, blade, the hum of a flyer), the
    /// hit (flesh or armour), a blow stopped by a shield, the defeat. Bosses keep their own voice (BossAudio2D cues):
    /// here they only get the contact sparks of each hit. Death debris and tell tints stay where they were
    /// (WaveEnemy2D, the boss scripts).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyFeedback2D : MonoBehaviour
    {
        private CombatHealth2D health;
        private WaveEnemy2D enemy;
        private Collider2D body;
        private bool boss;

        public static void Attach(GameObject target, bool isBoss)
        {
            if (target == null) return;
            var f = target.GetComponent<EnemyFeedback2D>() ?? target.AddComponent<EnemyFeedback2D>();
            f.boss = isBoss;
        }

        private void Awake()
        {
            health = GetComponent<CombatHealth2D>();
            enemy = GetComponent<WaveEnemy2D>();
            body = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            if (health != null) { health.Damaged += OnDamaged; health.DamageNegated += OnNegated; health.Died += OnDied; }
            if (enemy != null) enemy.TelegraphChanged += OnTelegraph;
        }

        private void OnDisable()
        {
            if (health != null) { health.Damaged -= OnDamaged; health.DamageNegated -= OnNegated; health.Died -= OnDied; }
            if (enemy != null) enemy.TelegraphChanged -= OnTelegraph;
        }

        private Color Tint => enemy != null && enemy.Kind == WaveEnemyKind2D.SporeWisp ? new Color(.8f, 1f, .55f, 1f) : new Color(1f, .5f, .58f, 1f);
        private bool Armoured => enemy != null && (enemy.Kind == WaveEnemyKind2D.ImmuneSentinel || enemy.IsWarden);

        /// <summary>The point where the blow met the body: the body's edge facing whoever struck.</summary>
        private Vector2 Contact(DamageContext2D context)
        {
            Vector2 centre = body != null ? (Vector2)body.bounds.center : (Vector2)transform.position + Vector2.up * .8f;
            if (context.Source == null || body == null) return centre;
            Vector2 from = (Vector2)context.Source.transform.position + Vector2.up * .9f;
            Vector2 p = body.ClosestPoint(from);
            return (p - from).sqrMagnitude < .0001f ? centre : p;
        }

        private void OnDamaged(CombatHealth2D h, int amount, DamageContext2D context)
        {
            if (context.SourceTeam != CombatTeam2D.Protagonists) return;
            Vector2 at = Contact(context);
            if (!boss) Sfx2D.PlayAt(Armoured ? "hit.armor" : "hit.flesh", at);
            else Sfx2D.PlayAt("hit.flesh", at, .45f, .85f);
            Fx2D.Play("fx_sparks", at, boss ? 1.3f : .95f, Tint, order: 62);
            Fx2D.Play("fx_flash", at, boss ? .9f : .65f, new Color(1f, .92f, .9f, .75f), life: .14f, grow: 1.3f, order: 62, flash: true);
        }

        private void OnNegated(CombatHealth2D h, DamageContext2D context)
        {
            if (context.SourceTeam != CombatTeam2D.Protagonists) return;
            Vector2 at = Contact(context);
            Sfx2D.PlayAt("hit.armor", at, 1f, .9f);
            Fx2D.Play("fx_glow", at, .9f, new Color(1f, .85f, .7f, 1f), order: 62, flash: true);
        }

        private void OnDied(CombatHealth2D h)
        {
            if (boss) return;   // the bosses have their own defeat
            Sfx2D.PlayAt("enemy.death", (Vector2)transform.position + Vector2.up * .6f);
        }

        private void OnTelegraph(bool on)
        {
            if (!on || enemy == null || boss) return;
            Vector2 at = (Vector2)transform.position + Vector2.up * .8f;
            switch (enemy.Kind)
            {
                case WaveEnemyKind2D.FloatingParasite: Sfx2D.PlayAt("enemy.flyer", at); break;
                case WaveEnemyKind2D.CorruptedFragment: Sfx2D.PlayAt("enemy.windup.blade", at, .9f, 1.15f); break;
                case WaveEnemyKind2D.SporeWisp: Sfx2D.PlayAt("boss.spores", at, .55f, 1.3f); break;
                default: Sfx2D.PlayAt("enemy.windup", at, 1f, enemy.Kind == WaveEnemyKind2D.ImmuneSentinel ? .85f : 1f); break;
            }
        }
    }
}
