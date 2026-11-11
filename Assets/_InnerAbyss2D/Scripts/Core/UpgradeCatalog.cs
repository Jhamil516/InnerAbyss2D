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
    }

    public enum UpgradePurchaseResult { Ok, Unknown, AlreadyOwned, RequiresPreviousTier, NotEnoughMutagen }

    /// <summary>
    /// Small Mutagen trees: two protagonists × three branches × two passive upgrades (12 total).
    /// Costs follow the specification (2 / 4). Effects are small and optional.
    /// </summary>
    public static class UpgradeCatalog
    {
        private static readonly List<UpgradeDefinition> all = new List<UpgradeDefinition>
        {
            Def("cero.evolucion.1", "Cero", "Evolución", 1, "Pulso fértil", "El Pulso infeccioso inflige +1 de daño."),
            Def("cero.evolucion.2", "Cero", "Evolución", 2, "Onda expansiva", "El radio del Pulso infeccioso crece un 25 %."),
            Def("cero.movilidad.1", "Cero", "Movilidad", 1, "Membrana ligera", "La recarga del dash se reduce un 20 %."),
            Def("cero.movilidad.2", "Cero", "Movilidad", 2, "Impulso celular", "El dash es un 15 % más rápido."),
            Def("cero.supervivencia.1", "Cero", "Supervivencia", 1, "Instinto", "La ventana de evasión precisa dura 0,06 s más."),
            Def("cero.supervivencia.2", "Cero", "Supervivencia", 2, "Reflejo vírico", "Cada evasión precisa otorga el doble de energía."),
            Def("kael.defensa.1", "Kael", "Defensa", 1, "Guardia firme", "La ventana de parry dura 0,06 s más."),
            Def("kael.defensa.2", "Kael", "Defensa", 2, "Contragolpe", "El parry aturde 0,6 s más al atacante."),
            Def("kael.combate.1", "Kael", "Combate", 1, "Filo hermano", "La espada de Kael inflige +1 de daño."),
            Def("kael.combate.2", "Kael", "Combate", 2, "Barrera sostenida", "La Barrera de contención dura 1 s más."),
            Def("kael.resistencia.1", "Kael", "Resistencia", 1, "Membrana densa", "La invulnerabilidad tras recibir daño dura 0,25 s más."),
            Def("kael.resistencia.2", "Kael", "Resistencia", 2, "Regeneración", "Los nódulos de vida curan 1 esfera extra a Kael."),
        };

        public static IReadOnlyList<UpgradeDefinition> All => all;

        private static UpgradeDefinition Def(string id, string owner, string branch, int tier, string name, string description) =>
            new UpgradeDefinition
            {
                Id = id, Owner = owner, Branch = branch, Tier = tier, Name = name, Description = description,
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

        public static UpgradePurchaseResult CanPurchase(GameSaveData data, string id)
        {
            var definition = Get(id);
            if (definition == null || data == null) return UpgradePurchaseResult.Unknown;
            if (data.upgrades.Contains(id)) return UpgradePurchaseResult.AlreadyOwned;
            string previous = PreviousTierId(definition);
            if (previous != null && !data.upgrades.Contains(previous)) return UpgradePurchaseResult.RequiresPreviousTier;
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
