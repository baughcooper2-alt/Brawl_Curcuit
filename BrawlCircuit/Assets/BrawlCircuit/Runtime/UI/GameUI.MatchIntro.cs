// =============================================================================
// GameUI.MatchIntro.cs - our own READY and FIGHT! at a match's start: the circuit closing. Drawn live in the broadcast style
// (docs/ui-guide.md), in a slim band under the clock, clear of the fighters' heads.
//
//  * READY over the whole countdown: a navy plate opens, its letters land one after another, and two lines of current run in
//    from the edges of the screen, lighting the plate's segments as they come. They arrive on the countdown's last frame.
//  * FIGHT! from the first frame of play: the circuit is closed. The plate snaps to gold, a flash runs back out along both
//    lines, and the plate snaps shut two thirds of a second later.
//  * The announcer's "Ready... FIGHT!" is timed to the same frames (Sfx.OnPhase), FIGHT! on the first frame of play.
// Run on the sim's phase clock (world.phaseFrame), so a pause holds it. Reduced motion: plain plates that fade.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float IntroY = 232, IntroH = 132, IntroLean = 0.42f; // the plate's middle, height and lean on the 1920 x 1080 canvas
        const float ReadyW = 560, FightW = 640;
        const int FightFrames = 42;
        static readonly Color IntroNavy = new Color(0.03f, 0.1f, 0.2f, 0.96f), IntroInk = new Color(0.04f, 0.09f, 0.19f), IntroGold = new Color(1f, 0.776f, 0.16f);

        static float EaseOut(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        static float BackOut(float t) { t = Mathf.Clamp01(t) - 1; return 1 + t * t * (2.7f * t + 1.7f); } // (a little past, and back)

        // The plate `w` x `h` about the middle line: a shadow, its edge, its fill.
        void IntroPlate(float w, float h, Color fill, Color edge, float a)
        {
            if (w < 1 || h < 1) return;
            var r = new Rect(HW / 2 - w / 2, IntroY - h / 2, w, h);
            Slant(new Rect(r.x + 8, r.y + 10, w, h), IntroLean, new Color(0, 0, 0, 0.42f * a));
            Slant(Grow(r, 4), IntroLean, new Color(edge.r, edge.g, edge.b, a));
            Slant(r, IntroLean, new Color(fill.r, fill.g, fill.b, fill.a * a));
        }

        // A word letter by letter: `pop(i)` gives each one's size (0: not yet there).
        void IntroLetters(string s, int size, float squeeze, Color c, float a, System.Func<int, float> pop)
        {
            var st = HFont(size, TextAnchor.MiddleLeft);
            float all = 0;
            foreach (char ch in s) all += st.CalcSize(new GUIContent(ch.ToString())).x * squeeze;
            float x = HW / 2 - all / 2;
            for (int i = 0; i < s.Length; i++)
            {
                string l = s[i].ToString();
                float lw = st.CalcSize(new GUIContent(l)).x, k = pop(i);
                if (k > 0.01f)
                    ScaledAbout(new Vector2(x + lw / 2, IntroY), k, () => HText(new Rect(x - 40, IntroY - 100, lw + 80, 200), l, size, new Color(c.r, c.g, c.b, c.a * a)));
                x += lw * squeeze;
            }
        }

        // The current along one side, from the screen's edge (0) to the plate (1): `from`..`to` of the way lit.
        void IntroWire(int side, float plateW, float from, float to, Color c, float a, float thick)
        {
            float edge = side < 0 ? 0 : HW, end = HW / 2 + side * (plateW / 2 + 14);
            float x0 = Mathf.Lerp(edge, end, from), x1 = Mathf.Lerp(edge, end, to);
            if (Mathf.Abs(x1 - x0) < 1) return;
            float l = Mathf.Min(x0, x1), w = Mathf.Abs(x1 - x0);
            var white = Tex(Color.white);
            HTex(new Rect(l, IntroY - thick * 2.2f, w, thick * 4.4f), white, new Color(c.r, c.g, c.b, 0.18f * a));
            HTex(new Rect(l, IntroY - thick / 2, w, thick), white, new Color(c.r, c.g, c.b, a));
        }

        // READY over the countdown (frame: the countdown's frame, total: its length).
        void DrawReadyIntro(int frame, int total)
        {
            if (Event.current.type != EventType.Repaint) return;
            var keep = GUI.matrix;
            HubCanvas();
            float a = LCalm ? Mathf.Clamp01(frame / 10f) : Mathf.Clamp01(frame / 4f);
            float open = LCalm ? 1 : EaseOut(frame / 11f), run = Mathf.Clamp01((frame - 6f) / Mathf.Max(1, total - 7));
            if (!LCalm)
                foreach (int side in new[] { -1, 1 })
                {
                    IntroWire(side, ReadyW, 0, open, HexNavyLine, 0.55f * a, 3);
                    IntroWire(side, ReadyW, 0, run, CCyan, a, 5);
                    // its head: a spark that runs in
                    float edge = side < 0 ? 0 : HW, x = Mathf.Lerp(edge, HW / 2 + side * (ReadyW / 2 + 14), run);
                    Slant(new Rect(x - 13, IntroY - 13, 26, 26), IntroLean, new Color(1, 1, 1, a));
                }
            IntroPlate(ReadyW * open, IntroH, IntroNavy, CCyan, a);
            if (LCalm || frame > 5)
                IntroLetters("READY", 118, 1.04f, Color.white, a, i => LCalm ? 1 : BackOut((frame - 6 - i * 3) / 9f));
            // ten segments along the plate's foot light from both ends toward the middle: how long is left
            const int Segs = 10;
            float sw = (ReadyW - 90) / Segs, sx = HW / 2 - (ReadyW - 90) / 2 - (IntroH / 2 - 14) * IntroLean;
            if (LCalm || frame > 11)
                for (int i = 0; i < Segs; i++)
                {
                    float order = Mathf.Min(i, Segs - 1 - i) / (Segs / 2f);
                    bool lit = run > order + 0.1f || run >= 1;
                    Slant(new Rect(sx + i * sw + 3, IntroY + IntroH / 2 - 20, sw - 6, 9), IntroLean, lit ? new Color(IntroGold.r, IntroGold.g, IntroGold.b, a) : new Color(1, 1, 1, 0.16f * a));
                }
            GUI.matrix = keep;
        }

        static readonly Color HexNavyLine = new Color(0.16f, 0.4f, 0.55f);

        // FIGHT! over the first frames of play (frame: the playing phase's frame).
        void DrawFightIntro(int frame)
        {
            if (Event.current.type != EventType.Repaint || frame >= FightFrames) return;
            var keep = GUI.matrix;
            HubCanvas();
            int left = FightFrames - frame;
            float a = LCalm ? Mathf.Clamp01(left / 10f) : 1, shut = LCalm ? 1 : Mathf.Clamp01(left / 7f);
            float slam = LCalm ? 1 : 1 + 0.32f * (1 - EaseOut(frame / 6f));
            if (!LCalm)
            {
                float back = EaseOut(frame / 16f); // the flash running back out along the lines
                foreach (int side in new[] { -1, 1 })
                    IntroWire(side, FightW, 0, 1 - back, IntroGold, Mathf.Clamp01(1.4f - back), 7);
            }
            ScaledAbout(new Vector2(HW / 2, IntroY), slam, () =>
            {
                IntroPlate(FightW * (LCalm ? 1 : Mathf.Lerp(0.9f, 1, EaseOut(frame / 8f))), IntroH * shut * shut, IntroGold, IntroInk, a);
                if (shut >= 1) IntroLetters("FIGHT!", 134, 1.04f, IntroInk, a, i => 1);
                if (!LCalm && frame < 7) IntroPlateFlash(1 - frame / 7f);
            });
            GUI.matrix = keep;
        }

        // GAME!, or TIME! when the clock ended it, `since` seconds after the match did: the same plate, bigger, in the middle of the
        // screen. GAME! is gold, the circuit running out from it to both edges; TIME! is dark with a red edge, its ten lights going
        // out one by one. (The owner's earlier pictures are still in ui/kit/callouts: game.png, time.png.)
        void DrawEndPlate(float since, bool time)
        {
            if (Event.current.type != EventType.Repaint) return;
            var keep = GUI.matrix;
            HubCanvas();
            float f = since * 60, a = LCalm ? Mathf.Clamp01(f / 10) : Mathf.Clamp01(f / 3), W = time ? 600 : 640;
            float slam = LCalm ? 1 : 1 + 0.5f * (1 - EaseOut(f / 9));
            var line = time ? HCoral : IntroGold;
            GUI.matrix *= Matrix4x4.Translate(new Vector3(0, 430 - IntroY, 0));
            ScaledAbout(new Vector2(HW / 2, IntroY), EndScale, () =>
            {
                float open = LCalm ? 1 : EaseOut(f / 12);
                Slant(new Rect(HW / 2 - HW * 0.5f * open, IntroY - 30, HW * open, 60), IntroLean, new Color(0.02f, 0.05f, 0.11f, 0.6f * a));
                foreach (int side in new[] { -1, 1 }) IntroWire(side, W, 1 - open, 1, line, a, 6);
                ScaledAbout(new Vector2(HW / 2, IntroY), slam, () =>
                {
                    IntroPlate(W, IntroH, time ? IntroNavy : IntroGold, time ? HCoral : IntroInk, a);
                    var flat = GUI.matrix;
                    if (time) GUI.matrix *= Matrix4x4.Translate(new Vector3(4, -11, 0)); // (clear of the lights under it)
                    IntroLetters(time ? "TIME!" : "GAME!", time ? 104 : 134, 1.04f, time ? Color.white : IntroInk, a, i => 1);
                    GUI.matrix = flat;
                    if (time)
                    {
                        const int Segs = 10;
                        float sw = (W - 90) / Segs, sx = HW / 2 - (W - 90) / 2 - (IntroH / 2 - 14) * IntroLean, left = LCalm ? 0 : Segs - (f - 8) / 3;
                        for (int i = 0; i < Segs; i++)
                            Slant(new Rect(sx + i * sw + 3, IntroY + IntroH / 2 - 20, sw - 6, 9), IntroLean, i < left ? new Color(HCoral.r, HCoral.g, HCoral.b, a) : new Color(1, 1, 1, 0.16f * a));
                    }
                    if (!LCalm && f < 8) IntroPlateFlash(1 - f / 8);
                });
            });
            GUI.matrix = keep;
        }

        const float EndScale = 1.75f;

        void IntroPlateFlash(float a) => Slant(new Rect(HW / 2 - FightW / 2, IntroY - IntroH / 2, FightW, IntroH), IntroLean, new Color(1, 1, 1, (game.reducedFlashes ? 0.2f : 0.7f) * a));
    }
}
