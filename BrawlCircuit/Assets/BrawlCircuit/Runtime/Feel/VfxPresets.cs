// =============================================================================
// VfxPresets.cs - every effect preset (AttackEffectProfile) by name: the assets
// in Resources/BrawlCircuit/VfxPresets, loaded when the game starts
// (CombatFeel). hitfx.json names them ("preset"); the effects look them up here
// when they draw, so a change to one shows on the next hit.
//
// Use(p) puts another object in a preset's place for this run (a working copy
// to try changes on without touching the asset); Load() puts the assets back.
// Saving a preset to the project only happens in the Unity editor: the editor
// code (Editor/VfxPresetSaving.cs) plugs SaveOver / SaveAsNew in, a build has
// neither (CanSave is false there).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Feel
{
    public static class VfxPresets
    {
        public const string Folder = "BrawlCircuit/VfxPresets"; // (under a Resources folder)

        static readonly Dictionary<string, AttackEffectProfile> byName = new Dictionary<string, AttackEffectProfile>();
        static readonly Dictionary<string, AttackEffectProfile> assets = new Dictionary<string, AttackEffectProfile>(); // (as loaded)

        // Every preset in use, by name (a working copy where one stands in for its asset).
        public static IReadOnlyDictionary<string, AttackEffectProfile> All => byName;

        public static void Load()
        {
            byName.Clear();
            assets.Clear();
            foreach (var p in Resources.LoadAll<AttackEffectProfile>(Folder))
                if (p != null) byName[p.name] = assets[p.name] = p;
            Publish();
            foreach (var (who, name) in HitFx.PresetRefs())
                if (!byName.ContainsKey(name))
                    Debug.LogWarning($"[BrawlCircuit] hitfx.json: {who} names the effect preset \"{name}\", which isn't in Resources/{Folder} (it's ignored).");
        }

        // The preset of that name (null: none, or no such preset).
        public static AttackEffectProfile Get(string name) => name != null && byName.TryGetValue(name, out var p) ? p : null;

        // This object stands in for the preset of its name until the next Load (a temporary copy being tried out).
        public static void Use(AttackEffectProfile p)
        {
            if (p == null) return;
            byName[p.name] = p;
            Publish();
        }

        // A preset in use was edited (its style, sounds or colours may have changed: HitFx has them folded into its moves).
        // A preset asset edited while a working copy stands in for it (the Inspector) only says the assets changed.
        public static void Changed(AttackEffectProfile p)
        {
            if (p == null) return;
            if (byName.TryGetValue(p.name, out var cur) && cur == p) Publish();
            if (assets.TryGetValue(p.name, out var asset) && asset == p) NotifyAssetsChanged();
        }

        // A preset asset changed under its working copy (an Undo / redo, an edit in the Inspector): whoever compares the two
        // (the VFX arena's "unsaved" marks) looks again.
        public static event Action AssetsChanged;
        public static void NotifyAssetsChanged() => AssetsChanged?.Invoke();

        // The preset asset of that name (never a working copy), null if there's none.
        public static AttackEffectProfile Asset(string name) => name != null && assets.TryGetValue(name, out var p) ? p : null;

        // A preset that only existed for this run (a new one never saved) goes away.
        public static void Forget(string name)
        {
            if (name == null || assets.ContainsKey(name) || !byName.Remove(name)) return;
            Publish();
        }

        // --- Saving (the Unity editor only) -----------------------------------------------------------------------------
        // SaveOver(values, asset): the asset takes these values (once the editor has asked); true if it did.
        // SaveAsNew(values, suggested name): a new asset with them (the editor asks where and what it's called), or an
        // existing one replaced; that asset, or null if nothing was saved.
        public static Func<AttackEffectProfile, AttackEffectProfile, bool> SaveOver;
        public static Func<AttackEffectProfile, string, AttackEffectProfile> SaveAsNew;
        // DeleteAsset(asset): it goes to the trash (once the editor has asked); true if it did.
        public static Func<AttackEffectProfile, bool> DeleteAsset;
        public static bool CanSave => SaveOver != null && SaveAsNew != null;
        public static bool CanDelete => DeleteAsset != null;
        // WriteHitFx(text, question): hitfx.json written with this text (after asking `question`, when there is one); true if
        // it was. (Its edits: Sim/Data/HitFxFile.)
        public static Func<string, string, bool> WriteHitFx;
        public static bool CanAssign => WriteHitFx != null;
        // RenameAsset(asset, new name, question): the asset renamed (after asking `question`, when there is one); true if it was.
        public static Func<AttackEffectProfile, string, string, bool> RenameAsset;

        // A preset can be renamed: one never saved always, a saved one in the Unity editor.
        public static bool CanRename(string name) => Get(name) != null && (Asset(name) == null || (RenameAsset != null && WriteHitFx != null));

        // Renames a preset, and every move hitfx.json gives it with it, so they keep it (asking first, saying how many). A
        // working copy standing in for it takes the new name too. False (and why) if it wasn't renamed.
        public static bool Rename(string from, string to, out string why)
        {
            why = null;
            to = to?.Trim() ?? "";
            if (to.Length == 0 || to.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || to.Contains("."))
            {
                why = "a name can't be empty or have . / \\ : * ? \" < > | in it";
                return false;
            }
            if (to == from) return false;
            if (Get(to) != null) { why = "there's a preset called " + to + " already"; return false; }
            if (!CanRename(from)) { why = "it can't be renamed here (the Unity editor renames saved presets)"; return false; }
            var asset = Asset(from);
            if (asset != null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "data", "hitfx.json"), text, renamed;
                int uses;
                try
                {
                    text = File.ReadAllText(path);
                    renamed = HitFxFile.RenamePreset(text, from, to, out uses);
                }
                catch (Exception e) { why = "hitfx.json couldn't be read: " + e.Message; return false; }
                string question = $"Rename the preset \"{from}\" to \"{to}\"?"
                                  + (uses > 0 ? $"\n\n{(uses == 1 ? "1 move" : uses + " moves")} in hitfx.json use it: they're renamed with it, so they keep it." : "");
                if (!RenameAsset(asset, to, question)) { why = "not renamed"; return false; }
                if (uses > 0 && !WriteHitFx(renamed, null))
                {
                    RenameAsset(asset, from, null); // (hitfx.json stayed as it was: so does the preset)
                    why = "hitfx.json couldn't be written: nothing renamed";
                    return false;
                }
                assets.Remove(from);
                assets[to] = asset;
                if (uses > 0) CombatFeel.LoadProfiles();
            }
            var cur = byName[from];
            byName.Remove(from);
            if (cur != asset) cur.name = to; // (a working copy: the asset's own name came with the rename)
            byName[to] = cur;
            Publish();
            return true;
        }

        // Deletes the preset asset of that name (the editor asks first; it goes to the trash): no longer one of the game's
        // presets (moves still naming it in hitfx.json go back to their own look). True if it was deleted.
        public static bool Delete(string name)
        {
            var asset = Asset(name);
            if (asset == null || DeleteAsset == null || !DeleteAsset(asset)) return false;
            assets.Remove(name);
            byName.Remove(name);
            Publish();
            return true;
        }

        // Saves `values` as a new preset asset (or over the one it was saved as): it's one of the game's presets from now on.
        public static AttackEffectProfile SaveNew(AttackEffectProfile values, string suggestedName)
        {
            var made = SaveAsNew?.Invoke(values, suggestedName);
            if (made == null) return null;
            assets[made.name] = made;
            byName[made.name] = made;
            Publish();
            return made;
        }

        static void Publish()
        {
            var entries = new Dictionary<string, HitFxEntry>();
            foreach (var kv in byName) entries[kv.Key] = kv.Value.ToEntry();
            HitFx.SetPresets(entries);
        }
    }
}
