// =============================================================================
// GameUI.Training.cs - TRAINING's pause menu and HUD (the practice lab: Sim/Engine/TrainingLab.cs).
//
// Pausing in training opens this instead of the usual pause menu: resume / restart / fighter select, the game speed,
// the hitboxes (the 2 key's combat view), the combo counter on / off, and where RESET puts everyone (spawns, the
// ledge, offstage). Then one row per training dummy (every CPU): what it DOES (stand / walk / jump / shield / attack,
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
        GUIStyle trainCard, trainCombo, trainComboDmg;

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

        void DrawTrainingMenu(float w, float h)
        {
            OverlayOpened();
            var world = game.world;
            if (world == null) return;
            var lab = game.lab;
            devName ??= new GUIStyle(h2) { fontSize = 20, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = Color.white } };
            devVal ??= new GUIStyle(h2) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Sun } };
            devLabel ??= new GUIStyle(small) { fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = Muted } };
            devTag ??= new GUIStyle(chip) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Ink } };

            var dummies = new System.Collections.Generic.List<Fighter>();
            foreach (var f in world.fighters) if (!f.duoSecond && lab.IsDummy(f.player)) dummies.Add(f);

            Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 0.6f), false);
            float pw = Mathf.Min(w - 40, 1100), rowH = 100;
            float ph = 222 + Mathf.Max(1, dummies.Count) * (rowH + 8) + 10;
            var r = new Rect((w - pw) / 2, Mathf.Max(16, (h - ph) / 2 - 16), pw, ph);
            GUI.Box(r, GUIContent.none, box);
            Title(new Vector2(r.x + 24, r.y + 10), "TRAINING");

            // the match: resume, restart, back to the select, speed, the hitboxes, the combo counter
            float bx = r.x + 20, bw = (pw - 40 - 5 * 10) / 6, by = r.y + 76;
            var resume = new Rect(bx, by, bw, 44);
            NavDefault(resume);
            if (NavButton(resume, "RESUME", buttonOn)) game.paused = false;
            if (NavButton(new Rect(bx + (bw + 10), by, bw, 44), "RESTART", button)) game.StartMatch();
            if (NavButton(new Rect(bx + (bw + 10) * 2, by, bw, 44), "FIGHTER SELECT", button)) game.QuitToMenu();
            int si = System.Array.IndexOf(DevSpeeds, game.devSpeed);
            if (NavButton(new Rect(bx + (bw + 10) * 3, by, bw, 44), "SPEED  ×" + game.devSpeed, game.devSpeed < 1 ? buttonOn : button))
                game.devSpeed = DevSpeeds[(si + 1 + DevSpeeds.Length) % DevSpeeds.Length];
            if (NavButton(new Rect(bx + (bw + 10) * 4, by, bw, 44), "HITBOXES " + (game.showDebug ? "ON" : "OFF"), game.showDebug ? buttonOn : button))
                game.showDebug = !game.showDebug;
            if (NavButton(new Rect(bx + (bw + 10) * 5, by, bw, 44), "COMBOS " + (lab.showCombo ? "ON" : "OFF"), lab.showCombo ? buttonOn : button))
                lab.showCombo = !lab.showCombo;

            // where RESET puts everyone (and the 0 key)
            float ry = by + 54;
            GUI.Label(new Rect(bx, ry, 80, 40), "RESET TO", devLabel);
            if (NavButton(new Rect(bx + 80, ry, 40, 40), "◄", button)) lab.spot = Cycle(TrainingLab.Spots, lab.spot, -1);
            GUI.Label(new Rect(bx + 122, ry, 150, 40), SpotName(lab.spot), devVal);
            if (NavButton(new Rect(bx + 274, ry, 40, 40), "►", button)) lab.spot = Cycle(TrainingLab.Spots, lab.spot, 1);
            if (NavButton(new Rect(bx + 326, ry, 140, 40), "RESET NOW", button)) { game.TrainingReset(); game.paused = false; }
            // the Frame Lab: frame step, onion-skin ghosts, the motion log (FighterView.FrameLab.cs)
            if (NavButton(new Rect(bx + 486, ry, 150, 40), "FRAME STEP " + (game.stepMode ? "ON" : "OFF"), game.stepMode ? buttonOn : button))
                game.SetFrameStep(!game.stepMode);
            if (NavButton(new Rect(bx + 646, ry, 130, 40), "GHOSTS " + (game.ghosts ? "ON" : "OFF"), game.ghosts ? buttonOn : button))
                game.ghosts = !game.ghosts;
            if (NavButton(new Rect(bx + 786, ry, 170, 40), "MOTION LOG " + (game.motionLog ? "ON" : "OFF"), game.motionLog ? buttonOn : button))
                game.motionLog = !game.motionLog;
            GUI.Label(new Rect(bx, ry + 44, pw - 40, 22),
                "KEYS:  0 reset  ·  2 hitboxes  ·  3 slow motion  ·  4 frame step, 5 next frame  ·  7 ghosts  ·  8 motion log  ·  F7 record the motion runs", devLabel);

            float y0 = r.y + 212;
            if (dummies.Count == 0)
                GUI.Label(new Rect(r.x + 24, y0, pw - 48, rowH), "No training dummy: set a player to CPU on the fighter select to get one.", devName);
            for (int i = 0; i < dummies.Count; i++)
                TrainingDummyRow(new Rect(r.x + 20, y0 + i * (rowH + 8), pw - 40, rowH), dummies[i]);
            Hints(r.yMax + 12, w / 2, ("A", "Select"), ("D-PAD", "Move"), ("START", "Resume"), ("B", "Resume"));
        }

        void TrainingDummyRow(Rect r, Fighter f)
        {
            int port = f.player;
            var d = game.lab.Dummy(port);
            var pc = PortColor(port);
            Fill(r, new Color(pc.r * 0.12f + 0.03f, pc.g * 0.12f + 0.04f, pc.b * 0.12f + 0.08f, 0.95f));
            Frame(r, new Color(pc.r, pc.g, pc.b, 0.6f), 1);
            var pr = new Rect(r.x + 8, r.y + 8, r.height - 16, r.height - 16);
            Fill(pr, new Color(pc.r * 0.3f, pc.g * 0.3f, pc.b * 0.3f));
            var tex = Portrait(f.baseChar ?? f.charId);
            if (tex != null) GUI.DrawTexture(pr, tex, ScaleMode.ScaleAndCrop);
            Frame(pr, pc, 2);
            Fill(new Rect(pr.x, pr.y, 42, 20), pc);
            GUI.Label(new Rect(pr.x, pr.y, 42, 20), "CPU", devTag);
            float x = pr.xMax + 12, y1 = r.y + 8, y2 = r.y + 54, bh = 38;
            void Changed() => game.TrainingApply(port);

            // row 1: who, what it does, its damage
            GUI.Label(new Rect(x, y1, 180, bh), GameData.Character(f.baseChar ?? f.charId).name.ToUpper(), devName);
            float ax = x + 186;
            GUI.Label(new Rect(ax, y1, 46, bh), "DOES", devLabel);
            if (NavButton(new Rect(ax + 46, y1, 40, bh), "◄", button)) { d.behavior = Cycle(CpuController.Behaviors, d.behavior, -1); Changed(); }
            GUI.Label(new Rect(ax + 88, y1, 140, bh), BehaviorName(d.behavior), devVal);
            if (NavButton(new Rect(ax + 230, y1, 40, bh), "►", button)) { d.behavior = Cycle(CpuController.Behaviors, d.behavior, 1); Changed(); }
            float dx = ax + 290;
            GUI.Label(new Rect(dx, y1, 62, bh), "DAMAGE", devLabel);
            dx += 64;
            void Dmg(float bw2, string text, double to)
            {
                if (NavButton(new Rect(dx, y1, bw2, bh), text, button))
                {
                    to = System.Math.Max(0, System.Math.Min(999, to));
                    game.DevSetPercent(f.port, to);
                    if (d.lockPct >= 0) d.lockPct = to; // (a locked dummy keeps the new percent)
                }
                dx += bw2 + 4;
            }
            Dmg(50, "−10", f.percent - 10);
            GUI.Label(new Rect(dx, y1, 74, bh), f.percent.ToString("0") + "%", devVal);
            dx += 78;
            Dmg(50, "+10", f.percent + 10);
            Dmg(46, "0%", 0);
            if (NavButton(new Rect(dx, y1, 96, bh), d.lockPct >= 0 ? "LOCKED" : "LOCK", d.lockPct >= 0 ? buttonOn : button))
                d.lockPct = d.lockPct >= 0 ? -1 : f.percent;

            // row 2: its DI, what it does once it can act after a hit, a fighting CPU's level
            GUI.Label(new Rect(x, y2, 30, bh), "DI", devLabel);
            if (NavButton(new Rect(x + 30, y2, 40, bh), "◄", button)) { d.di = Cycle(CpuController.DIs, d.di, -1); Changed(); }
            GUI.Label(new Rect(x + 72, y2, 156, bh), DiName(d.di), devVal);
            if (NavButton(new Rect(x + 230, y2, 40, bh), "►", button)) { d.di = Cycle(CpuController.DIs, d.di, 1); Changed(); }
            float hx = x + 290;
            GUI.Label(new Rect(hx, y2, 76, bh), "AFTER HIT", devLabel);
            if (NavButton(new Rect(hx + 76, y2, 40, bh), "◄", button)) { d.afterHit = Cycle(CpuController.AfterHits, d.afterHit, -1); Changed(); }
            GUI.Label(new Rect(hx + 118, y2, 110, bh), AfterHitName(d.afterHit), devVal);
            if (NavButton(new Rect(hx + 230, y2, 40, bh), "►", button)) { d.afterHit = Cycle(CpuController.AfterHits, d.afterHit, 1); Changed(); }
            if (d.behavior != "fight") return;
            float lx = hx + 290;
            GUI.Label(new Rect(lx, y2, 50, bh), "LEVEL", devLabel);
            if (NavButton(new Rect(lx + 50, y2, 40, bh), "◄", button)) { d.level = Mathf.Max(1, d.level - 1); Changed(); }
            GUI.Label(new Rect(lx + 92, y2, 44, bh), d.level.ToString(), devVal);
            if (NavButton(new Rect(lx + 138, y2, 40, bh), "►", button)) { d.level = Mathf.Min(9, d.level + 1); Changed(); }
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
            var tag = new Rect(w - 316, 12, 300, 26);
            Fill(tag, new Color(Accent.r, Accent.g, Accent.b, 0.85f));
            GUI.Label(tag, "TRAINING  ·  PAUSE FOR THE MENU" + (game.devSpeed < 1 ? "  ·  ×" + game.devSpeed : ""), hudTagStyle ?? chip);
            var lab = game.lab;
            if (!lab.showCombo) return;

            trainCard ??= new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = false, richText = true, normal = { textColor = Color.white } };
            trainCombo ??= new GUIStyle(h2) { fontSize = 46, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
            trainComboDmg ??= new GUIStyle(h2) { fontSize = 30, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };

            static string Hits(Combo c) => c == null ? "—" : c.hits + (c.hits == 1 ? " HIT" : " HITS") + "  ·  " + c.dmg.ToString("0.#") + "%";
            var card = new Rect(w - 316, 44, 300, 70);
            Fill(card, new Color(0.02f, 0.03f, 0.08f, 0.78f));
            string hit = lab.lastHitDmg < 0 ? "—" : lab.lastHitDmg.ToString("0.#") + "%" + (lab.lastHitKb > 0 ? "  ·  launch " + lab.lastHitKb.ToString("0") : "");
            GUI.Label(new Rect(card.x + 10, card.y + 6, card.width - 20, card.height - 8),
                "<color=#BDC9EB>LAST HIT</color>     " + hit + "\n<color=#BDC9EB>LAST COMBO</color>  " + Hits(lab.last) + "\n<color=#BDC9EB>BEST</color>            " + Hits(lab.best), trainCard);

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
