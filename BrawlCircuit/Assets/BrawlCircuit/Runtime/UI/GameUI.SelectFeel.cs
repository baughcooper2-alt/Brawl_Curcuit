// =============================================================================
// GameUI.SelectFeel.cs - the fighter select eased like the main menu (GameUI.Title.cs), on the same MainMenuSettings
// timings so tuning one tunes both:
//
//   * Hover: every square, header button, arrow and the stage / join plates light up over Hover In Time and fade over
//     Hover Out Time instead of snapping (SelHover: one eased 0..1 per thing, stepped once a frame on Repaint); a square
//     lifts, brightens and takes the pointing hand's colour by that amount, and its glow underneath fades with it. A
//     button coming lit plays the menu's hover sound.
//   * Press: a square squeezes (Press Scale over Press Time) when a fighter is locked in on it; a header button when
//     it's clicked.
//   * Hands: a controller's hand glides to where it's going (the d-pad's jumps from square to square too) instead of
//     teleporting; the mouse's hand follows the mouse exactly. Only the drawing is smoothed: what's under a hand is
//     still read from where it really is.
//   * A player panel's portrait pops in when their pick changes (a quick grow and fade up).
//
// Reduced motion (the asset's or OPTIONS > REDUCED MOTION) keeps the colour fades but drops the squeezes, the pops and
// the glide.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        readonly Dictionary<string, float> selHover = new Dictionary<string, float>();
        readonly Dictionary<string, int> selHoverFrame = new Dictionary<string, int>();
        readonly Dictionary<string, float> selPressAt = new Dictionary<string, float>();
        readonly Vector2[] handShown = new Vector2[4];
        readonly int[] handShownFrame = { -1, -1, -1, -1 };
        readonly string[] panelShown = new string[4];
        readonly float[] panelShownAt = { -9, -9, -9, -9 };
        float[] tileHover = new float[0];
        int[] tileLitBy = new int[0];

        MainMenuSettings SelFeel => menuSet != null ? menuSet : (menuSet = MainMenuSettings.Load());
        bool SelCalm => game.reducedMotion || (SelFeel != null && SelFeel.reducedMotion);

        // How lit a thing is (0..1), eased toward lit / unlit; sound: play the menu's hover sound as it lights.
        float SelHover(string key, bool hot, bool sound = false)
        {
            selHover.TryGetValue(key, out float v);
            if (Event.current == null || Event.current.type != EventType.Repaint) return v;
            if (selHoverFrame.TryGetValue(key, out int f) && f == Time.frameCount) return v;
            bool first = !selHoverFrame.ContainsKey(key);
            selHoverFrame[key] = Time.frameCount;
            var s = SelFeel;
            float time = s == null ? 0.12f : hot ? s.hoverInTime : s.hoverOutTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float next = Mathf.MoveTowards(v, hot ? 1 : 0, time <= 0 ? 1 : dt / time);
            if (sound && hot && v <= 0 && !first && s != null && !string.IsNullOrEmpty(s.hoverSound)) game.PlayUi(s.hoverSound, s.hoverVolume);
            selHover[key] = next;
            return next;
        }

        static float SelEase(float v) => v * v * (3 - 2 * v);

        void SelPressed(string key) => selPressAt[key] = Time.unscaledTime;

        // The squeeze a press gives (1 = none): down to Press Scale and back over Press Time.
        float SelSqueeze(string key)
        {
            if (SelCalm || !selPressAt.TryGetValue(key, out float at)) return 1;
            var s = SelFeel;
            float time = s != null ? Mathf.Max(0.01f, s.pressTime) : 0.16f, scale = s != null ? s.pressScale : 0.965f;
            float t = (Time.unscaledTime - at) / time;
            if (t < 0 || t >= 1) return 1;
            return 1 - (1 - scale) * Mathf.Sin(t * Mathf.PI);
        }

        // Where a hand is drawn: the mouse's exactly; a controller's gliding after where it really is.
        Vector2 HandShown(int h)
        {
            var target = handPos[h];
            if (Event.current == null || Event.current.type != EventType.Repaint) return handShownFrame[h] < 0 ? target : handShown[h];
            if (handShownFrame[h] == Time.frameCount) return handShown[h];
            bool snap = handShownFrame[h] < 0 || SelCalm || (h == MouseHand() && mouseMoved)
                        || (handShown[h] - target).sqrMagnitude > 700 * 700 || Time.frameCount - handShownFrame[h] > 2;
            handShownFrame[h] = Time.frameCount;
            if (snap) handShown[h] = target;
            else
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                handShown[h] = Vector2.Lerp(handShown[h], target, 1 - Mathf.Exp(-dt / 0.045f));
                if ((handShown[h] - target).sqrMagnitude < 0.25f) handShown[h] = target;
            }
            return handShown[h];
        }

        // Each square's hover, worked out once a frame before the glows and squares are drawn: lit by any hand on it,
        // remembering who lit it last (its colour while it fades).
        void UpdateTileHover()
        {
            if (tileHover.Length != tiles.Length)
            {
                tileHover = new float[tiles.Length];
                tileLitBy = new int[tiles.Length];
                for (int i = 0; i < tileLitBy.Length; i++) tileLitBy[i] = -1;
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                bool hot = HandOver(tiles[i], out int lit);
                if (hot) tileLitBy[i] = holding[lit] >= 0 ? holding[lit] : lit;
                tileHover[i] = SelHover("tile" + i, hot);
            }
        }

        // A player panel's portrait popping in after their pick changes: its scale and alpha.
        void PanelPop(int i, string show, out float scale, out float alpha)
        {
            if (panelShown[i] != show)
            {
                if (panelShown[i] != null) panelShownAt[i] = Time.unscaledTime;
                panelShown[i] = show;
            }
            float k = Mathf.Clamp01((Time.unscaledTime - panelShownAt[i]) / 0.2f);
            scale = SelCalm ? 1 : Mathf.LerpUnclamped(0.9f, 1, EaseOutBack(k));
            alpha = Mathf.Lerp(0.3f, 1, SelEase(k));
        }
    }
}
