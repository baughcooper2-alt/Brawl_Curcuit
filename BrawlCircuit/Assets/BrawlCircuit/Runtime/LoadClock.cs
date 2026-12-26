// =============================================================================
// LoadClock.cs - what a match's set-up spends its time on, one line in the log: "[load] match 830 ms: stage 412, fighters 95..."
// =============================================================================
using System.Diagnostics;
using System.Text;

namespace BrawlCircuit
{
    public sealed class LoadClock
    {
        readonly Stopwatch all = Stopwatch.StartNew(), lap = Stopwatch.StartNew();
        readonly StringBuilder line = new StringBuilder();
        readonly string what;

        public LoadClock(string what) { this.what = what; }

        // The time since the last one was spent on `part`.
        public void Lap(string part)
        {
            long ms = lap.ElapsedMilliseconds;
            if (ms > 0) line.Append(line.Length > 0 ? ", " : "").Append(part).Append(' ').Append(ms);
            lap.Restart();
        }

        public void Log() => UnityEngine.Debug.Log("[load] " + what + " " + all.ElapsedMilliseconds + " ms: " + line);
    }
}
