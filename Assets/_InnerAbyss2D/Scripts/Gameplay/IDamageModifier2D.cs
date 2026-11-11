namespace InnerAbyss2D.Gameplay
{
    /// <summary>Allows a character skill to reduce or cancel incoming damage.</summary>
    public interface IDamageModifier2D
    {
        int ModifyIncomingDamage(int amount, CombatTeam2D sourceTeam);
    }
}
