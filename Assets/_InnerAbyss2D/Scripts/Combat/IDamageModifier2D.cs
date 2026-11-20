using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Who caused a hit and from where. Source may be null (hazards).</summary>
    public readonly struct DamageContext2D
    {
        public readonly CombatTeam2D SourceTeam;
        public readonly Vector2 Knockback;
        public readonly Component Source;

        public DamageContext2D(CombatTeam2D sourceTeam, Vector2 knockback, Component source)
        {
            SourceTeam = sourceTeam;
            Knockback = knockback;
            Source = source;
        }

        /// <summary>Horizontal side (-1/1) the hit came from relative to the receiver, 0 if unknown.</summary>
        public int SideRelativeTo(Vector2 receiver)
        {
            if (Source != null)
            {
                float dx = Source.transform.position.x - receiver.x;
                if (Mathf.Abs(dx) > .01f) return dx > 0f ? 1 : -1;
            }
            if (Mathf.Abs(Knockback.x) > .01f) return Knockback.x > 0f ? -1 : 1;
            return 0;
        }
    }

    /// <summary>Allows a character skill to reduce or cancel incoming damage.</summary>
    public interface IDamageModifier2D
    {
        int ModifyIncomingDamage(int amount, in DamageContext2D context);
    }

    /// <summary>Enemies that can be interrupted by a parry or heavy impact.</summary>
    public interface IStaggerable2D
    {
        void Stagger(float seconds);
    }
}
