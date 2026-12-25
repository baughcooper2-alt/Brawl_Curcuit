// =============================================================================
// GameLoop.Replay.cs - matches kept and played again (Sim/Replay/Replay.cs), and clips of them saved as video.
// Every match played out is written to replays/ in the game's own save folder: the last Kept of them, and the ones the player
// marked to keep. Watching one is the same match again from its inputs: faster, slower, from any point.
// A clip is the replay played once more at exactly a tick a picture, however long each picture takes, with its sound taken
// straight from the mixer (AudioRenderer), into an .mp4 in the player's Videos folder (Render/Mp4Writer.cs).
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using Unity.Collections;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameLoop
    {
        const int Kept = 20;                    // matches kept without being asked to
        public const int ClipSeconds = 10;
        const int Rate = (int)Mech.TickRate;

        Replay recording;                       // the match being played, written down as it goes
        public Replay watching { get; private set; } // the one being watched
        public int replayAt;                    // ...its next tick
        public float replaySpeed = 1;
        public bool replayHold, replayHud = true;
        public float ClipDone { get; private set; } = -1; // a clip being saved: how far (0..1), else -1

        public static string testFolder;        // (the picture runs keep theirs apart from the player's)
        public static string ReplayFolder => Path.Combine(testFolder ?? Application.persistentDataPath, "replays");
        public static string ClipFolder => testFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Brawl Circuit");

        ulong dataPrint;
        public ulong DataPrint => dataPrint != 0 ? dataPrint : dataPrint = Replay.Fingerprint(Path.Combine(Application.streamingAssetsPath, "data"));

        void BeginRecording(WorldConfig cfg)
        {
            recording = null;
            if (run != null || training || devMode || arena != null || MotionRecorder.Running) return;
            recording = new Replay { cfg = cfg, data = DataPrint, when = DateTime.Now.Ticks };
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                recording.tags.Add(p.tag ?? "");
                recording.controls.Add(p.control == "cpu" ? "cpu" : "");
                recording.skins.Add(i < fighterAlts.Length ? fighterAlts[i] : p.skin);
                recording.levels.Add(p.cpuLevel);
            }
        }

        // The match is over: into the folder, the oldest ones nobody kept making room.
        void KeepRecording()
        {
            var r = recording;
            recording = null;
            if (r == null || r.ticks.Count < 5 * Mech.TickRate) return;
            r.end = WorldHash.Of(world);
            try
            {
                Directory.CreateDirectory(ReplayFolder);
                File.WriteAllBytes(Path.Combine(ReplayFolder, new DateTime(r.when).ToString("yyyyMMdd-HHmmss") + ".bcr"), r.Bytes());
                var loose = new List<string>();
                foreach (var f in Directory.GetFiles(ReplayFolder, "*.bcr")) if (Replay.Read(File.ReadAllBytes(f), true) is Replay h && !h.saved) loose.Add(f);
                loose.Sort(StringComparer.Ordinal);
                for (int i = 0; i < loose.Count - Kept; i++) File.Delete(loose[i]);
            }
            catch (Exception e) { Debug.LogWarning("[BrawlCircuit] the replay couldn't be kept: " + e.Message); }
        }

        // From the menus into one.
        public void Watch(Replay r)
        {
            if (r == null || mode != Mode.Menu || startFadeAt >= 0) return;
            players.Clear();
            bool teamed = false;
            for (int i = 0; i < r.Players; i++)
            {
                var p = r.cfg.players[i];
                teamed |= p.team >= 0;
                players.Add(new PlayerSetup { charId = p.charId, control = r.controls[i] == "cpu" ? "cpu" : "replay", tag = r.tags[i], skin = r.skins[i], cpuLevel = r.levels[i], team = Mathf.Max(0, p.team) });
            }
            stageId = r.cfg.stageId;
            stageBf = r.cfg.battlefield;
            teamBattle = teamed;
            training = devMode = showDebug = false;
            run = null;
            rolled = null;
            watching = r;
            RequestStart();
        }

        void LaunchReplay()
        {
            Teardown();
            rolled = null;
            reading = null;
            (matchStageId, matchBf) = (watching.cfg.stageId, watching.cfg.battlefield);
            presets.Clear();
            foreach (var _ in players) presets.Add(null);
            Launch(watching.cfg);
            FinishEntrances();
            entranceT = -1;
            replayAt = 0;
            replaySpeed = 1;
            replayHold = false;
        }

        InputFrame[] ReplayTick()
        {
            if (replayAt >= watching.ticks.Count) { replayHold = true; return null; }
            return watching.ticks[replayAt++];
        }

        // To any tick of it: from the start again if it's behind, the way there played without being shown.
        public void SeekReplay(int tick)
        {
            if (watching == null || world == null) return;
            tick = Mathf.Clamp(tick, 0, watching.ticks.Count);
            EndBreakerScene();
            if (tick < replayAt)
            {
                world = SimWorld.Create(watching.cfg);
                replayAt = 0;
            }
            while (replayAt < tick) world.Step(watching.ticks[replayAt++]);
            effects?.Clear();
            sfx?.StopHeld();
            finishFreeze = finishShow = 0;
            goTimer = 0;
            acc = 0;
            cameraRig.Snap();
        }

        // Each frame of one being watched. True: left.
        bool TickReplay()
        {
            if (ClipDone >= 0) return false;
            if (!ui.ReplayTick()) return false;
            QuitToMenu();
            ui.ReplayOver();
            return true;
        }

        public void SaveClip()
        {
            if (watching == null || ClipDone >= 0) return;
            StartCoroutine(Clip(Mathf.Max(0, replayAt - ClipSeconds * Rate), Mathf.Min(watching.ticks.Count, Mathf.Max(replayAt, ClipSeconds * Rate))));
        }

        public string lastClip;

        IEnumerator Clip(int from, int to)
        {
            const int W = 1280, H = 720;
            string path = Path.Combine(ClipFolder, "Brawl Circuit " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".mp4"), wrong = null;
            int rate = AudioSettings.outputSampleRate, ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            bool sound = (rate == 44100 || rate == 48000) && (AudioSettings.speakerMode == AudioSpeakerMode.Mono || AudioSettings.speakerMode == AudioSpeakerMode.Stereo);
            Mp4Writer file = null;
            try
            {
                Directory.CreateDirectory(ClipFolder);
                file = new Mp4Writer(path, W, H, Rate, 12, sound ? rate : 0, ch);
            }
            catch (Exception e) { wrong = e.Message; }
            if (wrong != null) { file?.Dispose(); Debug.LogWarning("[BrawlCircuit] no clip: " + wrong); Toast("The clip couldn't be saved"); yield break; }

            float speed = replaySpeed;
            ClipDone = 0;
            SeekReplay(from);
            replayHold = false;
            replaySpeed = 1;
            Texture2D full = null;
            var small = new RenderTexture(W, H, 0, RenderTextureFormat.BGRA32);
            var read = new Texture2D(W, H, TextureFormat.BGRA32, false);
            var pixels = new byte[W * H * 4];
            var line = new byte[W * 4];
            var samples = new float[8192];
            Time.captureDeltaTime = 1f / Rate;
            if (sound) AudioRenderer.Start();
            var end = new WaitForEndOfFrame();
            while (watching != null && world != null && replayAt < to && wrong == null)
            {
                yield return end;
                if (full == null || full.width != UnityEngine.Screen.width || full.height != UnityEngine.Screen.height)
                {
                    if (full != null) Destroy(full);
                    full = new Texture2D(UnityEngine.Screen.width, UnityEngine.Screen.height, TextureFormat.RGB24, false);
                }
                var was = RenderTexture.active;
                RenderTexture.active = null;
                full.ReadPixels(new Rect(0, 0, full.width, full.height), 0, 0, false); // (what's on the screen now)
                full.Apply(false);
                Graphics.Blit(full, small);
                RenderTexture.active = small;
                read.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
                RenderTexture.active = was;
                read.GetRawTextureData<byte>().CopyTo(pixels);
                for (int y = 0; y < H / 2; y++) // (a texture's first row is the bottom one, a video's the top one)
                {
                    Buffer.BlockCopy(pixels, y * W * 4, line, 0, line.Length);
                    Buffer.BlockCopy(pixels, (H - 1 - y) * W * 4, pixels, y * W * 4, line.Length);
                    Buffer.BlockCopy(line, 0, pixels, (H - 1 - y) * W * 4, line.Length);
                }
                try
                {
                    file.Frame(pixels);
                    if (sound)
                    {
                        int n = AudioRenderer.GetSampleCountForCaptureFrame() * ch;
                        using var heard = new NativeArray<float>(n, Allocator.Temp);
                        AudioRenderer.Render(heard);
                        if (samples.Length < n) samples = new float[n];
                        NativeArray<float>.Copy(heard, samples, n);
                        file.Sound(samples, n);
                    }
                }
                catch (Exception e) { wrong = e.Message; }
                ClipDone = Mathf.InverseLerp(from, to, replayAt);
                ClipBar();
            }
            if (sound) AudioRenderer.Stop();
            Time.captureDeltaTime = 0;
            try { if (wrong == null) file.Finish(); } catch (Exception e) { wrong = e.Message; }
            file.Dispose();
            if (full != null) Destroy(full);
            small.Release();
            Destroy(read);
            ClipDone = -1;
            replaySpeed = speed;
            replayHold = true;
            lastClip = wrong == null ? path : null;
            if (wrong != null) Debug.LogWarning("[BrawlCircuit] no clip: " + wrong);
            PlayUi(wrong == null ? "ui/pick_ready" : "ui/error", 0.8f);
            Toast(wrong == null ? "Clip saved in Videos, Brawl Circuit" : "The clip couldn't be saved", 4);
        }

        static Material barMat;

        // Over the picture once it has been taken, so it isn't in the clip: how much of it is saved.
        void ClipBar()
        {
            if (barMat == null) barMat = new Material(Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height, x = w * 0.3f, bw = w * 0.4f, y = h * 0.04f, bh = h * 0.018f, lean = bh * 0.3f;
            void Bar(float l, float r, float grow, Color c)
            {
                GL.Begin(GL.QUADS);
                GL.Color(c);
                GL.Vertex3(l - grow, y - grow, 0); GL.Vertex3(l - grow + lean, y + bh + grow, 0); GL.Vertex3(r + grow + lean, y + bh + grow, 0); GL.Vertex3(r + grow, y - grow, 0);
                GL.End();
            }
            RenderTexture.active = null;
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            barMat.SetPass(0);
            Bar(x, x + bw, 5, Color.white);
            Bar(x, x + bw, 0, new Color(0.03f, 0.09f, 0.17f));
            Bar(x, x + bw * ClipDone, 0, new Color(1f, 0.77f, 0.18f));
            GL.PopMatrix();
        }
    }
}
