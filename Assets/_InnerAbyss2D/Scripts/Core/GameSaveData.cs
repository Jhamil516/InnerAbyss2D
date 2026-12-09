using System;
using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Core
{
    [Serializable]
    public sealed class MapMarkerData
    {
        public string scene;
        public float x;
        public float y;
        public int type;
    }

    /// <summary>
    /// Persistent progress of one save slot. Uses stable string IDs for collected objects, bosses,
    /// rooms and story events. Serialized with JsonUtility (fields only).
    /// </summary>
    [Serializable]
    public sealed class GameSaveData
    {
        // 2: energy is kept per protagonist (ceroEnergy / kaelEnergy); version-1 files carry one shared reserve
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public string savedAtUtc = string.Empty;
        public float playTimeSeconds;

        // Location / respawn (persistent: sanctuary or infectious link)
        public int act = 1;
        public string sceneName = string.Empty;
        public bool hasRespawn;
        public string respawnId = string.Empty;
        public float respawnX;
        public float respawnY;
        public string activeCharacter = "Cero";

        // Resources: maxima shared (the upgrades are found and bought for both); current health and energy are each
        // protagonist's own. `energy` / `energyCharge` mirror the active protagonist's reserve (version-1 readers).
        public int maxHealth = BalanceConfig.StartingMaxHealth;
        public int maxEnergy = BalanceConfig.StartingMaxEnergy;
        public int energy = BalanceConfig.StartingMaxEnergy;
        public float energyCharge;
        public int ceroHealth = BalanceConfig.StartingMaxHealth;
        public int kaelHealth = BalanceConfig.StartingMaxHealth;
        public int ceroEnergy = BalanceConfig.StartingMaxEnergy;
        public int kaelEnergy = BalanceConfig.StartingMaxEnergy;
        public float ceroEnergyCharge;
        public float kaelEnergyCharge;
        public int mutagen;
        public int memoryFragments;

        public int selectedPowerCero;
        public int selectedPowerKael;

        public List<string> collected = new List<string>();
        public List<string> flags = new List<string>();
        public List<string> powers = new List<string>();
        public List<string> upgrades = new List<string>();
        public List<string> visitedCells = new List<string>();
        public List<string> memoryCores = new List<string>();
        public List<MapMarkerData> markers = new List<MapMarkerData>();
        /// <summary>First-time tips already shown (GuideTips2D). Not story flags; absent in older files (an empty list).</summary>
        public List<string> tipsSeen = new List<string>();

        // Narrative decisions: -1 = not taken.
        /// <summary>Act II: 0 = treatment (Cero), 1 = containment (Kael).</summary>
        public int decisionActII = -1;
        /// <summary>Act IV: 0 = Cero route, 1 = Kael route.</summary>
        public int decisionActIV = -1;
        public List<string> endingsCompleted = new List<string>();

        public static GameSaveData CreateNew()
        {
            var data = new GameSaveData();
            data.powers.Add(PowerIds.CeroPulse);
            data.powers.Add(PowerIds.KaelBarrier);
            return data;
        }

        public GameSaveData Clone() => JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(this));

        /// <summary>Repairs nulls/out-of-range values after deserializing older or edited files.</summary>
        public void Sanitize()
        {
            collected ??= new List<string>();
            flags ??= new List<string>();
            powers ??= new List<string>();
            upgrades ??= new List<string>();
            visitedCells ??= new List<string>();
            memoryCores ??= new List<string>();
            markers ??= new List<MapMarkerData>();
            tipsSeen ??= new List<string>();
            endingsCompleted ??= new List<string>();
            sceneName ??= string.Empty;
            respawnId ??= string.Empty;
            activeCharacter = activeCharacter == "Kael" ? "Kael" : "Cero";
            maxHealth = Mathf.Clamp(maxHealth, 1, BalanceConfig.HealthCap);
            maxEnergy = Mathf.Clamp(maxEnergy, 1, BalanceConfig.EnergyCap);
            energy = Mathf.Clamp(energy, 0, maxEnergy);
            energyCharge = Mathf.Clamp(energyCharge, 0f, .999f);
            if (version < 2)
            {
                // the single shared reserve of a version-1 file becomes both protagonists' reserve: nobody loses or gains
                ceroEnergy = kaelEnergy = energy;
                ceroEnergyCharge = kaelEnergyCharge = energyCharge;
                version = 2;
            }
            ceroEnergy = Mathf.Clamp(ceroEnergy, 0, maxEnergy);
            kaelEnergy = Mathf.Clamp(kaelEnergy, 0, maxEnergy);
            ceroEnergyCharge = Mathf.Clamp(ceroEnergyCharge, 0f, .999f);
            kaelEnergyCharge = Mathf.Clamp(kaelEnergyCharge, 0f, .999f);
            ceroHealth = Mathf.Clamp(ceroHealth, 1, maxHealth);
            kaelHealth = Mathf.Clamp(kaelHealth, 1, maxHealth);
            mutagen = Mathf.Max(0, mutagen);
            memoryFragments = Mathf.Max(0, memoryFragments);
            selectedPowerCero = Mathf.Clamp(selectedPowerCero, 0, 2);
            selectedPowerKael = Mathf.Clamp(selectedPowerKael, 0, 2);
            if (powers.Count == 0)
            {
                powers.Add(PowerIds.CeroPulse);
                powers.Add(PowerIds.KaelBarrier);
            }
            MigrateSisterSword();
        }

        /// <summary>
        /// Saves written before the sword hand-off existed: any slot that already reached the meeting
        /// (or any sanctuary, all of which lie after it) keeps Cero armed instead of losing the sword.
        /// </summary>
        private void MigrateSisterSword()
        {
            const string sword = "CeroHasSisterSword";
            if (flags.Contains(sword)) return;
            if (act >= 2 || hasRespawn || flags.Contains("act1.dialogue.awakening") || flags.Contains("act1.dialogue.sister_sword")
                || flags.Contains("act1.complete"))
                flags.Add(sword);
        }
    }

    [Serializable]
    public sealed class SaveSlotSummary
    {
        public int slot;
        public bool exists;
        public bool hasForkSave;
        public int act;
        public float playTimeSeconds;
        public int mutagen;
        public int memoryFragments;
        public int upgrades;
        public string savedAtUtc;
        public string sceneName;
        public int endingsCompleted;
    }

    public static class PowerIds
    {
        public const string CeroPulse = "cero.pulse";
        public const string CeroInfiltration = "cero.infiltration";
        public const string CeroRupture = "cero.rupture";
        public const string KaelBarrier = "kael.barrier";
        public const string KaelPurifyingCut = "kael.purifying_cut";
        public const string KaelContainmentImpact = "kael.containment_impact";

        public static readonly string[] Cero = { CeroPulse, CeroInfiltration, CeroRupture };
        public static readonly string[] Kael = { KaelBarrier, KaelPurifyingCut, KaelContainmentImpact };

        public static string DisplayName(string id) => id switch
        {
            CeroPulse => "Pulso infeccioso",
            CeroInfiltration => "Infiltración",
            CeroRupture => "Ruptura orgánica",
            KaelBarrier => "Barrera de contención",
            KaelPurifyingCut => "Corte purificador",
            KaelContainmentImpact => "Impacto de contención",
            _ => id
        };

        /// <summary>Act in which each power is planned to awaken (specification, not implementation).</summary>
        public static int UnlockAct(string id) => id switch
        {
            CeroPulse or KaelBarrier => 1,
            CeroInfiltration or KaelPurifyingCut => 2,
            _ => 3
        };
    }
}
