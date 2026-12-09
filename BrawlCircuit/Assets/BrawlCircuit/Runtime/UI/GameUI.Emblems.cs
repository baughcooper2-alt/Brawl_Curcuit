// =============================================================================
// GameUI.Emblems.cs - fighter and series emblems on the menus and the HUD.
//
// Which emblem is whose is data/emblems.json (Sim/Data/Emblems.cs: the one lookup); the pictures are ui/emblems/<name>.png,
// white silhouettes on alpha (tools/ui/fighter_emblems.py), so drawing one with GUI.color set paints it that colour: a
// player slot's HUD colour, white on the menus. Shown:
//   - the fighter select: beside the name on each player's panel (following the fighter under their chip, staying with the
//     pick; RANDOM keeps its "?"). (The tiles' corner badge is gone; each player card shows the series logo
//     behind the fighter's name, LogoBehind.)
//   - the damage HUD: just left of the percent, in the player's slot colour, at a fixed spot (the digits start after it);
//   - the results: big beside the winner's name; on each placing card their series' logo (SeriesLogo: ui/logos/, the
//     owner's logo sheet, tools/ui/series_logos.py) big and faint behind them (LogoBehind);
//   - the stage select: a stage's world's emblem in the corner of its tile and beside its name on the select screen's
//     STAGE plate (hidden for a stage tied to no series).
// A fighter's emblem is square; a shared series logo keeps its own shape (ui/emblems/series/: the Marvel wordmark is wide),
// and is drawn as wide as its slot allows (EmblemWidth: up to 1.7x its height on the menus, 1.45x on the damage HUD, where
// the cards sit close), so its letters stay big enough to read.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly Dictionary<string, Texture2D> emblemPics = new Dictionary<string, Texture2D>();

        // An emblem picture by name (null if there's no such file).
        static Texture2D EmblemPic(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (emblemPics.TryGetValue(name, out var t)) return t;
            t = null;
            string file = Path.Combine(Application.streamingAssetsPath, "ui", "emblems", name + ".png");
            if (File.Exists(file))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                if (!t.LoadImage(File.ReadAllBytes(file))) t = null;
            }
            emblemPics[name] = t;
            return t;
        }

        static readonly Dictionary<string, Texture2D> logoPics = new Dictionary<string, Texture2D>();

        // A fighter's series logo (data/emblems.json "logos", ui/logos/<name>.png; forms and skins: their base's), null for none.
        static Texture2D SeriesLogo(string charId)
        {
            string name = Emblems.LogoFor(charId);
            if (string.IsNullOrEmpty(name)) return null;
            if (logoPics.TryGetValue(name, out var t)) return t;
            t = null;
            string file = Path.Combine(Application.streamingAssetsPath, "ui", "logos", name + ".png");
            if (File.Exists(file))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                if (!t.LoadImage(File.ReadAllBytes(file))) t = null;
            }
            logoPics[name] = t;
            return t;
        }

        // A series logo big and faint in a portrait's backdrop (drawn before the fighter, so they stand in front of it): fitted
        // into `fit` of the rect keeping its shape, centred a little above the middle (as the select tiles bake theirs).
        static void LogoBehind(Rect r, Texture2D logo, Color tint, float alpha, float fitW = 0.9f, float fitH = 0.8f)
        {
            if (logo == null || Event.current.type != EventType.Repaint) return;
            float s = Mathf.Min(r.width * fitW / logo.width, r.height * fitH / logo.height);
            float w = logo.width * s, h = logo.height * s;
            var old = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha * old.a);
            GUI.DrawTexture(new Rect(r.center.x - w / 2, r.y + r.height * 0.46f - h / 2, w, h), logo, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        // A fighter's emblem (a form or other character with a base fighter: its base's), null for none.
        static Texture2D FighterEmblem(string charId) => EmblemPic(Emblems.ForFighter(charId));

        // ...of a fighter in a match: who they are (a dev swap keeps who they were).
        static Texture2D FighterEmblem(Fighter f) => f == null ? null : FighterEmblem(f.baseChar ?? f.charId);

        // A stage's world's emblem (null: tied to no series; the slot stays hidden).
        static Texture2D SeriesEmblem(string stageId) => stageId == null || stageId == "random" ? null : EmblemPic(Emblems.ForStage(stageId));

        // How wide an emblem `h` tall is drawn: a square one h, a wide one (the Marvel wordmark) up to maxWiden x h.
        static float EmblemWidth(Texture2D pic, float h, float maxWiden = 1.7f) =>
            pic == null || pic.height <= 0 ? h : h * Mathf.Clamp(pic.width / (float)pic.height, 1, maxWiden);

        // An emblem `h` tall at (x, y), as wide as it needs (EmblemWidth); returns its width.
        static float DrawEmblemAt(float x, float y, float h, Texture2D pic, Color fill, Color ring, float ringW = 1.5f, float maxWiden = 1.7f)
        {
            if (pic == null) return 0;
            float w = EmblemWidth(pic, h, maxWiden);
            DrawEmblem(new Rect(x, y, w, h), pic, fill, ring, ringW);
            return w;
        }

        // An emblem in colour `fill` (its alpha the picture's), ringed in `ring` `ringW` wide (0: none) so it reads on anything.
        static void DrawEmblem(Rect r, Texture2D pic, Color fill, Color ring, float ringW = 1.5f)
        {
            if (pic == null || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            if (ringW > 0 && ring.a > 0)
            {
                GUI.color = new Color(ring.r, ring.g, ring.b, ring.a * old.a);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4;
                    GUI.DrawTexture(new Rect(r.x + Mathf.Cos(a) * ringW, r.y + Mathf.Sin(a) * ringW, r.width, r.height), pic, ScaleMode.ScaleToFit);
                }
            }
            GUI.color = new Color(fill.r, fill.g, fill.b, fill.a * old.a);
            GUI.DrawTexture(r, pic, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        // An emblem on a small dark rounded plate (the corner badge on fighter and stage tiles). r is the square slot in the
        // corner; a wide logo's plate grows leftward from its right edge (the corner stays put).
        static void EmblemBadge(Rect r, Texture2D pic, Color rim)
        {
            if (pic == null) return;
            float pad = Mathf.Max(2, r.height * 0.12f);
            float iw = EmblemWidth(pic, r.height - pad * 2, 1.8f);
            if (iw > r.height - pad * 2) pad = Mathf.Max(1.5f, r.height * 0.08f); // (a wide logo: a thinner margin, more letter)
            iw = EmblemWidth(pic, r.height - pad * 2, 1.8f);
            var plate = new Rect(r.xMax - iw - pad * 2, r.y, iw + pad * 2, r.height);
            Fill(plate, new Color(0.02f, 0.04f, 0.1f, 0.78f));
            Frame(plate, new Color(rim.r, rim.g, rim.b, 0.8f), 1);
            DrawEmblem(new Rect(plate.x + pad, plate.y + pad, iw, plate.height - pad * 2), pic, Color.white, Color.clear, 0);
        }
    }
}
