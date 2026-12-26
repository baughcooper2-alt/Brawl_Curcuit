// =============================================================================
// GameLoop.Loading.cs - a match read ahead while the VS screen and the loading card play.
//
// Building a match cold took 10..15 s with the screen frozen. The slow part is reading models: that is now done beside the
// menus (GlbLoader.Prepare's threads), and what only the main thread may do comes in short pieces, a few milliseconds a
// frame. StartMatch then finds everything in memory. A match started without this (RESTART, the tools) simply reads what
// it needs as it goes.
// =============================================================================
using System.Collections.Generic;
using System.Diagnostics;
using BrawlCircuit.Sim;
using BrawlCircuit.View;

namespace BrawlCircuit
{
    public partial class GameLoop
    {
        // What RANDOM came up with, decided before the match so the right models are read (StartMatch uses it once).
        class Rolled { public string stage; public bool bf; public List<string> chars = new List<string>(); }
        Rolled rolled;

        IEnumerator<bool> reading;          // the pieces still to do (null: nothing being read ahead)
        readonly Stopwatch readingFor = new Stopwatch(), slice = new Stopwatch();
        const long ReadingMost = 45000;     // (ms: something is wrong; the match starts and reads the rest itself)

        public bool ReadingAhead => reading != null;

        Rolled Roll()
        {
            var r = new Rolled();
            string stage = stageId;
            if (online != null) { r.stage = stageId; r.bf = stageBf; r.chars.AddRange(OnlineCast()); return r; }
            if (!training && GameData.TrainingStageOrder.Contains(stage) && GameData.StageOrder.Count > 0) stage = GameData.StageOrder[0]; // (a training stage outside training)
            if (stage == "random") // (RANDOM: any tile the SHOW filter shows, a Battlefield form as likely as any)
            {
                var pool = StageEntries(stageFilter);
                if (pool.Count == 0) pool = StageEntries(-1);
                (r.stage, r.bf) = SplitEntry(pool[UnityEngine.Random.Range(0, pool.Count)]);
            }
            else { r.stage = stage; r.bf = stageBf && HasForms(stage); }
            // RANDOM rolls from the fighters left in its pool (everyone, if they've all been taken out)
            var ids = GameData.CharacterOrder.FindAll(id => !randomOff.Contains(id));
            if (ids.Count == 0) ids = GameData.CharacterOrder;
            foreach (var p in players) r.chars.Add(p.random ? ids[UnityEngine.Random.Range(0, ids.Count)] : p.charId);
            return r;
        }

        // Starts reading the match that's been picked. Call it once the picks are final.
        public void ReadAhead()
        {
            if (reading != null || mode != Mode.Menu) return;
            rolled = Roll();
            reading = Pieces(rolled);
            readingFor.Restart();
        }

        // Each frame: as many pieces as fit in a few milliseconds (more under the loading card, where little else moves).
        void TickReading()
        {
            if (reading == null) return;
            bool covered = startFadeAt >= 0 && UnityEngine.Time.unscaledTime - startFadeAt > StartFadeOut;
            slice.Restart();
            do
            {
                bool more;
                try { more = reading.MoveNext(); }
                catch (System.Exception e) { UnityEngine.Debug.LogWarning("[BrawlCircuit] reading ahead stopped: " + e.Message); more = false; }
                if (!more || readingFor.ElapsedMilliseconds > ReadingMost)
                {
                    UnityEngine.Debug.Log("[load] read ahead in " + readingFor.ElapsedMilliseconds + " ms");
                    reading = null;
                    return;
                }
                if (reading.Current) return; // (waiting for its threads: nothing to do until the next frame)
            }
            while (slice.ElapsedMilliseconds < (covered ? 12 : 4));
        }

        // The match's models one after another, the next one's threads started while this one is handed over. Yields true
        // where it can only wait.
        IEnumerator<bool> Pieces(Rolled r)
        {
            var jobs = new List<(string path, bool compress, System.Action load)>();
            foreach (var id in r.chars) ModelLibrary.Files(id, jobs);
            SceneryStage.Files(GameData.Stage(r.stage), jobs);
            foreach (var id in r.chars) ModelLibrary.Props(id, jobs);
            ProjectilesView.Files(r.chars, jobs);
            EffectsView.Files(r.chars, jobs);
            if (online != null ? online.hazards : Rules.hazards) EffectsView.HazardFiles(jobs);
            if (online != null ? online.items > 0 : Rules.items > 0) EffectsView.ItemFiles(jobs);
            BreakerScenes.Files(r.chars, jobs);
            var seen = new HashSet<string>();
            jobs.RemoveAll(j => !seen.Add(j.path) || !System.IO.File.Exists(j.path));
            for (int i = 0; i < jobs.Count; i++)
            {
                for (int k = i; k < jobs.Count && k < i + 3; k++) GlbLoader.Prepare(jobs[k].path, jobs[k].compress);
                var p = GlbLoader.Prepare(jobs[i].path, jobs[i].compress);
                while (!p.Read) yield return true;
                while (p.Step()) yield return false;
                jobs[i].load();
                yield return false;
            }
            foreach (var _ in ui.WarmHudPieces()) yield return false;
        }
    }
}
