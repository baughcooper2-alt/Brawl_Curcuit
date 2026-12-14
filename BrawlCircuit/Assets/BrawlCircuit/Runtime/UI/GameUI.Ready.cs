// =============================================================================
// GameUI.Ready.cs - the fighter select's READY TO FIGHT! banner. It comes up once every player's chip is down on a
// fighter: it rockets in from the left across the middle of the character grid (overshooting, springing back with a
// shake, red motion streaks round it) and holds there, the grid dimmed but showing behind it and the players' panels
// below it in full view. A jagged red-and-black banner, short on the left and tall on the right, its huge leaning
// letters growing with it, outlined in black, silvery, with a white glint running over them.
//   * A or + (Space, J, Enter; a click on the banner) starts the match: the banner swipes off to the right, a blue
//     streak bursts in from the left edge behind it and the screen goes black (GameLoop's start fade).
//   * B (K, Backspace, Esc; a right-click anywhere) takes your chip back into your hand, which puts it away.
// Drawn straight with GL by the BrawlCircuit/ReadyBanner shader: the banner (pass 0, worked out per pixel), then the
// letters (pass 1: the font's glyphs as quads, each corner placed on the taper).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const string ReadyWords = "READY TO FIGHT!";
        const float BannerIn = 0.13f;                                          // the rocket in, to its overshoot (s)
        const float WordsNarrow = 0.86f, WordsLean = 0.24f, WordsFill = 0.6f; // condensed, leaning, cap height / banner height
        static readonly Color BannerInk = new Color(0.03f, 0.01f, 0.02f);     // the letters' outline

        float readyAt = -1;     // when the banner came up (-1: it's down)
        bool readyDismissed;    // put away (B) with every chip still down: it stays away until a chip moves
        bool readySlammed, bannerLeaving;
        int selectFrame = -9;   // the last frame the select ran (coming back to it brings the banner in again)
        readonly float[] pickedAt = { -9, -9, -9, -9 }; // when each player's chip last landed (their bloom flares)

        // Every player's chip is down on a fighter (no hand carrying one).
        bool AllChipsDown()
        {
            for (int t = 0; t < game.players.Count; t++)
                if (tokenHeldBy[t] >= 0) return false;
            return true;
        }

        // From TickSelect: up when every chip is down (a whoosh, then a thud as it lands), down when one's picked up.
        void TickReady()
        {
            float now = Time.unscaledTime;
            if (!AllChipsDown() || readyDismissed)
            {
                readyAt = -1;
                return;
            }
            if (readyAt < 0)
            {
                readyAt = now;
                readySlammed = false;
                game.PlayUi("combat/launch_whoosh_2", 0.45f);
            }
            if (!readySlammed && now - readyAt >= BannerIn)
            {
                readySlammed = true;
                game.PlayUi("combat/land_thud_2", 0.7f);
            }
        }

        // B with it up: it goes away, every chip where it is and every hand free.
        void DismissReady()
        {
            readyAt = -1;
            readyDismissed = true;
        }

        // --- Where it is --------------------------------------------------------------------------------------------
        // The character grid's top and bottom (UI units, as the select last drew it).
        Vector2 GridBand() => tiles.Length > 0 ? new Vector2(tiles[0].y, tiles[tiles.Length - 1].yMax) : new Vector2(72, 370);

        // The banner at rest, in UI units, across the middle of the character grid: its centre line's y at the screen's left
        // and right edges (x, y) and its half height there (z, w); in between (and beyond, along it) a straight line. Its
        // ends are just off screen.
        Vector4 BannerGeo(float h)
        {
            var grid = GridBand();
            float mid = (grid.x + grid.y) / 2;
            return new Vector4(mid + 0.025f * h, mid - 0.025f * h, 0.075f * h, 0.15f * h);
        }

        static float BannerLeftEnd(float w) => -0.05f * w - 30;
        static float BannerRightEnd(float w) => w + 60;
        static float BannerMid(Vector4 g, float x, float w) => Mathf.LerpUnclamped(g.x, g.y, x / w);
        static float BannerHalf(Vector4 g, float x, float w) => Mathf.Max(10, Mathf.LerpUnclamped(g.z, g.w, x / w));

        bool InBanner(Vector2 p, float w, float h)
        {
            var g = BannerGeo(h);
            return Mathf.Abs(p.y - BannerMid(g, p.x, w)) <= BannerHalf(g, p.x, w);
        }

        // Its shift from rest (UI units) and how hard it's moving (its motion streaks, 0..1), `since` seconds after it
        // came up: rocketing in from the left to an overshoot, springing back with a shake. Leaving (`going` seconds after
        // the start was pressed, else -1): a short pull back, then away to the right, faster and faster.
        static (Vector2 at, float motion) BannerMotion(float since, float going, float w)
        {
            if (going >= 0)
            {
                if (going < 0.06f) return (new Vector2(-18 * Mathf.Sin(going / 0.06f * Mathf.PI * 0.5f), 0), 0.3f);
                float u = (going - 0.06f) / 0.26f;
                return (new Vector2(-18 + 1.4f * w * Mathf.Pow(Mathf.Min(u, 1.2f), 2.2f), 0), Mathf.Clamp01(u * 3));
            }
            if (since < BannerIn)
            {
                float u = since / BannerIn, e = 1 - (1 - u) * (1 - u) * (1 - u);
                return (new Vector2(Mathf.LerpUnclamped(-1.15f * w, 0.04f * w, e), 0), 1);
            }
            float s = since - BannerIn, shake = Mathf.Exp(-s / 0.08f);
            float x = 0.04f * w * Mathf.Exp(-s / 0.07f) * Mathf.Cos(s * Mathf.PI * 2 / 0.22f);
            return (new Vector2(x + 3 * shake * Mathf.Sin(s * 130), 7 * shake * Mathf.Sin(s * 95)), shake);
        }

        // --- Drawing ------------------------------------------------------------------------------------------------
        static Material bannerMat;
        static TextGenerator wordsGen;
        const int WordsMax = 24;                                                 // (the longest banner words)
        static readonly Vector2[] wordsAt = new Vector2[WordsMax * 4];           // each glyph corner on the screen (UI units)
        static readonly float[] wordsCap = new float[WordsMax * 4];              // the letters' cap height there
        static float wordsMinX, wordsWidth, wordsTop, wordsCapH;                // the generated words' bounds (font pixels)

        // The banner over the character grid (the grid dimmed behind it, its buttons under it), and on the way into the
        // match its swipe out, the blue streak and the dark. Repaint only.
        void DrawReadyBanner(float w, float h)
        {
            float going = game.StartingFor;
            if ((readyAt < 0 && going < 0) || Event.current.type != EventType.Repaint) return;
            float since = readyAt >= 0 ? Time.unscaledTime - readyAt : 1;
            // the grid dims behind it (still showing; the players' panels below it don't), then everything goes nearly black
            // as the match starts
            float dim = 0.42f * Mathf.Clamp01(since / 0.12f), band = GridBand().y + 8;
            Fill(new Rect(0, 0, w, band), new Color(0, 0, 0, dim), false);
            for (int i = 1; i <= 4; i++) Fill(new Rect(0, band + (i - 1) * 5, w, 5), new Color(0, 0, 0, dim * (1 - i / 5f)), false);
            if (going >= 0) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.92f * Mathf.SmoothStep(0, 1, going / 0.45f)), false);
            var geo = BannerGeo(h);
            if (!DrawBanner(ReadyWords, geo, since, going, w, h)) return;
            if (going < 0 && since > 0.3f) // its buttons, under its right end
            {
                float x = w * 0.8f;
                Hints(BannerMid(geo, x, w) + BannerHalf(geo, x, w) + 30, x, ("A", "Fight!"), ("B", "Back"));
            }
        }

        // The match's GAME!, as in Smash Ultimate: just the word, huge and leaning across the middle of the screen, yellow
        // fading to green, a thick black outline and a white one round that; it slams in from bigger, `since` seconds after
        // the match ended.
        static GUIStyle gameWord;
        // word: GAME!, or TIME! when the clock ended it
        void DrawGameBanner(float w, float h, float since, string word = "GAME!")
        {
            gameWord ??= new GUIStyle(banner) { fontSize = 250, clipping = TextClipping.Overflow, wordWrap = false };
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(since / 0.14f)), cy = h * 0.4f;
            if (Callout(word == "TIME!" ? "time" : "game", w / 2, cy, w * 0.7f, Mathf.Lerp(1.4f, 1f, k))) return;
            ScaledAbout(new Vector2(w / 2, cy), Mathf.Lerp(1.4f, 1f, k), () => Leaning(cy, 0.2f, () =>
                GradientText(new Rect(-w * 0.1f, cy - 160, w * 1.2f, 320), word, gameWord, new Color(1f, 0.98f, 0.42f),
                             new Color(0.3f, 0.74f, 0.12f), Color.white, 17f, Ink, 10f)));
        }

        // The banner (at rest at `geo`: BannerGeo) and its words, moving as BannerMotion says. False: no shader.
        bool DrawBanner(string words, Vector4 geo, float since, float going, float w, float h)
        {
            if (bannerMat == null)
            {
                var sh = Shader.Find("BrawlCircuit/ReadyBanner");
                if (sh == null) return false;
                bannerMat = new Material(sh);
            }
            var (at, motion) = BannerMotion(since, going, w);
            float streak = going < 0 ? 0 : Mathf.SmoothStep(0, 1, (going - 0.06f) / 0.1f) * (1 - Mathf.SmoothStep(0, 1, (going - 0.5f) / 0.2f));
            float s = UnityEngine.Screen.height / h;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, UnityEngine.Screen.width, UnityEngine.Screen.height, 0); // pixels, y down: UI units * s
            bannerMat.SetVector("_Geo", geo);
            bannerMat.SetVector("_Size", new Vector4(w, h, BannerLeftEnd(w), BannerRightEnd(w)));
            bannerMat.SetVector("_Anim", new Vector4(at.x, at.y, motion, streak));
            bannerMat.SetFloat("_T", Mathf.Repeat(Time.unscaledTime, 600));
            bannerMat.SetPass(0);
            // (the shader runs over its band only: wider while it moves, for the streaks)
            float reach = motion > 0.01f || streak > 0 ? 2.4f : 1.3f;
            float top = Mathf.Max(0, Mathf.Min(geo.x - reach * geo.z, geo.y - reach * geo.w) - 40);
            float bottom = Mathf.Min(h, Mathf.Max(geo.x + reach * geo.z, geo.y + reach * geo.w) + 40);
            GL.Begin(GL.QUADS);
            BannerVertex(0, top, s);
            BannerVertex(w, top, s);
            BannerVertex(w, bottom, s);
            BannerVertex(0, bottom, s);
            GL.End();
            bool sheetWords = words == ReadyWords && Kit("callouts/ready-to-fight-sheet.png") != null; // (drawn after: GameUI.Motion.cs)
            if (!sheetWords) DrawWords(words, geo, at, w, s, since);
            GL.PopMatrix();
            if (sheetWords)
            {
                float cx = 0.53f * w, half = BannerHalf(geo, cx, w);
                float deg = Mathf.Atan2(geo.y - geo.x, w) * Mathf.Rad2Deg;
                ReadySheetWords(since, going, cx + at.x, BannerMid(geo, cx, w) + at.y, 1.5f * half, 0.86f * w, deg);
            }
            return true;
        }

        static void BannerVertex(float x, float y, float s)
        {
            GL.TexCoord2(x, y); // (the shader works in UI units)
            GL.Vertex3(x * s, y * s, 0);
        }

        // The letters, on the banner at rest shifted by `at`: from about a tenth of the way in to near the right edge,
        // each corner of each glyph scaled by the banner's height where it lands (so they grow with it, their cap height
        // WordsFill of its height), condensed and leaning. A drop shadow, a black outline all round, then the silvery
        // face with its glint (a sweep every 2.6 s, the first as the banner settles).
        void DrawWords(string words, Vector4 geo, Vector2 at, float w, float s, float since)
        {
            var font = LookFont != null ? LookFont : GUI.skin.font;
            if (font == null) return;
            // the font's glyphs at about the size they're shown at the big end (cap height ~0.7 of the size)
            int size = Mathf.Clamp(Mathf.RoundToInt(WordsFill * 2 * BannerHalf(geo, 0.94f * w, w) * s / 0.7f / 8) * 8, 16, 256);
            if (font.dynamic) font.RequestCharactersInTexture(words, size, FontStyle.Normal);
            wordsGen ??= new TextGenerator(WordsMax);
            wordsGen.Invalidate(); // (the font's texture may have been rebuilt since last time)
            var set = new TextGenerationSettings
            {
                font = font, fontSize = font.dynamic ? size : 0, fontStyle = FontStyle.Normal, color = Color.white, lineSpacing = 1,
                scaleFactor = 1, richText = false, textAnchor = TextAnchor.MiddleLeft, pivot = new Vector2(0, 0.5f),
                generationExtents = new Vector2(4096, 1024), horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true,
            };
            if (!wordsGen.Populate(words, set) || font.material == null || font.material.mainTexture == null) return;
            var verts = wordsGen.verts;
            int nv = Mathf.Min(verts.Count, wordsAt.Length) / 4 * 4;
            float minX = float.MaxValue, maxX = float.MinValue, topY = float.MinValue, bottomY = float.MaxValue;
            for (int q = 0; q < nv; q += 4)
            {
                if (Blank(verts, q)) continue;
                for (int j = q; j < q + 4; j++)
                {
                    var p = verts[j].position;
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                    topY = Mathf.Max(topY, p.y);
                    bottomY = Mathf.Min(bottomY, p.y);
                }
            }
            float width = maxX - minX, capH = topY - bottomY;
            if (width <= 0 || capH <= 0) return;
            wordsMinX = minX;
            wordsWidth = width;
            wordsTop = topY;
            wordsCapH = capH;

            // The span they run along (narrowed if they'd be too tall for the banner), how much they grow along it (r: the
            // banner's height at their end over their start) and their scale at the start (kL). Their scale grows in step
            // with the banner's height: k(u) = kL r^u along them (u: 0..1), which puts the start of each bit of them at
            // xl + narrow * width * kL (r^u - 1) / ln r.
            float xl = 0.08f * w, xr = 0.94f * w, r = 1, kL = 1;
            for (int it = 0; it < 5; it++)
            {
                float hl = BannerHalf(geo, xl, w);
                r = BannerHalf(geo, xr, w) / hl;
                float taper = Mathf.Abs(r - 1) < 1e-4f ? 1 : (r - 1) / Mathf.Log(r);
                float kWide = (xr - xl) / (WordsNarrow * width * taper), kTall = WordsFill * 2 * hl / capH;
                kL = kWide;
                if (kWide <= kTall * 1.01f) break;
                float c = (xl + xr) / 2, half = (xr - xl) / 2 * kTall / kWide;
                xl = c - half;
                xr = c + half;
            }
            float lnr = Mathf.Log(r), midY = (topY + bottomY) / 2;
            for (int i = 0; i < nv; i++)
            {
                var p = verts[i].position;
                float u = (p.x - minX) / width, g = Mathf.Pow(r, u), k = kL * g;
                float x = xl + WordsNarrow * width * kL * (Mathf.Abs(lnr) > 1e-4f ? (g - 1) / lnr : u);
                float below = (midY - p.y) * k;                                      // below the letters' middle (UI units)
                float mid = BannerMid(geo, x, w) - 0.08f * BannerHalf(geo, x, w);   // (a touch above the banner's centre line)
                wordsAt[i] = new Vector2(x - WordsLean * below, mid + below) + at;
                wordsCap[i] = k * capH;
            }

            float glint = since < 0.3f ? -1 : Mathf.Lerp(-0.15f, 1.15f, Mathf.Repeat(since - 0.3f, 2.6f) / 0.55f);
            bannerMat.SetVector("_Glint", new Vector4(glint, glint - 0.07f, 0, 0));
            bannerMat.mainTexture = font.material.mainTexture;
            bannerMat.SetPass(1);
            GL.Begin(GL.QUADS);
            Glyphs(verts, nv, new Vector2(0.06f, 0.09f), new Color(0, 0, 0, 0.55f), 0, s);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6;
                Glyphs(verts, nv, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.07f, BannerInk, 0, s);
            }
            Glyphs(verts, nv, Vector2.zero, Color.white, 1, s);
            GL.End();
        }

        // A glyph quad with nothing in it (a space).
        static bool Blank(IList<UIVertex> verts, int q)
        {
            var a = verts[q].position;
            var c = verts[q + 2].position;
            return Mathf.Abs(c.x - a.x) < 0.01f || Mathf.Abs(c.y - a.y) < 0.01f;
        }

        // One pass over the letters' quads, each corner nudged by `off` (in cap heights where it lands), in `col`; face 1
        // for the letters' face (the shader's metal and glint), 0 for plain `col`.
        static void Glyphs(IList<UIVertex> verts, int nv, Vector2 off, Color col, float face, float s)
        {
            GL.Color(col);
            for (int q = 0; q < nv; q += 4)
            {
                if (Blank(verts, q)) continue;
                for (int j = q; j < q + 4; j++)
                {
                    var v = verts[j];
                    var p = wordsAt[j] + off * wordsCap[j];
                    GL.TexCoord2(v.uv0.x, v.uv0.y);
                    GL.MultiTexCoord3(1, (v.position.x - wordsMinX) / wordsWidth, (wordsTop - v.position.y) / wordsCapH, face);
                    GL.Vertex3(p.x * s, p.y * s, 0);
                }
            }
        }
    }
}
