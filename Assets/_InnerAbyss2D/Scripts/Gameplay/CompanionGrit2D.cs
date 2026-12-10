using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Incapacitation rule (QA 2026-12-09, decided by the user): the companion can only be knocked down to its knees in a
    /// boss fight. Outside a boss fight the companion still takes every blow on its own health, but a blow that would
    /// bring it to 0 leaves it standing with 1 point — so a common encounter never leaves a kneeling body that Tab refuses.
    /// The active protagonist is never affected (its death rule is unchanged), nor is the companion while a boss is engaged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanionGrit2D : MonoBehaviour, IDamageModifier2D
    {
        private CharacterMotor2D motor;
        private CombatHealth2D health;

        /// <summary>Tests: behave as during a boss fight (the companion can be knocked down) without staging one.</summary>
        public static bool TreatAsBossFight { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => TreatAsBossFight = false;

        /// <summary>Diagnostics: blows that would have downed the companion outside a boss fight.</summary>
        public int HeldOn { get; private set; }

        /// <summary>True while the rule applies to this body (it is the companion and no boss fight is on).</summary>
        public bool Applies
        {
            get
            {
                var director = GameplayDirector2D.Instance;
                if (director == null || director.Switcher == null) return false;
                if (motor == null) TryGetComponent(out motor);
                if (motor == null || director.Switcher.ActiveCharacter == motor) return false;
                return director.ActiveBoss == null && !TreatAsBossFight;
            }
        }

        public int ModifyIncomingDamage(int amount, in DamageContext2D context)
        {
            if (amount <= 0 || !Applies) return amount;
            if (health == null && !TryGetComponent(out health)) return amount;
            if (health.Team != CombatTeam2D.Protagonists) return amount;   // the rival of the final duel is not a companion
            if (amount < health.CurrentHealth) return amount;
            HeldOn++;
            return Mathf.Max(0, health.CurrentHealth - 1);
        }
    }
}
