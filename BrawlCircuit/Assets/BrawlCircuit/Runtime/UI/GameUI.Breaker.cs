// =============================================================================
// GameUI.Breaker.cs - what the GAME RULES add to the match screen:
//   * the Surge Meter: a ring of lights round each fighter's badge, lit as it fills; full, every light runs through the
//     colours and the ring pulses (the fighter glows the same: FighterView.Surge.cs), faster in its last 3 seconds;
//   * the clock (a time limit): top middle, minutes:seconds and hundredths, red and pulsing in the last 10 seconds;
//     SUDDEN DEATH there once it's begun, and over its 3-2-1;
//   * a time battle's score: each fighter's KOs in place of their stocks;
//   * the Circuit Breaker's cinematic (Sim/Engine/Surge.cs), over the whole screen while the match holds still. A fighter
//     with their own (Sim/Engine/Breaker.cs) gets its call-out (portrait, name, the breaker's name) and, for a cutscene, the
//     letterbox over its camera (BreakerScene) with the slow motion before it. Everyone else's is the placeholder: their
//     call-out (CIRCUIT BREAKER!), then a cut to a nuclear blast over a city skyline (flash, fireball, shockwave, the mushroom
//     cloud rising and cooling, debris), whiting out as the blast lands. Drawn from the sim's breakerFrame, so it holds with
//     the pause and is the same every time.
// =============================================================================
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const int RingLights = 28;
        static Texture2D puffTex, ringTex, skyHot, skyCold;
        GUIStyle clockStyle, clockCents, sdStyle, sdBig, breakerCaption, koScoreStyle;
        float breakerFlashAt = -1;  // when the last Circuit Breaker ended (its white-out fades off the game)
        bool breakerWas;

        static Color Rainbow(float t, float s = 0.85f) => Color.HSVToRGB(Mathf.Repeat(t, 1), s, 1);

        // --- The Surge Meter round a badge (centre c) ------------------------------------------------------------------
        void DrawSurgeRing(Vector2 c, Fighter f)
        {
            float t = Time.unscaledTime;
            bool ready = f.surge >= 100 - 1e-6;
            if (ready)
            {
                float beat = 5;
                float p = 0.5f + 0.5f * Mathf.Sin(t * beat);
                var glow = Rainbow(t * 0.5f);
                Circle(c, 58 + 4 * p, new Color(glow.r, glow.g, glow.b, 0.18f + 0.18f * p));
                Circle(c, 53, new Color(glow.r, glow.g, glow.b, 0.25f + 0.2f * p));
            }
            float lit = (float)(f.surge / 100 * RingLights);
            for (int k = 0; k < RingLights; k++)
            {
                float a = -Mathf.PI / 2 + k * Mathf.PI * 2 / RingLights; // from the top, clockwise
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 51;
                float on = Mathf.Clamp01(lit - k);
                Circle(at, 3.4f, new Color(Ink.r, Ink.g, Ink.b, 0.9f));
                var col = ready ? Rainbow(k / (float)RingLights - t * 0.7f) : Color.Lerp(new Color(0.16f, 0.2f, 0.32f), Neon, on);
                Circle(at, 2.5f, col);
                if (ready || on >= 1) Circle(at + new Vector2(-0.7f, -0.7f), 1f, new Color(1, 1, 1, 0.7f));
            }
        }

        // A time battle's score in place of the stocks: their KOs (an M&M's pair together).
        void DrawKoScore(Vector2 at, Fighter f, Color pc)
        {
            koScoreStyle ??= new GUIStyle(h2) { fontSize = 16, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
            int kos = f.stats.kos;
            var w = game.world;
            if (f.duoMate >= 0 && w != null && f.duoMate < w.fighters.Count) kos += w.fighters[f.duoMate].stats.kos;
            OutlinedText(new Rect(at.x, at.y, 120, 20), kos + (kos == 1 ? " KO" : " KOs"), koScoreStyle, Color.Lerp(pc, Color.white, 0.35f), 1.5f);
        }

        // --- The clock ------------------------------------------------------------------------------------------------
        void DrawClock(SimWorld w, float sw)
        {
            if (w.suddenDeath)
            {
                if (w.phase != "playing") return; // (its countdown has the big title)
                sdStyle ??= new GUIStyle(title) { fontSize = 26, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
                OutlinedText(new Rect(sw / 2 - 200, 12, 400, 40), "SUDDEN DEATH", sdStyle, new Color(1f, 0.3f, 0.25f), 2);
                return;
            }
            if (w.timeLeft < 0) return; // (no time limit)
            clockStyle ??= new GUIStyle(pct) { fontSize = 46, alignment = TextAnchor.UpperRight, clipping = TextClipping.Overflow };
            clockCents ??= new GUIStyle(pct) { fontSize = 24, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            int frames = Mathf.Max(0, w.timeLeft);
            int secs = frames / 60, cents = frames % 60 * 100 / 60;
            bool last = secs < 10 && w.phase == "playing";
            var col = last ? new Color(1f, 0.32f, 0.26f) : secs < 60 ? new Color(1f, 0.9f, 0.4f) : Color.white;
            float k = last ? 1 + 0.12f * Mathf.Pow(1 - cents / 100f, 3) : 1; // (a beat on each second)
            var c = new Vector2(sw / 2, 34);
            ScaledAbout(c, k, () =>
            {
                var dark = new Color(col.r * 0.6f, col.g * 0.6f, col.b * 0.6f);
                GradientText(new Rect(c.x - 160, 6, 160, 60), (secs / 60) + ":" + (secs % 60).ToString("00"), clockStyle, Color.Lerp(col, Color.white, 0.4f), dark, Ink, 3f);
                GradientText(new Rect(c.x + 2, 24, 60, 34), "." + cents.ToString("00"), clockCents, Color.Lerp(col, Color.white, 0.4f), dark, Ink, 2f);
            });
        }

        // SUDDEN DEATH over its 3-2-1.
        void DrawSuddenDeathTitle(float w, float h, int age)
        {
            sdBig ??= new GUIStyle(banner) { fontSize = 84, clipping = TextClipping.Overflow, wordWrap = false };
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / 10f));
            if (Callout("sudden-death", w / 2, h * 0.2f, w * 0.5f, Mathf.Lerp(1.5f, 1f, k))) return;
            ScaledAbout(new Vector2(w / 2, h * 0.2f), Mathf.Lerp(1.5f, 1f, k), () =>
                GradientText(new Rect(0, h * 0.2f - 60, w, 120), "SUDDEN DEATH", sdBig, new Color(1f, 0.6f, 0.5f), new Color(0.75f, 0.06f, 0.08f), Color.white, 7f, Ink, 4f));
        }

        // --- The Circuit Breaker's cinematic ---------------------------------------------------------------------------
        const int CallFrames = 40;   // the call-out, then the cut to the blast
        const int WhiteFrames = 18;  // ...whiting out at the end, as the blast lands

        static Texture2D PuffTex()
        {
            if (puffTex != null) return puffTex;
            const int n = 96;
            puffTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v);
                    // a soft ball with a cloudy edge, lit from above (brighter toward its top)
                    float edge = 0.78f + 0.22f * Mathf.PerlinNoise(x * 0.09f + 3, y * 0.09f + 7);
                    float a = Mathf.Clamp01((edge - d) / 0.3f);
                    float lightK = Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(0.5f + v * 0.6f)) * (0.88f + 0.12f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f));
                    px[y * n + x] = new Color(lightK, lightK, lightK, a * a * (3 - 2 * a));
                }
            puffTex.SetPixels(px);
            puffTex.Apply();
            return puffTex;
        }

        static Texture2D RingTex()
        {
            if (ringTex != null) return ringTex;
            const int n = 256;
            ringTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1 - Mathf.Abs(d - 0.93f) / 0.07f);
                    px[y * n + x] = new Color(1, 1, 1, a * a);
                }
            ringTex.SetPixels(px);
            ringTex.Apply();
            return ringTex;
        }

        // A sky: a column of colours, top to bottom.
        static Texture2D Sky(params Color[] stops)
        {
            const int n = 64;
            var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < n; i++)
            {
                float k = (n - 1 - i) / (float)(n - 1) * (stops.Length - 1); // (texture rows go up: row n-1 is the top)
                int a = Mathf.Min((int)k, stops.Length - 2);
                t.SetPixel(0, i, Color.Lerp(stops[a], stops[a + 1], k - a));
            }
            t.Apply();
            return t;
        }

        // How hot the cloud is (1 white-yellow, then yellow, orange, red, brown, 0 smoke).
        static Color Heat(float T)
        {
            T = Mathf.Clamp01(T);
            Color[] ramp =
            {
                new Color(0.16f, 0.14f, 0.15f), new Color(0.36f, 0.17f, 0.1f), new Color(0.86f, 0.27f, 0.06f),
                new Color(1f, 0.56f, 0.12f), new Color(1f, 0.86f, 0.38f), new Color(1f, 0.98f, 0.86f),
            };
            float k = T * (ramp.Length - 1);
            int i = Mathf.Min((int)k, ramp.Length - 2);
            return Color.Lerp(ramp[i], ramp[i + 1], k - i);
        }

        static float Hash(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * 127.1f + salt * 311.7f) * 43758.5453f, 1);

        static void Puff(Vector2 c, float r, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), PuffTex());
            GUI.color = old;
        }

        static void Ring(Vector2 c, float rx, float ry, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - rx, c.y - ry, rx * 2, ry * 2), RingTex());
            GUI.color = old;
        }

        void DrawBreaker(SimWorld world, float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            int f = world.breakerFrame, total = (int)Mech.BREAKER_FRAMES;
            var who = world.fighters[world.breakerBy];
            // a fighter's own: its call-out (the breaker's name), fading off as play goes on
            if (world.breakerScene == "call")
            {
                var spec = GameData.Character(who).breaker;
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((world.breakerFrames - f) / 6f));
                DrawBreakerCall(who, f, w, h, world.breakerMate >= 0 ? "Team Ultimate" : spec?.name, world.breakerMate >= 0 ? world.fighters[world.breakerMate] : null);
                GUI.color = old;
                return;
            }
            // ...or its cutscene: its own camera has the screen (BreakerScene); over it the letterbox, a cut in from black, the
            // scene's TV static, a white flash out as it ends
            if (world.breakerScene != null)
            {
                if (game.breakerScene?.def?.bodyCam != null) { DrawBodyCam(world, f, w, h); return; } // (Kaiser's: GameUI.BodyCam.cs)
                Letterbox(w, h, 1);
                if (f < 8) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 1 - f / 8f), false);
                float st = game.breakerScene?.Static(f / 60f) ?? 0;
                if (st > 0) DrawStatic(w, h, st);
                // the scene's banners: a line called out across the bottom bar ("Captain Jack Sparrow", "SKADOOSH!", Ralph's
                // GAME OVER), in its colour, punching in and fading
                var seq = game.breakerScene?.Seq;
                if (seq != null && seq.banners.Count > 0)
                    vicBanner ??= new GUIStyle(selName ?? GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
                if (seq != null)
                    foreach (var (text, bt, dur, col) in seq.banners)
                    {
                        float u = Mathf.Clamp01((f / 60f - bt) / Mathf.Max(0.01f, dur));
                        float a = Mathf.Min(1, Mathf.Min(u * 10, (1 - u) * 6));
                        float pop = 1 + 0.25f * Mathf.Clamp01(1 - u * 8);
                        var r = new Rect(w * 0.5f - w * 0.4f * pop, h * 0.8f - 40 * pop, w * 0.8f * pop, 80 * pop);
                        var old = GUI.color;
                        GUI.color = new Color(1, 1, 1, a);
                        LeanText(r, text, vicBanner, col, 2f);
                        GUI.color = old;
                    }
                // the one caught's damage card, climbing (the crewmate's: out in space)
                if (game.breakerScene != null && game.breakerScene.HudOn(f / 60f) && world.breakerVictim >= 0 && world.breakerVictim < world.fighters.Count)
                    DrawFighterHud(new Rect((w - 282) / 2, h - 112 - h * 0.11f, 282, 100), world.breakerVictim, world.fighters[world.breakerVictim]);
                // the end: a giant white flash (the last blow's), held white for its last few frames, then the match
                int fl = world.breakerFrames - f;
                if (fl < 18) WhiteOut(w, h, 1 - (fl - 4) / 14f);
                return;
            }
            if (f < CallFrames) DrawBreakerBuild(f, w, h); // (no banner: the screen dims, streaks racing, into the cut)
            else DrawBlast((f - CallFrames) / 60f, w, h, who);
            // the white-out: into the cut, and at the end as the blast lands
            float white = f >= CallFrames - 6 && f < CallFrames ? (f - (CallFrames - 6)) / 6f : f >= total - WhiteFrames ? (f - (total - WhiteFrames)) / (float)WhiteFrames : 0;
            WhiteOut(w, h, white * white);
        }

        // The whole screen going to white over a cut: a soft, cool off-white, not full white. Reduce Flashes: to dark instead.
        void WhiteOut(float w, float h, float a)
        {
            if (a <= 0) return;
            var c = game.reducedFlashes ? new Color(0.03f, 0.05f, 0.1f) : new Color(0.80f, 0.86f, 0.94f);
            Fill(new Rect(-40, -40, w + 80, h + 80), new Color(c.r, c.g, c.b, Mathf.Clamp01(a)), false);
        }

        // After a Circuit Breaker's blast or cutscene (not a call-out): the white fading off the game (GameUI.DrawMatch calls this
        // every frame). A catch's slow motion before its cutscene: the letterbox closing in.
        void BreakerAfterglow(SimWorld world, float w, float h)
        {
            bool on = world.breakerBy >= 0 && world.breakerScene != "call" && BreakerScenes.For(world.breakerScene)?.bodyCam == null; // (footage cuts straight back)
            if (breakerWas && !on) breakerFlashAt = Time.unscaledTime;
            breakerWas = on;
            if (world.slowTicks > 0 && world.breakerBy < 0)
            {
                slowAt = slowAt < 0 ? Time.unscaledTime : slowAt;
                Letterbox(w, h, Mathf.SmoothStep(0, 1, (Time.unscaledTime - slowAt) / 0.35f));
            }
            else slowAt = -1;
            if (on || breakerFlashAt < 0) return;
            float k = 1 - (Time.unscaledTime - breakerFlashAt) / 0.45f;
            if (k <= 0) { breakerFlashAt = -1; return; }
            WhiteOut(w, h, k * k);
        }

        float slowAt = -1; // (when the slow motion began: the letterbox eases in)

        // Black bars top and bottom (k: how far in, 0-1): the slow motion into a cutscene, and the cutscene.
        void Letterbox(float w, float h, float k)
        {
            float bar = h * 0.11f * k;
            Fill(new Rect(0, 0, w, bar), Color.black, false);
            Fill(new Rect(0, h - bar, w, bar), Color.black, false);
        }

        static Texture2D staticTex;
        // TV static over the screen (Freddy's jumpscare cutting out): grey snow, new every frame, scrolling bands.
        void DrawStatic(float w, float h, float k)
        {
            const int n = 160;
            if (staticTex == null) staticTex = new Texture2D(n, n / 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[n * n / 2];
            for (int i = 0; i < px.Length; i++)
            {
                byte g = (byte)Random.Range(30, 230);
                px[i] = new Color32(g, g, g, 255);
            }
            staticTex.SetPixels32(px);
            staticTex.Apply();
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, k);
            GUI.DrawTexture(new Rect(0, 0, w, h), staticTex, ScaleMode.StretchToFill);
            GUI.color = old;
            float band = Mathf.Repeat(Time.unscaledTime * 0.7f, 1) * h;
            Fill(new Rect(0, band, w, h * 0.05f), new Color(1, 1, 1, 0.12f * k), false);
        }

        // The placeholder's first frames, before the cut to its blast: the stage dims, rainbow streaks race across it.
        void DrawBreakerBuild(int f, float w, float h)
        {
            float t = f / 60f;
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f * Mathf.Clamp01(f / 6f)), false);
            for (int i = 0; i < 14; i++)
            {
                float y = h * (0.15f + 0.7f * Hash(i, 1));
                float x = Mathf.Repeat(Hash(i, 2) * w * 2 + t * w * (2.5f + Hash(i, 3) * 2), w * 2) - w * 0.5f;
                var sc = Rainbow(Hash(i, 4) + t);
                Fill(new Rect(x, y, 160 + Hash(i, 5) * 280, 3 + Hash(i, 6) * 4), new Color(sc.r, sc.g, sc.b, 0.75f), false);
            }
        }

        // An ultimate's call-out (Mech.BREAKER_CALL_FRAMES: the match holds still, the camera rushes in on them, GameLoop.CloseUp):
        // a flash, the picture's edges closing in, lines racing outward from the fighter, and the ultimate's name slamming onto
        // a band in their colour, a head shot at its end. Reduced motion: the band and the name alone, without the lines or the slam.
        Texture2D[] rays;

        // Lines racing in from the edges toward a clear middle (white, their strength in the alpha).
        static Texture2D RayTex(int seed)
        {
            const int n = 512;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy) * 2;
                    float at = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2) + 0.5f) * 150;
                    int i = Mathf.FloorToInt(at) % 150;
                    float across = Mathf.Abs(at - Mathf.Floor(at) - 0.5f) * 2, from = 0.52f + 0.4f * Hash(i, seed), wide = 0.25f + 0.65f * Hash(i, seed + 1);
                    float a = Hash(i, seed + 2) < 0.45f ? 0 : Mathf.Clamp01((r - from) / 0.35f) * Mathf.Clamp01((wide * Mathf.Clamp01((r - from) * 2.4f) - across) * 5);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        void DrawBreakerCall(Fighter who, int f, float w, float h, string own = null, Fighter mate = null)
        {
            bool calm = game.reducedMotion;
            var pc = game.world.teams ? TeamColor(who.team) : PortColor(who.player);
            float left = Mathf.Clamp01((game.world.breakerFrames - f) / 6f), k = calm ? 1 : EaseOutCubic(Mathf.Clamp01(f / 7f));
            // the edges close in
            float bar = h * 0.09f * k * left;
            var dark = new Color(0.01f, 0.03f, 0.08f, 0.94f);
            Fill(new Rect(0, 0, w, bar), dark, false);
            Fill(new Rect(0, h - bar, w, bar), dark, false);
            if (!calm)
            {
                rays ??= new[] { RayTex(3), RayTex(31), RayTex(57) };
                float wide = 1.22f * (1.15f - 0.15f * k), side = w * wide; // (as wide as the picture: its clear middle on the fighter)
                var mid = new Rect((w - side) / 2, h * (0.44f - wide / 2), side, h * wide);
                HTex(mid, rays[f / 3 % 3], new Color(0.01f, 0.03f, 0.08f, 0.75f * k * left));
                HTex(Grow(mid, side * 0.04f), rays[(f / 3 + 1) % 3], Color.Lerp(pc, Color.white, 0.55f) * new Color(1, 1, 1, 0.55f * k * left));
            }
            // the band, and on it the name
            float cy = h * 0.735f, bh = h * 0.135f, slide = (1 - k) * -w;
            var band = new Rect(-w * 0.1f + slide, cy - bh / 2, w * 1.2f, bh);
            Slant(new Rect(band.x, band.y - h * 0.011f, band.width, bh + h * 0.022f), CardLean, pc);
            Slant(band, CardLean, HNavy);
            var pic = InLook(who, who.baseChar ?? who.charId, HubPortrait(who.baseChar ?? who.charId)); // (in the colours they're wearing)
            float ps = h * 0.27f, pk = calm ? 1 : EaseOutBack(Mathf.Clamp01((f - 3) / 9f));
            if (pic != null) HTex(new Rect(Mathf.Lerp(-ps, w * 0.07f, pk), cy + bh / 2 - ps, ps, ps), pic, Color.white, ScaleMode.ScaleToFit);
            // (a team's: the other of them at the far end, looking back in)
            var other = mate != null ? InLook(mate, mate.baseChar ?? mate.charId, HubPortrait(mate.baseChar ?? mate.charId)) : null;
            if (other != null) GUI.DrawTextureWithTexCoords(new Rect(Mathf.Lerp(w, w * 0.93f - ps, pk), cy + bh / 2 - ps, ps, ps), other, new Rect(1, 0, -1, 1));
            float nk = calm ? 1 : Mathf.Clamp01((f - 6) / 6f);
            if (nk <= 0) return;
            float drift = calm ? 0 : (f - 12) * w * 0.0004f;
            var name = new Rect(w * 0.07f + ps + w * 0.015f + drift, cy - bh * 0.46f, w * 0.88f - ps * (mate != null ? 2 : 1) - w * 0.07f, bh * 0.92f);
            ScaledAbout(new Vector2(name.x + name.width * 0.35f, cy), Mathf.Lerp(2.1f, 1, nk * nk), () =>
                FitText(name, (own ?? "CIRCUIT BREAKER").ToUpperInvariant(), bh * 0.92f, new Color(HGold.r, HGold.g, HGold.b, nk), mate != null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft));
            // it lands: a flash along the band
            float hit = (f - 12) / 9f;
            if (!calm && hit >= 0 && hit < 1) Slant(band, CardLean, new Color(1, 1, 1, 0.7f * (1 - hit) * (1 - hit)));
            if (!calm && f < 5) WhiteOut(w, h, 0.35f * (1 - f / 5f));
        }

        // The blast, s seconds after the cut: the sky, a city skyline, the flash, the fireball rising into a mushroom cloud
        // (its cap rolling and cooling from white-hot to smoke, its stem, the dust skirt racing out along the ground), the
        // shockwave and the condensation ring, debris, the shake.
        void DrawBlast(float s, float w, float h, Fighter who)
        {
            float S = h / 720f;
            skyHot ??= Sky(new Color(0.55f, 0.16f, 0.06f), new Color(0.98f, 0.55f, 0.16f), new Color(1f, 0.9f, 0.62f));
            skyCold ??= Sky(new Color(0.05f, 0.03f, 0.08f), new Color(0.3f, 0.07f, 0.06f), new Color(0.72f, 0.24f, 0.07f));
            var m = GUI.matrix;
            // the shake: hard at the blast, settling
            float shake = 16 * S * Mathf.Exp(-s * 1.6f) + 2 * S;
            var jolt = new Vector2(Mathf.PerlinNoise(s * 31, 1) - 0.5f, Mathf.PerlinNoise(2, s * 29) - 0.5f) * shake * 2;
            GUI.matrix = m * Matrix4x4.Translate(new Vector3(jolt.x, jolt.y, 0));
            var full = new Rect(-40, -40, w + 80, h + 80);
            float bright = Mathf.Exp(-s * 0.85f);
            GUI.DrawTexture(full, skyCold);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, bright);
            GUI.DrawTexture(full, skyHot);
            GUI.color = old;

            float cx = w / 2, ground = h * 0.8f;
            // the glow on the horizon behind everything
            Puff(new Vector2(cx, ground), 520 * S, new Color(1f, 0.55f, 0.15f, 0.55f * (0.35f + 0.65f * bright)));
            // the city: a black skyline (lit at the edges by the blast)
            float bx = -40;
            for (int i = 0; bx < w + 40; i++)
            {
                float bw = (22 + Hash(i, 11) * 46) * S, bh = (24 + Hash(i, 12) * Hash(i, 13) * 120) * S;
                if (Mathf.Abs(bx + bw / 2 - cx) < 70 * S) bh *= 0.35f; // (ground zero: flattened)
                Fill(new Rect(bx, ground - bh, bw, bh + 2), new Color(0.03f, 0.02f, 0.03f), false);
                Fill(new Rect(bx, ground - bh, bw, 2), new Color(1f, 0.6f, 0.25f, 0.5f * bright), false);
                bx += bw + Hash(i, 14) * 6 * S;
            }
            Fill(new Rect(-40, ground, w + 80, h - ground + 40), new Color(0.06f, 0.035f, 0.03f), false);
            Puff(new Vector2(cx, ground + 10 * S), 300 * S, new Color(1f, 0.45f, 0.1f, 0.5f * (0.4f + 0.6f * bright)));

            // the shockwave racing out along the ground, the condensation ring round the cloud
            float shock = s * 1100 * S;
            if (s < 1.4f) Ring(new Vector2(cx, ground), shock, shock * 0.16f, new Color(1f, 0.95f, 0.85f, 0.8f * (1 - s / 1.4f)));
            float R = (90 + 200 * (1 - Mathf.Exp(-s * 1.15f))) * S;                // the cap's size
            float capY = ground - (60 + 340 * (1 - Mathf.Exp(-s * 1.25f))) * S;    // ...and height
            float wilson = Mathf.Clamp01((s - 0.45f) / 0.3f) * Mathf.Clamp01((2.2f - s) / 0.8f);
            if (wilson > 0) Ring(new Vector2(cx, Mathf.Lerp(ground, capY, 0.55f)), R * 1.7f, R * 0.3f, new Color(1, 1, 1, 0.45f * wilson));

            // the dust skirt along the ground
            float spread = (50 + 520 * (1 - Mathf.Exp(-s * 0.95f))) * S;
            for (int i = 0; i < 22; i++)
            {
                float side = i % 2 == 0 ? 1 : -1, k = (i / 2 + Hash(i, 21)) / 11f;
                var at = new Vector2(cx + side * spread * k, ground - (8 + Hash(i, 22) * 26) * S);
                float r = (40 + 50 * (1 - k) + Hash(i, 23) * 24) * S;
                Puff(at, r, Heat(0.62f - s * 0.17f - k * 0.3f) * new Color(1, 1, 1, 0.92f));
            }
            // the stem, from the ground up into the cap
            int stemN = 14;
            for (int i = 0; i < stemN; i++)
            {
                float k = i / (float)(stemN - 1);
                float y = Mathf.Lerp(ground - 10 * S, capY + R * 0.2f, k);
                float x = cx + (Hash(i, 31) - 0.5f) * 24 * S + Mathf.Sin(s * 2 + i) * 4 * S;
                float r = R * (0.26f + 0.22f * (1 - k) * (1 - k)) * (0.85f + 0.3f * Hash(i, 32));
                Puff(new Vector2(x, y), r, Heat(0.95f - s * 0.25f - k * 0.12f));
            }
            // the fireball, the first moments
            float fb = 160 * S * (1 - Mathf.Exp(-s * 7)) * Mathf.Clamp01(1.4f - s * 0.5f);
            if (fb > 1) Puff(new Vector2(cx, Mathf.Lerp(ground - 40 * S, capY, Mathf.Clamp01(s * 0.8f))), fb, Heat(1.2f - s * 0.4f));
            // the cap: a dome over a flat underside, its puffs rolling round (up the outside, in over the top, down the middle)
            int capN = 54;
            for (int i = 0; i < capN; i++)
            {
                float a = i / (float)capN * Mathf.PI * 2 + s * 0.55f * (Hash(i, 41) < 0.5f ? 1 : -1) * 0.4f;
                bool inner = i % 3 == 0;
                float rr = inner ? 0.45f * Hash(i, 42) : 0.8f + 0.25f * Hash(i, 43);
                float up = -Mathf.Sin(a);
                float x = cx + Mathf.Cos(a) * R * rr;
                float y = capY - up * R * (up > 0 ? 0.55f : 0.22f) * rr - (inner ? R * 0.08f : 0);
                float r = R * (0.3f + 0.16f * Hash(i, 44));
                float edge = Mathf.Clamp01(rr);
                float T = 1.18f - s * 0.31f - edge * 0.3f + (up < 0 ? 0.1f : 0) + (inner ? 0.12f : 0);
                Puff(new Vector2(x, y), r, Heat(T));
            }
            // the hot heart inside it, glowing through
            Puff(new Vector2(cx, capY + R * 0.05f), R * 0.75f, new Color(1f, 0.62f, 0.2f, 0.45f * Mathf.Clamp01(1.4f - s * 0.35f)));
            // debris thrown up and falling back
            for (int i = 0; i < 26; i++)
            {
                float vx = (Hash(i, 51) - 0.5f) * 900 * S, vy = -(250 + Hash(i, 52) * 520) * S;
                float tt = s * (0.8f + 0.4f * Hash(i, 53));
                var at = new Vector2(cx + vx * tt, ground + vy * tt + 420 * S * tt * tt);
                if (at.y > ground + 4) continue;
                Circle(at, (1.5f + Hash(i, 54) * 2.5f) * S, Heat(0.9f - s * 0.25f));
            }
            // the heat over it all, the flash at the cut
            Fill(full, new Color(1f, 0.5f, 0.15f, 0.14f * bright), false);
            WhiteOut(w, h, Mathf.Exp(-s * 6));
            GUI.matrix = m;

            // who did it, small in the corner
            breakerCaption ??= new GUIStyle(title) { fontSize = 22, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
            var def = GameData.Character(who.baseChar ?? who.charId);
            float cap = Mathf.Clamp01(s / 0.4f);
            OutlinedText(new Rect(28, h - 64, 600, 36), "P" + (who.player + 1) + "  " + def.name.ToUpper() + "  ·  CIRCUIT BREAKER", breakerCaption,
                         new Color(1, 1, 1, cap), 1.5f, new Color(Ink.r, Ink.g, Ink.b, cap));
        }
    }
}
