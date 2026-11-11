using System;
using System.IO;
using UnityEngine;

namespace InnerAbyss2D.Core
{
    /// <summary>
    /// Local JSON persistence for three save slots plus a protected Act IV fork save per slot.
    /// Writes are atomic (temp file + replace) and keep a .bak of the previous file.
    /// The fork file is only written by <see cref="WriteFork"/>; normal saves can never touch it.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;
        public const int DebugSlot = -1;

        /// <summary>Test hook: redirects the save folder. Null uses persistentDataPath/Saves.</summary>
        public static string RootOverride { get; set; }

        public static string Root => RootOverride ?? Path.Combine(Application.persistentDataPath, "Saves");

        public static bool IsValidSlot(int slot) => slot == DebugSlot || (slot >= 0 && slot < SlotCount);

        public static string PathFor(int slot, bool fork = false)
        {
            if (!IsValidSlot(slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            string name = slot == DebugSlot ? "slot_debug" : $"slot{slot + 1}";
            return Path.Combine(Root, name + (fork ? "_fork" : string.Empty) + ".json");
        }

        public static bool Exists(int slot, bool fork = false) => IsValidSlot(slot) && File.Exists(PathFor(slot, fork));

        public static GameSaveData Read(int slot, bool fork = false)
        {
            if (!Exists(slot, fork)) return null;
            string path = PathFor(slot, fork);
            try
            {
                var data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
                if (data == null) return null;
                data.Sanitize();
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[SaveSystem] Could not read {path}: {exception.Message}");
                string backup = path + ".bak";
                if (File.Exists(backup))
                {
                    try
                    {
                        var data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(backup));
                        data?.Sanitize();
                        return data;
                    }
                    catch (Exception) { }
                }
                return null;
            }
        }

        public static bool Write(int slot, GameSaveData data) => WriteInternal(slot, data, false);

        /// <summary>Writes the special save taken right before the irreversible Act IV choice.</summary>
        public static bool WriteFork(int slot, GameSaveData data) => WriteInternal(slot, data, true);

        private static bool WriteInternal(int slot, GameSaveData data, bool fork)
        {
            if (data == null || !IsValidSlot(slot)) return false;
            string path = PathFor(slot, fork);
            try
            {
                Directory.CreateDirectory(Root);
                data.version = GameSaveData.CurrentVersion;
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                {
                    File.Copy(path, path + ".bak", true);
                    File.Delete(path);
                }
                File.Move(temp, path);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SaveSystem] Could not write {path}: {exception.Message}");
                return false;
            }
        }

        public static void Delete(int slot)
        {
            if (!IsValidSlot(slot)) return;
            foreach (bool fork in new[] { false, true })
            {
                string path = PathFor(slot, fork);
                foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                    if (File.Exists(candidate)) File.Delete(candidate);
            }
        }

        public static SaveSlotSummary Summarize(int slot)
        {
            var summary = new SaveSlotSummary { slot = slot };
            var data = Read(slot);
            summary.hasForkSave = Exists(slot, true);
            if (data == null) return summary;
            summary.exists = true;
            summary.act = data.act;
            summary.playTimeSeconds = data.playTimeSeconds;
            summary.mutagen = data.mutagen;
            summary.memoryFragments = data.memoryFragments;
            summary.upgrades = data.upgrades.Count;
            summary.savedAtUtc = data.savedAtUtc;
            summary.sceneName = data.sceneName;
            summary.endingsCompleted = data.endingsCompleted.Count;
            return summary;
        }
    }
}
