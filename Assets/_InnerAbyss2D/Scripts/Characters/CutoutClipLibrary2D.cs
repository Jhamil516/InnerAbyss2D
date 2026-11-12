using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Characters
{
    /// <summary>One keyframed pose clip (Resources/Characters/abyss_clips.json).</summary>
    public sealed class CutoutClip2D
    {
        public string Name;
        public bool Loop;
        public bool PhaseDriven;
        public bool PlantFeet;
        public bool Linear;
        public float Length = 1f;
        public readonly Dictionary<string, float> Base = new Dictionary<string, float>();
        public readonly List<float> KeyTimes = new List<float>();
        public readonly List<Dictionary<string, float>> Keys = new List<Dictionary<string, float>>();
        public readonly HashSet<string> Channels = new HashSet<string>();

        /// <summary>Samples the clip at time t (seconds, or phase 0..1 for phase-driven clips) into pose.</summary>
        public void Sample(float t, Dictionary<string, float> pose)
        {
            pose.Clear();
            if (Keys.Count == 0) return;
            t = Loop ? Mathf.Repeat(t, Length) : Mathf.Clamp(t, 0f, Length);
            int k1 = Keys.Count - 1;
            for (int i = 0; i < KeyTimes.Count; i++)
                if (KeyTimes[i] >= t) { k1 = i; break; }
            int k0 = Mathf.Max(0, k1 - 1);
            float span = KeyTimes[k1] - KeyTimes[k0];
            float u = span <= 1e-6f ? 0f : (t - KeyTimes[k0]) / span;
            if (!Linear) u = u * u * (3f - 2f * u);
            var a = Keys[k0];
            var b = Keys[k1];
            foreach (var channel in Channels)
            {
                float baseValue = Base.TryGetValue(channel, out var bv) ? bv : 0f;
                float va = a.TryGetValue(channel, out var x) ? x : baseValue;
                float vb = b.TryGetValue(channel, out var y) ? y : baseValue;
                pose[channel] = va + (vb - va) * u;
            }
            if (PlantFeet)
            {
                pose.TryGetValue("hips", out float hips);
                foreach (var side in new[] { "f", "b" })
                {
                    pose.TryGetValue("thigh_" + side, out float thigh);
                    pose.TryGetValue("shin_" + side, out float shin);
                    pose.TryGetValue("foot_" + side, out float foot);
                    pose["foot_" + side] = foot - (hips + thigh + shin);
                }
            }
        }
    }

    public static class CutoutClipLibrary2D
    {
        private static Dictionary<string, CutoutClip2D> clips;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => clips = null;

        public static CutoutClip2D Get(string name)
        {
            EnsureLoaded();
            return clips != null && clips.TryGetValue(name, out var clip) ? clip : null;
        }

        public static int Count
        {
            get { EnsureLoaded(); return clips?.Count ?? 0; }
        }

        public static void EnsureLoaded()
        {
            if (clips != null) return;
            clips = new Dictionary<string, CutoutClip2D>();
            foreach (var path in new[] { "Characters/abyss_clips", "Enemies/enemy_clips", "Enemies/sentinel_clips" })
            {
                var asset = Resources.Load<TextAsset>(path);
                if (asset == null)
                {
                    Debug.LogError($"[CutoutClipLibrary2D] Resources/{path}.json missing.");
                    continue;
                }
                LoadFile(asset.text);
            }
        }

        private static void LoadFile(string text)
        {
            var root = MiniJson.Parse(text) as Dictionary<string, object>;
            if (root == null || !(root.TryGetValue("clips", out var list) && list is List<object> items)) return;
            foreach (var item in items)
            {
                if (!(item is Dictionary<string, object> c)) continue;
                var clip = new CutoutClip2D
                {
                    Name = c.TryGetValue("name", out var n) ? (string)n : "?",
                    Loop = c.TryGetValue("loop", out var l) && l is bool lb && lb,
                    PhaseDriven = c.TryGetValue("phaseDriven", out var ph) && ph is bool pb && pb,
                    PlantFeet = c.TryGetValue("plantFeet", out var pf) && pf is bool fb && fb,
                    Linear = c.TryGetValue("ease", out var e) && e as string == "linear",
                    Length = c.TryGetValue("length", out var len) ? (float)(double)len : 1f,
                };
                if (c.TryGetValue("base", out var baseObj) && baseObj is Dictionary<string, object> baseDict)
                    foreach (var kv in baseDict) { clip.Base[kv.Key] = (float)(double)kv.Value; clip.Channels.Add(kv.Key); }
                if (c.TryGetValue("keys", out var keysObj) && keysObj is List<object> keys)
                    foreach (var k in keys)
                    {
                        if (!(k is Dictionary<string, object> key)) continue;
                        clip.KeyTimes.Add((float)(double)key["t"]);
                        var pose = new Dictionary<string, float>();
                        if (key.TryGetValue("p", out var p) && p is Dictionary<string, object> pd)
                            foreach (var kv in pd) { pose[kv.Key] = (float)(double)kv.Value; clip.Channels.Add(kv.Key); }
                        clip.Keys.Add(pose);
                    }
                if (clip.PlantFeet) { clip.Channels.Add("foot_f"); clip.Channels.Add("foot_b"); }
                clips[clip.Name] = clip;
            }
        }
    }
}
