// =============================================================================
// ReadyPictures.cs - as the game is built, the stages' pictures are squeezed into the graphics card's format and put beside
// the game's data (StreamingAssets/ready), so a player's first match on a stage loads as fast as the next (PictureStore.cs).
// Nothing is added to the project itself: in the editor the same files are made the first time a stage is played.
// =============================================================================
using System.IO;
using BrawlCircuit.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    class ReadyPictures : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneLinux64) return;
            string exe = report.summary.outputPath;
            string data = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data", "StreamingAssets");
            if (!Directory.Exists(data)) { Debug.LogWarning("[ready pictures] no StreamingAssets in the build: " + data); return; }
            Make(Path.Combine(data, "ready"));
        }

        // Every model whose stage asks for squeezed pictures.
        static void Make(string into)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string stages = Path.Combine(Application.streamingAssetsPath, "data", "stages"), menu = Path.Combine(Application.streamingAssetsPath, "data", "menu_arena.json");
            var files = new System.Collections.Generic.List<string>(Directory.GetFiles(stages, "*.json")) { menu };
            var done = new System.Collections.Generic.HashSet<string>();
            long bytes = 0;
            void One(string model)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "models", model.Contains("/") ? "" : "stages", model + ".glb");
                if (!done.Add(path) || !File.Exists(path)) return;
                try { bytes += PictureStore.Make(path, into); }
                catch (System.Exception e) { Debug.LogWarning("[ready pictures] " + model + ": " + e.Message); }
            }
            foreach (var f in files)
            {
                var stage = Sim.Json.Parse(File.ReadAllText(f));
                var cfg = Sim.Json.Obj(stage, "scenery");
                if (cfg == null || !Sim.Json.Bool(cfg, "compressTextures")) continue;
                if (Sim.Json.Str(cfg, "model") is string m) One(m);
                if (f == menu) // (what stands in the menus' arena: its rooms, podiums and passage)
                    foreach (var g in Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "models", "menu"), "*.glb")) if (!Path.GetFileName(g).StartsWith("BC_")) One("menu/" + Path.GetFileNameWithoutExtension(g)); // (BC_: an older set, not shown)
            }
            Debug.Log("[ready pictures] " + done.Count + " models, " + (bytes >> 20) + " MB in " + clock.ElapsedMilliseconds + " ms");
        }
    }
}
