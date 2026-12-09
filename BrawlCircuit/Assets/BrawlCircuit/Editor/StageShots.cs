// Stage shots: each stage built and lit as a match builds it (StageView, the sun, ambient, fog), rendered from the game's
// camera, no fighters. Saves <project>/Captures/StageShots/<id>_game.png (a 4-player framing, to check the look in engine)
// and, with -covers, the stage select picture StreamingAssets/backdrops/<id>_cover.png (the whole stage, wide).
//
//   Unity -batchmode -projectPath unity/BrawlCircuit -executeMethod BrawlCircuit.EditorTools.StageShots.Run
//         [-stages a,b,c] [-covers] -logFile -
// (not -nographics: it renders; no -quit: it quits itself once the shots are done). Also in the menu: Brawl Circuit > Stage Shots (every stage).
using System;
using System.IO;
using System.Linq;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class StageShots
    {
        static float Fov => CameraRig.Fov; // (the camera's field of view: CameraSettings, 38 by default)

        // (it runs in Play Mode, in an empty scene: the model loader keeps its templates with DontDestroyOnLoad)
        const string Pending = "bc.stageShotsPending";

        [MenuItem("Brawl Circuit/Stage Shots")]
        static void Menu() => Start("", false, false);

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            string only = "";
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-stages") only = args[i + 1];
            Start(only, args.Contains("-covers"), true);
        }

        static void Start(string only, bool covers, bool quit)
        {
            SessionState.SetString(Pending, only + "|" + (covers ? 1 : 0) + "|" + (quit ? 1 : 0));
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { SessionState.EraseString(Pending); return; }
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
                var parts = p.Split('|');
                bool quit = parts[2] == "1";
                int code = 0;
                try { Shoot(parts[0] == "" ? null : parts[0].Split(','), parts[1] == "1"); }
                catch (Exception e) { Debug.LogError("[StageShots] " + e); code = 1; }
                if (quit) EditorApplication.Exit(code);
                else EditorApplication.ExitPlaymode();
            };
        }

        static void Shoot(string[] only, bool covers)
        {
            string sa = Application.streamingAssetsPath;
            GameData.LoadFromDirectory(Path.Combine(sa, "data"));
            ModelLibrary.Load(sa);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "StageShots"));
            Directory.CreateDirectory(dir);

            // the match's lighting (GameLoop.SetupScene)
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.enabled = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.6f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 900;
            RenderSettings.fogEndDistance = 2000;
            var cam = new GameObject("Shot camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 1;
            var root = new GameObject("Shots").transform;
            try
            {
                foreach (var id in only ?? GameData.StageOrder.ToArray())
                {
                    var stage = GameData.Stage(id);
                    if (stage == null) { Debug.LogWarning("[StageShots] no stage " + id); continue; }
                    cam.farClipPlane = 3000;
                    cam.backgroundColor = Mats.Hex(stage.sky);
                    RenderSettings.fogColor = Mats.Hex(stage.fog);
                    var view = new StageView(root, stage, 16f / 9f);
                    try
                    {
                        // a 4-player match's framing: fighters spread over the middle of the floor
                        Frame(cam, 0, 30, 330, 120, 16f / 9f);
                        Settle(view, cam);
                        Save(cam, 1600, 900, Path.Combine(dir, id + "_game.png"));
                        if (covers)
                        {
                            // the stage select picture: the whole stage and a good look at what's round it
                            var b = stage.camera;
                            float w = (float)(b.right - b.left) * 0.8f;
                            Frame(cam, (float)(b.left + b.right) / 2, 92, w, 270, 2400f / 1155f); // (high: the place, a strip of the floor)
                            Settle(view, cam);
                            Save(cam, 2400, 1155, Path.Combine(sa, "backdrops", id + "_cover.png"));
                        }
                        Debug.Log("[StageShots] " + id);
                    }
                    catch (Exception e) { Debug.LogError("[StageShots] " + id + ": " + e); }
                    finally
                    {
                        view.Destroy();
                        for (int i = root.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root.gameObject);
                UnityEngine.Object.DestroyImmediate(cam.gameObject);
                UnityEngine.Object.DestroyImmediate(sun.gameObject);
            }
            Debug.Log("[StageShots] done: " + dir);
        }

        // The game camera (CameraRig) on a framing: centred on (x, y), fitting `width` by `height` of the fighters' plane.
        static void Frame(Camera cam, float x, float y, float width, float height, float aspect)
        {
            float tanH = Mathf.Tan(Fov * Mathf.Deg2Rad / 2);
            float dist = Mathf.Max(height / (2 * tanH), width / (2 * tanH * aspect));
            cam.aspect = aspect;
            cam.transform.position = new Vector3(x, y + dist * 0.12f, -dist);
            cam.transform.LookAt(new Vector3(x, y, 0));
        }

        // a few updates so the scenery's far clip, lights and drifting layers are set for this camera
        static void Settle(StageView view, Camera cam)
        {
            for (int i = 0; i < 6; i++) view.Update(2f + i / 30f, cam, null);
        }

        static void Save(Camera cam, int w, int h, string path)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 8;
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
