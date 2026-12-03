using System.Collections.Generic;

namespace InnerAbyss2D.Core
{
    public sealed class UpgradeDefinition
    {
        public string Id;
        public string Owner;      // "Cero" | "Kael"
        public string Branch;     // display name of the branch
        public int Tier;          // 1 or 2
        public int Cost;
        public string Name;
        public string Description;
        /// <summary>The story act from which it can be bought (1–4).</summary>
        public int MinAct = 1;
        /// <summary>A power it improves: closed until that power was earned (empty = none).</summary>
        public string RequiresPower;
    }

    public enum UpgradePurchaseResult { Ok, Unknown, AlreadyOwned, RequiresPreviousTier, NotEnoughMutagen, RequiresLaterAct, RequiresPower }

    /// <summary>
    /// Small Mutagen trees: two protagonists × three branches × two passive upgrades (12 total).
    /// Rebalanced 2026-12-03 (09_docs/Balance_Act1_Upgrades): costs 4 / 8 and a minimum story act per upgrade, so Act I
    /// opens four tier-1 upgrades, Act II four more and Act III the last four. Effects are small and optional.
    /// </summary>
    public static class UpgradeCatalog
    {
        private static readonly List<UpgradeDefinition> all = new List<UpgradeDefinition>
        {
            Def("cero.evolucion.1", "Cero", "Evolución", 1, "Pulso fértil", "El Pulso infeccioso inflige +1 de daño.", 1, PowerIds.CeroPulse),
            Def("cero.evolucion.2", "Cero", "Evolución", 2, "Onda expansiva", "El radio del Pulso infeccioso crece un 25 %.", 3, PowerIds.CeroPulse),
            Def("cero.movilidad.1", "Cero", "Movilidad", 1, "Membrana ligera", "La recarga del dash se reduce un 20 %.", 1),
            Def("cero.movilidad.2", "Cero", "Movilidad", 2, "Impulso celular", "El dash es un 15 % más rápido.", 2),
            Def("cero.supervivencia.1", "Cero", "Supervivencia", 1, "Instinto", "La ventana de evasión precisa dura 0,06 s más.", 2),
            Def("cero.supervivencia.2", "Cero", "Supervivencia", 2, "Reflejo vírico", "Cada evasión precisa otorga el doble de energía.", 3),
            Def("kael.defensa.1", "Kael", "Defensa", 1, "Guardia firme", "La ventana de parry dura 0,06 s más.", 1),
            Def("kael.defensa.2", "Kael", "Defensa", 2, "Contragolpe", "El parry aturde 0,6 s más al atacante.", 2),
            Def("kael.combate.1", "Kael", "Combate", 1, "Filo hermano", "La espada de Kael inflige +1 de daño.", 2),
            Def("kael.combate.2", "Kael", "Combate", 2, "Barrera sostenida", "La Barrera de contención dura 1 s más.", 3, PowerIds.KaelBarrier),
            Def("kael.resistencia.1", "Kael", "Resistencia", 1, "Membrana densa", "La invulnerabilidad tras recibir daño dura 0,25 s más.", 1),
            Def("kael.resistencia.2", "Kael", "Resistencia", 2, "Regeneración", "Los nódulos de vida curan 1 esfera extra a Kael.", 3),
        };

        public static IReadOnlyList<UpgradeDefinition> All => all;

        private static UpgradeDefinition Def(string id, string owner, string branch, int tier, string name, string description,
            int minAct, string requiresPower = null) =>
            new UpgradeDefinition
            {
                Id = id, Owner = owner, Branch = branch, Tier = tier, Name = name, Description = description,
                MinAct = minAct, RequiresPower = requiresPower,
                Cost = tier == 1 ? BalanceConfig.UpgradeTierOneCost : BalanceConfig.UpgradeTierTwoCost
            };

        public static UpgradeDefinition Get(string id)
        {
            foreach (var definition in all)
                if (definition.Id == id) return definition;
            return null;
        }

        public static string PreviousTierId(UpgradeDefinition definition) =>
            definition.Tier <= 1 ? null : definition.Id.Substring(0, definition.Id.LastIndexOf('.')) + "." + (definition.Tier - 1);

        /// <summary>
        /// The act the story has reached. The four acts share one scene (the level says act 1), so the saved act alone stays 1:
        /// the progress flags each act sets on entering or closing decide (the act select's saves carry them too).
        /// </summary>
        public static int StoryAct(GameSaveData data)
        {
            if (data == null) return 1;
            bool Has(string f) => data.flags.Contains(f);
            int act = Has("Act4Entered") || Has("Act3Completed") ? 4
                : Has("A3_ArrivalSeen") || Has("act2.complete") ? 3
                : Has("act2.entered") || Has("act1.complete") ? 2 : 1;
            return System.Math.Max(act, data.act);
        }

        public static UpgradePurchaseResult CanPurchase(GameSaveData data, string id)
        {
            var definition = Get(id);
            if (definition == null || data == null) return UpgradePurchaseResult.Unknown;
            if (data.upgrades.Contains(id)) return UpgradePurchaseResult.AlreadyOwned;
            string previous = PreviousTierId(definition);
            if (previous != null && !data.upgrades.Contains(previous)) return UpgradePurchaseResult.RequiresPreviousTier;
            if (StoryAct(data) < definition.MinAct) return UpgradePurchaseResult.RequiresLaterAct;
            if (!string.IsNullOrEmpty(definition.RequiresPower) && !data.powers.Contains(definition.RequiresPower))
                return UpgradePurchaseResult.RequiresPower;
            if (data.mutagen < definition.Cost) return UpgradePurchaseResult.NotEnoughMutagen;
            return UpgradePurchaseResult.Ok;
        }

        public static UpgradePurchaseResult TryPurchase(GameSaveData data, string id)
        {
            var result = CanPurchase(data, id);
            if (result != UpgradePurchaseResult.Ok) return result;
            data.mutagen -= Get(id).Cost;
            data.upgrades.Add(id);
            return UpgradePurchaseResult.Ok;
        }
    }
}
