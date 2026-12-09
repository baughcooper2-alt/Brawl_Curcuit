// =============================================================================
// GameUI.MoveStudio.cs - the test arena's pages (docs/VFX_ARENA.md, docs/MOVE_LAB.md):
//   * HOME: two big boxes, VFX ARENA and MOVE LAB (the way BRAWL opens its own page of boxes), over the match dimmed;
//   * MOVE LAB: two tabs, STUDIO (here) and IN A MATCH (the Move Lab panel beside the live match, GameUI.MoveLab.cs);
//   * the STUDIO: the fighter alone on a dark background on the right (Runtime/Arena/MoveStudio.cs), the controls on the
//     left: 1 pick an animation (every clip in the game, or the fighter's own made here), 2 shape it by dragging a hand /
//     foot / the body on the fighter (a key on the frame shown, smooth between keys), 3 the kind of move (punch, kick,
//     weapon, body, throw, special: what it hits like), 4 hit points (a fist / foot / knee / elbow / head / body on a frame),
//     5 save it and put it into one of the fighter's moves (Sim/Data/CustomAnims.cs SaveToMove); under the fighter the
//     playback (play once / loop / pause / a frame back or on / speed) and the timeline (keys, hit points, scrub).
// Labels stay plain enough for a kid to follow (docs/MOVE_LAB.md).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Arena;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        int arenaPage;                  // 0: HOME (the two boxes), 1: VFX ARENA, 2: MOVE LAB
        int labPage;                    // MOVE LAB: 0 STUDIO, 1 IN A MATCH
        readonly float[] homeHover = new float[2];
        GUIStyle homeTitle, homeCardTitle, homeCardText;

        string studioPart = "arm.r";    // the part being dragged / keyed
        int studioDrag;                 // 1: a part, 2: turning the camera, 3: moving it, 4: the timeline
        Vector3 studioDragAt;
        string studioHitPart = "fist.r";
        string studioMove;              // the move to put it in
        bool studioMatchLen = true, studioUseHits = true;
        int studioPickTab;              // 0: every animation, 1: the fighter's own made here
        Vector2 studioScroll, studioLibScroll;
        float studioContentH = 900;
        string studioStatus = "", studioName = "", studioNameFor;
        Rect studioView, studioBar;
        bool studioPicking;             // the fighter select open over the studio
        string gridFind = "";           // the fighter select's search
        Vector2 gridScroll;
        GUIStyle gridName, gridForm;

        static readonly (string id, string name, Color col)[] StudioParts =
        {
            ("arm.r", "RIGHT HAND", new Color(1f, 0.55f, 0.15f)), ("arm.l", "LEFT HAND", new Color(1f, 0.85f, 0.2f)),
            ("elbow.r", "RIGHT ELBOW", new Color(1f, 0.72f, 0.5f)), ("elbow.l", "LEFT ELBOW", new Color(1f, 0.93f, 0.55f)),
            ("leg.r", "RIGHT FOOT", new Color(0.35f, 0.95f, 0.4f)), ("leg.l", "LEFT FOOT", new Color(0.25f, 0.85f, 0.9f)),
            ("knee.r", "RIGHT KNEE", new Color(0.65f, 1f, 0.65f)), ("knee.l", "LEFT KNEE", new Color(0.6f, 0.95f, 1f)),
            ("torso", "TORSO (BEND)", new Color(0.7f, 0.5f, 1f)), ("chest", "UPPER BODY (BEND)", new Color(0.85f, 0.6f, 1f)),
            ("head", "HEAD (TURN)", new Color(1f, 1f, 1f)), ("lower", "LOWER BODY (TILT)", new Color(0.55f, 0.6f, 1f)),
            ("body", "MOVE WHOLE BODY", new Color(1f, 0.45f, 0.85f)),
        };

        // The parts this fighter's studio shows: the usual ones, or its profile's own list and names (Luxo's lamp:
        // ModelProfile.studioParts). Worked out each frame the studio's drawn.
        (string id, string name, Color col)[] studioPartsNow = StudioParts;

        (string id, string name, Color col)[] PartsFor(MoveStudio st)
        {
            var own = st.view?.Profile?.studioParts;
            if (own == null || own.Count == 0) return StudioParts;
            var list = new List<(string, string, Color)>();
            foreach (var (part, name) in own)
                foreach (var d in StudioParts) if (d.id == part) list.Add((part, name, d.col));
            return list.Count > 0 ? list.ToArray() : StudioParts;
        }

        // What dragging a part does, in plain words.
        static string PartHow(string id) => id.Split('.')[0] switch
        {
            "arm" => "the hand goes where you drag it and the arm bends to follow",
            "leg" => "the foot goes where you drag it and the leg bends to follow",
            "elbow" => "the elbow swings where you drag it; the hand stays as close as it can",
            "knee" => "the knee swings where you drag it; the foot stays as close as it can",
            "torso" => "the body bends forward, back or sideways from the waist",
            "chest" => "the body bends from the chest up (the head and arms go with it)",
            "head" => "the head tilts or turns toward where you drag it",
            "lower" => "the hips and legs tilt; the upper body stays as it was",
            _ => "the whole fighter moves (lunge, hop, duck)",
        };

        static bool SmallDot(string id) => id.StartsWith("elbow") || id.StartsWith("knee");

        static Color PartColor(string id)
        {
            foreach (var p in StudioParts) if (p.id == id) return p.col;
            return Color.white;
        }

        string PartLabel(string id)
        {
            foreach (var p in studioPartsNow) if (p.id == id) return p.name;
            return id;
        }

        // --- HOME ---------------------------------------------------------------------------------------------------------
        // The two tiles (the owner's pictures, StreamingAssets/ui/menu/arena_vfx.png / arena_movelab.png, from
        // tools/ui/src/arena/): dimmed until pointed at, then they grow, brighten and glow; a press squeezes them.
        static Texture2D homeVfxTex, homeLabTex;
        static bool homeTexTried;
        int homePress = -1;

        void DrawArenaHome(VfxArena arena, float w, float h)
        {
            if (homeTitle == null)
            {
                homeTitle = new GUIStyle(arenaTitle) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
                homeCardTitle = new GUIStyle(arenaTitle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
                homeCardText = new GUIStyle(arenaNote) { fontSize = 14, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(0.86f, 0.9f, 1f) } };
            }
            if (!homeTexTried)
            {
                homeTexTried = true;
                homeVfxTex = LoadUiTex("menu/arena_vfx.png");
                homeLabTex = LoadUiTex("menu/arena_movelab.png");
            }
            var ev = Event.current;
            if (ev.type == EventType.Repaint) arena.viewport = new Rect(0, 0, 1, 1);
            Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.015f, 0.04f, 0.86f), false);
            GUI.Label(new Rect(0, h * 0.05f, w, 50), "TEST ARENA", homeTitle);
            GUI.Label(new Rect(0, h * 0.05f + 48, w, 24), "What do you want to do?", new GUIStyle(arenaNote) { alignment = TextAnchor.MiddleCenter, fontSize = 15 });
            float gap = 70, side = Mathf.Min(h * 0.56f, (w - 120 - gap) / 2);
            float x0 = (w - side * 2 - gap) / 2, y0 = h * 0.18f;
            var tiles = new[]
            {
                (homeVfxTex, "VFX ARENA", "Try out hit sparks, sounds and effects.\nTune effect presets and watch them on a dummy.", new Color(0.25f, 0.85f, 1f)),
                (homeLabTex, "MOVE LAB", "Make your own moves and animations: drag a fighter's\nhands, elbows, feet, knees and body, pick where it hits,\nthen save it into one of their moves.", new Color(1f, 0.35f, 0.85f)),
            };
            var mouse = ev.mousePosition;
            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(x0 + i * (side + gap), y0, side, side);
                bool over = r.Contains(mouse);
                if (ev.type == EventType.Repaint) homeHover[i] = Mathf.MoveTowards(homeHover[i], over ? 1 : 0, Time.unscaledDeltaTime * 7);
                float k = Mathf.SmoothStep(0, 1, homeHover[i]);
                float scale = (1 + 0.05f * k) * (homePress == i && over ? 0.97f : 1);
                var rr = new Rect(r.center.x - side * scale / 2, r.center.y - side * scale / 2, side * scale, side * scale);
                var (tex, title, text, col) = tiles[i];
                var old = GUI.color;
                if (k > 0.01f) // a glow behind it
                {
                    GUI.color = new Color(col.r, col.g, col.b, 0.35f * k);
                    float g = rr.width * 0.18f;
                    GUI.DrawTexture(new Rect(rr.x - g, rr.y - g, rr.width + 2 * g, rr.height + 2 * g), Disc());
                }
                if (tex != null)
                {
                    GUI.color = new Color(0, 0, 0, 0.5f);
                    GUI.DrawTexture(new Rect(rr.x + 6, rr.y + 9, rr.width, rr.height), tex);
                    float lit = Mathf.Lerp(0.72f, 1f, k);
                    GUI.color = new Color(lit, lit, lit, 1);
                    GUI.DrawTexture(rr, tex);
                }
                else // (the pictures missing: a plain box with the name)
                {
                    GUI.color = old;
                    Fill(rr, new Color(0.06f, 0.08f, 0.16f, 0.97f));
                    Frame(rr, col, 3);
                    GUI.Label(new Rect(rr.x, rr.center.y - 20, rr.width, 40), title, homeCardTitle);
                }
                GUI.color = old;
                GUI.Label(new Rect(r.x - 30, r.yMax + 18, r.width + 60, 70), text, homeCardText);
                if (ev.type == EventType.MouseDown && ev.button == 0 && over) { homePress = i; ev.Use(); }
                else if (ev.type == EventType.MouseUp && homePress == i)
                {
                    homePress = -1;
                    if (over)
                    {
                        arenaPage = i + 1;
                        if (i == 1) labPage = 0;
                    }
                    ev.Use();
                }
            }
            GUI.Label(new Rect(0, y0 + side + 92, w, 22), "Each page has a ◄ HOME button to come back here.", new GUIStyle(arenaNote) { alignment = TextAnchor.MiddleCenter });
        }

        // HOME | STUDIO | IN A MATCH (both Move Lab pages).
        void LabPageTabs(float x, ref float y, float cw)
        {
            float hw = 74, tw = (cw - hw - 12) / 2;
            if (GUI.Button(new Rect(x, y, hw, 28), new GUIContent("◄ HOME", "Back to the start: VFX ARENA or MOVE LAB."), arenaTabStyle)) arenaPage = 0;
            if (GUI.Button(new Rect(x + hw + 6, y, tw, 28), new GUIContent("STUDIO", "The fighter on their own: make and change animations, frame by frame."), labPage == 0 ? arenaTabOn : arenaTabStyle)) labPage = 0;
            if (GUI.Button(new Rect(x + hw + 12 + tw, y, tw, 28), new GUIContent("IN A MATCH", "Change a move while the fighter does it on the dummy."), labPage == 1 ? arenaTabOn : arenaTabStyle)) labPage = 1;
            y += 34;
        }

        // --- the STUDIO -----------------------------------------------------------------------------------------------------
        void DrawStudio(VfxArena arena, float w, float h)
        {
            var st = arena.studio;
            arena.typing = true; // (the keyboard is the studio's: nobody moves in the match behind it)
            if (!st.Open || st.fighter != arena.fighter) { st.Show(arena.fighter); studioStatus = ""; }
            var doc = LabDoc(arena);
            studioPartsNow = PartsFor(st);
            if (Array.FindIndex(studioPartsNow, x => x.id == studioPart) < 0) studioPart = studioPartsNow[0].id;
            float lw = Mathf.Clamp(w * 0.36f, 380, 480);
            studioView = new Rect(lw + 16, 0, w - lw - 16, h);
            if (Event.current.type == EventType.Repaint)
            {
                st.viewport = new Rect(studioView.x / w, 0, studioView.width / w, 1);
                arena.viewport = st.viewport; // (the match's camera draws under the studio's there; the rest is dark)
            }
            if (studioPicking) // (the fighter select over everything: nothing under it takes a click)
            {
                string picked = FighterGrid(w, h, "PICK A FIGHTER TO WORK ON", arena.fighter);
                if (picked != null)
                {
                    studioPicking = false;
                    if (picked.Length > 0 && picked != arena.fighter) arena.SetFighter(0, picked);
                }
                return;
            }
            StudioKeys(st);
            StudioViewport(arena, st, doc, h);

            var r = new Rect(8, 8, lw, h - 16);
            GUI.Box(r, GUIContent.none, box);
            float x = r.x + 14, y = r.y + 10, cw = r.width - 28;
            LabPageTabs(x, ref y, cw);
            var def = GameData.Character(arena.fighter);
            if (GUI.Button(new Rect(x, y, 30, 30), "◄", button)) arena.CycleFighter(0, -1);
            if (GUI.Button(new Rect(x + 34, y, cw - 68, 30), new GUIContent(def.name.ToUpper() + "  ▾", "The fighter you're working on. Click to pick from all of them (◄ ► for the one before / after)."), buttonOn))
            { studioPicking = true; gridFind = ""; }
            if (GUI.Button(new Rect(x + cw - 30, y, 30, 30), "►", button)) arena.CycleFighter(0, 1);
            y += 36;
            if (!st.view?.IsModel ?? true) { GUI.Label(new Rect(x, y, cw, 60), "This fighter isn't a 3D model, so the studio can't pose them. Pick another with ◄ ►.", arenaNote); return; }

            const float tipH = 58;
            var area = new Rect(x, y, cw, r.yMax - 10 - tipH - 6 - y);
            float iw = area.width - 18;
            studioScroll = GUI.BeginScrollView(area, studioScroll, new Rect(0, 0, iw, studioContentH));
            float ry = 0;
            StudioQuick(arena, st, doc, iw, ref ry); // (GameUI.MoveRecipes.cs: a whole move from a recipe)
            StudioPick(st, doc, iw, ref ry);
            if (st.edit != null)
            {
                StudioShape(st, iw, ref ry);
                StudioType(st, iw, ref ry);
                StudioHits(st, iw, ref ry);
                StudioSave(arena, st, doc, iw, ref ry);
            }
            else
            {
                GUI.Label(new Rect(0, ry, iw, 64), "To make your own move: press MAKE MY OWN FROM THIS (or just drag one of the coloured dots on the fighter: a copy of this animation is made for you to change).", arenaNote);
                ry += 70;
            }
            GUI.EndScrollView();
            studioContentH = ry + 10;
            var tipBox = new Rect(x, r.yMax - 10 - tipH, cw, tipH);
            Fill(tipBox, new Color(0.02f, 0.03f, 0.08f, 0.6f));
            string tip = GUI.tooltip;
            GUI.Label(new Rect(tipBox.x + 8, tipBox.y + 4, tipBox.width - 16, tipBox.height - 8),
                      tip.Length > 0 ? tip : studioStatus.Length > 0 ? studioStatus : "Point at anything to see what it does.", tip.Length > 0 ? arenaTip : arenaNote);
        }

        // --- the fighter select (the Move Lab's, and the arena's YOU / THE DUMMY): every fighter's picture, name and emblem in
        // a grid over the whole screen, a search, the current one framed; the one clicked, "" for BACK / Esc, null while open.
        string FighterGrid(float w, float h, string title, string current)
        {
            if (gridName == null) gridName = new GUIStyle(arenaHead) { alignment = TextAnchor.MiddleCenter, fontSize = 12, normal = { textColor = Color.white } };
            if (gridForm == null) gridForm = new GUIStyle(arenaHead) { alignment = TextAnchor.MiddleCenter, fontSize = 10, normal = { textColor = new Color(0.02f, 0.08f, 0.02f) } };
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { ev.Use(); return ""; }
            arenaPick = new Rect(0, 0, w, h);
            Fill(arenaPick, new Color(0.01f, 0.015f, 0.04f, 0.9f), false);
            var r = new Rect(40, 30, w - 80, h - 60);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 20, r.y + 12, r.width - 420, 32), title, arenaTitle);
            GUI.Label(new Rect(r.xMax - 390, r.y + 16, 56, 24), "search", arenaLabel);
            GUI.SetNextControlName("fightergrid:find");
            gridFind = GUI.TextField(new Rect(r.xMax - 334, r.y + 14, 190, 26), gridFind, arenaField);
            if (GUI.Button(new Rect(r.xMax - 132, r.y + 12, 112, 30), new GUIContent("◄ BACK", "Close without changing (Esc)."), button)) return "";
            var ids = GameData.WithForms().FindAll(id => gridFind.Trim().Length == 0
                || GameData.Character(id).name.IndexOf(gridFind.Trim(), StringComparison.OrdinalIgnoreCase) >= 0 || id.Contains(gridFind.Trim().ToLowerInvariant())
                || (GameData.Character(id).formOf is string of0 && GameData.Character(of0).name.IndexOf(gridFind.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)); // ("ben": him and his aliens)
            var area = new Rect(r.x + 16, r.y + 54, r.width - 32, r.height - 66);
            const float gap = 8;
            int cols = Mathf.Max(3, Mathf.FloorToInt((area.width - 16 + gap) / (130 + gap)));
            float tw = (area.width - 16 - gap * (cols - 1)) / cols, th = tw * 428f / 512f + 24;
            int rows = (ids.Count + cols - 1) / cols;
            string picked = null;
            gridScroll = GUI.BeginScrollView(area, gridScroll, new Rect(0, 0, area.width - 16, rows * (th + gap)));
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                var def = GameData.Character(id);
                var t = new Rect(i % cols * (tw + gap), i / cols * (th + gap), tw, th);
                bool hover = t.Contains(mouse), on = id == current;
                var tr = hover ? new Rect(t.x - 3, t.y - 4, t.width + 6, t.height + 6) : t;
                var rim = on ? Neon : hover ? Sun : new Color(0.3f, 0.36f, 0.55f);
                Fill(tr, new Color(0.05f, 0.08f, 0.17f), false);
                var art = Portrait(id + "_tile") ?? Portrait(id);
                var pic = new Rect(tr.x + 2, tr.y + 2, tr.width - 4, tr.height - 26);
                if (art != null) GUI.DrawTexture(pic, art, ScaleMode.ScaleAndCrop);
                if (hover) Fill(pic, new Color(1, 1, 1, 0.1f), false);
                Fill(new Rect(tr.x + 2, tr.yMax - 24, tr.width - 4, 22), new Color(0.02f, 0.04f, 0.1f, 0.92f), false);
                Fill(new Rect(tr.x + 2, tr.yMax - 25, tr.width - 4, 2), rim, false);
                GUI.Label(new Rect(tr.x + 3, tr.yMax - 24, tr.width - 6, 22), def.name.ToUpper(), gridName);
                if (def.formOf != null) // (an alien form: a ribbon saying whose)
                {
                    string of = "FORM OF " + GameData.Character(def.formOf).name.ToUpper();
                    Fill(new Rect(tr.x + 2, tr.y + 2, tr.width - 4, 18), new Color(0.35f, 0.85f, 0.25f, 0.9f), false);
                    GUI.Label(new Rect(tr.x + 4, tr.y + 2, tr.width - 8, 18), of, gridForm);
                }
                float eb = Mathf.Round(Mathf.Clamp(tr.width * 0.2f, 18, 28));
                EmblemBadge(new Rect(tr.xMax - eb - 4, tr.y + 4, eb, eb), FighterEmblem(id), rim);
                if (on || hover) Outline(tr, rim, on ? 3 : 2);
                if (GUI.Button(tr, new GUIContent("", def.name), GUIStyle.none)) picked = id;
            }
            GUI.EndScrollView();
            if (ids.Count == 0) GUI.Label(new Rect(area.x, area.y + 20, area.width, 30), "No fighter's name has \"" + gridFind + "\" in it.", new GUIStyle(arenaNote) { alignment = TextAnchor.MiddleCenter });
            return picked;
        }

        // Space: play / pause; ← →  or , . : a frame back / on; Home / End: the first / last frame.
        void StudioKeys(MoveStudio st)
        {
            var ev = Event.current;
            if (ev.type != EventType.KeyDown || GUIUtility.keyboardControl != 0) return;
            switch (ev.keyCode)
            {
                case KeyCode.Space: StudioPlayPause(st); break;
                case KeyCode.LeftArrow: case KeyCode.Comma: StudioStep(st, -1); break;
                case KeyCode.RightArrow: case KeyCode.Period: StudioStep(st, 1); break;
                case KeyCode.Home: st.playing = false; st.frame = 0; break;
                case KeyCode.End: st.playing = false; st.frame = st.Frames - 1; break;
                default: return;
            }
            ev.Use();
        }

        static void StudioPlayPause(MoveStudio st)
        {
            if (st.playing) { st.playing = false; st.frame = st.Frame; }
            else { if (st.Frame >= st.Frames - 1 && !st.loop) st.frame = 0; st.playing = true; }
        }

        static void StudioStep(MoveStudio st, int d)
        {
            st.playing = false;
            st.frame = Mathf.Clamp(st.Frame + d, 0, st.Frames - 1);
        }

        bool StudioGui(MoveStudio st, Vector3 world, out Vector2 g)
        {
            var sp = st.WorldToScreen(world);
            float s = UnityEngine.Screen.height / 720f;
            g = new Vector2(sp.x / s, (UnityEngine.Screen.height - sp.y) / s);
            return sp.z > 0;
        }

        // A new animation's name: "my_<clip>", numbered past any taken.
        string StudioNewName(string from)
        {
            var mine = CustomAnims.Of(GameData.Dir, studioFighterId);
            string stem = "my_" + CustomAnims.CleanName(from ?? "move");
            if (stem.Length > 28) stem = stem.Substring(0, 28);
            string n = stem;
            for (int i = 2; mine.ContainsKey(n); i++) n = stem + "_" + i;
            return n;
        }

        string studioFighterId => game.arena?.studio.fighter;

        void StudioStartOwn(MoveStudio st, string from)
        {
            var a = st.MakeFrom(StudioNewName(from));
            if (a.baseClip == null) a.baseClip = st.view.StateClipName("idle");
            CustomAnims.Put(GameData.Dir, st.fighter, a);
            st.Edit(a);
            studioStatus = "Made \"" + a.name + "\": drag the coloured dots on the fighter to change it.";
        }

        // --- the right: the fighter, its dots, paths and hit points; the playback bar ----------------------------------------
        void StudioViewport(VfxArena arena, MoveStudio st, MoveLabDoc doc, float h)
        {
            var v = studioView;
            float s = UnityEngine.Screen.height / 720f;
            var ev = Event.current;
            var mouse = ev.mousePosition;
            studioBar = new Rect(v.x + 16, h - 96, v.width - 32, 86);
            bool inView = v.Contains(mouse) && !studioBar.Contains(mouse);
            Vector2 ToScreen(Vector2 g) => new Vector2(g.x * s, UnityEngine.Screen.height - g.y * s);

            // the dots (one per part) and the hit part's marker
            var handles = new List<(string id, Vector2 g, Vector3 w)>();
            foreach (var p in studioPartsNow)
                if (st.HandleNow(p.id) is Vector3 hw && StudioGui(st, hw, out var g)) handles.Add((p.id, g, hw));

            // mouse
            switch (ev.type)
            {
                case EventType.MouseDown when inView && ev.button == 0:
                {
                    int best = -1;
                    float bd = 16;
                    for (int i = 0; i < handles.Count; i++)
                    {
                        float d = Vector2.Distance(handles[i].g, mouse);
                        if (d < bd) { bd = d; best = i; }
                    }
                    if (best < 0) break;
                    studioPart = handles[best].id;
                    if (st.edit == null) StudioStartOwn(st, ClipLibrary.Split(st.clipRef ?? "move").name);
                    st.playing = false;
                    st.frame = st.Frame;
                    studioDragAt = handles[best].w;
                    studioDrag = 1;
                    ev.Use();
                    break;
                }
                case EventType.MouseDown when inView && (ev.button == 1 || ev.button == 2):
                    studioDrag = ev.button == 1 ? 2 : 3;
                    ev.Use();
                    break;
                case EventType.MouseDrag when studioDrag == 1:
                    if (st.ScreenToPlane(ToScreen(mouse), studioDragAt, out var nw))
                    {
                        st.Drag(studioPart, nw - studioDragAt);
                        studioDragAt = nw;
                    }
                    ev.Use();
                    break;
                case EventType.MouseDrag when studioDrag == 2:
                    st.Orbit(ev.delta.x);
                    ev.Use();
                    break;
                case EventType.MouseDrag when studioDrag == 3:
                    st.Pan(new Vector2(ev.delta.x, -ev.delta.y), v.height);
                    ev.Use();
                    break;
                case EventType.MouseUp when studioDrag != 0:
                    studioDrag = 0;
                    ev.Use();
                    break;
                case EventType.ScrollWheel when inView:
                    st.Zoom(Mathf.Pow(1.1f, -Mathf.Clamp(ev.delta.y, -6, 6)));
                    ev.Use();
                    break;
            }

            // help line
            GUI.Label(new Rect(v.x + 16, 10, v.width - 32, 20),
                      "Drag a coloured dot: hands, elbows, feet, knees, torso, hips  ·  right mouse: turn round  ·  middle mouse: move  ·  wheel: zoom  ·  space: play / pause  ·  ← →: a frame",
                      new GUIStyle(arenaNote) { wordWrap = false, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip });
            if (GUI.Button(new Rect(v.xMax - 128, 34, 112, 22), new GUIContent("RESET CAMERA", "Back to looking at the fighter from the side."), arenaTabStyle)) { st.yaw = 0; st.zoom = 1; st.pan = Vector2.zero; }
            if (GUI.Button(new Rect(v.xMax - 128, 58, 112, 22), new GUIContent(st.showPaths ? "PATHS: SHOWN" : "PATHS: HIDDEN", "Shows the line each moved part follows."), st.showPaths ? arenaTabOn : arenaTabStyle)) st.showPaths = !st.showPaths;

            if (ev.type == EventType.Repaint)
            {
                var e = st.edit;
                // paths: the dragged part's brightly, others dimly
                if (e != null && st.showPaths)
                    foreach (var p in studioPartsNow)
                    {
                        if (!st.paths.TryGetValue(p.id, out var path)) continue;
                        bool sel = p.id == studioPart;
                        bool keyed = e.keys.TryGetValue(p.id, out var kl) && kl.Count > 0;
                        if (!sel && !keyed) continue;
                        var col = p.col;
                        for (int i = 0; i < path.Length; i++)
                        {
                            if (!StudioGui(st, path[i], out var g)) continue;
                            bool isKey = e.KeyAt(p.id, i) != null;
                            float rad = isKey ? 6 : 2.2f;
                            Circle(g, rad, new Color(col.r, col.g, col.b, sel ? (isKey ? 1 : 0.75f) : 0.3f));
                            if (isKey && sel) Circle(g, 2.5f, Color.black);
                        }
                    }
                // hit points
                if (e != null)
                    for (int i = 0; i < e.hits.Count && i < st.hitWorld.Count; i++)
                    {
                        var hit = e.hits[i];
                        if (!StudioGui(st, st.hitWorld[i], out var g)) continue;
                        float px = StudioRadiusPx(st, st.hitWorld[i], (float)hit.r);
                        bool on = st.Frame >= hit.f && st.Frame < hit.f + hit.len;
                        var c = new Color(1f, 0.2f, 0.25f, on ? 0.95f : 0.45f);
                        var old = GUI.color;
                        GUI.color = c;
                        GUI.DrawTexture(new Rect(g.x - px, g.y - px, px * 2, px * 2), RingTex());
                        if (on) { GUI.color = new Color(1f, 0.2f, 0.25f, 0.25f); GUI.DrawTexture(new Rect(g.x - px, g.y - px, px * 2, px * 2), Disc()); }
                        GUI.color = old;
                        GUI.Label(new Rect(g.x + px + 2, g.y - 9, 160, 18), "HIT " + (i + 1) + " · frame " + hit.f, arenaNoteLine);
                    }
                // where a new hit point would go
                if (e != null && StudioGui(st, st.HitPartNow(studioHitPart), out var hg))
                {
                    Fill(new Rect(hg.x - 7, hg.y - 1, 14, 2), new Color(1, 0.3f, 0.3f, 0.9f), false);
                    Fill(new Rect(hg.x - 1, hg.y - 7, 2, 14), new Color(1, 0.3f, 0.3f, 0.9f), false);
                }
                // the dots
                foreach (var hd in handles)
                {
                    var col = PartColor(hd.id);
                    bool sel = hd.id == studioPart;
                    bool hover = Vector2.Distance(hd.g, mouse) < 16;
                    float rad = (sel ? 9 : 7) * (SmallDot(hd.id) ? 0.75f : 1);
                    if (hover || sel) Circle(hd.g, rad + 4, new Color(1, 1, 1, sel ? 0.9f : 0.6f));
                    Circle(hd.g, rad, col);
                    if (hover || sel) GUI.Label(new Rect(hd.g.x + 14, hd.g.y - 9, 140, 18), PartLabel(hd.id), arenaNoteLine);
                }
            }
            StudioBar(st);
        }

        static float StudioRadiusPx(MoveStudio st, Vector3 w, float r)
        {
            if (st.Cam == null) return r;
            var a = st.Cam.WorldToScreenPoint(w);
            var b = st.Cam.WorldToScreenPoint(w + st.Cam.transform.up * r);
            return Mathf.Max(4, Mathf.Abs(b.y - a.y) / (UnityEngine.Screen.height / 720f));
        }

        // Playback buttons over the timeline.
        void StudioBar(MoveStudio st)
        {
            var b = studioBar;
            Fill(b, new Color(0.02f, 0.03f, 0.07f, 0.88f));
            float x = b.x + 10, y = b.y + 8, bh = 26;
            int n = st.Frames;
            if (GUI.Button(new Rect(x, y, 34, bh), new GUIContent("|◄", "The first frame (Home)."), button)) { st.playing = false; st.frame = 0; }
            x += 36;
            if (GUI.Button(new Rect(x, y, 34, bh), new GUIContent("◄", "One frame back (← or ,)."), button)) StudioStep(st, -1);
            x += 36;
            if (GUI.Button(new Rect(x, y, 84, bh), new GUIContent(st.playing ? "II  PAUSE" : "▶  PLAY", "Play or pause (space). Pause to look at one frame and change it."), st.playing ? buttonOn : button)) StudioPlayPause(st);
            x += 86;
            if (GUI.Button(new Rect(x, y, 34, bh), new GUIContent("►", "One frame on (→ or .)."), button)) StudioStep(st, 1);
            x += 36;
            if (GUI.Button(new Rect(x, y, 34, bh), new GUIContent("►|", "The last frame (End)."), button)) { st.playing = false; st.frame = n - 1; }
            x += 44;
            if (GUI.Button(new Rect(x, y, 96, bh), new GUIContent("PLAY ONCE", "Plays it once from the start, then stops on the last frame."), arenaTabStyle)) { st.loop = false; st.frame = 0; st.playing = true; }
            x += 98;
            if (GUI.Button(new Rect(x, y, 96, bh), new GUIContent(st.loop ? "LOOP: ON" : "LOOP: OFF", "On: it plays again and again. Off: it stops at the end."), st.loop ? arenaTabOn : arenaTabStyle)) st.loop = !st.loop;
            x += 104;
            foreach (var (sp, label) in new[] { (0.1f, "1/10"), (0.25f, "1/4"), (0.5f, "1/2"), (1f, "1x") })
            {
                if (GUI.Button(new Rect(x, y, 40, bh), new GUIContent(label, "Playback speed (slow motion to see each part of it)."), Mathf.Approximately(st.speed, sp) ? arenaTabOn : arenaTabStyle)) st.speed = sp;
                x += 42;
            }
            GUI.Label(new Rect(x + 6, y, b.xMax - x - 16, bh), "frame " + st.Frame + " / " + (n - 1), arenaValueLeft);

            // the timeline
            var tr = new Rect(b.x + 14, b.y + 44, b.width - 28, 30);
            Fill(tr, new Color(0.08f, 0.1f, 0.18f, 1), false);
            float Fx(float f) => tr.x + tr.width * (n <= 1 ? 0 : f / (n - 1));
            var e = st.edit;
            if (Event.current.type == EventType.Repaint)
            {
                if (n <= 160) for (int i = 0; i < n; i++) Fill(new Rect(Fx(i) - 0.5f, tr.yMax - (i % 10 == 0 ? 10 : 5), 1, i % 10 == 0 ? 10 : 5), new Color(1, 1, 1, 0.25f), false);
                if (e != null)
                {
                    foreach (var hit in e.hits)
                        Fill(new Rect(Fx(hit.f), tr.y + 2, Mathf.Max(3, Fx(hit.f + hit.len - 1) - Fx(hit.f)), 8), new Color(1f, 0.25f, 0.3f, 0.9f), false);
                    foreach (var p in studioPartsNow)
                        if (e.keys.TryGetValue(p.id, out var kl))
                            foreach (var k in kl)
                            {
                                bool sel = p.id == studioPart;
                                float sz = sel ? 9 : 6;
                                Fill(new Rect(Fx(k.f) - sz / 2, tr.y + 13 - sz / 2 + 2, sz, sz), new Color(p.col.r, p.col.g, p.col.b, sel ? 1 : 0.5f), false);
                            }
                }
                float ph = Fx(st.playing ? st.frame : st.Frame);
                Fill(new Rect(ph - 1.5f, tr.y - 3, 3, tr.height + 6), Neon, false);
            }
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && tr.Contains(ev.mousePosition)) { studioDrag = 4; ev.Use(); }
            if (studioDrag == 4 && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag || ev.type == EventType.Used))
            {
                st.playing = false;
                st.frame = Mathf.Clamp(Mathf.Round((ev.mousePosition.x - tr.x) / Mathf.Max(1, tr.width) * (n - 1)), 0, n - 1);
                if (ev.type == EventType.MouseDrag) ev.Use();
            }
            if (studioDrag == 4 && ev.type == EventType.MouseUp) { studioDrag = 0; ev.Use(); }
        }

        // --- 1: pick an animation -------------------------------------------------------------------------------------------
        void StudioPick(MoveStudio st, MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("1  PICK AN ANIMATION", iw, ref ry)) return;
            var mine = CustomAnims.Of(GameData.Dir, st.fighter);
            float half = (iw - 6) / 2;
            if (GUI.Button(new Rect(0, ry, half, 24), new GUIContent("ALL ANIMATIONS", "Every animation in the game: the fighter's own and every other fighter's (they all fit the same skeleton)."), studioPickTab == 0 ? arenaTabOn : arenaTabStyle)) studioPickTab = 0;
            if (GUI.Button(new Rect(half + 6, ry, half, 24), new GUIContent("MY ANIMATIONS (" + mine.Count + ")", "The ones made here for this fighter."), studioPickTab == 1 ? arenaTabOn : arenaTabStyle)) studioPickTab = 1;
            ry += 28;
            string playing = st.edit != null ? "MINE: " + st.edit.name : st.clipRef != null ? ClipLabel(st.clipRef, doc?.profile ?? "") : "(nothing)";
            GUI.Label(new Rect(0, ry, iw, 20), new GUIContent("NOW: " + playing, "What the fighter is doing on the right."), arenaValueLeft);
            ry += 22;
            if (studioPickTab == 1)
            {
                if (mine.Count == 0) { GUI.Label(new Rect(0, ry, iw, 36), "None yet. Pick an animation in ALL ANIMATIONS and press MAKE MY OWN FROM THIS.", arenaNote); ry += 40; }
                var names = new List<string>(mine.Keys);
                names.Sort(StringComparer.Ordinal);
                foreach (var n in names)
                {
                    bool on = st.edit != null && st.edit.name == n;
                    if (GUI.Button(new Rect(0, ry, iw - 30, 22), new GUIContent(n + "   ·   " + mine[n].frames + " frames", "Open it to watch or change it."), on ? arenaItemOn : arenaItem)) st.Edit(mine[n]);
                    if (GUI.Button(new Rect(iw - 26, ry, 26, 22), new GUIContent("✕", "Delete this animation (moves using it go back to their own when the files are saved)."), arenaTabStyle))
                    {
                        CustomAnims.Remove(GameData.Dir, st.fighter, n);
                        if (on) st.PlayClip(st.view.StateClipName("idle"));
                        if (Application.isEditor) { try { CustomAnims.Save(GameData.Dir, st.fighter); } catch (Exception ex) { studioStatus = "Couldn't save: " + ex.Message; } }
                        studioStatus = "Deleted " + n + ".";
                        break;
                    }
                    ry += 24;
                }
            }
            else if (doc != null)
            {
                string picked = StudioLibrary(doc, iw, ref ry, st.clipRef);
                if (picked != null) st.PlayClip(picked);
            }
            ry += 4;
            if (GUI.Button(new Rect(0, ry, half, 26), new GUIContent(st.edit != null ? "+ MAKE A COPY" : "+ MAKE MY OWN FROM THIS", "Starts a new animation of your own from the one playing: then drag the dots to change it."), buttonOn))
                StudioStartOwn(st, st.edit != null ? st.edit.name : ClipLibrary.Split(st.clipRef ?? "move").name);
            if (GUI.Button(new Rect(half + 6, ry, half, 26), new GUIContent("+ START FROM STANDING", "A new animation that starts with the fighter just standing still: you make all the movement by dragging."), button))
            {
                var a = new CustomAnim { name = StudioNewName("move"), baseClip = st.view.StateClipName("idle"), baseFrom = 0, baseTo = 0, frames = 30 };
                CustomAnims.Put(GameData.Dir, st.fighter, a);
                st.Edit(a);
                studioPickTab = 1;
                studioStatus = "Made \"" + a.name + "\" from standing still: pause on a frame and drag the dots.";
            }
            ry += 32;
        }

        // A compact library list (search, kinds, whose); returns the clip clicked.
        string StudioLibrary(MoveLabDoc doc, float iw, ref float ry, string current)
        {
            string picked = null;
            GUI.Label(new Rect(0, ry, 52, 22), "search", arenaLabel);
            string typed = GUI.TextField(new Rect(54, ry, iw - 54 - 28, 22), libFind, arenaField);
            if (typed != libFind) libFind = typed;
            if (GUI.Button(new Rect(iw - 24, ry, 24, 22), new GUIContent("✕", "Clear the search."), arenaTabStyle)) libFind = "";
            ry += 26;
            float kw = (iw - 3 * 3) / 4;
            for (int k = 0; k < ClipLibrary.Kinds.Length; k++)
                if (GUI.Button(new Rect((k % 4) * (kw + 3), ry + (k / 4) * 24, kw, 22), ClipLibrary.Kinds[k], libKind == k ? arenaTabOn : arenaTabStyle)) libKind = k;
            ry += 50;
            var sources = LibSources();
            string src = libSource ?? doc.profile;
            int si = Math.Max(0, sources.IndexOf(src));
            GUI.Label(new Rect(0, ry, 40, 22), "from", arenaLabel);
            if (GUI.Button(new Rect(42, ry, 24, 22), "◄", button)) libSource = sources[(si - 1 + sources.Count) % sources.Count];
            string srcName = src.Length == 0 ? "ANY FIGHTER" : src == doc.profile ? "THEIR OWN" : ClipLibrary.SourceName(src).ToUpper();
            GUI.Label(new Rect(68, ry, iw - 68 - 26 - 70, 22), new GUIContent(srcName, "Whose animations to show."), arenaValue);
            if (GUI.Button(new Rect(iw - 24 - 70 - 2, ry, 24, 22), "►", button)) libSource = sources[(si + 1) % sources.Count];
            if (GUI.Button(new Rect(iw - 70, ry, 70, 22), new GUIContent("THEIR OWN", "Only this fighter's own animations."), arenaTabStyle)) libSource = doc.profile;
            ry += 26;
            var list = LibFiltered(doc.profile);
            var (curName, _) = ClipLibrary.Split(current);
            const float rowH = 22, listH = 210;
            var area = new Rect(0, ry, iw, listH);
            Fill(area, new Color(0.02f, 0.03f, 0.08f, 0.45f), false);
            studioLibScroll = GUI.BeginScrollView(area, studioLibScroll, new Rect(0, 0, iw - 18, list.Count * rowH));
            int first = Mathf.Max(0, (int)(studioLibScroll.y / rowH) - 1), last = Mathf.Min(list.Count, first + (int)(listH / rowH) + 3);
            for (int i = first; i < last; i++)
            {
                var e = list[i];
                string from = e.sources.Contains(doc.profile) ? "own" : ClipLibrary.SourceName(e.sources[0]);
                if (GUI.Button(new Rect(0, i * rowH, iw - 18, rowH - 2), new GUIContent(e.name + "   ·   " + from, "Play " + e.name + " on the fighter."), e.name == curName ? arenaItemOn : arenaItem))
                    picked = ClipLibrary.RefFor(e, doc.profile);
            }
            GUI.EndScrollView();
            ry += listH + 2;
            GUI.Label(new Rect(0, ry, iw, 16), list.Count + " animations  ·  click one to play it", arenaNote);
            ry += 18;
            return picked;
        }

        // --- 2: shape it ------------------------------------------------------------------------------------------------------
        void StudioShape(MoveStudio st, float iw, ref float ry)
        {
            if (!LabSection("2  SHAPE IT: DRAG THE DOTS", iw, ref ry)) return;
            var e = st.edit;
            if (studioNameFor != e.name) { studioName = e.name; studioNameFor = e.name; }
            GUI.Label(new Rect(0, ry, 52, 22), "name", arenaLabel);
            studioName = GUI.TextField(new Rect(54, ry, iw - 54 - 84, 22), studioName, arenaField);
            if (GUI.Button(new Rect(iw - 80, ry, 80, 22), new GUIContent("RENAME", "Give it this name."), arenaTabStyle))
            {
                string nn = CustomAnims.CleanName(studioName);
                var mine = CustomAnims.Of(GameData.Dir, st.fighter);
                if (nn != e.name && !mine.ContainsKey(nn))
                {
                    CustomAnims.Remove(GameData.Dir, st.fighter, e.name);
                    e.name = nn;
                    CustomAnims.Put(GameData.Dir, st.fighter, e);
                    studioStatus = "Renamed to " + nn + ". (A move using the old name needs it put in again: step 5.)";
                }
                studioName = studioNameFor = e.name;
            }
            ry += 26;
            if (LabNumber("st:frames", "length (frames)", "How long it lasts. 60 frames = 1 second.", e.frames, 4, 240, 1, true, iw, ref ry, out double nf)) { e.frames = (int)nf; st.dirty = true; }
            if (LabNumber("st:from", "start of the preset (%)", "Which part of the animation it's made from: where it starts (0 = the beginning).", e.baseFrom * 100, 0, 100, 1, true, iw, ref ry, out double bf)) { e.baseFrom = bf / 100; st.dirty = true; }
            if (LabNumber("st:to", "end of the preset (%)", "...and where it ends (100 = the end). Make start and end the same to hold one pose still.", e.baseTo * 100, 0, 100, 1, true, iw, ref ry, out double bt)) { e.baseTo = bt / 100; st.dirty = true; }
            ry += 4;
            GUI.Label(new Rect(0, ry, iw, 18), "WHICH PART TO MOVE", arenaHead);
            ry += 20;
            float bw = (iw - 6) / 2;
            var parts = studioPartsNow;
            int rows = (parts.Length + 1) / 2;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                bool lastAlone = i == parts.Length - 1 && parts.Length % 2 == 1;
                var rr = new Rect((i % 2) * (bw + 6), ry + (i / 2) * 26, lastAlone ? iw : bw, 24);
                if (GUI.Button(rr, new GUIContent(p.name, "Drag its dot on the fighter: " + PartHow(p.id) + "."), studioPart == p.id ? arenaTabOn : arenaTabStyle)) studioPart = p.id;
                Fill(new Rect(rr.x + 4, rr.y + 7, 10, 10), p.col);
            }
            ry += rows * 26 + 4;
            GUI.Label(new Rect(0, ry, iw, 64), "Pause on a frame, then drag the " + PartLabel(studioPart).ToLower() + "'s dot: " + PartHow(studioPart) + ". That makes a KEY on this frame. Make keys on other frames: it moves smoothly from key to key.", arenaNote);
            ry += 66;
            int f = st.Frame;
            var key = e.KeyAt(studioPart, f);
            if (key != null)
            {
                GUI.Label(new Rect(0, ry, iw, 18), "KEY ON FRAME " + f + "  (how far its dot moved, % of the fighter's height)", arenaHead);
                ry += 20;
                bool ch = false;
                if (LabNumber("st:k:ahead", "forward", "How far forward it's moved (minus: back).", key.ahead * 100, -150, 150, 1, false, iw, ref ry, out double na)) { key.ahead = na / 100; ch = true; }
                if (LabNumber("st:k:up", "up", "How far up it's moved (minus: down).", key.up * 100, -150, 150, 1, false, iw, ref ry, out double nu)) { key.up = nu / 100; ch = true; }
                if (LabNumber("st:k:side", "toward you", "Toward you (plus) or away from you (minus): the part dragging can't do.", key.side * 100, -150, 150, 1, false, iw, ref ry, out double ns)) { key.side = ns / 100; ch = true; }
                if (ch) st.dirty = true;
                if (GUI.Button(new Rect(0, ry, iw, 24), new GUIContent("DELETE THIS KEY", "Takes this frame's key away: it goes back to moving smoothly between the others."), button)) { e.RemoveKey(studioPart, f); st.dirty = true; }
                ry += 28;
            }
            else
            {
                if (GUI.Button(new Rect(0, ry, bw, 24), new GUIContent("+ KEY HERE", "Makes a key on this frame where the part is now (to hold it there)."), button))
                {
                    e.Offset(studioPart, f, out double a, out double u, out double sd);
                    e.SetKey(studioPart, f, a, u, sd);
                    st.dirty = true;
                }
                var before = e.keys.TryGetValue(studioPart, out var kl0) ? kl0.FindLast(k => k.f < f) : null;
                GUI.enabled = before != null;
                if (GUI.Button(new Rect(bw + 6, ry, bw, 24), new GUIContent("HOLD THE KEY BEFORE", "Copies the last key before this frame here, so it stays still from there to here."), button) && before != null)
                {
                    e.SetKey(studioPart, f, before.ahead, before.up, before.side);
                    st.dirty = true;
                }
                GUI.enabled = true;
                ry += 28;
            }
            if (e.keys.TryGetValue(studioPart, out var kl) && kl.Count > 0)
            {
                GUI.Label(new Rect(0, ry, iw, 18), "KEYS OF THE " + PartLabel(studioPart), arenaHead);
                ry += 20;
                foreach (var k in new List<CustomKey>(kl))
                {
                    GUI.Label(new Rect(0, ry, iw - 90, 22), "frame " + k.f + (k.f == f ? "  ◄ here" : ""), arenaValueLeft);
                    if (GUI.Button(new Rect(iw - 86, ry, 56, 22), new GUIContent("GO", "Go to that frame."), arenaTabStyle)) { st.playing = false; st.frame = k.f; }
                    if (GUI.Button(new Rect(iw - 26, ry, 26, 22), new GUIContent("✕", "Delete this key."), arenaTabStyle)) { e.RemoveKey(studioPart, k.f); st.dirty = true; }
                    ry += 24;
                }
            }
            if (Array.FindIndex(studioPartsNow, x => x.id.StartsWith("arm")) >= 0) StudioHands(st, iw, ref ry);
            if (GUI.Button(new Rect(0, ry, bw, 24), new GUIContent("CLEAR THIS PART", "Takes away every key of this part: it does just what the preset does."), arenaTabStyle)) { e.keys.Remove(studioPart); st.dirty = true; }
            if (GUI.Button(new Rect(bw + 6, ry, bw, 24), new GUIContent("CLEAR ALL PARTS", "Takes away every key: back to just the preset."), arenaTabStyle)) { e.keys.Clear(); st.dirty = true; }
            ry += 32;
        }

        // Hands open or shut on this frame (when the fighter's model can: finger bones, each hand any amount; a fists shape,
        // both hands at once).
        void StudioHands(MoveStudio st, float iw, ref float ry)
        {
            var e = st.edit;
            int kind = st.view?.HandKind ?? 0;
            int f = st.Frame;
            ry += 4;
            GUI.Label(new Rect(0, ry, iw, 18), "HANDS: OPEN OR SHUT (ON FRAME " + f + ")", arenaHead);
            ry += 20;
            if (kind == 0)
            {
                GUI.Label(new Rect(0, ry, iw, 34), "This fighter's hands can't open or shut: their model has no fingers to bend and no fist shape.", arenaNote);
                ry += 38;
                return;
            }
            var parts = kind == 2 ? new[] { ("hand.r", "RIGHT HAND"), ("hand.l", "LEFT HAND") } : new[] { ("hands", "BOTH HANDS") };
            if (kind == 1) { GUI.Label(new Rect(0, ry, iw, 32), "This fighter's model has one fist shape for both hands, so they open and shut together.", arenaNote); ry += 34; }
            float bw = (iw - 110 - 12) / 2;
            foreach (var (part, name) in parts)
            {
                double now = e.Grip(part, f) ?? -1;
                var key = e.GripAt(part, f);
                GUI.Label(new Rect(0, ry, 106, 24), name, arenaLabel);
                bool open = key != null && key.v < 0.5, shut = key != null && key.v >= 0.5;
                if (GUI.Button(new Rect(110, ry, bw, 24), new GUIContent("OPEN", "The hand open on this frame (a key: it stays open until the next hand key)."), open ? arenaTabOn : arenaTabStyle)) { e.SetGrip(part, f, 0); st.dirty = true; }
                if (GUI.Button(new Rect(110 + bw + 6, ry, bw, 24), new GUIContent(kind == 2 ? "SHUT" : "FISTS", "A fist on this frame (a key: it stays shut until the next hand key)."), shut ? arenaTabOn : arenaTabStyle)) { e.SetGrip(part, f, 1); st.dirty = true; }
                ry += 26;
                if (kind == 2 && key != null)
                {
                    if (LabNumber("st:grip:" + part, "how shut (%)", "0 = wide open, 100 = a tight fist, in between = half closed.", key.v * 100, 0, 100, 5, true, iw, ref ry, out double nv)) { key.v = nv / 100; st.dirty = true; }
                }
                string state = now < 0 ? "does what the animation does (no hand keys)" : now < 0.05 ? "open" : now > 0.95 ? "shut" : Mathf.RoundToInt((float)now * 100) + "% shut";
                GUI.Label(new Rect(0, ry, iw - 70, 20), "      now: " + state, arenaNote);
                if (key != null && GUI.Button(new Rect(iw - 66, ry, 66, 20), new GUIContent("✕ KEY", "Take this frame's hand key away."), arenaTabStyle)) { e.RemoveGrip(part, f); st.dirty = true; }
                ry += 22;
                if (e.grip.TryGetValue(part, out var gl) && gl.Count > 0)
                {
                    string keys = "      keys on frames: " + string.Join(", ", gl.ConvertAll(g => g.f + (g.v >= 0.5 ? " shut" : " open")));
                    GUI.Label(new Rect(0, ry, iw, 20), keys, arenaNote);
                    ry += 20;
                }
            }
            ry += 6;
        }

        // --- 3: what kind of move --------------------------------------------------------------------------------------------
        void StudioType(MoveStudio st, float iw, ref float ry)
        {
            if (!LabSection("3  WHAT KIND OF MOVE IS IT?", iw, ref ry)) return;
            var e = st.edit;
            float bw = (iw - 6) / 2;
            for (int i = 0; i < CustomAnims.Types.Length; i++)
            {
                var t = CustomAnims.Types[i];
                if (GUI.Button(new Rect((i % 2) * (bw + 6), ry + (i / 2) * 26, bw, 24), new GUIContent(t.name, t.tip + " Picking it sets the damage and launch below to a good start."), e.type == t.id ? arenaTabOn : arenaTabStyle))
                {
                    e.type = t.id;
                    e.dmg = t.dmg;
                    e.angle = t.angle;
                    e.power = 1;
                    studioHitPart = t.part;
                }
            }
            ry += 3 * 26 + 4;
            if (LabNumber("st:dmg", "damage (%)", "How much damage each hit point does.", e.dmg, 0, 40, 0.5, false, iw, ref ry, out double d)) e.dmg = d;
            if (LabNumber("st:angle", "launch angle", "Which way it sends them: 0 = straight forward, 45 = up and forward, 90 = straight up, 270 = straight down.", e.angle, 0, 361, 1, true, iw, ref ry, out double a)) e.angle = a;
            if (LabNumber("st:power", "launch power", "How hard it launches them: 1 = normal for this kind of move, 2 = twice as hard.", e.power, 0.2, 3, 0.05, false, iw, ref ry, out double p)) e.power = p;
            ry += 4;
        }

        // --- 4: hit points ----------------------------------------------------------------------------------------------------
        void StudioHits(MoveStudio st, float iw, ref float ry)
        {
            if (!LabSection("4  WHERE IT HITS (HIT POINTS)", iw, ref ry)) return;
            var e = st.edit;
            GUI.Label(new Rect(0, ry, iw, 34), "Go to the frame where it should hit, pick the part, and add a hit point. The red cross on the fighter shows where it goes.", arenaNote);
            ry += 36;
            int pi = Array.FindIndex(CustomAnims.HitParts, p => p.id == studioHitPart);
            if (pi < 0) pi = 0;
            if (GUI.Button(new Rect(0, ry, 26, 24), "◄", button)) studioHitPart = CustomAnims.HitParts[(pi - 1 + CustomAnims.HitParts.Length) % CustomAnims.HitParts.Length].id;
            GUI.Label(new Rect(28, ry, iw - 56, 24), new GUIContent(CustomAnims.PartName(studioHitPart), "The part that hits."), arenaValue);
            if (GUI.Button(new Rect(iw - 26, ry, 26, 24), "►", button)) studioHitPart = CustomAnims.HitParts[(pi + 1) % CustomAnims.HitParts.Length].id;
            ry += 28;
            if (GUI.Button(new Rect(0, ry, iw, 28), new GUIContent("+ ADD A HIT POINT ON FRAME " + st.Frame, "A hit at the " + CustomAnims.PartName(studioHitPart).ToLower() + " on this frame."), buttonOn))
            {
                var t = CustomAnims.Type(e.type);
                e.hits.Add(new CustomHit { f = st.Frame, part = studioHitPart, len = t.len, r = t.r });
                e.hits.Sort((p, q) => p.f.CompareTo(q.f));
                st.dirty = true;
            }
            ry += 34;
            for (int i = 0; i < e.hits.Count; i++)
            {
                var h = e.hits[i];
                GUI.Label(new Rect(0, ry, iw - 90, 22), "HIT " + (i + 1) + ": " + CustomAnims.PartName(h.part), arenaHead);
                if (GUI.Button(new Rect(iw - 86, ry, 56, 22), new GUIContent("GO", "Go to its frame."), arenaTabStyle)) { st.playing = false; st.frame = h.f; }
                if (GUI.Button(new Rect(iw - 26, ry, 26, 22), new GUIContent("✕", "Delete this hit point."), arenaTabStyle)) { e.hits.RemoveAt(i); st.dirty = true; break; }
                ry += 24;
                if (LabNumber("st:h:f" + i, "on frame", "The frame it starts hitting.", h.f, 0, e.frames - 1, 1, true, iw, ref ry, out double nf)) { h.f = (int)nf; st.dirty = true; }
                if (LabNumber("st:h:len" + i, "lasts (frames)", "How many frames it can hit for.", h.len, 1, 30, 1, true, iw, ref ry, out double nl)) h.len = (int)nl;
                if (LabNumber("st:h:r" + i, "size", "How big the hit is (the red circle). The fighter is about 50 tall.", h.r, 2, 30, 0.5, false, iw, ref ry, out double nr)) h.r = nr;
                ry += 4;
            }
            ry += 4;
        }

        // Puts the animation being made into the fighter's move (and saves both files in the editor); what it did, in words.
        string StudioPutIn(MoveStudio st, MoveLabDoc doc, string move, bool matchLen, bool useHits)
        {
            var e = st.edit;
            string reference = CustomAnims.Ref(st.fighter, e.name);
            CustomAnims.Put(GameData.Dir, st.fighter, e);
            string msg = CustomAnims.SaveToMove(doc, move, e, st.HitGame(), matchLen, useHits);
            string key = "custom_" + e.name;
            float impact = (float)e.Impact();
            if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var prof)) prof.moves[key] = (reference, impact);
            LabViews(st.fighter, v => { v.ForgetClip(reference); v.SetMoveClip(key, reference, impact); });
            if (Application.isEditor)
            {
                try { CustomAnims.Save(GameData.Dir, st.fighter); doc.Save(); msg += " Saved."; }
                catch (Exception ex) { msg += " Couldn't save: " + ex.Message; }
            }
            return msg;
        }

        // --- 5: save it, put it in a move ----------------------------------------------------------------------------------------
        void StudioSave(VfxArena arena, MoveStudio st, MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("5  SAVE IT TO A MOVE", iw, ref ry)) return;
            var e = st.edit;
            string reference = CustomAnims.Ref(st.fighter, e.name);
            float half = (iw - 6) / 2;
            if (Application.isEditor)
            {
                if (GUI.Button(new Rect(0, ry, iw, 26), new GUIContent("SAVE MY ANIMATION", "Keeps it (in custom_anims/" + st.fighter + ".json) so it's there next time."), button))
                {
                    try
                    {
                        CustomAnims.Save(GameData.Dir, st.fighter);
                        LabViews(st.fighter, v => v.ForgetClip(reference));
                        studioStatus = "Saved " + e.name + " (custom_anims/" + st.fighter + ".json).";
                    }
                    catch (Exception ex) { studioStatus = "Couldn't save: " + ex.Message; }
                }
                ry += 30;
            }
            else { GUI.Label(new Rect(0, ry, iw, 20), "Saving files works in the Unity editor (changes still show in this run).", arenaNote); ry += 22; }
            if (doc == null) return;
            var ids = doc.MoveIds();
            if (ids.Count == 0) return;
            if (studioMove == null || !ids.Contains(studioMove)) studioMove = ids.Contains(arena.testMove) ? arena.testMove : ids[0];
            GUI.Label(new Rect(0, ry, iw, 18), "PUT IT IN THIS MOVE", arenaHead);
            ry += 20;
            int mi = ids.IndexOf(studioMove);
            if (GUI.Button(new Rect(0, ry, 26, 26), "◄", button)) studioMove = ids[(mi - 1 + ids.Count) % ids.Count];
            GUI.Label(new Rect(28, ry, iw - 56, 26), new GUIContent(studioMove, "The fighter's move it goes into (◄ ► for another)."), arenaValue);
            if (GUI.Button(new Rect(iw - 26, ry, 26, 26), "►", button)) studioMove = ids[(mi + 1) % ids.Count];
            ry += 30;
            studioMatchLen = GUI.Toggle(new Rect(0, ry, iw, 22), studioMatchLen, new GUIContent("  make the move last " + e.frames + " frames, like my animation", "On: the move takes as long as your animation and strikes on your first hit point's frame. Off: it keeps its own timing."));
            ry += 24;
            bool isThrow = doc.Get(studioMove, "throw") is Dictionary<string, object>;
            studioUseHits = GUI.Toggle(new Rect(0, ry, iw, 22), studioUseHits, new GUIContent(isThrow ? "  let go of them at my first hit point" : "  use my hit points as its hit zones",
                isThrow ? "On: the throw lets go where (and when) your first hit point is, with your damage and launch." : "On: its hit zones become your hit points (with your damage and launch). Off: it keeps its own."));
            ry += 26;
            if (e.hits.Count == 0 && studioUseHits) { GUI.Label(new Rect(0, ry, iw, 20), "(No hit points yet: it keeps its own hit zones.)", arenaNote); ry += 22; }
            if (GUI.Button(new Rect(0, ry, iw, 30), new GUIContent("PUT IT IN " + studioMove.ToUpper(), "The move plays your animation from now on" + (Application.isEditor ? " (and it's saved into the fighter's files)." : ".")), buttonOn))
            {
                studioStatus = StudioPutIn(st, doc, studioMove, studioMatchLen, studioUseHits);
            }
            ry += 34;
            bool doable = arena.Moves().Contains(studioMove);
            GUI.enabled = doable;
            if (GUI.Button(new Rect(0, ry, iw, 28), new GUIContent("▶ TRY IT ON THE DUMMY", "Goes to IN A MATCH and the fighter does the move."), button))
            {
                labPage = 1;
                labMove = studioMove;
                arena.testMove = studioMove;
                arena.Attack(studioMove);
            }
            GUI.enabled = true;
            ry += 34;
        }
    }
}
