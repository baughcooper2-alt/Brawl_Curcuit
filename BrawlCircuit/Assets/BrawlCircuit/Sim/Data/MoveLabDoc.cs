// =============================================================================
// MoveLabDoc.cs - one fighter's moves as the Move Lab edits them (the VFX arena's MOVES tab, GameUI.MoveLab.cs,
// docs/MOVE_LAB.md): their character file (data/characters/<id>.json) and their model profile in data/models.json, held
// as text and changed in place (JsonText: only the values touched change, so a saved file is a small diff).
//   * Every change rebuilds that move at once (MoveDef.From into the character's moves), so the next time it's done (and
//     the sim reads it every frame) it's the new one: hitboxes, timing, everything in the move's data.
//   * Its clip and impact point are the model profile's "moves" entry for the move's anim (the clip it plays, and where
//     in it the hit lands); a fighter whose profile doesn't have that entry gets one (the rig's shared one stays as it is).
//   * Pose offsets: a move's viewBones entries with "add": true and "rot": [x, y, z] (degrees) turn a bone on top of
//     what its clip does over from..to, easing in and out (FighterView: the arm swung out so a big body's punch clears it).
//   * Save writes both files (the Unity editor only: GameUI asks); Revert puts both back to the last saved text.
// No Unity in here (SimTests checks it).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;

namespace BrawlCircuit.Sim
{
    public class MoveLabDoc
    {
        public readonly string fighter, profile, charPath, modelsPath;
        public JsonText chr, models;
        string chrSaved, modelsSaved;
        readonly HashSet<string> touchedClips = new HashSet<string>(); // anim keys whose clip / impact was changed (for Revert)

        public bool Dirty => chr.Text != chrSaved || models.Text != modelsSaved;

        public MoveLabDoc(string dataDir, string fighterId)
        {
            fighter = fighterId;
            charPath = Path.Combine(dataDir, "characters", fighterId + ".json");
            modelsPath = Path.Combine(dataDir, "models.json");
            chr = new JsonText(chrSaved = File.ReadAllText(charPath));
            models = new JsonText(modelsSaved = File.ReadAllText(modelsPath));
            profile = chr.Get(new object[] { "model", "profile" }) as string ?? fighterId;
        }

        // --- moves --------------------------------------------------------------------------------------------------------
        public List<string> MoveIds()
        {
            var ids = new List<string>();
            if (chr.Get(new object[] { "moves" }) is Dictionary<string, object> moves) ids.AddRange(moves.Keys);
            return ids;
        }

        public bool HasMove(string move) => chr.Has(P(move));

        public Dictionary<string, object> Move(string move) => chr.Get(P(move)) as Dictionary<string, object>;

        static object[] P(string move, params object[] rest)
        {
            var p = new object[rest.Length + 2];
            p[0] = "moves";
            p[1] = move;
            Array.Copy(rest, 0, p, 2, rest.Length);
            return p;
        }

        public object Get(string move, params object[] path) => chr.Get(P(move, path));

        public void Set(string move, object value, params object[] path)
        {
            chr.Set(P(move, path), value);
            Rebuild(move);
        }

        public void Remove(string move, params object[] path)
        {
            if (chr.Remove(P(move, path))) Rebuild(move);
        }

        public void Append(string move, object value, params object[] arrayPath)
        {
            chr.Append(P(move, arrayPath), value);
            Rebuild(move);
        }

        public void InsertAt(string move, int at, object value, params object[] arrayPath)
        {
            chr.InsertAt(P(move, arrayPath), at, value);
            Rebuild(move);
        }

        // The move rebuilt from its text into the character the game is using.
        public void Rebuild(string move)
        {
            if (!GameData.Characters.TryGetValue(fighter, out var def)) return;
            var raw = chr.Get(P(move));
            if (raw == null) { def.moves.Remove(move); return; }
            def.moves[move] = MoveDef.From(move, raw);
        }

        // --- the clip a move plays (models.json) --------------------------------------------------------------------------
        // The move's anim key (its "anim", else its own id: what the view looks up).
        public string AnimKey(string move) => Get(move, "anim") as string ?? move;

        // Its clip and impact point: the profile's own entry, else the rig's shared one (fromRig), else none.
        public bool Clip(string animKey, out string clip, out double impact, out bool fromRig)
        {
            fromRig = false;
            var e = models.Get(new object[] { "profiles", profile, "moves", animKey }) as List<object>;
            if (e == null)
            {
                string rig = models.Get(new object[] { "profiles", profile, "rig" }) as string;
                if (rig != null) e = models.Get(new object[] { "rigs", rig, "moves", animKey }) as List<object>;
                fromRig = e != null;
            }
            if (e != null && e.Count >= 2 && e[0] is string c && e[1] is double d) { clip = c; impact = d; return true; }
            clip = null;
            impact = 0.3;
            return false;
        }

        public void SetClip(string animKey, string clip, double impact)
        {
            impact = Math.Round(Math.Max(0, Math.Min(1, impact)), 4);
            models.Set(new object[] { "profiles", profile, "moves", animKey }, new List<object> { clip, impact });
            touchedClips.Add(animKey);
        }

        // Moves of this fighter's that play the same anim key (changing its clip changes them all).
        public List<string> SharingAnim(string animKey)
        {
            var list = new List<string>();
            foreach (var id in MoveIds()) if (AnimKey(id) == animKey) list.Add(id);
            return list;
        }

        // --- the stance: every pose that isn't a move (models.json profile "stance", "states") ---------------------------------
        readonly HashSet<string> touchedStates = new HashSet<string>(); // states whose clip was changed (for Revert)
        public IEnumerable<string> TouchedStates => touchedStates;
        public void ClearTouchedStates() => touchedStates.Clear();

        object[] SP(object[] rest)
        {
            var p = new object[rest.Length + 3];
            p[0] = "profiles";
            p[1] = profile;
            p[2] = "stance";
            Array.Copy(rest, 0, p, 3, rest.Length);
            return p;
        }

        public object StanceRaw => models.Get(new object[] { "profiles", profile, "stance" });
        public object Stance(params object[] path) => models.Get(SP(path));
        public void SetStance(object value, params object[] path) => models.Set(SP(path), value);
        public void RemoveStance(params object[] path)
        {
            models.Remove(SP(path));
            // a state left with nothing in it goes, and so does an empty stance
            if (path.Length >= 2 && models.Get(SP(new object[] { path[0] })) is Dictionary<string, object> st)
            {
                bool empty = true;
                foreach (var kv in st) if (kv.Key != "ease" && !(kv.Value is List<object> l && l.Count == 0)) empty = false;
                if (empty) models.Remove(SP(new object[] { path[0] }));
            }
            if (models.Get(SP(new object[0])) is Dictionary<string, object> all && all.Count == 0) models.Remove(SP(new object[0]));
        }
        public void AppendStance(object value, params object[] arrayPath) => models.Append(SP(arrayPath), value);

        // A state's clip: the profile's own, else the rig's shared one (fromRig).
        public string StateClip(string state, out bool fromRig)
        {
            fromRig = false;
            if (models.Get(new object[] { "profiles", profile, "states", state }) is string own) return own;
            string rig = models.Get(new object[] { "profiles", profile, "rig" }) as string;
            var shared = rig != null ? models.Get(new object[] { "rigs", rig, "states", state }) as string : null;
            fromRig = shared != null;
            return shared;
        }

        public void SetStateClip(string state, string clip)
        {
            models.Set(new object[] { "profiles", profile, "states", state }, clip);
            touchedStates.Add(state);
        }

        // What the saved models.json has (for "back to the saved one").
        public bool SavedClip(string animKey, out string clip, out double impact)
        {
            var now = models;
            models = new JsonText(modelsSaved);
            try { return Clip(animKey, out clip, out impact, out _); }
            finally { models = now; }
        }

        public string SavedStateClip(string state)
        {
            var now = models;
            models = new JsonText(modelsSaved);
            try { return StateClip(state, out _); }
            finally { models = now; }
        }

        // --- saving -------------------------------------------------------------------------------------------------------
        public void Save()
        {
            if (chr.Text != chrSaved) { File.WriteAllText(charPath, chr.Text); chrSaved = chr.Text; }
            if (models.Text != modelsSaved) { File.WriteAllText(modelsPath, models.Text); modelsSaved = models.Text; }
        }

        // Back to the last saved text; returns the anim keys whose clips need putting back in the view.
        public List<string> Revert()
        {
            var before = MoveIds();
            chr = new JsonText(chrSaved);
            models = new JsonText(modelsSaved);
            foreach (var id in before) Rebuild(id);
            foreach (var id in MoveIds()) Rebuild(id);
            var keys = new List<string>(touchedClips);
            touchedClips.Clear();
            return keys; // (TouchedStates: still listed, for the caller to put their clips back; then ClearTouchedStates)
        }
    }
}
