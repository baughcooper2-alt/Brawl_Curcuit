// =============================================================================
// GameUI.Training.cs - TRAINING's pause menu and HUD (the practice lab: Sim/Engine/TrainingLab.cs).
//
// Pausing in training opens this instead of the usual pause menu: resume / restart / switch fighter (every player's
// fighter changed where they stand: DrawTrainingFighters) / leave for the fighter select, where RESET puts everyone
// (spawns, the ledge, offstage) and the combo counter on / off. ADVANCED adds the game speed (5% to 100%), your own damage (LOCK works as a dummy's does) and the Frame
// Lab: frame step, the hitboxes (the 2 key's combat view), ghosts, the motion log. SUPER METER puts every player's own meter (not the dummies') at a tier. Then one row per training dummy (every CPU): what it DOES (stand / walk / jump / shield / attack,
// or FIGHT at a LEVEL), its DAMAGE (LOCK keeps it there after every combo), its DI and what it does AFTER a HIT.
// In play: the TRAINING tag at the top right, under it the last hit / last combo / best combo card, and the combo
// being landed now, big on the left.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        GUIStyle trainCombo, trainComboDmg;

        static string SpotName(string s) => s switch
        {
            "centre" => "SPAWNS",
            "ledge" => "THE LEDGE",
            "offstage" => "OFFSTAGE",
            _ => s.ToUpper(),
        };

        static string DiName(string d) => d switch
        {
            "in" => "TOWARD STAGE",
            "out" => "AWAY",
            "none" => "NONE",
            "random" => "RANDOM",
            _ => d.ToUpper(),
        };

        static string AfterHitName(string a) => a switch
        {
            "none" => "NOTHING",
            "shield" => "SHIELD",
            "jump" => "JUMP",
            _ => a.ToUpper(),
        };

        static string Cycle(string[] list, string at, int dir)
        {
            int i = System.Array.IndexOf(list, at);
            return list[((i + dir) % list.Length + list.Length) % list.Length];
        }

        void DrawTrainingMenu()
        {
            OverlayOpened();
            var world = game.world;
            if (world == null) return;
            var lab = game.lab;
            if (trainFighters) { DrawTrainingFighters(world); return; }

            var dummies = new System.Collections.Generic.List<Fighter>();
            foreach (var f in world.fighters) if (!f.duoSecond && lab.IsDummy(f.player)) dummies.Add(f);
            // (placed as if ADVANCED were open, so its switch stays put as the panel grows; a fourth dummy squeezes their rows)
            const float advancedH = 128, headH = 310;
            int rows = Mathf.Max(1, dummies.Count);
            float rowH = Mathf.Min(148, (960 - headH - advancedH - 8) / rows - 12), dummiesH = rows * (rowH + 12) + 8;
            var p = new Rect(110, 520 - (headH + advancedH + dummiesH) / 2, 1700, headH + (trainAdvanced ? advancedH : 0) + dummiesH);
            var m0 = PausePanel(p, "TRAINING");
            if (PauseButton("moves", new Rect(p.xMax - 40 - 456, p.y + 22, 220, 54), "MOVES")) OpenPausePage(PausePage.Moves);
            if (PauseButton("controls", new Rect(p.xMax - 40 - 220, p.y + 22, 220, 54), "CONTROLS")) OpenPausePage(PausePage.Controls);

            // the match: resume, someone else to play, restart, back to the select
            const float gap = 14;
            float bx = p.x + 40, inner = p.width - 80, qw = (inner - 3 * gap) / 4, by = p.y + 98;
            Rect Top(int i) => new Rect(bx + (qw + gap) * i, by, qw, 60);
            var resume = Top(0);
            NavDefault(resume);
            if (PauseButton("resume", resume, "RESUME", true)) game.paused = false;
            if (PauseButton("switch", Top(1), "SWITCH FIGHTER"))
            {
                trainFighters = true;
                navFocus = null;
                foreach (var id in GameData.CharacterOrder) View.ModelLibrary.Ahead(id); // (read in the background, so a swap doesn't wait for the disk)
            }
            bool left = false;
            if (PauseButton("again", Top(2), "RESTART")) { game.StartMatch(); left = true; }
            else if (PauseButton("leave", Top(3), "LEAVE")) { game.QuitToMenu(); left = true; }
            if (left) { GUI.matrix = m0; return; }

            // where RESET puts everyone (and the 0 key), the combo counter, and the rest of the lab
            float ry = by + 74, bw = (inner - 5 * gap) / 6, rw = bw * 2 + gap;
            Rect Low(int i, int cells = 1) => new Rect(bx + (bw + gap) * i, ry, bw * cells + gap * (cells - 1), 54);
            int spot = PauseStepper("spot", Low(0, 2), "RESET TO", SpotName(lab.spot), 116);
            if (spot != 0) lab.spot = Cycle(TrainingLab.Spots, lab.spot, spot);
            if (PauseButton("reset", Low(2), "RESET NOW")) { game.TrainingReset(); game.paused = false; }
            if (PauseButton("combos", Low(3), "COMBOS", false, lab.showCombo ? 1 : 0)) lab.showCombo = !lab.showCombo;
            if (PauseButton("advanced", Low(4, 2), "ADVANCED", false, trainAdvanced ? 1 : 0)) trainAdvanced = !trainAdvanced;

            // your meter (every player's, not the dummies'): empty, one super's worth, two, or the ultimate's
            float my = ry + 64;
            var you = world.fighters.FindAll(f => !f.duoSecond && !lab.IsDummy(f.player));
            var plate = new Rect(bx, my, rw, 54);
            Slant(plate, CardLean, A(Hex("#081A33"), 0.96f));
            HBody(new Rect(plate.x + 20, plate.y, plate.width - 40, plate.height), world.surge ? "SUPER METER" : "SUPER METER: OFF IN THE RULES", 24, LCyan, TextAnchor.MiddleLeft);
            GUI.enabled = world.surge && you.Count > 0;
            string[] tiers = { "EMPTY", "TIER 1", "TIER 2", "FULL" };
            for (int i = 0; i < tiers.Length; i++)
            {
                int tier = i;
                int Bars(Fighter f) => tier == 3 ? world.BarsOf(f) : System.Math.Min(tier, world.BarsOf(f) - 1); // (Morana's meter is in two halves: no TIER 2)
                bool at = you.Count > 0 && you.TrueForAll(f => world.SurgeBars(f) == Bars(f)) && !(tier == 2 && you.TrueForAll(f => world.BarsOf(f) < 3));
                if (PauseButton("meter" + i, new Rect(bx + (bw + gap) * (2 + i), my, bw, 54), tiers[i], false, GUI.enabled ? at ? 1 : 0 : -1))
                    foreach (var f in you) world.DevSetBars(f, Bars(f));
            }
            GUI.enabled = true;
            if (trainAdvanced)
            {
                HBody(new Rect(p.x + 400, p.y + 22, p.width - 400 - 520, 54), "0 reset   ·   3 slow motion   ·   5 next frame   ·   F7 record", 24, HSilver, TextAnchor.MiddleRight);
                DrawTrainingAdvanced(new Rect(bx, my + 64, inner, 118), you);
            }

            float y0 = p.y + headH + (trainAdvanced ? advancedH : 0);
            if (dummies.Count == 0)
                HText(new Rect(bx, y0, p.width - 80, rowH), "NO DUMMY: SET A PLAYER TO CPU ON THE FIGHTER SELECT", 36, HSilver);
            for (int i = 0; i < dummies.Count; i++)
                TrainingDummyRow(new Rect(bx, y0 + i * (rowH + 12), p.width - 80, rowH), dummies[i]);
            PauseKeys(("A", "SELECT"), ("B", "RESUME"));
            GUI.matrix = m0;
        }

        bool trainAdvanced; // ADVANCED is open (kept from pause to pause)

        // ADVANCED: the game speed, your own damage (every player's, not the dummies'), and the Frame Lab (FighterView.FrameLab.cs).
        void DrawTrainingAdvanced(Rect r, System.Collections.Generic.List<Fighter> you)
        {
            const float gap = 14, h = 54;
            float half = (r.width - gap) / 2, bw = (r.width - 3 * gap) / 4;
            PauseSlider("speed", new Rect(r.x, r.y, half, h), "SPEED", 160, game.devSpeed, v => game.devSpeed = Mathf.Max(0.05f, v), "%");
            if (you.Count > 0)
            {
                var lab = game.lab;
                void Damage(double to)
                {
                    to = System.Math.Max(0, System.Math.Min(999, to));
                    foreach (var f in you) game.DevSetPercent(f.port, to);
                    if (lab.yourLockPct >= 0) lab.yourLockPct = to; // (locked: it keeps the new percent)
                }
                double pct = you[0].percent;
                float dx = r.x + half + gap;
                int s = PauseStepper("yourdmg", new Rect(dx, r.y, half - 2 * (130 + gap), h), "YOUR DAMAGE", pct.ToString("0") + "%", 160);
                if (s != 0) Damage(pct + 10 * s);
                if (PauseButton("yourzero", new Rect(r.xMax - 260 - gap, r.y, 130, h), "0%")) Damage(0);
                if (PauseButton("yourlock", new Rect(r.xMax - 130, r.y, 130, h), "LOCK", false, lab.yourLockPct >= 0 ? 1 : 0)) lab.yourLockPct = lab.yourLockPct >= 0 ? -1 : pct;
            }
            Rect Tool(int i) => new Rect(r.x + (bw + gap) * i, r.y + 64, bw, h);
            if (PauseButton("step", Tool(0), "FRAME STEP (4)", false, game.stepMode ? 1 : 0)) game.SetFrameStep(!game.stepMode);
            if (PauseButton("boxes", Tool(1), "HITBOXES (2)", false, game.showDebug ? 1 : 0)) game.showDebug = !game.showDebug;
            if (PauseButton("ghosts", Tool(2), "GHOSTS (7)", false, game.ghosts ? 1 : 0)) game.ghosts = !game.ghosts;
            if (PauseButton("log", Tool(3), "MOTION LOG (8)", false, game.motionLog ? 1 : 0)) game.motionLog = !game.motionLog;
        }

        // SWITCH FIGHTER: a row for each player and dummy with everyone on the roster; picking one swaps them where they
        // stand (GameLoop.TrainingFighter), and the page stays up for the next.
        bool trainFighters;

        // Back from the fighters to the training menu (true if they were open).
        public bool CloseTrainingFighters()
        {
            if (!trainFighters) return false;
            trainFighters = false;
            navFocus = null;
            return true;
        }

        void DrawTrainingFighters(SimWorld world)
        {
            var ids = GameData.CharacterOrder;
            var who = new System.Collections.Generic.List<Fighter>();
            foreach (var f in world.fighters) if (!f.duoSecond) who.Add(f);
            const float gap = 18, tag = 110;
            float cell = Mathf.Min((1700 - 80 - tag - gap * ids.Count) / Mathf.Max(1, ids.Count), Mathf.Min(196, 740f / who.Count - 58));
            float rowH = cell + 58, wide = Mathf.Max(760, 80 + tag + (cell + gap) * ids.Count - gap), tall = 100 + who.Count * rowH + 84;
            var p = new Rect(960 - wide / 2, 520 - tall / 2, wide, tall);
            var m0 = PausePanel(p, "SWITCH FIGHTER");
            for (int i = 0; i < who.Count; i++)
            {
                var f = who[i];
                var pc = PortColor(f.player);
                string now = f.baseChar ?? f.charId;
                float y = p.y + 98 + i * rowH;
                Slant(new Rect(p.x + 40, y, tag - 24, cell), 0.12f, pc);
                HText(new Rect(p.x + 40, y, tag - 24, cell), game.lab.IsDummy(f.player) ? "CPU" : "P" + (f.player + 1), 40, TileInk, TextAnchor.MiddleCenter, false);
                for (int c = 0; c < ids.Count; c++)
                {
                    var b = new Rect(p.x + 40 + tag + c * (cell + gap), y, cell, cell);
                    bool on = ids[c] == now;
                    if (on) NavDefaultFor(i, b);
                    if (PauseHit("tf" + i + "," + c, b, out float lit)) game.TrainingFighter(f.player, ids[c]);
                    if (Event.current.type != EventType.Repaint) continue;
                    ScaledAbout(b.center, (LCalm ? 1 : 1 + 0.04f * lit) * SelSqueeze("pztf" + i + "," + c), () =>
                    {
                        HTex(Grow(b, Mathf.Lerp(on ? 5 : 3, 7, lit)), Tex(Color.white), Color.Lerp(on ? pc : A(LCyan, 0.55f), LAmber, lit));
                        HTex(b, Tex(Color.white), on ? Color.Lerp(Hex("#081A33"), pc, 0.45f) : Color.Lerp(Hex("#0C2242"), Hex("#134382"), lit));
                        HTex(b, HubPortrait(ids[c]), Color.white, ScaleMode.ScaleAndCrop);
                        if (on) CustCheck(new Rect(b.xMax - 44, b.y + 8, 40, 30)); // (a tick too: the pick doesn't hang on its colour)
                    });
                    FitText(new Rect(b.x - 6, b.yMax + 8, b.width + 12, 38), GameData.Character(ids[c]).name.ToUpper(), 32, Color.Lerp(on ? Color.white : HSilver, LAmber, lit), TextAnchor.MiddleCenter);
                }
            }
            if (PauseButton("back", new Rect(p.x + 40, p.yMax - 78, 260, 58), "BACK")) CloseTrainingFighters();
            if (PauseButton("resume", new Rect(p.xMax - 300, p.yMax - 78, 260, 58), "RESUME", true)) { CloseTrainingFighters(); game.paused = false; }
            PauseKeys(("A", "SWITCH"), ("B", "BACK"), ("START", "RESUME"));
            GUI.matrix = m0;
        }

        // The page opens on your own fighter.
        void NavDefaultFor(int row, Rect b) { if (row == 0) NavDefault(b); }

        void TrainingDummyRow(Rect r, Fighter f)
        {
            int port = f.player;
            var d = game.lab.Dummy(port);
            var pc = PortColor(port);
            string k = "du" + port, id = f.baseChar ?? f.charId;
            HTex(r, Tex(Color.white), A(Hex("#0C2242"), 0.96f));
            HTex(new Rect(r.x, r.y, 8, r.height), Tex(Color.white), pc);
            var pr = new Rect(r.x + 20, r.y + 10, r.height - 20, r.height - 20);
            HTex(pr, Tex(Color.white), Color.Lerp(Hex("#081A33"), pc, 0.35f));
            HTex(pr, HubPortrait(id), Color.white, ScaleMode.ScaleAndCrop);
            const float bh = 56, gap = 12;
            float pad = (r.height - 2 * bh) / 3, x = pr.xMax + 20, y1 = r.y + pad, y2 = y1 + bh + pad;
            void Changed() => game.TrainingApply(port);

            // who, what it does, its damage
            HText(new Rect(x, y1, 50, bh), "CPU", 30, pc, TextAnchor.MiddleLeft);
            FitText(new Rect(x + 62, y1, 226, bh), GameData.Character(id).name.ToUpper(), 40, Color.white, TextAnchor.MiddleLeft);
            float ax = x + 300;
            int s = PauseStepper(k + "does", new Rect(ax, y1, 400, bh), "DOES", BehaviorName(d.behavior), 66);
            if (s != 0) { d.behavior = Cycle(CpuController.Behaviors, d.behavior, s); Changed(); }
            void Damage(double to)
            {
                to = System.Math.Max(0, System.Math.Min(999, to));
                game.DevSetPercent(f.port, to);
                if (d.lockPct >= 0) d.lockPct = to; // (a locked dummy keeps the new percent)
            }
            ax += 400 + gap;
            s = PauseStepper(k + "dmg", new Rect(ax, y1, 380, bh), "DAMAGE", f.percent.ToString("0") + "%", 92);
            if (s != 0) Damage(f.percent + 10 * s);
            ax += 380 + gap;
            if (PauseButton(k + "zero", new Rect(ax, y1, 110, bh), "0%")) Damage(0);
            ax += 110 + gap;
            if (PauseButton(k + "lock", new Rect(ax, y1, r.xMax - ax - 20, bh), "LOCK", false, d.lockPct >= 0 ? 1 : 0)) d.lockPct = d.lockPct >= 0 ? -1 : f.percent;

            // its DI, what it does once it can act after a hit, a fighting CPU's level
            s = PauseStepper(k + "di", new Rect(x, y2, 300 - gap + 100, bh), "DI", DiName(d.di), 32);
            if (s != 0) { d.di = Cycle(CpuController.DIs, d.di, s); Changed(); }
            ax = x + 400;
            s = PauseStepper(k + "hit", new Rect(ax, y2, 480, bh), "AFTER HIT", AfterHitName(d.afterHit), 112);
            if (s != 0) { d.afterHit = Cycle(CpuController.AfterHits, d.afterHit, s); Changed(); }
            if (d.behavior != "fight") return;
            ax += 480 + gap;
            s = PauseStepper(k + "level", new Rect(ax, y2, r.xMax - ax - 20, bh), "LEVEL", d.level.ToString(), 70);
            if (s != 0) { d.level = Mathf.Clamp(d.level + s, 1, 9); Changed(); }
        }

        // The Frame Lab's motion log (8 key / the menu): each fighter's last clip changes, newest first, bottom left.
        void DrawMotionLog(SimWorld world, float h)
        {
            var sb = new System.Text.StringBuilder("MOTION LOG  (frame  from > to  fade  pose gap  carried motion  velocity break)\n");
            int rows = 1;
            foreach (var f in world.fighters)
            {
                var hist = BrawlCircuit.View.FighterView.MotionHistory[f.port % BrawlCircuit.View.FighterView.MotionHistory.Length];
                sb.Append($"P{f.port + 1} {f.charId}\n"); rows++;
                foreach (var line in hist) { sb.Append("  ").Append(line).Append('\n'); rows++; }
            }
            float bh = 12 + 16 * rows, y = h - bh - 12;
            GUI.Box(new Rect(8, y, 900, bh), "", card);
            GUI.Label(new Rect(14, y + 4, 900, bh), sb.ToString(), mono);
        }

        // In play: the tag, the last hit / combo card, and the combo being landed now (or the one just finished, fading).
        void DrawTrainingHud(SimWorld world, float w, float h)
        {
            var m0 = GUI.matrix;
            HubCanvas();
            var tag = new Rect(1500, 24, 384, 44);
            Slant(tag, CardLean, A(Hex("#081A33"), 0.9f));
            Slant(new Rect(tag.x, tag.y, 12, tag.height), CardLean, LAmber);
            HText(new Rect(tag.x + 34, tag.y, 330, tag.height), "TRAINING" + (game.devSpeed < 1 ? "  " + Mathf.RoundToInt(game.devSpeed * 100) + "%" : ""), 32, Color.white, TextAnchor.MiddleLeft);
            var lab = game.lab;
            if (lab.showCombo)
            {
                static string Hits(Combo c) => c == null ? "—" : c.hits + (c.hits == 1 ? " HIT  " : " HITS  ") + c.dmg.ToString("0.#") + "%";
                string hit = lab.lastHitDmg < 0 ? "—" : lab.lastHitDmg.ToString("0.#") + "%" + (lab.lastHitKb > 0 ? "  LAUNCH " + lab.lastHitKb.ToString("0") : "");
                float y = tag.yMax + 8;
                foreach (var (what, value) in new[] { ("LAST HIT", hit), ("LAST COMBO", Hits(lab.last)), ("BEST", Hits(lab.best)) })
                {
                    var r = new Rect(1500, y, 384, 38);
                    Slant(r, CardLean, A(Hex("#081A33"), 0.78f));
                    HBody(new Rect(r.x + 24, r.y, 140, r.height), what, 24, LCyan, TextAnchor.MiddleLeft);
                    FitText(new Rect(r.x + 156, r.y, 206, r.height), value, 28, Color.white, TextAnchor.MiddleRight);
                    y += 42;
                }
            }
            GUI.matrix = m0;
            if (!lab.showCombo) return;
            trainCombo ??= new GUIStyle(h2) { fontSize = 46, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
            trainComboDmg ??= new GUIStyle(h2) { fontSize = 30, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };

            // the combo on now, big; one just finished stays a second and a half, fading
            var c = lab.Live();
            float alpha = 1;
            if (c == null && lab.last != null && lab.last.hits >= 2)
            {
                int since = world.frame - lab.lastEndFrame;
                if (since < 90) { c = lab.last; alpha = 1 - Mathf.Clamp01((since - 45) / 45f); }
            }
            if (c == null) return;
            float cy = h * 0.3f;
            OutlinedText(new Rect(40, cy, 400, 56), c.hits + " HIT COMBO", trainCombo, new Color(Sun.r, Sun.g, Sun.b, alpha), 3, new Color(Ink.r, Ink.g, Ink.b, alpha));
            OutlinedText(new Rect(44, cy + 52, 400, 40), c.dmg.ToString("0.#") + "%", trainComboDmg, new Color(1, 1, 1, alpha), 2.5f, new Color(Ink.r, Ink.g, Ink.b, alpha));
        }
    }
}
