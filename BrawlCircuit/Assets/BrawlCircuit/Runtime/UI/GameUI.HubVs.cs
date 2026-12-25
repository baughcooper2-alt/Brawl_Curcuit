// =============================================================================
// GameUI.HubVs.cs - the character select's READY TO BRAWL banner and the VS screen between it and the match: a leaning panel
// for each player in their colour (ui/kit/vs), a gold slash between them, the fighters coming in from their own side to face
// each other, VS slamming in (two players), everyone's card and the stage. A, or a click, skips it after a moment.
// When it's done it stays up while the screen fades to black, then a loading card (the stage, both fighters, LOADING) holds
// while the match is built, and the match fades in: the fighter select never shows again in between.
// =============================================================================
using BrawlCircuit.GameInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        float vsAt = -1, pickReadyAt;
        bool pickWasReady, vsLeaving;
        const float VsHold = 2.8f, VsSkipAfter = 0.6f, VsSlide = 0.35f;

        bool TickVs()
        {
            float t = Time.unscaledTime - vsAt;
            bool skip = false;
            for (int h = 0; h < hands.Length; h++)
            {
                var hand = hands[h];
                if (hand == null) continue;
                if (hand.pad != null) skip |= Controllers.PollMenu(hand.pad).confirm;
                else
                {
                    var kb = Keyboard.current;
                    skip |= kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
                }
            }
            var mouse = Mouse.current;
            skip |= mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (t < VsHold && !(skip && t > VsSkipAfter)) return false;
            vsLeaving = true; // (drawn on under the fade to black: GameLoop's loading card takes over)
            game.loadingCard = true;
            return true; // (the match starts: its fade, then StartMatch)
        }

        void DrawFightBanner()
        {
            bool ready = pick != null && pick.AllReady;
            if (ready && !pickWasReady) pickReadyAt = Time.unscaledTime;
            pickWasReady = ready;
            if (!ready || vsAt >= 0) return;
            var pack = Bc("Fighter_Select/ready_to_brawl.png");
            if (pack != null)
            {
                // the asset pack's READY TO BRAWL plate, swiping in from the left with a light streak behind it
                float kk = game.reducedMotion ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - pickReadyAt) / 0.25f));
                // over the stage card, where the roster stood (solo: the left column; versus: the middle)
                var pr = PickSolo ? new Rect(60 - 1920 * (1 - kk), 190, 800, 140) : new Rect(560 - 1920 * (1 - kk), 215, 800, 140);
                if (!game.reducedMotion) HTex(new Rect(pr.x - 300, pr.center.y - 40, pr.width + 600, 80), Bc("Effects/light_streak.png"), new Color(1, 1, 1, 0.6f * kk));
                float pp = game.reducedMotion ? 1 : 1 + 0.02f * Mathf.Sin(Time.unscaledTime * 5);
                ScaledAbout(pr.center, pp, () => HTex(pr, pack, Color.white, ScaleMode.ScaleToFit));
                return;
            }
            var art = Kit("components/fight-banner.png");
            if (art == null) return;
            float k = EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - pickReadyAt) / 0.25f));
            var r = PickSolo ? new Rect(40 - 1920 * (1 - k), 190, 840, 140) : new Rect(460 - 1920 * (1 - k), 215, 1000, 140);
            HTex(r, art, Color.white, ScaleMode.StretchToFill);
            float pulse = game.reducedMotion ? 1 : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 5);
            HText(new Rect(r.x, r.y, r.width, r.height - 10), "READY TO BRAWL!", 84, new Color(1, 0.85f, 0.3f, pulse), TextAnchor.MiddleCenter);
        }

        const float VsLean = 0.16f, VsHit = 0.42f; // how the panels lean, and when VS lands
        float vsHitFor = -1;

        void DrawVs()
        {
            if (vsLeaving && game.StartingFor < 0) { vsAt = -1; vsLeaving = false; } // (the match has started)
            if (vsAt < 0 || Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - vsAt;
            bool calm = game.reducedMotion;
            int n = game.players.Count;
            if (n == 0) return;
            float In(float from, float over) => calm ? 1 : EaseOutCubic(Mathf.Clamp01((t - from) / over));
            HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), LNavy);

            // the panels, each from its own side; the outer two run on past the screen's edge
            float w = 1920f / n;
            int Side(int s) => n == 2 ? s == 0 ? -1 : 1 : s % 2 == 0 ? -1 : 1;
            for (int s = 0; s < n; s++)
            {
                float off = 1 - In(s * 0.04f, 0.26f);
                float x0 = s == 0 ? -200 : s * w, x1 = s == n - 1 ? 2120 : (s + 1) * w;
                var r = new Rect(x0 + (n == 2 ? Side(s) * 1200 * off : 0), n == 2 ? 0 : Side(s) * 1150 * off, x1 - x0, 1080);
                var col = Color.Lerp(game.teamBattle ? TeamColor(game.players[s].team) : SeatColor(s), Color.white, 0.06f);
                Skewed(r, VsLean, () => HTex(r, Kit("vs/panel.png"), col));
            }
            // the gold slashes between them, cut in once they've met
            float cut = In(0.2f, 0.16f);
            for (int s = 1; s < n && cut > 0; s++)
            {
                float h = 1100 * cut;
                Slant(new Rect(s * w - 13, 540 - h / 2, 26, h), VsLean, LNavy);
                Slant(new Rect(s * w - 7, 540 - h / 2, 14, h), VsLean, LAmber);
            }

            // the fighters, over the slashes: in fast, then a slow push for as long as the screen holds
            float push = calm ? 0 : Mathf.Clamp01(t / 4);
            for (int s = 0; s < n; s++)
            {
                float a = In(0.1f + (n > 2 ? s * 0.07f : 0), 0.32f);
                string id = game.players[s].charId;
                var art = Kit("characters/" + KitId(id) + (n == 2 ? "-vs.png" : "-full.png"));
                if (art == null) continue;
                bool flip = s >= (n + 1) / 2; // (every picture faces right: those on the right are turned to face in)
                float cx, h, foot;
                if (n == 2) { cx = s == 0 ? 440 + 26 * push : 1480 - 26 * push; h = 820; foot = 900; }
                else { cx = (s + 0.5f) * w; h = n == 3 ? 720 : 640; foot = 862; }
                h *= 1 + 0.03f * push;
                float aw = h * art.width / art.height;
                var r = new Rect(cx - aw / 2 + (n == 2 ? Side(s) * 1300 * (1 - a) : 0), foot - h + (n == 2 ? 0 : Side(s) * 1000 * (1 - a)), aw, h);
                var uv = flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
                var c0 = GUI.color;
                GUI.color = new Color(0, 0.01f, 0.05f, 0.38f * c0.a); // their shadow on the panel
                GUI.DrawTextureWithTexCoords(new Rect(r.x + (flip ? 22 : -22), r.y + 16, r.width, r.height), art, uv, true);
                GUI.color = c0;
                GUI.DrawTextureWithTexCoords(r, art, uv, true);
            }

            // the cards along the foot
            for (int s = 0; s < n; s++)
            {
                float a = In(0.24f + s * 0.05f, 0.24f);
                var r = n == 2 ? new Rect(s == 0 ? 70 : 1140, 896, 710, 128) : new Rect(s * w + w / 2 - (n == 3 ? 270 : 208), 896, n == 3 ? 540 : 416, 118);
                r.y += 220 * (1 - a);
                VsCard(s, r);
            }

            // the stage, top centre
            float sa = In(0.3f, 0.24f);
            var plate = new Rect(700, 18 - 130 * (1 - sa), 520, 60);
            Slant(Grow(plate, 2), CardLean, A(LCyan, 0.85f));
            Slant(plate, CardLean, Hex("#081A33"));
            Slant(new Rect(plate.x, plate.y, 16, plate.height), CardLean, LAmber);
            FitText(new Rect(plate.x + 44, plate.y, plate.width - 78, plate.height), StageName(game.stageId).ToUpperInvariant() + (game.stageLayout != "" ? "  ·  " + Sim.StageLayouts.Name(game.stageLayout) : ""), 42, Color.white, TextAnchor.MiddleCenter);

            // VS lands with a flash (two players; more have their slashes)
            if (t >= VsHit && vsHitFor != vsAt) { vsHitFor = vsAt; HubSfx("pick_ready"); }
            float since = t - VsHit;
            if (n == 2 && (calm || since > -0.14f))
            {
                float k = calm ? 1 : Mathf.Clamp01((since + 0.14f) / 0.14f);
                float jolt = calm || since < 0 || since > 0.3f ? 0 : Mathf.Sin(since * 70) * 9 * (1 - since / 0.3f);
                var at = new Vector2(960 - 100 * VsLean + jolt, 640);
                var badge = Bc("Fighter_Select/vs_splash.png");
                ScaledAbout(at, Mathf.Lerp(2.6f, 1, k * k), () =>
                {
                    var r = new Rect(at.x - 190, at.y - 152, 380, 304);
                    if (badge != null) HTex(r, badge, new Color(1, 1, 1, k), ScaleMode.ScaleToFit);
                    else HText(r, "VS", 220, A(LAmber, k));
                });
            }
            if (!calm && since >= 0 && since < 0.22f) HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), new Color(1, 1, 1, 0.34f * (1 - since / 0.22f)));
        }

        // A player's card as the character select has it: the fighter's stripe, P1 or CPU in the player's colour, the name, and
        // under it a computer's level or the player's own name tag, when there is one.
        void VsCard(int s, Rect r)
        {
            var p = game.players[s];
            bool cpu = p.control == "cpu";
            var pc = game.teamBattle ? TeamColor(p.team) : SeatColor(s);
            string under = cpu ? p.cpuLevel > 0 ? "LEVEL " + p.cpuLevel : "" : p.tag ?? "";
            Slant(new Rect(r.x + 8, r.y + 10, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
            Slant(Grow(r, 3), CardLean, Color.white);
            Slant(r, CardLean, Hex("#081A33"));
            Slant(new Rect(r.x + r.width * 0.62f, r.y, r.width * 0.16f, r.height), CardLean, new Color(0.16f, 0.5f, 0.82f, 0.16f));
            float bw = r.width > 500 ? 110 : 88;
            Slant(new Rect(r.x, r.y, 14, r.height), CardLean, FighterMarks("bcsn", p.charId, pc).stripe);
            var block = new Rect(r.x + 20, r.y, bw, r.height);
            Slant(block, CardLean, pc);
            HText(block, cpu ? "CPU" : "P" + (s + 1), cpu ? 46 : 62, Color.white);
            if (game.teamBattle) TeamBadge(new Vector2(r.xMax - 34, r.y + 30), 36, p.team);
            float left = bw + 44, nh = under.Length > 0 ? r.height * 0.62f : r.height;
            FitText(OnCard(r, left, 2, r.width - left - (game.teamBattle ? 70 : 30), nh), FighterName(p.charId).ToUpperInvariant(), r.width > 500 ? 88 : 66, Color.white, TextAnchor.MiddleLeft);
            if (under.Length == 0) return;
            var bar = OnCard(r, left, nh, r.width > 500 ? 240 : 176, r.height - nh - 12);
            Slant(bar, CardLean, Hex("#24466F"));
            FitText(new Rect(bar.x + 14, bar.y, bar.width - 28, bar.height), under, 32, Color.white, TextAnchor.MiddleCenter);
        }

        // The loading card under the start fade (GameLoop.DrawFade): black, the stage's picture faint behind, everyone's
        // card, LOADING with a turning ring of dots. `a`: how far it's shown (0..1).
        public void DrawLoadingCard(float a)
        {
            if (a <= 0 || Event.current.type != EventType.Repaint) return;
            var keep = GUI.matrix;
            HubCanvas();
            float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
            var o = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            // the whole window black (the canvas may be letterboxed)
            GUI.matrix = Matrix4x4.identity;
            GUI.DrawTexture(new Rect(0, 0, sw, sh), Tex(Color.black));
            HubCanvas();
            GUI.color = new Color(1, 1, 1, a * game.LoadingCardIn);
            var card = (game.stageId == "random" ? null : TryStagePreview(game.stageId) ?? TryStageThumb(game.stageId)) ?? Kit("backgrounds/loading.png");
            HTex(new Rect(0, 0, 1920, 1080), card, new Color(1, 1, 1, 0.22f), ScaleMode.ScaleAndCrop);
            HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), new Color(0, 0, 0, 0.45f));
            int n = game.players.Count;
            float cw = n == 2 ? 640 : (1800 - 28f * (n - 1)) / Mathf.Max(1, n), gap = n == 2 ? 200 : 28, x0 = 960 - (cw * n + gap * (n - 1)) / 2;
            for (int s = 0; s < n; s++) VsCard(s, new Rect(x0 + s * (cw + gap), 460, cw, 122));
            if (n == 2) HTex(new Rect(870, 449, 180, 144), Bc("Fighter_Select/vs_splash.png"), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(0, 640, 1920, 60), StageName(game.stageId).ToUpperInvariant(), 50, Color.white, TextAnchor.MiddleCenter);
            // LOADING and a ring of dots chasing round
            HText(new Rect(1440, 940, 330, 80), "LOADING", 56, Color.white, TextAnchor.MiddleRight);
            var c = new Vector2(1820, 980);
            var ring = Bc("Screens/loading_ring.png");
            if (ring != null)
            {
                // the asset pack's loading ring, turning
                var m0 = GUI.matrix;
                // (on the canvas's own matrix: GUIUtility's pivot is in raw screen pixels, which threw the ring off a big window)
                GUI.matrix = m0 * Matrix4x4.Translate(c) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, game.reducedMotion ? 0 : Time.unscaledTime * 240 % 360)) * Matrix4x4.Translate(-c);
                HTex(new Rect(c.x - 36, c.y - 36, 72, 72), ring, Color.white, ScaleMode.ScaleToFit);
                GUI.matrix = m0;
            }
            else
            {
                float spin = Time.unscaledTime * 8;
                for (int i = 0; i < 8; i++)
                {
                    float ang = i / 8f * Mathf.PI * 2;
                    float lit = Mathf.Repeat(spin - i, 8) / 8;
                    var p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 26;
                    HTex(new Rect(p.x - 6, p.y - 6, 12, 12), Tex(Color.white), new Color(1, 0.85f, 0.3f, 0.25f + 0.75f * (1 - lit)));
                }
            }
            GUI.color = o;
            // the asset pack's angled wipe riding the fade: its panels sweep across as the card covers the screen, and back
            // off as the loaded match is revealed (an overlay on the existing fade: the loading itself is unchanged)
            if (a < 0.999f && !game.reducedMotion)
            {
                var info = SheetInfo("Effects/Sheets/angled_wipe.png");
                if (info != null) BcSheet("Effects/Sheets/angled_wipe.png", new Rect(0, 0, 1920, 1080), Mathf.Min(a, 0.999f) * info.count / info.fps, Color.white);
            }
            GUI.matrix = keep;
        }
    }
}
