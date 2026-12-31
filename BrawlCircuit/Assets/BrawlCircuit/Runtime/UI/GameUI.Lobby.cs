// =============================================================================
// GameUI.Lobby.cs - the menu redesign (the owner's lobby brief, 2026-12-19: Claude_Implementation_Brief.md,
// Menu_Motion_Spec.json). It restyles the existing hub (GameUI.Hub.cs: the same screens, focus rules, input and
// routes) into a character-first lobby:
//
//   TITLE     the stadium, the home fighter on the middle podium and two more beside them in 3D, the logo scaling up with a glint, PRESS A TO
//             ENTER pulsing. A 4 s opening (lights rise, fighters step in, logo, prompt) that the first press skips;
//             the next press goes to HOME, the logo flying up to the corner.
//   HOME      the top nav, PLAY / LOCAL MATCH / ONLINE MATCH and the active fighter in 3D: GameUI.Home.cs.
//   CUSTOMIZE its own file: GameUI.Custom.cs.
//   The stadium behind the menus pans and zooms to a framing per screen (eased from wherever it is) and drifts a little.
// Reduced motion (OPTIONS) drops the opening, the glints, the drift and the camera blends.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        // the brief's palette
        static readonly Color LNavy = Hex("#08182E"), LCobalt = Hex("#174B9E"), LCyan = Hex("#00D8F5"), LAmber = Hex("#FFC629"), LWhite = Hex("#F4F8FF");
        // its motion timings (seconds)
        const float LFocusTime = 0.12f, LCameraBlend = 0.65f, LPreviewSwap = 0.40f, LTitleIntro = 4f, LIdlePulse = 2.4f,
                    LFidgetMin = 8, LFidgetMax = 15, LRosterStagger = 0.035f, LFocusScale = 1.04f;

        static float EaseInOutCubic(float t) { t = Mathf.Clamp01(t); return t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; }
        bool LCalm => game.reducedMotion;
        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ---------------------------------------------------------------- per-fighter preview moves (their own taunts)

        // each fighter's menu moves (entrance / fidget / ready / emote): StreamingAssets/data/menu_environments.json
        static View.MenuFighterCfg Cfg(string id) => View.MenuEnvironments.Fighter(id);

        // ---------------------------------------------------------------- focus motion

        readonly Dictionary<string, float> lFocus = new Dictionary<string, float>();
        readonly Dictionary<string, float> lFocusAt = new Dictionary<string, float>();

        // How focused `id` is, eased over LFocusTime (0..1).
        float LFocusAmt(string id)
        {
            bool on = HubOn(id);
            lFocus.TryGetValue(id, out var v);
            if (Event.current.type == EventType.Repaint)
            {
                float nv = Mathf.MoveTowards(v, on ? 1 : 0, Time.unscaledDeltaTime / LFocusTime);
                if (on && v <= 0.001f) lFocusAt[id] = Time.unscaledTime;
                lFocus[id] = v = nv;
            }
            return LCalm ? (on ? 1 : 0) : EaseOutCubic(v);
        }

        // The glint's way across a box just focused (0..1 while it runs).
        float LGlint(string id) => lFocusAt.TryGetValue(id, out var t) ? (Time.unscaledTime - t) / 0.45f : 9;

        // ---------------------------------------------------------------- drawing pieces

        // Draws inside `r` slanted like the sports plates (k: the lean, top to the right).
        static void Skewed(Rect r, float k, Action draw)
        {
            var m = GUI.matrix;
            var c = new Vector3(r.center.x, r.center.y, 0);
            var shear = Matrix4x4.identity;
            shear[0, 1] = -k;
            GUI.matrix = m * Matrix4x4.Translate(c) * shear * Matrix4x4.Translate(-c);
            draw();
            GUI.matrix = m;
        }

        // A slanted plate: its fill and a line along its bottom.
        void LPlate(Rect r, Color fill, Color edge, float k = 0.22f, float edgeH = 3)
        {
            Skewed(r, k, () =>
            {
                HTex(r, Tex(Color.white), fill);
                if (edge.a > 0) HTex(new Rect(r.x, r.yMax - edgeH, r.width, edgeH), Tex(Color.white), edge);
            });
        }

        // A short bright glint crossing `r` (u: 0..1 across; outside: none).
        void LGlintBar(Rect r, float u, float k, float strength = 0.45f)
        {
            if (LCalm || u < 0 || u > 1) return;
            float w = r.height * 0.35f, x = Mathf.Lerp(r.x - w, r.xMax, u);
            Skewed(r, k + 0.35f, () => HTex(new Rect(x, r.y, w, r.height), Tex(Color.white), new Color(1, 1, 1, strength * Mathf.Sin(u * Mathf.PI))));
        }

        // A 3D fighter (HubPedestal) faded in and slid `slide` x 40 px (a = 0..1).
        void LPreviewAt(int slot, string id, int facing, Rect area, int player, float a, float slide, int alt = 0)
        {
            var m = GUI.matrix;
            var c = GUI.color;
            GUI.matrix = m * Matrix4x4.Translate(new Vector3(slide * 40 * (1 - a), 0, 0));
            GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            HubPedestal(slot, id, facing, area, player, alt);
            GUI.color = c;
            GUI.matrix = m;
        }

        // ...entering afresh whenever the fighter on that pedestal changes (LPreviewSwap).
        readonly Dictionary<int, (string id, float at)> lSwap = new Dictionary<int, (string, float)>();

        void LPreview(int slot, string id, int facing, Rect area, int player, int alt = 0)
        {
            if (!lSwap.TryGetValue(slot, out var sw) || sw.id != id) lSwap[slot] = sw = (id, Time.unscaledTime);
            float a = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - sw.at) / LPreviewSwap)); // (clamped: the ease runs away past 1)
            LPreviewAt(slot, id, facing, area, player, a, facing > 0 ? -1 : 1, alt);
        }

        float LSwapAge(int slot) => lSwap.TryGetValue(slot, out var sw) ? Time.unscaledTime - sw.at : 99;

        // An occasional fidget on a pedestal while it idles (every LFidgetMin..LFidgetMax s, never over a swap).
        readonly Dictionary<int, float> lFidgetAt = new Dictionary<int, float>();

        void LFidget(int slot, string id)
        {
            if (pedestals == null || id == null || Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            if (!lFidgetAt.TryGetValue(slot, out var at)) lFidgetAt[slot] = at = now + UnityEngine.Random.Range(LFidgetMin, LFidgetMax);
            if (now < at) return;
            if (LSwapAge(slot) > 1.5f && !pedestals.Playing(slot)) pedestals.Play(slot, Cfg(id).fidget);
            lFidgetAt[slot] = now + UnityEngine.Random.Range(LFidgetMin, LFidgetMax);
        }

        // ---------------------------------------------------------------- the stadium's framing per screen

        Vector3 camFrom = new Vector3(0, 10, 1.12f), camTo = new Vector3(0, 10, 1.12f); // x, y (canvas px), zoom
        float camAt = -10;

        static Vector3 CamAnchor(Screen s, bool title)
        {
            if (title) return new Vector3(0, 10, 1.12f);
            switch (s)
            {
                case Screen.HubMain: return new Vector3(-50, 0, 1.08f);
                case Screen.HubPick: return new Vector3(70, -12, 1.10f);
                case Screen.HubCustom: return new Vector3(-90, 8, 1.14f);
                case Screen.HubTraining: return new Vector3(40, 0, 1.07f);
                case Screen.HubStats: return new Vector3(-20, -6, 1.06f);
                case Screen.HubSettings: return new Vector3(20, 6, 1.05f);
                default: return new Vector3(0, 0, 1.05f);
            }
        }

        // Where the stadium is drawn this frame (screen pixels): this screen's framing, blended from wherever it was.
        Rect LBgRect()
        {
            float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height, k = Mathf.Min(sw / HW, sh / HH), now = Time.unscaledTime;
            var target = CamAnchor(screen, hubTitle && screen == Screen.HubMain);
            var cur = LCalm ? camTo : Vector3.Lerp(camFrom, camTo, EaseInOutCubic((now - camAt) / LCameraBlend));
            if ((target - camTo).sqrMagnitude > 1e-4f)
            {
                camFrom = cur;
                camTo = target;
                camAt = now;
            }
            float drift = LCalm ? 0 : Mathf.Sin(now * 0.21f) * 10;
            float w = sw * cur.z, h = sh * cur.z;
            return new Rect((sw - w) / 2 + (cur.x + drift) * k, (sh - h) / 2 + cur.y * k, w, h);
        }

        // ---------------------------------------------------------------- the top nav

        static readonly string[] NavTabs = { "HOME", "CUSTOMIZE", "GAME MODES", "STATS", "SETTINGS" };
        static readonly Rect TitleLogoRect = new Rect(620, 24, 680, 374), NavLogoRect = new Rect(36, 14, 250, 150);
        float logoFlightT = -10;

        // The tab of the strip this screen belongs to; -1: none of them, the player's card (SOCIAL).
        const string NavProfile = "navProfile";
        string NavHere => NavCurrent() < 0 ? NavProfile : "nav" + NavCurrent();
        int NavCurrent()
        {
            switch (screen)
            {
                case Screen.HubCustom: return 1;
                case Screen.HubTraining: case Screen.HubArcade: case Screen.HubHomeRun: return 2;
                case Screen.HubStats: return 3;
                case Screen.HubSettings: case Screen.HubControls: return 4;
                case Screen.HubSocial: return -1;
                default: return 0;
            }
        }

        // The logo (unless it's still flying in from the title), the tabs, the player chip.
        // The logo: the asset pack's (full on the title, compact in the corner), else the kit's.
        Texture2D LogoTex(bool full) => Bc(full ? "Title/logo_full.png" : "Title/logo_compact.png") ?? Kit("logos/brawl-circuit-logo.png");

        static readonly string[] NavArt = { "home", "customize", "training", "stats", "settings" };

        void LNav()
        {
            if (Kit("home/tile-play-idle.png") != null) { LNavStrip(); return; } // (GameUI.Home.cs)
            if (Time.unscaledTime - logoFlightT >= LCameraBlend) HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            var bar = new Rect(330, 40, 1040, 76);
            LPlate(bar, A(LNavy, 0.88f), A(LCyan, 0.9f), 0.25f, 2);
            float w = (bar.width - 28) / NavTabs.Length;
            int cur = NavCurrent();
            for (int i = 0; i < NavTabs.Length; i++)
            {
                var r = new Rect(bar.x + 14 + i * w, bar.y + 7, w - 8, bar.height - 14);
                string id = "nav" + i;
                bool press = HubItem(id, r);
                float f = LFocusAmt(id);
                bool active = i == cur;
                int tab = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.06f, f), () =>
                {
                    if (active)
                    {
                        LPlate(r, LAmber, Color.clear, 0.25f);
                        LGlintBar(r, LGlint(id), 0.25f);
                    }
                    else if (f > 0.01f) LPlate(r, A(LAmber, 0.25f * f), A(LAmber, f), 0.25f, 3);
                    HText(r, NavTabs[tab], 36, active ? LNavy : LWhite, TextAnchor.MiddleCenter, !active);
                });
                if (i < NavTabs.Length - 1 && i != cur && i + 1 != cur)
                    HText(new Rect(r.xMax - 4, r.y, 12, r.height), "/", 32, A(LCyan, 0.55f), TextAnchor.MiddleCenter, false);
                if (press && !active) { HubSfx("tab", 0.75f); NavGo(i); }
            }
            var chip = new Rect(1420, 40, 460, 76);
            if (HubItem(NavProfile, chip) && screen != Screen.HubSocial) { HubSfx("tab", 0.75f); HubGo(Screen.HubSocial); }
            LPlate(chip, A(LNavy, 0.88f), HubOn(NavProfile) || screen == Screen.HubSocial ? LAmber : A(LCyan, 0.9f), 0.25f, 2);
            LPlate(new Rect(chip.xMax - 16, chip.y, 12, chip.height), LAmber, Color.clear, 0.25f);
            HTex(new Rect(chip.x + 34, chip.y + 14, 48, 48), KitIcon("solo"), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(chip.x + 96, chip.y, 220, chip.height), "PLAYER 1", 42, LWhite, TextAnchor.MiddleLeft);
            bool keys = hubLastKeys || Controllers.Pads().Count == 0;
            HBody(new Rect(chip.x + 250, chip.y, 170, chip.height), keys ? "KEYBOARD" : "CONTROLLER", 24, LCyan, TextAnchor.MiddleRight);
        }

        void NavGo(int i)
        {
            switch (i)
            {
                case 0: HubGo(Screen.HubMain, -1); break;
                case 1: HubGo(Screen.HubCustom); break;
                case 2: HubGo(Screen.HubTraining); break;
                case 3: HubGo(Screen.HubStats); break;
                case 4: hubTab = 0; HubGo(Screen.HubSettings); break;
            }
        }

        // LB / RB on a controller: the page to the left / right in the strip, round past the ends. Only while the
        // strip is up and can be used (no card over the page, no list of jobs open).
        bool NavBumpers()
        {
            int step = 0;
            foreach (var d in Controllers.Pads()) step += (Controllers.ShoulderTapped(d, 1) ? 1 : 0) - (Controllers.ShoulderTapped(d, -1) ? 1 : 0);
            if (step == 0 || hubTitle && screen == Screen.HubMain || hubModal || popupPath != null || remapDevice != null || !hubSpots.Exists(s => IsNavId(s.id))) return false;
            step = System.Math.Sign(step);
            int n = NavTabs.Length, cur = NavCurrent();
            if (cur < 0 && step < 0) cur = n; // (the player's card is past the last tab)
            int to = (cur + step + n) % n;
            hubMouse = false;
            HubSfx("tab", 0.75f);
            NavGo(to);
            hubGoDir = step; // (the new page slides in from the side it lies on)
            return true;
        }

        // ---------------------------------------------------------------- TITLE

        bool hubTitle = true; // the title screen is up (once, when the game starts)
        float titleT0 = -1;

        void DrawHubTitle()
        {
            float now = Time.unscaledTime;
            if (titleT0 < 0) { titleT0 = now; game.Announce("title"); } // the announcer calls the game's name, once
            float intro = LCalm ? 0 : LTitleIntro, t = now - titleT0;
            // a stretch of the opening (times written for a 4 s opening): 0..1
            float P(float a, float b) => intro <= 0 ? 1 : Mathf.Clamp01((t - a * intro / 4f) / ((b - a) * intro / 4f));

            var roster = HubRoster();
            string mid = HomeFighter(); // (on the middle podium, where HOME's camera finds them)
            var sides = roster.FindAll(r => r != mid);
            string left = sides.Count > 0 ? sides[0] : null, right = sides.Count > 1 ? sides[1] : null;
            float fa = EaseOutCubic(P(0.8f, 1.8f));
            if (left != null) LPreviewAt(3, left, 1, new Rect(40, 240, 660, 800), 0, fa, -1);
            if (right != null) LPreviewAt(4, right, -1, new Rect(1240, 300, 620, 740), 1, fa, 1);
            if (mid != null) LPreviewAt(2, mid, -1, new Rect(660, 300, 600, 560), 0, fa, 0, CustomAlt(mid));
            if (t > intro) { LFidget(3, left); LFidget(4, right); LFidget(2, mid); }

            // the logo: 0.85 -> 1, fading up; then its arc glint, every 6 s
            float la = EaseOutCubic(P(1.0f, 2.2f));
            var c0 = GUI.color;
            GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * la);
            var lr = TitleLogoRect;
            ScaledAbout(lr.center, Mathf.Lerp(0.85f, 1, la), () => HTex(lr, LogoTex(true), Color.white, ScaleMode.ScaleToFit));
            GUI.color = c0;
            float g = t - (intro > 0 ? 2.2f * intro / 4f : 0);
            if (g > 0 && !LCalm)
            {
                // the pack's shine overlay over the logo (masked to its shape), every 6 s; else a plain glint bar
                var lt = LogoTex(true);
                float lh = lt != null ? Mathf.Min(lr.height, lr.width * lt.height / lt.width) : lr.height, lw = lt != null ? lh * lt.width / lt.height : lr.width;
                var shine = new Rect(lr.center.x - lw / 2, lr.center.y - lh / 2, lw, lh);
                if (!BcSheet("Title/logo_shine_overlay_sheet.png", shine, Mathf.Repeat(g, 6f), Color.white) && Bc("Title/logo_shine_overlay_sheet.png") == null)
                    LGlintBar(new Rect(lr.x + 120, lr.y + 60, lr.width - 240, lr.height - 120), Mathf.Repeat(g, 6f) / 0.8f, 0.1f, 0.28f);
            }

            // PRESS (the button that confirms) TO ENTER: fading in, then a gentle pulse every LIdlePulse
            float pa = P(3.0f, 3.6f), pulse = LCalm ? 1 : 0.9f + 0.1f * Mathf.Cos(t * Mathf.PI * 2 / LIdlePulse);
            GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * pa);
            var pr = new Rect(640, 900, 640, 86);
            HTex(new Rect(pr.x - 220, pr.center.y - 1, 200, 2), Tex(Color.white), A(LAmber, 0.9f));
            HTex(new Rect(pr.xMax + 20, pr.center.y - 1, 200, 2), Tex(Color.white), A(LAmber, 0.9f));
            LPlate(pr, A(LNavy, 0.92f), A(LAmber, 0.6f + 0.4f * pulse), 0.25f, 3); // (a near-solid plate: the prompt reads over the bright arena)
            var tc = Color.Lerp(LWhite, Color.white, 0.6f) * new Color(1, 1, 1, pulse);
            bool pads = UsePadGlyphs;
            float x = pr.x + 70;
            HText(new Rect(x, pr.y, 200, pr.height), "PRESS", 52, tc, TextAnchor.MiddleLeft);
            x += 170;
            if (pads)
            {
                var gr = new Rect(x, pr.center.y - 30, 60, 60);
                DrawKey(gr, RoleKey("a"));
                x += 80;
            }
            else
            {
                var kr = new Rect(x, pr.center.y - 26, 130, 52);
                var cap = Kit("prompts/keyboard-wide.png");
                if (cap != null) HTex(kr, cap, Color.white); else LPlate(kr, A(LCobalt, 0.9f), Color.clear, 0);
                HText(kr, "ENTER", 30, Color.white, TextAnchor.MiddleCenter, false);
                x += 150;
            }
            HText(new Rect(x, pr.y, 300, pr.height), "TO ENTER", 52, tc, TextAnchor.MiddleLeft);
            GUI.color = c0;

            // the lights rise
            float dark = 1 - EaseOutCubic(P(0f, 1.2f));
            if (dark > 0.001f && Event.current.type == EventType.Repaint)
            {
                var m = GUI.matrix;
                GUI.matrix = Matrix4x4.identity;
                HTex(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Tex(Color.white), new Color(0, 0, 0, dark));
                GUI.matrix = m;
            }

            // A: the first press during the opening skips it; after it, on to HOME (once)
            hubFocus = "start";
            if (HubItem("start", new Rect(0, 0, 1920, 1080)))
            {
                if (t < intro) { titleT0 = now - intro; return; }
                hubTitle = false;
                hubFocus = null;
                hubGoT = now;
                hubGoDir = 1;
                logoFlightT = now;
                HubSfx("menu_select");
            }
        }

        // ---------------------------------------------------------------- HOME

        string homeId;

        string HomeFighter()
        {
            var roster = HubRoster();
            if (homeId == null) homeId = PlayerPrefs.GetString("bc.homeFighter", game.players.Count > 0 ? game.players[0].charId : "");
            if (string.IsNullOrEmpty(homeId) || !roster.Contains(homeId)) homeId = roster.Count > 0 ? roster[0] : null;
            return homeId;
        }

        // (its drawing: GameUI.Home.cs)
    }
}
