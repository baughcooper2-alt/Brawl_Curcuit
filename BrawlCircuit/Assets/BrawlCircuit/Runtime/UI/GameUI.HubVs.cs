// =============================================================================
// GameUI.HubVs.cs - the fighter select's READY TO FIGHT banner (components/fight-banner.png) and the VS screen between
// it and the match: the loading background, each fighter's VS art sliding in from their side (characters/<id>-vs.png,
// turned to face the other), their names and name tags, VS in the middle, the stage below. A skips it after a moment.
// =============================================================================
using BrawlCircuit.GameInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        float vsAt = -1, pickReadyAt;
        bool pickWasReady;
        const float VsHold = 2.8f, VsSkipAfter = 0.6f, VsSlide = 0.35f;

        // Which way each fighter's VS art faces (+1 right, -1 left): turned so P1 faces right and P2 left.
        static int VsFacing(string id) => id == "koko" || id == "duddud" ? -1 : 1;

        bool TickVs()
        {
            float t = Time.unscaledTime - vsAt;
            bool skip = false;
            for (int h = 0; h < 2; h++)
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
            vsAt = -1;
            return true; // (the match starts: its fade, then StartMatch)
        }

        void DrawFightBanner()
        {
            bool ready = pick != null && pick.AllReady;
            if (ready && !pickWasReady) pickReadyAt = Time.unscaledTime;
            pickWasReady = ready;
            if (!ready || vsAt >= 0) return;
            var art = Kit("components/fight-banner.png");
            if (art == null) return;
            float k = EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - pickReadyAt) / 0.25f));
            var r = new Rect(-1920 * (1 - k), 640, 1920, 140);
            HTex(r, art, Color.white, ScaleMode.StretchToFill);
            float pulse = game.reducedMotion ? 1 : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 5);
            HText(new Rect(r.x, r.y, r.width, r.height - 10), "READY TO FIGHT!", 84, new Color(1, 0.85f, 0.3f, pulse), TextAnchor.MiddleCenter);
        }

        void DrawVs()
        {
            if (vsAt < 0 || Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - vsAt;
            HTex(new Rect(0, 0, 1920, 1080), Kit("backgrounds/loading.png"), Color.white, ScaleMode.ScaleAndCrop);
            HTex(new Rect(0, 0, 1920, 1080), Tex(Color.white), new Color(0, 0, 0, 0.35f));
            float k = game.reducedMotion ? 1 : EaseOutCubic(Mathf.Clamp01(t / VsSlide));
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
                string who = p.control == "cpu" ? "CPU" : !string.IsNullOrEmpty(p.tag) ? p.tag : "P" + (s + 1);
                HText(new Rect(nx, 970, 800, 60), who, 44, col, s == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            float vk = game.reducedMotion ? 1 : Mathf.Clamp01((t - VsSlide * 0.6f) / 0.2f);
            ScaledAbout(new Vector2(960, 470), Mathf.Lerp(2.2f, 1, EaseOutCubic(vk)), () =>
                HText(new Rect(660, 330, 600, 280), "VS", 240, new Color(1, 0.85f, 0.3f, vk), TextAnchor.MiddleCenter));
            var st = QuickStages();
            if (st.Count > 0)
                HText(new Rect(0, 20, 1920, 70), StageName(game.stageId).ToUpperInvariant() + (game.stageFlat ? "  ·  FLAT" : "  ·  BATTLEFIELD"), 44, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
