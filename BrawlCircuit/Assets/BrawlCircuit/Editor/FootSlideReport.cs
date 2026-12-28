// Brawl Circuit > Foot Slide Report (in play mode, or -executeMethod BrawlCircuit.EditorTools.FootSlideReport.Run):
// drives every fighter with real stick and button presses through the real rules, draws them as the game does, and measures
// how far each foot on the floor moves along it: none, for a foot that carries the body.
//   -who darwin,finn     which fighters (default: the roster)      -fps 60,144,30   render rates to draw at (default 60)
//   -only run,walk       which scenes                               -film <folder>   also saves pictures of each frame
//   -nosteps             without FighterView.Steps.cs, to compare
//   -out <file>          the report (default Captures/foot-slide.md, with a .csv of every frame beside it)
// A foot is judged by the outermost points of its skin, bone by bone; a point is on the floor within 1.5% of their height.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class FootSlideReport
    {
        public static void Run()
        {
            SessionState.SetBool("footSlide", true);
            EditorSceneManager.OpenScene("Assets/BrawlCircuit/Scenes/CombatVFX_TestArena.unity");
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Brawl Circuit/Foot Slide Report (play mode)")]
        static void Menu()
        {
            if (Application.isPlaying) new GameObject("Foot slide report").AddComponent<FootSlideRunner>();
            else Debug.LogWarning("Foot Slide Report: press Play first.");
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("footSlide", false)) return;
                SessionState.SetBool("footSlide", false);
                Application.runInBackground = true;
                new GameObject("Foot slide report").AddComponent<FootSlideRunner>().quit = true;
            };
        }
    }

    class FootSlideRunner : MonoBehaviour
    {
        public bool quit;

        static (double lx, int buttons, int frames)[] Path(string s) => s.Split(' ').Select(p =>
        {
            var q = p.Split('*');
            string head = q[0];
            int b = 0;
            if (head.EndsWith("j")) { b = Btn.Jump; head = head.TrimEnd('j'); }
            if (head.EndsWith("a")) { b = Btn.Attack; head = head.TrimEnd('a'); }
            return (double.Parse(head, CultureInfo.InvariantCulture), b, int.Parse(q[1]));
        }).ToArray();

        // stick*frames, j: with jump, a: with attack. (A walk is eased into: a flick is a dash.)
        static readonly (string name, string keys)[] Scenes =
        {
            ("slow walk", "0*6 0.35*70 0*24"),
            ("walk", "0*6 0.3*3 0.5*3 0.65*3 0.8*3 1*55 0*24"),
            ("run", "0*6 1*60 0*30"),
            ("tap dash", "0*6 1*5 0*34"),
            ("run turn", "0*6 1*40 -1*44 0*20"),
            ("dash dance", "0*6 1*8 -1*8 1*8 -1*8 1*8 0*24"),
            ("walk turn", "0*6 0.3*3 0.5*3 0.7*28 0*1 -0.3*3 -0.5*3 -0.7*30 0*20"),
            ("jump and run on", "0*6 1*24 1j*4 1*70 0*20"),
            ("land still", "0*6 0j*4 0*76"),
            ("land moving, let go", "0*6 1*24 1j*4 1*30 0*50"),
            ("dash attack", "0*6 1*26 1a*2 0*60"),
            ("tilt from a walk", "0*6 0.3*3 0.5*3 0.6*20 0.6a*2 0*50"),
        };

        class Limb { public string name; public Transform end; public List<(Transform b, Vector3 at)> skin = new List<(Transform, Vector3)>(); }

        class Tally { public float moved, slip, skim, down, downMoved; public int frames, floats, feet; public float worst; }

        static string Arg(string name, string def)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i < 0 || i + 1 >= a.Length ? def : a[i + 1];
        }

        IEnumerator Start()
        {
            GameLoop game = null;
            while (game == null || game.world == null || game.world.frame < 40) { yield return null; game = FindAnyObjectByType<GameLoop>(); }
            game.SetFrameStep(true);
            FighterView.StepsOff = Environment.GetCommandLineArgs().Contains("-nosteps");
            string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            string outFile = Arg("-out", System.IO.Path.Combine(root, "Captures", "foot-slide.md")), film = Arg("-film", null);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outFile));
            var whos = Arg("-who", string.Join(",", GameData.CharacterOrder)).Split(',');
            var only = Arg("-only", "").Split(',').Where(s => s != "").ToArray();
            var rates = Arg("-fps", "60").Split(',').Select(int.Parse).ToArray();
            var csv = new StringBuilder("fighter,scene,fps,frame,state,clip,x,vx,foot,height,slip,footx\n");
            var md = new StringBuilder("# Foot slide\n\nSlide: how far the feet on the floor moved along it, as a share of how far the body went meanwhile (0% is a step that carries the body).\n");
            Camera cam = null; RenderTexture rt = null; Texture2D shot = null; var bars = new List<Transform>();
            if (film != null)
            {
                rt = new RenderTexture(640, 360, 24) { antiAliasing = 4 };
                shot = new Texture2D(640, 360, TextureFormat.RGB24, false);
                cam = new GameObject("film").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.35f, .4f, .5f); cam.fieldOfView = 20; cam.enabled = false; cam.targetTexture = rt;
                for (int k = 0; k < 90; k++)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    b.localScale = new Vector3(k % 2 == 0 ? 3.9f : 3.9f, 1, 9); b.GetComponent<Renderer>().material.color = k % 2 == 0 ? new Color(.75f, .76f, .8f) : new Color(.28f, .3f, .36f);
                    bars.Add(b);
                }
            }
            foreach (int fps in rates)
            {
                md.AppendLine($"\n## Drawn at {fps} frames a second\n");
                foreach (var id in whos)
                {
                    var byState = new Dictionary<string, Tally>(); // scene / state
                    var perScene = new List<(string, Tally)>();
                    foreach (var (scene, keys) in Scenes)
                    {
                        if (only.Length > 0 && !only.Contains(scene.Replace(",", ""))) continue;
                        var all = new Tally();
                        perScene.Add((scene, all));
                        var cfg = new WorldConfig { stageId = "proving", seed = 1, stocks = 3, skipCountdown = true, movement = 4 };
                        cfg.players.Add(new PlayerConfig { charId = id }); cfg.players.Add(new PlayerConfig { charId = id });
                        var w = SimWorld.Create(cfg);
                        var floor = w.Stage.solids[0]; var blast = w.Stage.blast; var top = w.Stage.surfaces.First(s => s.solidIndex == 0); double x1 = floor.x1, x2 = floor.x2, sx1 = top.x1, sx2 = top.x2, bl = blast.left, br = blast.right;
                        var go = new GameObject("slide"); go.transform.position = new Vector3(3000, 500, 0);
                        FighterView v = null;
                        try
                        {
                            floor.x1 = top.x1 = -3000; floor.x2 = top.x2 = 3000; blast.left = -4000; blast.right = 4000;
                            var f = w.fighters[0]; var o = w.fighters[1]; o.x = o.prevX = -2000; f.x = f.prevX = 200; f.facing = 1; f.y = f.prevY = o.y = o.prevY = floor.y2; f.grounded = o.grounded = true;
                            for (int i = 0; i < 12; i++) w.Step(new[] { InputFrame.Neutral, InputFrame.Neutral });
                            v = new FighterView(go.transform, f, GameData.Character(id), 0);
                            for (int i = 0; i < 12; i++) v.Update(f, 1, i / 60f, 1);
                            var limbs = Limbs(v, go);
                            float H = (float)GameData.Character(id).height, eps = .015f * H; float y0 = 500 + (float)floor.y2;
                            var was = new Dictionary<(string, int), Vector3>();
                            int tick = 0, pic = 0; double clock = 0; float t = 12 / 60f, wasX = (float)f.x;
                            string dir = film == null ? null : System.IO.Path.Combine(film, id + "_" + scene.Replace(' ', '-').Replace(",", ""));
                            if (dir != null) Directory.CreateDirectory(dir);
                            var script = Path(keys).SelectMany(k => Enumerable.Repeat((k.lx, k.buttons), k.frames)).ToArray();
                            double step = 60.0 / fps;
                            while (tick < script.Length)
                            {
                                clock += step;
                                while (tick < clock - 1e-6 && tick < script.Length) { w.Step(new[] { InputFrame.Make(script[tick].lx, 0, 0, 0, script[tick].buttons), InputFrame.Neutral }); tick++; }
                                float alpha = Mathf.Clamp01((float)(clock - (tick - 1)));
                                t += (float)step / 60f;
                                v.Update(f, alpha, t, (float)step);
                                float x = Mathf.Lerp((float)f.prevX, (float)f.x, alpha), moved = Mathf.Abs(x - wasX); wasX = x;
                                string st = f.state.ToString(); if (!byState.TryGetValue(scene + "/" + st, out var ty)) byState[scene + "/" + st] = ty = new Tally();
                                bool any = false; int feet = 0; float carry = 99, skim = 0;
                                foreach (var l in limbs)
                                {
                                    float low = 99, s = 0, lx = 0; int c = 0;
                                    for (int q = 0; q < l.skin.Count; q++)
                                    {
                                        var p = l.skin[q].b.TransformPoint(l.skin[q].at); p.y -= y0; if (p.y < low) { low = p.y; lx = p.x - 3000 - x; }
                                        if (was.TryGetValue((l.name, q), out var old) && p.y < eps && old.y < eps) { s += Mathf.Abs(p.x - old.x); c++; }
                                        was[(l.name, q)] = p;
                                    }
                                    bool foot = l.name.StartsWith("foot");
                                    if (c > 0) { s /= c; any = true; feet++; carry = Mathf.Min(carry, s); skim = Mathf.Max(skim, s); }
                                    csv.AppendLine(FormattableString.Invariant($"{id},{scene.Replace(",", "")},{fps},{tick},{st},{v.ClipKey},{x:0.00},{f.vx:0.000},{l.name},{low:0.00},{(c > 0 ? s : -1):0.000},{lx:0.00}"));
                                }
                                if (f.grounded) foreach (var a in new[] { all, ty })
                                {
                                    a.frames++; a.moved += moved; if (!any) a.floats++;
                                    if (feet > 0) { a.feet++; a.slip += carry; a.skim += skim; a.downMoved += moved; a.worst = Mathf.Max(a.worst, skim / (float)step); }
                                }
                                if (film != null)
                                {
                                    yield return null; // (skins follow their bones once a frame)
                                    float cx = 3000 + x; for (int k = 0; k < bars.Count; k++) bars[k].position = new Vector3(Mathf.Floor(cx / 8) * 8 + (k - 45) * 4, y0 - .5f, 0);
                                    cam.transform.position = new Vector3(cx, y0 + H * .62f, -H * 4.6f); cam.transform.LookAt(new Vector3(cx, y0 + H * .52f, 0)); cam.Render();
                                    RenderTexture.active = rt; shot.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); RenderTexture.active = null;
                                    File.WriteAllBytes(System.IO.Path.Combine(dir, pic++.ToString("000") + ".jpg"), shot.EncodeToJPG(85));
                                }
                            }
                        }
                        finally { floor.x1 = x1; floor.x2 = x2; top.x1 = sx1; top.x2 = sx2; blast.left = bl; blast.right = br; v?.Destroy(); Destroy(go); }
                        yield return null;
                    }
                    md.AppendLine($"### {GameData.Character(id).name} ({id})\n\n| scene | carrying foot slides | worst foot slides | slid / body heights | fastest, a frame | no foot down |\n|---|---|---|---|---|---|");
                    float hh = (float)GameData.Character(id).height;
                    foreach (var (scene, a) in perScene) md.AppendLine(FormattableString.Invariant($"| {scene} | {(a.downMoved > 1 ? a.slip / a.downMoved * 100 : 0):0}% | {(a.downMoved > 1 ? a.skim / a.downMoved * 100 : 0):0}% | {a.slip / hh:0.00} | {a.worst:0.00} | {100f * a.floats / Mathf.Max(1, a.frames):0}% |"));
                    md.AppendLine("\nBy state: " + string.Join("; ", byState.GroupBy(k => k.Key.Split('/')[1]).Select(g => FormattableString.Invariant($"{g.Key} {g.Sum(k => k.Value.slip) / Mathf.Max(.01f, g.Sum(k => k.Value.downMoved)) * 100:0}/{g.Sum(k => k.Value.skim) / Mathf.Max(.01f, g.Sum(k => k.Value.downMoved)) * 100:0}% of {g.Sum(k => k.Value.moved) / hh:0.0} heights"))) + "\n");
                    Debug.Log("[FootSlide] " + id + " done");
                }
            }
            File.WriteAllText(outFile, md.ToString());
            File.WriteAllText(System.IO.Path.ChangeExtension(outFile, ".csv"), csv.ToString());
            Debug.Log("[FootSlide] written " + outFile);
            if (quit) EditorApplication.Exit(0); else { game.SetFrameStep(false); Destroy(gameObject); }
        }

        static List<Limb> Limbs(FighterView v, GameObject go)
        {
            var ways = new List<Vector3>();
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) ways.Add(new Vector3(x, y, z).normalized);
            var all = new List<Limb>();
            foreach (var n in new[] { "foot.l", "foot.r", "hand.l", "hand.r" })
            {
                var end = v.Bone(n); if (end == null) continue;
                var l = new Limb { name = n, end = end };
                foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!sm.enabled || sm.sharedMesh == null || !sm.sharedMesh.isReadable) continue;
                    var bs = sm.bones; var bp = sm.sharedMesh.bindposes; var vs = sm.sharedMesh.vertices; var bw = sm.sharedMesh.boneWeights;
                    var far = new Dictionary<int, (float[] d, Vector3[] p)>();
                    for (int i = 0; i < bw.Length; i++)
                    {
                        int b = bw[i].boneIndex0; if (bw[i].weight0 < .6f || bs[b] == null || !bs[b].IsChildOf(end)) continue;
                        if (!far.TryGetValue(b, out var g)) far[b] = g = (Enumerable.Repeat(-1e9f, ways.Count).ToArray(), new Vector3[ways.Count]);
                        var at = bp[b].MultiplyPoint3x4(vs[i]);
                        for (int k = 0; k < ways.Count; k++) { float d = Vector3.Dot(at, ways[k]); if (d > g.d[k]) { g.d[k] = d; g.p[k] = at; } }
                    }
                    foreach (var kv in far) foreach (var p in kv.Value.p.Distinct()) l.skin.Add((bs[kv.Key], p));
                }
                if (l.skin.Count > 0) all.Add(l);
            }
            return all;
        }
    }
}
