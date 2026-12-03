using System.Diagnostics;
using System.Text;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// One log line per world build with the time of each phase ("[LoadTiming] world: 812 ms — geometry 120 ms · ..."):
    /// the whole map lives in one scene, so a slow phase shows on every start. Costs a stopwatch read per phase.
    /// </summary>
    public static class LoadTiming2D
    {
        private static Stopwatch watch;
        private static readonly StringBuilder line = new StringBuilder();
        private static long last;

        /// <summary>Phase durations of the last build, readable by tests.</summary>
        public static string LastReport { get; private set; } = string.Empty;
        public static long LastTotalMs { get; private set; }

        public static void Begin()
        {
            watch = Stopwatch.StartNew();
            line.Clear();
            last = 0;
        }

        public static void Mark(string phase)
        {
            if (watch == null) return;
            long now = watch.ElapsedMilliseconds;
            line.Append(phase).Append(' ').Append(now - last).Append(" ms · ");
            last = now;
        }

        public static void End(string label)
        {
            if (watch == null) return;
            Mark("rest");
            LastTotalMs = watch.ElapsedMilliseconds;
            LastReport = $"[LoadTiming] {label}: {LastTotalMs} ms — {line}";
            UnityEngine.Debug.Log(LastReport);
            watch = null;
        }
    }
}
