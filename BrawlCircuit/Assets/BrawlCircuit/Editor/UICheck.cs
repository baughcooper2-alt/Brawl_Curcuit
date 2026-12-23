// =============================================================================
// UICheck.cs - Brawl Circuit > UI Check (Ready Up): plays the game, opens the fighter select, picks and readies both seats
// (solo, then versus) and saves a Game view screenshot of each READY TO BRAWL screen to Captures/UICheck. A look at the
// ready-up layout without driving the menus by hand.
// =============================================================================
using System;
using BrawlCircuit.Sim;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    public static class UICheck
    {
        const string Pending = "BrawlCircuit.UICheck.pending";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "UICheck"));

        [MenuItem("Brawl Circuit/UI Check (Ready Up)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[UICheck] stop play mode first"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Pending, "1");
            EditorSceneManager.OpenScene("Assets/BrawlCircuit/Scenes/Main.unity", OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode || SessionState.GetString(Pending, "") == "") return;
                SessionState.EraseString(Pending);
                Application.runInBackground = true;
                new GameObject("[UICheck]").AddComponent<Driver>();
            };
        }

        class Driver : MonoBehaviour
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            float t0 = -1;
            int step;
            object ui;

            void Update()
            {
                try { Step(); }
                catch (Exception e) { Debug.LogError("[UICheck] " + e); EditorApplication.ExitPlaymode(); }
            }

            object Field(object o, string n) => o.GetType().GetField(n, Any).GetValue(o);

            void Step()
            {
                if (t0 < 0) t0 = Time.realtimeSinceStartup;
                float t = Time.realtimeSinceStartup - t0;
                if (step == 0 && t > 3)
                {
                    var game = FindAnyObjectByType<GameLoop>();
                    ui = Field(game, "ui");
                    var screen = typeof(GameUI).GetNestedType("Screen", BindingFlags.NonPublic);
                    typeof(GameUI).GetMethod("OpenPick", Any).Invoke(ui, new[] { (object)false, Enum.Parse(screen, "Hub") });
                    step = 1;
                }
                else if (step == 1 && t > 5) { Ready(false); step = 2; }
                else if (step == 2 && t > 7) { Shot("ready_solo"); step = 3; }
                else if (step == 3 && t > 8)
                {
                    var pick = (PickFlow)Field(ui, "pick");
                    foreach (var s in pick.seats) s.ready = false; // (re-readied below: the banner swipes in again)
                    Ready(true);
                    step = 4;
                }
                else if (step == 4 && t > 10.5f) { Shot("ready_versus"); step = 5; }
                else if (step == 5 && t > 11.5f) { Debug.Log("[UICheck] done"); EditorApplication.ExitPlaymode(); step = 6; }
            }

            void Ready(bool versus)
            {
                var pick = (PickFlow)Field(ui, "pick");
                if (versus)
                {
                    pick.seats[1].cpu = false;
                    var hands = (Array)Field(ui, "hands");
                    hands.SetValue(Activator.CreateInstance(typeof(GameUI).GetNestedType("PickHand", BindingFlags.NonPublic)), 1);
                }
                for (int s = 0; s < 2; s++) { pick.seats[s].pick = pick.slots[s] ?? pick.slots[0]; pick.seats[s].ready = true; }
            }

            void Shot(string name)
            {
                Directory.CreateDirectory(Dir);
                string path = Path.Combine(Dir, name + ".png");
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log("[UICheck] " + path);
            }
        }
    }
}
