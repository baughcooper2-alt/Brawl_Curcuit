// =============================================================================
// GameUI.Pack.cs - the owner's 2D asset pack (Brawl_Circuit_2D_Asset_Pack: 260 sprites, 16 sheets), installed under
// StreamingAssets/ui/kit/bc with the pack's own folders (Tabs, Buttons, Focus, Fighter_Select, Portraits, Effects, ...).
// The menus are drawn in OnGUI (as the rest of GameUI), so the sprites are read like the rest of the kit (Kit) rather than
// imported as Unity Sprite assets: no second canvas next to the working one.
//   Bc(path)               one sprite ("Tabs/home_focused.png"); null if missing, so every caller keeps a drawn fallback.
//   BcSheet(path, r, t)    a frame of one of the pack's sheets (bc/sprite_sheets.json: cells, fps, loop) at time t.
//   BcBurst(path, centre)  a one-shot sheet (press burst, ring pulse) drawn over the screen until it ends.
//   BcFighter(id)          the pack's art folder for a fighter id (darwin -> Darwin, duddud -> Koko), null if none.
// Buttons (LButton), the tabs (LNav), the fighter select's hex roster and nameplates, the title logo, READY TO BRAWL,
// the VS splash and the match-start wipe use these (GameUI.Lobby.cs / HubSelect.cs / HubVs.cs).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        Texture2D Bc(string rel) => Kit("bc/" + rel);

        // is the pack there at all (its tab art)
        bool BcOn => Bc("Tabs/home_default.png") != null;

        class BcSheetInfo { public int cols, rows, count; public float fps; public bool loop; }
        Dictionary<string, BcSheetInfo> bcSheets;

        BcSheetInfo SheetInfo(string rel)
        {
            if (bcSheets == null)
            {
                bcSheets = new Dictionary<string, BcSheetInfo>();
                try
                {
                    var path = Path.Combine(Application.streamingAssetsPath, "ui", "kit", "bc", "sprite_sheets.json");
                    if (File.Exists(path))
                    {
                        var j = Json.Parse(File.ReadAllText(path)) as List<object>;
                        if (j != null)
                            foreach (var o in j)
                            {
                                var p = Json.Str(o, "path", "").Replace("Assets/BrawlCircuit/UI/", "");
                                bcSheets[p] = new BcSheetInfo
                                {
                                    cols = Json.Int(o, "columns", 1), rows = Json.Int(o, "rows", 1), count = Json.Int(o, "count", 1),
                                    fps = (float)Json.Num(o, "fps", 30), loop = Json.Bool(o, "loop"),
                                };
                            }
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] bc/sprite_sheets.json: " + e.Message); }
            }
            return bcSheets.TryGetValue(rel, out var s) ? s : null;
        }

        // Frame `t` seconds into sheet `rel` drawn in `r` (a non-looping sheet past its end: nothing). False if not drawn.
        bool BcSheet(string rel, Rect r, float t, Color tint)
        {
            if (Event.current.type != EventType.Repaint || t < 0) return false;
            var info = SheetInfo(rel);
            var tex = Bc(rel);
            if (info == null || tex == null) return false;
            int f = Mathf.FloorToInt(t * info.fps);
            if (info.loop) f %= info.count;
            else if (f >= info.count) return false;
            int c = f % info.cols, row = f / info.cols;
            var uv = new Rect((float)c / info.cols, 1 - (row + 1f) / info.rows, 1f / info.cols, 1f / info.rows);
            var o = GUI.color;
            GUI.color = new Color(o.r * tint.r, o.g * tint.g, o.b * tint.b, o.a * tint.a);
            GUI.DrawTextureWithTexCoords(r, tex, uv, true);
            GUI.color = o;
            return true;
        }

        // the one-shot sheets playing over the menus (drawn last each frame: BcDrawBursts)
        readonly List<(string rel, Rect r, float at)> bcBursts = new List<(string, Rect, float)>();

        void BcBurst(string rel, Vector2 centre, float size)
        {
            if (LCalm) return;
            var tex = Bc(rel);
            if (tex == null) return;
            var info = SheetInfo(rel);
            float aspect = info != null ? (tex.width / (float)info.cols) / (tex.height / (float)info.rows) : 1;
            bcBursts.Add((rel, new Rect(centre.x - size * aspect / 2, centre.y - size / 2, size * aspect, size), Time.unscaledTime));
        }

        void BcDrawBursts()
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = bcBursts.Count - 1; i >= 0; i--)
                if (!BcSheet(bcBursts[i].rel, bcBursts[i].r, Time.unscaledTime - bcBursts[i].at, Color.white)) bcBursts.RemoveAt(i);
        }

        // The pack's art folder name for a fighter, or null (a fighter the pack has no art for).
        static string BcFighter(string id) => id == "darwin" ? "Darwin" : id == "duddud" ? "Koko" : id == "croakus" ? "Croakus" : id == "kroakus" ? "Kroakus" : id == "briggs" ? "Briggs" : id == "finn" ? "Finn" : id == "kaiser" ? "Kaiser" : id == "grudge" ? "Grudge" : id == "echo" ? "Echo" : id == "scourge" ? "Scourge" : id == "cairn" ? "Cairn" : id == "maverick" ? "Maverick" : id == "jackpot" ? "Jackpot" : id == "kurenai" ? "Kurenai" : id == "morana" ? "Morana" : null;

        Texture2D BcPortrait(string id, string file) => BcFighter(id) is string n ? Bc("Portraits/" + n + "/" + file) : null;

        // A state sprite: `stem` + _default / _focused / _pressed / _disabled (buttons) or _active (tabs), with the plain
        // default when a state's picture is missing.
        Texture2D BcState(string stem, string state) => Bc(stem + "_" + state + ".png") ?? Bc(stem + "_default.png");

        // The cyan focus brackets round `r` (four corner pieces), `a` their strength; they close in as they appear.
        void BcBrackets(Rect r, float a, float size = 30)
        {
            if (a <= 0.01f) return;
            float gap = 10 * (1 - a);
            var c = new Color(1, 1, 1, a);
            HTex(new Rect(r.x - gap - 6, r.y - gap - 6, size, size), Bc("Focus/corner_top_left.png"), c, ScaleMode.StretchToFill);
            HTex(new Rect(r.xMax + gap + 6 - size, r.y - gap - 6, size, size), Bc("Focus/corner_top_right.png"), c, ScaleMode.StretchToFill);
            HTex(new Rect(r.x - gap - 6, r.yMax + gap + 6 - size, size, size), Bc("Focus/corner_bottom_left.png"), c, ScaleMode.StretchToFill);
            HTex(new Rect(r.xMax + gap + 6 - size, r.yMax + gap + 6 - size, size, size), Bc("Focus/corner_bottom_right.png"), c, ScaleMode.StretchToFill);
        }
    }
}
