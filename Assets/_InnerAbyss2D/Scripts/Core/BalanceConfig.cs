namespace InnerAbyss2D.Core
{
    /// <summary>
    /// Central balance values from the master specification (10 nov 2026). All values are
    /// PROPOSED and must be tuned in Play Mode; nothing here is final balance.
    /// </summary>
    public static class BalanceConfig
    {
        public const int StartingMaxHealth = 3;
        public const int StartingMaxEnergy = 3;
        public const int HealthCap = 15;
        public const int EnergyCap = 13;

        /// <summary>Energy gained per landed sword hit, in spheres (3 hits = 1 sphere).</summary>
        public const float EnergyPerHit = 1f / 3f;
        public const float EnergyPerParry = .5f;
        public const float EnergyPerPreciseEvade = .5f;

        public const int PowerEnergyCost = 1;
        /// <summary>Corte purificador de Kael (GDD v4 §10.3: coste orientativo 2). La Infiltración no cuesta energía.</summary>
        public const int PurifyingCutEnergyCost = 2;
        public const int RuptureEnergyCost = 2;               // Ruptura orgánica (Cero, Acto III)
        public const int ContainmentImpactEnergyCost = 2;     // Impacto de contención (Kael, Acto III)
        public const int InfectiousLinkEnergyCost = 1;
        public const float InfectiousLinkHoldSeconds = 1f;

        public const int MemoryCoreFragmentCost = 2;

        // 2026-12-03 rebalance (09_docs/Balance_Act1_Upgrades): 4 / 8, the whole tree costs 72 instead of 36
        public const int UpgradeTierOneCost = 4;
        public const int UpgradeTierTwoCost = 8;

        public const float CompanionRecoverySeconds = 5f;   // minimum time down
        /// <summary>Calm (no engaged boss, no living hostile near) needed before an incapacitated companion rises.</summary>
        public const float CompanionCalmBeforeRising = 3f;
        /// <summary>Health an incapacitated companion rises with (enough to be operative, never a full heal).</summary>
        public const int CompanionRiseHealth = 1;
        public const int FallDamage = 1;

        // Defense (seconds)
        public const float KaelParryWindow = .18f;
        public const float KaelParryStagger = 1.1f;
        public const float CeroEvadeDuration = .32f;
        public const float CeroPreciseWindow = .16f;
        public const float CeroEvadeCooldown = .55f;
        public const float CeroEvadeSpeed = 9f;
    }
}
