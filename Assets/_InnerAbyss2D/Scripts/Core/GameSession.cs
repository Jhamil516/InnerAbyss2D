using System;
using UnityEngine;

namespace InnerAbyss2D.Core
{
    /// <summary>
    /// Runtime owner of the current playthrough. <see cref="Data"/> is the live progress that is
    /// written to disk only at sanctuaries / infectious links. <see cref="RetryCheckpoint"/> is a
    /// temporary in-memory snapshot used for retries after death; it is never persisted.
    /// Static state is reset on SubsystemRegistration because Enter Play Mode skips domain reload.
    /// </summary>
    public static class GameSession
    {
        public struct Checkpoint
        {
            public bool valid;
            public string scene;
            public string id;
            public Vector2 position;
        }

        public static GameSaveData Data { get; private set; }
        public static int Slot { get; private set; } = SaveSystem.DebugSlot;
        /// <summary>True right after loading a slot until the gameplay scene consumes the spawn.</summary>
        public static bool PendingSpawnFromSave { get; set; }
        public static Checkpoint RetryCheckpoint;

        public static event Action ResourcesChanged;
        public static event Action<int> MutagenChanged;      // delta
        public static event Action ProgressChanged;          // upgrades, powers, flags, map
        public static event Action<string> Saved;            // reason

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Data = null;
            Slot = SaveSystem.DebugSlot;
            PendingSpawnFromSave = false;
            RetryCheckpoint = default;
            ResourcesChanged = null;
            MutagenChanged = null;
            ProgressChanged = null;
            Saved = null;
        }

        public static bool HasSession => Data != null;

        /// <summary>Starts an unsaved debug session when a gameplay scene is played directly.</summary>
        public static void EnsureSession()
        {
            if (Data == null) StartNew(SaveSystem.DebugSlot);
        }

        public static void StartNew(int slot)
        {
            Slot = slot;
            Data = GameSaveData.CreateNew();
            RetryCheckpoint = default;
            PendingSpawnFromSave = false;
        }

        public static bool Load(int slot, bool fromFork = false)
        {
            var data = SaveSystem.Read(slot, fromFork);
            if (data == null) return false;
            Slot = slot;
            Data = data;
            RetryCheckpoint = default;
            PendingSpawnFromSave = data.hasRespawn;
            return true;
        }

        /// <summary>Test hook: installs data directly.</summary>
        public static void UseData(GameSaveData data, int slot = SaveSystem.DebugSlot)
        {
            Data = data;
            Slot = slot;
        }

        public static bool Save(string reason)
        {
            if (Data == null) return false;
            bool ok = SaveSystem.Write(Slot, Data);
            if (ok) Saved?.Invoke(reason);
            return ok;
        }

        /// <summary>Writes the protected pre-fork save (Act IV). Loading it later never overwrites it.</summary>
        public static bool SaveFork() => Data != null && SaveSystem.WriteFork(Slot, Data.Clone());

        // ------------------------------------------------------------------ resources
        public static int MaxHealth => Data?.maxHealth ?? BalanceConfig.StartingMaxHealth;
        public static int MaxEnergy => Data?.maxEnergy ?? BalanceConfig.StartingMaxEnergy;
        public static int Energy => Data?.energy ?? 0;
        public static float EnergyCharge => Data?.energyCharge ?? 0f;

        public static bool TrySpendEnergy(int amount)
        {
            if (Data == null || amount < 0 || Data.energy < amount) return false;
            Data.energy -= amount;
            ResourcesChanged?.Invoke();
            return true;
        }

        public static void AddEnergy(int amount)
        {
            if (Data == null || amount <= 0) return;
            int before = Data.energy;
            Data.energy = Mathf.Min(Data.maxEnergy, Data.energy + amount);
            if (Data.energy != before) ResourcesChanged?.Invoke();
        }

        /// <summary>Adds fractional energy (e.g. from hits). Whole spheres are granted as they fill.</summary>
        public static void AddEnergyCharge(float spheres)
        {
            if (Data == null || spheres <= 0f) return;
            if (Data.energy >= Data.maxEnergy)
            {
                Data.energyCharge = 0f;
                return;
            }
            Data.energyCharge += spheres;
            while (Data.energyCharge >= .999f && Data.energy < Data.maxEnergy)
            {
                Data.energyCharge -= 1f;
                Data.energy++;
            }
            if (Data.energy >= Data.maxEnergy) Data.energyCharge = 0f;
            Data.energyCharge = Mathf.Max(0f, Data.energyCharge);
            ResourcesChanged?.Invoke();
        }

        public static void RestoreEnergyFull()
        {
            if (Data == null) return;
            Data.energy = Data.maxEnergy;
            Data.energyCharge = 0f;
            ResourcesChanged?.Invoke();
        }

        public static bool IncreaseMaxHealth(int amount = 1)
        {
            if (Data == null || Data.maxHealth >= BalanceConfig.HealthCap) return false;
            Data.maxHealth = Mathf.Min(BalanceConfig.HealthCap, Data.maxHealth + amount);
            ResourcesChanged?.Invoke();
            return true;
        }

        public static bool IncreaseMaxEnergy(int amount = 1)
        {
            if (Data == null || Data.maxEnergy >= BalanceConfig.EnergyCap) return false;
            Data.maxEnergy = Mathf.Min(BalanceConfig.EnergyCap, Data.maxEnergy + amount);
            Data.energy = Mathf.Min(Data.maxEnergy, Data.energy + amount);
            ResourcesChanged?.Invoke();
            return true;
        }

        public static void NotifyResourcesChanged() => ResourcesChanged?.Invoke();

        // ------------------------------------------------------------------ mutagen / collectibles / flags
        public static int Mutagen => Data?.mutagen ?? 0;

        public static void AddMutagen(int amount)
        {
            if (Data == null || amount == 0) return;
            Data.mutagen = Mathf.Max(0, Data.mutagen + amount);
            MutagenChanged?.Invoke(amount);
        }

        public static UpgradePurchaseResult PurchaseUpgrade(string id)
        {
            var result = UpgradeCatalog.TryPurchase(Data, id);
            if (result == UpgradePurchaseResult.Ok)
            {
                MutagenChanged?.Invoke(-UpgradeCatalog.Get(id).Cost);
                ProgressChanged?.Invoke();
            }
            return result;
        }

        public static bool HasUpgrade(string id) => Data != null && Data.upgrades.Contains(id);

        public static bool IsCollected(string id) => Data != null && !string.IsNullOrEmpty(id) && Data.collected.Contains(id);

        public static bool MarkCollected(string id)
        {
            if (Data == null || string.IsNullOrEmpty(id) || Data.collected.Contains(id)) return false;
            Data.collected.Add(id);
            return true;
        }

        public static bool HasFlag(string id) => Data != null && Data.flags.Contains(id);

        /// <summary>Narrative flag: Kael has handed Cero one of the sister swords (Act I meeting).</summary>
        public const string CeroSwordFlag = "CeroHasSisterSword";
        public static bool CeroHasSisterSword => HasFlag(CeroSwordFlag);

        public static void SetFlag(string id)
        {
            if (Data == null || string.IsNullOrEmpty(id) || Data.flags.Contains(id)) return;
            Data.flags.Add(id);
            ProgressChanged?.Invoke();
        }

        public static bool IsPowerUnlocked(string id) => Data != null && Data.powers.Contains(id);

        public static void UnlockPower(string id)
        {
            if (Data == null || Data.powers.Contains(id)) return;
            Data.powers.Add(id);
            ProgressChanged?.Invoke();
        }

        public static void AddMemoryFragment()
        {
            if (Data == null) return;
            Data.memoryFragments++;
            ProgressChanged?.Invoke();
        }

        public static bool TryActivateMemoryCore(string coreId, int cost)
        {
            if (Data == null || Data.memoryCores.Contains(coreId) || Data.memoryFragments < cost) return false;
            Data.memoryFragments -= cost;
            Data.memoryCores.Add(coreId);
            ProgressChanged?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ map
        public static bool MarkCellVisited(string key)
        {
            if (Data == null || Data.visitedCells.Contains(key)) return false;
            Data.visitedCells.Add(key);
            return true;
        }

        public static bool IsCellVisited(string key) => Data != null && Data.visitedCells.Contains(key);

        // ------------------------------------------------------------------ respawn
        public static void SetPersistentRespawn(string scene, string id, Vector2 position)
        {
            if (Data == null) return;
            Data.sceneName = scene;
            Data.respawnId = id;
            Data.respawnX = position.x;
            Data.respawnY = position.y;
            Data.hasRespawn = true;
        }

        public static void SetRetryCheckpoint(string scene, string id, Vector2 position)
        {
            RetryCheckpoint = new Checkpoint { valid = true, scene = scene, id = id, position = position };
        }

        public static void RecordEnding(string endingId)
        {
            if (Data == null || Data.endingsCompleted.Contains(endingId)) return;
            Data.endingsCompleted.Add(endingId);
            ProgressChanged?.Invoke();
        }
    }
}
