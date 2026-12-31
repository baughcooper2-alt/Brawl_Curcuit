// =============================================================================
// GameUI.Home.cs - HOME, the main menu, in the match broadcast's own language: slanted plates, gold for the one thing to do
// next, the fighters breaking out of the frame.
//   PLAY          the big gold tile, Kaiser and Grudge standing in it (to the mode picker)
//   LOCAL MATCH   Darwin and Koko (straight to the character select)
//   ONLINE MATCH  Echo (the online page; marked SOON until there is online play)
//   the player's fighter, live in 3D, over their name in a broadcast lower third: LEFT / RIGHT change them, A opens CUSTOMIZE.
// The tiles are art (ui/kit/home, drawn by tools/ui/broadcast_art.py at twice their size); the words are live type over them.
// Focus (stick, keys or mouse alike): the tile lifts, its edge lights, a glint crosses it and its fighters step up; a press
// squeezes it. Everything answers at once: the tiles' slide in never holds a press back. Reduced motion: no slides or glints.
// Also the top strip every menu page shares (LNavStrip). See docs/ui-guide.md.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float TileLean = 0.16f, TileArtPad = 14;
        static readonly Color TileInk = Hex("#0B1830");

        // How far in a piece of the page is, 0..1: each starts a moment after the one before.
        float HomeIn(int order) => LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - hubGoT - order * 0.045f) / 0.26f));

        // One tile. `rise`: how far its fighters stand over its top edge.
        bool HomeTile(string id, string plate, string art, Rect r, float rise, int order, System.Action<Rect, float> words)
        {
            bool press = HubItem(id, r);
            float f = LFocusAmt(id), inn = HomeIn(order);
            var m = GUI.matrix;
            var c = GUI.color;
            GUI.matrix = m * Matrix4x4.Translate(new Vector3(-70 * (1 - inn), 0, 0));
            GUI.color = new Color(c.r, c.g, c.b, c.a * inn);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.025f, f) * HubSquish(id), () =>
            {
                Slant(new Rect(r.x + 10, r.y + 12, r.width - r.height * TileLean, r.height), TileLean, new Color(0, 0.02f, 0.08f, 0.35f)); // its shadow
                var pr = Grow(r, plate == "play" ? TileArtPad * r.width / 760 : TileArtPad); // (its glow grows with it)
                HTex(pr, Kit("home/tile-" + plate + "-idle.png"), Color.white);
                if (f > 0.01f) HTex(pr, Kit("home/tile-" + plate + "-focus.png"), A(Color.white, f));
                LGlintBar(new Rect(r.x + 30, r.y + 3, r.width - 60, r.height - 6), LGlint(id), TileLean, 0.4f);
                // the fighters, a step up while it's focused (their feet stay behind the plate's edge)
                var ar = new Rect(r.x, r.y - rise, r.width, r.height + rise);
                float k = 1 + 0.035f * f;
                if (art != null) HTex(new Rect(ar.center.x - ar.width * k / 2, ar.yMax - ar.height * k, ar.width * k, ar.height * k), Kit("home/art-" + art + ".png"), Color.white);
                words(r, f);
            });
            GUI.color = c;
            GUI.matrix = m;
            if (press) { HubSfx("menu_select"); BcBurst("Effects/Sheets/press_burst.png", r.center, r.height * 1.5f); }
            return press;
        }

        void DrawHubMain()
        {
            float now = Time.unscaledTime;
            string id = HomeFighter();
            if (id != null)
            {
                LPreview(2, id, -1, new Rect(880, 150, 760, 790), 0, CustomAlt(id));
                LFidget(2, id);
            }

            if (HomeTile("play", "play", "play", new Rect(76, 272, 760, 276), 48, 0, (r, f) =>
                {
                    HText(new Rect(r.x + 54, r.y + 40, 400, 190), "PLAY", 158, TileInk, TextAnchor.MiddleLeft, false);
                })) HubGo(Screen.HubPlay);
            // the name on a band across the tile's foot, the fighters behind it
            void Band(Rect r, float f, string s)
            {
                const float h = 66;
                var b = new Rect(r.x + h * TileLean / 2 + 3, r.yMax - h - 3, r.width - r.height * TileLean - 6, h);
                Slant(b, TileLean, Color.Lerp(Hex("#07162C"), LAmber, f));
                HText(new Rect(b.x + 22, b.y, b.width - 30, b.height), s, 50, f > 0.5f ? TileInk : Color.white, TextAnchor.MiddleLeft, f <= 0.5f);
            }
            if (HomeTile("local", "half", "local", new Rect(48, 590, 376, 252), 30, 1, (r, f) => Band(r, f, "LOCAL MATCH"))) OpenPick(false, Screen.HubMain);
            if (HomeTile("onlineMatch", "half", "online", new Rect(420, 590, 376, 252), 30, 2, (r, f) =>
                {
                    Band(r, f, "ONLINE MATCH");
                    var soon = new Rect(r.x + 38, r.y + 14, 84, 34); // (there's no online play yet: said before the press, not after)
                    Slant(soon, 0.3f, LAmber);
                    HText(soon, "SOON", 25, TileInk, TextAnchor.MiddleCenter, false);
                })) HubGo(Screen.HubOnline);

            if (id != null) HomeNamePlate(id);

            // the logo flying up from the title
            float lf = (now - logoFlightT) / LCameraBlend;
            if (lf < 1)
            {
                float e = LCalm ? 1 : EaseInOutCubic(lf);
                var r = new Rect(Mathf.Lerp(TitleLogoRect.x, NavLogoRect.x, e), Mathf.Lerp(TitleLogoRect.y, NavLogoRect.y, e),
                                 Mathf.Lerp(TitleLogoRect.width, NavLogoRect.width, e), Mathf.Lerp(TitleLogoRect.height, NavLogoRect.height, e));
                HTex(r, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            }
        }

        // The player's fighter named as a broadcast names them: the stripe in their colour, P1, the name. A new fighter's name
        // wipes in. LEFT / RIGHT (or a click on either arrow) change them; A opens CUSTOMIZE.
        void HomeNamePlate(string id)
        {
            const string pid = "homeFighter";
            var r = new Rect(960, 846, 640, 104);
            const float lean = 0.3f;
            bool press = HubItem(pid, r, true);
            int side = HubSideOf(pid);
            if (press && hubMouse)
            {
                float mx = Event.current.mousePosition.x;
                if (mx < r.x + 110) { side = -1; press = false; } else if (mx > r.xMax - 110) { side = 1; press = false; }
            }
            float f = LFocusAmt(pid), inn = HomeIn(3);
            var m = GUI.matrix;
            var c = GUI.color;
            GUI.matrix = m * Matrix4x4.Translate(new Vector3(60 * (1 - inn), 0, 0));
            GUI.color = new Color(c.r, c.g, c.b, c.a * inn);
            var mark = FighterMarks("bcsn", id, LCyan).stripe;
            ScaledAbout(r.center, HubSquish(pid), () =>
            {
                if (f > 0.01f) Slant(Grow(r, 5), lean, A(LAmber, f));
                else Slant(Grow(r, 2), lean, A(LCyan, 0.85f));
                Slant(r, lean, Color.Lerp(Hex("#081A33"), Hex("#134382"), f));
                Slant(new Rect(r.x, r.y, 18, r.height), lean, mark);
                Slant(new Rect(r.x + 26, r.y, 84, r.height), lean, HP1);
                HText(new Rect(r.x + 26, r.y, 84, r.height), "P1", 54, Color.white);
                float w = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01(LSwapAge(2) / 0.22f));
                HText(new Rect(r.x + 170 + 40 * (1 - w), r.y, r.width - 260, r.height), FighterName(id).ToUpperInvariant(), 84, A(Color.white, w), TextAnchor.MiddleCenter);
                var ac = Color.Lerp(A(Color.white, 0.55f), LAmber, f);
                HTex(new Rect(r.x + 126, r.center.y - 22, 44, 44), KitIcon("arrow-left", true), ac, ScaleMode.ScaleToFit);
                HTex(new Rect(r.xMax - 66, r.center.y - 22, 44, 44), KitIcon("arrow-right", true), ac, ScaleMode.ScaleToFit);
            });
            GUI.color = c;
            GUI.matrix = m;

            if (side != 0)
            {
                var roster = HubRoster();
                int i = Mathf.Max(0, roster.IndexOf(id));
                homeId = roster[(i + side + roster.Count) % roster.Count];
                PlayerPrefs.SetString("bc.homeFighter", homeId);
                PlayerPrefs.Save();
                HubMoveSfx();
            }
            if (press) { customId = id; HubSfx("menu_select"); HubGo(Screen.HubCustom); }
        }

        // The strip along the top of every menu page: the logo, the five pages (the one you're on in gold, sliding across when
        // it changes), and the player's card.
        void LNavStrip()
        {
            if (Time.unscaledTime - logoFlightT >= LCameraBlend) HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            var bar = new Rect(362, 40, 1006, 70);
            const float lean = 0.3f;
            if (UsePadGlyphs) // (NavBumpers: the button on each side goes that way)
            {
                DrawKey(new Rect(bar.x - 58, bar.center.y - 23, 46, 46), RoleKey("lb"));
                DrawKey(new Rect(bar.xMax + 12, bar.center.y - 23, 46, 46), RoleKey("rb"));
            }
            Slant(Grow(bar, 2), lean, A(LCyan, 0.85f));
            Slant(bar, lean, Hex("#081A33"));
            // (each tab as wide as its word asks, the room left over shared out)
            var tabs = new Rect[NavTabs.Length];
            float words = 0, tabX = bar.x;
            for (int i = 0; i < tabs.Length; i++) words += TextWidth(NavTabs[i], 30) + 38;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i] = new Rect(tabX, bar.y, TextWidth(NavTabs[i], 30) + 38 + (bar.width - words) / tabs.Length, bar.height);
                tabX = tabs[i].xMax;
            }
            int cur = NavCurrent();
            if (cur < 0) navGoldAt = -1; // (SOCIAL: the gold is round the player's card; back on a tab it starts there)
            else if (navGoldAt < 0 || LCalm) { navGoldX = tabs[cur].x; navGoldW = tabs[cur].width; }
            else if (Event.current.type == EventType.Repaint)
            {
                float go = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22);
                navGoldX = Mathf.Lerp(navGoldX, tabs[cur].x, go);
                navGoldW = Mathf.Lerp(navGoldW, tabs[cur].width, go);
            }
            if (cur >= 0) navGoldAt = 1;
            var gold = new Rect(navGoldX, bar.y, navGoldW, bar.height);
            if (cur >= 0) Slant(gold, lean, LAmber);
            for (int i = 0; i < NavTabs.Length; i++)
            {
                var r = tabs[i];
                string id = "nav" + i;
                bool press = HubItem(id, r);
                float f = LFocusAmt(id), sq = HubSquish(id);
                bool active = i == cur;
                int tab = i;
                if (f > 0.01f)
                {
                    if (!active) Slant(r, lean, A(Hex("#1C5CAE"), f));
                    Slant(new Rect(r.x - 9, r.yMax - 5, r.width, 5), lean, A(active ? Color.white : LAmber, f)); // (focus: a bar under it, not colour alone)
                }
                else if (i > 0 && i != cur && (cur < 0 || i != cur + 1)) Slant(new Rect(r.x - 1, r.y + 20, 3, r.height - 40), lean, A(LCyan, 0.45f));
                ScaledAbout(r.center, Mathf.Lerp(1, 1.05f, f) * sq, () =>
                {
                    var tc = active ? TileInk : Color.white;
                    const int size = 30;
                    float iz = 30, tw = TextWidth(NavTabs[tab], size), x = r.center.x - (iz + 8 + tw) / 2;
                    HTex(new Rect(x, r.center.y - iz / 2, iz, iz), Bc("Icons/" + NavArt[tab] + ".png"), tc, ScaleMode.ScaleToFit);
                    HText(new Rect(x + iz + 8, r.y, tw + 4, r.height), NavTabs[tab], size, tc, TextAnchor.MiddleLeft, !active);
                });
                if (press && !active) { HubSfx("tab", 0.75f); BcBurst("Effects/Sheets/press_burst.png", r.center, r.height * 1.8f); NavGo(i); }
            }
            NavProfileCard(new Rect(1440, 39, 440, 72)); // the player's own banner, icon, name and title (GameUI.Profile.cs)
        }
        float navGoldX, navGoldW, navGoldAt = -1;
    }
}
