// =============================================================================
// GameUI.Profile.cs - the player's profile banner: a wide card with a banner picture (or a slanted colour gradient),
// a profile icon in a hexagon frame, the player's name and a title under it. Shown as the menu's player chip (every hub
// screen) and large in CUSTOMIZE > PROFILE, where the banner, icon and title are chosen (APPLY saves; leaving CUSTOMIZE
// drops what wasn't applied).
// The choices come from StreamingAssets/data/profile_cosmetics.json (add banners / icons / titles there, no code);
// the applied ones are saved in PlayerPrefs (bc.profile.banner / .icon / .title).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        class ProfileItem
        {
            public string id, name, image, unlock;
            public Color c1, c2, accent = new Color(0.19f, 0.85f, 1f), color = Color.clear;
            public bool gradient;
        }

        List<ProfileItem> profBanners, profIcons, profTitles;

        void LoadProfileData()
        {
            if (profBanners != null) return;
            profBanners = new List<ProfileItem>();
            profIcons = new List<ProfileItem>();
            profTitles = new List<ProfileItem>();
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "data", "profile_cosmetics.json");
                if (File.Exists(path))
                {
                    var j = Json.Parse(File.ReadAllText(path));
                    Fill(Json.Arr(j, "banners"), profBanners);
                    Fill(Json.Arr(j, "icons"), profIcons);
                    Fill(Json.Arr(j, "titles"), profTitles);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] profile_cosmetics.json: " + e.Message); }
            if (profBanners.Count == 0) profBanners.Add(new ProfileItem { id = "circuit", name = "Circuit Blue", gradient = true, c1 = new Color(0.04f, 0.17f, 0.35f), c2 = new Color(0, 0.65f, 0.84f) });
            if (profIcons.Count == 0) profIcons.Add(new ProfileItem { id = "star", name = "Star", image = "bc/Icons/star.png", color = new Color(0.19f, 0.85f, 1f) });
            if (profTitles.Count == 0) profTitles.Add(new ProfileItem { id = "rookie", name = "CIRCUIT ROOKIE" });
        }

        static void Fill(List<object> arr, List<ProfileItem> into)
        {
            if (arr == null) return;
            foreach (var o in arr)
            {
                var it = new ProfileItem
                {
                    id = Json.Str(o, "id", null), name = Json.Str(o, "name", ""), image = Json.Str(o, "image", null), unlock = Json.Str(o, "unlock", null),
                };
                if (it.id == null) continue;
                var cols = Json.Arr(o, "colors");
                if (cols != null && cols.Count >= 2 && ColorUtility.TryParseHtmlString(cols[0] as string, out var a) && ColorUtility.TryParseHtmlString(cols[1] as string, out var b))
                { it.gradient = true; it.c1 = a; it.c2 = b; }
                if (ColorUtility.TryParseHtmlString(Json.Str(o, "accent", "") ?? "", out var ac)) it.accent = ac;
                if (ColorUtility.TryParseHtmlString(Json.Str(o, "color", "") ?? "", out var ic)) it.color = ic;
                into.Add(it);
            }
        }

        // the applied choices, and CUSTOMIZE's unapplied ones (-1: none pending)
        int ProfIndex(List<ProfileItem> list, string key)
        {
            LoadProfileData();
            string id = PlayerPrefs.GetString("bc.profile." + key, "");
            int i = list.FindIndex(x => x.id == id);
            return i < 0 ? 0 : i;
        }

        readonly int[] profPending = { -1, -1, -1 }; // banner, icon, title
        static readonly string[] ProfKeys = { "banner", "icon", "title" };
        List<ProfileItem> ProfList(int k) => k == 0 ? profBanners : k == 1 ? profIcons : profTitles;
        int ProfShown(int k) { LoadProfileData(); return profPending[k] >= 0 ? profPending[k] : ProfIndex(ProfList(k), ProfKeys[k]); }
        bool ProfDirty => profPending[0] >= 0 && profPending[0] != ProfIndex(profBanners, "banner")
                          || profPending[1] >= 0 && profPending[1] != ProfIndex(profIcons, "icon")
                          || profPending[2] >= 0 && profPending[2] != ProfIndex(profTitles, "title");

        void ProfApply()
        {
            for (int k = 0; k < 3; k++)
                if (profPending[k] >= 0) PlayerPrefs.SetString("bc.profile." + ProfKeys[k], ProfList(k)[profPending[k]].id);
            PlayerPrefs.Save();
            ProfCancel();
        }

        void ProfCancel() { profPending[0] = profPending[1] = profPending[2] = -1; }

        string ProfileName => game.players.Count > 0 && !string.IsNullOrEmpty(game.players[0].tag) ? game.players[0].tag.ToUpperInvariant() : "PLAYER 1";

        // a cached left-to-right gradient picture (bilinear: two pixels make the whole ramp)
        readonly Dictionary<(Color, Color), Texture2D> gradTex = new Dictionary<(Color, Color), Texture2D>();
        Texture2D Grad(Color a, Color b)
        {
            if (gradTex.TryGetValue((a, b), out var t) && t != null) return t;
            t = new Texture2D(2, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels(new[] { a, b });
            t.Apply();
            return gradTex[(a, b)] = t;
        }

        // The profile card in `r` with the shown (or pending) banner, icon and title.
        void ProfileCard(Rect r, bool pending)
        {
            LoadProfileData();
            var bn = profBanners[pending ? ProfShown(0) : ProfIndex(profBanners, "banner")];
            var ic = profIcons[pending ? ProfShown(1) : ProfIndex(profIcons, "icon")];
            var ti = profTitles[pending ? ProfShown(2) : ProfIndex(profTitles, "title")];
            if (Event.current.type != EventType.Repaint) return;
            // the banner: its picture cropped to fill, or the gradient, with a slanted accent stripe
            var img = bn.image != null ? Kit(bn.image) : null;
            if (img != null)
            {
                float ta = img.width / (float)img.height, ra = r.width / r.height;
                var uv = ta > ra ? new Rect((1 - ra / ta) / 2, 0, ra / ta, 1) : new Rect(0, (1 - ta / ra) / 2, 1, ta / ra);
                GUI.DrawTextureWithTexCoords(r, img, uv, true);
            }
            else HTex(r, Grad(bn.c1, bn.c2), Color.white);
            Skewed(new Rect(r.x + r.width * 0.62f, r.y, r.height * 0.18f, r.height), 0.35f, () => HTex(new Rect(r.x + r.width * 0.62f, r.y, r.height * 0.18f, r.height), Tex(Color.white), A(bn.accent, 0.35f)));
            // a dark fade from the left, so the name always reads
            HTex(new Rect(r.x, r.y, r.width * 0.75f, r.height), Grad(new Color(0.02f, 0.06f, 0.12f, 0.85f), new Color(0.02f, 0.06f, 0.12f, 0)), Color.white);
            HTex(new Rect(r.x, r.y, r.width, Mathf.Max(2, r.height * 0.03f)), Tex(Color.white), A(bn.accent, 0.9f));
            HTex(new Rect(r.x, r.yMax - Mathf.Max(2, r.height * 0.03f), r.width, Mathf.Max(2, r.height * 0.03f)), Tex(Color.white), A(bn.accent, 0.9f));
            // the icon in its hexagon
            float hh = r.height * 0.86f, hw = hh * 384f / 332f;
            var hex = new Rect(r.x + r.height * 0.1f, r.center.y - hh / 2, hw, hh);
            DrawProfileIcon(hex, ic);
            // name and title
            float tx = hex.xMax + r.height * 0.14f;
            HText(new Rect(tx, r.y + r.height * 0.08f, r.xMax - tx - 10, r.height * 0.52f), ProfileName, Mathf.RoundToInt(r.height * 0.4f), LWhite, TextAnchor.LowerLeft);
            HBody(new Rect(tx, r.y + r.height * 0.58f, r.xMax - tx - 10, r.height * 0.32f), ti.name, Mathf.RoundToInt(r.height * 0.22f), LAmber, TextAnchor.UpperLeft);
        }

        void DrawProfileIcon(Rect hex, ProfileItem ic)
        {
            var mask = Bc("Fighter_Select/Hex_Frames/hex_portrait_mask.png");
            if (ic.color.a > 0 && mask != null) HTex(hex, mask, A(ic.color * 0.35f, 1), ScaleMode.ScaleToFit);
            else HTex(hex, Bc("Fighter_Select/Hex_Frames/hex_default.png"), Color.white, ScaleMode.ScaleToFit);
            var pic = ic.image != null ? Kit(ic.image) : null;
            if (pic != null)
            {
                bool symbol = ic.color.a > 0;
                var inner = symbol ? new Rect(hex.x + hex.width * 0.27f, hex.y + hex.height * 0.22f, hex.width * 0.46f, hex.height * 0.56f)
                                   : new Rect(hex.x + hex.width * 0.08f, hex.y + hex.height * 0.04f, hex.width * 0.84f, hex.height * 0.92f);
                HTex(inner, pic, symbol ? ic.color : Color.white, ScaleMode.ScaleToFit);
            }
            HTex(hex, Bc("Fighter_Select/Hex_Frames/hex_player1.png"), Color.white, ScaleMode.ScaleToFit);
        }

        // CUSTOMIZE > PROFILE: the card large, then a row each for BANNER, ICON and TITLE (LEFT / RIGHT, A or a click: the
        // next one), each showing a preview of its choice and its place in the list.
        void DrawProfileTab(Rect panel)
        {
            LoadProfileData();
            ProfileCard(new Rect(panel.x + 24, panel.y + 18, panel.width - 48, 150), true);
            string[] names = { "BANNER", "ICON", "TITLE" };
            for (int k = 0; k < 3; k++)
            {
                var row = new Rect(panel.x + 24, panel.y + 186 + k * 74, panel.width - 48, 64);
                string id = "prof" + k;
                bool press = HubItem(id, row, true);
                int side = HubSideOf(id);
                var list = ProfList(k);
                int cur = ProfShown(k);
                if (side != 0 || press)
                {
                    profPending[k] = (cur + (side != 0 ? side : 1) + list.Count) % list.Count;
                    cur = profPending[k];
                    HubMoveSfx();
                }
                float f = LFocusAmt(id);
                HTex(row, BcOn ? Bc("Panels/settings_row.png") : Tex(Color.white), BcOn ? A(Color.white, 0.85f + 0.15f * f) : A(LNavy, 0.8f), ScaleMode.StretchToFill);
                if (BcOn) BcBrackets(row, f, 20);
                HText(new Rect(row.x + 20, row.y, 150, row.height), names[k], 30, f > 0.5f ? LAmber : LWhite, TextAnchor.MiddleLeft);
                var it = list[cur];
                // a small preview of the choice
                var pv = new Rect(row.x + 225, row.y + 8, 110, row.height - 16);
                if (k == 0)
                {
                    var img = it.image != null ? Kit(it.image) : null;
                    if (img != null) HTex(pv, img, Color.white, ScaleMode.ScaleAndCrop);
                    else HTex(pv, Grad(it.c1, it.c2), Color.white);
                }
                else if (k == 1)
                {
                    float hh = row.height - 12;
                    DrawProfileIcon(new Rect(pv.x + 22, row.y + 6, hh * 384f / 332f, hh), it);
                }
                HTex(new Rect(row.x + 175, row.center.y - 20, 40, 40), BcOn ? Bc("Focus/arrow_left.png") : KitIcon("arrow-left", true), A(Color.white, 0.5f + 0.5f * f), ScaleMode.ScaleToFit);
                HText(new Rect(row.x + 345, row.y, row.width - 495, row.height), it.name.ToUpperInvariant(), 28, LWhite, TextAnchor.MiddleLeft);
                HBody(new Rect(row.xMax - 150, row.y, 85, row.height), (cur + 1) + " / " + list.Count, 22, LCyan, TextAnchor.MiddleCenter);
                HTex(new Rect(row.xMax - 58, row.center.y - 20, 40, 40), BcOn ? Bc("Focus/arrow_right.png") : KitIcon("arrow-right", true), A(Color.white, 0.5f + 0.5f * f), ScaleMode.ScaleToFit);
            }
        }
    }
}
