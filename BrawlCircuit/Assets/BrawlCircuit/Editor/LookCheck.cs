// Look check: the stage look (lighting, shadows, fog, bloom, grade) seen as a match sees it, with fighters on the stage,
// and what it costs. Brawl Circuit > Look Check opens Main, enters Play Mode and, for each stage in turn, starts a
// training match (Darwin and Koko standing as dummies), lets the entrances settle, renders the match camera at 1920x1080
// through its post stack, times 60 back-to-back renders of it (GPU-synced) and samples the frame time for a few seconds,
// once at the High preset and once at Ultra (the player's own settings and saved match setup are put back afterwards).
// It saves, under <project>/Captures/LookCheck/:
//   <tag>_<preset>_<stage>.png   the picture
//   <tag>_report.md              render cost and frame time per preset and stage
// <tag> is "look" plus the time, or what Captures/LookCheck/tag.txt says. Editor play mode carries the editor's own
// overhead, so read its numbers against each other (before / after on the same machine), not as the shipped player's.
//   Unity -projectPath BrawlCircuit -executeMethod BrawlCircuit.EditorTools.LookCheck.Run [-stages a,b] [-tag name] [-presets High,Medium]
//   (-presets: only those, with a short frame-time sample: a quick look)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BrawlCircuit.Render;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class LookCheck
    {
        const string Pending = "bc.lookCheckPending";
        const float Settle = 7f;
        static float Sample = 6f; // (0.5 with -presets)
        // (canopy: a stage with no look profile, the check that it renders as it did; arena: the Arena V2 material remaster)
        static readonly string[] DefaultStages = { "proving", "framelab", "arena", "canopy" };
        static GfxPreset[] Presets = { GfxPreset.High, GfxPreset.Ultra };
        static readonly string[] SetupKeys = { "bc.setup", "bc.mode", "bc.stageFilter", "bc.randomOff" };
        static readonly string[] SetupIntKeys = { "bc.platforms", "bc.stageBf" };

        [MenuItem("Brawl Circuit/Look Check")]
        static void Menu() => Start(DefaultStages, null, false);

        // Arena V2's test build in both forms (a stage id with ":flat": its platforms taken away)
        [MenuItem("Brawl Circuit/Look Check (Arena V2)")]
        static void MenuArenaV2() => Start(new[] { "arena_v2", "arena_v2:flat", "arena" }, null, false);

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            string[] only = DefaultStages; string tag = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-stages") only = args[i + 1].Split(',');
                if (args[i] == "-tag") tag = args[i + 1];
            }
            Start(only, tag, Application.isBatchMode);
        }

        // (read as play starts: entering Play Mode reloads the scripts and forgets anything set before it)
        static void ReadPresets()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-presets")
                {
                    Presets = args[i + 1].Split(',').Select(p => (GfxPreset)Enum.Parse(typeof(GfxPreset), p, true)).ToArray();
                    Sample = 0.5f;
                }
        }

        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "LookCheck"));

        static void Start(string[] stages, string tag, bool quit)
        {
            Directory.CreateDirectory(Dir);
            if (tag == null)
            {
                string tf = Path.Combine(Dir, "tag.txt");
                tag = File.Exists(tf) ? File.ReadAllText(tf).Trim() : "";
                if (tag == "") tag = "look_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            }
            SessionState.SetString(Pending, string.Join(",", stages) + "|" + tag + "|" + (quit ? 1 : 0));
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { SessionState.EraseString(Pending); return; }
            EditorSceneManager.OpenScene("Assets/BrawlCircuit/Scenes/Main.unity", OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                string p = SessionState.GetString(Pending, "");
                if (s != PlayModeStateChange.EnteredPlayMode || p == "") return;
                SessionState.EraseString(Pending);
                var parts = p.Split('|');
                ReadPresets();
                Application.runInBackground = true; // (the editor in the background still steps the game at full rate)
                var go = new GameObject("[LookCheck]");
                go.AddComponent<Driver>().runner = new Runner(parts[0].Split(','), parts[1], parts[2] == "1");
            };
        }

        // steps the runner in the player loop (EditorApplication.update is throttled when the editor isn't focused)
        class Driver : MonoBehaviour
        {
            public Runner runner;
            bool begun;
            void Update() { if (!begun) { begun = true; runner.Begin(); } runner.Tick(); }
        }

        class Runner
        {
            readonly Queue<(GfxPreset preset, string stage)> runs = new Queue<(GfxPreset, string)>();
            readonly Dictionary<string, string> savedStr = new Dictionary<string, string>();
            readonly Dictionary<string, int> savedInt = new Dictionary<string, int>();
            GfxSettings gfxWas;
            GfxPreset preset;
            readonly string tag;
            readonly bool quit;
            readonly StringBuilder report = new StringBuilder();
            readonly List<float> frames = new List<float>();
            const int Renders = 60;
            double renderMs;
            GameLoop game;
            string stage;
            double phaseAt;
            int phase; // 0 waiting for the game, 1 settling, 2 sampling
            float bootWait = 2;

            public Runner(string[] s, string tag, bool quit)
            {
                foreach (var p in Presets) foreach (var st in s) runs.Enqueue((p, st));
                this.tag = tag; this.quit = quit;
            }

            public void Begin()
            {
                // the player's match setup (StartMatch saves its own) and graphics settings, put back in Done
                foreach (var k in SetupKeys) if (PlayerPrefs.HasKey(k)) savedStr[k] = PlayerPrefs.GetString(k);
                foreach (var k in SetupIntKeys) if (PlayerPrefs.HasKey(k)) savedInt[k] = PlayerPrefs.GetInt(k);
                gfxWas = Gfx.Current;
                report.AppendLine("# Look check " + tag + " (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")");
                report.AppendLine();
                report.AppendLine($"{SystemInfo.processorType} · {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) · Unity {Application.unityVersion} · editor play mode, Game view {Screen.width}x{Screen.height}");
                report.AppendLine();
                report.AppendLine("Render cost: the match camera rendered " + Renders + " times at 1920x1080 through its post stack, GPU-synced (wall time / renders): the camera's own CPU + GPU cost, free of the editor's overhead. Frame: the play-mode frame time (editor overhead included).");
                report.AppendLine();
                report.AppendLine("| preset | stage | render cost ms | frames | avg frame ms | 99th pct frame ms |");
                report.AppendLine("|---|---|---|---|---|---|");
            }

            public void Tick()
            {
                try { Step(); }
                catch (Exception e) { Debug.LogError("[LookCheck] " + e); Done(1); }
            }

            void Step()
            {
                if (finished) return;
                double now = Time.realtimeSinceStartupAsDouble;
                if (phase == 0)
                {
                    if (game == null) game = UnityEngine.Object.FindAnyObjectByType<GameLoop>();
                    if (game == null || Gfx.cam == null) return;
                    bootWait -= Time.unscaledDeltaTime;
                    if (bootWait > 0) return;
                    Next();
                    return;
                }
                if (phase == 1)
                {
                    if (now - phaseAt < Settle) return;
                    Shot();
                    renderMs = RenderCost();
                    frames.Clear();
                    phase = 2; phaseAt = now;
                    return;
                }
                if (phase == 2)
                {
                    frames.Add(Time.unscaledDeltaTime);
                    if (now - phaseAt < Sample) return;
                    Row();
                    Next();
                }
            }

            void Next()
            {
                if (runs.Count == 0) { Done(0); return; }
                (preset, stage) = runs.Dequeue();
                Gfx.Set(GfxSettings.Preset(preset), false);
                game.training = true; game.devMode = false; game.teamBattle = false;
                string sid = stage.Split(':')[0];
                game.stageId = sid;
                game.stageLayout = stage.Contains(":") ? Sim.StageLayouts.Clean(stage.Split(':')[1]) : "";
                game.platforms = false;
                game.players.Clear();
                game.players.Add(new PlayerSetup { charId = "darwin", control = "cpu", cpuLevel = 0 });
                game.players.Add(new PlayerSetup { charId = "duddud", control = "cpu", cpuLevel = 0 });
                game.StartMatch();
                phase = 1; phaseAt = Time.realtimeSinceStartupAsDouble;
            }

            void Shot()
            {
                Capture("");
                // and the match camera at its widest (fighters out at the edges: ~380 back), the set's edges in view
                var t = Gfx.cam.transform;
                var keep = t.position;
                t.position = new Vector3(0, 45, 0) + t.rotation * new Vector3(0, 0, -380);
                Capture("_wide");
                t.position = keep;
            }

            void Capture(string suffix)
            {
                var cam = Gfx.cam;
                const int w = 1920, h = 1080;
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
                var prev = RenderTexture.active;
                var was = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = was;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                string path = Path.Combine(Dir, tag + "_" + preset.ToString().ToLowerInvariant() + "_" + stage.Replace(':', '_') + suffix + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[LookCheck] " + path);
            }

            // the camera rendered back to back into a 1080p target, then waited on the GPU: ms per render
            double RenderCost()
            {
                var cam = Gfx.cam;
                var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
                var was = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render(); // (warm)
                UnityEngine.Rendering.AsyncGPUReadback.Request(rt).WaitForCompletion();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int k = 0; k < Renders; k++) cam.Render();
                UnityEngine.Rendering.AsyncGPUReadback.Request(rt).WaitForCompletion();
                sw.Stop();
                cam.targetTexture = was;
                RenderTexture.ReleaseTemporary(rt);
                return sw.Elapsed.TotalMilliseconds / Renders;
            }

            void Row()
            {
                int n = frames.Count;
                if (n == 0) { report.AppendLine($"| {preset} | {stage} | {renderMs:0.00} | 0 | | |"); return; }
                var sorted = frames.OrderBy(f => f).ToList();
                float avg = frames.Average();
                float p99 = sorted[Mathf.Clamp(Mathf.FloorToInt(n * 0.99f), 0, n - 1)];
                report.AppendLine($"| {preset} | {stage} | {renderMs:0.00} | {n} | {avg * 1000:0.00} | {p99 * 1000:0.00} |");
                Debug.Log($"[LookCheck] {preset} {stage}: render {renderMs:0.00} ms, frame {avg * 1000:0.00} ms avg, 99th {p99 * 1000:0.00} ms");
            }

            bool finished;
            void Done(int code)
            {
                if (finished) return;
                finished = true;
                try
                {
                    foreach (var kv in savedStr) PlayerPrefs.SetString(kv.Key, kv.Value);
                    foreach (var kv in savedInt) PlayerPrefs.SetInt(kv.Key, kv.Value);
                    PlayerPrefs.Save();
                    if (gfxWas != null) Gfx.Set(gfxWas, false);
                }
                catch (Exception e) { Debug.LogError("[LookCheck] restoring settings: " + e.Message); }
                try
                {
                    string path = Path.Combine(Dir, tag + "_report.md");
                    File.WriteAllText(path, report.ToString());
                    Debug.Log("[LookCheck] done: " + path);
                }
                catch (Exception e) { Debug.LogError("[LookCheck] report: " + e.Message); }
                if (quit) EditorApplication.Exit(code);
                else if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            }
        }
    }
}
