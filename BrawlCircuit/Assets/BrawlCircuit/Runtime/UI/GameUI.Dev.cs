// =============================================================================
// GameUI.Dev.cs - dev mode's pause menu (the fighter select's mode button: SOLO -> TEAM -> DEV).
//
// A dev match never ends (KOs don't cost stocks); pausing opens this instead of the usual pause menu. For each
// fighter: their character (turns them into the previous / next one on the roster, where they stand), their damage,
// who plays them (PLAY AS takes them over: your controls swap with theirs) and, for a CPU, its level and what it does
// (fights, or a training dummy that only stands / walks / jumps / shields / attacks). Plus the game speed, putting
// everyone back on their spawn points at 0% and the state readout (the 2 key), and the crowd's test panel (CROWD:
// GameUI.Crowd.cs).
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly float[] DevSpeeds = { 1, 0.5f, 0.25f };
        GUIStyle devName, devVal, devLabel, devTag;

        static string BehaviorName(string b) => b switch
        {
            "fight" => "FIGHT",
            "stand" => "STAND STILL",
            "walk" => "WALK",
            "jump" => "JUMP",
            "shield" => "SHIELD",
            "attack" => "ATTACK",
            "smash" => "SMASH ATTACK",
            "shoot" => "SHOOT",
            "approach" => "WALK UP",
            _ => b.ToUpper(),
        };

        void DrawDevMenu(float w, float h)
        {
            OverlayOpened();
            var world = game.world;
            if (world == null) return;
            devName ??= new GUIStyle(h2) { fontSize = 20, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = Color.white } };
            devVal ??= new GUIStyle(h2) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Sun } };
            devLabel ??= new GUIStyle(small) { fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = Muted } };
            devTag ??= new GUIStyle(chip) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Ink } };

            Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 0.6f), false);
            int n = world.fighters.Count;
            float pw = Mathf.Min(w - 40, 1100), rowH = 100, ph = 140 + n * (rowH + 8) + 10;
            var r = new Rect((w - pw) / 2, Mathf.Max(16, (h - ph) / 2 - 16), pw, ph);
            GUI.Box(r, GUIContent.none, box);
            Title(new Vector2(r.x + 24, r.y + 10), "DEV MODE");

            // the match: resume, restart, back to the select, speed, reset (spawn points and 0%, like the 0 key), the state readout
            float bx = r.x + 20, bw = (pw - 40 - 7 * 10) / 8, by = r.y + 76;
            var resume = new Rect(bx, by, bw, 44);
            NavDefault(resume);
            if (NavButton(resume, "RESUME", buttonOn)) game.paused = false;
            if (NavButton(new Rect(bx + (bw + 10), by, bw, 44), "RESTART", button)) game.StartMatch();
            if (NavButton(new Rect(bx + (bw + 10) * 2, by, bw, 44), "FIGHTER SELECT", button)) game.QuitToMenu();
            int si = System.Array.IndexOf(DevSpeeds, game.devSpeed);
            if (NavButton(new Rect(bx + (bw + 10) * 3, by, bw, 44), "SPEED  ×" + game.devSpeed, game.devSpeed < 1 ? buttonOn : button))
                game.devSpeed = DevSpeeds[(si + 1 + DevSpeeds.Length) % DevSpeeds.Length];
            if (NavButton(new Rect(bx + (bw + 10) * 4, by, bw, 44), "RESET", button)) game.DevResetPositions();
            if (NavButton(new Rect(bx + (bw + 10) * 5, by, bw, 44), "DEBUG " + (game.showDebug ? "ON" : "OFF"), game.showDebug ? buttonOn : button))
                game.showDebug = !game.showDebug;
            // every Surge Meter full (the GAME RULES' SURGE METER on): to try the Circuit Breaker
            GUI.enabled = world.surge;
            if (NavButton(new Rect(bx + (bw + 10) * 7, by, bw, 44), world.surge ? "FILL SURGE" : "SURGE OFF", button)) world.DevFillSurge();
            GUI.enabled = true;

            bool anyHuman = game.players.Exists(p => p.control != "cpu");
            for (int i = 0; i < n; i++)
                DevFighterRow(new Rect(r.x + 20, r.y + 136 + i * (rowH + 8), pw - 40, rowH), world.fighters[i], anyHuman);
            Hints(r.yMax + 12, w / 2, ("A", "Select"), ("D-PAD", "Move"), ("START", "Resume"), ("B", "Resume"));
        }

        void DevFighterRow(Rect r, Fighter f, bool anyHuman)
        {
            int port = f.port;
            bool cpu = port < game.players.Count && game.players[port].control == "cpu";
            var pc = PortColor(port);
            Fill(r, new Color(pc.r * 0.12f + 0.03f, pc.g * 0.12f + 0.04f, pc.b * 0.12f + 0.08f, 0.95f));
            Frame(r, new Color(pc.r, pc.g, pc.b, 0.6f), 1);
            // who: portrait, port tag, name
            var pr = new Rect(r.x + 8, r.y + 8, r.height - 16, r.height - 16);
            Fill(pr, new Color(pc.r * 0.3f, pc.g * 0.3f, pc.b * 0.3f));
            var tex = Portrait(f.baseChar ?? f.charId);
            if (tex != null) GUI.DrawTexture(pr, tex, ScaleMode.ScaleAndCrop);
            Frame(pr, pc, 2);
            Fill(new Rect(pr.x, pr.y, 42, 20), pc);
            GUI.Label(new Rect(pr.x, pr.y, 42, 20), cpu ? "CPU" : "P" + (port + 1), devTag);
            float x = pr.xMax + 12, y1 = r.y + 8, y2 = r.y + 54, bh = 38;
            GUI.Label(new Rect(x, y1, 190, bh), GameData.Character(f.baseChar ?? f.charId).name.ToUpper(), devName);
            // the character: previous / next on the roster
            if (NavButton(new Rect(x + 196, y1, 40, bh), "◄", button)) game.DevCycleCharacter(port, -1);
            if (NavButton(new Rect(x + 240, y1, 40, bh), "►", button)) game.DevCycleCharacter(port, 1);
            // damage
            float dx = x + 300;
            GUI.Label(new Rect(dx, y1, 60, bh), "DAMAGE", devLabel);
            dx += 62;
            void Dmg(float bw2, string text, double to)
            {
                if (NavButton(new Rect(dx, y1, bw2, bh), text, button)) game.DevSetPercent(port, System.Math.Max(0, System.Math.Min(999, to)));
                dx += bw2 + 4;
            }
            Dmg(50, "−10", f.percent - 10);
            Dmg(42, "−1", f.percent - 1);
            GUI.Label(new Rect(dx, y1, 84, bh), f.percent.ToString("0") + "%", devVal);
            dx += 88;
            Dmg(42, "+1", f.percent + 1);
            Dmg(50, "+10", f.percent + 10);
            Dmg(50, "0%", 0);
            Dmg(60, "150%", 150);
            // who plays them; a CPU's level and what it does
            GUI.Label(new Rect(x, y2, 110, bh), cpu ? "CPU" : "PLAYER " + (port + 1), devName);
            if (cpu && anyHuman && NavButton(new Rect(x + 112, y2, 124, bh), "PLAY AS", button)) game.DevPlayAs(port);
            var c = cpu ? game.Cpu(port) : null;
            if (c == null) return;
            float lx = x + 300;
            GUI.Label(new Rect(lx, y2, 60, bh), "LEVEL", devLabel);
            if (NavButton(new Rect(lx + 62, y2, 40, bh), "◄", button)) game.DevSetCpu(port, c.level - 1, c.behavior);
            GUI.Label(new Rect(lx + 104, y2, 44, bh), c.level.ToString(), devVal);
            if (NavButton(new Rect(lx + 150, y2, 40, bh), "►", button)) game.DevSetCpu(port, c.level + 1, c.behavior);
            float ax = lx + 210;
            var bs = CpuController.Behaviors;
            int bi = System.Array.IndexOf(bs, c.behavior);
            GUI.Label(new Rect(ax, y2, 50, bh), "DOES", devLabel);
            if (NavButton(new Rect(ax + 50, y2, 40, bh), "◄", button)) game.DevSetCpu(port, c.level, bs[(bi - 1 + bs.Length) % bs.Length]);
            GUI.Label(new Rect(ax + 92, y2, 130, bh), BehaviorName(c.behavior), devVal);
            if (NavButton(new Rect(ax + 224, y2, 40, bh), "►", button)) game.DevSetCpu(port, c.level, bs[(bi + 1) % bs.Length]);
        }
    }
}
