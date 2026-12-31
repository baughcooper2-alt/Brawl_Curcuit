// =============================================================================
// GameUI.Flood.cs - an ultimate on its fighter's own panel (GameUI.HubHud.cs): the three full Surge bars burst, their light
// sweeps the panel from right to left in the fighter's colour, they lean out over its top edge and the ultimate's name lands.
// Two seconds on, the light goes back the way it came and the panel is there again. The other panels dim meanwhile. Nothing
// is drawn over the match itself. Reduced motion: it fades in and out, still. Its art: tools/ui/broadcast_art.py (flood).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float FloodOut = 2.35f, FloodEnd = 2.72f, FloodPad = 28; // (seconds in: the light starts back, and it's over)

        class Flood { public float age; public string name; public int size; }
        readonly Dictionary<int, Flood> floods = new Dictionary<int, Flood>(); // by port
        bool floodCalled;    // this ultimate's is under way
        float floodClock;

        // Where a fighter is in their portrait, in parts of it: their middle, the top of them, their chin.
        static (float x, float top, float chin) FloodFace(string id) => id switch
        {
            "briggs" => (0.55f, 0.19f, 0.70f),
            "cairn" => (0.60f, 0.24f, 0.86f),
            "darwin" => (0.51f, 0.20f, 0.74f),
            "duddud" => (0.53f, 0.24f, 0.79f),
            "echo" => (0.50f, 0.03f, 0.88f),
            "finn" => (0.52f, 0.05f, 0.70f),
            "grudge" => (0.48f, 0.10f, 0.77f),
            "jackpot" => (0.63f, 0.05f, 0.66f),
            "kaiser" => (0.52f, 0.01f, 0.76f),
            "kroakus" => (0.54f, 0.17f, 0.68f),
            "kurenai" => (0.50f, 0.20f, 0.80f),
            "maverick" => (0.54f, 0.33f, 0.92f),
            "morana" => (0.545f, 0.35f, 0.70f),
            "scourge" => (0.54f, 0.25f, 0.84f),
            _ => (0.5f, 0.1f, 0.8f),
        };

        // Their own colour, whatever the network (Kaiser's stripe is the network's cyan: his is the lime of his goggles).
        static Color FloodColor(string id, Color port) => id == "kaiser" ? CLime : FighterMarks("bcsn", id, port).stripe;

        static Rect FloodName(bool wide, float x, float y) => wide ? new Rect(x + 380, y, 440, WideH) : new Rect(x + 196, y, 214, SlimH);
        const int FloodSteps = 8; // (the portrait's right side fading out before the name: in this many strips)

        // Each frame, before the panels: an ultimate just called starts its fighter's (a TEAM ULTIMATE: both of theirs), and those
        // under way go on, held by the pause.
        void TickFloods(SimWorld world, bool wide)
        {
            if (Event.current.type != EventType.Repaint) return;
            float dt = Mathf.Clamp(game.ViewTime - floodClock, 0, 0.25f);
            floodClock = game.ViewTime;
            bool called = world.breakerBy >= 0 && world.breakerScene == "call";
            if (called && !floodCalled)
            {
                var who = world.fighters[world.breakerBy];
                bool team = world.breakerMate >= 0;
                StartFlood(who, team ? "TEAM ULTIMATE" : GameData.Character(who).breaker.name, wide, world.breakerFrame / 60f);
                if (team) StartFlood(world.fighters[world.breakerMate], "TEAM ULTIMATE", wide, world.breakerFrame / 60f);
            }
            else if (!game.paused)
                foreach (var fl in floods.Values) fl.age += dt;
            floodCalled = called;
            for (int i = 0; i < world.fighters.Count; i++)
            {
                if (!floods.TryGetValue(i, out var fl)) continue;
                if (world.fighters[i].state is FState.KO or FState.ELIMINATED) fl.age = Mathf.Max(fl.age, FloodOut); // (their stocks are news)
                if (fl.age >= FloodEnd) floods.Remove(i);
            }
        }

        void StartFlood(Fighter f, string name, bool wide, float age)
        {
            name = name.ToUpperInvariant();
            floods[f.port] = new Flood { name = name, size = FloodSize(name, wide), age = age };
        }

        int FloodSize(string name, bool wide)
        {
            int size = wide ? 92 : 58;
            while (size > 12 && TextWidth(name, size) > FloodName(wide, 0, 0).width) size--;
            return size;
        }

        // The match being set up: what an ultimate will need, made now and not on the frame it's called.
        void WarmFloods(SimWorld world)
        {
            floods.Clear();
            floodCalled = false;
            bool wide = world.PlayerCount <= 2;
            foreach (var f in world.fighters)
            {
                string id = f.baseChar ?? f.charId, name = GameData.Character(f).breaker?.name?.ToUpperInvariant();
                if (name == null) continue;
                InLook(f, id, HubPortrait(id));
                int size = FloodSize(name, wide);
                HFont(size, TextAnchor.MiddleCenter).font.RequestCharactersInTexture(name, size, FontStyle.Normal);
            }
        }

        // How much the panels without one are dimmed (0..1).
        float FloodDim()
        {
            float k = 0;
            foreach (var fl in floods.Values) k = Mathf.Max(k, Mathf.Clamp01((fl.age - 0.1f) / 0.25f) * Mathf.Clamp01((FloodEnd - fl.age) / 0.3f));
            return k;
        }

        // The part of a picture placed at `r` that is inside `within`.
        static void Part(Rect r, Texture t, Color c, Rect within)
        {
            float x0 = Mathf.Max(r.x, within.x), x1 = Mathf.Min(r.xMax, within.xMax), y0 = Mathf.Max(r.y, within.y), y1 = Mathf.Min(r.yMax, within.yMax);
            if (t == null || x1 <= x0 || y1 <= y0 || c.a <= 0) return;
            var old = GUI.color;
            GUI.color = c * old;
            GUI.DrawTextureWithTexCoords(new Rect(x0, y0, x1 - x0, y1 - y0), t,
                new Rect((x0 - r.x) / r.width, (r.yMax - y1) / r.height, (x1 - x0) / r.width, (y1 - y0) / r.height));
            GUI.color = old;
        }

        // Over a fighter's panel, once it's drawn: their ultimate, or the dark while it's somebody else's. `bars`: their Surge bars.
        void DrawFlood(string net, Rect p, float lean, Fighter f, string id, int i, Rect bars)
        {
            if (Event.current.type != EventType.Repaint || floods.Count == 0) return;
            bool wide = p.width == WideW;
            string kind = (wide ? "wide" : "slim") + (net == "wac" ? "-round" : "");
            float half = p.height * lean / 2;
            var inner = new Rect(p.x + half, p.y, p.width - half * 2, p.height); // (upright: Skewed leans it onto the panel)
            var body = V5("flood-body-" + kind);
            if (!floods.TryGetValue(i, out var fl))
            {
                Skewed(inner, lean, () => HTex(inner, body, new Color(0.01f, 0.03f, 0.07f, 0.45f * FloodDim())));
                return;
            }

            float t = fl.age;
            bool calm = LCalm, back = t >= FloodOut;
            float near = Mathf.Clamp01(back ? 1 - (t - FloodOut) / 0.36f : (t - 0.06f) / 0.34f);
            float sweep = calm ? 1 : near < 0.5f ? 4 * near * near * near : 1 - Mathf.Pow(2 - 2 * near, 3) / 2;
            var keep = GUI.color;
            if (calm) GUI.color = new Color(keep.r, keep.g, keep.b, keep.a * near); // (no light crossing: all of it, faded)
            float edge = Mathf.Lerp(inner.xMax + 10, inner.x - 130, sweep); // the light's front: the ultimate is right of it
            var lit = Rect.MinMaxRect(Mathf.Max(edge, inner.x), inner.y, inner.xMax, inner.yMax);
            var col = FloodColor(id, PortColor(i));
            var pale = Color.Lerp(col, Color.white, 0.35f);
            var white = Tex(Color.white);

            Skewed(inner, lean, () =>
            {
                Part(inner, body, Color.Lerp(col, new Color(0.03f, 0.07f, 0.15f), 0.8f), lit);
                Part(inner, V5("flood-light-" + kind), A(col, 0.95f), lit);
                // streaks of light running through it, toward the fighter
                int n = calm ? 0 : wide ? 24 : 13;
                float span = inner.width + 500;
                for (int k = 0; k < n; k++)
                {
                    float w = 90 + Hash(k, 5) * 220, x = inner.xMax + 60 - Mathf.Repeat(Hash(k, 2) * span + t * (140 + Hash(k, 3) * 380), span);
                    var r = new Rect(x, inner.y + 4 + Hash(k, 1) * (inner.height - 14), w, 2 + Hash(k, 6) * 6);
                    Part(r, V5("flood-streak"), A(pale, 0.2f + 0.3f * Hash(k, 7)), Rect.MinMaxRect(lit.x + 3, lit.y, Mathf.Max(lit.x + 3, lit.xMax - 3), lit.yMax));
                }
            });

            // the name, landing; the light takes it with it on its way back
            float land = calm ? 1 : Mathf.Clamp01((t - 0.3f) / 0.2f);
            if (land > 0)
            {
                var at = FloodName(wide, p.x, p.y);
                at.x += calm ? 0 : Mathf.Clamp01((t - 0.5f) / 2) * 8;
                float cut = Mathf.Max(at.x - 20, edge + 17);
                if (back && !calm)
                {
                    if (cut < p.xMax)
                    {
                        var clip = Rect.MinMaxRect(cut, p.y, p.xMax, p.yMax);
                        GUI.BeginClip(clip);
                        HText(new Rect(at.x - clip.x, at.y - clip.y, at.width, at.height), fl.name, fl.size, Color.white);
                        GUI.EndClip();
                    }
                }
                else ScaledAbout(at.center, Mathf.Lerp(1.7f, 1, EaseOutCubic(land)), () => HText(at, fl.name, fl.size, new Color(1, 1, 1, Mathf.Clamp01(land * 1.6f))));
            }

            // the fighter, leaning out over the panel's top edge
            float pop = calm ? 1 : Mathf.Clamp01((t - 0.26f) / 0.26f), gone = calm ? 1 : 1 - Mathf.Clamp01((t - FloodOut) / 0.1f);
            if (pop > 0 && gone > 0)
            {
                var pic = InLook(f, id, HubPortrait(id));
                var (fx, top, chin) = FloodFace(id);
                float over = wide ? 54 : 30, tall = p.height + over;
                float size = Mathf.Max(Mathf.Min(tall / (chin - top), wide ? 275 : 205), tall / (1 - top) + 2); // (down to their chin, and never past the picture's foot)
                float s = size * Mathf.Lerp(0.8f, 1, EaseOutBack(pop)) * (calm ? 1 : 1 + 0.025f * Mathf.Clamp01((t - 0.5f) / 1.9f));
                float cx = p.x + (wide ? 238 : 108), foot = p.yMax - 3;
                var r = new Rect(cx - fx * s, p.y - over - top * s + (1 - EaseOutCubic(pop)) * 40, s, s);
                float fade0 = p.x + (wide ? 325 : 168), fade1 = p.x + (wide ? 378 : 198), a = Mathf.Clamp01(pop * 3) * gone;
                Part(r, pic, A(Color.white, a), Rect.MinMaxRect(p.x + 4, r.y, fade0, foot));
                for (int k = 0; k < FloodSteps; k++)
                    Part(r, pic, A(Color.white, a * (1 - (k + 0.5f) / FloodSteps)), Rect.MinMaxRect(Mathf.Lerp(fade0, fade1, k / (float)FloodSteps), r.y, Mathf.Lerp(fade0, fade1, (k + 1f) / FloodSteps), foot));
            }

            // the line round the panel, breathing
            var line = new Rect(p.x - FloodPad, p.y - FloodPad, p.width + FloodPad * 2, p.height + FloodPad * 2);
            HTex(line, V5("flood-line-" + kind), A(Color.Lerp(col, Color.white, 0.15f), sweep * (calm ? 0.9f : 0.82f + 0.18f * Mathf.Sin(t * 6))));

            if (!calm)
            {
                // the light's front, white-hot at its edge (Reduce Flashes: in their colour)
                float hot = game.reducedFlashes ? 0.5f : 1;
                if (sweep > 0.01f && sweep < 0.99f)
                    Skewed(inner, lean, () =>
                    {
                        Part(new Rect(edge, inner.y, 120, inner.height), white, A(pale, 0.2f * hot), inner);
                        Part(new Rect(edge, inner.y, 60, inner.height), white, A(pale, 0.45f * hot), inner);
                        Part(new Rect(edge - 2, inner.y, 24, inner.height), white, game.reducedFlashes ? pale : Color.white, inner);
                    });
                // the bars bursting: gold to white, thrown open, slivers of them flying
                float burst = Mathf.Clamp01(t / 0.26f), left = 1 - burst;
                if (left > 0)
                {
                    float w = (bars.width - 14) / 3;
                    for (int k = 0; k < 3; k++)
                    {
                        var c = new Rect(bars.x + k * (w + 7), bars.y, w, bars.height);
                        Slant(Grow(c, 4 + 18 * EaseOutCubic(burst)), SegLean, A(HudGold, 0.35f * left * hot));
                        Slant(Grow(c, 6 * burst), SegLean, A(Color.Lerp(HudGold, Color.white, burst * hot), left * left));
                    }
                    for (int k = 0; k < 14; k++)
                    {
                        float ang = Hash(k, 41) * Mathf.PI * 2, far = (30 + 80 * Hash(k, 42)) * EaseOutCubic(burst);
                        var c = new Vector2(bars.x + bars.width * Hash(k, 43) + Mathf.Cos(ang) * far, bars.center.y + Mathf.Sin(ang) * far * 0.6f);
                        Slant(new Rect(c.x - 9 * left, c.y - 3 * left, 18 * left, 6 * left), SegLean, A(Color.Lerp(HudGold, Color.white, 0.5f), left));
                    }
                }
            }
            GUI.color = keep;
        }
    }
}
