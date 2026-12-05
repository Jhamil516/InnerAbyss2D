using System;
using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class NpcLook2D
    {
        public string id;            // level entry id (act3.npc.porter_a) — or a style (Citizen) for the defaults
        public string rig;           // Citizen | Healer | Guard (villagers: their own name)
        public string behaviour;     // porter, weaver, merchant, patient, sleeper, family, child, refugee, healer, carer, guard…
        public string face;          // Citizen face variant: "" | Face_Alert | Face_Ill
        public string portrait;      // role portrait (Resources/Npcs/Rig/City/portraits/<portrait>)
        public string[] accessories;
        public float scale = 1f;     // height factor over the level's h (the cell's antennae are part of the figure)
    }

    [Serializable]
    public sealed class NpcLine2D
    {
        public string speaker, text, mood, gesture;
    }

    [Serializable]
    public sealed class NpcCastFile2D
    {
        public NpcLook2D[] looks;
        public NpcLook2D[] defaults;
        public NpcLine2D[] moods;          // speaker + text → mood (portrait and body language) and an optional gesture
        public NpcLine2D[] defaultMoods;   // speaker → the expression of a line not listed (neutral face)
    }

    /// <summary>
    /// The casting of the inhabitants (Resources/Npcs/Rig/npc_cast.json): which anatomy, role, face and accessories each
    /// person of the level wears, and which expression and gesture each line of the four villagers carries. Lines are
    /// matched by their exact text, so the dialogues of the level stay untouched; a line's own <c>mood</c> field wins.
    /// </summary>
    public static class NpcCast2D
    {
        private static NpcCastFile2D cast;
        private static Dictionary<string, NpcLook2D> looks;
        private static Dictionary<string, NpcLine2D> lines;
        private static Dictionary<string, string> defaultMood;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            cast = null;
            looks = null;
            lines = null;
            defaultMood = null;
        }

        private static void Load()
        {
            if (cast != null) return;
            var asset = Resources.Load<TextAsset>(NpcRig2D.ArtPath + "npc_cast");
            cast = asset != null ? JsonUtility.FromJson<NpcCastFile2D>(asset.text) : new NpcCastFile2D();
            looks = new Dictionary<string, NpcLook2D>();
            if (cast.defaults != null) foreach (var l in cast.defaults) looks["style:" + l.id] = l;
            if (cast.looks != null) foreach (var l in cast.looks) looks[l.id] = l;
            lines = new Dictionary<string, NpcLine2D>();
            if (cast.moods != null) foreach (var m in cast.moods) lines[Key(m.speaker, m.text)] = m;
            defaultMood = new Dictionary<string, string>();
            if (cast.defaultMoods != null) foreach (var m in cast.defaultMoods) defaultMood[m.speaker] = m.mood;
        }

        private static string Key(string speaker, string text) => (speaker ?? string.Empty).Trim() + "\n" + (text ?? string.Empty).Trim();

        /// <summary>The look of the level entry <paramref name="id"/> drawn with <paramref name="style"/> (null: none).</summary>
        public static NpcLook2D LookOf(string id, string style)
        {
            Load();
            if (id != null && looks.TryGetValue(id, out var l)) return l;
            return style != null && looks.TryGetValue("style:" + style, out var d) ? d : null;
        }

        /// <summary>Mood of a line (its own field, the table, or the speaker's neutral face) and its gesture.</summary>
        public static string MoodOf(DialogueLine2D line, out string gesture)
        {
            gesture = null;
            if (line == null) return null;
            Load();
            if (lines.TryGetValue(Key(line.speaker, line.text), out var m))
            {
                gesture = m.gesture;
                if (string.IsNullOrEmpty(line.mood)) return m.mood;
            }
            if (!string.IsNullOrEmpty(line.mood)) return line.mood;
            return line.speaker != null && defaultMood.TryGetValue(line.speaker.Trim(), out var d) ? d : null;
        }

        public static int MoodCount
        {
            get
            {
                Load();
                return lines.Count;
            }
        }
    }
}
