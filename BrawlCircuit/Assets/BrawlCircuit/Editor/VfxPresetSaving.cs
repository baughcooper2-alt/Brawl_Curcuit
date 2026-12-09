// =============================================================================
// VfxPresetSaving.cs - saving effect presets (AttackEffectProfile) to the
// project, for the VFX arena's SAVE / DUPLICATE (or anything else that edits a
// working copy). Editor only: plugged into VfxPresets when the editor loads, so a
// build has none of it and can't save.
//   * SaveOver: asks first, naming the moves hitfx.json gives that preset, then
//     copies the working copy's values into the asset, recorded for Undo
//     (Edit > Undo puts the asset back).
//   * SaveAsNew: asks for a name in Resources/BrawlCircuit/VfxPresets (the game
//     only finds presets there) and makes the asset; a name that's taken is a
//     SaveOver of that one (asked the same way). A new asset is just a file: to
//     undo it, delete it.
//   * DeleteAsset: asks first, naming the moves hitfx.json still gives it (they go
//     back to their own look, and the presets check flags them until hitfx.json
//     changes), then moves it to the trash (get it back from there).
// Undo / redo, or an edit to a preset asset in the Inspector, tells VfxPresets
// (AssetsChanged), so the arena knows which working copies now differ.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Feel;
using UnityEditor;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    [InitializeOnLoad]
    static class VfxPresetSaving
    {
        const string Folder = "Assets/BrawlCircuit/Resources/" + VfxPresets.Folder;

        static VfxPresetSaving()
        {
            VfxPresets.SaveOver = SaveOver;
            VfxPresets.SaveAsNew = SaveAsNew;
            VfxPresets.DeleteAsset = DeleteAsset;
            VfxPresets.WriteHitFx = WriteHitFx;
            VfxPresets.RenameAsset = RenameAsset;
            Undo.undoRedoPerformed += VfxPresets.NotifyAssetsChanged;
        }

        // Which moves use a preset (hitfx.json), for the question before it's overwritten.
        static string UsedBy(string name)
        {
            var who = new List<string>();
            foreach (var (by, preset) in HitFx.PresetRefs())
                if (preset == name) who.Add(by);
            if (who.Count == 0) return "No move uses it yet (hitfx.json).";
            var shown = who.Count > 8 ? who.GetRange(0, 8) : who;
            return (who.Count == 1 ? "1 move uses it: " : who.Count + " moves use it: ") + string.Join(", ", shown) + (who.Count > 8 ? "..." : "")
                   + ". They'll all look and sound like this.";
        }

        static bool SaveOver(AttackEffectProfile values, AttackEffectProfile asset)
        {
            if (values == null || asset == null || !AssetDatabase.Contains(asset)) return false;
            if (!EditorUtility.DisplayDialog("Save effect preset",
                    $"Overwrite \"{asset.name}\" ({AssetDatabase.GetAssetPath(asset)}) with these settings?\n\n{UsedBy(asset.name)}\n\nEdit > Undo puts it back.",
                    "Overwrite", "Cancel")) return false;
            Undo.RecordObject(asset, "Save effect preset " + asset.name);
            string name = asset.name;
            EditorUtility.CopySerialized(values, asset);
            asset.name = name; // (CopySerialized brings the copy's name too)
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return true;
        }

        // The VFX arena's ASSIGN TO A MOVE: hitfx.json rewritten with one preset changed (Sim/Data/HitFxFile keeps the rest of
        // it as it was). Asks first when it replaces or takes away a preset a move already had.
        const string HitFxPath = "Assets/StreamingAssets/data/hitfx.json";

        static bool WriteHitFx(string text, string question)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (question != null && !EditorUtility.DisplayDialog("Assign effect preset", question, "OK", "Cancel")) return false;
            File.WriteAllText(HitFxPath, text);
            AssetDatabase.ImportAsset(HitFxPath);
            return true;
        }

        // A preset asset renamed (after asking `question`, when there is one). VfxPresets.Rename renames it in hitfx.json too.
        static bool RenameAsset(AttackEffectProfile asset, string to, string question)
        {
            if (asset == null || !AssetDatabase.Contains(asset)) return false;
            if (question != null && !EditorUtility.DisplayDialog("Rename effect preset", question, "Rename", "Cancel")) return false;
            string error = AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(asset), to);
            if (string.IsNullOrEmpty(error)) return true;
            EditorUtility.DisplayDialog("Not renamed", error, "OK");
            return false;
        }

        static bool DeleteAsset(AttackEffectProfile asset)
        {
            if (asset == null || !AssetDatabase.Contains(asset)) return false;
            string path = AssetDatabase.GetAssetPath(asset), name = asset.name;
            var who = new List<string>();
            foreach (var (by, preset) in HitFx.PresetRefs())
                if (preset == name) who.Add(by);
            string uses = who.Count == 0 ? "No move uses it (hitfx.json)."
                : $"hitfx.json still gives it to {(who.Count == 1 ? "1 move" : who.Count + " moves")}: {string.Join(", ", who.Count > 8 ? who.GetRange(0, 8) : who)}{(who.Count > 8 ? "..." : "")}. "
                  + "They'll go back to their own look, and the presets check will flag them until hitfx.json stops naming it.";
            if (!EditorUtility.DisplayDialog("Delete effect preset", $"Move \"{name}\" ({path}) to the trash?\n\n{uses}\n\nYou can get it back from the trash.",
                    "Move to Trash", "Cancel")) return false;
            return AssetDatabase.MoveAssetToTrash(path);
        }

        static AttackEffectProfile SaveAsNew(AttackEffectProfile values, string suggested)
        {
            if (values == null) return null;
            string path = EditorUtility.SaveFilePanelInProject("Save effect preset", suggested, "asset",
                "A name for the preset. Keep it in Resources/BrawlCircuit/VfxPresets: the game only finds presets there.", Folder);
            if (string.IsNullOrEmpty(path)) return null;
            path = path.Replace('\\', '/');
            if (Path.GetDirectoryName(path)?.Replace('\\', '/') != Folder)
            {
                EditorUtility.DisplayDialog("Not saved", "Effect presets go in " + Folder + ": the game only finds them there.", "OK");
                return null;
            }
            var existing = AssetDatabase.LoadAssetAtPath<AttackEffectProfile>(path);
            if (existing != null) return SaveOver(values, existing) ? existing : null;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                EditorUtility.DisplayDialog("Not saved", path + " is something else already.", "OK");
                return null;
            }
            var asset = ScriptableObject.CreateInstance<AttackEffectProfile>();
            EditorUtility.CopySerialized(values, asset);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
