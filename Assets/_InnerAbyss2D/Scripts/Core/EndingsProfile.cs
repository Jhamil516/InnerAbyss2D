using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace InnerAbyss2D.Core
{
    /// <summary>
    /// Acto IV · the endings seen on this machine, independent of the save slots (guion FC-05 / FK-05:
    /// <c>EndingCeroUnlocked</c>, <c>EndingKaelUnlocked</c>). Written atomically (temp + replace) next to the slots; a slot
    /// deleted or reloaded from its pre-decision fork never takes an ending away.
    /// </summary>
    public static class EndingsProfile
    {
        public const string Cero = "EndingCeroUnlocked";
        public const string Kael = "EndingKaelUnlocked";

        [Serializable]
        private sealed class Data { public List<string> endings = new List<string>(); }

        public static string FilePath => Path.Combine(SaveSystem.Root, "endings.json");

        public static bool Has(string id) => Read().endings.Contains(id);

        public static IReadOnlyList<string> All => Read().endings;

        /// <summary>The line of the main menu: the endings seen on this machine (empty while none).</summary>
        public static string Summary()
        {
            var seen = new List<string>();
            if (Has(Cero)) seen.Add("LA CREACIÓN");
            if (Has(Kael)) seen.Add("EL CICLO CONTINÚA");
            return seen.Count == 0 ? string.Empty : "FINALES VISTOS · " + string.Join(" · ", seen);
        }

        public static bool Unlock(string id)
        {
            var d = Read();
            if (!d.endings.Contains(id)) d.endings.Add(id);
            return Write(d);
        }

        private static Data Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return new Data();
                var d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (d == null) return new Data();
                d.endings ??= new List<string>();
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EndingsProfile] unreadable profile ({e.Message}); starting empty.");
                return new Data();
            }
        }

        private static bool Write(Data d)
        {
            try
            {
                Directory.CreateDirectory(SaveSystem.Root);
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(d, true));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EndingsProfile] could not write the profile: {e.Message}");
                return false;
            }
        }
    }
}
