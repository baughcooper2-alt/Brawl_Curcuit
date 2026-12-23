// =============================================================================
// GameUI.HubVs.cs - the fighter select's READY TO FIGHT banner (components/fight-banner.png) and the VS screen between
// it and the match: the loading background, each fighter's VS art sliding in from their side (characters/<id>-vs.png,
// turned to face the other), their names and name tags, VS in the middle, the stage below. A skips it after a moment.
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

        // Which way each fighter's VS art faces (+1 right, -1 left): turned so P1 faces right and P2 left.
        static int VsFacing(string id) => id == "koko" || id == "duddud" ? -1 : 1;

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

        void DrawVs()
        {
            if (vsLeaving && game.StartingFor < 0) { vsAt = -1; vsLeaving = false; } // (the match has started)
            if (vsAt < 0 || Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - vsAt;
            HTex(new Rect(0, 0, 1920, 1080), Kit("backgrounds/loading.png"), Color.white, ScaleMode.ScaleAndCrop);
            HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), new Color(0, 0, 0, 0.35f));
            float k = game.reducedMotion ? 1 : EaseOutCubic(Mathf.Clamp01(t / VsSlide));
            if (game.players.Count > 2) { DrawVsMany(t, k); return; }
            for (int s = 0; s < 2 && s < game.players.Count; s++)
            {
                var p = game.players[s];
                string id = p.charId;
                var art = Kit("characters/" + (id == "duddud" ? "koko" : id) + "-vs.png"); // (Koko's data id is duddud)
                int want = s == 0 ? 1 : -1;
                float x0 = s == 0 ? -250 : 730, off = (1 - k) * 1100 * (s == 0 ? -1 : 1);
                var r = new Rect(x0 + off, 60, 1440, 810);
                if (art != null)
                {
                    bool flip = VsFacing(id) != want;
                    GUI.color = Color.white;
                    GUI.DrawTextureWithTexCoords(r, art, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), true);
                }
                var col = s == 0 ? HP1 : HP2;
                float nx = s == 0 ? 80 + off : 1040 + off;
                var plate = new Rect(nx, 860, 800, 110);
                HTex(new Rect(plate.x, plate.y + 100, plate.width, 8), Tex(Color.white), col);
                HText(plate, FighterName(id).ToUpperInvariant(), 96, Color.white, s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                string who = p.control == "cpu" ? "CPU  LEVEL " + p.cpuLevel : !string.IsNullOrEmpty(p.tag) ? p.tag : "P" + (s + 1);
                HText(new Rect(nx, 970, 800, 60), who, 44, col, s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            float vk = game.reducedMotion ? 1 : Mathf.Clamp01((t - VsSlide * 0.6f) / 0.2f);
            var vsArt = Bc("Fighter_Select/vs_splash.png");
            ScaledAbout(new Vector2(960, 470), Mathf.Lerp(2.2f, 1, EaseOutCubic(vk)), () =>
            {
                if (vsArt != null) HTex(new Rect(760, 310, 400, 320), vsArt, new Color(1, 1, 1, vk), ScaleMode.ScaleToFit);
                else HText(new Rect(660, 330, 600, 280), "VS", 240, new Color(1, 0.85f, 0.3f, vk), TextAnchor.MiddleCenter);
            });
            var st = QuickStages(game.training);
            if (st.Count > 0)
                HText(new Rect(0, 20, 1920, 70), StageName(game.stageId).ToUpperInvariant() + (game.stageFlat ? "  ·  FLAT" : "  ·  BATTLEFIELD"), 44, Color.white, TextAnchor.MiddleCenter);
        }

        // Three or four fighters: side by side, each rising into their own column in their colour, their name under them.
        void DrawVsMany(float t, float k)
        {
            int n = game.players.Count;
            float w = 1920f / n;
            for (int s = 0; s < n; s++)
            {
                var p = game.players[s];
                float a = game.reducedMotion ? 1 : EaseOutCubic(Mathf.Clamp01((t - s * 0.08f) / VsSlide));
                float x = s * w, off = (1 - a) * (s % 2 == 0 ? 900 : -900);
                var col = SeatColor(s);
                HTex(new Rect(x + 4, 110, w - 8, 970), Tex(Color.white), new Color(col.r, col.g, col.b, 0.16f * a));
                HTex(new Rect(x + 4, 1072, w - 8, 8), Tex(Color.white), col);
                var art = Kit("characters/" + KitId(p.charId) + "-full.png");
                // (the picture's figure stands in its middle, about as tall as the picture)
                if (art != null) HTex(new Rect(x + w / 2 - 640, 190 + off, 1280, 620), art, Color.white, ScaleMode.ScaleToFit);
            }
            for (int s = 0; s < n; s++)
            {
                var p = game.players[s];
                string name = FighterName(p.charId).ToUpperInvariant(), who = p.control == "cpu" ? "CPU  LEVEL " + p.cpuLevel : !string.IsNullOrEmpty(p.tag) ? p.tag : "P" + (s + 1);
                HText(new Rect(s * w, 850, w, 110), name, HFit(name, 92, w - 50), Color.white);
                HText(new Rect(s * w, 955, w, 60), who, 44, SeatColor(s));
            }
            HText(new Rect(0, 20, 1920, 70), StageName(game.stageId).ToUpperInvariant() + (game.stageFlat ? "  ·  FLAT" : "  ·  BATTLEFIELD"), 44, Color.white, TextAnchor.MiddleCenter);
        }

        // The loading card under the start fade (GameLoop.DrawFade): black, the stage's card faint behind, both fighters'
        // names either side of VS, LOADING with a turning ring of dots. `a`: how far it's shown (0..1).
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
            var card = (game.stageId == "random" ? null : TryStagePreview(game.stageId) ?? TryStageThumb(game.stageId)) ?? Kit("backgrounds/loading.png");
            HTex(new Rect(0, 0, 1920, 1080), card, new Color(1, 1, 1, 0.22f), ScaleMode.ScaleAndCrop);
            HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), new Color(0, 0, 0, 0.45f));
            if (game.players.Count > 2)
                for (int s = 0; s < game.players.Count; s++)
                {
                    float w = 1720f / game.players.Count;
                    string name = FighterName(game.players[s].charId).ToUpperInvariant();
                    HText(new Rect(100 + s * w, 420, w, 120), name, HFit(name, 80, w - 40), Color.white);
                    HTex(new Rect(120 + s * w, 540, w - 40, 6), Tex(Color.white), SeatColor(s));
                }
            else if (game.players.Count == 2)
            {
                HText(new Rect(160, 420, 700, 120), FighterName(game.players[0].charId).ToUpperInvariant(), 88, Color.white, TextAnchor.MiddleRight);
                HText(new Rect(1060, 420, 700, 120), FighterName(game.players[1].charId).ToUpperInvariant(), 88, Color.white, TextAnchor.MiddleLeft);
                HText(new Rect(860, 410, 200, 140), "VS", 110, new Color(1, 0.85f, 0.3f), TextAnchor.MiddleCenter);
                HTex(new Rect(160, 540, 700, 6), Tex(Color.white), HP1);
                HTex(new Rect(1060, 540, 700, 6), Tex(Color.white), HP2);
            }
            HText(new Rect(0, 600, 1920, 60), StageName(game.stageId).ToUpperInvariant(), 44, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
            // LOADING and a ring of dots chasing round
            HText(new Rect(1440, 940, 330, 80), "LOADING", 56, Color.white, TextAnchor.MiddleRight);
            var c = new Vector2(1820, 980);
            var ring = Bc("Screens/loading_ring.png");
            if (ring != null)
            {
                // the asset pack's loading ring, turning
                var m0 = GUI.matrix;
                GUIUtility.RotateAroundPivot(game.reducedMotion ? 0 : Time.unscaledTime * 240 % 360, c);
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
