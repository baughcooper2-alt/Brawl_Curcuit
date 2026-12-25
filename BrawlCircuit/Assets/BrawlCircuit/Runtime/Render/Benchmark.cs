// =============================================================================
// Benchmark.cs - reproducible performance samples (docs/GRAPHICS.md "Performance testing").
//
// Two ways in:
//   * F9 during any match: samples the next 20 s of this match as it is (toast + a report file).
//   * the command line, in a build: `"Brawl Circuit.exe" -bcbench stages=arena_v2,canopy presets=High,Ultra fighters=2,4
//     seconds=15 chars=echo,kroakus,darwin,duddud` plays computer matches on their own, one per combination, with the frame rate uncapped (a capped one hides
//     how close to the limit it runs), writes one report and quits. Everything is optional (default: every stage, High, 4).
//     A preset can have options changed, to find what costs what: `presets=High,High:aa=Msaa2:ao=0`. A preset's hide=hud+set+fighters
//     leaves those out, for the same reason; marks=1 lists where the main thread's time goes (development build). size=1920x1080. A .csv beside the report holds every frame.
// Each sample: average FPS, 1% low (the slowest hundredth of the frames), CPU and GPU frame time (FrameTimingManager;
// ProjectSettings has frame timing stats on), draw calls / SetPass calls / triangles (the Render profiler counters, in
// development and release players alike), memory, garbage collections and the frames that took longer than a 60th of a second. Reports go to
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
using BrawlCircuit.Sim;

namespace BrawlCircuit.Render
{
    public class Benchmark : MonoBehaviour
    {
        public static string LastReport { get; private set; } = "";
        static Benchmark running;

        GameLoop game;
        readonly List<float> frames = new List<float>(4096);
        readonly List<double> cpuMs = new List<double>(), threadMs = new List<double>(), gpuMs = new List<double>();
        ProfilerRecorder drawCalls, setPass, tris, totalMem, gcMem, alloc;
        double allocSum;
        int hitches;
        // where the main thread's time goes (a development build only: a release one has no markers)
        class Mark { public string name; public ProfilerRecorder rec; public double sum; }
        readonly List<Mark> marks = new List<Mark>();
        static bool allMarks; // (marks=1: every timer the engine has on the main thread, the biggest listed: slows it down a little)
        double drawSum, setPassSum, triSum; long memPeak; int counted;
        int gcAt;
        float warmup, left;
        string label;
        readonly StringBuilder report = new StringBuilder(), notes = new StringBuilder(), marksReport = new StringBuilder();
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

        public static bool hideHud; // (hide=hud: GameLoop.OnGUI)
        static readonly HashSet<string> hide = new HashSet<string>();
        static readonly HashSet<Renderer> hidden = new HashSet<Renderer>();
        static int queued; // (queue=2: frames the graphics card may be behind)
        static int sizeW = 1920, sizeH = 1080;
        readonly StringBuilder csv = new StringBuilder("test,seconds,frame ms,main ms,render thread ms,gpu ms,draws,alloc KB\n");

        public static void FromCommandLine(GameLoop g)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bcbench");
            if (at < 0) return;
            string Opt(string key, string fallback)
            {
                for (int i = at + 1; i < args.Length; i++) if (args[i].StartsWith(key + "=", StringComparison.Ordinal)) return args[i].Substring(key.Length + 1);
                return fallback;
            }
            var b = g.gameObject.AddComponent<Benchmark>();
            b.game = g;
            b.quitAfter = true;
            b.sampleSeconds = float.TryParse(Opt("seconds", "15"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sec) ? Mathf.Clamp(sec, 3, 300) : 15;
            allMarks = Opt("marks", "0") == "1";
            b.ahead = Opt("load", "") == "ahead"; // (load=ahead: from the menu, read ahead as behind the VS screen)
            b.stems = Opt("stems", "0") == "1"; // (stems=1 with sounds=: each layer of the mix on its own for a while, the limiter off)
            b.tap = SoundTap.On(Opt("sounds", "")); // (silent, always; sounds=<file.wav>: the match's mix written there)
            var size = Opt("size", "1920x1080").Split('x');
            if (size.Length == 2 && int.TryParse(size[0], out int sw) && int.TryParse(size[1], out int sh)) { sizeW = sw; sizeH = sh; }
            Application.runInBackground = true; // (a window behind another still runs flat out)
            b.queue = new Queue<(string, Action)>();
            var roster = new List<string>(Opt("chars", string.Join(",", GameData.CharacterOrder)).Split(','));
            var game0 = g;
            // (one match per stage and number of fighters, the presets changed as it goes: the same fight, so they compare)
            string playing = null;
            foreach (var count in Opt("fighters", "4").Split(','))
                foreach (var stage in Opt("stages", string.Join(",", GameData.StageOrder)).Split(','))
                    foreach (var preset in Opt("presets", "High").Split(','))
                    {
                        int n = Mathf.Clamp(int.TryParse(count, out var c) ? c : 4, 1, 4);
                        b.queue.Enqueue(($"{stage} {n}P {preset}", () =>
                        {
                            Gfx.Set(Settings(preset), false);
                            if (playing == stage + n && game0.mode == GameLoop.Mode.Match && game0.world.phase == "playing") return;
                            playing = stage + n;
                            g.training = false; g.devMode = false; g.teamBattle = false; g.platforms = false;
                            g.stageId = stage;
                            g.players.Clear();
                            for (int i = 0; i < n; i++) g.players.Add(new PlayerSetup { charId = roster[i % roster.Count], control = "cpu", cpuLevel = 9 });
                            if (!b.ahead) g.StartMatch(); // (else ReadAheadThenStart does, as the menus do)
                        }));
                    }
            b.StartCoroutine(b.WhenReady());
        }

        // (as a player's first match is: after the menus, the code warm-up behind it)
        System.Collections.IEnumerator WhenReady()
        {
            while (!CodeWarmup.done) yield return null;
            Next();
        }
        float sampleSeconds = 30;

        // "High", or "High:aa=Msaa2:shadows=Off": a preset with options changed.
        static GfxSettings Settings(string text)
        {
            var parts = text.Split(':');
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear(); hide.Clear(); hideHud = false; queued = 0; CpuAwake.off = false;
            foreach (var (m, name, was) in tweaked) if (m != null) SetOn(m, name, was);
            tweaked.Clear(); tweaks.Clear(); tweakedMats.Clear();
            var s = GfxSettings.Preset((GfxPreset)Enum.Parse(typeof(GfxPreset), parts[0], true));
            s.vsync = false; s.fpsCap = 0; // (High:vsync=1:display=Fullscreen: as it's played)
            s.display = DisplayMode.Windowed; s.resW = sizeW; s.resH = sizeH;
            for (int i = 1; i < parts.Length; i++)
            {
                var kv = parts[i].Split('=');
                if (kv[0] == "hide") { foreach (var h in kv[1].Split('+')) hide.Add(h); hideHud = hide.Contains("hud"); continue; }
                if (kv[0].StartsWith("set.") || kv[0].StartsWith("fighter.")) { tweaks.Add((kv[0][0] == 's', kv[0].Substring(kv[0].IndexOf('.') + 1), float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture))); continue; }
                if (kv[0] == "queue") { queued = int.Parse(kv[1]); continue; }
                if (kv[0] == "awake") { CpuAwake.off = kv[1] == "0"; continue; } // (awake=0: without CpuAwake)
                var f = typeof(GfxSettings).GetField(kv[0]);
                if (f == null || kv.Length != 2) { Debug.LogWarning("Benchmark: no graphics option " + parts[i]); continue; }
                f.SetValue(s, f.FieldType.IsEnum ? Enum.Parse(f.FieldType, kv[1], true) : f.FieldType == typeof(bool) ? kv[1] == "1"
                    : Convert.ChangeType(kv[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
            }
            return s;
        }

        // set._Cull=2, fighter._Outline=0: a shader property of theirs changed; set.pass-ShadowCaster=0: one of its passes off.
        static readonly List<(bool set, string name, float v)> tweaks = new List<(bool, string, float)>();
        static readonly List<(Material m, string name, float was)> tweaked = new List<(Material, string, float)>();
        static readonly HashSet<Material> tweakedMats = new HashSet<Material>();

        static void SetOn(Material m, string name, float v)
        {
            if (name.StartsWith("pass-")) m.SetShaderPassEnabled(name.Substring(5), v > 0.5f);
            else if (name == "aniso") { foreach (var id in m.GetTexturePropertyNameIDs()) if (m.GetTexture(id) is Texture t && t != null) t.anisoLevel = (int)v; }
            else m.SetFloat(name, v);
        }

        static void Tweak()
        {
            if (tweaks.Count == 0) return;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !tweakedMats.Add(m)) continue;
                    bool set = m.shader.name.Contains("Scenery");
                    foreach (var (onSet, name, v) in tweaks)
                    {
                        if (set != onSet || (!set && !m.shader.name.Contains("Toon"))) continue;
                        tweaked.Add((m, name, name.StartsWith("pass-") ? (m.GetShaderPassEnabled(name.Substring(5)) ? 1 : 0) : name == "aniso" ? 4 : m.GetFloat(name)));
                        SetOn(m, name, v);
                    }
                }
        }

        // hide=set / fighters: their renderers off (every frame: the game turns some back on)
        static void HideParts()
        {
            if (!hide.Contains("set") && !hide.Contains("fighters")) return;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (m == null) continue;
                bool set = m.shader.name.Contains("Scenery");
                if (set ? hide.Contains("set") : hide.Contains("fighters") && r is SkinnedMeshRenderer) { if (r.enabled) hidden.Add(r); r.enabled = false; }
            }
        }

        void Next()
        {
            if (queue == null || queue.Count == 0) { Finish(false); return; }
            var (l, setup) = queue.Dequeue();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            setup();
            if (ahead) { StartCoroutine(ReadAheadThenStart(l)); return; }
            notes.AppendLine($"- {l}: set up in {clock.ElapsedMilliseconds} ms");
            Begin(l, 1.5f, sampleSeconds); // (of the match itself, after the countdown)
        }

        bool ahead;
        SoundTap tap;
        bool stems;
        int stem = -1;
        static readonly (string name, float music, float sfx, float hit, float voice, float crowd)[] StemList =
        {
            ("all", 1, 1, 1, 1, 1), ("music", 1, 0, 0, 0, 0), ("effects", 0, 1, 0, 0, 0), ("effects+hits", 0, 1, 1, 0, 0), ("effects+voices", 0, 1, 0, 1, 0), ("effects+crowd", 0, 1, 0, 0, 1),
        };

        // The match's sound taken apart: a stretch of everything, then of each layer.
        void Stems()
        {
            int i = Mathf.Clamp((int)((sampleSeconds - left) / sampleSeconds * StemList.Length), 0, StemList.Length - 1);
            if (i == stem) return;
            stem = i;
            var s = StemList[i];
            game.musicVolume = s.music; game.sfxVolume = s.sfx; game.hitVolume = s.hit; game.voiceVolume = s.voice; game.crowdVolume = s.crowd;
            game.ApplySound(false);
            Feel.CombatFeel.AudioTuning.limiter = false;
            if (tap != null) { tap.scale = 0.25f; tap.Mark(s.name); }
        }

        System.Collections.IEnumerator ReadAheadThenStart(string l)
        {
            if (game.mode == GameLoop.Mode.Match) game.QuitToMenu();
            for (int i = 0; i < 30; i++) yield return null;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            game.ReadAhead();
            float worst = 0; int over = 0, frames = 0;
            while (game.ReadingAhead)
            {
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000;
                worst = Mathf.Max(worst, ms); frames++;
                if (ms > 33) over++;
            }
            long read = clock.ElapsedMilliseconds;
            clock.Restart();
            game.StartMatch();
            notes.AppendLine($"- {l}: read ahead in {read} ms ({frames} frames, the worst {worst:0} ms, {over} over 33 ms), then set up in {clock.ElapsedMilliseconds} ms");
            Begin(l, 1.5f, sampleSeconds);
        }

        void Begin(string what, float warmupSeconds, float seconds)
        {
            tap?.Begin();
            running = this;
            label = what;
            warmup = warmupSeconds;
            left = seconds;
            frames.Clear(); cpuMs.Clear(); threadMs.Clear(); gpuMs.Clear();
            allocSum = 0;
            alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var handles = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var h in handles)
            {
                var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || !(allMarks || d.Name.StartsWith("BC."))) continue;
                marks.Add(new Mark { name = d.Name, rec = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame
                    | ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.CollectOnlyOnCurrentThread) });
            }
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
            HideParts();
            if (warmup > 0) Tweak();
            if (queued > 0) QualitySettings.maxQueuedFrames = queued;
            if (queue != null && game.InEntrance) game.SkipEntrances();
            if (warmup > 0) { if (queue == null || (!game.InEntrance && game.world != null && game.world.phase == "playing")) warmup -= dt; return; }
            if (stems) Stems();
            frames.Add(dt);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                cpuMs.Add(timings[0].cpuMainThreadFrameTime - timings[0].cpuMainThreadPresentWaitTime); // (its work, not its waiting)
                threadMs.Add(timings[0].cpuRenderThreadFrameTime);
                gpuMs.Add(timings[0].gpuFrameTime);
            }
            if (alloc.Valid) allocSum += alloc.LastValue;
            foreach (var m in marks) if (m.rec.Valid) m.sum += m.rec.LastValue / 1e6;
            // a hitch: what took the time (the longest timers of that frame), and what was happening
            if (allMarks && dt > (QualitySettings.vSyncCount > 0 ? 0.02f : 1 / 60f) && hitches < 60)
            {
                hitches++;
                var top = new List<(string n, double ms)>();
                foreach (var m in marks) if (m.rec.Valid && m.rec.LastValue > 1_000_000) top.Add((m.name, m.rec.LastValue / 1e6));
                top.Sort((x, y) => y.ms.CompareTo(x.ms));
                var doing = "";
                foreach (var f in game.world.fighters) doing += $"{f.charId} {f.state}/{f.move} ";
                notes.Append($"- HITCH {label} {dt * 1000:0} ms, {(alloc.Valid ? alloc.LastValue / 1024 : 0)} KB, {doing}[{string.Join(" ", System.Linq.Enumerable.Select(game.world.events, e => e.type + (e.id != null ? ":" + e.id : "") + (e.move != null ? ":" + e.move : "")))}]: ");
                for (int i = 0; i < Math.Min(14, top.Count); i++) notes.Append($"{top[i].n} {top[i].ms:0.0} · ");
                notes.AppendLine();
            }
            if (queue != null)
                csv.AppendLine(FormattableString.Invariant($"{label},{Time.unscaledTime:0.000},{dt * 1000:0.00},{timings[0].cpuMainThreadFrameTime:0.00},{timings[0].cpuRenderThreadFrameTime:0.00},{timings[0].gpuFrameTime:0.00},{(drawCalls.Valid ? drawCalls.LastValue : 0)},{(alloc.Valid ? alloc.LastValue / 1024 : 0)}"));
            if (drawCalls.Valid) drawSum += drawCalls.LastValue;
            if (setPass.Valid) setPassSum += setPass.LastValue;
            if (tris.Valid) triSum += tris.LastValue;
            if (totalMem.Valid) memPeak = Math.Max(memPeak, totalMem.LastValue);
            counted++;
            left -= dt;
            if (left <= 0) EndSample();
        }

        static double Avg(List<double> xs) { if (xs.Count == 0) return 0; double s = 0; foreach (var x in xs) s += x; return s / xs.Count; }

        static double Pct(List<double> xs, double p) { if (xs.Count == 0) return 0; var s = new List<double>(xs); s.Sort(); return s[Math.Min(s.Count - 1, (int)(s.Count * p))]; }

        void StopRecording()
        {
            drawCalls.Dispose(); setPass.Dispose(); tris.Dispose(); totalMem.Dispose(); gcMem.Dispose(); alloc.Dispose();
            foreach (var m in marks) m.rec.Dispose();
            marks.Clear();
        }

        void EndSample()
        {
            int n = frames.Count;
            var sorted = new List<float>(frames);
            sorted.Sort();
            float total = 0; foreach (var f in frames) total += f;
            float avgFps = n > 0 ? n / total : 0;
            float worst1 = n > 0 ? sorted[Mathf.Clamp(Mathf.FloorToInt(n * 0.99f), 0, n - 1)] : 0; // the 99th percentile frame time
            float low1 = worst1 > 0 ? 1 / worst1 : 0;
            int over = 0; float limit = QualitySettings.vSyncCount > 0 ? 0.02f : 1 / 60f; foreach (var f in frames) if (f > limit) over++; // (with vsync every frame reads 16.6 or 16.7: a late one is 33)
            float worst = n > 0 ? sorted[n - 1] * 1000 : 0;
            int gcs = GC.CollectionCount(0) - gcAt;
            var g = Gfx.Current;
            string res = Screen.width + "x" + Screen.height;
            if (report.Length == 0)
            {
                report.AppendLine("# Brawl Circuit benchmark " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                report.AppendLine();
                report.AppendLine($"{SystemInfo.deviceModel} · {SystemInfo.processorType} · {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) · Unity {Application.unityVersion} · {(Debug.isDebugBuild ? "development" : "release")} build");
                report.AppendLine();
                report.AppendLine("| test | preset | resolution | AA | shadows | avg FPS | 1% low FPS | worst frame ms | main thread ms (99%) | render thread ms (99%) | GPU ms (99%) | draw calls | SetPass | triangles | memory MB | GCs | alloc KB a frame | frames under 60 FPS |");
                report.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            }
            string T(List<double> xs) => xs.Count > 0 && Avg(xs) > 0 ? $"{Avg(xs):0.0} ({Pct(xs, 0.99):0.0})" : "n/a";
            string dc = drawCalls.Valid && counted > 0 ? (drawSum / counted).ToString("0") : "n/a";
            string sp = setPass.Valid && counted > 0 ? (setPassSum / counted).ToString("0") : "n/a";
            string tr = tris.Valid && counted > 0 ? (triSum / counted / 1000).ToString("0") + "k" : "n/a";
            string mem = totalMem.Valid ? (memPeak / 1048576.0).ToString("0") : "n/a";
            report.AppendLine($"| {label} | {g.preset} | {res} | {g.aa} | {g.shadows}/{g.shadowRes} | {avgFps:0.0} | {low1:0.0} | {worst:0.0} | {T(cpuMs)} | {T(threadMs)} | {T(gpuMs)} | {dc} | {sp} | {tr} | {mem} | {gcs} | {(counted > 0 ? allocSum / counted / 1024 : 0):0.0} | {over} of {n} |");
            marks.Sort((x, y) => y.sum.CompareTo(x.sum));
            foreach (var m in marks) if (counted > 0 && m.sum / counted >= 0.05) marksReport.Append($"{m.name} {m.sum / counted:0.00} · ");
            if (marksReport.Length > 0) { notes.AppendLine($"- {label}, ms a frame: {marksReport}"); marksReport.Clear(); }
            string line = $"{label}: {avgFps:0.0} fps avg, 1% low {low1:0.0}, GPU {T(gpuMs)} ms, main thread {T(cpuMs)} ms, {over} of {n} frames under 60 FPS";
            Debug.Log("Benchmark " + line);
            game.Toast("Benchmark: " + line);
            label = null;
            StopRecording();
            if (queue != null) Next(); else Finish(false);
        }

        void Finish(bool early)
        {
            tap?.Save();
            if (label != null && !early) EndSample();
            if (label != null) { StopRecording(); label = null; }
            if (report.Length > 0)
            {
                try
                {
                    string dir = Path.Combine(Application.persistentDataPath, "benchmarks");
                    Directory.CreateDirectory(dir);
                    string path = Path.Combine(dir, "bench_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".md");
                    if (notes.Length > 0) report.AppendLine().Append(notes);
                    File.WriteAllText(path, report.ToString());
                    if (quitAfter) File.WriteAllText(Path.ChangeExtension(path, ".csv"), csv.ToString());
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
