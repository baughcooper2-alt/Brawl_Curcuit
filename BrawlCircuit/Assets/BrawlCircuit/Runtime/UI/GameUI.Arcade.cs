// =============================================================================
// GameUI.Arcade.cs - GAME MODES' ARCADE and HOME-RUN (their rules: Sim/Modes/ArcadeRun.cs and HomeRun.cs).
//   ARCADE    a page to pick the fighter and the difficulty; then a staircase of the seven stops between the fights, the
//             points of the stop just played counted up over it (a loss: again for half the score, or stop); the champion
//             beaten, the podium, then the fighter's own ending. In the fight: the champion's health across the top.
//   HOME-RUN  the same page with the furthest hits; in the run its own HUD: the ten seconds, the damage, then the metres.
// Best scores and distances are kept in PlayerPrefs, one for each fighter.
// =============================================================================
using System.Collections.Generic;
using System.Globalization;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        string modeFighter;              // who plays the next ARCADE or HOME-RUN
        int arcDifficulty = 1;
        ArcadeRun arc;                   // the climb being made (null: the page)
        float arcAt, arcShownAt = -1;    // when this view of it came up
        bool arcQuit, arcEnding;         // STOP HERE? is up; the ending is
        int arcCounted;                  // lines of the tally heard
        bool arcBest;                    // the score just made is the best with this fighter

        static string ArcKey(string id, int d) => "bc.arcade." + id + "." + d;
        static string HomeRunKey(string id) => "bc.homerun." + id;
        static string Points(int p) => p.ToString("N0", CultureInfo.InvariantCulture);
        static string Metres(double m) => m.ToString("0.0", CultureInfo.InvariantCulture) + " M";

        bool ArcPanel => screen == Screen.HubArcade && arc != null && (arc.played || arcQuit) && !arcEnding;
        bool ArcFull => StoryFull || screen == Screen.HubArcade && arc != null; // (the staircase and the ending: no menu tabs over them)

        string ModeFighter()
        {
            if (modeFighter == null || !HubRoster().Contains(modeFighter)) modeFighter = HomeFighter() ?? HubRoster()[0];
            return modeFighter;
        }

        string LeadControl() => hubLastKeys || hubLastPad == null || !hubLastPad.added ? "kbA" : "pad:" + hubLastPad.deviceId;

        PlayerSetup SetupOf(RunSeat s, string control)
        {
            int skin = s.skin;
            var prof = PickSkins(s.charId);
            if (s.champion && prof != null) skin = prof.skins.Count; // (their golden look: the last one)
            if (s.copy) skin = View.ModelProfile.CopySkin;
            return new PlayerSetup { charId = s.charId, control = s.you ? control : "cpu", cpuLevel = s.level, team = s.team, skin = skin };
        }

        // ---------------------------------------------------------------- the pages

        static string LastWord(string s) => s.Substring(s.LastIndexOf(' ') + 1);

        // A fighter's card in a row of them: gold while it's the one, gold brackets while focused.
        void FaceCard(Rect r, string who, bool on, float f, float pic, float bandH, int size)
        {
            CustPlate(r, on ? 1 : f * 0.6f, TileLean);
            // (its face cut to the card: a long roster's cards are narrower than a face)
            var t = HubPortrait(who);
            if (t != null) { float pw = pic * t.width / t.height; Slab(Grow(r, -1.5f), TileLean, Pic(Flat(Color.clear), t, new Rect(r.center.x - pw / 2, r.yMax - bandH - pic * 0.84f, pw, pic))); }
            var band = Foot(Grow(r, -1.5f), bandH, TileLean);
            var k = GoldLook(GoldPulse); k.edgeW = 0;
            Slab(band, TileLean, on ? k : new Look { top = Hex("#12294F"), mid = Hex("#0F2448"), low = Hex("#0B1E3E") });
            FitText(new Rect(band.x + 8, band.y, band.width - 16, band.height), LastWord(FighterName(who)).ToUpperInvariant(), size, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
            Brackets(Grow(r, -4), TileLean, f);
        }

        // Everyone, in two rows; the one pressed plays.
        void FighterRow(float y)
        {
            var ids = HubRoster();
            const float gap = 12, h = 88;
            int across = (ids.Count + 1) / 2; // (two rows, so a face and its name can be read)
            float w = (PageW - 44 - gap * (across - 1)) / across;
            string now = ModeFighter();
            for (int i = 0; i < ids.Count; i++)
            {
                string id = "mf" + i, who = ids[i];
                var r = new Rect(PageX + 22 + i % across * (w + gap) - i / across * (h + 14) * TileLean, y - 4 + i / across * (h + 14), w, h);
                var swipe = SwipeOn(1, 1 + i % across * 0.35f + i / across, true);
                bool press = HubItem(id, r), on = who == now;
                float f = LFocusAmt(id);
                ScaledAbout(r.center, Mathf.Lerp(1, 1.04f, f) * HubSquish(id), () =>
                {
                    FaceCard(r, who, on, f, 124, 28, 26);
                });
                SwipeEnd(swipe);
                if (press && !on) { modeFighter = who; HubSfx("menu_select"); }
                else if (press) HubSfx("menu_move");
            }
        }

        bool BigButton(string id, Rect r, string text, bool gold, int size = 92)
        {
            var swipe = SwipeOn(1, SwipeTurn(r), true);
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.015f, f) * HubSquish(id), () =>
            {
                bool arrows = gold && r.width > r.height * 5; // (room for the arrows beside the words)
                if (arrows) ActionPlate(r, f, true, LCalm ? 0 : LGlint(id));
                else if (gold) { Shadow(r, CardLean); Slab(r, CardLean, GoldLook(GoldPulse, 0.4f + 0.6f * f)); if (f > 0.01f) Slab(Grow(r, 5), CardLean, LineLook(A(MGoldPale, f), 3)); }
                else { Shadow(r, CardLean); CustPlate(r, f, CardLean); }
                FitText(arrows ? new Rect(r.x + r.height * 1.3f, r.y, r.width - r.height * 2.6f, r.height) : Inset(r, 0.05f, 0.06f), text, size, arrows ? MBrown : gold ? TileInk : Color.white, TextAnchor.MiddleCenter, !gold);
            });
            SwipeEnd(swipe);
            return press;
        }

        // The record's plate: BEST, and what it is.
        void BestPlate(Rect r, string value, int medal = 0)
        {
            var swipe = SwipeOn(1, SwipeTurn(r), true);
            NavyPlate(r, CardLean);
            var tag = new Rect(r.x, r.y, 190, r.height);
            Slab(tag, CardLean, BlockLook);
            HText(tag, "BEST", 62, Color.white);
            FitText(new Rect(r.x + 230, r.y, r.width - 270 - (medal > 0 ? 120 : 0), r.height), value, 84, Color.white, TextAnchor.MiddleLeft);
            if (medal > 0) Medal(new Vector2(r.xMax - 90, r.center.y), 44, medal);
            SwipeEnd(swipe);
        }

        static readonly Color[] MedalColors = { Color.clear, new Color(0.80f, 0.50f, 0.28f), new Color(0.80f, 0.85f, 0.92f), new Color(1f, 0.79f, 0.24f) };
        static readonly string[] MedalNames = { "", "BRONZE", "SILVER", "GOLD" };

        // A medal: a disc on its ribbon, a bolt's zigzag on it.
        void Medal(Vector2 c, float rad, int medal)
        {
            if (medal <= 0 || medal >= MedalColors.Length) return;
            var col = MedalColors[medal];
            Slant(new Rect(c.x - rad * 0.62f, c.y - rad * 1.55f, rad * 0.52f, rad * 1.2f), -0.25f, HCoral);
            Slant(new Rect(c.x + rad * 0.10f, c.y - rad * 1.55f, rad * 0.52f, rad * 1.2f), 0.25f, LCobalt);
            Circle(c, rad, Color.Lerp(col, Color.black, 0.45f));
            Circle(c, rad * 0.90f, col);
            Circle(c, rad * 0.68f, Color.Lerp(col, Color.black, 0.18f));
            HText(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), (4 - medal).ToString(), Mathf.RoundToInt(rad * 1.25f), Color.Lerp(col, Color.white, 0.75f), TextAnchor.MiddleCenter);
        }

        void DrawHubArcade()
        {
            if (arc != null) { if (arcEnding) DrawEnding(); else DrawStairs(); return; }
            FighterRow(196);
            for (int i = 0; i < 3; i++)
            {
                string id = "ad" + i;
                var r = new Rect(PageX + 22 + i * 349, 424, 338, 104);
                var swipe = SwipeOn(1, SwipeTurn(r), true);
                bool press = HubItem(id, r), on = arcDifficulty == i;
                float f = LFocusAmt(id);
                int d = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, CardLean);
                    if (on) { Slab(r, CardLean, GoldLook(GoldPulse, 0.5f)); if (f > 0.01f) Slab(Grow(r, 3), CardLean, LineLook(A(Color.white, f), 3)); }
                    FitText(Inset(r, 0.08f, 0.05f), ArcadeRun.Levels[d], 70, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
                });
                SwipeEnd(swipe);
                if (press) { arcDifficulty = i; HubSfx("menu_select"); }
            }
            int best = PlayerPrefs.GetInt(ArcKey(ModeFighter(), arcDifficulty), 0);
            BestPlate(new Rect(PageX + 22, 566, PageW - 44, 120), best > 0 ? Points(best) : "-");
            if (BigButton("arcGo", new Rect(PageX + 22, 726, PageW - 44, 170), "START", true, 130))
            {
                HubSfx("menu_select");
                StartArcade(ModeFighter(), arcDifficulty, (uint)System.Environment.TickCount);
            }
        }

        public ArcadeRun StartArcade(string you, int difficulty, uint seed)
        {
            arc = new ArcadeRun(you, CustomAlt(you), difficulty, seed, HubRoster(), QuickStages(false));
            arc.Rage += w => { var c = game.Cpu(w.fighters.Count - 1); if (c != null) c.level = Mathf.Min(9, c.level + 1); };
            arcQuit = arcEnding = false;
            screen = Screen.HubArcade;
            ArcView();
            return arc;
        }

        void ArcView() { arcAt = Time.unscaledTime; arcCounted = 0; hubFocus = null; hubSpots.Clear(); }

        void ArcFight()
        {
            var control = LeadControl();
            var line = new List<PlayerSetup>();
            foreach (var s in arc.Now.seats) line.Add(SetupOf(s, control));
            game.StartRun(arc, arc.Now.stage, false, line.ToArray());
        }

        void ArcLeave() { arc = null; arcQuit = arcEnding = false; ArcView(); }

        // A mode's match is over and we're back in the menus (GameLoop).
        public void RunOver(ModeRun run)
        {
            if (run is ArcadeRun a)
            {
                arc = a;
                arcQuit = false;
                arcEnding = a.Finished;
                screen = Screen.HubArcade;
                if (a.Finished)
                {
                    var key = ArcKey(a.you, a.difficulty);
                    arcBest = a.score > PlayerPrefs.GetInt(key, 0);
                    if (arcBest) { PlayerPrefs.SetInt(key, a.score); PlayerPrefs.Save(); }
                }
                ArcView();
            }
            else if (run is StoryRun st) StoryOver(st); // (GameUI.Story.cs)
            else if (run is HomeRun) screen = Screen.HubHomeRun;
        }

        // B, on the pages and in the climb. False: the page's own way back.
        bool ArcBack()
        {
            if (arc == null) return false;
            if (arcEnding) ArcLeave();
            else if (arcQuit) { arcQuit = false; ArcView(); }
            else if (!arc.played) { arcQuit = true; ArcView(); }
            else if (arc.won) { arc.Climb(); ArcView(); }
            else { arcQuit = true; ArcView(); }
            HubSfx("menu_back", 0.6f);
            return true;
        }

        // ---------------------------------------------------------------- the staircase

        static readonly string[] StepTop = { "#2F6FD8", "#6A3EC4", "#1F9478", "#7FA02C", "#D9652A", "#C23A4E", "#FFBE2E" };
        static string StopName(string kind) => kind switch
        {
            "duel" => "DUEL", "team" => "TEAM FIGHT", "bonus" => "BONUS", "swarm" => "THE SWARM", "rival" => "RIVAL", "boss" => "THE CHAMPION", _ => "",
        };

        // Somebody standing on a step, their feet at `at`. dark: how far into black.
        void OnStep(string id, Vector2 at, float h, Color tint, bool flip = false)
        {
            var t = Kit("characters/" + KitId(id) + "-full.png");
            if (t == null || Event.current.type != EventType.Repaint) return;
            float w = h * t.width / t.height;
            var was = GUI.color;
            GUI.color = was * tint;
            GUI.DrawTextureWithTexCoords(new Rect(at.x - w / 2, at.y - h, w, h), t, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), true);
            GUI.color = was;
        }

        void DrawStairs()
        {
            float now = Time.unscaledTime, t = now - arcAt;
            bool calm = game.reducedMotion;
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.04f, 0.12f, 0.80f));
            // a warm light behind the last step
            HTex(new Rect(1300, 0, 1100, 1080), Kit("card-art/arcade.png") != null ? GoldGlow() : null, new Color(1, 0.72f, 0.2f, 0.5f));
            int n = arc.stops.Count;
            const float sw = 254, foot = 1080, rise = 66;
            for (int i = 0; i < n; i++)
            {
                var s = arc.stops[i];
                float inn = calm ? 1 : EaseOutCubic(Mathf.Clamp01((t - i * 0.05f) / 0.3f));
                float x = 70 + i * sw, top = 782 - i * rise + (1 - inn) * 300;
                bool here = i == arc.at, past = i < arc.at || here && arc.played && arc.won, far = !here && !past;
                var c = Hex(StepTop[i % StepTop.Length]);
                if (far) c = Color.Lerp(c, LNavy, 0.35f);
                // the riser, its lit edge and its top
                HTex(new Rect(x, top + 26, sw, foot - top), Tex(Color.white), Color.Lerp(c, new Color(0.01f, 0.03f, 0.1f), 0.62f));
                HTex(new Rect(x, top + 26, sw, 7), Tex(Color.white), Color.Lerp(c, Color.white, 0.25f));
                Slant(new Rect(x + 8, top, sw, 26), 0.6f, c);
                HTex(new Rect(x + sw - 4, top + 26, 4, foot - top), Tex(Color.white), new Color(0, 0.01f, 0.05f, 0.5f));
                HText(new Rect(x, top + 46, sw, 84), (i + 1).ToString(), 92, here ? Color.white : A(Color.white, 0.45f));
                FitText(new Rect(x + 12, top + 122, sw - 24, 44), StopName(s.kind), 38, here ? LAmber : A(Color.white, 0.6f), TextAnchor.MiddleCenter);
                // who waits there
                var feet = new Vector2(x + sw / 2 + 8, top + 12);
                bool boss = s.kind == "boss", hidden = boss && !here && !past;
                var tint = hidden ? new Color(0.02f, 0.02f, 0.06f, 1) : past ? new Color(0.42f, 0.46f, 0.56f, 0.9f) : here ? Color.white : new Color(0.62f, 0.66f, 0.76f, 1);
                float hop = here && !calm && !arc.played ? Mathf.Abs(Mathf.Sin(now * 2.6f)) * 7 : 0;
                feet.y -= hop;
                if (hidden) OnStep(s.Foe.charId, feet + new Vector2(-12, 2), 318, new Color(1, 0.78f, 0.24f, 1), true);
                if (s.kind == "bonus") HTex(new Rect(feet.x - 80, feet.y - 190, 160, 190), Kit("characters/bag-full.png"), tint, ScaleMode.ScaleToFit);
                else
                {
                    var foes = s.seats.FindAll(o => o.team == 1);
                    float h = boss ? 318 : s.kind == "swarm" ? 148 : foes.Count > 1 ? 196 : 224;
                    for (int k = 0; k < foes.Count; k++)
                        OnStep(foes[k].charId, feet + new Vector2((k - (foes.Count - 1) / 2f) * (s.kind == "swarm" ? 74 : 92), 0), h, tint, true);
                }
                if (past) CustCheck(new Rect(x + sw / 2 - 30, top + 176, 76, 48));
            }

            // the climber, on the step before (the floor, at first)
            if (!arc.played)
            {
                float k = calm ? 1 : EaseOutCubic(Mathf.Clamp01((t - 0.25f) / 0.45f));
                var to = new Vector2(70 + arc.at * sw + 26, 782 - arc.at * rise + 14);
                var from = to + new Vector2(-190, arc.at > 0 ? rise : 0);
                var p = Vector2.Lerp(from, to, k) - new Vector2(0, Mathf.Sin(k * Mathf.PI) * 90);
                OnStep(arc.you, p, 200, Color.white);
            }

            // where we are, and the score
            var head = new Rect(70, 44, 760, 104);
            NavyPlate(head, CardLean);
            var no = new Rect(head.x, head.y, 176, head.height);
            Slab(no, CardLean, GoldLook());
            HText(no, (arc.at + 1) + "/" + n, 76, TileInk, TextAnchor.MiddleCenter, false);
            FitText(new Rect(head.x + 206, head.y, head.width - 240, head.height), StopName(arc.Now.kind), 84, Color.white, TextAnchor.MiddleLeft);
            ArcScore(new Rect(70, 168, 480, 72));
            if (ArcPanel) { DrawArcPanel(); return; }
            var who = arc.Now.kind == "bonus" ? "HIT THE BAG AS FAR AS YOU CAN" : null;
            if (who != null) HText(new Rect(70, 252, 800, 50), who, 42, Color.white, TextAnchor.MiddleLeft);
            if (BigButton("arcFight", new Rect(70, 316, 480, 128), arc.Now.kind == "bonus" ? "START" : "FIGHT!", true, 104) && t > 0.3f) { HubSfx("pick_ready"); ArcFight(); }
        }

        Texture2D goldGlow;
        Texture2D GoldGlow()
        {
            if (goldGlow != null) return goldGlow;
            const int n = 64;
            goldGlow = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1.1f).magnitude;
                    goldGlow.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f)));
                }
            goldGlow.Apply();
            return goldGlow;
        }

        void ArcScore(Rect r)
        {
            NavyPlate(r, CardLean);
            HText(new Rect(r.x + 24, r.y, 160, r.height), "SCORE", 42, HSilver, TextAnchor.MiddleLeft);
            FitText(new Rect(r.x + 170, r.y, r.width - 200, r.height), Points(arc.score), 60, Color.white, TextAnchor.MiddleRight);
        }

        // Over the staircase: what the stop paid; a loss; stopping.
        void DrawArcPanel()
        {
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.62f));
            float t = Time.unscaledTime - arcAt;
            bool calm = game.reducedMotion, ask = arcQuit || !arc.won;
            int lines = ask ? 0 : arc.tally.Count;
            float k = calm ? 1 : EaseOutBack(Mathf.Clamp01(t / 0.28f)), h = ask ? 420 : 370 + lines * 74;
            var r = new Rect(480, 540 - h / 2, 960, h);
            ScaledAbout(r.center, Mathf.Lerp(0.9f, 1, k), () =>
            {
                Slant(new Rect(r.x + 14, r.y + 16, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
                Slant(Grow(r, 4), CardLean, ask ? HCoral : LAmber);
                Slant(r, CardLean, Hex("#081A33"));
                HText(new Rect(r.x, r.y + 26, r.width, 130), arcQuit ? "STOP HERE?" : arc.won ? arc.Now.kind == "bonus" ? "BONUS!" : "YOU WIN!" : "DEFEATED", 124, ask ? Color.white : LAmber);
            });
            if (arcQuit)
            {
                if (BigButton("modalStay", new Rect(r.x + 60, r.y + 230, 540, 124), "KEEP GOING", true, 72)) { arcQuit = false; HubSfx("menu_select"); ArcView(); }
                else if (BigButton("modalStop", new Rect(r.x + 640, r.y + 230, 260, 124), "STOP", false, 72)) { HubSfx("menu_back", 0.6f); ArcLeave(); }
                return;
            }
            if (!arc.won)
            {
                HText(new Rect(r.x, r.y + 150, r.width, 50), "SCORE  " + Points(arc.score) + "   AGAIN COSTS HALF", 42, HSilver);
                if (BigButton("modalAgain", new Rect(r.x + 60, r.y + 240, 540, 124), "TRY AGAIN", true, 72)) { HubSfx("pick_ready"); arc.Again(); ArcFight(); }
                else if (BigButton("modalStop", new Rect(r.x + 640, r.y + 240, 260, 124), "STOP", false, 72)) { HubSfx("menu_back", 0.6f); ArcLeave(); }
                return;
            }
            // the points, one line after another
            int total = 0;
            for (int i = 0; i < lines; i++)
            {
                float a = calm ? 1 : Mathf.Clamp01((t - 0.35f - i * 0.22f) / 0.16f);
                if (a <= 0) continue;
                if (arcCounted <= i && Event.current.type == EventType.Repaint) { arcCounted = i + 1; HubSfx("count", 0.8f); }
                var row = new Rect(r.x + 70 + (1 - a) * 60, r.y + 164 + i * 74, r.width - 140, 64);
                var (what, points) = arc.tally[i];
                Slant(row, CardLean, A(Hex(i % 2 == 0 ? "#134382" : "#0D2547"), a));
                HText(new Rect(row.x + 34, row.y, 560, row.height), what, 48, A(Color.white, a), TextAnchor.MiddleLeft);
                HText(new Rect(row.xMax - 260, row.y, 226, row.height), "+" + Points(points), 52, A(LAmber, a), TextAnchor.MiddleRight);
                total += points;
            }
            if (BigButton("modalNext", new Rect(r.x + 230, r.yMax - 176, 500, 124), "NEXT", true, 84)) { HubSfx("menu_select"); arc.Climb(); ArcView(); }
        }

        // ---------------------------------------------------------------- the endings

        static string EndingOf(string id) => id switch
        {
            "darwin" => "Darwin weighs the belt, scans it, and finds eleven design flaws before the crowd stops cheering. By morning it hums, glows and predicts the weather. The league asks for it back. He sends them a graph explaining why that would be a mistake.",
            "duddud" => "Koko has the trophy in pieces before the confetti lands. Two bolts, one spring and a wheel later, it is the fastest little go-kart the Circuit has ever seen. Nobody has caught him yet. He keeps leaving them notes.",
            "kaiser" => "Kaiser salutes the crowd, checks every exit and guards the belt through the night. At sunrise he gives the city the day off. Then he sits down, just once, and lets a very small fan scratch behind his ear.",
            "grudge" => "They hand Grudge a microphone. She bites it. The feedback shakes the whole bowl, the front row loses its mind, and that one long howl tops the charts for nine weeks. She hangs the belt next to her honey, where nobody will ever touch it.",
            "echo" => "Echo is on the roof before his name is read out, belt over one shoulder, listening. Every cheer in the city comes back to him one at a time. He keeps the quietest one: somebody far away, saying he did it.",
            "kroakus" => "Master Kroakus bows to the crowd, bows to the belt and sets it down on a stone by the pond. Ten students ask what winning feels like. He pours the tea first. By the time they have finished it, they have stopped asking.",
            "briggs" => "Briggs melts nothing down and sells nothing off. He bolts the belt over the mine gate, where the whole crew can see it on the way in. Then he buys everyone lunch, and somehow a second lunch, and is back digging by two.",
            "finn" => "Finn wears the belt as a pool ring. The Circuit floods one arena for the party and nobody minds, because the whole city comes to swim. By sunset he is asleep on his back in the middle of it, one paw on the gold, blowing bubbles.",
            "scourge" => "Scourge nails the belt to the mast where the crew can see it, then eats dinner under it, all eight arms busy. Nobody asks for a share. He gives them one anyway. By morning the ship is gone, and so is the arena's best anchor.",
            "cairn" => "They hang the belt on Tuga and it slides straight off his shell. He looks at it for a long time. Then he goes home, shuts the door and pulls his head in. In the morning there is a small new crystal on his back, gold all the way through. He tells nobody.",
            "maverick" => "Maverick loops the bowl twice with the belt in his pouch and salutes everyone he has bombed. On the way out he lets go of something. It is confetti, four crates of it. He says he meant to do that. The belt turns up a week later, at the bottom of his lunch.",
            "jackpot" => "Jackpot bets the belt on one hand of cards that same night, and wins a second belt. He gives it to the doorman. Then he tips his hat to the empty seats, flips a coin for the last bus home, and walks, because it landed on its edge.",
            "kurenai" => "Kurenai does not stay for the belt. When the lights come up it is hanging from the tallest gate in the city, tied with a strip of red cloth, and seven people swear they each saw her leave by a different street. All of them are right.",
            "morana" => "Morana does not come up for the belt. She was sent here with one name on a list, and it was not on this card. She crosses out the arena, changes her filter and walks to the station. In a hive far to the north, a queen hears that she won, and stops sleeping.",
            _ => "The lights stay on all night. The Circuit has a new champion.",
        };

        void DrawEnding()
        {
            float t = Time.unscaledTime - arcAt;
            bool calm = game.reducedMotion;
            float In(float from, float over) => calm ? 1 : EaseOutCubic(Mathf.Clamp01((t - from) / over));
            if (arcCounted == 0 && Event.current.type == EventType.Repaint) { arcCounted = 1; HubSfx("unlock"); }
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), Hex("#0A1E40"));
            Slant(new Rect(-400, -200, 1240 * In(0, 0.35f), 1480), 0.16f, FighterMarks("bcsn", arc.you, LCobalt).stripe);
            HTex(new Rect(-300, -100, 1300, 1300), GoldGlow(), new Color(1, 0.8f, 0.3f, 0.75f * In(0.1f, 0.5f)));
            float a = In(0.12f, 0.4f);
            OnStep(arc.you, new Vector2(430 - 700 * (1 - a) + 10, 1024), 900, Color.white);
            HText(new Rect(900, 84, 940, 150), "CIRCUIT CHAMPION", 132, A(LAmber, In(0.35f, 0.3f)), TextAnchor.MiddleLeft);
            HText(new Rect(900, 214, 940, 90), FighterName(arc.you).ToUpperInvariant(), 80, A(Color.white, In(0.45f, 0.3f)), TextAnchor.MiddleLeft);
            // the story, in a plate of its own
            float s = In(0.6f, 0.35f);
            var card = new Rect(860 + 120 * (1 - s), 326, 990, 380);
            var was = GUI.color;
            GUI.color = new Color(1, 1, 1, s);
            NavyPlate(card, CardLean);
            HBody(new Rect(card.x + 56, card.y + 34, card.width - 112, card.height - 60), EndingOf(arc.you), 43, Color.white);
            GUI.color = was;
            float c = In(0.9f, 0.3f);
            if (c > 0)
            {
                ArcScore(new Rect(880, 742, 620, 84));
                if (arcBest) { var b = new Rect(1530, 750, 290, 68); Slab(b, CardLean, GoldLook()); HText(b, "NEW BEST", 48, TileInk, TextAnchor.MiddleCenter, false); }
            }
            if (BigButton("arcDone", new Rect(880, 862, 460, 118), "DONE", true, 84) && t > 0.8f) { HubSfx("menu_select"); ArcLeave(); }
        }

        // ---------------------------------------------------------------- HOME-RUN

        HomeRun HomeRunNow => game.HomeRunNow;

        void DrawHubHomeRun()
        {
            FighterRow(196);
            float best = PlayerPrefs.GetFloat(HomeRunKey(ModeFighter()), 0);
            BestPlate(new Rect(PageX + 22, 424, PageW - 44, 124), best > 0 ? Metres(best) : "-", best > 0 ? HomeRun.MedalFor(best) : 0);
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(PageX + 22 + i * 349, 584, 338, 106);
                var swipe = SwipeOn(1, SwipeTurn(r), true);
                NavyPlate(r, CardLean);
                Medal(new Vector2(r.x + 66, r.center.y + 10), 32, i + 1);
                FitText(new Rect(r.x + 118, r.y, r.width - 140, r.height), HomeRun.Medals[i] + " M", 62, Color.white, TextAnchor.MiddleCenter);
                SwipeEnd(swipe);
            }
            if (BigButton("hrGo", new Rect(PageX + 22, 726, PageW - 44, 170), "START", true, 130)) { HubSfx("menu_select"); StartHomeRun(ModeFighter()); }
        }

        public void StartHomeRun(string you)
        {
            game.StartRun(new HomeRun { best = PlayerPrefs.GetFloat(HomeRunKey(you), 0) }, HomeRun.StageId, false,
                          new PlayerSetup { charId = you, control = LeadControl(), skin = CustomAlt(you) }, new PlayerSetup { charId = HomeRun.Bag, control = "cpu", cpuLevel = 0, team = 1 });
        }

        int hrSecond, hrMedal;
        float hrDoneAt = -1;
        bool hrNew;

        void DrawHomeRun(HomeRun h, SimWorld w)
        {
            float now = Time.unscaledTime;
            string you = w.fighters[0].charId;
            if (h.phase == "hit" && w.frame < 60) { hrDoneAt = -1; hrSecond = 11; }
            if (h.phase == "hit")
            {
                // the clock: ten seconds, tenths and all; red and beating at the end
                float left = h.left / 60f;
                bool late = left <= 3;
                int sec = Mathf.CeilToInt(left);
                if (w.phase == "playing" && sec != hrSecond) { hrSecond = sec; if (sec <= 3) HubSfx("count"); }
                float beat = late && !game.reducedMotion ? 1 + 0.12f * Mathf.Pow(left - Mathf.Floor(left), 3) : 1;
                var c = new Rect(790, 36, 340, 128);
                Slant(new Rect(c.x + 8, c.y + 10, c.width, c.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
                Slant(Grow(c, 3), CardLean, late ? Color.white : LCyan);
                Slant(c, CardLean, late ? HCoral : Hex("#081A33"));
                ScaledAbout(c.center, beat, () => HText(c, left.ToString("0.0", CultureInfo.InvariantCulture), 118, Color.white));
                // the bag's damage
                var bag = w.fighters[1];
                var p = new Rect(700, 900, 520, 138);
                Slant(new Rect(p.x + 8, p.y + 10, p.width, p.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
                NavyPlate(p, CardLean);
                HTex(new Rect(p.x + 34, p.y + 9, 120, 120), Kit("characters/bag-full.png"), Color.white, ScaleMode.ScaleToFit);
                Percent(new Rect(p.x + 170, p.y + 4, 310, 130), 1, bag, w, 124, TextAnchor.MiddleCenter);
                return;
            }
            // how far: the metres run up, then the medal lands
            bool done = h.phase == "done";
            if (done && hrDoneAt < 0)
            {
                hrDoneAt = now;
                hrMedal = h.Medal;
                float best = PlayerPrefs.GetFloat(HomeRunKey(you), 0);
                hrNew = h.Metres > best && h.Metres > 0;
                if (hrNew) { PlayerPrefs.SetFloat(HomeRunKey(you), (float)h.Metres); PlayerPrefs.Save(); }
                HubSfx(hrMedal > 0 ? "unlock" : "stamp");
            }
            float t = done ? now - hrDoneAt : 0, pop = done && !game.reducedMotion ? 1 + 0.25f * Mathf.Pow(1 - Mathf.Clamp01(t / 0.3f), 2) : 1;
            var m = done ? new Rect(560, 44, 800, 190) : new Rect(700, 30, 520, 124); // (out of the way of the field's signs while it flies)
            Slant(new Rect(m.x + 10, m.y + 12, m.width, m.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
            Slant(Grow(m, 4), CardLean, done ? Color.white : LCyan);
            Slant(m, CardLean, done && h.Metres > 0 ? LAmber : Hex("#081A33"));
            var ink = done && h.Metres > 0 ? TileInk : Color.white;
            ScaledAbout(m.center, pop, () => FitText(Inset(m, 0.05f, 0), done && h.Metres <= 0 ? "STILL ON THE PAD" : Metres(h.Metres), 176, ink, TextAnchor.MiddleCenter, ink == Color.white));
            if (!done) return;
            if (hrMedal > 0)
            {
                float k = game.reducedMotion ? 1 : EaseOutBack(Mathf.Clamp01((t - 0.2f) / 0.3f));
                if (k > 0) { Medal(new Vector2(960, 380), 92 * k, hrMedal); if (k > 0.8f) HText(new Rect(660, 486, 600, 90), MedalNames[hrMedal], 84, MedalColors[hrMedal]); }
            }
            if (game.run is HomeRun && w.phase == "gameover")
                KeyLine(new Rect(560, 900, 800, 64), 48, UsePadGlyphs ? hintPad : null, Color.white, ("A", "AGAIN"), ("B", "BACK"));
            if (hrNew && t > 0.5f) { var b = new Rect(1390, 90, 330, 90); Slab(b, CardLean, GoldLook()); HText(b, "NEW BEST", 60, TileInk, TextAnchor.MiddleCenter, false); }
        }

        // A fighter's name in a mode's fight: a copy is STATIC somebody.
        string SeatName(Fighter f)
        {
            var line = game.run?.Line;
            return (line != null && f.port < line.Count && line[f.port].copy ? "STATIC " : "") + FighterName(GameData.Character(f).id).ToUpperInvariant();
        }

        // ---------------------------------------------------------------- the champion's health

        float bossSeen = 1, bossRageAt = -9;

        void DrawBoss(ModeRun a, SimWorld w)
        {
            if (w.frame < 5) { bossSeen = 1; bossRageAt = -9; }
            foreach (var f in w.fighters)
            {
                if (f.hpMax <= 0) continue;
                float hp = Mathf.Clamp01((float)(f.hp / f.hpMax)), now = Time.unscaledTime;
                bossSeen = Mathf.MoveTowards(bossSeen, hp, Time.unscaledDeltaTime * 0.35f * (bossSeen > hp ? 1 : 99));
                foreach (var e in w.events) if (e.type == "bossRage" && now - bossRageAt > 2) bossRageAt = now;
                var r = new Rect(460, 152, 1000, 40);
                float shake = now - bossRageAt < 0.5f && !game.reducedMotion ? Mathf.Sin(now * 80) * 6 : 0;
                r.x += shake;
                Slant(new Rect(r.x + 6, r.y + 8, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.45f));
                Slant(Grow(r, 4), CardLean, LAmber);
                Slant(r, CardLean, Hex("#07162C"));
                if (bossSeen > hp + 0.001f) Slant(new Rect(r.x, r.y, r.width * bossSeen, r.height), CardLean, Color.white);
                Slant(new Rect(r.x, r.y, r.width * hp, r.height), CardLean, a.raging ? HCoral : LAmber);
                HTex(new Rect(r.center.x - 2, r.y, 4, r.height), Tex(Color.white), new Color(0, 0, 0, 0.35f)); // (half: where they get angry)
                var tag = new Rect(r.x - 6, r.yMax + 8, 420, 52);
                Slant(tag, CardLean, Hex("#081A33"));
                FitText(new Rect(tag.x + 24, tag.y, tag.width - 48, tag.height), SeatName(f) + (a.raging ? " IS FURIOUS" : ""), 42, a.raging ? HCoral : Color.white, TextAnchor.MiddleLeft);
            }
        }
    }
}
