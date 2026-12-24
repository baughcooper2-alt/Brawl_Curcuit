// Brawl Circuit > Check Fighter Models: loads each launch fighter's GLB with the game's own loader and checks it has
// the bones the runtime looks up by name (Move Lab reach, strikes, held props, hit reactions), stays skinned, and keeps
// to the triangle budget. Batch: -executeMethod BrawlCircuit.EditorTools.ModelCheck.Run (exit code 1 on a failure).
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.View;
using UnityEditor;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    public static class ModelCheck
    {
        static readonly string[] Fighters = { "darwin", "duddud", "kaiser", "grudge", "scourge" };
        static readonly string[] Needed =
        {
            "hips", "spine", "chest", "neck", "head",
            "upperarm.l", "lowerarm.l", "hand.l", "handslot.l", "upperarm.r", "lowerarm.r", "hand.r", "handslot.r",
            "upperleg.l", "lowerleg.l", "foot.l", "toes.l", "upperleg.r", "lowerleg.r", "foot.r", "toes.r",
        };
        const int TriangleBudget = 62000; // (bodies kept at half: lower, their loose fur clumps cracked apart; Scourge, the heaviest at 60.6k, for his suckers, fringe and rope)

        [MenuItem("Brawl Circuit/Check Fighter Models")]
        public static void Menu() => Check();

        public static void Run() => EditorApplication.Exit(Check() ? 0 : 1);

        static bool Check()
        {
            bool ok = true;
            foreach (var id in Fighters)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "models", id + ".glb");
                var asset = GlbLoader.Load(path, (tex, col) => new Material(Shader.Find("Standard")) { mainTexture = tex, color = col });
                if (asset == null) { Debug.LogError($"[ModelCheck] {id}: failed to load {path}"); ok = false; continue; }
                var go = asset.Instantiate(null);
                var names = new HashSet<string>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) names.Add(t.name);
                var missing = new List<string>();
                foreach (var n in Needed) if (!names.Contains(n)) missing.Add(n);
                int tris = 0, renderers = 0, unskinned = 0;
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    renderers++;
                    tris += smr.sharedMesh.triangles.Length / 3;
                    if (smr.sharedMesh.boneWeights.Length == 0) unskinned++;
                }
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) unskinned++;
                bool good = missing.Count == 0 && tris <= TriangleBudget && unskinned == 0 && renderers > 0;
                string line = $"[ModelCheck] {id}: {tris} triangles, {renderers} renderers, {names.Count} nodes"
                              + (missing.Count > 0 ? ", missing bones: " + string.Join(", ", missing) : "")
                              + (unskinned > 0 ? $", {unskinned} unskinned meshes" : "")
                              + (tris > TriangleBudget ? $", over the {TriangleBudget} triangle budget" : "");
                if (good) Debug.Log(line + " - OK"); else Debug.LogError(line);
                ok &= good;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(asset.template);
            }
            return ok;
        }
    }
}
