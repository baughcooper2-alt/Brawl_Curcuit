// =============================================================================
// GameUI.Replays.cs - STATS' REPLAYS tab and what's on screen while one plays (GameLoop.Replay.cs keeps and plays them).
//   The tab: the matches kept, newest first, six to a page (LEFT and RIGHT turn it); one pressed: WATCH, KEEP, DELETE.
//   Watching: the match as it was, HUD and all, over it a time line with every knockout marked and the buttons for it; both
//   fade away while nothing is pressed.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const int RepRows = 6;
        class RepFile { public string path; public Replay r; public bool plays; }
        List<RepFile> repFiles;         // read when the tab opens
        int repPage, repSure;           // repSure: DELETE pressed once
        RepFile repOpen;                // the one its card is up for
        bool ReplayTab => screen == Screen.HubStats && statsTab == ReplayTabId;
        bool RepCard => ReplayTab && repOpen != null;
        const int ReplayTabId = 3;

        void ReadReplays()
        {
            repFiles = new List<RepFile>();
            try
            {
                if (!Directory.Exists(GameLoop.ReplayFolder)) return;
                foreach (var f in Directory.GetFiles(GameLoop.ReplayFolder, "*.bcr"))
                    if (Replay.Read(File.ReadAllBytes(f), true) is Replay r)
                    {
                        bool known = r.data == game.DataPrint;
                        foreach (var p in r.cfg.players) known &= GameData.Characters.ContainsKey(p.charId);
                        repFiles.Add(new RepFile { path = f, r = r, plays = known });
                    }
            }
            catch (Exception e) { Debug.LogWarning("[BrawlCircuit] reading the replays: " + e.Message); }
            repFiles.Sort((a, b) => b.r.when.CompareTo(a.r.when));
        }

        static string Length(int ticks) { int s = ticks / (int)Mech.TickRate; return s / 60 + ":" + (s % 60).ToString("00"); }

        void DrawReplayList()
        {
            if (repFiles == null) ReadReplays();
            if (repFiles.Count == 0)
            {
                var none = new Rect(PageX + 10, 470, PageW - 20, 120);
                Slant(none, CardLean, A(Hex("#0D2547"), 0.95f));
                HText(none, "NO REPLAYS YET", 54, HSilver);
                return;
            }
            int pages = (repFiles.Count + RepRows - 1) / RepRows;
            repPage = Mathf.Clamp(repPage, 0, pages - 1);
            for (int i = 0; i < RepRows; i++)
            {
                int at = repPage * RepRows + i;
                if (at >= repFiles.Count) break;
                var f = repFiles[at];
                var r = f.r;
                string id = "rep" + i;
                var row = new Rect(PageX + 14, 270 + i * 99, PageW - 28, 89);
                bool press = HubItem(id, row, pages > 1);
                float k = LFocusAmt(id);
                float dim = f.plays ? 1 : 0.45f;
                ScaledAbout(row.center, Mathf.Lerp(1, 1.012f, k) * HubSquish(id), () =>
                {
                    Slant(Grow(row, Mathf.Lerp(1.5f, 4, k)), CardLean, Color.Lerp(A(LCyan, 0.55f), Color.white, k));
                    Slant(row, CardLean, Color.Lerp(Hex(at % 2 == 0 ? "#0D2547" : "#081A33"), Hex("#134382"), k));
                    // who fought, the winner on a gold plate
                    float x = row.x + 26, w = r.Players > 2 ? 78 : 96;
                    for (int p = 0; p < r.Players; p++)
                    {
                        var pr = new Rect(x + p * (w + 6), row.y + 6, w, row.height - 12);
                        bool won = r.winner == p || r.winnerTeam >= 0 && r.cfg.players[p].team == r.winnerTeam;
                        Slant(pr, CardLean, won ? LAmber : Hex("#1B3358"));
                        HTex(new Rect(pr.center.x - 36, pr.y + 2, 72, 72), HubPortrait(r.cfg.players[p].charId), new Color(dim, dim, dim, 1), ScaleMode.ScaleToFit);
                    }
                    float tx = row.x + 370;
                    FitText(new Rect(tx, row.y, 316, row.height), StageName(r.cfg.stageId).ToUpperInvariant(), 44, new Color(1, 1, 1, dim), TextAnchor.MiddleLeft);
                    var day = new DateTime(r.when);
                    HText(new Rect(tx + 326, row.y, 200, row.height), day.ToString("d MMM  HH:mm", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant(), 32, A(HSilver, dim), TextAnchor.MiddleLeft);
                    if (!f.plays) HText(new Rect(row.xMax - 170, row.y, 140, row.height), "OLD", 36, HMuted, TextAnchor.MiddleRight);
                    else HText(new Rect(row.xMax - 130, row.y, 100, row.height), Length(r.Length), 42, Color.white, TextAnchor.MiddleRight);
                    if (r.saved) { var c = new Rect(row.x + 366 + 326 + 172, row.center.y - 18, 70, 36); Slant(c, CardLean, HReady); HText(c, "KEPT", 26, Color.white); }
                });
                int side = HubSideOf(id);
                if (side != 0) { repPage = (repPage + side + pages) % pages; HubSfx("slide", 0.6f); }
                if (press) { repOpen = f; repSure = 0; hubMem[screen] = id; hubFocus = null; hubSpots.Clear(); HubSfx("menu_select"); return; }
            }
            if (pages > 1)
            {
                var pr = new Rect(PageX + PageW / 2 - 130, 868, 260, 52);
                Slant(pr, CardLean, Hex("#081A33"));
                HText(pr, "<   " + (repPage + 1) + " / " + pages + "   >", 38, Color.white);
            }
        }

        void DrawReplayCard()
        {
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.72f));
            var f = repOpen;
            var r = new Rect(430, 280, 1060, 520);
            Slant(new Rect(r.x + 14, r.y + 16, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
            Slant(Grow(r, 4), CardLean, LCyan);
            Slant(r, CardLean, Hex("#081A33"));
            int n = f.r.Players;
            for (int p = 0; p < n; p++)
            {
                var c = new Vector2(r.center.x + 30 + (p - (n - 1) / 2f) * 200, r.y + 116);
                bool won = f.r.winner == p || f.r.winnerTeam >= 0 && f.r.cfg.players[p].team == f.r.winnerTeam;
                Slant(new Rect(c.x - 86, c.y - 86, 172, 172), CardLean, won ? LAmber : Hex("#134382"));
                HTex(new Rect(c.x - 78, c.y - 82, 156, 156), HubPortrait(f.r.cfg.players[p].charId), Color.white, ScaleMode.ScaleToFit);
            }
            FitText(new Rect(r.x + 100, r.y + 214, r.width - 160, 74), StageName(f.r.cfg.stageId).ToUpperInvariant() + "   " + Length(f.r.Length), 60, Color.white, TextAnchor.MiddleCenter);
            float y = r.y + 340;
            if (!f.plays) HText(new Rect(r.x + 50, y, 440, 124), "FROM AN OLDER VERSION", 40, HSilver);
            else if (BigButton("modalWatch", new Rect(r.x + 50, y, 440, 124), "WATCH", true, 84))
            {
                HubSfx("menu_select");
                Replay whole = null;
                try { whole = Replay.Read(File.ReadAllBytes(f.path)); } catch (Exception) { } // (gone since the list was read)
                if (whole == null) { HubSfx("error"); repFiles = null; repOpen = null; return; }
                repOpen = null;
                game.Watch(whole);
                return;
            }
            if (BigButton("modalKeep", new Rect(r.x + 520, y, 230, 124), f.r.saved ? "KEPT" : "KEEP", false, 60))
            {
                HubSfx(f.r.saved ? "toggle_off" : "toggle_on");
                try
                {
                    var whole = Replay.Read(File.ReadAllBytes(f.path));
                    whole.saved = !f.r.saved;
                    File.WriteAllBytes(f.path, whole.Bytes());
                    f.r.saved = whole.saved;
                }
                catch (Exception e) { Debug.LogWarning("[BrawlCircuit] keeping a replay: " + e.Message); }
            }
            if (BigButton("modalDelete", new Rect(r.x + 780, y, 230, 124), repSure > 0 ? "SURE?" : "DELETE", false, 60))
            {
                if (repSure++ == 0) { HubSfx("menu_move"); return; }
                HubSfx("menu_back");
                try { File.Delete(f.path); } catch (Exception e) { Debug.LogWarning("[BrawlCircuit] deleting a replay: " + e.Message); }
                repFiles.Remove(f);
                CloseReplayCard();
            }
        }

        // (back on its row: on no row the cursor would go to the first tab, and open it)
        void CloseReplayCard() { repOpen = null; hubFocus = repFiles != null && repFiles.Count > 0 ? "rep0" : "stab" + ReplayTabId; hubSpots.Clear(); }

        // Back in the menus from one.
        public void ReplayOver() { screen = Screen.HubStats; statsTab = ReplayTabId; hubFocus = "stab" + ReplayTabId; repFiles = null; }

        // ---------------------------------------------------------------- watching

        static readonly float[] RepSpeeds = { 0.125f, 0.25f, 0.5f, 1, 2, 4 };
        static readonly string[] RepSpeedNames = { "x 1/8", "x 1/4", "x 1/2", "x 1", "x 2", "x 4" };
        float repTouched;               // when a button was last pressed
        Vector2Int repHeld;
        float repNext;

        // The buttons. True: back to the list.
        public bool ReplayTick()
        {
            TrackInputDevice();
            var kb = Keyboard.current;
            bool hold = false, clip = false, hide = false, back = false;
            int faster = 0;
            var dir = Vector2Int.zero;
            if (kb != null)
            {
                hold |= kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
                back |= kb.escapeKey.wasPressedThisFrame;
                clip |= kb.cKey.wasPressedThisFrame;
                hide |= kb.hKey.wasPressedThisFrame;
                faster += (kb.eKey.wasPressedThisFrame ? 1 : 0) - (kb.qKey.wasPressedThisFrame ? 1 : 0);
                dir.x += (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
                dir.y += (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0);
            }
            foreach (var d in Controllers.Pads())
            {
                var m = Controllers.PollMenu(d);
                hold |= m.confirm;
                back |= m.back || m.start;
                hide |= m.remove || m.randomPool;
                clip |= m.add;
                faster += (m.stageNext ? 1 : 0) - (m.stagePrev ? 1 : 0);
                if (Mathf.Abs(m.stick.x) > 0.6f) dir.x += (int)Mathf.Sign(m.stick.x);
                else if (Mathf.Abs(m.stick.y) > 0.6f) dir.y += (int)Mathf.Sign(m.stick.y);
            }
            dir = new Vector2Int(Mathf.Clamp(dir.x, -1, 1), Mathf.Clamp(dir.y, -1, 1));
            float now = Time.unscaledTime;
            bool step = dir != Vector2Int.zero && (dir != repHeld || now > repNext);
            if (step) repNext = now + (dir != repHeld ? 0.4f : 0.18f);
            repHeld = dir;
            if (hold || clip || hide || faster != 0 || step) repTouched = now;
            var mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4) repTouched = now;
            if (back) { HubSfx("menu_back", 0.6f); return true; }
            var r = game.watching;
            bool over = game.replayAt >= r.ticks.Count;
            if (hold)
            {
                if (over) game.SeekReplay(0);
                game.replayHold = !over && !game.replayHold;
                HubSfx(game.replayHold ? "pause" : "resume", 0.6f);
            }
            if (faster != 0)
            {
                int at = Mathf.Clamp(Array.IndexOf(RepSpeeds, game.replaySpeed) + faster, 0, RepSpeeds.Length - 1);
                game.replaySpeed = RepSpeeds[at];
                HubSfx("menu_move", 0.5f);
            }
            if (hide) { game.replayHud = !game.replayHud; HubSfx(game.replayHud ? "toggle_on" : "toggle_off", 0.6f); }
            const int Five = 5 * 60;
            if (step && dir.x != 0)
            {
                game.SeekReplay(game.replayAt + dir.x * Five);
                if (dir.x < 0) game.replayHold = false;
                HubSfx("slide", 0.4f);
            }
            else if (step)
            {
                // the next (or last) knockout, three seconds before it
                int to = -1;
                foreach (var (t, _) in r.kos)
                {
                    int s = Mathf.Max(0, t - 180);
                    if (dir.y > 0 && s > game.replayAt + 10) { to = s; break; }
                    if (dir.y < 0 && s < game.replayAt - 60) to = s;
                }
                if (to >= 0) { game.SeekReplay(to); game.replayHold = false; HubSfx("tab", 0.5f); }
            }
            if (clip) { HubSfx("menu_select"); game.SaveClip(); }
            return false;
        }

        // The time line and its buttons, over the match (not in a clip of it).
        void DrawReplayBar()
        {
            if (Event.current.type != EventType.Repaint || game.ClipDone >= 0) return;
            float a = game.replayHold ? 1 : 1 - Mathf.Clamp01((Time.unscaledTime - repTouched - 2.5f) / 0.4f);
            if (a <= 0) return;
            var keep = GUI.matrix;
            var was = GUI.color;
            HubCanvas();
            GUI.color = new Color(1, 1, 1, a);
            var r = game.watching;
            float n = Mathf.Max(1, r.ticks.Count);
            var plate = new Rect(330, 116, 1260, 128);
            Slant(Grow(plate, 2), CardLean, A(LCyan, 0.8f));
            Slant(plate, CardLean, A(Hex("#081A33"), 0.94f));
            var state = new Rect(plate.x, plate.y, 190, plate.height);
            Slant(state, CardLean, LAmber);
            FitText(Inset(state, 0.08f, 0.1f), game.replayHold ? "PAUSED" : RepSpeedNames[Mathf.Max(0, Array.IndexOf(RepSpeeds, game.replaySpeed))], 62, TileInk, TextAnchor.MiddleCenter, false);
            var bar = new Rect(plate.x + 330, plate.y + 24, 750, 22);
            HText(new Rect(plate.x + 206, bar.y - 16, 110, 54), Length(game.replayAt), 40, Color.white, TextAnchor.MiddleRight);
            HText(new Rect(bar.xMax + 18, bar.y - 16, 110, 54), Length(r.ticks.Count), 40, HSilver, TextAnchor.MiddleLeft);
            Slant(Grow(bar, 2), CardLean, A(LCyan, 0.8f));
            Slant(bar, CardLean, Hex("#0D2547"));
            Slant(new Rect(bar.x, bar.y, bar.width * game.replayAt / n, bar.height), CardLean, LAmber);
            foreach (var (t, p) in r.kos) Slant(new Rect(bar.x + bar.width * t / n - 3, bar.y - 6, 6, bar.height + 12), CardLean, HCoral);
            var pad = UsePadGlyphs ? HintPad() : null;
            var line = new Rect(plate.x + 190, plate.y + 66, plate.width - 200, 54);
            if (pad != null) KeyLine(line, 28, pad, Color.white, ("A", game.replayHold ? "PLAY" : "PAUSE"), ("LB", ""), ("RB", "SPEED"), ("D-PAD", "SKIP"), ("Y", "SAVE CLIP"), ("SELECT", "HUD"), ("B", "BACK"));
            else KeyLine(line, 28, null, Color.white, ("SPACE", game.replayHold ? "PLAY" : "PAUSE"), ("Q", ""), ("E", "SPEED"), ("ARROWS", "SKIP"), ("C", "SAVE CLIP"), ("H", "HUD"), ("ESC", "BACK"));
            GUI.color = was;
            GUI.matrix = keep;
        }
    }
}
