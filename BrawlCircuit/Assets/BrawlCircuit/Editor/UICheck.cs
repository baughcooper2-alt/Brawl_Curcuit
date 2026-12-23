// =============================================================================
// UICheck.cs - Brawl Circuit > UI Check (Ready Up): plays the game, opens the fighter select, picks and readies both seats
// (solo, then versus) and saves a Game view screenshot of each READY TO BRAWL screen to Captures/UICheck. A look at the
// ready-up layout without driving the menus by hand. Then with three and four players: the select, everyone ready, the VS
// screen and the match itself. The player's saved match setup is put back at the end.
//   Unity -projectPath <project> -executeMethod BrawlCircuit.EditorTools.UICheck.Run     (a window, not -batchmode; quits when done)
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

        public static void Run() { SessionState.SetInt(Pending + ".quit", 1); Menu(); }

        static readonly string[] SetupKeys = { "bc.setup", "bc.mode", "bc.stageFilter", "bc.randomOff", "bc.seatTags", "bc.hub.stats", "bc.cpuLevels" };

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
            static bool VsOnly => Array.IndexOf(Environment.GetCommandLineArgs(), "-vsOnly") >= 0;
            static bool SelectOnly => VsOnly || Array.IndexOf(Environment.GetCommandLineArgs(), "-selectOnly") >= 0;
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            float t0 = -1;
            int step;
            object ui;
            readonly System.Collections.Generic.Dictionary<string, string> saved = new System.Collections.Generic.Dictionary<string, string>();

            void Update()
            {
                try { Step(); }
                catch (Exception e) { Debug.LogError("[UICheck] " + e); Done(); }
            }

            object Field(object o, string n) => o.GetType().GetField(n, Any).GetValue(o);

            void Step()
            {
                if (later != null) { var l = later; later = null; l(); return; }
                if (t0 < 0) t0 = Time.realtimeSinceStartup;
                float t = Time.realtimeSinceStartup - t0;
                if (step == 0 && t > 3)
                {
                    foreach (var k in SetupKeys) if (PlayerPrefs.HasKey(k)) saved[k] = PlayerPrefs.GetString(k);
                    var game = FindAnyObjectByType<GameLoop>();
                    ui = Field(game, "ui");
                    var screen = typeof(GameUI).GetNestedType("Screen", BindingFlags.NonPublic);
                    typeof(GameUI).GetMethod("OpenPick", Any).Invoke(ui, new[] { (object)false, Enum.Parse(screen, "Hub") });
                    step = 1;
                }
                else if (step == 1 && VsOnly && t > 4) { Call("PickAdd"); Call("PickAdd"); Level(2, 6); Level(3, 9); ReadyAll(); t0 -= 18; step = 12; }
                else if (step == 1 && t > 5) { Shot("select_solo"); later = () => Focus(0, 3); step = 21; }
                else if (step == 21 && t > 6.2f) { Shot("select_solo_grudge"); later = () => PickHere(0); step = 22; }
                else if (step == 22 && t > 7) { Shot("select_solo_locked"); t0 += 2; step = 20; }
                else if (step == 20 && t > 5.5f) { Ready(false); step = 2; }
                else if (step == 2 && t > 7) { Shot("ready_solo"); step = 3; }
                else if (step == 3 && t > 8)
                {
                    var pick = (PickFlow)Field(ui, "pick");
                    foreach (var s in pick.seats) s.ready = false; // (re-readied below: the banner swipes in again)
                    Ready(true);
                    step = 4;
                }
                else if (step == 4 && t > 10.5f) { Shot("ready_versus"); step = 5; }
                else if (step == 5 && t > 11.5f)
                {
                    foreach (var s in ((PickFlow)Field(ui, "pick")).seats) { s.ready = false; s.pick = null; }
                    step = 6;
                }
                else if (step == 6 && t > 13) { Shot("select_versus"); later = () => Call("PickAdd"); step = 7; }
                else if (step == 7 && t > 15.5f) { Shot("select_three"); later = () => { Call("PickAdd"); Level(1, 2); Level(2, 6); Level(3, 9); }; step = 8; }
                else if (step == 8 && t > 18)
                {
                    var pick = (PickFlow)Field(ui, "pick");
                    pick.seats[0].pick = pick.slots[0]; pick.seats[0].ready = true;
                    pick.seats[1].pick = pick.slots[1];
                    pick.seats[2].focus = 0;
                    step = 9;
                }
                else if (step == 9 && t > 19) { Shot("select_four"); later = () => { Focus(1, 0); Focus(3, 0); }; step = 23; }
                else if (step == 23 && t > 19.6f) { Shot("select_four_same"); step = 10; }
                else if (step == 10 && t > 20) { ReadyAll(); step = 11; }
                else if (step == 11 && t > 22) { Shot("ready_four"); step = 12; }
                else if (step == 12 && t > 23)
                {
                    ui.GetType().GetField("pickFightClick", Any).SetValue(ui, true); // (FIGHT, by the mouse)
                    step = 13;
                }
                else if (step == 13 && t > 24.6f) { if ((float)Field(ui, "vsAt") < 0) Debug.LogError("[UICheck] FIGHT did not start the match"); Shot("vs_four"); Debug.Log("[UICheck] CPU levels " + string.Join(",", FindAnyObjectByType<GameLoop>().players.ConvertAll(p => p.control + p.cpuLevel))); step = 14; if (SelectOnly) { later = () => Vs(3); step = 30; } }
                else if (step == 30 && t > 26.2f) { Shot("vs_three"); later = () => Vs(2); step = 31; }
                else if (step == 31 && t > 26.55f) { Shot("vs_two_arriving"); step = 32; }
                else if (step == 32 && t > 27.8f) { Shot("vs_two"); later = () => Vs(2, "darwin", "grudge"); step = 33; }
                else if (step == 33 && t > 29.2f) { Shot("vs_two_big"); step = 34; }
                else if (step == 34 && FindAnyObjectByType<GameLoop>().StartingFor > 0.9f) { Shot("loading_two"); t0 = Time.realtimeSinceStartup - 60; step = 35; }
                else if (step == 35 && t > 60.5f) step = 16;
                else if (step == 14 && t > 46) { Shot("match_four"); step = 15; }
                else if (step == 15 && t > 52) { Shot("match_four_later"); step = 16; }
                else if (step == 16 && (t > 54 || SelectOnly)) { Debug.Log("[UICheck] done"); step = 17; Done(); }
            }

            // the VS screen again from its start, with the first `n` players (as these fighters)
            void Vs(int n, params string[] ids)
            {
                var players = FindAnyObjectByType<GameLoop>().players;
                while (players.Count > n) players.RemoveAt(players.Count - 1);
                for (int i = 0; i < ids.Length; i++) players[i].charId = ids[i];
                ui.GetType().GetField("vsAt", Any).SetValue(ui, Time.unscaledTime);
            }

            void Focus(int seat, int slot)
            {
                var pick = (PickFlow)Field(ui, "pick");
                pick.seats[seat].pick = null; pick.seats[seat].ready = false; pick.seats[seat].focus = slot;
            }

            void PickHere(int seat)
            {
                var pick = (PickFlow)Field(ui, "pick");
                pick.seats[seat].pick = pick.slots[pick.seats[seat].focus];
            }

            void Call(string method) => typeof(GameUI).GetMethod(method, Any).Invoke(ui, null);

            void Level(int seat, int level) => typeof(GameUI).GetMethod("SetPickLevel", Any).Invoke(ui, new object[] { seat, level });

            void ReadyAll()
            {
                var pick = (PickFlow)Field(ui, "pick");
                for (int s = 0; s < pick.Count; s++) { pick.seats[s].pick = pick.slots[s + 1] ?? pick.slots[0]; pick.seats[s].ready = true; }
            }

            void Done()
            {
                foreach (var k in SetupKeys) if (saved.TryGetValue(k, out var v)) PlayerPrefs.SetString(k, v); else PlayerPrefs.DeleteKey(k);
                PlayerPrefs.Save();
                enabled = false;
                if (SessionState.GetInt(Pending + ".quit", 0) == 1) EditorApplication.Exit(0);
                else EditorApplication.ExitPlaymode();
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

            // (the picture is taken at the end of the frame: what a step changes after it waits for the next one)
            Action later;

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
