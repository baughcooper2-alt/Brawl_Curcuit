// Which of a stage set's materials never show their back: drawing those one-sided (Cull Back) costs the graphics card a
// good deal less and looks the same. Each stage is built and lit as in a match and seen from a match's framings and from
// odd angles; a material whose picture stays the same without its backs, in every one of them, is listed.
//
//   Unity -projectPath BrawlCircuit -executeMethod BrawlCircuit.EditorTools.OneSided.Run [-stages a,b,c]
// (it renders: no -nographics). Writes <project>/Captures/OneSided.txt, a line a stage: the list to put in that stage's
// "scenery": {"oneSided": [...]} (data/stages/*.json, read by SceneryStage.Dress). Run it again after rebuilding a set.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class OneSided
    {
        const string Pending = "bc.oneSidedPending";
        const int W = 960, H = 540;

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            string only = "*";
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-stages") only = args[i + 1];
            SessionState.SetString(Pending, only);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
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
                int code = 0;
                try { Go(p == "*" ? null : p.Split(',')); }
                catch (Exception e) { Debug.LogError("[LookCheck] " + e); code = 1; }
                EditorApplication.Exit(code);
            };
        }

        // where it is looked at from: the middle of the picture, how much of the fighters' plane it takes in, turned (yaw, pitch)
        static readonly (float x, float y, float w, float yaw, float pitch)[] Views =
        {
            (0, 30, 330, 0, 0), (0, 40, 560, 0, 0), (-90, 25, 170, 0, 0), (90, 25, 170, 0, 0), (0, 70, 200, 0, 0), (0, 10, 130, 0, 0),
            (-130, 60, 420, 0, 0), (130, 60, 420, 0, 0), (0, -40, 380, 0, 0), (0, 120, 420, 0, 0),
            (0, 30, 300, 38, 0), (0, 30, 300, -38, 0), (0, 25, 260, 0, -22), (0, 30, 320, 0, 28), (40, 15, 120, -25, 10), (-40, 15, 120, 25, -12),
        };

        static void Go(string[] only)
        {
            string sa = Application.streamingAssetsPath;
            GameData.LoadFromDirectory(Path.Combine(sa, "data"));
            ModelLibrary.Load(sa);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.6f);
            var cam = new GameObject("Shot camera").AddComponent<Camera>();
            cam.fieldOfView = CameraRig.Fov;
            cam.nearClipPlane = 1;
            cam.farClipPlane = 3000;
            var root = new GameObject("Shots").transform;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var lines = new List<string>();
            foreach (var id in only ?? GameData.StageOrder.ToArray())
            {
                var stage = GameData.Stage(id);
                var view = new StageView(root, stage, 16f / 9f);
                for (int i = 0; i < 6; i++) view.Update(2f + i / 30f, cam, null);
                var mats = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                    .Where(m => m != null && m.shader.name == "BrawlCircuit/SceneryLit" && m.GetFloat("_Cull") == 0).Distinct()
                    .GroupBy(m => m.name.Replace(" (Instance)", "")).ToDictionary(g => g.Key, g => g.ToArray());
                var worst = mats.Keys.ToDictionary(k => k, k => 0);
                foreach (var v in Views)
                {
                    float dist = v.w / (2 * Mathf.Tan(CameraRig.Fov * Mathf.Deg2Rad / 2) * 16f / 9f);
                    var at = new Vector3(v.x, v.y, 0);
                    cam.aspect = 16f / 9f;
                    cam.transform.position = at + Quaternion.Euler(v.pitch, v.yaw, 0) * new Vector3(0, dist * 0.12f, -dist);
                    cam.transform.LookAt(at);
                    var was = Shot(cam, rt, tex);
                    foreach (var kv in mats)
                    {
                        foreach (var m in kv.Value) m.SetFloat("_Cull", 2);
                        var now = Shot(cam, rt, tex);
                        foreach (var m in kv.Value) m.SetFloat("_Cull", 0);
                        int n = 0;
                        for (int i = 0; i < was.Length; i++)
                            if (Math.Abs(was[i].r - now[i].r) > 12 || Math.Abs(was[i].g - now[i].g) > 12 || Math.Abs(was[i].b - now[i].b) > 12) n++;
                        worst[kv.Key] = Math.Max(worst[kv.Key], n);
                    }
                }
                lines.Add(id + " \"oneSided\": [" + string.Join(", ", worst.Where(k => k.Value <= 12).Select(k => "\"" + k.Key + "\"")) + "]");
                lines.Add("    kept: " + string.Join(", ", worst.Where(k => k.Value > 12).Select(k => k.Key + " " + k.Value)));
                Debug.Log("[LookCheck] one-sided " + id);
                view.Destroy();
                for (int i = root.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
            }
            string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "OneSided.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, lines);
        }

        static Color32[] Shot(Camera cam, RenderTexture rt, Texture2D tex)
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            return tex.GetPixels32();
        }
    }
}
