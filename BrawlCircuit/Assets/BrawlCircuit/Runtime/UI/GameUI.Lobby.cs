// =============================================================================
// GameUI.Lobby.cs - the menu redesign (the owner's lobby brief, 2026-12-19: Claude_Implementation_Brief.md,
// Menu_Motion_Spec.json). It restyles the existing hub (GameUI.Hub.cs: the same screens, focus rules, input and
// routes) into a character-first lobby:
//
//   TITLE     the stadium, Darwin stage left and Koko stage right in 3D, the logo scaling up with a glint, PRESS A TO
//             ENTER pulsing. A 4 s opening (lights rise, fighters step in, logo, prompt) that the first press skips;
//             the next press goes to HOME, the logo flying up to the corner.
//   HOME      the top nav (HOME / FIGHTERS / CUSTOMIZE / TRAINING / STATS / SETTINGS: the existing pages), the logo
//             top left, the player chip top right; PLAY (the existing mode picker), LOCAL MATCH (the character select),
//             ONLINE MATCH (the existing online page, which says it's coming soon); the active fighter in 3D on their
//             pedestal (LEFT / RIGHT on their name plate changes them, A opens CUSTOMIZE), an idle fidget every 8-15 s;
//             P2's pedestal says whether a second player can join.
//   CUSTOMIZE the fighter on the pedestal (LB / RB, Q / E or a mouse drag turn them), SKINS / COLORS / EMOTES / INTRO.
//             Only what the game has: SKINS shows the one real look; COLORS lists a model's palette skins (models.json
//             "skins": none right now, so it's greyed); EMOTES previews the fighter's own taunts on the pedestal;
//             INTRO is greyed (coming soon). A colour previews when focused and is kept only by APPLY (PlayerPrefs
//             "bc.cos.<id>.alt", which the character select starts from); leaving restores the applied one.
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

        // The asset pack's button: its plate per state (play_gold_* for primary, secondary_navy_* otherwise: default /
        // focused / pressed / disabled), the gold side marker, the cyan brackets and soft glow on focus, the shine sweep
        // over PLAY (now and then, and as it takes focus), and the press burst on confirm. Disabled: muted, no confirm.
        void LPackButton(string id, Rect r, string label, string icon, int size, bool primary, bool dim, float f, float sq, bool press)
        {
            string stem = primary ? "Buttons/play_gold" : "Buttons/secondary_navy";
            string state = dim ? "disabled" : sq < 0.999f ? "pressed" : f > 0.5f ? "focused" : "default";
            if (!dim && f > 0.01f) HTex(new Rect(r.x - 60, r.y - 40, r.width + 120, r.height + 80), Bc("Focus/hover_glow_cyan.png"), A(Color.white, 0.55f * f));
            ScaledAbout(r.center, Mathf.Lerp(1, LFocusScale, f) * sq, () =>
            {
                if (!dim && (primary || f > 0.02f))
                    HTex(new Rect(r.x - 34, r.y, 22, r.height), Bc("Buttons/side_marker_gold.png"), A(Color.white, primary ? Mathf.Max(f, 0.6f) : f), ScaleMode.StretchToFill);
                HTex(r, BcState(stem, state), Color.white, ScaleMode.StretchToFill);
                if (primary && !dim)
                {
                    float cycle = LIdlePulse * 2;
                    BcSheet("Effects/Sheets/shine_sweep.png", r, Mathf.Repeat(Time.unscaledTime, cycle) - (cycle - 0.5f), A(Color.white, 0.8f));
                    BcSheet("Effects/Sheets/shine_sweep.png", r, LGlint(id) * 0.45f, A(Color.white, 0.8f));
                }
                var tc = dim ? HMuted : primary ? LNavy : LWhite;
                float lx = r.x + 48;
                if (icon != null)
                {
                    float iz = Mathf.Min(84, r.height * 0.56f);
                    HTex(new Rect(lx, r.center.y - iz / 2, iz, iz), KitIcon(icon, true), tc, ScaleMode.ScaleToFit);
                    lx += iz + 26;
                }
                HText(new Rect(lx, r.y, r.xMax - lx - 24, r.height), label, size, tc, TextAnchor.MiddleLeft, !primary);
            });
            if (!dim) BcBrackets(r, f);
            if (press && !dim)
            {
                HubSfx("menu_select");
                BcBurst("Effects/Sheets/press_burst.png", r.center, r.height * 1.6f);
            }
        }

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

        // A lobby button: a navy plate with a cyan edge, gold when focused (a glint and a slight grow); `primary` (PLAY,
        // APPLY) is gold always. `dim`: shown greyed, focusable, does nothing.
        bool LButton(string id, Rect r, string label, string icon, int size, bool primary = false, bool dim = false)
        {
            bool press = HubItem(id, r);
            float f = LFocusAmt(id), sq = HubSquish(id);
            if (BcOn) { LPackButton(id, r, label, icon, size, primary, dim, f, sq, press); return press && !dim; }
            ScaledAbout(r.center, Mathf.Lerp(1, LFocusScale, f) * sq, () =>
            {
                Color idle = primary ? new Color(0.93f, 0.68f, 0.1f, 1) : A(LNavy, 0.86f);
                Color lit = primary ? new Color(1f, 0.86f, 0.32f, 1) : LAmber;
                var fill = dim ? A(LNavy, 0.6f) : Color.Lerp(idle, lit, f);
                var edge = dim ? A(HMuted, 0.6f) : Color.Lerp(A(LCyan, primary ? 0 : 0.85f), A(Color.white, 0.9f), f);
                if (!dim && (primary || f > 0.02f)) LPlate(new Rect(r.x - 30, r.y, 14, r.height), A(LAmber, primary ? 1 : f), Color.clear);
                LPlate(r, fill, edge);
                LGlintBar(r, LGlint(id), 0.22f);
                if (primary && !dim) LGlintBar(r, Mathf.Repeat(Time.unscaledTime, LIdlePulse * 2) / 0.6f, 0.22f, 0.3f);
                bool dark = (primary || f > 0.5f) && !dim;
                var tc = dim ? HMuted : dark ? LNavy : LWhite;
                float lx = r.x + 44;
                if (icon != null)
                {
                    float iz = Mathf.Min(84, r.height * 0.56f);
                    HTex(new Rect(lx, r.center.y - iz / 2, iz, iz), KitIcon(icon, true), tc, ScaleMode.ScaleToFit);
                    lx += iz + 26;
                }
                HText(new Rect(lx, r.y, r.xMax - lx - 24, r.height), label, size, tc, TextAnchor.MiddleLeft, !dark);
            });
            if (press && !dim) HubSfx("menu_select");
            return press && !dim;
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

        static readonly string[] NavTabs = { "HOME", "FIGHTERS", "CUSTOMIZE", "TRAINING", "STATS", "SETTINGS" };
        static readonly Rect TitleLogoRect = new Rect(560, 50, 800, 440), NavLogoRect = new Rect(36, 14, 250, 150);
        float logoFlightT = -10;

        int NavCurrent()
        {
            switch (screen)
            {
                case Screen.HubCustom: return 2;
                case Screen.HubTraining: return 3;
                case Screen.HubStats: return 4;
                case Screen.HubSettings: return 5;
                default: return 0;
            }
        }

        // The logo (unless it's still flying in from the title), the tabs, the player chip.
        // The logo: the asset pack's (full on the title, compact in the corner), else the kit's.
        Texture2D LogoTex(bool full) => Bc(full ? "Title/logo_full.png" : "Title/logo_compact.png") ?? Kit("logos/brawl-circuit-logo.png");

        static readonly string[] NavArt = { "home", "fighters", "customize", "training", "stats", "settings" };
        float navUnderFrom = -1, navUnderTo = -1, navUnderAt = -10;

        // The asset pack's tab bar: the navigation strip, six tab plates (default / focused / active / disabled: focused and
        // active kept apart, an active tab that has focus shows the active plate with the cyan brackets), each with its own
        // icon and live word, the gold underline sliding to the active tab (0.2 s), and the player chip.
        void LNavPack()
        {
            if (Time.unscaledTime - logoFlightT >= LCameraBlend)
                HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            var bar = new Rect(300, 34, 1100, 84);
            HTex(new Rect(bar.x - 20, bar.y - 6, bar.width + 40, bar.height + 12), Bc("Tabs/navigation_strip.png"), A(Color.white, 0.95f), ScaleMode.StretchToFill);
            float w = (bar.width - 20) / NavTabs.Length;
            int cur = NavCurrent();
            for (int i = 0; i < NavTabs.Length; i++)
            {
                var r = new Rect(bar.x + 10 + i * w + 3, bar.y + 12, w - 6, bar.height - 24);
                string id = "nav" + i;
                bool press = HubItem(id, r);
                float f = LFocusAmt(id), sq = HubSquish(id);
                bool active = i == cur;
                int tab = i;
                ScaledAbout(r.center, Mathf.Lerp(1, LFocusScale, f) * sq, () =>
                {
                    string state = active ? "active" : f > 0.5f ? "focused" : "default";
                    HTex(r, BcState("Tabs/" + NavArt[tab], state), Color.white, ScaleMode.StretchToFill);
                    var tc = active ? LNavy : LWhite;
                    float iz = r.height * 0.56f;
                    HTex(new Rect(r.x + 18, r.center.y - iz / 2, iz, iz), Bc("Icons/" + NavArt[tab] + ".png"), tc, ScaleMode.ScaleToFit);
                    HText(new Rect(r.x + 18 + iz + 6, r.y, r.width - iz - 30, r.height), NavTabs[tab], 26, tc, TextAnchor.MiddleLeft, !active);
                });
                BcBrackets(r, f, 22);
                if (press && !active) { HubSfx("menu_select"); BcBurst("Effects/Sheets/press_burst.png", r.center, r.height * 1.8f); NavGo(i); }
            }
            // the gold underline, sliding from tab to tab
            if (cur >= 0)
            {
                float target = bar.x + 10 + cur * w + 3;
                if (navUnderTo < 0 || LCalm) { navUnderFrom = navUnderTo = target; }
                else if (!Mathf.Approximately(target, navUnderTo))
                {
                    navUnderFrom = Mathf.Lerp(navUnderFrom, navUnderTo, EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - navUnderAt) / 0.2f)));
                    navUnderTo = target;
                    navUnderAt = Time.unscaledTime;
                }
                float ux = Mathf.Lerp(navUnderFrom, navUnderTo, LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - navUnderAt) / 0.2f)));
                HTex(new Rect(ux, bar.yMax - 12, w - 6, 12), Bc("Tabs/active_underline.png"), Color.white, ScaleMode.StretchToFill);
            }
            var chip = new Rect(1430, 40, 450, 72);
            ProfileCard(chip, false); // the player's own banner, icon, name and title (GameUI.Profile.cs; CUSTOMIZE > PROFILE)
            bool keys = hubLastKeys || Controllers.Pads().Count == 0;
            HTex(new Rect(chip.xMax - 70, chip.y + 16, 40, 40), Bc(keys ? "Icons/keyboard.png" : "Prompts/Gamepad/dpad.png"), keys ? LCyan : Color.white, ScaleMode.ScaleToFit);
            HBody(new Rect(chip.x + 250, chip.y, 120, chip.height), keys ? "KEYBOARD" : "PAD", 22, LCyan, TextAnchor.MiddleRight);
        }

        void LNav()
        {
            if (BcOn) { LNavPack(); return; }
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
                if (press && !active) { HubSfx("menu_select"); NavGo(i); }
            }
            var chip = new Rect(1420, 40, 460, 76);
            LPlate(chip, A(LNavy, 0.88f), A(LCyan, 0.9f), 0.25f, 2);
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
                case 1: OpenPick(false, screen); break;
                case 2: HubGo(Screen.HubCustom); break;
                case 3: HubGo(Screen.HubTraining); break;
                case 4: HubGo(Screen.HubStats); break;
                case 5: hubTab = 0; HubGo(Screen.HubSettings); break;
            }
        }

        // The character select's header: the logo, a gold slash, SELECT FIGHTER.
        void LPickHeader()
        {
            HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            LPlate(new Rect(306, 34, 10, 116), LAmber, Color.clear, 0.3f);
            HText(new Rect(350, 26, 900, 120), pickTraining ? "SELECT FIGHTER · TRAINING" : "SELECT FIGHTER", 88, LWhite, TextAnchor.MiddleLeft);
            HTex(new Rect(352, 142, 640, 3), Tex(Color.white), A(LAmber, 0.9f));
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
            string left = roster.Count > 0 ? roster[0] : null, right = roster.Count > 1 ? roster[1] : null;
            float fa = EaseOutCubic(P(0.8f, 1.8f));
            if (left != null) LPreviewAt(3, left, 1, new Rect(40, 240, 660, 800), 0, fa, -1);
            if (right != null) LPreviewAt(4, right, -1, new Rect(1240, 300, 620, 740), 1, fa, 1);
            if (t > intro) { LFidget(3, left); LFidget(4, right); }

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

            // PRESS A TO ENTER: fading in, then a gentle pulse every LIdlePulse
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
                var gl = Glyph("a");
                if (gl != null) HTex(gr, gl, Color.white, ScaleMode.ScaleToFit); else KitDraw(gr, "prompt-a");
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

        void DrawHubMain()
        {
            float now = Time.unscaledTime;
            if (LButton("play", new Rect(90, 380, 560, 150), "PLAY", "play", 86, true)) HubGo(Screen.HubPlay);
            if (LButton("local", new Rect(110, 566, 500, 100), "LOCAL MATCH", "teams", 52)) OpenPick(false, Screen.HubMain);
            if (LButton("onlineMatch", new Rect(110, 690, 500, 100), "ONLINE MATCH", "online", 52)) HubGo(Screen.HubOnline);

            // the active fighter on their pedestal
            string id = HomeFighter();
            if (id != null)
            {
                LPreview(2, id, -1, new Rect(700, 150, 700, 790), 0, CustomAlt(id));
                LFidget(2, id);
                var plate = new Rect(850, 872, 460, 84);
                const string pid = "homeFighter";
                bool press = HubItem(pid, plate, true);
                int side = HubSideOf(pid);
                float f = LFocusAmt(pid);
                LPlate(new Rect(plate.x - 112, plate.y, 104, plate.height), HP1, Color.clear);
                HText(new Rect(plate.x - 112, plate.y, 104, plate.height), "P1", 52, Color.white);
                LPlate(plate, Color.Lerp(A(LNavy, 0.9f), LAmber, f), A(LCyan, 0.9f * (1 - f)));
                HText(plate, FighterName(id).ToUpperInvariant(), 62, f > 0.5f ? LNavy : LWhite, TextAnchor.MiddleCenter, f <= 0.5f);
                if (f > 0.01f)
                {
                    var ac = A(f > 0.5f ? LNavy : LWhite, f);
                    HTex(new Rect(plate.x + 18, plate.center.y - 20, 40, 40), KitIcon("arrow-left", true), ac, ScaleMode.ScaleToFit);
                    HTex(new Rect(plate.xMax - 58, plate.center.y - 20, 40, 40), KitIcon("arrow-right", true), ac, ScaleMode.ScaleToFit);
                    HBody(new Rect(plate.x - 112, plate.yMax + 6, plate.width + 112, 34), "◄ ►  CHANGE FIGHTER        A  CUSTOMIZE", 24, A(LCyan, f));
                }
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

            // P2's pedestal: whether a second player has a way to join (they join on the character select)
            var p2 = new Rect(1490, 560, 360, 260);
            int pads = Controllers.Pads().Count;
            bool canJoin = pads >= 2 || (pads >= 1 && hubLastKeys);
            float glow = canJoin && !LCalm ? 0.75f + 0.25f * Mathf.Sin(now * Mathf.PI * 2 / LIdlePulse) : 0.7f;
            if (menuWorld == null) HTex(new Rect(p2.x, p2.y + 110, p2.width, p2.width / 3f), Kit("platforms/platform-p2-blue.png"), A(Color.white, glow));
            else menuWorld.Led(View.MenuWorld.Spot.Side, A(HP2, 1) * glow);
            LPlate(new Rect(p2.x + 70, p2.y + 20, 220, 58), A(HP2, 0.92f), Color.clear);
            HText(new Rect(p2.x + 70, p2.y + 20, 220, 58), "P2", 44, Color.white);
            HBody(new Rect(p2.x - 20, p2.y + 250, p2.width + 40, 70),
                  canJoin ? "PLAYER 2 CAN JOIN\nIN LOCAL MATCH" : "CONNECT A CONTROLLER\nFOR PLAYER 2", 26, canJoin ? LCyan : HMuted);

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

        // ---------------------------------------------------------------- CUSTOMIZE

        static readonly string[] CustTabs = { "SKINS", "COLORS", "EMOTES", "INTRO", "PROFILE" };
        static readonly string[] TauntIds = { "tauntUp", "tauntSide", "tauntDown", "tauntLeft" };
        static readonly string[] TauntNames = { "UP TAUNT", "SIDE TAUNT", "DOWN TAUNT", "LEFT TAUNT" };
        int custTab, custPickAlt = -1, custHoverAlt = -1;
        float custYaw, custYawVel;
        bool custDrag;
        float custDragX;
        string custYawFor;

        // A fighter's applied colour (0: their own look; n: their model's palette skin n), kept by APPLY.
        static int CustomAlt(string id)
        {
            var prof = PickSkins(id);
            if (prof == null) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt("bc.cos." + id + ".alt", 0), 0, prof.skins.Count);
        }

        // Leaving CUSTOMIZE: nothing half-chosen stays (the applied colour shows again), the turn goes.
        void LeaveCustom()
        {
            custPickAlt = custHoverAlt = -1;
            ProfCancel();
            custYaw = custYawVel = 0;
            custDrag = false;
            pedestals?.SetYaw(5, 0);
        }

        void DrawHubCustom()
        {
            var roster = HubRoster();
            if (customId == null || !roster.Contains(customId)) customId = roster.Count > 0 ? roster[0] : null;
            if (customId == null) return;
            var def = GameData.Character(customId);
            var prof = PickSkins(customId);
            bool hasColors = prof != null, hasEmotes = false;
            foreach (var tid in TauntIds) if (def?.Move(tid) != null) hasEmotes = true;
            bool[] avail = { true, hasColors, hasEmotes, false, true };
            if (!avail[custTab]) custTab = 0;
            if (custYawFor != customId) { custYawFor = customId; custYaw = CustFaceYaw; custYawVel = 0; custPickAlt = -1; }

            // the heading strip
            LPlate(new Rect(-60, 182, 880, 80), A(LNavy, 0.86f), A(LAmber, 0.9f), 0.25f, 3);
            LPlate(new Rect(60, 196, 14, 52), LCyan, Color.clear, 0.35f);
            LPlate(new Rect(84, 196, 14, 52), LCyan, Color.clear, 0.35f);
            HText(new Rect(120, 182, 700, 80), "FIGHTER CUSTOMIZATION", 56, LWhite, TextAnchor.MiddleLeft);

            // the fighter, turned by LB / RB (Q / E) or a drag, eased; never on its own
            var stage = new Rect(150, 270, 700, 700);
            if (Event.current.type == EventType.Repaint) TurnCustom(stage);
            int shownAlt = custPickAlt >= 0 ? custPickAlt : custHoverAlt >= 0 ? custHoverAlt : CustomAlt(customId);
            LPreview(5, customId, 1, stage, 0, shownAlt);
            pedestals?.SetYaw(5, custYaw); // (after the preview: its pedestal exists by now)
            var hint = new Rect(stage.center.x - 220, stage.yMax - 70, 440, 54);
            LPlate(hint, A(LNavy, 0.75f), A(LCyan, 0.8f), 0.25f, 2);
            HText(hint, (UsePadGlyphs ? "LB  ◄" : "Q  ◄") + "  ROTATE  " + (UsePadGlyphs ? "►  RB" : "►  E"), 32, LWhite);
            custHoverAlt = -1;

            // which fighter: LEFT / RIGHT
            var fr = new Rect(1040, 186, 820, 84);
            const string fid = "custFighter";
            bool fpress = HubItem(fid, fr, true);
            int side = HubSideOf(fid);
            // a click (or ENTER) on the box steps too: the left arrow's half back, anywhere else forward
            if (fpress) side = hubMouse && Event.current.mousePosition.x < fr.x + 120 ? -1 : 1;
            float ff = LFocusAmt(fid);
            LPlate(fr, Color.Lerp(A(LNavy, 0.88f), LAmber, ff), A(LCyan, 0.9f * (1 - ff)));
            HTex(new Rect(fr.x + 70, fr.y + 6, 72, 72), HubPortrait(customId), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(fr.x + 160, fr.y, fr.width - 260, fr.height), FighterName(customId).ToUpperInvariant(), 58, ff > 0.5f ? LNavy : LWhite, TextAnchor.MiddleLeft, ff <= 0.5f);
            var arrowC = ff > 0.5f ? LNavy : LWhite;
            HTex(new Rect(fr.x + 18, fr.center.y - 20, 40, 40), KitIcon("arrow-left", true), arrowC, ScaleMode.ScaleToFit);
            HTex(new Rect(fr.xMax - 62, fr.center.y - 20, 40, 40), KitIcon("arrow-right", true), arrowC, ScaleMode.ScaleToFit);
            if (side != 0 && roster.Count > 1)
            {
                int i = Mathf.Max(0, roster.IndexOf(customId));
                customId = roster[(i + side + roster.Count) % roster.Count];
                HubMoveSfx();
            }

            // the categories: focusing one opens it; ones the game doesn't have yet are greyed
            for (int i = 0; i < CustTabs.Length; i++)
            {
                var r = new Rect(1040 + i * 166, 296, 158, 72);
                string id = "ctab" + i;
                bool on = custTab == i;
                if (avail[i])
                {
                    HubItem(id, r);
                    float f = LFocusAmt(id);
                    if (HubOn(id) && custTab != i) { custTab = i; custPickAlt = -1; }
                    if (BcOn)
                    {
                        // the asset pack's sub-tab plate: active (the open category) / focused / default
                        HTex(r, Bc("Customize/subtab_" + (on ? "active" : f > 0.5f ? "focused" : "default") + ".png"), Color.white, ScaleMode.StretchToFill);
                        BcBrackets(r, f, 20);
                    }
                    else LPlate(r, on ? LAmber : Color.Lerp(A(LNavy, 0.86f), A(LAmber, 0.35f), f), A(LCyan, on ? 0 : 0.8f), 0.25f, 2);
                    if (on) LGlintBar(r, LGlint(id), 0.25f);
                    HText(r, CustTabs[i], 32, on ? LNavy : LWhite, TextAnchor.MiddleCenter, !on);
                }
                else
                {
                    if (BcOn) HTex(r, Bc("Customize/subtab_disabled.png"), Color.white, ScaleMode.StretchToFill);
                    else LPlate(r, A(LNavy, 0.55f), A(HMuted, 0.5f), 0.25f, 2);
                    HText(new Rect(r.x, r.y - 6, r.width, r.height), CustTabs[i], 30, HMuted);
                    HBody(new Rect(r.x, r.yMax - 28, r.width, 24), "SOON", 20, HMuted);
                }
            }

            // the category's items
            var panel = new Rect(1040, 392, 820, 410);
            HTex(panel, Tex(Color.white), A(LNavy, 0.62f));
            HTex(new Rect(panel.x, panel.y, panel.width, 2), Tex(Color.white), A(LCyan, 0.6f));
            int applied = CustomAlt(customId);
            switch (custTab)
            {
                case 0:
                    LCard("skin0", new Rect(panel.x + 24, panel.y + 24, 380, 300), "ORIGINAL", "EQUIPPED", HubPortrait(customId), true);
                    HBody(new Rect(panel.x + 430, panel.y + 40, 360, 260), "This is " + FighterName(customId) + "'s one look for now.\nMore skins are on the way.", 28, HSilver, TextAnchor.UpperLeft);
                    break;
                case 1:
                    for (int a = 0; a <= prof.skins.Count && a < 6; a++)
                    {
                        string pal = a == 0 ? (prof.skinDefault ?? "ORIGINAL") : prof.skins[a - 1].name;
                        var r = new Rect(panel.x + 24 + (a % 3) * 264, panel.y + 24 + (a / 3) * 190, 248, 172);
                        string cid = "col" + a;
                        var head = Kit("icons/stock-" + KitId(customId) + "-" + pal.ToLowerInvariant() + ".png");
                        bool chosen = custPickAlt >= 0 ? custPickAlt == a : applied == a;
                        if (LCard(cid, r, pal.ToUpperInvariant(), applied == a ? "APPLIED" : chosen ? "SELECTED" : "", head, chosen)) custPickAlt = a;
                        if (HubOn(cid)) custHoverAlt = a;
                    }
                    break;
                case 2:
                {
                    int n = 0;
                    for (int k = 0; k < TauntIds.Length; k++)
                    {
                        if (def?.Move(TauntIds[k]) == null) continue;
                        var r = new Rect(panel.x + 24 + (n % 2) * 396, panel.y + 24 + (n / 2) * 190, 380, 172);
                        if (LCard("emote" + k, r, TauntNames[k], "A  PREVIEW", KitIcon("customize"), false))
                            pedestals?.Play(5, TauntIds[k]);
                        n++;
                    }
                    break;
                }
                case 4: DrawProfileTab(panel); break; // the player's banner, icon and title (GameUI.Profile.cs)
            }

            // APPLY: only a colour (or a profile choice) that isn't the applied one yet
            bool canApply = custTab == 1 && custPickAlt >= 0 && custPickAlt != applied || custTab == 4 && ProfDirty;
            string label = custTab == 1 || custTab == 4 ? (canApply ? "APPLY" : "APPLIED") : custTab == 2 ? "PREVIEW ONLY" : "EQUIPPED";
            bool applyPress = LButton("apply", new Rect(1180, 840, 600, 110), label, "check", 72, canApply, !canApply);
            if (applyPress && custTab == 4)
            {
                ProfApply();
                game.Toast("Profile updated");
            }
            else if (applyPress)
            {
                PlayerPrefs.SetInt("bc.cos." + customId + ".alt", custPickAlt);
                PlayerPrefs.Save();
                custPickAlt = -1;
                game.Toast(FighterName(customId) + "'s colour applied");
            }
        }

        // One item card: its picture, its name, a line under it; gold-framed when focused, a check when `chosen`.
        bool LCard(string id, Rect r, string name, string line, Texture pic, bool chosen)
        {
            bool press = HubItem(id, r);
            float f = LFocusAmt(id), sq = HubSquish(id);
            ScaledAbout(r.center, Mathf.Lerp(1, LFocusScale, f) * sq, () =>
            {
                // the asset pack's card plate for the open category (skins / colours: skin_card, emotes: emote_card,
                // intro: intro_card), else a drawn frame
                var card = BcOn ? Bc(custTab == 2 ? "Panels/emote_card.png" : custTab == 3 ? "Panels/intro_card.png" : "Panels/skin_card.png") : null;
                if (card != null) HTex(r, card, Color.white, ScaleMode.StretchToFill);
                else
                {
                    HTex(r, Tex(Color.white), A(LCobalt, 0.55f));
                    var frame = Color.Lerp(A(LCyan, chosen ? 0.9f : 0.45f), LAmber, f);
                    float b = Mathf.Lerp(2, 5, f);
                    HTex(new Rect(r.x, r.y, r.width, b), Tex(Color.white), frame);
                    HTex(new Rect(r.x, r.yMax - b, r.width, b), Tex(Color.white), frame);
                    HTex(new Rect(r.x, r.y, b, r.height), Tex(Color.white), frame);
                    HTex(new Rect(r.xMax - b, r.y, b, r.height), Tex(Color.white), frame);
                }
                var strip = new Rect(r.x, r.yMax - 64, r.width, 64);
                HTex(new Rect(r.x + 12, r.y + 10, r.width - 24, strip.y - r.y - 14), pic, Color.white, ScaleMode.ScaleToFit);
                HTex(strip, Tex(Color.white), A(LNavy, 0.85f));
                HText(new Rect(strip.x + 14, strip.y, strip.width - 28, 40), name, 36, LWhite, TextAnchor.MiddleLeft);
                if (!string.IsNullOrEmpty(line)) HBody(new Rect(strip.x + 14, strip.y + 34, strip.width - 28, 28), line, 20, LCyan, TextAnchor.MiddleLeft);
                if (chosen) HTex(new Rect(r.xMax - 52, r.y + 10, 40, 40), KitIcon("check"), Color.white, ScaleMode.ScaleToFit);
                LGlintBar(r, LGlint(id), 0.15f, 0.3f);
            });
            if (BcOn) BcBrackets(r, f, 26);
            if (press) HubSfx("menu_select");
            return press;
        }

        // CUSTOMIZE's turn: LB / RB or the right stick (Q / E on the keyboard) spin the fighter, a mouse drag over them
        // turns them by hand (nothing turns them on its own); the speed eases in and out.
        // The turn that has a fighter face the customize camera when they come on (0 left them showing their back).
        const float CustFaceYaw = -160;

        void TurnCustom(Rect stage)
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), want = 0;
            foreach (var d in Controllers.Pads())
            {
                // LB / RB (any controller: Controllers.ShoulderHeld), the right stick
                if (Controllers.ShoulderHeld(d, -1)) want -= 1;
                if (Controllers.ShoulderHeld(d, 1)) want += 1;
                float rx = Controllers.StickValue(d, "rightStick").x;
                if (Mathf.Abs(rx) > 0.2f) want += rx;
            }
            var kb = Keyboard.current;
            if (kb != null) { if (kb.qKey.isPressed) want -= 1; if (kb.eKey.isPressed) want += 1; }
            want = Mathf.Clamp(want, -1, 1) * 200;
            var mouse = Mouse.current;
            var mp = Event.current.mousePosition;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && stage.Contains(mp)) { custDrag = true; custDragX = mp.x; }
            if (custDrag && (mouse == null || !mouse.leftButton.isPressed)) custDrag = false;
            if (custDrag)
            {
                custYaw += (mp.x - custDragX) * 0.5f;
                custDragX = mp.x;
                custYawVel = 0;
                return;
            }
            custYawVel = LCalm ? want : Mathf.MoveTowards(custYawVel, want, 900 * dt);
            custYaw = Mathf.Repeat(custYaw + custYawVel * dt + 180, 360) - 180;
        }
    }
}
