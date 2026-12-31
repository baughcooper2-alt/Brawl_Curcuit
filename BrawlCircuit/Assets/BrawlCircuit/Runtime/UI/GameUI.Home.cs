// =============================================================================
// GameUI.Home.cs - HOME, the main menu, in the match broadcast's own language: slanted plates, gold for the one thing to do
// next, the fighters breaking out of the frame.
//   PLAY          the big gold tile, Kaiser and Grudge standing in it (to the mode picker)
//   LOCAL MATCH   Darwin and Koko (straight to the character select)
//   ONLINE MATCH  Echo (the online page; marked SOON until there is online play)
//   the player's fighter, live in 3D, over their name in a broadcast lower third: LEFT / RIGHT change them, A opens CUSTOMIZE.
// The tiles are art (ui/kit/home, drawn by tools/ui/broadcast_art.py at twice their size); the words are live type over them.
// Focus (stick, keys or mouse alike): a gold frame, arrows beside it, a glint across it and its fighters step up; a press
// squeezes it. Everything answers at once: the tiles' way on never holds a press back. Its plates, frames and arrows: GameUI.Slab.cs.
// Also the top strip every menu page shares (LNavStrip). See docs/ui-guide.md.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float TileLean = 0.16f, HomeLean = 0.28f; // (HOME's and the mode pages' big tiles lean as far as the strip of pages)
        static readonly Color TileInk = Hex("#0B1830");

        // How far in a piece of the page is, 0..1: each starts a moment after the one before.
        float HomeIn(int order) => LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - hubGoT - order * 0.045f) / 0.26f));

        // The left edge of a leaning plate at height `y`, and the arrows pointing at it.
        static float LeftAt(Rect r, float lean, float y) => r.x + (r.center.y - y) * lean;
        void PlateArrows(Rect r, float lean, float f, float h, float y)
        {
            if (f <= 0.01f) return;
            float x = LeftAt(r, lean, y);
            h = Mathf.Min(h, (x + SideRoom) / 2.15f); // (all three stay in the window, smaller where there's no room beside the plate)
            Chevrons(new Vector2(x - h * 0.16f, y), h, f);
        }

        // A picture filling `at`, for a Slab.
        static Look Pic(Look k, Texture t, Rect at, float a = 1) { k.pic = t; k.picAt = at; k.picUv = new Rect(0, 0, 1, 1); k.picA = t != null ? a : 0; return k; }

        // One big tile, `box` its reach across. `rise`: how far its fighters stand over its top edge. A gold frame with the arrows beside it
        // while focused, a thin gold line else. `side`: the side of the screen it comes on from. `arrows` 1: from the left, -1: from the right.
        bool HomeTile(string id, string plate, string art, Rect box, float rise, int order, System.Action<Rect, float> words, int side = -1, int arrows = 1, bool soon = false)
        {
            var swipe = SwipeOn(side, order);
            bool press = HubItem(id, box);
            float f = LFocusAmt(id);
            var r = Unlean(box, HomeLean);
            ScaledAbout(box.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
            {
                if (f < 0.99f) Shadow(r, HomeLean, 0.4f * (1 - f));
                GoldDepth(r, HomeLean, f);
                Slab(r, HomeLean, Pic(Flat(Hex(plate == "play" ? "#F5A81C" : "#0B2344")), Kit("home/tile-" + plate + "-idle.png"), box));
                if (f > 0.01f && plate != "play") Slab(r, HomeLean, Pic(Flat(Color.clear), Kit("home/tile-" + plate + "-focus.png"), box, f));
                GoldFrame(r, HomeLean, f);
                // the fighters, a step up while it's focused (their feet stay behind the plate's edge)
                var ar = new Rect(box.x, box.y - rise, box.width, box.height + rise);
                float k = 1 + 0.03f * f;
                if (art != null) HTex(new Rect(ar.center.x - ar.width * k / 2, ar.yMax - ar.height * k, ar.width * k, ar.height * k), Kit("home/art-" + art + ".png"), soon ? new Color(0.45f, 0.5f, 0.6f, 1) : Color.white);
                words(r, f);
                if (soon) Ribbon(Grow(r, -2), HomeLean, "SOON", 190, 66, 40, true);
                if (LGlint(id) < 1 && !LCalm) { var g = Flat(Color.clear); g.top = g.mid = g.low = new Color(1, 1, 1, 0.02f); g.glint = LGlint(id); Slab(r, HomeLean, g); }
            });
            float ah = box.height * 0.32f, ay = box.yMax - ah * 0.78f;
            if (arrows > 0) PlateArrows(Grow(r, 5), HomeLean, f, ah, ay);
            else if (arrows < 0 && f > 0.01f) Chevrons(new Vector2(LeftAt(r, HomeLean, ay) + r.width + 5 + ah * 0.16f, ay), ah, f, -1);
            SwipeEnd(swipe);
            if (press) { HubSfx("menu_select"); BcBurst("Effects/Sheets/press_burst.png", box.center, box.height * 1.5f); }
            return press;
        }

        // The dark band along a gold tile's foot, clearing toward its right, and its name in gold on it.
        void GoldBand(Rect r, string s, int size, float h, float reach = 0.62f)
        {
            var b = Foot(Grow(r, -4), h, HomeLean);
            var dark = Hex("#1C1206");
            float w = b.width * reach;
            var at = new Rect(b.x + w * 0.45f, b.y, w * 0.55f, h);
            var full = new Rect(b.x, b.y, w, h);
            Slab(full, HomeLean, Pic(Flat(A(dark, 0)), Grad(A(dark, 0.84f), A(dark, 0)), at));
            Slab(new Rect(b.x + h * HomeLean / 2, b.y - 1, w, 2.5f), 0, Pic(Flat(A(MGoldPale, 0)), Grad(A(MGoldPale, 0.95f), A(MGoldPale, 0)), new Rect(b.x + w * 0.3f, b.y - 1, w * 0.7f, 2.5f)));
            GoldText(new Rect(b.x + 34, b.y + 2, w, h), s, size);
        }

        // A tile's name on a navy band along its foot: gold under dark letters while focused.
        void NameBand(Rect r, float f, string s, float h, float lean, int size, bool dim = false, bool gold = false)
        {
            var b = Foot(Grow(r, -1.5f), h, lean);
            Slab(b, lean, new Look { top = A(Hex("#12305A"), 0.96f), mid = A(Hex("#0A2142"), 0.96f), low = A(Hex("#061731"), 0.96f) });
            if (f > 0.01f || gold) { var k = GoldLook(GoldPulse); k.edgeW = 0; float a = gold ? 1 : f; k.top.a = k.mid.a = k.low.a = a; Slab(b, lean, k); }
            bool ink = gold || f > 0.5f;
            FitText(new Rect(b.x + 26, b.y, b.width - 46, b.height), s, size, ink ? TileInk : dim ? HMuted : Color.white, TextAnchor.MiddleLeft, !ink);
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

            if (HomeTile("play", "play", "play", new Rect(132, 262, 820, 318), 54, 0, (r, f) => GoldBand(r, "PLAY", 116, 122))) HubGo(Screen.HubPlay);
            // the name on a band across the tile's foot, the fighters behind it
            if (HomeTile("local", "half", "local", new Rect(98, 630, 430, 252), 30, 1, (r, f) => NameBand(r, f, "LOCAL MATCH", 70, HomeLean, 52))) OpenPick(false, Screen.HubMain);
            // (there's no online play yet: said before the press, not after)
            if (HomeTile("onlineMatch", "half", "online", new Rect(478, 630, 430, 252), 30, 2, (r, f) => NameBand(r, f, "ONLINE MATCH", 70, HomeLean, 52, true), -1, -1, true)) HubGo(Screen.HubOnline);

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

        // A name's plate: navy between two gold ends, a line along its top and foot.
        void NamePlate(Rect r, float lean, float f)
        {
            Shadow(r, lean, 0.4f);
            var k = NavyLook(); k.edgeW = 0; k.glow = A(Hex("#FFC22E"), f * (0.6f + 0.4f * GoldPulse)); k.glowW = 34; k.inner = 0.3f * f;
            Slab(r, lean, k);
            var line = Color.Lerp(MLine, Color.Lerp(MGold, MGoldPale, GoldPulse), f);
            float lw = Mathf.Lerp(3, 7, f);
            Slab(new Rect(r.x + (r.height / 2 - lw / 2) * lean, r.y, r.width, lw), 0, Flat(line));
            Slab(new Rect(r.x - (r.height / 2 - lw / 2) * lean, r.yMax - lw, r.width, lw), 0, Flat(line));
            var end = new Look { top = Hex("#C98A2E"), mid = Color.Lerp(Hex("#FFE68A"), Hex("#FFFBE0"), GoldPulse), low = Hex("#D69A34"), edge = MGoldPale, edgeW = 1.5f, glow = A(Hex("#FFC22E"), 0.35f), glowW = 10 };
            Slab(new Rect(r.x, r.y, 22, r.height), lean, end);
            Slab(new Rect(r.xMax - 22, r.y, 22, r.height), lean, end);
        }

        // The player's fighter: < P1 the name >. A new fighter's name wipes in. LEFT / RIGHT (or a click on either arrow) change them; A
        // opens CUSTOMIZE.
        void HomeNamePlate(string id)
        {
            const string pid = "homeFighter";
            var r = new Rect(960, 846, 640, 104);
            const float lean = 0.3f;
            var swipe = SwipeOn(1, 2);
            bool press = HubItem(pid, r, true);
            int side = HubSideOf(pid);
            if (press && hubMouse)
            {
                float mx = Event.current.mousePosition.x;
                if (mx < r.x + 110) { side = -1; press = false; } else if (mx > r.xMax - 110) { side = 1; press = false; }
            }
            float f = LFocusAmt(pid);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(pid), () =>
            {
                NamePlate(r, lean, f);
                HText(new Rect(r.x + 98, r.y, 80, r.height), "P1", 48, MGold);
                float w = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01(LSwapAge(2) / 0.22f));
                FitText(new Rect(r.x + 176 + 40 * (1 - w), r.y, r.width - 270, r.height), FighterName(id).ToUpperInvariant(), 84, A(Color.white, w), TextAnchor.MiddleCenter);
                Arrow(new Vector2(r.x + 66, r.center.y), 44, -1, f);
                Arrow(new Vector2(r.xMax - 66, r.center.y), 44, 1, f);
            });
            SwipeEnd(swipe);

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
            NavyPlate(bar, lean);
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
            if (cur >= 0) { Slab(gold, lean, GoldLook(GoldPulse, 0.7f)); TabLights(gold, lean); }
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
                    // (focus: a line round it, not colour alone)
                    if (!active) Slab(r, lean, new Look { top = A(Hex("#2A6CC0"), f), mid = A(Hex("#17488C"), f), low = A(Hex("#103769"), f) });
                    Slab(Grow(r, active ? 2 : 0), lean, new Look { edge = A(active ? Color.white : Color.Lerp(MGold, MGoldPale, GoldPulse), f), edgeW = 3, glow = A(Hex("#FFC22E"), 0.6f * f), glowW = 18 });
                }
                else if (i > 0 && i != cur && (cur < 0 || i != cur + 1)) Slab(new Rect(r.x - 1, r.y + 20, 2.5f, r.height - 40), lean, Flat(A(MLine, 0.6f)));
                ScaledAbout(r.center, Mathf.Lerp(1, 1.05f, f) * sq, () =>
                {
                    var tc = active ? TileInk : Color.white;
                    const int size = 30;
                    float iz = 30, tw = TextWidth(NavTabs[tab], size), x = r.center.x - (iz + 8 + tw) / 2;
                    HTex(new Rect(x, r.center.y - iz / 2, iz, iz), Bc("Icons/" + NavArt[tab] + ".png"), active ? tc : Color.Lerp(Hex("#8FB0CC"), Color.white, f), ScaleMode.ScaleToFit);
                    HText(new Rect(x + iz + 8, r.y, tw + 4, r.height), NavTabs[tab], size, tc, TextAnchor.MiddleLeft, !active);
                });
                if (press && !active) { HubSfx("tab", 0.75f); BcBurst("Effects/Sheets/press_burst.png", r.center, r.height * 1.8f); NavGo(i); }
            }
            NavProfileCard(new Rect(1440, 39, 440, 72)); // the player's own banner, icon, name and title (GameUI.Profile.cs)
        }
        float navGoldX, navGoldW, navGoldAt = -1;
    }
}
