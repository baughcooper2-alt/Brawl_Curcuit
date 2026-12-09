// Brawl Circuit > Capture Hit Marks: plays the arena's capture list (Runtime/Arena/HitCapture.cs) and saves each hit's frames
// to <project>/Captures/HitMarks. Opens the Combat VFX Test Arena and enters Play first if it isn't playing.
using System.IO;
using BrawlCircuit.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class HitCaptureMenu
    {
        const string Pending = "bc.hitCapturePending";
        const string ArenaScene = "Assets/BrawlCircuit/Scenes/CombatVFX_TestArena.unity";

        [MenuItem("Brawl Circuit/Capture Hit Marks")]
        static void Capture()
        {
            if (!EditorApplication.isPlaying)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ArenaScene);
                SessionState.SetBool(Pending, true);
                EditorApplication.EnterPlaymode();
                return;
            }
            Begin();
        }

        static void Pump() => EditorApplication.QueuePlayerLoopUpdate();

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                {
                    SessionState.SetBool(Pending, false);
                    Begin();
                }
            };
        }

        static void Begin()
        {
            // the editor in the background still plays on (its throttling off for the capture)
            EditorApplication.QueuePlayerLoopUpdate();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "HitMarks"));
            var go = new GameObject("Hit capture");
            var cap = go.AddComponent<HitCapture>();
            cap.outDir = dir;
            EditorApplication.update += Pump;
            cap.done = d => { EditorApplication.update -= Pump; Debug.Log("[HitCapture] done: " + d); File.WriteAllText(Path.Combine(d, "DONE"), System.DateTime.Now.ToString("o")); };
            Directory.CreateDirectory(dir);
            File.Delete(Path.Combine(dir, "DONE"));
        }
    }
}
