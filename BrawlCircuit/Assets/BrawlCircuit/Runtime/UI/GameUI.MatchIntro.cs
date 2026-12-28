// =============================================================================
// GameUI.MatchIntro.cs - the animated READY... FIGHT! call-outs at a match's start (ui/kit/callouts/ready-sheet.png and
// fight-sheet.png: 4 x 4 atlases of 512 x 256 cells, row-major from the top left; ready-word.png / fight-word.png the
// still words for reduced motion). From the 2D READY / FIGHT pack.
//
//  * READY over the whole countdown: its pop-in (frames 0-4, 16 a second), its hold (frames 5-9, cycling) and its
//    clear-out (frames 10-15) timed to end on the countdown's last frame, so it's gone as FIGHT! slams in.
//  * FIGHT! from the first frame of play: its 16 frames at 24 a second (two thirds of a second), the last ones clearing.
//  * The announcer's "Ready... FIGHT!" is timed to the same frames (Sfx.OnPhase), FIGHT! on the first frame of play.
// Run on the sim's phase clock (world.phaseFrame), so a pause holds it. Drawn in OnGUI only; false when a sheet is
// missing (the old ready / go call-outs then).
// =============================================================================
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float IntroWidth = 0.62f; // of the screen's width, like the call-outs it replaces
        const float IntroHeight = 0.27f; // of its height, from the top: over the fighters' heads

        // One cell of a call-out sheet, centred at (cx, cy), `width` across (the cells are 2:1).
        bool IntroCell(string sheet, int frame, float cx, float cy, float width, float alpha)
        {
            var t = Kit("callouts/" + sheet + "-sheet.png");
            if (t == null) return false;
            frame = Mathf.Clamp(frame, 0, 15);
            int col = frame % 4, row = frame / 4;
            float hx = 0.5f / t.width, hy = 0.5f / t.height; // (half a texel in: no bleed from the next cell)
            var uv = new Rect(col * 0.25f + hx, 1 - (row + 1) * 0.25f + hy, 0.25f - 2 * hx, 0.25f - 2 * hy);
            float hh = width * 0.5f;
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            GUI.DrawTextureWithTexCoords(new Rect(cx - width / 2, cy - hh / 2, width, hh), t, uv);
            GUI.color = old;
            return true;
        }

        // The still word (reduced motion), faded by alpha.
        bool IntroWord(string word, float cx, float cy, float width, float alpha)
        {
            var t = Kit("callouts/" + word + "-word.png");
            if (t == null) return false;
            float hh = width * t.height / t.width;
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            GUI.DrawTexture(new Rect(cx - width / 2, cy - hh / 2, width, hh), t);
            GUI.color = old;
            return true;
        }

        // READY over the countdown (frame: the countdown's frame, total: its length). False: no sheet.
        bool DrawReadyIntro(int frame, int total, float w, float h)
        {
            if (Kit("callouts/ready-sheet.png") == null) return false;
            float cx = w / 2, cy = h * IntroHeight, width = w * IntroWidth;
            int left = total - frame;
            if (game.reducedMotion)
                return IntroWord("ready", cx, cy, width, Mathf.Clamp01(frame / 8f) * Mathf.Clamp01(left / 6f)) || true;
            int cell;
            if (frame < 19) cell = frame * 16 / 60;                  // pop in: frames 0-4
            else if (left <= 23) cell = 15 - (left - 1) * 16 / 60;   // clear out: frames 10-15, the last on its last frame
            else cell = 5 + (frame / 4) % 5;                         // hold: 5-9
            return IntroCell("ready", cell, cx, cy, width, 1);
        }

        // FIGHT! over the first frames of play (frame: the playing phase's frame). False: no sheet.
        bool DrawFightIntro(int frame, float w, float h)
        {
            if (Kit("callouts/fight-sheet.png") == null) return false;
            float cx = w / 2, cy = h * IntroHeight, width = w * IntroWidth;
            if (game.reducedMotion)
                return IntroWord("fight", cx, cy, width, Mathf.Clamp01((40 - frame) / 10f)) || true;
            if (frame >= 40) return true; // (16 frames at 24 a second: done)
            return IntroCell("fight", frame * 24 / 60, cx, cy, width, 1);
        }
    }
}
