// =============================================================================
// Benchmark.cs - reproducible performance samples (docs/GRAPHICS.md "Performance testing").
//
// Two ways in:
//   * F9 during any match: samples the next 20 s of this match as it is (toast + a report file).
//   * the command line: `BrawlCircuit -bcbench [all|1|2|3|4] [stage] [seconds]` runs the standard tests on their own
//     (the game sets each match up itself, CPUs fighting), writes one report and quits:
//       1  one fighter, nobody attacking (training), the basic Circuit stage
//       2  two CPUs (Naruto, Master Chief) fighting on Summit
//       3  four CPUs of four art styles (Naruto, Master Chief, Cartman, the Hollow Knight) on Summit
//       4  stress: four effect-heavy CPUs (Iron Man, Frozone, Aang, Naruto) on Loot Lake, the storm and the gliders going
// Each sample: average FPS, 1% low (the slowest hundredth of the frames), CPU and GPU frame time (FrameTimingManager;
// ProjectSettings has frame timing stats on), draw calls / SetPass calls / triangles (the Render profiler counters, in
// development and release players alike), memory, garbage collections and frames over 20 ms. Reports go to
// <persistentDataPath>/benchmarks/ as markdown, one table row per test, with the preset and resolution they ran at,
// so a before / after is the same test on the same machine at the same settings. Presentation only: it never touches
// the sim's numbers (it only picks the match setup the way the fighter select would).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace BrawlCircuit.Render
{
    public class Benchmark : MonoBehaviour
    {
        public static string LastReport { get; private set; } = "";
        static Benchmark running;

        GameLoop game;
        readonly List<float> frames = new List<float>(4096);
        readonly List<double> cpuMs = new List<double>(), gpuMs = new List<double>();
        ProfilerRecorder drawCalls, setPass, tris, totalMem, gcMem;
        double drawSum, setPassSum, triSum; long memPeak; int counted;
        int gcAt;
        float warmup, left;
        string label;
        readonly StringBuilder report = new StringBuilder();
        Queue<(string label, Action setup)> queue;
        bool quitAfter;
        readonly FrameTiming[] timings = new FrameTiming[1];

        // F9: start a 20 s sample of the match in progress, or stop the one running.
        public static void Toggle(GameLoop g)
        {
            if (running != null) { running.Finish(true); return; }
            if (g.mode != GameLoop.Mode.Match) { g.Toast("Benchmark: start a match first"); return; }
            var b = g.gameObject.AddComponent<Benchmark>();
            b.game = g;
            b.Begin("this match (" + (g.matchStageId ?? "?") + ", " + g.players.Count + "P)", 2, 20);
            g.Toast("Benchmark: sampling 20 s...");
        }

        public static void FromCommandLine(GameLoop g)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bcbench");
            if (at < 0) return;
            string which = at + 1 < args.Length && !args[at + 1].StartsWith("-") ? args[at + 1] : "all";
            string stage = at + 2 < args.Length && !args[at + 2].StartsWith("-") ? args[at + 2] : null;
            float seconds = at + 3 < args.Length && float.TryParse(args[at + 3], out var sec) ? Mathf.Clamp(sec, 5, 300) : 30;
            var b = g.gameObject.AddComponent<Benchmark>();
            b.game = g;
            b.quitAfter = true;
            b.queue = new Queue<(string, Action)>();
            void Test(int n, string name, string st, bool training, params string[] chars)
            {
                b.queue.Enqueue(($"Test {n}: {name}", () =>
                {
                    g.training = training; g.devMode = !training; g.teamBattle = false;
                    g.stageId = stage ?? st;
                    g.players.Clear();
                    foreach (var c in chars) g.players.Add(new PlayerSetup { charId = c, control = "cpu", cpuLevel = 9 });
                    g.StartMatch();
                }));
            }
            if (which == "all" || which == "1") Test(1, "one fighter, no combat", "circuit", true, "darwin");
            if (which == "all" || which == "2") Test(2, "two players fighting", "finalline", false, "darwin", "duddud");
            if (which == "all" || which == "3") Test(3, "four players", "finalline", false, "darwin", "duddud", "darwin", "duddud");
            b.sampleSeconds = seconds;
            b.Next();
        }
        float sampleSeconds = 30;

        void Next()
        {
            if (queue == null || queue.Count == 0) { Finish(false); return; }
            var (l, setup) = queue.Dequeue();
            setup();
            Begin(l, 6, sampleSeconds); // (6 s: the drop-in and the first exchanges settle before the sample)
        }

        void Begin(string what, float warmupSeconds, float seconds)
        {
            running = this;
            label = what;
            warmup = warmupSeconds;
            left = seconds;
            frames.Clear(); cpuMs.Clear(); gpuMs.Clear();
            drawSum = setPassSum = triSum = 0; memPeak = 0; counted = 0;
            gcAt = GC.CollectionCount(0);
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            totalMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        }

        void Update()
        {
            if (label == null) return;
            float dt = Time.unscaledDeltaTime;
            if (warmup > 0) { warmup -= dt; return; }
            frames.Add(dt);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                cpuMs.Add(timings[0].cpuFrameTime);
                gpuMs.Add(timings[0].gpuFrameTime);
            }
            if (drawCalls.Valid) drawSum += drawCalls.LastValue;
            if (setPass.Valid) setPassSum += setPass.LastValue;
            if (tris.Valid) triSum += tris.LastValue;
            if (totalMem.Valid) memPeak = Math.Max(memPeak, totalMem.LastValue);
            counted++;
            left -= dt;
            if (left <= 0) EndSample();
        }

        static double Avg(List<double> xs) { if (xs.Count == 0) return 0; double s = 0; foreach (var x in xs) s += x; return s / xs.Count; }

        void EndSample()
        {
            int n = frames.Count;
            var sorted = new List<float>(frames);
            sorted.Sort();
            float total = 0; foreach (var f in frames) total += f;
            float avgFps = n > 0 ? n / total : 0;
            float worst1 = n > 0 ? sorted[Mathf.Clamp(Mathf.FloorToInt(n * 0.99f), 0, n - 1)] : 0; // the 99th percentile frame time
            float low1 = worst1 > 0 ? 1 / worst1 : 0;
            int over20 = 0; foreach (var f in frames) if (f > 0.020f) over20++;
            int gcs = GC.CollectionCount(0) - gcAt;
            var g = Gfx.Current;
            string res = Screen.width + "x" + Screen.height;
            if (report.Length == 0)
            {
                report.AppendLine("# Brawl Circuit benchmark " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                report.AppendLine();
                report.AppendLine($"{SystemInfo.deviceModel} · {SystemInfo.processorType} · {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) · Unity {Application.unityVersion} · {(Debug.isDebugBuild ? "development" : "release")} build");
                report.AppendLine();
                report.AppendLine("| test | preset | resolution | AA | shadows | avg FPS | 1% low FPS | CPU ms | GPU ms | draw calls | SetPass | triangles | memory MB | GCs | frames > 20 ms |");
                report.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            }
            string cpu = cpuMs.Count > 0 ? Avg(cpuMs).ToString("0.0") : "n/a", gpu = gpuMs.Count > 0 && Avg(gpuMs) > 0 ? Avg(gpuMs).ToString("0.0") : "n/a";
            string dc = drawCalls.Valid && counted > 0 ? (drawSum / counted).ToString("0") : "n/a";
            string sp = setPass.Valid && counted > 0 ? (setPassSum / counted).ToString("0") : "n/a";
            string tr = tris.Valid && counted > 0 ? (triSum / counted / 1000).ToString("0") + "k" : "n/a";
            string mem = totalMem.Valid ? (memPeak / 1048576.0).ToString("0") : "n/a";
            report.AppendLine($"| {label} | {g.preset} | {res} | {g.aa} | {g.shadows}/{g.shadowRes} | {avgFps:0.0} | {low1:0.0} | {cpu} | {gpu} | {dc} | {sp} | {tr} | {mem} | {gcs} | {over20} |");
            string line = $"{label}: {avgFps:0.0} fps avg, 1% low {low1:0.0}, {dc} draw calls, {over20} frames over 20 ms";
            Debug.Log("Benchmark " + line);
            game.Toast("Benchmark: " + line);
            label = null;
            drawCalls.Dispose(); setPass.Dispose(); tris.Dispose(); totalMem.Dispose(); gcMem.Dispose();
            if (queue != null) Next(); else Finish(false);
        }

        void Finish(bool early)
        {
            if (label != null && !early) EndSample();
            if (label != null) { drawCalls.Dispose(); setPass.Dispose(); tris.Dispose(); totalMem.Dispose(); gcMem.Dispose(); label = null; }
            if (report.Length > 0)
            {
                try
                {
                    string dir = Path.Combine(Application.persistentDataPath, "benchmarks");
                    Directory.CreateDirectory(dir);
                    string path = Path.Combine(dir, "bench_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".md");
                    File.WriteAllText(path, report.ToString());
                    LastReport = report.ToString();
                    Debug.Log("Benchmark report: " + path);
                    game.Toast("Benchmark report: " + path);
                }
                catch (Exception e) { Debug.LogWarning("Benchmark: could not write the report: " + e.Message); }
            }
            running = null;
            if (quitAfter && !Application.isEditor) Application.Quit();
            Destroy(this);
        }
    }
}
