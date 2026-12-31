// =============================================================================
// UIShots.cs - Brawl Circuit > UI Shots (Menu + Broadcast): plays the game and saves Game view pictures to Captures/UIShots of
// the title, HOME (each button focused), and the match HUD on every network with two and four players, the fighters' gauges
// set to the states that crowd the bars most. For looking at the UI after a change; see docs/ui-guide.md.
//   Unity -projectPath <project> -executeMethod BrawlCircuit.EditorTools.UIShots.Run     (a window, not -batchmode; quits when done; -homeOnly: no matches;
//   -resultsOnly: just the victory, placements and stats after a match; -customOnly, -pagesOnly, -modesOnly: CUSTOMIZE; SETTINGS and STATS; PLAY, ONLINE, TRAINING and button mapping;
//   -koOnly: every KO effect in CUSTOMIZE, then real knockouts with them;
//   -surgeOnly: the Surge bars on the nameplates and the right trigger + A;
//   -ultOnly: every fighter's ultimate on their own panel (-fighters kaiser,echo: only theirs), reduced motion, four players;
//   -pauseOnly: the pause menu with its MOVES and CONTROLS, worked with a made-up controller;
//   -trainOnly: training's pause menu and SWITCH FIGHTER, worked with a made-up controller;
//   -menuSpeed: no pictures, the menus' arena timed (how long it takes to build, each screen's frames), to the log;
//   -rulesOnly: the rules on the character select and ONLINE, changed with a made-up controller, then a match by them)
// The player's saved setup is put back at the end.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BrawlCircuit.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    public static class UIShots
    {
        const string Pending = "BrawlCircuit.UIShots.pending";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "UIShots"));
        static readonly string[] Keys = { "bc.setup", "bc.mode", "bc.stageFilter", "bc.randomOff", "bc.seatTags", "bc.hub.stats", "bc.cpuLevels", "bc.homeFighter" };

        [MenuItem("Brawl Circuit/UI Shots (Menu + Broadcast)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[UIShots] stop play mode first"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Pending, "1");
            EditorSceneManager.OpenScene("Assets/BrawlCircuit/Scenes/Main.unity", OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        public static void Run() { SessionState.SetInt(Pending + ".quit", 1); Menu(); }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode || SessionState.GetString(Pending, "") == "") return;
                SessionState.EraseString(Pending);
                Application.runInBackground = true;
                new GameObject("[UIShots]").AddComponent<Driver>();
            };
        }

        class Driver : MonoBehaviour
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            readonly Dictionary<string, string> saved = new Dictionary<string, string>();
            object ui;
            GameLoop game;

            void Start() => StartCoroutine(Guard(Go()));

            // Runs `inner`; an exception is logged and ends the run (never a window left hanging).
            IEnumerator Guard(IEnumerator inner)
            {
                var stack = new Stack<IEnumerator>();
                stack.Push(inner);
                while (stack.Count > 0)
                {
                    object cur;
                    try
                    {
                        if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                        cur = stack.Peek().Current;
                    }
                    catch (Exception e) { Debug.LogError("[UIShots] " + e); break; }
                    if (cur is IEnumerator sub) stack.Push(sub); else yield return cur;
                }
                foreach (var k in Keys) if (saved.TryGetValue(k, out var v)) PlayerPrefs.SetString(k, v); else PlayerPrefs.DeleteKey(k);
                PlayerPrefs.Save();
                Debug.Log("[UIShots] done");
                if (SessionState.GetInt(Pending + ".quit", 0) == 1) EditorApplication.Exit(0); else EditorApplication.ExitPlaymode();
            }

            void Set(string field, object v) => ui.GetType().GetField(field, Any).SetValue(ui, v);
            object ScreenOf(string name) => Enum.Parse(typeof(GameUI).GetNestedType("Screen", BindingFlags.NonPublic), name);
            static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);

            IEnumerator Shot(string name)
            {
                Directory.CreateDirectory(Dir);
                ScreenCapture.CaptureScreenshot(Path.Combine(Dir, name + ".png"));
                Debug.Log("[UIShots] " + name);
                yield return Wait(0.25f);
            }

            IEnumerator Go()
            {
                foreach (var k in Keys) if (PlayerPrefs.HasKey(k)) saved[k] = PlayerPrefs.GetString(k);
                yield return Wait(2);
                game = FindAnyObjectByType<GameLoop>();
                ui = game.GetType().GetField("ui", Any).GetValue(game);
                bool lessons = Array.IndexOf(Environment.GetCommandLineArgs(), "-lessonOnly") >= 0;
                ui.GetType().GetField("noOffer", BindingFlags.Static | BindingFlags.Public).SetValue(null, !lessons);
                GameLoop.testFolder = Path.Combine(Dir, "..", "Replays");
                yield return Wait(5);
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-onlineOnly") >= 0)
                {
                    var online = new Dictionary<string, string>();
                    foreach (var k in new[] { "bc.hub.stats", "bc.online.team", "bc.online.server" }) online[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null;
                    PlayerPrefs.DeleteKey("bc.online.server");
                    yield return OnlineShots.Run(game, (GameUI)ui, Shot, Set, (m, args) => Call(m, args), ScreenOf);
                    foreach (var k in online.Keys) if (online[k] == null) PlayerPrefs.DeleteKey(k); else PlayerPrefs.SetString(k, online[k]);
                    PlayerPrefs.Save();
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-storyOnly") >= 0)
                {
                    int had = PlayerPrefs.GetInt("bc.story.done", -1);
                    string stats = PlayerPrefs.HasKey("bc.hub.stats") ? PlayerPrefs.GetString("bc.hub.stats") : null;
                    yield return StoryShots();
                    if (had < 0) PlayerPrefs.DeleteKey("bc.story.done"); else PlayerPrefs.SetInt("bc.story.done", had);
                    if (stats == null) PlayerPrefs.DeleteKey("bc.hub.stats"); else PlayerPrefs.SetString("bc.hub.stats", stats);
                    PlayerPrefs.Save();
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-koOnly") >= 0) { yield return KoEffects(); yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-itemsOnly") >= 0) { yield return Items(); yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-replaysOnly") >= 0) { yield return Replays(); yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-resultsOnly") >= 0)
                {
                    yield return Results("two", 0, "grudge", "kaiser");
                    yield return Results("four", 2, "darwin", "kaiser", "duddud", "echo");
                    yield return Results("none", -1, "kaiser", "echo", "grudge");
                    yield return Results("team", 3, "grudge", "kaiser", "darwin", "echo");
                    yield return Results("cup", 1, "duddud", "kaiser", "grudge"); // (with the others, every fighter holds the trophy and claps once)
                    yield break;
                }
                bool pages = Array.IndexOf(Environment.GetCommandLineArgs(), "-pagesOnly") >= 0, custom = Array.IndexOf(Environment.GetCommandLineArgs(), "-customOnly") >= 0;
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-modesOnly") >= 0) { yield return Modes(); yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rulesOnly") >= 0)
                {
                    // (the player's own rules, put back however it ends)
                    var keep = RulePresets.All.ConvertAll(x => x.Serialize());
                    int on = RulePresets.CurrentIndex;
                    string online = RulePresets.Online.Serialize();
                    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    try { var run = Rules(pad); while (Flat(run, out var wait)) yield return wait; }
                    finally
                    {
                        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
                        PlayerPrefs.SetString("bc.rulesOnline", online);
                        RulePresets.All.Clear();
                        foreach (var x in keep) RulePresets.All.Add(MatchRules.Parse(x));
                        RulePresets.Pick(on);
                        RulePresets.Load(3);
                    }
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-padsOnly") >= 0)
                {
                    var hid = EightBitDo();
                    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    string key = "bc.padmap." + BrawlCircuit.GameInput.Controllers.DeviceKey(hid), keep = PlayerPrefs.GetString(key, "");
                    try { var run = PadSupers(hid, pad); while (Flat(run, out var wait)) yield return wait; }
                    finally
                    {
                        UnityEngine.InputSystem.InputSystem.RemoveDevice(hid);
                        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
                        if (keep.Length > 0) PlayerPrefs.SetString(key, keep); else PlayerPrefs.DeleteKey(key);
                    }
                    yield break;
                }
                if (lessons) { var run = Lesson(); while (Flat(run, out var wait)) yield return wait; yield break; }
                bool arcade = Array.IndexOf(Environment.GetCommandLineArgs(), "-arcadeOnly") >= 0, homeRun = Array.IndexOf(Environment.GetCommandLineArgs(), "-homerunOnly") >= 0;
                if (arcade || homeRun)
                {
                    // (the player's own record, put back however it ends)
                    var keep = new Dictionary<string, string>();
                    foreach (var key in new[] { "bc.hub.stats", "bc.arcade.echo.1", "bc.homerun.echo" }) keep[key] = !PlayerPrefs.HasKey(key) ? null : key.StartsWith("bc.arcade") ? PlayerPrefs.GetInt(key).ToString() : key.StartsWith("bc.homerun") ? PlayerPrefs.GetFloat(key).ToString("R", System.Globalization.CultureInfo.InvariantCulture) : PlayerPrefs.GetString(key);
                    try { var run = arcade ? Arcade() : HomeRunShots(); while (Flat(run, out var wait)) yield return wait; }
                    finally
                    {
                        foreach (var k in keep)
                            if (k.Value == null) PlayerPrefs.DeleteKey(k.Key);
                            else if (k.Key.StartsWith("bc.arcade")) PlayerPrefs.SetInt(k.Key, int.Parse(k.Value));
                            else if (k.Key.StartsWith("bc.homerun")) PlayerPrefs.SetFloat(k.Key, float.Parse(k.Value, System.Globalization.CultureInfo.InvariantCulture));
                            else PlayerPrefs.SetString(k.Key, k.Value);
                        PlayerPrefs.Save();
                    }
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-teamsOnly") >= 0) { var run = Teams(); while (Flat(run, out var wait)) yield return wait; yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ultOnly") >= 0) { var run = Ultimates(); while (Flat(run, out var wait)) yield return wait; yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-layoutsOnly") >= 0) { var run = Layouts(); while (Flat(run, out var wait)) yield return wait; yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hazardsOnly") >= 0) { var run = Hazards(); while (Flat(run, out var wait)) yield return wait; yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-kitOnly") >= 0) { var run = KitHud(); while (Flat(run, out var wait)) yield return wait; yield break; }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-surgeOnly") >= 0)
                {
                    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    try { var run = Surge(pad); while (Flat(run, out var wait)) yield return wait; }
                    finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); }
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trainOnly") >= 0)
                {
                    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    try { var run = Train(pad); while (Flat(run, out var wait)) yield return wait; }
                    finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); }
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-pauseOnly") >= 0)
                {
                    var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    try { var run = Pause(pad); while (Flat(run, out var wait)) yield return wait; }
                    finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); }
                    yield break;
                }
                int scene = Array.IndexOf(Environment.GetCommandLineArgs(), "-sceneOnly"); // -sceneOnly maverick,darwin 96,240,384: only the first one's cutscene, at these frames
                if (scene > 0)
                {
                    var args = Environment.GetCommandLineArgs();
                    yield return Cutscene(args[scene + 1].Split(','), Array.ConvertAll(args[scene + 2].Split(','), int.Parse));
                    yield break;
                }
                int with = Array.IndexOf(Environment.GetCommandLineArgs(), "-with"); // -with finn,briggs: the first one through every screen, against the second
                if (with > 0)
                {
                    var two = Environment.GetCommandLineArgs()[with + 1].Split(',');
                    Set("hubTitle", false);
                    Set("homeId", two[0]);
                    yield return Wait(3);
                    yield return Shot("with_home");
                    foreach (var page in new[] { "HubPlay", "HubTraining", "HubStats" })
                    {
                        ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf(page), 1 });
                        yield return Wait(1.5f);
                        yield return Shot("with_" + page);
                    }
                    Set("customId", two[0]);
                    ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubCustom"), 1 });
                    yield return Wait(2.5f);
                    Set("customId", two[0]);
                    yield return Wait(4);
                    yield return Shot("with_custom");
                    yield return Cutscene(two);
                    yield return Match("two", two);
                    yield return Results("with", 0, two);
                    yield return Results("cup", 0, two);
                    yield break;
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-menuSpeed") >= 0) { yield return MenuSpeed(); yield break; }
                if (pages) yield return Pages();
                if (custom) yield return Customize();
                if (pages || custom) yield break;
                yield return Shot("title");
                Set("hubTitle", false);
                Set("hubFocus", null);
                Set("homeId", "darwin");
                yield return Wait(2);
                yield return Shot("home");
                yield return Song("home_song");
                foreach (var id in new[] { "homeFighter" })
                {
                    Set("hubFocus", id);
                    if (id == "homeFighter") Set("homeId", "grudge");
                    yield return Wait(1.2f);
                    yield return Shot("home_" + id);
                }
                Set("homeId", "echo");
                yield return Wait(1.2f);
                yield return Shot("home_echo");

                foreach (var id in new[] { "local", "onlineMatch" })
                {
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 0.6f;) // (held: a mouse left over the window would take it)
                    {
                        Set("hubMouse", false);
                        Set("hubFocus", id);
                        yield return null;
                    }
                    yield return Shot("home_" + id);
                }
                Moves();
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-homeOnly") >= 0)
                {
                    foreach (var page in new[] { "HubPlay", "HubOnline", "HubCustom", "HubTraining", "HubStats", "HubSettings" })
                    {
                        ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf(page), 1 });
                        yield return Wait(1.5f);
                        yield return Shot("page_" + page);
                    }
                    yield break;
                }
                yield return Match("two", "grudge", "kaiser");
                yield return Match("mixed", "darwin", "duddud", "echo");
                yield return Match("team", "grudge", "kaiser", "darwin", "echo");
                yield return Match("training", "duddud", "darwin");
                yield return Match("four", "grudge", "kaiser", "duddud", "echo");
            }

            // The pause menu of a match: MOVES for everyone in it, CONTROLS for the controller and the keyboard, the back button at
            // each step; then the same two pages out of TRAINING's menu.
            IEnumerator Pause(UnityEngine.InputSystem.Gamepad pad)
            {
                IEnumerator Press(UnityEngine.InputSystem.LowLevel.GamepadButton b, float wait = 0.3f)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(b));
                    for (int i = 0; i < 4; i++) yield return null;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    for (int i = 0; i < 4; i++) yield return null;
                    yield return Wait(wait);
                }
                void Check(bool ok, string what) { if (ok) Debug.Log("[UIShots] ok: " + what); else Debug.LogWarning("[UIShots] WRONG: " + what); }
                bool Page() => (bool)ui.GetType().GetProperty("PausePageOpen", Any | System.Reflection.BindingFlags.Public).GetValue(ui);
                void Open(int page) { var m = ui.GetType().GetMethod("OpenPausePage", Any); m.Invoke(ui, new[] { Enum.ToObject(m.GetParameters()[0].ParameterType, page) }); }
                IEnumerator Begin(bool training, params string[] ids)
                {
                    game.players.Clear();
                    for (int i = 0; i < ids.Length; i++)
                        game.players.Add(new PlayerSetup { charId = ids[i], control = i == 0 ? "pad:" + pad.deviceId : i == 1 && !training ? "kbA" : "cpu", team = i, cpuLevel = 1 });
                    game.teamBattle = false;
                    game.training = training;
                    game.StartMatch();
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 45 && (game.world == null || game.world.phase != "playing" || game.world.phaseFrame < 60);)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                }
                var B = UnityEngine.InputSystem.LowLevel.GamepadButton.South; // (back: where the button map has Special)
                yield return Begin(false, "darwin", "duddud", "kaiser", "grudge");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.Start, 0.6f);
                Check(game.paused, "START pauses");
                yield return Shot("pause_menu");
                for (int i = 0; i < 5; i++) yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown, 0.15f);
                float was = game.musicVolume;
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft, 0.3f);
                Check(game.musicVolume < was, "left on MUSIC VOLUME turns it down: " + was + " to " + game.musicVolume);
                yield return Shot("pause_volume");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight, 0.3f);
                Check(Mathf.Abs(game.musicVolume - was) < 0.01f, "right turns it back up");
                ui.GetType().GetField("pauseSongs").SetValue(ui, true);
                yield return Wait(0.3f);
                yield return Shot("pause_songs");
                yield return Press(B);
                Check(game.paused && !(bool)ui.GetType().GetField("pauseSongs").GetValue(ui), "back leaves SONGS for the pause menu");
                Open(1);
                yield return Wait(0.4f);
                for (int i = 0; i < 4; i++)
                {
                    yield return Shot("pause_moves" + i);
                    yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder, 0.4f);
                }
                Set("hubLastInput", 1);
                yield return Press(B);
                Check(game.paused && !Page(), "back leaves MOVES for the pause menu");
                Open(2);
                yield return Wait(0.4f);
                yield return Shot("pause_controls0");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight, 0.4f);
                yield return Shot("pause_controls1");
                yield return Press(B);
                Check(game.paused && !Page(), "back leaves CONTROLS for the pause menu");
                yield return Press(B, 0.6f);
                Check(!game.paused && game.world != null && game.world.phase == "playing", "back again plays on");
                yield return Begin(true, "echo", "briggs");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.Start, 0.6f);
                yield return Shot("pause_training");
                Open(1);
                yield return Wait(0.4f);
                yield return Shot("pause_moves4");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder, 0.4f);
                yield return Shot("pause_moves5");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.Start, 0.6f);
                Check(!game.paused && !Page(), "START on a page plays on");
            }

            // TRAINING's pause menu: SWITCH FIGHTER opened, you and the dummy swapped for everyone in turn, all with the
            // controller; what must stay (place, damage, the stage, the dummy's settings) is checked, to the log.
            IEnumerator Train(UnityEngine.InputSystem.Gamepad pad)
            {
                IEnumerator Press(UnityEngine.InputSystem.LowLevel.GamepadButton b, float wait = 0.12f)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(b));
                    for (int i = 0; i < 4; i++) yield return null; // (held for frames, not time: a picture being saved takes a while)
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    for (int i = 0; i < 4; i++) yield return null;
                    yield return Wait(wait);
                }
                string At() => ui.GetType().GetField("navFocus", Any).GetValue(ui)?.ToString();
                Rect MeterRect(int tier) // (as DrawTrainingMenu lays it out, with one dummy)
                {
                    const float tall = 310 + 128 + 160 + 8, gap = 14, bw = (1700 - 80 - 5 * gap) / 6;
                    return new Rect(150 + (bw + gap) * (2 + tier), 520 - tall / 2 + 98 + 74 + 64, bw, 54);
                }
                void Check(bool ok, string what) { if (ok) Debug.Log("[UIShots] ok: " + what); else Debug.LogWarning("[UIShots] WRONG: " + what); }
                bool Page() => (bool)ui.GetType().GetField("trainFighters", Any).GetValue(ui);
                game.players.Clear();
                game.players.Add(new PlayerSetup { charId = "duddud", control = "pad:" + pad.deviceId });
                game.players.Add(new PlayerSetup { charId = "darwin", control = "cpu", team = 1, cpuLevel = 1 });
                game.teamBattle = false;
                game.training = true;
                game.StartMatch();
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 45 && (game.world == null || game.world.phase != "playing" || game.world.phaseFrame < 60);)
                {
                    if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                var world = game.world;
                string does = game.lab.Dummy(1).behavior;
                game.lab.Dummy(1).behavior = "shield";
                game.TrainingApply(1);
                world.SetPercent(1, 47);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.Start, 0.5f);
                Check(game.paused, "START opens the training menu");
                yield return Shot("train_menu");
                // SUPER METER: every tier picked with the controller, EMPTY last; then back up to RESUME
                object home = ui.GetType().GetField("navFocus", Any).GetValue(ui);
                // ADVANCED: opened under the focus, then the speed slider worked one step at a time to both its ends
                var advanced = MeterRect(2); // (over TIER 2 and FULL)
                advanced = new Rect(advanced.x, advanced.y - 64, advanced.width * 2 + 14, 54);
                Set("navFocus", advanced);
                yield return Wait(0.2f);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.3f);
                Check((bool)ui.GetType().GetField("trainAdvanced", Any).GetValue(ui) && At() == ((Rect?)advanced).ToString(), "ADVANCED opens and keeps the focus");
                yield return Shot("train_advanced");
                Set("navFocus", MeterRect(0));
                yield return Wait(0.2f);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown, 0.2f);
                bool steps = game.devSpeed == 1;
                for (int pct = 95; pct >= 5; pct -= 5)
                {
                    yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft, 0.05f);
                    steps &= Mathf.Abs(game.devSpeed - pct / 100f) < 0.0001f;
                    if (pct == 35) yield return Shot("train_speed35");
                }
                Check(steps, "SPEED goes down through every 5% to " + game.devSpeed);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft);
                Check(Mathf.Abs(game.devSpeed - 0.05f) < 0.0001f, "SPEED stops at 5%");
                game.paused = false;
                int from = world.frame;
                float began = Time.realtimeSinceStartup;
                yield return Wait(4);
                float pace = (world.frame - from) / 60f / (Time.realtimeSinceStartup - began);
                Check(pace > 0.035f && pace < 0.065f, "the match runs at 5%: " + pace);
                yield return Shot("train_play5");
                game.paused = true;
                yield return Wait(0.3f);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown, 0.2f);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft, 0.2f); // (SPEED is over both FRAME STEP and HITBOXES)
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.2f);
                Check(game.stepMode, "down from SPEED, left: FRAME STEP");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.2f);
                game.devSpeed = 1;
                Set("navFocus", advanced);
                yield return Wait(0.2f);
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.3f);
                Check(!(bool)ui.GetType().GetField("trainAdvanced", Any).GetValue(ui) && !game.stepMode, "ADVANCED closes");
                world.surge = world.supers = true;
                foreach (int bars in new[] { 1, 2, 3, 0 })
                {
                    Set("navFocus", MeterRect(bars));
                    yield return Wait(0.2f);
                    yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.3f);
                    Check(world.SurgeBars(world.fighters[0]) == bars && world.SurgeBars(world.fighters[1]) == 0 && game.paused, "SUPER METER " + bars + ": " + world.SurgeBars(world.fighters[0]) + " bars, the dummy " + world.SurgeBars(world.fighters[1]));
                    yield return Shot("train_meter" + bars);
                }
                world.surge = false;
                yield return Wait(0.2f);
                yield return Shot("train_meter_off");
                world.surge = true;
                Set("navFocus", home);
                yield return Wait(0.2f);
                string at = At();
                for (int i = 0; i < 2 && At() == at; i++) yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight); // (the first may only show the frame)
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.5f);
                Check(Page(), "right, confirm: SWITCH FIGHTER is open");
                yield return Shot("train_fighters");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight, 0.4f);
                yield return Shot("train_focus");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.East, 0.6f);
                Check(world.fighters[0].charId == "kaiser" && game.paused && Page(), "you: " + world.fighters[0].charId + ", still on the page");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.South, 0.3f);
                Check(game.paused && !Page(), "back goes to the training menu");
                yield return Press(UnityEngine.InputSystem.LowLevel.GamepadButton.South, 0.8f);
                Check(!game.paused && game.world == world, "back again plays on, in the same match");
                yield return Shot("train_play");
                foreach (var id in GameData.CharacterOrder)
                    for (int p = 0; p < 2; p++)
                    {
                        var was = world.fighters[p];
                        double x = was.x, pct = was.percent;
                        float t0 = Time.realtimeSinceStartup;
                        game.TrainingFighter(p, id);
                        float ms = (Time.realtimeSinceStartup - t0) * 1000;
                        var f = world.fighters[p];
                        Check(f.charId == id && System.Math.Abs(f.x - x) < 0.01 && f.percent == pct && game.players[p].charId == id && game.ViewOf(p).DefId == id,
                              (p == 0 ? "you" : "dummy") + " to " + id + " in place, " + pct + "% kept, " + ms.ToString("0") + " ms");
                        yield return Wait(0.25f);
                    }
                Check(world.fighters[0].charId == world.fighters[1].charId && game.fighterAlts[0] != game.fighterAlts[1], "the same fighter twice: two colours");
                Check(game.Cpu(1).behavior == "shield", "the dummy still shields");
                yield return Wait(0.6f);
                yield return Shot("train_same");
                game.lab.Dummy(1).behavior = does;
                // the tallest it gets: three dummies with ADVANCED open
                for (int i = 2; i < 4; i++) game.players.Add(new PlayerSetup { charId = "echo", control = "cpu", team = i, cpuLevel = 1 });
                game.StartMatch();
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 45 && (game.world == null || game.world.phase != "playing" || game.world.phaseFrame < 60);)
                {
                    if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                Set("trainAdvanced", true);
                game.paused = true;
                yield return Wait(0.5f);
                yield return Shot("train_three");
                Set("trainAdvanced", false);
                game.QuitToMenu();
                yield return Wait(1);
            }

            // The menus' arena measured, to the log: how long it takes to build, then each screen's and each room's frames
            // (V-Sync off) with the longest one on the way there.
            IEnumerator MenuSpeed()
            {
                int sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                PlayModeWindow.GetRenderingResolution(out uint gw, out uint gh);
                PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "1080p"); // (as most play it; put back below)
                yield return Wait(1);
                var go = ui.GetType().GetMethod("HubGo", Any);
                var world = ui.GetType().GetField("menuWorld", Any);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                IEnumerator Run(string name, float settle)
                {
                    float worst = 0;
                    int late = 0;
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < settle;) { yield return null; float d = Time.unscaledDeltaTime; worst = Mathf.Max(worst, d); if (d > 1 / 60f) late++; }
                    var f = new List<float>();
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 2;) { yield return null; f.Add(Time.unscaledDeltaTime); }
                    f.Sort();
                    float sum = 0;
                    foreach (var x in f) sum += x;
                    Debug.Log($"[UIShots] speed {name}: {f.Count / sum:0} FPS, 1% slowest {1000 * f[f.Count - 1 - f.Count / 100]:0.0} ms; on the way there worst {1000 * worst:0} ms, {late} over 16.7 ms");
                }
                foreach (var once in new[] { "built", "built again" })
                {
                    ui.GetType().GetMethod("HubLeave", Any).Invoke(ui, null);
                    clock.Restart();
                    ui.GetType().GetMethod("HubPedestals", Any).Invoke(ui, null);
                    Debug.Log($"[UIShots] speed ({Screen.width}x{Screen.height}) arena {once} in {clock.ElapsedMilliseconds} ms ({(world.GetValue(ui) != null ? "up" : "NOT up")})");
                    yield return Wait(1);
                }
                yield return Run("title", 1);
                Set("hubTitle", false);
                Set("homeId", "darwin");
                yield return Run("home", 1.5f);
                foreach (var page in new[] { "HubPick", "HubSettings" })
                {
                    go.Invoke(ui, new[] { ScreenOf(page), 1 });
                    yield return Run(page, 1.5f);
                }
                Set("customId", "darwin");
                go.Invoke(ui, new[] { ScreenOf("HubCustom"), 1 });
                yield return Run("room darwin", 3);
                foreach (var id in GameData.CharacterOrder)
                {
                    if (id == "darwin") continue;
                    Set("customId", id);
                    yield return Run("room " + id, 2.2f);
                }
                go.Invoke(ui, new[] { ScreenOf("HubMain"), 1 });
                yield return Run("home again", 3);
                PlayModeWindow.SetCustomRenderingResolution(gw, gh, gw + "x" + gh);
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = cap;
            }

            // Where each direction leads from every box on HOME, to the log: nothing may be out of a controller's reach.
            void Moves()
            {
                var ids = new List<string>();
                var items = new List<FocusNav.Item>();
                foreach (var spot in (IEnumerable)ui.GetType().GetField("hubSpots", Any).GetValue(ui))
                {
                    var r = (Rect)spot.GetType().GetField("r").GetValue(spot);
                    ids.Add((string)spot.GetType().GetField("id").GetValue(spot));
                    items.Add(new FocusNav.Item(r.x, r.y, r.width, r.height));
                }
                var step = ui.GetType().GetMethod("PageStep", Any);
                string To(int i, int x, int y) { int to = (int)step.Invoke(ui, new object[] { i, x, y, FocusNav.Step(items, i, x, y) }); return to < 0 ? "-" : ids[to]; }
                for (int i = 0; i < ids.Count; i++) Debug.Log("[UIShots] from " + ids[i] + ": up " + To(i, 0, -1) + ", down " + To(i, 0, 1) + ", left " + To(i, -1, 0) + ", right " + To(i, 1, 0));
            }

            IEnumerator Match(string name, params string[] who)
            {
                game.players.Clear();
                for (int i = 0; i < who.Length; i++)
                    game.players.Add(new PlayerSetup { charId = who[i], control = i % 2 == 1 ? "cpu" : "kbA", team = i, cpuLevel = 1 });
                game.teamBattle = name == "team";
                game.training = name == "training";
                if (game.teamBattle) for (int i = 0; i < 4; i++) game.players[i].team = i / 2;
                game.StartMatch();
                if (name == "two")
                {
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 20 && ui.GetType().GetField("titleFor", Any).GetValue(ui) != game.world;) yield return null;
                    yield return Wait(1.2f);
                    yield return Shot("start");
                } // (the stage's name plate, the entrances)
                float t0 = Time.realtimeSinceStartup;
                while ((game.world == null || game.world.phase != "playing" || game.world.fighters.Count != who.Length || game.world.phaseFrame < 90) && Time.realtimeSinceStartup - t0 < 45)
                {
                    if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                for (int net = 0; net < 4; net++)
                {
                    if ((name == "team" && net != 2) || (name == "training" && net != 0) || (name == "mixed" && net != 1)) continue;
                    Set("hudNetwork", net);
                    Dress(game.world);
                    yield return Wait(0.6f);
                    yield return Shot("hud_" + name + "_" + new[] { "bcsn", "cage", "wac", "plain" }[net]);
                }
                game.QuitToMenu();
                yield return Wait(1);
            }

            // The Surge bars on the nameplates (SUPERS): none, one, two and all filled, on each network; then the right trigger + A on a
            // made-up controller, the best one played each time and only its bars gone; then four players.
            // A made-up 8BitDo Ultimate 2C as Windows gives it to Unity: a plain HID controller, not a Gamepad.
            static UnityEngine.InputSystem.InputDevice EightBitDo()
            {
                var h = new UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder(UnityEngine.InputSystem.HID.HID.GenericDesktop.Gamepad)
                    .StartReport(UnityEngine.InputSystem.HID.HID.HIDReportType.Input);
                foreach (var axis in new[] { UnityEngine.InputSystem.HID.HID.GenericDesktop.X, UnityEngine.InputSystem.HID.HID.GenericDesktop.Y, UnityEngine.InputSystem.HID.HID.GenericDesktop.Z, UnityEngine.InputSystem.HID.HID.GenericDesktop.Rz })
                    h = h.AddElement(axis, 8).WithLogicalMinMax(0, 255);
                for (int i = 1; i <= 16; i++) h = h.AddElement(UnityEngine.InputSystem.HID.HID.UsagePage.Button, i, 1).WithLogicalMinMax(0, 1);
                var d = h.Finish();
                d.vendorId = 0x2dc8; d.productId = 0x301b; d.inputReportSize = 7;
                return UnityEngine.InputSystem.InputSystem.AddDevice(new UnityEngine.InputSystem.Layouts.InputDeviceDescription { interfaceName = "HID", capabilities = d.ToJson() });
            }

            // Every fighter's supers and ultimate with real button presses, right trigger + A, on that controller (player 1: with the
            // buttons set on it, then as it comes) and on a Gamepad (player 2), the trigger first and A first.
            IEnumerator PadSupers(UnityEngine.InputSystem.InputDevice hid, UnityEngine.InputSystem.Gamepad pad)
            {
                void Hold(UnityEngine.InputSystem.InputDevice d, bool trigger, bool a)
                {
                    if (d is UnityEngine.InputSystem.Keyboard)
                    {
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(d, trigger && a ? new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.O) : new UnityEngine.InputSystem.LowLevel.KeyboardState());
                        return;
                    }
                    using (UnityEngine.InputSystem.LowLevel.StateEvent.From(d, out var e))
                    {
                        void Put(string path, bool on) => UnityEngine.InputSystem.InputControlExtensions.WriteValueIntoEvent((UnityEngine.InputSystem.Controls.ButtonControl)d[path], on ? 1f : 0f, e);
                        Put(d == pad ? "rightTrigger" : "button10", trigger);
                        Put(d == pad ? "buttonSouth" : "trigger", a);
                        UnityEngine.InputSystem.InputSystem.QueueEvent(e);
                    }
                }
                Debug.Log("[UIShots] controller " + hid.layout + " " + hid.GetType().Name + " key " + BrawlCircuit.GameInput.Controllers.DeviceKey(hid));
                var who = new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick", "jackpot", "kurenai", "morana" };
                int good = 0, bad = 0;
                for (int n = 0; n <= who.Length; n++)
                {
                    PlayerPrefs.SetString("bc.padmap." + BrawlCircuit.GameInput.Controllers.DeviceKey(hid), n % 2 == 0
                        ? "Attack=button2;Special=trigger;Jump=button5;Shield=button10;Grab=button8;Pause=button12;stick=stick;alt=hat;c=;rotate=0"
                        : BrawlCircuit.GameInput.Controllers.DefaultMap(hid).Serialize());
                    game.players.Clear();
                    bool keys = n == who.Length; // (the last match: player 1 on the keyboard, O)
                    game.players.Add(new PlayerSetup { charId = who[n % who.Length], control = keys ? "kbA" : "pad:" + hid.deviceId, team = 0 });
                    game.players.Add(new PlayerSetup { charId = who[(n + 1) % who.Length], control = "pad:" + pad.deviceId, team = 1 });
                    game.teamBattle = false;
                    game.training = false;
                    game.stageId = "proving";
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing" || game.world.phaseFrame < 30) && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    if (!game.world.surge || !game.world.supers) Debug.LogWarning("[UIShots] the rules in use have supers off");
                    game.world.surge = game.world.supers = true;
                    for (int p = 0; p < 2; p++)
                        for (int level = 1; level <= 3; level++)
                        {
                            var f = game.world.fighters[p];
                            var def = GameData.Character(f.charId);
                            string want = level == 1 ? def.supers.super1 : level == 2 ? def.supers.super2 : def.breaker.move;
                            if (want == null) continue; // (no super for one bar: Cairn; or for two: Morana)
                            if (keys && p == 1) continue;
                            var d = keys ? UnityEngine.InputSystem.Keyboard.current : p == 0 ? hid : (UnityEngine.InputSystem.InputDevice)pad;
                            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 14 && !(f.grounded && f.state == FState.IDLE);) yield return null;
                            foreach (var o in game.world.fighters) o.percent = 0;
                            game.world.fighters[1 - p].surge = 0;
                            f.surge = SimWorld.SurgeBar * level;
                            bool aFirst = level == 2;
                            Hold(d, !aFirst, aFirst);
                            yield return Wait(0.04f);
                            Hold(d, true, true);
                            string got = "";
                            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 0.2f; ) { if (f.move == want) got = want; yield return null; }
                            Hold(d, false, false);
                            if (got == want) good++; else bad++;
                            Debug.Log("[UIShots] " + (got == want ? "ok" : "WRONG") + ": " + (keys ? "Keyboard" : p == 0 ? "8BitDo" + (n % 2 == 0 ? " (own buttons)" : " (as it comes)") : "Gamepad") + ", " + f.charId + " " + want + (aFirst ? ", A first" : ", trigger first") + (got == want ? "" : ": " + f.state + " " + f.move + ", surge " + f.surge.ToString("0")));
                            yield return Wait(0.3f);
                        }
                    game.QuitToMenu();
                    yield return Wait(0.5f);
                }
                Debug.Log("[UIShots] supers by button: " + good + " played, " + bad + " didn't");
            }

            // Koko's cannon and Darwin's gauntlets on their nameplates, two and four fighters.
            IEnumerator KitHud()
            {
                foreach (var who in new[] { new[] { "duddud", "darwin" }, new[] { "duddud", "darwin", "echo", "finn" } })
                {
                    game.players.Clear();
                    for (int i = 0; i < who.Length; i++) game.players.Add(new PlayerSetup { charId = who[i], control = i == 0 ? "kbA" : "cpu", team = i, cpuLevel = 1 });
                    game.teamBattle = game.training = false;
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing" || game.world.fighters.Count != who.Length || game.world.phaseFrame < 60) && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    var k = game.world.fighters[0];
                    var d = game.world.fighters[1];
                    for (int s = 0; s < 3; s++)
                    {
                        k.recon = s == 1;
                        k.cannonLoad = new[] { 0, 4, 0 }[s];
                        k.overcharge = s == 2 ? 1 : 0;
                        d.gauntletR = s > 0 ? 4 : 0;
                        d.gauntletL = s > 1 ? 5 : 0;
                        yield return Wait(0.6f);
                        yield return Shot("kit_" + who.Length + "_" + s);
                    }
                    game.QuitToMenu();
                    yield return Wait(1);
                }
            }

            IEnumerator Surge(UnityEngine.InputSystem.Gamepad pad)
            {
                IEnumerator Fight(params string[] who)
                {
                    game.players.Clear();
                    for (int i = 0; i < who.Length; i++)
                        game.players.Add(new PlayerSetup { charId = who[i], control = i == 0 ? "pad:" + pad.deviceId : i == 1 && who.Length == 2 ? "kbA" : "cpu", team = i, cpuLevel = 1 });
                    game.teamBattle = game.training = false;
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing" || game.world.fighters.Count != who.Length || game.world.phaseFrame < 90) && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    Debug.Log("[UIShots] standard rules: surge " + game.world.surge + ", supers " + game.world.supers);
                    game.world.surge = game.world.supers = true;
                }
                double bar = SimWorld.SurgeBar;
                yield return Fight("darwin", "echo");
                var nets = new[] { "bcsn", "cage", "wac", "plain" };
                for (int net = 0; net < 4; net++)
                {
                    Set("hudNetwork", net);
                    game.world.fighters[0].surge = bar * new[] { 1.6, 2.4, 3, 0.6 }[net];
                    game.world.fighters[1].surge = bar * new[] { 3, 1.3, 0.4, 2.2 }[net];
                    yield return Wait(0.8f);
                    yield return Shot("surge_two_" + nets[net]);
                }
                Set("hudNetwork", 0);
                var f = game.world.fighters[0];
                foreach (var (bars, want, left) in new[] { (1.2, "super1", 0), (2.2, "super2", 0), (3.0, GameData.Character("darwin").breaker.move, 0) })
                {
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 12 && !(f.grounded && f.state == FState.IDLE);) yield return null;
                    f.surge = bar * bars;
                    yield return Wait(0.3f);
                    var held = new UnityEngine.InputSystem.LowLevel.GamepadState { rightTrigger = 1 };
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, held);
                    yield return Wait(0.05f);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, held.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
                    yield return Wait(0.12f);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    string got = f.move;
                    bool ok = got == want && game.world.SurgeBars(f) == left;
                    if (ok) Debug.Log("[UIShots] ok: RT + A with " + bars + " bars: " + got); else Debug.LogWarning("[UIShots] WRONG: RT + A with " + bars + " bars: " + f.state + " " + got + ", " + game.world.SurgeBars(f) + " bars left");
                    yield return Wait(0.3f);
                    yield return Shot("surge_play_" + want);
                }
                game.QuitToMenu();
                yield return Wait(1);
                yield return Fight("grudge", "kaiser", "duddud", "kroakus");
                for (int net = 0; net < 4; net += 2)
                {
                    Set("hudNetwork", net);
                    for (int i = 0; i < 4; i++) game.world.fighters[i].surge = bar * new[] { 1.4, 3, 2.3, 0.7 }[i];
                    yield return Wait(0.6f);
                    yield return Shot("surge_four_" + nets[net]);
                    if (net == 0) yield return Song("surge_song");
                }
                game.QuitToMenu();
                yield return Wait(1);
            }

            // An ultimate on its fighter's own panel (GameUI.Flood.cs), for every fighter, the networks in turn: the bars bursting, the
            // light crossing, the name landed, held, and on its way back. Then with reduced motion, and on the four-player panels.
            // (-fighters kaiser,echo: only theirs.)
            IEnumerator Ultimates()
            {
                var args = Environment.GetCommandLineArgs();
                int some = Array.IndexOf(args, "-fighters");
                var ids = some >= 0 ? new List<string>(args[some + 1].Split(',')) : new List<string>(GameData.CharacterOrder);
                bool wasCalm = game.reducedMotion;
                for (int n = 0; n < ids.Count; n++) yield return Ultimate("ult_" + ids[n], n, ids[n], ids[n] == "darwin" ? "echo" : "darwin");
                game.reducedMotion = true;
                yield return Ultimate("ult_calm", 0, ids[0], "finn");
                game.reducedMotion = wasCalm;
                yield return Ultimate("ult_four", 0, "echo", "kaiser", "duddud", "scourge");
                yield return Ultimate("ult_four_round", 2, "maverick", "cairn", "briggs", "grudge");
                yield return TeamUltimate();
                yield return Cutscene(new[] { "finn", "darwin" }); // (its picture fills the screen: no black bars)
            }

            // A TEAM ULTIMATE: the call to join in, the two of them named, and both under way.
            IEnumerator TeamUltimate()
            {
                game.players.Clear();
                int n = 0;
                foreach (var who in new[] { "kaiser", "echo", "grudge", "briggs" }) game.players.Add(new PlayerSetup { charId = who, control = "cpu", cpuLevel = 1, team = n++ / 2 });
                game.teamBattle = true; game.training = false;
                game.stageId = "arena_v2"; game.stageLayout = "";
                game.StartMatch();
                yield return Fighting(0.5f);
                {
                    var w = game.world;
                    var (x1, x2, top) = w.SolidFloor();
                    for (int k = 0; k < 4; k++) { var f = w.fighters[k]; f.x = (x1 + x2) / 2 + new[] { -30, -55, 25, 45 }[k]; f.y = top; f.vx = f.vy = 0; f.facing = k < 2 ? 1 : -1; f.surge = k < 2 ? 100 : 0; }
                    w.TryBreaker(w.fighters[0]);
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 6 && w.breakerBy >= 0;) yield return null;
                    yield return Wait(0.35f);
                    yield return Shot("team_call");
                    w.TryBreaker(w.fighters[1]);
                    while (w.breakerBy >= 0 && w.breakerFrame < 24) yield return null;
                    yield return Shot("team_ult");
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 6 && w.breakerBy >= 0;) yield return null;
                    yield return Wait(0.6f);
                    yield return Shot("team_after");
                    game.QuitToMenu();
                    game.teamBattle = false;
                    yield return Wait(0.5f);
                }
            }

            // The first of `who` plays their ultimate from the buttons, the others standing off; `n` picks the network and the first picture's moment.
            IEnumerator Ultimate(string name, int n, params string[] who)
            {
                game.players.Clear();
                for (int i = 0; i < who.Length; i++) game.players.Add(new PlayerSetup { charId = who[i], control = i == 0 ? "kbA" : i == 1 ? "kbB" : "cpu", cpuLevel = 1, team = i });
                game.teamBattle = game.training = false;
                game.StartMatch();
                float t0 = Time.realtimeSinceStartup;
                while ((game.world == null || game.world.phase != "playing" || game.world.fighters.Count != who.Length || game.world.fighters[0].charId != who[0] || game.world.phaseFrame < 90) && Time.realtimeSinceStartup - t0 < 45)
                {
                    if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                Set("hudNetwork", n % 4);
                var w = game.world;
                w.surge = w.supers = true;
                w.fighters[0].surge = 100;
                w.fighters[0].buf[BI.Super] = 6;
                for (float t = Time.realtimeSinceStartup; w.breakerBy < 0 && Time.realtimeSinceStartup - t < 5;) yield return null;
                float began = game.ViewTime;
                var at = new[] { 0.03f + 0.06f * (n % 4), 0.38f + 0.03f * (n % 4), 0.7f, 1.6f, 2.36f + 0.04f * (n % 4), 3f };
                for (int step = 0; step < at.Length; step++)
                {
                    while (game.ViewTime - began < at[step]) yield return null;
                    yield return Shot(name + "_" + step);
                }
                game.QuitToMenu();
                yield return Wait(0.5f);
            }

            // Every stage in its own layout, and the arena in the ones no stage has: a heavy on the deck, a light on a platform.
            IEnumerator Layouts()
            {
                var runs = new List<(string stage, string layout)>();
                foreach (var id in GameData.StageOrder) runs.Add((id, ""));
                foreach (var l in new[] { "stairs", "lifts" }) runs.Add(("arena_v2", l));
                string was = game.stageId, wasLayout = game.stageLayout;
                foreach (var (id, layout) in runs)
                {
                    game.players.Clear();
                    game.players.Add(new PlayerSetup { charId = "darwin", control = "kbA", team = 0 });
                    game.players.Add(new PlayerSetup { charId = "echo", control = "kbB", team = 1 });
                    game.teamBattle = game.training = false;
                    game.stageId = id; game.stageLayout = layout;
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing" || game.world.stageId != id || game.world.phaseFrame < 100) && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    var plats = game.world.Stage.platforms;
                    if (plats.Count > 0)
                    {
                        var f = game.world.fighters[1];
                        int i = plats.Count - 1;
                        f.x = (plats[i].x1 + plats[i].x2) / 2; f.y = plats[i].y; f.grounded = true; f.groundId = game.world.BaseStage.solids.Count + i; f.vx = f.vy = 0;
                    }
                    yield return Wait(1.5f);
                    yield return Shot("layout_" + id + (layout == "" ? "" : "_" + layout));
                    game.QuitToMenu();
                    yield return Wait(0.5f);
                }
                game.stageId = was; game.stageLayout = wasLayout;
                game.SaveSetup();
            }

            // Every stage's hazard: as it is announced, striking, and a moment later.
            IEnumerator Hazards()
            {
                string was = game.stageId, wasLayout = game.stageLayout;
                var args = Environment.GetCommandLineArgs();
                int only = Array.IndexOf(args, "-only"); // (-only redrock,canopy: just those)
                foreach (var id in GameData.StageOrder)
                {
                    var d = GameData.Stage(id).hazard;
                    if (d == null || only > 0 && Array.IndexOf(args[only + 1].Split(','), id) < 0) continue;
                    game.players.Clear();
                    game.players.Add(new PlayerSetup { charId = "darwin", control = "kbA", team = 0 });
                    game.players.Add(new PlayerSetup { charId = "echo", control = "kbB", team = 1 });
                    game.teamBattle = game.training = false;
                    game.stageId = id; game.stageLayout = "";
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing" || game.world.stageId != id || game.world.phaseFrame < 60) && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    var w = game.world;
                    w.hazards = true;
                    w.hazardClock = d.first - 1;
                    int from = w.frame, fall = d.kind == "drop" ? (int)(150 / d.speed) : 0, cross = d.kind == "cross" || d.kind == "wave" ? (int)(160 / d.speed) : 0;
                    var at = new[] { d.warn * 3 / 5, d.warn + (cross > 0 ? cross : fall > 0 ? fall * 3 / 4 : 12), d.warn + (cross > 0 ? cross + 24 : fall > 0 ? fall + 6 : d.live - 4) };
                    for (int k = 0; k < at.Length; k++)
                    {
                        t0 = Time.realtimeSinceStartup;
                        while (w.frame - from < at[k] && Time.realtimeSinceStartup - t0 < 15) yield return null;
                        yield return Shot("hazard_" + id + "_" + (k + 1));
                    }
                    game.QuitToMenu();
                    yield return Wait(0.5f);
                }
                game.stageId = was; game.stageLayout = wasLayout;
                game.SaveSetup();
            }

            // The song's name plate, as when a song starts.
            IEnumerator Song(string name)
            {
                if (game.music?.Now == null) { Debug.LogWarning("[UIShots] no song playing for " + name); yield break; }
                game.music.startedAt = Time.unscaledTime;
                yield return Wait(1);
                yield return Shot(name);
            }

            // One step of a routine and the ones inside it.
            readonly Stack<IEnumerator> flat = new Stack<IEnumerator>();
            bool Flat(IEnumerator top, out object wait)
            {
                if (flat.Count == 0) flat.Push(top);
                wait = null;
                while (flat.Count > 0)
                {
                    if (!flat.Peek().MoveNext()) { flat.Pop(); continue; }
                    if (flat.Peek().Current is IEnumerator sub) { flat.Push(sub); continue; }
                    wait = flat.Peek().Current;
                    return true;
                }
                return false;
            }

            // The rules by controller: RB opens them over the stage card, every row steps, B closes, A fights by them.
            IEnumerator Rules(UnityEngine.InputSystem.Gamepad pad)
            {
                object Get(string f) => ui.GetType().GetField(f, Any).GetValue(ui);
                IEnumerator Tap(UnityEngine.InputSystem.LowLevel.GamepadButton b)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(b));
                    yield return Wait(0.08f);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                    yield return Wait(0.12f);
                }
                const UnityEngine.InputSystem.LowLevel.GamepadButton A = UnityEngine.InputSystem.LowLevel.GamepadButton.East, B = UnityEngine.InputSystem.LowLevel.GamepadButton.South, // (confirm and back, as the game lays them out)
                   
                    RB = UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder, Up = UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp, Down = UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown,
                    Left = UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft, Right = UnityEngine.InputSystem.LowLevel.GamepadButton.DpadRight;
                // (a warning: an error could pause the editor, and the run with it)
                void Check(string what, bool ok) { if (ok) Debug.Log("[UIShots] ok: " + what); else Debug.LogWarning("[UIShots] WRONG: " + what + " (focus " + Get("hubFocus") + ", " + RulePresets.Current.Summary + ")"); }
                void Ready() { var p = (PickFlow)Get("pick"); for (int s = 0; s < p.Count; s++) { p.seats[s].pick = p.slots[s] ?? p.slots[0]; p.seats[s].ready = true; } }
                Set("hubTitle", false);
                Set("hubLastPad", pad);
                Set("hubLastKeys", false);
                RulePresets.All.Clear();
                RulePresets.All.Add(MatchRules.Parse("STANDARD\t0\t3\t0\t0\t1\t10\t0\t0\tsupers\t0\t0")); // (no surge; saved on CLASSIC movement, from when that was a rule)
                RulePresets.Pick(0);

                ui.GetType().GetMethod("OpenPick", Any).Invoke(ui, new[] { true, ScreenOf("HubTraining") });
                yield return Wait(1.5f);
                Ready();
                yield return Wait(1);
                yield return Tap(RB);
                Check("training has no rules to open", !(bool)Get("pickRules"));
                yield return Shot("rules_training");
                ui.GetType().GetMethod("OpenPick", Any).Invoke(ui, new[] { false, ScreenOf("HubPlay") });
                yield return Wait(1);
                yield return Tap(RB);
                Check("not before everyone is ready", !(bool)Get("pickRules"));
                Ready();
                yield return Wait(1);
                yield return Shot("rules_card");
                yield return Tap(RB);
                Check("RB opens the rules", (bool)Get("pickRules"));
                yield return Wait(0.4f);
                yield return Shot("rules_open");
                Moves();
                var r = RulePresets.Current;
                yield return Tap(Down); yield return Tap(Right); yield return Tap(Right);
                Check("stocks 3 to 5", r.stocks == 5);
                yield return Tap(Down); yield return Tap(Right);
                Check("time limit 1:00", r.minutes == 1);
                yield return Tap(Down); yield return Tap(A);
                Check("surge on with A", r.surge);
                yield return Tap(Down); yield return Tap(Right);
                Check("surge fast", r.surgeSpeed == 2);
                yield return Tap(Down); yield return Tap(Right);
                Check("supers", r.meterMode == 1);
                yield return Tap(Down); yield return Tap(Right);
                Check("launch 1.1x", r.launchTenths == 11);
                yield return Wait(0.4f);
                yield return Shot("rules_changed");
                yield return Tap(B);
                Check("B closes the rules, still ready", !(bool)Get("pickRules") && ((PickFlow)Get("pick")).AllReady);
                Set("pickRulesClick", true); // (the stage card's RULES, by the mouse)
                yield return Wait(0.2f);
                Check("a click opens them too", (bool)Get("pickRules"));
                yield return Tap(Up);
                Check("up to RULE SET", (string)Get("hubFocus") == "ruSET");
                Set("hubFocus", "ruNew");
                yield return Tap(A);
                Check("NEW SET", RulePresets.All.Count == 2 && RulePresets.CurrentIndex == 1);
                Set("hubFocus", "ruDelete");
                yield return Tap(A);
                Check("DELETE SET asks first", RulePresets.All.Count == 2);
                yield return Shot("rules_delete");
                yield return Tap(A);
                Check("DELETE SET", RulePresets.All.Count == 1);
                Set("hubFocus", "ruNew");
                yield return Tap(Right);
                Check("NEW SET right to DONE", (string)Get("hubFocus") == "ruDone");
                Set("hubFocus", "ruBATTLE");
                yield return Tap(A);
                yield return Wait(0.4f);
                Check("a time battle, 1:00 up to 3:00", r.timed && r.minutes == 3);
                yield return Shot("rules_time");
                yield return Tap(A);
                yield return Tap(Down); yield return Tap(Down); yield return Tap(Right);
                Set("hubFocus", "ruDone");
                yield return Tap(A);
                Check("DONE closes, no match started", !(bool)Get("pickRules") && (float)Get("vsAt") < 0);
                ui.GetType().GetMethod("PickAdd", Any).Invoke(ui, null);
                ui.GetType().GetMethod("PickAdd", Any).Invoke(ui, null);
                Ready();
                yield return Wait(1);
                yield return Shot("rules_card_four");
                yield return Tap(A);
                float t0 = Time.realtimeSinceStartup;
                while (game.world == null && Time.realtimeSinceStartup - t0 < 40) yield return null;
                yield return Wait(1);
                var w = game.world;
                Check("the match: 5 stocks each, 1:00, surge", w != null && w.fighters.TrueForAll(f => f.stocks == 5) && game.Rules.TimeLimitSeconds == 60 && game.Rules.surge);
                Check("a set saved on CLASSIC movement plays SNAP", Sim.MovementFeel.Presets[Sim.MovementFeel.Current].name == "SNAP");
                game.QuitToMenu();
                yield return Wait(2);

                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubOnline"), 1 });
                Set("onlineTab", 0);
                yield return Wait(1.2f);
                Set("hubFocus", "online0");
                yield return Wait(0.3f);
                yield return Shot("online_find");
                Moves();
                yield return Tap(Up); yield return Tap(Right); yield return Tap(Right); yield return Tap(Right);
                Check("the PREFERRED RULES tab opens", (int)Get("onlineTab") == 3);
                yield return Tap(Down); yield return Tap(Down); yield return Tap(Right);
                Check("online stocks 4, local ones left alone", RulePresets.Online.stocks == 4 && r.stocks == 5);
                yield return Wait(0.4f);
                yield return Shot("online_rules");
                Moves();
                RulePresets.Load(3);
                Check("kept after a restart", RulePresets.Online.stocks == 4);
                Set("hubFocus", "ruReset");
                yield return Tap(A);
                Check("RESET", RulePresets.Online.stocks == 3);
                ui.GetType().GetMethod("OpenRules", Any).Invoke(ui, new[] { ScreenOf("Settings") });
                yield return Wait(1);
                yield return Shot("rules_settings");
            }

            // PLAY, ONLINE, TRAINING, then button mapping with a made-up controller and name (both gone again at the end).
            IEnumerator Modes()
            {
                object Get(string f) => ui.GetType().GetField(f, Any).GetValue(ui);
                IEnumerator On(string focus, float wait, string press = null)
                {
                    if (press != null) Set("hubPress", press);
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < wait;) { Set("hubMouse", false); Set("hubLastInput", 1); if (focus != null) Set("hubFocus", focus); yield return null; }
                }
                Set("hubTitle", false);
                Set("homeId", "grudge");
                foreach (var (page, focus) in new[] { ("HubPlay", "brawl"), ("HubOnline", "online1"), ("HubTraining", "homerun") })
                {
                    ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf(page), 1 });
                    yield return On(focus, 1.6f);
                    yield return Shot("mode_" + page);
                    Moves();
                }
                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubSettings"), 1 });
                var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
                yield return On(null, 0.3f);
                ui.GetType().GetMethod("OpenControls", Any).Invoke(ui, new[] { ScreenOf("HubSettings") });
                yield return On("ml0", 0.6f);
                yield return Shot("map_keyboard");
                Moves();
                int pads = BrawlCircuit.GameInput.Controllers.Pads().Count; // (the made-up one is the last)
                for (int i = 0; i < pads - 1; i++)
                {
                    yield return On("ml" + (i + 1), 0.5f);
                    yield return Shot("map_real" + i);
                    Moves();
                }
                yield return On("ml" + pads, 0.4f);
                yield return On("mapbuttonNorth", 0.4f);
                yield return Shot("map_pad");
                Moves();
                yield return On(null, 0.5f, "mapbuttonNorth");
                yield return Shot("map_jobs");
                Moves();
                Set("popupPath", null);
                BrawlCircuit.GameInput.Controllers.SaveMap(pad, BrawlCircuit.GameInput.Controllers.Standard.Clone());
                yield return On("reset", 0.3f);
                yield return On(null, 0.4f, "reset");
                Debug.Log("[UIShots] from reset: its own buttons gone " + !BrawlCircuit.GameInput.Controllers.HasCustomMap(pad) + ", still open " + ((int)Get("controlsDevice") == pad.deviceId) + ", focus " + Get("hubFocus"));
                var name = new BrawlCircuit.GameInput.ControlPreset { name = "UI SHOTS", map = BrawlCircuit.GameInput.Controllers.Standard.Clone() };
                BrawlCircuit.GameInput.ControlPresets.All.Add(name);
                yield return On("ml" + (BrawlCircuit.GameInput.ControlPresets.All.Count + pads), 0.4f);
                Debug.Log("[UIShots] from list opens " + ((BrawlCircuit.GameInput.ControlPreset)Get("controlsPreset"))?.name);
                yield return On("opt1", 0.4f, "opt1");
                yield return On(null, 0.2f, "mapbuttonNorth");
                yield return On(null, 0.3f, "job4");
                Debug.Log("[UIShots] from name: right stick " + name.rightStick + " (2), Y does " + name.map.ActionOf("buttonNorth") + " (4), list closed " + (Get("popupPath") == null) + ", focus " + Get("hubFocus"));
                yield return On("opt1", 0.4f);
                yield return Shot("map_name");
                Moves();
                yield return On("rename", 0.5f, "rename");
                yield return Shot("map_typing");
                var typing = Get("mapName");
                typing.GetType().GetField("typing").SetValue(typing, false);
                yield return On("delete", 0.3f, "delete");
                yield return Shot("map_delete");
                yield return On(null, 0.4f, "delete");
                Debug.Log("[UIShots] from delete: gone " + !BrawlCircuit.GameInput.ControlPresets.All.Contains(name) + ", focus " + Get("hubFocus"));
                BrawlCircuit.GameInput.ControlPresets.All.Remove(name);
                BrawlCircuit.GameInput.ControlPresets.Save();
                UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
                yield return On(null, 0.4f);
                ui.GetType().GetMethod("HubBack", Any).Invoke(ui, null);
                ui.GetType().GetMethod("HubBack", Any).Invoke(ui, null);
                Debug.Log("[UIShots] from back: on " + Get("screen"));
                // the character select's names, whose typing is shared with RENAME
                ui.GetType().GetMethod("OpenPick", Any).Invoke(ui, new[] { false, ScreenOf("HubPlay") });
                yield return Wait(1.5f);
                var menu = ((Array)Get("tagMenus")).GetValue(0);
                foreach (var f in new[] { "open", "typing" }) menu.GetType().GetField(f).SetValue(menu, true);
                yield return Wait(0.4f);
                yield return Shot("map_select");
            }

            // The first lesson: the card that offers it, a plate for every step (on the keyboard, some on a controller), the end.
            IEnumerator Lesson()
            {
                Set("hubTitle", false);
                Set("lessonOffer", true);
                yield return Wait(2);
                yield return Shot("lesson_offer");
                Set("lessonOffer", false);
                Set("hubLastKeys", true);
                ui.GetType().GetMethod("StartLesson", Any).Invoke(ui, null);
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 45 && (game.world == null || game.world.phase != "playing" || game.world.phaseFrame < 30);) yield return null;
                var l = (BrawlCircuit.Sim.FirstLesson)game.run;
                for (int i = 0; i < BrawlCircuit.Sim.FirstLesson.Steps.Length; i++)
                {
                    l.count = Mathf.Min(l.Need - 1, l.Need / 2);
                    yield return Wait(0.6f);
                    yield return Shot("lesson_" + i);
                    if (i == 2)
                    {
                        l.praise = 50;
                        yield return Wait(0.3f);
                        yield return Shot("lesson_nice");
                        l.praise = 0;
                    }
                    l.Skip(game.world);
                }
                yield return Wait(0.9f);
                yield return Shot("lesson_over");
                yield return Wait(3);
                Debug.Log("[UIShots] from the lesson's end: " + game.mode + ", run " + (game.run == null ? "gone" : "still on"));
                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubTraining"), 1 });
                yield return Wait(1.5f);
                yield return Shot("mode_HubTraining");
            }

            object Call(string method, params object[] with) => ui.GetType().GetMethod(method, Any).Invoke(ui, with);

            // Until the match is being fought (its entrances skipped).
            IEnumerator Fighting(float into = 0.6f)
            {
                yield return Wait(1);
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 45 && (game.world == null || game.world.phase != "playing");)
                {
                    if (game.world != null && game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                yield return Wait(into);
            }

            // ARCADE: its page, the staircase, each kind of fight, the points, a loss, the champion and the ending.
            IEnumerator Arcade()
            {
                Set("hubTitle", false);
                Set("modeFighter", "echo");
                Call("HubGo", ScreenOf("HubTraining"), 1);
                yield return Wait(1.5f);
                yield return Shot("arc_modes");
                Call("HubGo", ScreenOf("HubArcade"), 1);
                yield return Wait(1.5f);
                yield return Shot("arc_page");
                var arc = (BrawlCircuit.Sim.ArcadeRun)Call("StartArcade", "echo", 1, 7u);
                yield return Wait(1.6f);
                yield return Shot("arc_stairs0");
                for (int i = 0; i < arc.stops.Count; i++)
                {
                    if (i == 3 || i == 6) { yield return Wait(1.2f); yield return Shot("arc_stairs" + i); }
                    Call("ArcFight");
                    yield return Fighting(i == 2 ? 1 : 2.5f);
                    yield return Shot("arc_fight" + i + "_" + arc.Now.kind);
                    if (arc.Now.kind == "boss")
                    {
                        var b = game.world.fighters[game.world.fighters.Count - 1];
                        b.hp = b.hpMax * 0.5;
                        yield return Wait(0.25f);
                        yield return Shot("arc_rage");
                        yield return Wait(1);
                        yield return Shot("arc_rage2");
                        game.world.Finish(b.port);
                        yield return Wait(3.6f);
                        yield return Shot("arc_lost");
                        arc.Again();
                        Call("ArcFight");
                        yield return Fighting();
                    }
                    if (i == 0)
                    {
                        game.paused = true;
                        yield return Wait(0.4f);
                        yield return Shot("arc_pause");
                        game.paused = false;
                    }
                    game.world.Finish(0);
                    yield return Wait(i == 6 ? 9 : 4.2f);
                    if (i == 6) break;
                    if (i == 0 || i == 2) yield return Shot("arc_tally" + i);
                    arc.Climb();
                    Call("ArcView");
                }
                yield return Shot("arc_podium");
                game.LeaveRun();
                yield return Wait(2.2f);
                yield return Shot("arc_ending");
                foreach (var who in new[] { "darwin", "duddud", "grudge", "kaiser", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick", "jackpot", "kurenai", "morana" })
                {
                    typeof(BrawlCircuit.Sim.ArcadeRun).GetField("you").SetValue(arc, who);
                    yield return Wait(0.2f);
                    yield return Shot("arc_ending_" + who);
                }
            }

            // REPLAYS: a short match played out by computers and kept, its row and card, the match again with the bar over it, a jump
            // to a knockout, a clip saved, and that the match watched ends as the one played did.
            // STORY: the map at the start, half way and done; talks; a fight with copies; both giants; a loss; the next chapter opening.
            IEnumerator StoryShots()
            {
                Set("hubTitle", false);
                PlayerPrefs.SetInt("bc.story.done", 0);
                Call("HubGo", ScreenOf("HubPlay"), 1);
                yield return Wait(1.5f);
                yield return Shot("story_play");
                Set("hubPress", "story"); // (marked SOON: a word about it and nothing more; else its map)
                yield return Wait(0.6f);
                Debug.Log("[UIShots] STORY pressed: on " + ui.GetType().GetField("screen", Any).GetValue(ui));
                yield return Shot("story_press");
                Call("HubGo", ScreenOf("HubStory"), 1);
                yield return Wait(1.5f);
                yield return Shot("story_map0");
                foreach (int i in new[] { 0, 1, 3, 6, 8, 9 })
                {
                    PlayerPrefs.SetInt("bc.story.done", i);
                    Call("StoryStart", i);
                    yield return Wait(2.6f);
                    yield return Shot("story_talk" + i + "a");
                    if (i == 1 || i == 3 || i == 8) { Set("talkAt", i == 3 ? 3 : 2); Set("talkSince", Time.unscaledTime); yield return Wait(0.9f); yield return Shot("story_talk" + i + "b"); }
                    Call("StoryBack");
                    yield return Fighting(i == 0 ? 1 : 2.2f);
                    yield return Shot("story_fight" + i);
                    if (i == 0)
                    {
                        game.paused = true;
                        yield return Wait(0.4f);
                        yield return Shot("story_pause");
                        game.paused = false;
                        game.world.Finish(1);
                        yield return Wait(4);
                        yield return Shot("story_lost");
                        Call("StoryStart", i);
                        Call("StoryBack");
                        yield return Fighting(0.5f);
                    }
                    game.world.Finish(0);
                    yield return Wait(4.6f);
                    yield return Shot("story_after" + i);
                    Call("StoryBack");
                    yield return Wait(1.4f);
                    yield return Shot("story_map" + (i + 1));
                }
            }

            // ITEMS: coming down, lying there, carried, thrown, used, going off.
            IEnumerator Items()
            {
                int had = game.Rules.items;
                bool danger = game.Rules.hazards;
                game.Rules.items = 1;
                game.Rules.hazards = false;
                foreach (var stage in new[] { "arena_v2", "redrock" })
                {
                    game.players.Clear();
                    foreach (var who in new[] { "darwin", "kroakus" }) game.players.Add(new PlayerSetup { charId = who, control = who == "darwin" ? "kbA" : "kbB", cpuLevel = 1 });
                    game.teamBattle = game.training = false;
                    game.stageId = stage; game.stageLayout = "";
                    game.StartMatch();
                    yield return Fighting(0.5f);
                    var w = game.world;
                    w.itemClock = 100000;
                    var (a, b) = (w.fighters[0], w.fighters[1]);
                    var (x1, x2, top) = w.SolidFloor();
                    double mid = (x1 + x2) / 2;
                    a.x = mid - 62; b.x = mid + 62; a.y = b.y = top + 1; a.vx = b.vx = 0; a.facing = 1; b.facing = -1;
                    for (int k = 0; k < 6; k++) w.DropStageItem(k, mid - 40 + 16 * k);
                    yield return Wait(1.75f);
                    yield return Shot("items_" + stage + "_fall");
                    yield return Wait(1.9f);
                    yield return Shot("items_" + stage + "_lying");
                    // each in the hand of one of them, then thrown
                    foreach (var kind in new[] { 3, 4 })
                    {
                        a.x = mid - 34; b.x = mid + 26; a.y = b.y = top; a.vx = b.vx = 0; a.facing = 1;
                        w.stageItems.RemoveAll(i => i.kind < 3 || i.kind == 5);
                        var it = w.stageItems.Find(i => i.kind == kind);
                        if (it == null) continue;
                        it.holder = 0; it.grounded = false; it.chute = false; a.carry = it.uid;
                        yield return Wait(0.7f);
                        yield return Shot("items_" + stage + "_hold" + kind);
                        a.EnterState(BrawlCircuit.Sim.FState.ATTACK, "itemThrow");
                        a.stateFrame = 0;
                        int from = w.frame;
                        while (w.frame - from < 11) yield return null;
                        yield return Shot("items_" + stage + "_fly" + kind);
                        for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 4 && !w.events.Exists(e => e.type == "itemHit" || e.type == "itemBoom");) yield return null;
                        from = w.frame;
                        while (w.frame - from < 3 && Time.timeScale > 0) yield return null;
                        yield return Shot("items_" + stage + "_hit" + kind);
                        yield return Wait(2.5f);
                    }
                    a.percent = 60; a.x = mid - 30; a.y = top; a.vx = 0; b.x = mid + 50; b.y = top;
                    w.stageItems.Clear();
                    foreach (var kind in new[] { 0, 5, 2 })
                    {
                        var it = w.DropStageItem(kind, a.x + 1);
                        it.y = a.y; it.chute = false; it.grounded = true;
                        yield return Wait(0.22f);
                        yield return Shot("items_" + stage + "_use" + kind);
                        yield return Wait(1.2f);
                    }
                    game.QuitToMenu();
                    yield return Wait(0.5f);
                }
                yield return TeamUltimate();
                game.Rules.items = had;
                game.Rules.hazards = danger;
                game.SaveSetup();
            }

            // The first one's ultimate with a cutscene of its own: the one caught, their damage card climbing. frames: when to shoot it, instead of just after each hit.
            IEnumerator Cutscene(string[] two, int[] frames = null)
            {
                var spec = GameData.Character(two[0]).breaker;
                if (spec == null || spec.scene == null) yield break;
                game.players.Clear();
                for (int i = 0; i < 2; i++) game.players.Add(new PlayerSetup { charId = two[i], control = i == 0 ? "kbA" : "kbB", team = i });
                game.teamBattle = game.training = false;
                game.StartMatch();
                yield return Fighting(0.5f);
                var w = game.world;
                w.StartScene(w.fighters[0], w.fighters[1]);
                for (int k = 0; k < (frames != null ? frames.Length : spec.sceneHits.Count); k += frames != null ? 1 : 2)
                {
                    int at = frames != null ? frames[k] : spec.sceneHits[k].f + 4;
                    while (w.breakerBy >= 0 && w.breakerFrame < at) yield return null;
                    Time.timeScale = 0;
                    yield return Shot(frames != null ? $"scene_{two[0]}_{at:0000}" : "with_scene_" + k);
                    Time.timeScale = 1;
                }
                game.QuitToMenu();
                yield return Wait(0.5f);
            }

            IEnumerator Replays()
            {
                object Get(string f) => ui.GetType().GetField(f, Any).GetValue(ui);
                if (Directory.Exists(GameLoop.ReplayFolder)) foreach (var f in Directory.GetFiles(GameLoop.ReplayFolder)) File.Delete(f);
                Set("hubTitle", false);
                int stocks = game.Rules.stocks;
                game.players.Clear();
                foreach (var who in new[] { "grudge", "kaiser", "echo", "kroakus" }) game.players.Add(new PlayerSetup { charId = who, control = "cpu", cpuLevel = 9 });
                game.teamBattle = game.training = false;
                game.stageId = "canopy";
                game.Rules.stocks = 1;
                game.StartMatch();
                game.Rules.stocks = stocks;
                yield return Fighting();
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 150 && game.world.phase != "gameover";) yield return null;
                ulong ended = 0;
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 20 && (!Directory.Exists(GameLoop.ReplayFolder) || Directory.GetFiles(GameLoop.ReplayFolder).Length == 0);) yield return null;
                var made = Directory.GetFiles(GameLoop.ReplayFolder);
                Debug.Log("[UIShots] replays kept: " + made.Length + (made.Length > 0 ? ", " + new FileInfo(made[0]).Length + " bytes" : ""));
                if (made.Length == 0) yield break;
                var bytes = File.ReadAllBytes(made[0]);
                ended = BrawlCircuit.Sim.Replay.Read(bytes).end;
                game.QuitToMenu();
                yield return Wait(1);
                // (made-up ones to fill the list: the same match on other days, an old version's among them)
                for (int i = 1; i < 9; i++)
                {
                    var r = BrawlCircuit.Sim.Replay.Read(bytes);
                    r.when -= TimeSpan.FromHours(7 * i + i * i).Ticks;
                    r.saved = i % 4 == 2;
                    r.winner = i % 4;
                    if (i == 5) r.data++;
                    if (i % 3 == 1) r.cfg.stageId = "redrock";
                    File.WriteAllBytes(Path.Combine(GameLoop.ReplayFolder, "made" + i + ".bcr"), r.Bytes());
                }
                Set("statsTab", 3);
                Call("HubGo", ScreenOf("HubStats"), 1);
                Set("hubFocus", "stab3");
                yield return Wait(1.5f);
                Set("hubFocus", "rep1");
                yield return Wait(0.4f);
                yield return Shot("rep_list");
                Set("hubPress", "rep0");
                yield return Wait(0.6f);
                yield return Shot("rep_card");
                Set("hubPress", "modalWatch");
                yield return Fighting(0.1f);
                Set("repTouched", Time.unscaledTime + 60);
                game.SeekReplay(600);
                yield return Wait(1);
                yield return Shot("rep_watch");
                game.replayHold = true;
                yield return Wait(0.3f);
                yield return Shot("rep_hold");
                Set("repTouched", 0f);
                game.SeekReplay(game.watching.kos.Count > 0 ? game.watching.kos[0].tick + 60 : 900);
                game.replayHold = false;
                yield return Wait(0.8f);
                yield return Shot("rep_ko");
                float t0 = Time.realtimeSinceStartup;
                game.SaveClip();
                yield return null;
                while (game.ClipDone >= 0 && Time.realtimeSinceStartup - t0 < 120) yield return null;
                Debug.Log("[UIShots] clip in " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s: " + (game.lastClip == null ? "none" : new FileInfo(game.lastClip).Length + " bytes, " + game.lastClip));
                yield return Shot("rep_saved");
                game.SeekReplay(game.watching.ticks.Count);
                Debug.Log("[UIShots] the replay ended the same: " + (BrawlCircuit.Sim.WorldHash.Of(game.world) == ended));
                game.SeekReplay(game.watching.ticks.Count / 2);
                game.replayHold = false;
                game.replaySpeed = 4;
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 60 && game.replayAt < game.watching.ticks.Count;) yield return null;
                Debug.Log("[UIShots] and played at x 4 too: " + (BrawlCircuit.Sim.WorldHash.Of(game.world) == ended));
                yield return Shot("rep_end");
            }

            // HOME-RUN: its page, the ten seconds, the bag on its way, and how it ends.
            IEnumerator HomeRunShots()
            {
                Set("hubTitle", false);
                Set("modeFighter", "echo");
                Call("HubGo", ScreenOf("HubHomeRun"), 1);
                yield return Wait(1.5f);
                yield return Shot("hr_page");
                Call("StartHomeRun", "echo");
                yield return Fighting(1.2f);
                yield return Shot("hr_hit");
                var bag = game.world.fighters[1];
                for (int go = 0; go < 3; go++)
                {
                    var h = (BrawlCircuit.Sim.HomeRun)game.run;
                    bag = game.world.fighters[1];
                    bag.percent = 90 + go * 40;
                    if (go == 2) { h.left = 100; yield return Wait(0.5f); yield return Shot("hr_late"); }
                    if (go < 2)
                    {
                        BrawlCircuit.Sim.Combat.StartLaunch(game.world, bag, 0, new BrawlCircuit.Sim.PendingLaunch { kb = 185 + go * 70, angle = 42 }, 4);
                        for (int i = 0; i < 400 && h.phase == "hit"; i++) yield return null;
                        yield return Wait(0.1f);
                        yield return Shot("hr_away" + go);
                        yield return Wait(1);
                        yield return Shot("hr_fly" + go);
                        yield return Wait(1.6f);
                        yield return Shot("hr_far" + go);
                    }
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 25 && game.world.phase != "gameover";) yield return null;
                    yield return Wait(1);
                    yield return Shot("hr_end" + go);
                    if (go < 2) { game.StartMatch(); yield return Fighting(); }
                }
                game.LeaveRun();
                yield return Wait(1.5f);
                yield return Shot("hr_back");
            }

            // Teams in local play: the select with four, each way of pairing them, the VS screen, the match and its end.
            IEnumerator Teams()
            {
                object Get(string f) => ui.GetType().GetField(f, Any).GetValue(ui);
                Set("hubTitle", false);
                ui.GetType().GetMethod("OpenPick", Any).Invoke(ui, new[] { false, ScreenOf("HubPlay") });
                yield return Wait(1);
                var pick = (BrawlCircuit.Sim.PickFlow)Get("pick");
                pick.Add();
                pick.Add();
                var who = new[] { "grudge", "kaiser", "echo", "kroakus" };
                for (int s = 0; s < 4; s++) { pick.seats[s].pick = who[s]; pick.seats[s].ready = true; }
                yield return Wait(1.5f);
                yield return Shot("teams_ffa");
                ui.GetType().GetMethod("NextTeams", Any).Invoke(ui, null);
                yield return Wait(0.6f);
                yield return Shot("teams_12");
                ui.GetType().GetMethod("NextTeams", Any).Invoke(ui, null);
                yield return Wait(0.6f);
                yield return Shot("teams_13");
                ui.GetType().GetMethod("PickStart", Any).Invoke(ui, null);
                Set("vsAt", Time.unscaledTime);
                yield return Wait(1.6f);
                yield return Shot("teams_vs");
                Set("vsAt", -1f);
                yield return Match("team", who);
                yield return Results("team", 3, who);
            }

            // SETTINGS and STATS: each tab, a volume stepped (and put back), no matches and made-up ones (never saved).
            IEnumerator Pages()
            {
                object Get(string f) => ui.GetType().GetField(f, Any).GetValue(ui);
                IEnumerator On(string focus, float wait)
                {
                    for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < wait;) { Set("hubMouse", false); Set("hubFocus", focus); yield return null; }
                }
                Set("hubTitle", false);
                Set("homeId", "kaiser");
                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubSettings"), 1 });
                yield return On("tab0", 2);
                yield return Shot("set_display");
                Moves();
                bool calm = game.reducedMotion;
                Set("hubPress", "calm");
                yield return On("calm", 0.3f);
                Debug.Log("[UIShots] from reduced motion " + calm + " to " + game.reducedMotion);
                game.SetReducedMotion(calm);
                yield return On("tab1", 0.4f);
                yield return On("gfx0", 0.5f);
                yield return Shot("set_quality");
                Moves();
                yield return On("tab2", 0.4f);
                float was = game.crowdVolume;
                Set("hubSide", was > 0.5f ? -1 : 1);
                Set("hubSideId", "vol4");
                yield return On("vol4", 0.5f);
                Debug.Log("[UIShots] from crowd volume " + was + " to " + game.crowdVolume + ", kept as " + PlayerPrefs.GetFloat("bc.crowdVolume", -1));
                yield return Shot("set_audio");
                game.crowdVolume = was;
                game.ApplySound();
                yield return On("tab3", 0.5f);
                yield return On("mapping", 0.4f);
                yield return Shot("set_controls");
                Moves();
                var hs = ui.GetType().GetField("hubStats", Any);
                var kept = Get("hubStats");
                hs.SetValue(ui, JsonUtility.FromJson("{}", hs.FieldType));
                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubStats"), 1 });
                yield return On("stab0", 1.5f);
                yield return Shot("stats_none");
                string M(string mode, string who, bool win, int kos) => "{\"mode\":\"" + mode + "\",\"fighter\":\"" + who + "\",\"win\":" + (win ? "true" : "false") + ",\"kos\":" + kos + "}";
                hs.SetValue(ui, JsonUtility.FromJson("{\"matches\":[" + string.Join(",", M("BRAWL", "grudge", true, 3), M("BRAWL", "darwin", false, 1), M("TRAINING", "echo", true, 4),
                    M("BRAWL", "grudge", true, 3), M("BRAWL", "duddud", false, 0), M("BRAWL", "kaiser", true, 12), M("BRAWL", "grudge", false, 2), M("TRAINING", "echo", true, 5)) + "]}", hs.FieldType));
                yield return On("stab0", 2);
                yield return Shot("stats_all");
                Moves();
                yield return On("stab2", 2);
                yield return Shot("stats_training");
                hs.SetValue(ui, kept);
            }

            // CUSTOMIZE: each tab, an emote part way through, SOCIAL with a changed icon, and where the stick leads.
            // CUSTOMIZE with `who` in the room (null: whoever is) and the focus held on one thing for a while.
            IEnumerator On(string who, string focus, float wait)
            {
                if (who != null) { Set("customId", who); yield return Wait(1.4f); }
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < wait;) { Set("hubMouse", false); Set("hubFocus", focus); yield return null; }
            }

            // CUSTOMIZE > KO: a new player's (locked ones, one of them pressed), one picked and applied, every effect as it plays,
            // and the tab with reduced motion; then real knockouts, one off each side, each with the effect of whoever did it.
            IEnumerator KoEffects()
            {
                var kept = new Dictionary<string, string>();
                foreach (var k in new[] { "bc.hub.stats", "bc.cos.darwin.ko", "bc.cos.finn.ko", "bc.cos.scourge.ko" }) kept[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null;
                foreach (var k in kept.Keys) PlayerPrefs.DeleteKey(k);
                Set("hubStats", null);
                Set("hubTitle", false);
                Set("customId", "darwin");
                Call("HubGo", ScreenOf("HubCustom"), 1);
                yield return Wait(2);
                yield return On(null, "ctab4", 0.6f);
                yield return Shot("ko_new");
                Moves();
                yield return On(null, "ko0", 0.35f);
                yield return Shot("ko_locked");
                Set("hubPress", "ko6");
                yield return On(null, "ko6", 0.3f);
                yield return Shot("ko_locked_pressed");
                yield return On(null, "ko2", 1.2f);
                Set("hubPress", "ko2");
                yield return On(null, "ko2", 0.25f);
                yield return Shot("ko_picked");
                yield return On(null, "apply", 0.4f);
                yield return Shot("ko_apply");
                Set("hubPress", "apply");
                yield return Wait(0.4f); // (not held on APPLY: it hands the focus to the one now in use)
                yield return Shot("ko_applied");
                var at = ui.GetType().GetField("hubFocus", Any).GetValue(ui) as string;
                if (at != "ko2") Debug.LogWarning("[UIShots] WRONG: after APPLY the focus is on " + at);
                if (PlayerPrefs.GetString("bc.cos.darwin.ko") != "fire") Debug.LogWarning("[UIShots] WRONG: APPLY didn't keep the KO effect");
                GameUI.allLooks = true;
                for (int i = 1; i < 7; i++) { yield return On(null, "ctab4", 0.2f); yield return On(null, "ko" + i, 0.36f); yield return Shot("ko_play_" + i); }
                foreach (var id in GameData.CharacterOrder)
                {
                    yield return On(id, "ctab4", 0.5f);
                    yield return On(null, "ko0", 0.36f);
                    yield return Shot("ko_own_" + id);
                    if (id != "darwin") continue;
                    Set("hubPress", "ko0");
                    yield return On(null, "ko0", 1.2f);
                    yield return Shot("ko_own_picked");
                }
                game.reducedMotion = true;
                yield return On(null, "ctab4", 0.2f);
                yield return On(null, "ko0", 0.4f);
                yield return Shot("ko_calm");
                game.reducedMotion = false;
                foreach (var k in new[] { "bc.cos.finn.ko", "bc.cos.scourge.ko" }) PlayerPrefs.SetString(k, "own");
                foreach (var pair in new[] { new[] { "finn", "jackpot" }, new[] { "scourge", "kurenai" } })
                {
                    game.players.Clear();
                    for (int i = 0; i < 2; i++) game.players.Add(new PlayerSetup { charId = pair[i], control = i == 1 ? "cpu" : "kbA", cpuLevel = 1 });
                    game.teamBattle = game.training = false;
                    game.StartMatch();
                    float t0 = Time.realtimeSinceStartup;
                    while ((game.world == null || game.world.phase != "playing") && Time.realtimeSinceStartup - t0 < 45)
                    {
                        if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                        yield return null;
                    }
                    yield return Wait(1);
                    for (int i = 0; i < 2; i++)
                    {
                        var f = game.world.fighters[1 - i];
                        var blast = game.world.Stage.blast;
                        f.lastHitBy = i;
                        bool side = pair[0] == "finn";
                        f.x = side ? (i == 0 ? blast.left - 5 : blast.right + 5) : 0;
                        f.y = side ? 60 : i == 0 ? blast.bottom - 5 : blast.top + 5;
                        f.grounded = false;
                        f.EnterStateDeferred(FState.AIR);
                        int lives = f.stocks;
                        if (!side && i == 1) f.kby = 4; // (only a hit takes anybody out over the top)
                        for (float t = Time.realtimeSinceStartup; f.stocks == lives && Time.realtimeSinceStartup - t < 3;) yield return null;
                        if (f.stocks == lives) Debug.LogWarning("[UIShots] WRONG: no knockout");
                        yield return Wait(0.12f);
                        yield return Shot("ko_match_" + pair[i] + "_1");
                        yield return Shot("ko_match_" + pair[i] + "_2");
                        yield return Wait(4);
                    }
                    game.QuitToMenu();
                    yield return Wait(1);
                }
                GameUI.allLooks = false;
                foreach (var k in kept.Keys) if (kept[k] == null) PlayerPrefs.DeleteKey(k); else PlayerPrefs.SetString(k, kept[k]);
                PlayerPrefs.Save();
            }

            IEnumerator Customize()
            {
                Set("hubTitle", false);
                var args = Environment.GetCommandLineArgs();
                int some = Array.IndexOf(args, "-fighters"); // -customOnly -fighters scourge,maverick: their room and every look, and one that changes colour all the way round
                if (some >= 0)
                {
                    GameUI.allLooks = true;
                    foreach (var id in args[some + 1].Split(','))
                    {
                        Set("customId", id);
                        ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubCustom"), 1 });
                        yield return Wait(3);
                        yield return Shot("cust_room_" + id);
                        var skins = BrawlCircuit.View.ModelLibrary.Profiles[id].skins;
                        for (int a = 1; a <= skins.Count; a++)
                            for (int n = 0; n < (skins[a - 1].flow != null ? 6 : 1); n++)
                            {
                                float wait = n == 0 ? 1.2f : 2.25f; // (and the quarter of a second a picture takes)
                                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < wait;) { Set("hubMouse", false); Set("hubFocus", "col" + a); yield return null; }
                                yield return Shot("cust_look_" + id + "_" + a + (n > 0 ? "_" + n : ""));
                            }
                    }
                    yield break;
                }
                Set("customId", "darwin");
                ui.GetType().GetMethod("HubGo", Any).Invoke(ui, new[] { ScreenOf("HubCustom"), 1 });
                yield return Wait(2);
                yield return Shot("cust_skins");
                Moves();
                yield return On("echo", "ctab2", 0.5f);
                yield return On(null, "emote1", 0.3f);
                Set("hubPress", "emote1");
                yield return On(null, "emote1", 0.7f);
                yield return Shot("cust_emotes");
                yield return On(null, "ctab4", 0.4f);
                yield return On(null, "ko1", 0.35f);
                yield return Shot("cust_ko");
                Moves();
                foreach (var id in new[] { "grudge", "morana", "cairn", "finn", "echo" }) // (INFO: a quote only, a whole one, no country, nothing yet, the most jumps)
                {
                    yield return On(id, "ctab3", 0.5f);
                    yield return Shot("cust_info_" + id);
                }
                Moves();
                // SOCIAL, by pressing the player's card
                yield return On(null, "navProfile", 0.4f);
                yield return Shot("social_card_focused");
                Set("hubPress", "navProfile");
                yield return On(null, "prof0", 1.2f);
                yield return Shot("social");
                Moves();
                yield return On(null, "prof1", 0.3f);
                ((int[])ui.GetType().GetField("profPending", Any).GetValue(ui))[1] = 4;
                yield return On(null, "apply", 0.5f);
                yield return Shot("social_apply");
                Call("HubGo", ScreenOf("HubCustom"), 1);
                if (((int[])ui.GetType().GetField("profPending", Any).GetValue(ui))[1] != -1) Debug.LogWarning("[UIShots] WRONG: leaving SOCIAL kept an unapplied icon");
                yield return On("duddud", "col0", 0.5f);
                Set("custTab", 0);
                yield return On(null, "col0", 0.4f);
                yield return Shot("cust_koko");
                foreach (var id in new[] { "kaiser", "echo", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick", "jackpot", "kurenai", "morana" })
                {
                    yield return On(id, "col0", 1.6f);
                    yield return Shot("cust_room_" + id);
                }
                yield return On("darwin", "col0", 0.3f);
                yield return Shot("cust_glide");
                foreach (var id in new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick", "jackpot", "kurenai", "morana" })
                    for (int a = 1; a < 6; a += Array.IndexOf(Environment.GetCommandLineArgs(), "-looks") > 0 ? 1 : 4)
                    {
                        yield return On(id, "col" + a, a == 1 ? 1.4f : 0.5f);
                        yield return Shot("cust_look_" + id + "_" + a);
                    }
            }

            // A match ended at once with port `win` the winner (-1: nobody): the victory as it lands and as it holds, the way across, the
            // placements, the stats (with nobody's OK, then player 1's).
            IEnumerator Results(string name, int win, params string[] who)
            {
                game.players.Clear();
                for (int i = 0; i < who.Length; i++)
                    game.players.Add(new PlayerSetup { charId = who[i], control = i % 2 == 1 ? "cpu" : "kbA", team = name == "team" ? i / 2 : i, cpuLevel = 1, tag = i == 2 ? "COOP" : "" });
                game.teamBattle = name == "team";
                game.training = false;
                game.StartMatch();
                float t0 = Time.realtimeSinceStartup;
                while ((game.world == null || game.world.phase != "playing" || game.world.fighters.Count != who.Length) && Time.realtimeSinceStartup - t0 < 45)
                {
                    if (game.InEntrance) game.GetType().GetMethod("SkipEntrances", Any).Invoke(game, null);
                    yield return null;
                }
                var w = game.world;
                for (int i = 0; i < w.fighters.Count; i++)
                {
                    var s = w.fighters[i].stats;
                    bool won = i == win;
                    s.kos = won ? 3 : i; s.falls = won ? 1 : 3; s.selfDestructs = i == 1 ? 1 : 0;
                    s.damageDealt = 312.4 - i * 41; s.damageTaken = 154.2 + i * 38; s.healing = i * 12.5; s.peakDamage = 141 + i * 9; s.launchDistance = 2210 - i * 300;
                    s.groundFrames = 5400; s.airFrames = 2950; s.attacks = 84 + i * 7; s.attacksLanded = 41 - i * 3; s.grabs = 6; s.throws = 5; s.ledgeGrabs = 3; s.projectiles = i * 8;
                    w.fighters[i].stocks = won ? 2 : 0;
                    if (!won) w.fighters[i].outAt = 1000 + i * 100;
                }
                w.GetType().GetMethod("EndMatch", Any).Invoke(w, new object[] { win });
                while (!game.resultsShown || game.resultsStage == null || !game.resultsStage.WinsShown) yield return null;
                yield return Wait(0.12f);
                yield return Shot("res_" + name + "_1call");
                while (!game.resultsStage.Holding) yield return null;
                yield return Wait(1);
                yield return Shot("res_" + name + "_2hold");
                Set("sweepAt", Time.unscaledTime);
                yield return Wait(0.2f);
                yield return Shot("res_" + name + "_3across");
                yield return Wait(1.6f);
                yield return Shot("res_" + name + "_4placed");
                Set("resPrev", 2); Set("resPhase", 3); Set("resPhaseAt", Time.unscaledTime);
                var ready = (bool[])ui.GetType().GetField("ready", Any).GetValue(ui);
                for (int i = 0; i < ready.Length; i++) ready[i] = i % 2 == 1;
                yield return Wait(1.6f);
                yield return Shot("res_" + name + "_5stats");
                ready[0] = true;
                Set("resScroll", 4);
                yield return Wait(0.4f);
                yield return Shot("res_" + name + "_6ok");
                game.QuitToMenu();
                yield return Wait(0.6f);
            }

            // The crowded states: every gauge showing something.
            static void Dress(SimWorld w)
            {
                w.surge = true;
                double[] pct = { 117, 65, 38, 91 };
                double[] surge = { 84, 52, 100, 18 };
                for (int i = 0; i < w.fighters.Count; i++)
                {
                    var f = w.fighters[i];
                    f.percent = pct[i];
                    f.surge = surge[i];
                    f.stocks = 3 - i % 2;
                    f.honey = 58;
                    f.attitude = 400;
                    f.gauntletR = 4;
                    f.eureka = 2;
                    if (f.charId == "kaiser" || (f.charId == "duddud" && w.fighters.Count == 4)) f.recon = true;
                    if (f.charId == "kaiser") { f.droneLeft = 360; f.droneLevel = 1; w.fighters[0].markTimer = 400; w.fighters[0].markBy = f.port; }
                }
            }
        }
    }
}
