// =============================================================================
// HitCapture.cs - a developer tool for the Combat VFX Test Arena: plays a list of
// hits and saves every frame after each one as a PNG, so a hit mark can be looked
// at frame by frame next to reference footage without anyone pressing a key.
// Started by the editor menu Brawl Circuit > Capture Hit Marks (Editor/
// HitCaptureMenu.cs) while the arena is playing; the frames go to
// <project>/Captures/HitMarks/<case>/<nn>.png (not part of the game; git-ignored
// with the rest of the project's scratch output).
//   * real:<move>[@charge]: your fighter does the move on the dummy for real
//     (VfxArena.Attack): damage, hitstop, the hit reaction and the launch are the
//     game's own; capture starts the frame the dummy goes into hitlag.
//   * fx:<effect>:<strength>: one of the arena's PREVIEW effects drawn on the dummy
//     at that strength (0 light .. 3 smash); cam:<effect>:<strength>: the same through
//     the free camera, zoomed in close on the dummy and turned 30 degrees round it.
// Only the main camera is rendered (no UI panels). Presentation only.
// =============================================================================
using System.Collections;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Arena
{
    public class HitCapture : MonoBehaviour
    {
        public static string[] Cases =
        {
            "real:jab1", "real:ftilt", "real:fsmash", "real:fsmash@1",
            "fx:Normal:1", "fx:Normal:3", "fx:Fire:2", "fx:Electric:2", "fx:Ice:2", "fx:Slash:2", "fx:KO hit:3", "cam:Normal:3",
        };
        public string outDir;
        public int frames = 28, width = 960, height = 540;
        public System.Action<string> done;

        IEnumerator Start()
        {
            Application.runInBackground = true; // (keeps going with the editor in the background)
            var game = FindAnyObjectByType<GameLoop>();
            while (game == null || game.arena == null || game.world == null || game.world.frame < 90) { yield return null; game ??= FindAnyObjectByType<GameLoop>(); }
            var arena = game.arena;
            var cam = Camera.main;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            foreach (var c in Cases)
            {
                var parts = c.Split(':');
                string dir = Path.Combine(outDir, c.Replace(':', '_').Replace('@', '_').Replace(' ', '_'));
                Directory.CreateDirectory(dir);
                foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
                game.SetFrameStep(false);
                arena.ResetPositions();
                for (int i = 0; i < 40; i++) yield return null;
                arena.SetDummyPercent(60);
                var dummy = game.world.fighters[VfxArena.Dummy];
                if (parts[0] == "real")
                {
                    string move = parts[1];
                    float? charge = null;
                    int at = move.IndexOf('@');
                    if (at >= 0) { charge = float.Parse(move.Substring(at + 1)); move = move.Substring(0, at); }
                    arena.Attack(move, charge);
                    // wait for the dummy to be hit (into hitlag), at most 6 s
                    float t0 = Time.realtimeSinceStartup;
                    while (dummy.hitlag <= 0 && Time.realtimeSinceStartup - t0 < 6) yield return null;
                    game.SetFrameStep(true);
                }
                else
                {
                    game.SetFrameStep(true);
                    if (parts[0] == "cam")
                    {
                        var at = cam.WorldToScreenPoint(new Vector3((float)dummy.x, (float)dummy.y + (float)GameData.Character(dummy.charId).height * 0.55f, 0));
                        game.Rig.FreeZoom(0.4f, at);
                        game.Rig.FreeOrbit(new Vector2(120, 0));
                        yield return null;
                    }
                    foreach (var e in VfxArena.Effects) if (e.name == parts[1]) arena.effect = e;
                    arena.strength = parts.Length > 2 ? int.Parse(parts[2]) : 1;
                    arena.onDummy = true;
                    arena.Preview();
                }
                for (int f = 0; f < frames; f++)
                {
                    yield return new WaitForEndOfFrame();
                    var rect = cam.rect;
                    cam.rect = new Rect(0, 0, 1, 1);
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                    cam.rect = rect;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, f.ToString("00") + ".png"), tex.EncodeToPNG());
                    game.StepFrame();
                    yield return null;
                }
                game.SetFrameStep(false);
                game.Rig.SetFree(false);
            }
            Destroy(rt);
            Destroy(tex);
            done?.Invoke(outDir);
            Destroy(this);
        }
    }
}
