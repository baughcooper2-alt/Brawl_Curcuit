// =============================================================================
// MotionRecorder.cs - the Frame Lab recorder (the motion plan's Phase 0.3): in a training match, F7 plays the six scripted
// runs (Sim/Ai/MotionRuns.cs: dash dance, jab chain, run-turn-skid, short hop forward air, hit-tumble-tech, ledge
// getup) with your fighter against the first dummy, one sim frame at a time, and saves every frame as a PNG:
//     <project>/Captures/MotionRuns/<fighter>/<run>/000.png ...   (a build: <persistent data>/Captures/MotionRuns)
// plus summary.txt (each run's verdict and the states it went through) and DONE once finished. The camera is placed on
// the run's subject for every frame (the same framing each time, so two recordings compare frame by frame); the game's
// own camera is left as it was. tools/anim/frames_to_gif.py turns the folders into GIFs. Presentation only: the sim
// plays the runs' inputs like a player's (GameLoop.motionScript).
// =============================================================================
using System.Collections;
using System.IO;
using System.Text;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public class MotionRecorder : MonoBehaviour
    {
        public static bool Running;
        public int width = 960, height = 540;
        public bool survey; // Shift+F7: every state and move too (MotionRun.Survey), not only the six runs

        public static string OutRoot => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "MotionRuns"))
            : Path.Combine(Application.persistentDataPath, "Captures", "MotionRuns");

        IEnumerator Start()
        {
            Running = true;
            var game = FindAnyObjectByType<GameLoop>();
            var world = game != null ? game.world : null;
            int you = -1, dummy = -1;
            if (world != null)
                foreach (var f in world.fighters)
                {
                    if (f.duoSecond) continue;
                    if (game.lab.IsDummy(f.player)) { if (dummy < 0) dummy = f.port; }
                    else if (you < 0) you = f.port;
                }
            if (world == null || !game.training || you < 0 || dummy < 0 || world.PlayerCount != world.fighters.Count) // (a duo's partner: ports and players differ)
            {
                game?.Toast("Recorder: needs a training match with you and a CPU dummy", 3);
                Running = false;
                Destroy(this);
                yield break;
            }
            // (the runs are proved on the Frame Lab only, TrainingChecks.MotionRunsPlay: the same stage every time, too)
            if (!GameData.TrainingStageOrder.Contains(world.Stage.id))
            {
                game.Toast("Recorder: use the Frame Lab stage", 3);
                Running = false;
                Destroy(this);
                yield break;
            }
            Application.runInBackground = true;
            string charId = world.fighters[you].charId, root = Path.Combine(OutRoot, charId);
            Directory.CreateDirectory(root);
            File.Delete(Path.Combine(root, "DONE"));
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var cam = Camera.main;
            string spot = game.lab.spot;
            var dummySet = game.lab.Dummy(world.fighters[dummy].player);
            double lockPct = dummySet.lockPct;
            dummySet.lockPct = -1; // (a locked damage would undo the hit run's percent)
            var summary = new StringBuilder($"Frame Lab recorder: {charId} (dummy {world.fighters[dummy].charId}) on {world.Stage.id}, {System.DateTime.Now:yyyy-MM-dd HH:mm}\n\n");
            game.Toast("Recording the motion runs (F7)...", 2);

            foreach (var id in survey ? MotionRun.Survey(GameData.Character(charId)) : new System.Collections.Generic.List<string>(MotionRun.Ids))
            {
                string dir = Path.Combine(root, id.Replace(':', '_'));
                Directory.CreateDirectory(dir);
                foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
                game.SetFrameStep(true);
                game.lab.spot = "centre";
                game.TrainingReset();
                for (int i = 0; i < 20; i++) { game.StepFrame(); yield return null; } // (settle)
                var run = new MotionRun(id, you, dummy);
                if (!run.Setup(world)) { summary.AppendLine($"{id,-13} SKIPPED: {run.failure}"); continue; }
                game.StepFrame(); yield return null; // (the placement shown)
                game.motionScript = run;
                var subject = world.fighters[run.Subject];
                float h = (float)GameData.Character(subject.charId).height;
                float startY = (float)subject.y;
                float camY = startY;
                int n = 0;
                while (!run.Done && run.t < run.MaxTicks + 40)
                {
                    if (game.paused || game.world != world) { yield return null; if (game.world != world) break; continue; }
                    yield return new WaitForEndOfFrame();
                    // the camera on the subject, for this frame's render only
                    var keepPos = cam.transform.position;
                    var keepRot = cam.transform.rotation;
                    var keepRect = cam.rect;
                    float dist = 1.2f * h / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
                    camY = Mathf.Lerp(camY, (float)subject.y, 0.25f); // (follows jumps and launches, a little behind)
                    var at = new Vector3((float)subject.x, camY + h * 0.5f, 0);
                    var rot = Quaternion.Euler(6, 0, 0);
                    cam.transform.SetPositionAndRotation(at + rot * new Vector3(0, 0, -dist), rot);
                    cam.rect = new Rect(0, 0, 1, 1);
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                    cam.rect = keepRect;
                    cam.transform.SetPositionAndRotation(keepPos, keepRot);
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, n.ToString("000") + ".png"), tex.EncodeToPNG());
                    n++;
                    game.StepFrame();
                    yield return null;
                }
                game.motionScript = null;
                string verdict = run.Verdict();
                summary.AppendLine($"{id,-13} {(verdict == null ? "ok" : "FAILED: " + verdict)}  ({n} frames)");
                summary.AppendLine("    " + string.Join(", ", run.log));
                if (game.world != world) { summary.AppendLine("(the match ended: stopped)"); break; }
            }

            game.motionScript = null;
            game.lab.spot = spot;
            dummySet.lockPct = lockPct;
            game.SetFrameStep(false);
            if (game.world == world) game.TrainingReset();
            File.WriteAllText(Path.Combine(root, "summary.txt"), summary.ToString());
            File.WriteAllText(Path.Combine(root, "DONE"), System.DateTime.Now.ToString("o"));
            Debug.Log("[MotionRecorder] " + root + "\n" + summary);
            game.Toast("Recorded the motion runs to " + root, 4);
            Destroy(rt);
            Destroy(tex);
            Running = false;
            Destroy(this);
        }

        void OnDestroy() => Running = false;
    }
}
