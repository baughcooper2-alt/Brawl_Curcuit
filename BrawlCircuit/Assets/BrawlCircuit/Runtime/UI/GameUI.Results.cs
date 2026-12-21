// =============================================================================
// GameUI.Results.cs - the results screen, as in Smash Ultimate.
//
//   1. GAME! (GameUI.DrawMatch), then a quick wipe with a flash: one of four patterns, picked at random (slashing bars,
//      shutters, a burst of rays round a closing iris, a ripple of tiles).
//   2. The winner's victory (ResultsStage, VictorySequence: data/victories.json): their own entrance, celebration and final
//      pose, filling the screen over the fighter select's background, a bloom in their colour behind them. In the select's
//      lettering, top left: "<FIGHTER> WINS!" (or the team's) on the celebration's strongest beat, with the announcer, and
//      the sequence's name under it. The losers in small windows at the lower left, applauding. A skips the cinematic to
//      the final pose; once it's holding there (looping), A goes on (a match of CPUs only goes on by itself).
//   3. The red sweep of the main menu (the same slab and stripes, GameUI.Title DrawSweep) carries the victory off and the
//      placements in: a card per player in one centred row (Smash 4's): their port tag, a live picture (the winners in
//      their pose, the others applauding: ResultsStage.cardTex), name, PLAYER n / CPU n, and their big placing (laurels
//      round a 1), dealt in one after another and their placings popping in, over the fighter select's own background
//      (SelectBurst, a bloom behind each card in its colour). Sizes come from one card design scaled to fit: two big cards
//      for a one-on-one, up to eight smaller ones.
//   4. A: the stats. Each card makes room (its picture shorter), its rows come in one by one (KOs, falls, self-destructs,
//      then every other stat: up / down scrolls them), their numbers counting up, the total under them, and the placing
//      drops into the card's foot with the player's OK. Each player presses A for their OK (CPUs are ready); once every
//      player is, it's back to the fighter select. B un-readies, or steps back to the placements.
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
        GUIStyle resBig, resName, resPlace, resSmall, resRow, resRowVal, resTag, resCardNum, resCardName, resCardTag, resWinNum, resTotal;
        GUIStyle resHeadTag, resPill, resRank, resInfo, resOk;
        float sweepAt = -1;                     // the red sweep from the victory to the placements (started at)
        const float SweepTime = 0.5f;           // across and away (the screens swap half way)
        bool[] ready = new bool[0];             // each player's OK on the stats
        readonly List<Rect> resCards = new List<Rect>(); // where the cards were drawn (the background's blooms go behind them)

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
        static Color PlaceColor(int p) => p == 1 ? new Color(1f, 0.83f, 0.2f) : p == 2 ? new Color(0.82f, 0.86f, 0.94f) : p == 3 ? new Color(0.86f, 0.55f, 0.3f) : Muted;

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
            for (int i = 0; i < game.players.Count && i < page.Length; i++) if (game.players[i].control != "cpu") humans.Add(i);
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
            ResultStyles();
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
            // the main menu's red sweep, from the victory to the placements (they swap under it, half way)
            if (sweepAt >= 0)
            {
                float u = (Time.unscaledTime - sweepAt) / SweepTime;
                if (u < 1.05f)
                {
                    if (menuSet == null) LoadMenu();
                    var m = GUI.matrix;
                    DrawSweep(Mathf.Clamp01(u * 2), Mathf.Clamp01(u * 2 - 1), game.reducedMotion);
                    GUI.matrix = m;
                }
            }
        }

        void ResultStyles()
        {
            if (resBig != null) return;
            SelStyles(); // (the fighter select's lettering: the results are in the same look)
            resBig = new GUIStyle(selHead) { fontSize = 54 };
            resName = new GUIStyle(selName) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            resPlace = new GUIStyle(selHead) { fontSize = 84, alignment = TextAnchor.MiddleCenter };
            resSmall = new GUIStyle(h2) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Muted } };
            resRow = new GUIStyle(selRowLabel) { fontSize = 16, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.62f, 0.72f, 0.9f) } };
            resRowVal = new GUIStyle(selRowLabel) { fontSize = 19, alignment = TextAnchor.MiddleRight, normal = { textColor = Color.white } };
            resTag = new GUIStyle(selName) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            resCardNum = new GUIStyle(selHead) { fontSize = 78, alignment = TextAnchor.UpperLeft };
            resCardName = new GUIStyle(selName) { fontSize = 19 };
            resCardTag = new GUIStyle(selName) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            resWinNum = new GUIStyle(selHead) { fontSize = 150, alignment = TextAnchor.MiddleCenter };
            resTotal = new GUIStyle(selHead) { fontSize = 26, alignment = TextAnchor.MiddleRight };
            resHeadTag = new GUIStyle(selName) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            resPill = new GUIStyle(selName) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            resRank = new GUIStyle(selHead) { fontSize = 96, alignment = TextAnchor.MiddleCenter };
            resInfo = new GUIStyle(selName) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            resOk = new GUIStyle(selName) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            resArtNum = new GUIStyle(selHead) { fontSize = 58, alignment = TextAnchor.MiddleCenter };
            resArtName = new GUIStyle(selName) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            resArtPill = new GUIStyle(selName) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            resBanner = new GUIStyle(selHead) { fontSize = 92, alignment = TextAnchor.MiddleCenter };
        }
        GUIStyle resArtNum, resArtName, resArtPill, resBanner;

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
            Color[] pal = { Accent, Neon, Sun, wc, Accent2 };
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
                        var c = i % 3 == 0 ? wc : i % 3 == 1 ? Ink : Accent2;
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
                    Circle(c0, rad, Ink);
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
                            var c = (x + y) % 2 == 0 ? wc : Ink;
                            Fill(new Rect(x * cw + cw * (1 - s) / 2, y * ch + ch * (1 - s) / 2, cw * s + 1, ch * s + 1), c, false);
                        }
                    break;
                }
            }
            // the flash at the turn: brightest the moment it's covered
            float flash = cover ? Mathf.Clamp01((k - 0.8f) / 0.2f) : Mathf.Clamp01(1 - k / 0.3f);
            if (flash > 0) Fill(new Rect(0, 0, w, h), new Color(1, 1, 1, 0.85f * flash * flash), false);
        }

        // The background: dark, with the winner's colour slashed across behind them and rays turning slowly.
        void ResultsBackdrop(SimWorld world, float w, float h, float t)
        {
            var wc = WinnerColor(world);
            GUI.DrawTexture(new Rect(0, 0, w, h), Tex(new Color(0.03f, 0.035f, 0.08f)));
            if (Event.current.type == EventType.Repaint)
            {
                var c0 = new Vector2(w * 0.7f, h * 0.45f);
                for (int i = 0; i < 14; i++)
                    RotFill(new Rect(c0.x, c0.y - 40, w, 80), i * 360f / 14 + t * 6, c0, new Color(wc.r, wc.g, wc.b, 0.07f));
                RotFill(new Rect(w * 0.38f, -h * 0.4f, w * 0.18f, h * 1.8f), 18, new Vector2(w * 0.47f, h / 2), new Color(wc.r, wc.g, wc.b, 0.22f));
                RotFill(new Rect(w * 0.5f, -h * 0.4f, w * 0.05f, h * 1.8f), 18, new Vector2(w * 0.52f, h / 2), new Color(Accent.r, Accent.g, Accent.b, 0.35f));
            }
        }

        string Name(Fighter f) => GameData.Character(f.baseChar ?? f.charId).name.ToUpper();
        bool PortCpu(int port) => port < game.players.Count && game.players[port].control == "cpu";
        // the label on a player's chip: CPU, their name tag, else P1 / P2...
        string PortTag(int port) => PortCpu(port) ? "CPU" : port < game.players.Count && !string.IsNullOrEmpty(game.players[port].tag) ? game.players[port].tag : "P" + (port + 1);
        static float TagWidth(string tag, float min, float perChar) => Mathf.Max(min, min * 0.4f + tag.Length * perChar);

        GUIStyle vicWins, vicTitle, vicBanner;
        static Texture2D grainTex;

        // Step 2: the winner's victory over the whole screen (their own shot), the call and the sequence's name top left in the
        // select's lettering, the losers in windows at the lower left, the buttons lower right: all clear of the winner, who
        // stands right of centre.
        void DrawShowcase(SimWorld world, float w, float h, float t)
        {
            var stage = game.resultsStage;
            if (stage != null && stage.winnerTex != null)
            {
                // the victory set has no sky: the results background (the stadium at night) under it
                var bg = stage.HasSet ? Kit("results/background.png") : null;
                if (bg != null) GUI.DrawTexture(new Rect(0, 0, w, h), bg, ScaleMode.ScaleAndCrop);
                GUI.DrawTexture(new Rect(0, 0, w, h), stage.winnerTex, ScaleMode.ScaleAndCrop, bg != null);
            }
            else ResultsBackdrop(world, w, h, t);
            var vd = stage?.Victory;
            var wc = WinnerColor(world);
            var accent = vd != null ? vd.accent : wc;
            bool calm = game.reducedMotion;
            if (vd != null && vd.grain) Grain(new Rect(w * 0.36f, 0, w * 0.64f, h), calm);
            // a sequence that starts in the dark (Freddy's stage): dimmed, lit up again as its light comes on
            if (vd != null && vd.dim0 >= 0 && stage != null && !stage.Skipped && stage.SeqTime < vd.dim1 + 0.25f)
            {
                float d = stage.SeqTime < vd.dim1 ? 1 : 1 - (stage.SeqTime - vd.dim1) / 0.25f;
                Fill(new Rect(0, 0, w, h), new Color(0, 0, 0.02f, 0.72f * Mathf.Clamp01(d)), false);
            }
            SelStyles();
            vicWins ??= new GUIStyle(selHead) { fontSize = 66 };
            vicTitle ??= new GUIStyle(selName) { fontSize = 30 };
            vicBanner ??= new GUIStyle(selName) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
            // the select's frame: an angular cyan edge along the top left, diagonal light streaks off it
            Plate(new Rect(-40, 22, w * 0.5f, 6), new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.9f), SelEdge, 0);
            for (int i = 0; i < 3; i++)
                Plate(new Rect(w * (0.47f + i * 0.035f), 14 + i * 5, w * 0.018f, 22), new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.55f - i * 0.15f), SelEdge, 0, 0.9f);
            // the call: P1, a gold 1 in its laurels, the winner's name (or the team's), on the victory's beat
            bool shown = stage == null || stage.WinsShown;
            if (shown)
            {
                float since = stage == null ? t - 0.3f : stage.Skipped ? 9 : stage.SeqTime - stage.WinsAt;
                float k = calm ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(since / 0.22f));
                var banner = stage != null && stage.HasSet ? Kit("results/winner-banner.png") : null;
                if (banner != null) WinnerBanner(world, banner, w, h, k, calm);
                else WinnerBadge(world, new Vector2(40 - (1 - k) * 80, 80), calm ? 1 : Mathf.Lerp(1.25f, 1, k), k);
                if (vd != null && !string.IsNullOrEmpty(vd.title))
                    LeanText(new Rect(40, 312, w * 0.5f, 40), "\u201C" + vd.title.ToUpper() + "\u201D", vicTitle, Color.Lerp(accent, Color.white, 0.25f), 2f);
            }
            // banners a sequence puts up (Master Chief's OBJECTIVE COMPLETE): a holographic plate over the left side
            if (stage?.Banners != null)
                foreach (var (text, bt, dur, col) in stage.Banners)
                {
                    float u = Mathf.Clamp01((stage.SeqTime - bt) / Mathf.Max(0.01f, dur));
                    float a = Mathf.Min(1, Mathf.Min(u * 8, (1 - u) * 5));
                    if (!calm) a *= 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 40);
                    var r = new Rect(w * 0.06f, h * 0.42f, w * 0.34f, 64);
                    var old = GUI.color;
                    GUI.color = new Color(1, 1, 1, a);
                    Plate(r, new Color(col.r * 0.15f, col.g * 0.15f, col.b * 0.15f, 0.75f), col, 2);
                    LeanText(r, text, vicBanner, col, 1.5f);
                    GUI.color = old;
                }
            if (t > 0.6f && stage != null && !stage.Holding) Hints(h - 22, w - 160, ("A", "Skip"));
            else if (t > 0.6f && sweepAt < 0) Hints(h - 22, w - 160, ("A", "Continue"));
        }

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
        int resScroll, resVisible = 5; // (the stats' rows: the first shown, how many fit)
        const float CardW = 240, CardH1 = 480, CardGap = 22;
        // the placements card's height: the place-card art's shape (420 x 620) when it's there, else the drawn card's
        float CardH0 => Kit("results/place-card-1.png") != null ? CardW * 620f / 420f : 404;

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

        void DrawPlacements(SimWorld world, float w, float h)
        {
            var stage = game.resultsStage;
            var places = Placings(world);
            var order = ByPlace(world, places);
            int n = order.Count;
            bool calm = game.reducedMotion;
            float since = Time.unscaledTime - resPhaseAt;
            // how far into a stats card (0 placements, 1 stats), eased; and the deal (just in from the victory)
            float target = resPhase == 3 ? 1 : 0, from = resPrev == 3 ? 1 : resPrev == 2 && resPhase == 3 ? 0 : target;
            float km = calm ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(since / 0.45f));
            float stat = Mathf.Lerp(from, target, km);
            bool dealing = resPhase == 2 && resPrev == 0;
            var resBg = Kit("results/background.png");
            if (resBg != null) GUI.DrawTexture(new Rect(0, 0, w, h), resBg, ScaleMode.ScaleAndCrop);
            else SelectBackdrop(w, h); // (the fighter select's own background, its blooms behind the cards: RenderResultsBackdrop)
            ResultsTitle(world, w, h, dealing ? Mathf.Clamp01(since / 0.35f) : 1);
            // the cards: one design, scaled to fit the row (and the screen's height) and centred
            float cardH = Mathf.Lerp(CardH0, CardH1, stat);
            float top = 104, bottom = h - 46;
            float sc = Mathf.Min((w - 64 - CardGap * (n - 1)) / (n * CardW), (bottom - top) / cardH, 1.55f);
            float rowW = n * CardW * sc + (n - 1) * CardGap;
            float x0 = (w - rowW) / 2, y0 = top + (bottom - top - cardH * sc) / 2;
            // the rows that fit between the body's top (ResultCard: ry0 = 31 + artH + 74 + 2) and the Total bar (H - 104):
            // 5 at full size. (It was (cardH - 270) / 30 = 7, so Healing and Peak damage drew under Total and the placing.)
            resVisible = Mathf.Clamp(Mathf.FloorToInt((cardH - 104 - (Mathf.Lerp(200, 112, stat) + 107)) / 30), 3, StatRowCount);
            resCards.Clear();
            for (int i = 0; i < n; i++)
            {
                var f = order[i];
                var r = new Rect(x0 + i * (CardW * sc + CardGap), y0, CardW * sc, cardH * sc);
                // dealt in: up from below with a little overshoot, one after another, from the winner's on
                float di = 0.1f + 0.075f * i, pd = dealing && !calm ? Mathf.Clamp01((since - di) / 0.5f) : 1;
                if (dealing && pd > 0 && i >= panelsSounded) { panelsSounded = i + 1; game.PlayUi("ui/menu_move", 0.4f); }
                float lift = (1 - EaseOutBack(pd)) * 90 * sc, alpha = Mathf.SmoothStep(0, 1, pd * 1.6f);
                var rr = new Rect(r.x, r.y + lift, r.width, r.height);
                resCards.Add(rr);
                if (alpha <= 0.001f) continue;
                Texture img = stage != null && stage.cardTex.TryGetValue(f.port, out var ct) ? ct : (Texture)FighterPortrait(f);
                // the placing pops in once the card has landed
                float pp = dealing && !calm ? Mathf.Clamp01((since - di - 0.3f) / 0.4f) : 1;
                ScaledAbout(new Vector2(rr.x, rr.y), sc, () => ResultCard(new Vector2(rr.x, rr.y), f, places[f.port], img, alpha, pp, stat, since, world));
            }
            if (resPhase == 3 && Event.current.type == EventType.ScrollWheel)
            {
                ScrollStats(Event.current.delta.y > 0 ? 1 : -1);
                Event.current.Use();
            }
            if (resPhase == 3) Hints(h - 24, w / 2, ("A", "OK"), ("B", "Back"), ("▲▼", "More stats"));
            else Hints(h - 24, w / 2, ("A", "Stats"));
        }

        // The title, as the menus' plates: RESULTS slanted across the top left on a bar in the winner's colour, and the match's
        // rules and stage on a pill at the top right (Stock / 3 / the stage; Time / 2 min / the stage).
        void ResultsTitle(SimWorld world, float w, float h, float k)
        {
            var wc = WinnerColor(world);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, k);
            float slide = (1 - Mathf.SmoothStep(0, 1, k)) * -140;
            Plate(new Rect(-30 + slide, 24, 420, 52), new Color(wc.r * 0.75f, wc.g * 0.75f, wc.b * 0.75f, 0.95f), Color.clear, 0, 0.5f);
            Plate(new Rect(-30 + slide, 18, 380, 58), new Color(0.02f, 0.03f, 0.08f, 0.94f), SelEdge, 2, 0.5f);
            LeanText(new Rect(34 + slide, 16, 320, 62), resPhase == 3 ? "STATS" : "RESULTS", resBig, Color.white, 2.5f);
            string rules = world.timeBattle ? "TIME  /  " + Mathf.Max(1, game.Rules.minutes) + " MIN" : "STOCK  /  " + Mathf.Max(1, world.stocks);
            var st = GameData.Stage(world.stageId);
            string info = rules + "  /  " + (st != null ? st.name.ToUpper() : world.stageId.ToUpper());
            float iw = Mathf.Min(w * 0.5f, 60 + info.Length * 11.5f);
            var pill = new Rect(w - iw - 24 - slide, 26, iw, 40);
            Plate(pill, new Color(0.9f, 0.93f, 1f, 0.95f), Color.clear, 0, 0.35f);
            LeanText(pill, info, resInfo, new Color(0.08f, 0.1f, 0.22f), 0, 0.2f);
            GUI.color = old;
        }

        // A player's card, drawn in its own units from `o` (scaled by the caller): their port tag over a picture of them (live:
        // the winner posing, the others applauding), their name, PLAYER n / CPU n, then their placing big (laurels round a 1);
        // `stat` (0..1) turns it into the stats card: the picture shorter, the rows in, the total, and the placing down in the
        // card's foot with the player's OK.
        void ResultCard(Vector2 o, Fighter f, int place, Texture img, float alpha, float pop, float stat, float since, SimWorld world)
        {
            var pc = world.teams ? TeamColor(f.team) : PortColor(f.port);
            var old = GUI.color;
            // the owner's place-card art (results/place-card-<n>.png) for the placements, fading into the stats card
            var cardArt = Kit("results/place-card-" + Mathf.Clamp(place, 1, 4) + ".png");
            if (cardArt != null)
            {
                if (stat < 0.99f) ResultCardArt(o, f, place, img, alpha * (1 - stat), pop, cardArt, world);
                if (stat <= 0.01f) { GUI.color = old; return; }
                alpha *= stat;
            }
            GUI.color = new Color(1, 1, 1, alpha);
            float H = Mathf.Lerp(CardH0, CardH1, stat);
            Rect R(float x, float y, float ww, float hh) => new Rect(o.x + x, o.y + y, ww, hh);
            bool cpu = PortCpu(f.port), first = place == 1;
            bool okNow = f.port < ready.Length && ready[f.port];
            // their OK: a glow in their colour round the card (results/place-card-glow-p1 / -p2: P1 red, the rest blue)
            var glow = okNow && stat > 0.5f ? Kit(f.port == 0 ? "results/place-card-glow-p1.png" : "results/place-card-glow-p2.png") : null;
            if (glow != null) GUI.DrawTexture(R(-CardW * 20f / 420f, -H * 20f / 620f, CardW * 460f / 420f, H * 660f / 620f), glow);
            // the card: a shadow, the body, a glowing edge in their colour (gold, pulsing gently, round the winner's)
            Fill(R(8, 10, CardW, H), new Color(0, 0, 0, 0.4f), false);
            var panel = Kit("results/stats-panel.png");
            if (panel != null) Slice9(R(0, 0, CardW, H), panel, 48, 24);
            else Fill(R(0, 0, CardW, H), new Color(0.05f, 0.06f, 0.12f, 0.97f), false);
            var edge = first ? Color.Lerp(PlaceColor(1), Color.white, game.reducedMotion ? 0.2f : 0.2f + 0.2f * Mathf.Sin(Time.unscaledTime * 3)) : Color.Lerp(pc, Color.white, 0.25f);
            if (panel == null)
            {
                Frame(R(-3, -3, CardW + 6, H + 6), new Color(edge.r, edge.g, edge.b, 0.3f), 3);
                Frame(R(0, 0, CardW, H), edge, 2);
            }
            // the header: their port tag on a slanted chip, a stripe of their colour
            Fill(R(0, 0, CardW, 30), new Color(0.02f, 0.02f, 0.05f, 1), false);
            Fill(R(0, 28, CardW, 3), pc, false);
            var tagR = R(6, 4, TagWidth(PortTag(f.port), 64, 12), 22);
            Plate(tagR, pc, Color.white, 1, 0.3f);
            LeanText(tagR, PortTag(f.port), resHeadTag, Color.white, 1.2f);
            // the picture: their colour behind them (lighter at the top), streaks across it, them
            float artH = Mathf.Lerp(200, 112, stat);
            var art = R(0, 31, CardW, artH);
            Fill(art, new Color(pc.r * 0.42f, pc.g * 0.42f, pc.b * 0.42f, 1), false);
            Fill(new Rect(art.x, art.y, art.width, art.height * 0.45f), new Color(pc.r, pc.g, pc.b, 0.22f), false);
            if (Event.current.type == EventType.Repaint)
                for (int k = 0; k < 3; k++)
                    RotFill(new Rect(art.x + 30 + k * 70, art.y - 40, 16 + k * 6, art.height + 80), 24, new Vector2(art.x + 38 + k * 70, art.center.y), new Color(1, 1, 1, 0.05f));
            // their series' logo big and faint behind them (the card's picture is drawn over it: its backdrop is clear)
            LogoBehind(art, SeriesLogo(f.baseChar ?? f.charId), Color.white, 0.24f, 0.88f, 0.78f);
            if (img != null)
            {
                GUI.BeginGroup(art);
                // (the picture keeps its shape: as wide as the card, centred on them, cropped top and bottom)
                float ih = CardW * img.height / Mathf.Max(1f, img.width);
                GUI.DrawTexture(new Rect(0, (artH - ih) * 0.55f, CardW, ih), img, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }
            // the name bar and the PLAYER n / CPU n pill under it
            float ny = 31 + artH;
            Fill(R(0, ny, CardW, 34), new Color(0.01f, 0.01f, 0.03f, 0.96f), false);
            LeanText(R(10, ny, CardW - 20, 34), Name(f), resCardName, Color.white, 1.5f);
            var pill = R(18, ny + 40, CardW - 36, 26);
            Plate(pill, cpu ? new Color(0.32f, 0.34f, 0.42f, 1) : pc, Color.clear, 0, 0.3f);
            LeanText(pill, cpu ? "CPU " + (f.port + 1) : "PLAYER " + (f.port + 1), resPill, Color.white, 1.2f);
            float body = ny + 74;
            // the placing: big in the middle (placements), sliding down into the foot (stats)
            float ph = 84;
            var bigAt = new Vector2(CardW / 2, Mathf.Lerp(body + (H - body) * 0.5f, H - 38, stat));
            float bigScale = Mathf.Lerp(1, 0.52f, stat) * (1 + 0.9f * (1 - EaseOutBack(pop)));
            if (stat > 0.01f)
            {
                // the foot: their colour, the placing at the left, OK at the right (lit once they've pressed it)
                var foot = R(0, H - 66, CardW, 66);
                var fa = GUI.color;
                GUI.color = new Color(1, 1, 1, alpha * stat);
                Fill(foot, new Color(pc.r * 0.8f, pc.g * 0.8f, pc.b * 0.8f, 1), false);
                bool ok = okNow;
                var okR = R(CardW - 92, H - 50, 80, 34);
                var stamp = ok ? Kit("results/ready-stamp.png") : null;
                if (stamp != null) GUI.DrawTexture(R(CardW - 112, H - 62, 104, 52), stamp, ScaleMode.ScaleToFit);
                Plate(okR, ok ? Color.white : new Color(0, 0, 0, 0.35f), Color.clear, 0, 0.3f);
                LeanText(okR, ok ? "OK!" : "OK  Ⓐ", resOk, ok ? pc : Color.white, ok ? 0.5f : 1.2f);
                GUI.color = fa;
                bigAt.x = Mathf.Lerp(CardW / 2, 62, stat);
            }
            if (pop > 0)
            {
                var c = new Vector2(o.x + bigAt.x, o.y + bigAt.y);
                var pa = GUI.color;
                GUI.color = new Color(1, 1, 1, alpha * Mathf.Clamp01(pop * 2));
                ScaledAbout(c, bigScale, () =>
                {
                    if (first) Laurels(new Vector2(c.x, c.y + 4), 56 * Mathf.Lerp(0.6f, 1, EaseOutBack(pop)));
                    LeanText(new Rect(c.x - 70, c.y - ph * 0.62f, 140, ph * 1.24f), place.ToString(), resRank, PlaceColor(place == 4 ? 2 : place), 3.5f);
                });
                GUI.color = pa;
            }
            // the stats: rows in one by one, their numbers counting up, the total under them
            if (stat > 0.01f)
            {
                var rows = StatRows(f, world);
                float ry0 = body + 2, rowH = 30;
                float into = resPrev == 2 && resPhase == 3 ? since : 9;
                var sa = GUI.color;
                for (int i = 0; i < resVisible && resScroll + i < rows.Count; i++)
                {
                    int k = resScroll + i;
                    float ra = Mathf.Clamp01((into - 0.15f - 0.05f * i) / 0.25f) * stat;
                    if (ra <= 0) continue;
                    var (label, val) = rows[k];
                    float count = game.reducedMotion ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((into - 0.25f) / 0.6f));
                    if (k <= 2 && int.TryParse(val, out int iv)) val = Mathf.RoundToInt(iv * count).ToString();
                    if ((k == 1 || k == 2) && val != "0") val = "-" + val; // (falls and self-destructs count against)
                    GUI.color = new Color(1, 1, 1, alpha * ra);
                    var rr = R(8 + (1 - ra) * 18, ry0 + i * rowH, CardW - 16, rowH - 2);
                    if (k % 2 == 0) Fill(rr, new Color(1, 1, 1, 0.05f), false);
                    GUI.Label(new Rect(rr.x + 8, rr.y, rr.width, rr.height), label, resRow);
                    GUI.Label(new Rect(rr.x, rr.y, rr.width - 8, rr.height), val, resRowVal);
                }
                // a scroll bar when there's more
                if (rows.Count > resVisible)
                {
                    float area = resVisible * rowH, bh = area * resVisible / rows.Count, by = ry0 + (area - bh) * resScroll / Mathf.Max(1, rows.Count - resVisible);
                    GUI.color = new Color(1, 1, 1, alpha * stat);
                    Fill(R(CardW - 6, ry0, 3, area), new Color(1, 1, 1, 0.1f), false);
                    Fill(R(CardW - 7, by, 5, bh), pc, false);
                }
                // the total (KOs less falls), counting up too. A self-destruct is already one of the falls
                // (SimWorld counts both), so it is not taken off twice.
                var s = f.stats;
                int total = s.kos - s.falls;
                float ta = Mathf.Clamp01((into - 0.4f) / 0.3f) * stat;
                float tc = game.reducedMotion ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((into - 0.45f) / 0.6f));
                int shown = Mathf.RoundToInt(total * tc);
                GUI.color = new Color(1, 1, 1, alpha * ta);
                var tot = R(0, H - 66 - 38, CardW, 34);
                Fill(tot, new Color(0, 0, 0, 0.45f), false);
                GUI.Label(new Rect(tot.x + 14, tot.y, tot.width, tot.height), "Total", resRow);
                LeanText(new Rect(tot.x, tot.y, tot.width - 14, tot.height), (shown > 0 ? "+" : "") + shown, resTotal, Color.white, 2);
                GUI.color = sa;
            }
            GUI.color = old;
        }

        // The background for the placements and stats: the fighter select's own (SelectBurst, into its texture here), its
        // burst behind the row and a bloom in each player's colour behind their card. Still on Medium / Low performance, with
        // STILL picked for the select's background, or with Reduced Motion. (From GameLoop.Update, while the results are up.)
        public void RenderResultsBackdrop()
        {
            var w = game.world;
            if (w == null || !PanelsUp || resCards.Count == 0) return;
            if (burstMat == null)
            {
                var sh = Shader.Find("BrawlCircuit/SelectBurst");
                if (sh == null) return;
                burstMat = new Material(sh);
            }
            bool still = game.performance < GameLoop.PerformanceHigh || game.selectBgStill || game.reducedMotion;
            int sw = UnityEngine.Screen.width, sh2 = UnityEngine.Screen.height;
            int th = Mathf.Min(sh2, still ? StillLines : BurstLines), tw = Mathf.Max(1, Mathf.RoundToInt((float)th * sw / sh2));
            if (burstTex == null || !burstTex.IsCreated() || burstTex.width != tw || burstTex.height != th)
            {
                if (burstTex != null) { burstTex.Release(); UnityEngine.Object.Destroy(burstTex); }
                burstTex = new RenderTexture(tw, th, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                burstTex.Create();
                stillOf.x = -1;
            }
            const float hh = 720;
            float ww = sw * hh / sh2;
            var first = resCards[0];
            var last = resCards[resCards.Count - 1];
            var focus = new Vector4((first.x + last.xMax) * 0.5f / hh, first.center.y / hh, 0.85f, 0);
            if (still)
            {
                var layout = new Vector4(100 + resCards.Count, focus.x, focus.y, ww);
                if (layout == stillOf) return;
                stillOf = layout;
            }
            var order = ByPlace(w, Placings(w));
            for (int i = 0; i < 4; i++)
            {
                if (i >= resCards.Count || i >= order.Count) { blooms[i] = bloomCols[i] = Vector4.zero; continue; }
                var r = resCards[i];
                var f = order[i];
                blooms[i] = new Vector4(r.center.x / hh, r.center.y / hh, r.height * 0.85f / hh, i == 0 ? 1.2f : 0.7f);
                var c = Color.Lerp(SelEdge, w.teams ? TeamColor(f.team) : PortColor(f.port), 0.55f);
                bloomCols[i] = new Vector4(c.r, c.g, c.b, 1);
            }
            burstMat.SetFloat("_Aspect", ww / hh);
            burstMat.SetFloat("_T", still ? StillTime : Mathf.Repeat(Time.unscaledTime, 3600));
            burstMat.SetVector("_Focus", focus);
            burstMat.SetVectorArray("_Blooms", blooms);
            burstMat.SetVectorArray("_BloomCols", bloomCols);
            var was = RenderTexture.active;
            Graphics.Blit(Texture2D.whiteTexture, burstTex, burstMat);
            RenderTexture.active = was;
        }

        // A gold laurel wreath round a point (the 1's): two branches of leaves curving up from the bottom, drawn once into a
        // texture (each leaf an ellipse along its branch, a darker rim and midrib, a stem under them).
        static Texture2D laurelTex;

        static Texture2D LaurelTex()
        {
            if (laurelTex != null) return laurelTex;
            const int N = 256;
            var px = new Color[N * N];
            var gold = new Color(1f, 0.84f, 0.3f);
            var dark = new Color(0.55f, 0.33f, 0.04f);
            var leaves = new List<(Vector2 c, Vector2 dir, float len, float wid)>();
            var stem = new List<Vector2>();
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Deg2Rad * (252 - i * 14), sc = 1 - i * 0.05f;
                var on = new Vector2(128 + 92 * Mathf.Cos(a), 128 + 100 * Mathf.Sin(a)); // (the left branch: an arc up from the bottom)
                var radial = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var tan = new Vector2(92 * Mathf.Sin(a), -100 * Mathf.Cos(a)).normalized; // (along it, upward)
                stem.Add(on);
                foreach (int side in new[] { 1, -1 })
                {
                    var dir = (tan + radial * 0.75f * side).normalized;
                    leaves.Add((on + dir * 13 * sc, dir, 15 * sc, 6.2f * sc));
                }
            }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // both branches: the right one is the left mirrored
                    var p = new Vector2(x < N / 2 ? x : N - 1 - x, y); // (row 0 is the bottom)
                    var c = Color.clear;
                    for (int k = 0; k + 1 < stem.Count; k++)
                        if (SdCapsule(p, stem[k], stem[k + 1], 2.2f) < 0) c = dark;
                    foreach (var (lc, dir, len, wid) in leaves)
                    {
                        var d = p - lc;
                        float u = Vector2.Dot(d, dir) / len, v = (d.x * -dir.y + d.y * dir.x) / wid;
                        float e = u * u + v * v;
                        if (e > 1.08f) continue;
                        float edge = Mathf.Clamp01((1.08f - e) / 0.12f);
                        var col = Color.Lerp(gold, dark, Mathf.SmoothStep(0.55f, 1f, e) * 0.85f + (Mathf.Abs(v) < 0.12f ? 0.35f : 0));
                        col = Color.Lerp(col, Color.white, Mathf.Clamp01(0.35f - u) * 0.25f * (v > 0 ? 1 : 0)); // (a glint on one side)
                        col.a = edge;
                        c = Color.Lerp(c, col, edge);
                        c.a = Mathf.Max(c.a, edge);
                    }
                    px[y * N + x] = c;
                }
            laurelTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            laurelTex.SetPixels(px);
            laurelTex.Apply();
            return laurelTex;
        }

        static void Laurels(Vector2 c, float rad)
        {
            float s = rad * 1.45f;
            GUI.DrawTexture(new Rect(c.x - s, c.y - s, s * 2, s * 2), LaurelTex());
        }

        // Step 3's call: P1 tag, a gold 1 in its laurels and the winner's name on a slanted bar in their colour.
        void WinnerBadge(SimWorld world, Vector2 at, float scale, float alpha)
        {
            var wc = WinnerColor(world);
            string name = world.winnerTeam >= 0 ? FighterView.TeamNames[world.winnerTeam % 4].ToUpper() + " TEAM" : world.winner >= 0 ? Name(world.fighters[world.winner]) : "NO CONTEST";
            string tag = world.winnerTeam >= 0 ? "TEAM" : world.winner >= 0 ? PortTag(world.fighters[world.winner].port) : "";
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            ScaledAbout(at, scale, () =>
            {
                if (tag != "")
                {
                    var tr = new Rect(at.x, at.y + 40, 70, 44);
                    Plate(tr, wc, Color.white, 2, 0.3f);
                    LeanText(tr, tag, resCardTag, Color.white, 1.5f);
                }
                Laurels(new Vector2(at.x + 160, at.y + 70), 70);
                LeanText(new Rect(at.x + 100, at.y - 20, 140, 170), "1", resWinNum, PlaceColor(1), 4);
                // (a fighter's win: their emblem, big, before their name; a team's call has none)
                var winEmb = world.winnerTeam < 0 && world.winner >= 0 ? FighterEmblem(world.fighters[world.winner]) : null;
                float embW = winEmb != null ? EmblemWidth(winEmb, 66) + 10 : 0;
                var bar = new Rect(at.x - 10, at.y + 150, Mathf.Max(300, 40 + name.Length * 30) + embW, 76);
                Plate(new Rect(bar.x - 20, bar.y + 12, bar.width + 70, bar.height - 18), new Color(wc.r * 0.7f, wc.g * 0.7f, wc.b * 0.7f, 0.95f), Color.clear, 0, 0.6f);
                if (winEmb != null) DrawEmblem(new Rect(bar.x + 12, bar.y + 4, embW - 10, 66), winEmb, Color.white, Ink, 3f);
                LeanText(new Rect(bar.x + 14 + embW, bar.y, bar.width - embW, bar.height), name, resBig, Color.white, 3);
            });
            GUI.color = old;
        }

        // A placements card in the owner's art (results/place-card-<n>.png, 420 x 620, drawn CardW wide): the picture of them
        // in its portrait window, the placing in its number circle, their name and PLAYER n / CPU n in the bar under it
        // (the manifest's rects: portrait [48, 160, 324, 320], number circle (210, 85) r 45, stats [48, 488, 324, 88]).
        void ResultCardArt(Vector2 o, Fighter f, int place, Texture img, float alpha, float pop, Texture2D card, SimWorld world)
        {
            float u = CardW / 420f;
            Rect A(float x, float y, float ww, float hh) => new Rect(o.x + x * u, o.y + y * u, ww * u, hh * u);
            var pc = world.teams ? TeamColor(f.team) : PortColor(f.port);
            bool cpu = PortCpu(f.port);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(A(0, 0, 420, 620), card);
            var pr = A(48, 160, 324, 320);
            Fill(pr, new Color(pc.r * 0.35f, pc.g * 0.35f, pc.b * 0.35f, 0.85f), false);
            if (img != null)
            {
                GUI.BeginGroup(pr);
                float ih = pr.width * img.height / Mathf.Max(1f, img.width);
                GUI.DrawTexture(new Rect(0, (pr.height - ih) * 0.55f, pr.width, ih), img, ScaleMode.StretchToFill, true);
                GUI.EndGroup();
            }
            var tagR = A(58, 170, TagWidth(PortTag(f.port), 96, 20), 40);
            Plate(tagR, pc, Color.white, 1, 0.3f);
            LeanText(tagR, PortTag(f.port), resHeadTag, Color.white, 1.2f);
            var nr = A(48, 488, 324, 50);
            LeanText(nr, Name(f), resArtName, Color.white, 1.5f);
            LeanText(A(48, 534, 324, 36), cpu ? "CPU " + (f.port + 1) : "PLAYER " + (f.port + 1), resArtPill, Color.Lerp(pc, Color.white, 0.45f), 1.2f);
            if (pop > 0)
            {
                var c = new Vector2(o.x + 210 * u, o.y + 85 * u);
                GUI.color = new Color(1, 1, 1, alpha * Mathf.Clamp01(pop * 2));
                ScaledAbout(c, 1 + 0.9f * (1 - EaseOutBack(pop)), () =>
                    LeanText(new Rect(c.x - 45 * u, c.y - 45 * u, 90 * u, 90 * u), place.ToString(), resArtNum, Color.white, 2.5f));
            }
            GUI.color = old;
        }

        // The winner's call over the podium shot: the owner's banner plate (results/winner-banner.png, 1600 x 300) low in the
        // middle, "<NAME> WINS!" on it, sliding up as it lands.
        void WinnerBanner(SimWorld world, Texture2D banner, float w, float h, float k, bool calm)
        {
            string name = world.winnerTeam >= 0 ? FighterView.TeamNames[world.winnerTeam % 4].ToUpper() + " TEAM" : world.winner >= 0 ? Name(world.fighters[world.winner]) : "NO CONTEST";
            float bw = Mathf.Min(w * 0.62f, 1200), bh = bw * 300f / 1600f;
            float ease = calm ? 1 : Mathf.SmoothStep(0, 1, k);
            var r = new Rect((w - bw) / 2, h - bh - 70 + (1 - ease) * 60, bw, bh);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, k);
            GUI.DrawTexture(r, banner, ScaleMode.StretchToFill);
            resBanner.fontSize = Mathf.RoundToInt(bh * 0.4f);
            var noContest = world.winner < 0 && world.winnerTeam < 0 ? Kit("callouts/no-contest.png") : null;
            if (noContest != null) // (the UI motion pack's lettering: 1600 x 420)
            {
                float nh = bh * 1.05f, nw = nh * noContest.width / noContest.height;
                if (nw > bw * 0.9f) { nw = bw * 0.9f; nh = nw * noContest.height / noContest.width; }
                GUI.DrawTexture(new Rect(r.center.x - nw / 2, r.center.y - nh / 2, nw, nh), noContest);
            }
            else LeanText(new Rect(r.x + bw * 0.08f, r.y, bw * 0.84f, bh), world.winner >= 0 || world.winnerTeam >= 0 ? name + " WINS!" : name, resBanner, Color.white, 3);
            GUI.color = old;
        }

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
        const float PanelLean = 0.04f; // the rankings' tall panels lean a touch (the select's plates lean 0.25: too far for these)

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
