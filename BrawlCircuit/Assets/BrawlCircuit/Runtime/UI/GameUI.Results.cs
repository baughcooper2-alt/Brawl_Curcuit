// =============================================================================
// GameUI.Results.cs - the results screen, as in Smash Ultimate.
//
//   1. GAME! (GameUI.DrawMatch), then a quick wipe with a flash: one of four patterns, picked at random (slashing bars,
//      shutters, a burst of rays round a closing iris, a ripple of tiles).
//   2. The winner's victory (ResultsStage, VictorySequence: data/victories.json): their own entrance, celebration and final
//      pose, filling the screen, the next placed on the podiums beside them. "<FIGHTER> WINS!" along the bottom on the
//      celebration's strongest beat, with the announcer. A skips the cinematic to the final pose; once it's holding there
//      (looping), A goes on (a match of CPUs only goes on by itself).
//   3. A sweep in the winner's colour carries the victory off and the placings in: a card per player with a live picture
//      (the winners in their pose, the others applauding: ResultsStage.cardTex), dealt in one after another.
//   4. A: the stats. The cards go up to head a table: KOs, falls, self-destructs, then every other stat (up / down scrolls
//      them), the total under them and each player's OK. Each player presses A for theirs (CPUs are ready); once every
//      player is, it's back to the fighter select. B un-readies, or steps back to the placings.
// This file is what they do; GameUI.ResultsLook.cs is how they look.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float WipeIn = 0.22f, WipeOut = 0.3f, CpuHold = 3f; // (the wipe: 0.5 s; CPUs alone: on to the rankings 3 s into the hold)
        float resultsT0 = -1, panelsAt = -1;
        int wipeKind, lastWipe = -1;
        bool announced;
        int panelsSounded;            // rankings panels revealed (each with its sound)
        int[] page = new int[0];     // per port: 0 placing, 1 stats, 2 done
        float[] scroll = new float[0], scrollNext = new float[0], pageAt = new float[0];
        readonly System.Random wipeRng = new System.Random();
        float sweepAt = -1;                     // the red sweep from the victory to the placements (started at)
        const float SweepTime = 0.5f;           // across and away (the screens swap half way)
        bool[] ready = new bool[0];             // each player's OK on the stats

        public void ResultsReset()
        {
            resultsT0 = -1;
            panelsAt = -1;
            resPhase = resPrev = 0;
            resScroll = 0;
            holdSince = -1;
            announced = false;
            sweepAt = -1;
        }

        float ResultsTime => resultsT0 < 0 ? 0 : Time.unscaledTime - resultsT0;
        bool PanelsUp => panelsAt >= 0;

        void ResultsBegin(SimWorld w)
        {
            resultsT0 = Time.unscaledTime;
            panelsSounded = 0;
            do wipeKind = wipeRng.Next(4); while (wipeKind == lastWipe);
            lastWipe = wipeKind;
            MergeDuoStats(w);
            int n = w.fighters.Count;
            page = new int[n];
            scroll = new float[n];
            scrollNext = new float[n];
            pageAt = new float[n];
            ready = new bool[n];
            game.PlayUi("combat/launch_whoosh_2", 0.7f);
        }

        // M&M's: the partner's numbers added into its leader's, once (the results show the duo as one player).
        static void MergeDuoStats(SimWorld w)
        {
            foreach (var p in w.fighters)
            {
                if (!p.duoSecond || p.stats == null) continue;
                var a = w.fighters[p.duoMate].stats;
                var b = p.stats;
                a.damageDealt += b.damageDealt; a.damageTaken += b.damageTaken; a.kos += b.kos; a.falls += b.falls;
                a.selfDestructs += b.selfDestructs; a.healing += b.healing;
                a.peakDamage = System.Math.Max(a.peakDamage, b.peakDamage); a.launchDistance = System.Math.Max(a.launchDistance, b.launchDistance);
                a.attacks += b.attacks; a.attacksLanded += b.attacksLanded; a.grabs += b.grabs; a.throws += b.throws;
                a.ledgeGrabs += b.ledgeGrabs; a.projectiles += b.projectiles;
                p.stats = new FighterStats(); // (merged: not again)
            }
        }

        // --- Placings ---------------------------------------------------------------------------------
        // 1st, 2nd...: the winner (or winning team) first, then by stocks left, then who lasted longer (lost their last
        // stock later), then KOs. A time battle: by KOs (fewer falls ahead on the same: SimWorld.Score). In a team battle a
        // team shares its placing.
        internal static int[] Placings(SimWorld w)
        {
            int n = w.fighters.Count;
            double Key(Fighter f)
            {
                bool win = w.winnerTeam >= 0 ? f.team == w.winnerTeam : f.port == w.winner;
                if (w.timeBattle) return (win ? 1e9 : 0) + w.Score(f);
                return (win ? 1e9 : 0) + f.stocks * 1e6 + (f.outAt < 0 ? 9e5 : f.outAt) + f.stats.kos;
            }
            var place = new int[n];
            var players = w.fighters.FindAll(f => !f.duoSecond); // (an M&M's partner shares its leader's placing)
            if (w.teams)
            {
                var best = new Dictionary<int, double>();
                foreach (var f in players) best[f.team] = System.Math.Max(best.TryGetValue(f.team, out var b) ? b : double.MinValue, Key(f));
                var teams = new List<int>(best.Keys);
                teams.Sort((a, b) => best[b].CompareTo(best[a]));
                foreach (var f in players) place[f.port] = teams.IndexOf(f.team) + 1;
            }
            else
            {
                var order = new List<Fighter>(players);
                order.Sort((a, b) => Key(b).CompareTo(Key(a)));
                for (int i = 0; i < order.Count; i++) place[order[i].port] = i + 1;
            }
            foreach (var f in w.fighters) if (f.duoSecond) place[f.port] = place[f.duoMate];
            return place;
        }

        static string Ordinal(int p) => p == 1 ? "1st" : p == 2 ? "2nd" : p == 3 ? "3rd" : p + "th";

        string WinnerLine(SimWorld w)
        {
            if (w.winnerTeam >= 0) return "team_" + FighterView.TeamNames[w.winnerTeam % 4].ToLower() + "_wins";
            if (w.winner < 0) return null;
            var f = w.fighters[w.winner];
            return (f.baseChar ?? f.charId) + "_wins";
        }

        // --- Input (GameLoop.Update while the results are up): true once everyone's through ------------------------
        public bool ResultsTick()
        {
            var w = game.world;
            if (w == null || resultsT0 < 0) return false;
            float t = ResultsTime;
            var humans = new List<int>();
            for (int i = 0; i < game.players.Count && i < page.Length; i++) if (game.players[i].control != "cpu" && game.players[i].control != "net") humans.Add(i); // (online: each machine looks at its own)
            if (!PanelsUp)
            {
                // the victory: A skips the cinematic to the final pose, then (holding there) goes on to the rankings
                bool any = false;
                for (int i = 0; i < page.Length; i++) any |= PlayerInput(i, humans.Count <= 1).confirm; // (one human: any controller)
                var st = game.resultsStage;
                bool holding = st == null || st.Holding;
                if (any && t > WipeIn + 0.2f && !holding)
                {
                    st.Skip();
                    game.PlayUi("ui/pick_select", 0.45f);
                }
                else
                {
                    if (holding && holdSince < 0) holdSince = Time.unscaledTime;
                    // the podium stays up until someone presses A; only a match of CPUs alone goes on by itself
                    bool settled = humans.Count == 0 && holding && Time.unscaledTime - holdSince > (st == null ? 3.2f : 1.4f);
                    if (sweepAt >= 0)
                    {
                        // the sweep covering the screen: the placements come up under it, half way
                        if (Time.unscaledTime - sweepAt >= SweepTime * 0.5f)
                        {
                            panelsAt = resPhaseAt = Time.unscaledTime;
                            resPhase = 2;
                            resPrev = 0;
                            panelsSounded = 0;
                        }
                        return false;
                    }
                    if (!(any && t > WipeIn + 0.2f) && !settled) return false;
                    sweepAt = Time.unscaledTime;
                    game.PlayUi("ui/pick_select", 0.6f);
                }
                return false;
            }
            // the placements (A: anyone, on to the stats; CPUs alone go on by themselves), then the stats: each player's own
            // OK (A), B un-readies or steps back; once every player's OK is in, it's back to the fighter select
            bool noHumans = humans.Count == 0, go = false, back = false;
            int dir = 0;
            float since = Time.unscaledTime - resPhaseAt;
            var oks = new List<int>();
            var backs = new List<int>();
            // (one human: any controller, the keyboard or a click answers for them, whatever control the select gave them;
            // the placements go on for anyone's A)
            bool solo = humans.Count == 1;
            if (resPhase == 2 && !noHumans && !solo)
            {
                var (c0, _, _) = PlayerInput(0, true);
                if (c0) go = true;
            }
            foreach (int i in noHumans ? new List<int> { 0 } : humans)
            {
                var (c, b, d) = PlayerInput(i, noHumans || solo);
                if (c) { go = true; oks.Add(i); }
                if (b) { back = true; backs.Add(i); }
                if (d != 0) dir = d;
            }
            if (resPhase == 3 && dir != 0) ScrollStats(-dir);
            if (noHumans && since > CpuHold) go = true;
            if (since < 0.35f) return false; // (each step's move plays out first)
            if (resPhase == 2)
            {
                if (go)
                {
                    resPrev = 2;
                    resPhase = 3;
                    resPhaseAt = Time.unscaledTime;
                    resScroll = 0;
                    for (int i = 0; i < ready.Length; i++) ready[i] = !humans.Contains(i); // (CPUs are ready)
                    game.PlayUi("ui/pick_ready", 0.65f);
                }
                return false;
            }
            if (noHumans) return go;
            foreach (int i in oks)
                if (i < ready.Length && !ready[i]) { ready[i] = true; game.PlayUi("ui/pick_select", 0.6f); }
            if (back)
            {
                // B: a ready player takes their own OK back; with nobody ready, back to the placements
                bool any = false;
                foreach (int i in humans) if (i < ready.Length && ready[i]) any = true;
                if (any) { foreach (int i in backs) if (i < ready.Length) ready[i] = false; }
                else { resPrev = 3; resPhase = 2; resPhaseAt = Time.unscaledTime; }
                game.PlayUi("ui/menu_select", 0.7f);
                return false;
            }
            foreach (int i in humans) if (i < ready.Length && !ready[i]) return false;
            return true;
        }

        List<int> AllPorts()
        {
            var l = new List<int>();
            for (int i = 0; i < page.Length; i++) l.Add(i);
            return l;
        }

        static float Max(float[] a) { float m = 0; foreach (var v in a) m = Mathf.Max(m, v); return m; }

        // One player's A / B / up-down this frame, on their own controls (or anyone's, with no players at all).
        (bool confirm, bool back, int dir) PlayerInput(int port, bool anyone)
        {
            bool confirm = false, back = false;
            float stick = 0;
            var kb = Keyboard.current;
            string control = port < game.players.Count ? game.players[port].control : "cpu";
            void Pad(InputDevice d)
            {
                if (d == null) return;
                var mi = Controllers.PollMenu(d);
                confirm |= mi.confirm;
                back |= mi.back;
                if (Mathf.Abs(mi.stick.y) > Mathf.Abs(stick)) stick = mi.stick.y;
            }
            if (anyone)
            {
                foreach (var d in Controllers.Pads()) Pad(d);
                var mouse = Mouse.current;
                if (mouse != null) confirm |= mouse.leftButton.wasPressedThisFrame;
                if (kb != null)
                {
                    confirm |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame;
                    back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame;
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) stick = 1;
                    else if (kb.sKey.isPressed || kb.downArrowKey.isPressed) stick = -1;
                }
            }
            else if (control.StartsWith("pad:") && int.TryParse(control.Substring(4), out int id)) Pad(GameLoop.DeviceById(id));
            else if (Controllers.IsJoyConPair(control))
            {
                var (l, r) = Controllers.JoyConsOf(control);
                Pad(l);
                Pad(r);
            }
            else if (control == "kbA" && kb != null)
            {
                confirm = kb.jKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back = kb.kKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                stick = kb.wKey.isPressed ? 1 : kb.sKey.isPressed ? -1 : 0;
            }
            else if (control == "kbB" && kb != null)
            {
                confirm = kb.commaKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                back = kb.periodKey.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                stick = kb.upArrowKey.isPressed ? 1 : kb.downArrowKey.isPressed ? -1 : 0;
            }
            // the stick scrolls a row at a time (then repeats while held)
            int dir = Mathf.Abs(stick) > 0.6f ? (int)Mathf.Sign(stick) : 0;
            if (port < scrollNext.Length)
            {
                if (dir == 0) scrollNext[port] = 0;
                else if (Time.unscaledTime < scrollNext[port]) dir = 0;
                else scrollNext[port] = Time.unscaledTime + (scrollNext[port] == 0 ? 0.32f : 0.09f);
            }
            return (confirm, back, dir);
        }

        // --- Drawing ----------------------------------------------------------------------------------------------
        void DrawResults(SimWorld world, float w, float h)
        {
            if (resultsT0 < 0) ResultsBegin(world);
            float t = ResultsTime;
            if (t < WipeIn)
            {
                DrawWipe(t / WipeIn, true, w, h, world); // over the match: covering it
                return;
            }
            // the call lands on the victory's strongest beat (at once on a skip)
            var stg = game.resultsStage;
            if (!announced && (stg != null ? stg.WinsShown : t > WipeIn + 0.45f))
            {
                announced = true;
                var line = WinnerLine(world);
                if (line != null) game.Announce(line, "victory"); // (no "<fighter>_wins" recorded: VICTORY!)
                game.CrowdVictory(world.winner >= 0 ? world.fighters[world.winner].baseChar ?? world.fighters[world.winner].charId : null); // (the crowd's cheer and chant)
                game.ResultsJingle();
                // the winner's own line after it (voices.json "victory"; a one-on-one / free-for-all win)
                if (world.winnerTeam < 0 && world.winner >= 0) game.VictoryLine(world.fighters[world.winner].baseChar ?? world.fighters[world.winner].charId);
            }
            if (!PanelsUp) DrawShowcase(world, w, h, t - WipeIn);
            else DrawPlacements(world, w, h);
            if (t < WipeIn + WipeOut) DrawWipe((t - WipeIn) / WipeOut, false, w, h, world);
            // a sweep in the winner's colour, from the victory to the placements (they swap under it, half way)
            if (sweepAt >= 0)
            {
                float u = (Time.unscaledTime - sweepAt) / SweepTime;
                if (u < 1.05f)
                {
                    var m = GUI.matrix;
                    DrawSweep(Mathf.Clamp01(u * 2), Mathf.Clamp01(u * 2 - 1), game.reducedMotion, WinnerColor(world), Color.white);
                    GUI.matrix = m;
                }
            }
        }

        Color WinnerColor(SimWorld w) =>
            w.winnerTeam >= 0 ? TeamColor(w.winnerTeam) : w.winner >= 0 ? PortColor(w.winner) : Muted;

        // A filled rectangle turned `deg` about `pivot` (UI coordinates).
        static void RotFill(Rect r, float deg, Vector2 pivot, Color c)
        {
            var m = GUI.matrix;
            var p = new Vector3(pivot.x, pivot.y, 0);
            GUI.matrix = m * Matrix4x4.Translate(p) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, deg)) * Matrix4x4.Translate(-p);
            Fill(r, c, false);
            GUI.matrix = m;
        }

        // The wipe: k 0..1 covering the screen (cover) or uncovering it again; four patterns. A white flash at the turn.
        void DrawWipe(float k, bool cover, float w, float h, SimWorld world)
        {
            if (Event.current.type != EventType.Repaint) return;
            k = Mathf.Clamp01(k);
            var wc = WinnerColor(world);
            Color[] pal = { LNavy, LAmber, wc, LCyan, LCobalt };
            float diag = Mathf.Sqrt(w * w + h * h);
            switch (wipeKind)
            {
                case 0: // SLASH: slanted bars racing in from the right, on out to the left
                {
                    const int N = 9;
                    float band = diag / N * 1.25f;
                    for (int i = 0; i < N; i++)
                    {
                        float d = i * 0.055f, u = Mathf.Clamp01((k - d) / (1 - 0.055f * (N - 1)));
                        float e = cover ? 1 - Mathf.Pow(1 - u, 3) : u * u;
                        float x = cover ? Mathf.Lerp(w * 1.6f, -w * 0.3f, e) : Mathf.Lerp(-w * 0.3f, -w * 2.2f, e);
                        var r = new Rect(x, -h * 0.6f + i * band * 0.92f, w * 1.6f, band);
                        RotFill(r, -24, new Vector2(w / 2, h / 2), pal[i % pal.Length]);
                    }
                    break;
                }
                case 1: // SHUTTER: strips sliding in from alternate sides, then thinning away
                {
                    const int N = 12;
                    float sh = h / N;
                    for (int i = 0; i < N; i++)
                    {
                        float d = (i % 2 == 0 ? i : N - i) * 0.025f, u = Mathf.Clamp01((k - d) / 0.7f);
                        var c = i % 3 == 0 ? wc : i % 3 == 1 ? LNavy : LAmber;
                        if (cover)
                        {
                            float wv = w * (1 - Mathf.Pow(1 - u, 3));
                            Fill(new Rect(i % 2 == 0 ? 0 : w - wv, i * sh, wv, sh + 1), c, false);
                        }
                        else
                        {
                            float hv = (sh + 1) * (1 - u * u);
                            Fill(new Rect(0, i * sh + (sh - hv) / 2, w, hv), c, false);
                        }
                    }
                    break;
                }
                case 2: // BURST: rays fanning out round a closing iris, then thinning as it opens
                {
                    var c0 = new Vector2(w / 2, h / 2);
                    const int N = 22;
                    float spin = (cover ? k : 1 + k) * 70;
                    for (int i = 0; i < N; i++)
                    {
                        float len = diag * 0.6f * (cover ? Mathf.SmoothStep(0, 1, k * 1.3f) : 1);
                        float wid = diag * 0.16f * (cover ? 1 : 1 - k);
                        RotFill(new Rect(c0.x, c0.y - wid / 2, len, wid), i * 360f / N + spin, c0, pal[i % 3]);
                    }
                    float rad = diag * 0.55f * (cover ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 1.15f - 0.15f)) : 1 - Mathf.SmoothStep(0, 1, k));
                    Circle(c0, rad, LNavy);
                    Circle(c0, rad * 0.8f, new Color(wc.r * 0.5f, wc.g * 0.5f, wc.b * 0.5f));
                    break;
                }
                default: // RIPPLE: tiles popping in from the winner's side across the screen, popping out the same way
                {
                    const int C = 16, R = 9;
                    float cw = w / C, ch = h / R;
                    for (int y = 0; y < R; y++)
                        for (int x = 0; x < C; x++)
                        {
                            float d = (C - 1 - x + y * 0.6f) / (C + R * 0.6f) * 0.55f, u = Mathf.Clamp01((k - d) / 0.45f);
                            float s = cover ? Mathf.SmoothStep(0, 1, u) : 1 - Mathf.SmoothStep(0, 1, u);
                            var c = (x + y) % 2 == 0 ? wc : LNavy;
                            Fill(new Rect(x * cw + cw * (1 - s) / 2, y * ch + ch * (1 - s) / 2, cw * s + 1, ch * s + 1), c, false);
                        }
                    break;
                }
            }
            // the flash at the turn: brightest the moment it's covered
            float flash = cover ? Mathf.Clamp01((k - 0.8f) / 0.2f) : Mathf.Clamp01(1 - k / 0.3f);
            if (flash > 0) Fill(new Rect(0, 0, w, h), new Color(1, 1, 1, 0.85f * flash * flash), false);
        }

        string Name(Fighter f) => GameData.Character(f.baseChar ?? f.charId).name.ToUpper();
        bool PortCpu(int port) => port < game.players.Count && game.players[port].control == "cpu";
        // the label on a player's chip: CPU, their name tag, else P1 / P2...
        string PortTag(int port) => PortCpu(port) ? "CPU" : port < game.players.Count && !string.IsNullOrEmpty(game.players[port].tag) ? game.players[port].tag : "P" + (port + 1);

        static Texture2D grainTex;
        GUIStyle vicBanner; // (a Circuit Breaker's name: GameUI.Breaker.cs)

        // A film-grain pass over part of the screen (Cuphead's victory): speckled noise, jittering each frame (still with
        // Reduced Motion).
        void Grain(Rect r, bool still)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (grainTex == null)
            {
                const int N = 128;
                grainTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                var rng = new System.Random(7);
                var px = new Color[N * N];
                for (int i = 0; i < px.Length; i++)
                {
                    float v = (float)rng.NextDouble();
                    px[i] = v > 0.5f ? new Color(1, 0.95f, 0.85f, (v - 0.5f) * 0.5f) : new Color(0.1f, 0.07f, 0.04f, (0.5f - v) * 0.5f);
                }
                grainTex.SetPixels(px);
                grainTex.Apply();
            }
            float j = still ? 0 : Mathf.Floor(Time.unscaledTime * 24);
            var uv = new Rect(Mathf.Repeat(j * 0.37f, 1), Mathf.Repeat(j * 0.61f, 1), r.width / 128f / 1.5f, r.height / 128f / 1.5f);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.55f);
            GUI.DrawTextureWithTexCoords(r, grainTex, uv);
            GUI.color = old;
        }

        // --- Steps 3-4: the placements, then the stats --------------------------------------------------------------------
        // resPhase 2: the placements (resPrev 0: just in from the victory, the cards dealt in), 3: the stats (resPrev 2: in from
        // the placements, the cards making room). Every card is one design (CardW units wide, its height by how far it's turned
        // into a stats card) scaled to fit the row, centred under the title.
        int resPhase, resPrev;
        float resPhaseAt, holdSince = -1;
        int resScroll; const int resVisible = 9; // (the stats' rows: the first shown, how many fit)
        // The players in placing order (a winning team first), an M&M as one.
        List<Fighter> ByPlace(SimWorld world, int[] places)
        {
            var order = world.fighters.FindAll(f => !f.duoSecond);
            order.Sort((a, b) => places[a.port] != places[b.port] ? places[a.port].CompareTo(places[b.port]) : a.port.CompareTo(b.port));
            return order;
        }

        // The stats' rows scrolled (up / down, the mouse wheel), all the cards together, a row at a time.
        void ScrollStats(int by)
        {
            int was = resScroll;
            resScroll = Mathf.Clamp(resScroll + by, 0, Mathf.Max(0, StatRowCount - resVisible));
            if (resScroll != was) game.PlayUi("ui/menu_move", 0.35f);
        }

        static Rect LerpRect(Rect a, Rect b, float k) =>
            new Rect(Mathf.Lerp(a.x, b.x, k), Mathf.Lerp(a.y, b.y, k), Mathf.Lerp(a.width, b.width, k), Mathf.Lerp(a.height, b.height, k));

        // A nine-slice panel: the texture's `border` pixels kept at `screen` size round the edge, the middle stretched.
        static void Slice9(Rect r, Texture2D t, float border, float screen)
        {
            if (Event.current.type != EventType.Repaint || t == null) return;
            float bu = border / t.width, bv = border / t.height, s = Mathf.Min(screen, r.width / 2, r.height / 2);
            float[] xs = { r.x, r.x + s, r.xMax - s, r.xMax }, ys = { r.y, r.y + s, r.yMax - s, r.yMax };
            float[] us = { 0, bu, 1 - bu, 1 }, vs = { 1, 1 - bv, bv, 0 }; // (v from the top down: GUI's y runs down)
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    GUI.DrawTextureWithTexCoords(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t,
                        new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
        }

        const int StatRowCount = 16;

        // The stat rows, in order (one per StatRowCount).
        static List<(string, string)> StatRows(Fighter f, SimWorld w)
        {
            var s = f.stats;
            string Time(int frames) { int sec = frames / 60; return sec / 60 + ":" + (sec % 60).ToString("00"); }
            double acc = s.attacks > 0 ? System.Math.Min(100, 100.0 * s.attacksLanded / s.attacks) : 0;
            return new List<(string, string)>
            {
                ("KOs", s.kos.ToString()),
                ("Falls", s.falls.ToString()),
                ("Self-destructs", s.selfDestructs.ToString()),
                ("Damage given", s.damageDealt.ToString("0.0") + "%"),
                ("Damage taken", s.damageTaken.ToString("0.0") + "%"),
                ("Healing", s.healing.ToString("0.0") + "%"),
                ("Peak damage", s.peakDamage.ToString("0.0") + "%"),
                ("Launch distance", (s.launchDistance / 30.0).ToString("0.0") + " m"), // (about 30 game units a metre: a fighter's height)
                ("Ground time", Time(s.groundFrames)),
                ("Air time", Time(s.airFrames)),
                ("Accuracy", acc.ToString("0") + "%"),
                ("Attacks", s.attacks.ToString()),
                ("Grabs", s.grabs.ToString()),
                ("Throws", s.throws.ToString()),
                ("Ledge grabs", s.ledgeGrabs.ToString()),
                ("Projectiles", s.projectiles.ToString()),
            };
        }
    }
}
