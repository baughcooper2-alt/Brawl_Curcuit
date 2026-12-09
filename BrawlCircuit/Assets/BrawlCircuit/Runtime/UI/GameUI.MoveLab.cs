// =============================================================================
// GameUI.MoveLab.cs - the Move Lab: the VFX arena's right panel on its MOVES tab (docs/MOVE_LAB.md). Your fighter's moves,
// changed while you watch them done on the dummy:
//   * the move (◄ ► or LIST: every move in their data), DO IT and REPEAT (done again and again as you change it), BOXES (the
//     2 key's hitboxes), where your fighter is in it now;
//   * ANIMATION: the clip it plays (◄ ► or LIST: every clip the model has), its impact point (where in the clip the hit
//     lands), its length and the frame the impact pose lands on;
//   * POSE: offsets turning a bone on top of the clip over some frames (a big body's arm swung out so the punch clears it);
//   * HITBOXES: every box's frames, place, size, damage, angle, knockback... (add, duplicate, remove);
//   * MORE SETTINGS: everything else in the move's data, nested parts too, and ADD SETTING for any setting a move can have.
// Every change goes into the move at once (MoveLabDoc rebuilds it: the next go uses it); SAVE writes the character's file
// and models.json (the Unity editor only), changing only what was changed; REVERT goes back to the saved files.
// Numbers: drag the slider, − / + for one step, or type the value.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BrawlCircuit.Arena;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        readonly Dictionary<string, MoveLabDoc> labDocs = new Dictionary<string, MoveLabDoc>();
        string labMove;      // the move being changed
        string labStatus = "";
        Vector2 labScroll;
        float labContentH = 600;
        readonly HashSet<string> labFolded = new HashSet<string> { "6  ALL OTHER SETTINGS (EXPERT)", "5  TWIST ONE BODY PART (EXTRA)", "1  PICK AN ANIMATION" }; // (the studio's library: QUICK START is the place to begin)
        readonly Dictionary<string, string> labTyping = new Dictionary<string, string>();
        int labPicking;      // a grid open over the 3D view: 1 the move, 2 the clip, 3 a pose bone (labPickIndex), 4 a setting to add
        int labPickIndex;
        const float LabRowH = 22;

        // What a setting is (shown at the bottom when the pointer's on it), its slider's range and step.
        struct LabSpec { public double min, max, step; public bool integer; public string tip; }
        static LabSpec S(double min, double max, double step, bool integer, string tip) => new LabSpec { min = min, max = max, step = step, integer = integer, tip = tip };

        static readonly Dictionary<string, LabSpec> LabBoxSpecs = new Dictionary<string, LabSpec>
        {
            ["start"] = S(0, 120, 1, true, "The frame this hit zone turns on. (60 frames = 1 second.)"),
            ["end"] = S(0, 120, 1, true, "The last frame the hit zone is there."),
            ["x"] = S(-60, 90, 0.5, false, "How far in front of the fighter the hit zone is. (He's about 50 tall.)"),
            ["y"] = S(-40, 110, 0.5, false, "How high up the hit zone is. 0 = his feet."),
            ["x2"] = S(-60, 90, 0.5, false, "Stretches the hit zone into a long shape: how far forward its other end goes."),
            ["y2"] = S(-40, 110, 0.5, false, "Stretches the hit zone: how high its other end is."),
            ["r"] = S(0, 50, 0.5, false, "How big the hit zone is."),
            ["dmg"] = S(0, 50, 0.5, false, "How much damage it does, in %."),
            ["angle"] = S(0, 361, 1, false, "Which way it sends them flying: 0 = straight forward, 45 = up and forward, 90 = straight up, 270 = straight down. 361 = a special angle that keeps them low on the ground."),
            ["bkb"] = S(0, 200, 1, false, "How hard it launches them, even at 0% damage."),
            ["kbg"] = S(0, 200, 1, false, "How much harder it launches as their damage % goes up."),
            ["fkb"] = S(0, 200, 1, false, "Launches the same amount no matter their damage %. 0 = off."),
            ["hitlag"] = S(0, 3, 0.05, false, "How long both fighters freeze when it hits. 1 = normal, 2 = twice as long (feels heavier)."),
            ["sdi"] = S(0, 3, 0.05, false, "How much the one getting hit can wiggle away during that freeze. 1 = normal."),
            ["shieldDmg"] = S(-20, 40, 0.5, false, "Extra damage it does to a shield."),
            ["group"] = S(0, 8, 1, true, "Hit zones in the same group can only hit someone once between them."),
            ["rehit"] = S(0, 60, 1, true, "For multi-hits: hits again every this many frames. 0 = hits once."),
            ["id"] = S(0, 9, 1, true, "If two hit zones touch at the same time, the lower number wins."),
        };

        static readonly Dictionary<string, LabSpec> LabMoveSpecs = new Dictionary<string, LabSpec>
        {
            ["total"] = S(1, 200, 1, true, "How long the whole attack lasts, in frames (60 = 1 second). After this he can move again."),
            ["animAt"] = S(-1, 200, 1, true, "The frame where the animation hits its strike pose. -1 = when the first hit zone turns on (best for most attacks)."),
            ["landingLag"] = S(0, 60, 1, true, "For air attacks: how many frames he's stuck if he lands in the middle of it."),
            ["chargeFrame"] = S(-1, 120, 1, true, "For smash attacks: the frame he holds while you charge it. -1 = it can't charge."),
            ["chargeMax"] = S(0, 180, 1, true, "The longest you can charge it, in frames."),
            ["chargeDmg"] = S(0, 2, 0.05, false, "How much extra damage a full charge adds (1 = double)."),
            ["traction"] = S(0, 1, 0.01, false, "How fast he slides to a stop during the attack."),
            ["airDrift"] = S(0, 3, 0.05, false, "How much you can steer him in the air during the attack."),
            ["ledgeGrabFrom"] = S(0, 120, 1, true, "From this frame he can grab a ledge."),
            ["armorFrom"] = S(0, 120, 1, true, "From this frame he can't be flinched (armour)."),
            ["armorTo"] = S(0, 120, 1, true, "...until this frame."),
        };

        static readonly string[] LabBoxOrder = { "start", "end", "x", "y", "x2", "y2", "r", "dmg", "angle", "bkb", "kbg", "fkb", "hitlag", "sdi", "shieldDmg" };
        static readonly HashSet<string> LabOwnSections = new HashSet<string> { "anim", "total", "animAt", "hitboxes", "viewBones", "swing", "reach" };

        MoveLabDoc LabDoc(VfxArena arena)
        {
            if (!labDocs.TryGetValue(arena.fighter, out var doc))
            {
                try { doc = labDocs[arena.fighter] = new MoveLabDoc(GameData.Dir, arena.fighter); }
                catch (Exception e) { labStatus = "Couldn't read their data: " + e.Message; return null; }
            }
            var ids = doc.MoveIds();
            if (labMove == null || !ids.Contains(labMove)) labMove = ids.Contains(arena.testMove) ? arena.testMove : ids.Count > 0 ? ids[0] : null;
            return doc;
        }

        FighterView LabView() => game.ViewOf(VfxArena.You);

        // --- the panel ----------------------------------------------------------------------------------------------------
        void DrawMoveLab(VfxArena arena, Rect r, float x, float y, float cw)
        {
            var doc = LabDoc(arena);
            float half = (cw - 6) / 2;
            if (doc == null || labMove == null) { GUI.Label(new Rect(x, y, cw, 60), labStatus, arenaNote); return; }
            var def = GameData.Character(arena.fighter);
            GUI.Label(new Rect(x, y, cw, 20), "MOVE LAB  ·  " + def.name.ToUpper(), arenaHead);
            y += 20;
            float hw = (cw - 6) / 2;
            if (GUI.Button(new Rect(x, y, hw, 26), new GUIContent("ATTACKS", "Change a move: its feel, where the arm goes, its clip, its hitboxes..."), labMode == 0 ? arenaTabOn : arenaTabStyle) && labMode != 0) { labMode = 0; arena.repeatState = null; }
            if (GUI.Button(new Rect(x + hw + 6, y, hw, 26), new GUIContent("STANCE", "How the fighter looks in everything that isn't an attack: standing, walking, running, jumping, falling..."), labMode == 1 ? arenaTabOn : arenaTabStyle) && labMode != 1) { labMode = 1; arena.repeatMove = false; }
            y += 30;
            if (labMode == 1) { DrawStance(arena, doc, r, x, y, cw); return; }
            GUI.Label(new Rect(x, y, cw, 30), "1. Pick an attack.  2. Turn on KEEP DOING IT.  3. Change things below: you'll see it on his next try.", arenaNote);
            y += 32;
            var ids = doc.MoveIds();
            int mi = ids.IndexOf(labMove);
            if (GUI.Button(new Rect(x, y, 26, 26), "◄", button)) labMove = ids[(mi - 1 + ids.Count) % ids.Count];
            if (GUI.Button(new Rect(x + 28, y, cw - 56 - 52, 26), new GUIContent(labMove, "The attack. Click to pick from all of them."), arenaTabOn)) { labPicking = 1; arenaPickScroll = Vector2.zero; }
            if (GUI.Button(new Rect(x + cw - 78, y, 26, 26), "►", button)) labMove = ids[(mi + 1) % ids.Count];
            if (GUI.Button(new Rect(x + cw - 50, y, 50, 26), "LIST", arenaTabStyle)) { labPicking = 1; arenaPickScroll = Vector2.zero; }
            y += 30;
            bool doable = arena.Moves().Contains(labMove);
            GUI.enabled = doable;
            if (GUI.Button(new Rect(x, y, half, 28), new GUIContent("▶ TRY IT", "He does the attack on the dummy."), buttonOn)) { arena.testMove = labMove; arena.Attack(labMove); }
            GUI.enabled = true;
            bool rep = arena.repeatMove && arena.testMove == labMove;
            if (GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent(rep ? "KEEP DOING IT: ON" : "KEEP DOING IT: OFF", "He does it again and again, so you see each change right away."), rep ? buttonOn : button))
            {
                arena.repeatMove = !rep;
                arena.testMove = labMove;
            }
            y += 32;
            if (!doable) { GUI.Label(new Rect(x, y, cw, 30), "This one only happens as part of another attack: try the attack that leads into it.", arenaNote); y += 32; }
            if (GUI.Button(new Rect(x, y, half, 24), new GUIContent(game.showDebug ? "HIT ZONES: SHOWN" : "HIT ZONES: HIDDEN", "Shows where attacks hit (and where he can be hit). Same as the 2 key."), game.showDebug ? arenaTabOn : arenaTabStyle))
                game.showDebug = !game.showDebug;
            var f = game.world?.fighters.Count > 0 ? game.world.fighters[VfxArena.You] : null;
            string now = f != null && f.move == labMove ? $"now on frame {f.stateFrame} of {Num(doc.Get(labMove, "total"), 0):0}" : "(not doing it now)";
            GUI.Label(new Rect(x + half + 6, y, half, 24), now, arenaValue);
            y += 28;
            LabSaveRow(arena, doc, x, ref y, cw);

            const float tipH = 58;
            var area = new Rect(x, y, cw, r.yMax - 10 - tipH - 6 - y);
            float iw = area.width - 18;
            labScroll = GUI.BeginScrollView(area, labScroll, new Rect(0, 0, iw, labContentH));
            float ry = 0;
            LabFeel(doc, iw, ref ry);
            LabReach(doc, iw, ref ry);
            LabAnimation(arena, doc, iw, ref ry);
            LabHitboxes(doc, iw, ref ry);
            LabPose(doc, iw, ref ry);
            LabMore(doc, iw, ref ry);
            GUI.EndScrollView();
            labContentH = ry + 10;
            var tipBox = new Rect(x, r.yMax - 10 - tipH, cw, tipH);
            Fill(tipBox, new Color(0.02f, 0.03f, 0.08f, 0.6f));
            string tip = GUI.tooltip;
            GUI.Label(new Rect(tipBox.x + 8, tipBox.y + 4, tipBox.width - 16, tipBox.height - 8),
                      tip.Length > 0 ? tip : "Point at a setting to see what it does. A change is in the move at once: DO IT (or REPEAT) to see it.", tip.Length > 0 ? arenaTip : arenaNote);
        }

        bool LabSection(string name, float iw, ref float ry)
        {
            bool folded = labFolded.Contains(name);
            if (GUI.Button(new Rect(0, ry + 2, iw, 20), (folded ? "▸  " : "▾  ") + name, arenaSection))
            {
                if (folded) labFolded.Remove(name);
                else labFolded.Add(name);
            }
            ry += 24;
            return !labFolded.Contains(name);
        }

        // SAVE / REVERT and the line saying whether anything's unsaved (both modes).
        void LabSaveRow(VfxArena arena, MoveLabDoc doc, float x, ref float y, float cw)
        {
            float half = (cw - 6) / 2;
            GUI.Label(new Rect(x, y, cw, 18), doc.Dirty ? "● You have changes that aren't saved yet" : "Everything is saved", arenaNote);
            y += 20;
            if (Application.isEditor)
            {
                if (GUI.Button(new Rect(x, y, half, 28), new GUIContent("SAVE", "Keep your changes: writes them into the game's files for " + arena.fighter + "."), doc.Dirty ? buttonOn : button) && doc.Dirty)
                {
                    try { doc.Save(); labStatus = "Saved to characters/" + arena.fighter + ".json and models.json."; }
                    catch (Exception e) { labStatus = "Couldn't save: " + e.Message; }
                }
            }
            else GUI.Label(new Rect(x, y, half, 28), "Saving works in the Unity editor.", arenaNote);
            if (GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent("UNDO ALL", "Throws away everything you changed since you last saved."), button) && doc.Dirty) LabRevert(doc);
            y += 32;
            if (labStatus.Length > 0) { GUI.Label(new Rect(x, y, cw, 30), labStatus, arenaNote); y += 30; }
        }

        // --- STANCE: every pose that isn't an attack ---------------------------------------------------------------------------
        int labMode;               // 0: attacks, 1: stance
        string labState = "*";     // the pose being changed ("*": all of them)
        Vector2 stanceScroll;
        float stanceContentH = 600;

        static readonly (string id, string name)[] StanceStates =
        {
            ("*", "ALL POSES (everything but attacks)"), ("idle", "standing"), ("combatIdle", "standing (ready)"), ("walk", "walking"),
            ("run", "running"), ("dash", "dash"), ("skid", "skidding to a stop"), ("turn", "turning round"), ("crouch", "crouching"),
            ("jumpSquat", "jump take-off"), ("air", "jumping"), ("airArc", "top of the jump"), ("djump", "double jump"), ("fall", "falling"),
            ("land", "landing"), ("shield", "shielding"), ("ledgeWait", "hanging on a ledge"), ("hitFront", "hit"), ("tumble", "tumbling"),
            ("dizzy", "dizzy"), ("lie", "lying down"), ("getUp", "getting up"), ("respawn", "respawning"),
        };

        static string StateName(string id)
        {
            foreach (var s in StanceStates) if (s.id == id) return s.name;
            return id;
        }

        void StanceChanged(MoveLabDoc doc)
        {
            if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var p)) ModelLibrary.ParseStance(p, doc.StanceRaw);
        }

        void DrawStance(VfxArena arena, MoveLabDoc doc, Rect r, float x, float y, float cw)
        {
            float half = (cw - 6) / 2;
            GUI.Label(new Rect(x, y, cw, 30), "1. Pick a pose.  2. Press SHOW IT.  3. Change how he looks in that pose.", arenaNote);
            y += 32;
            int si = Array.FindIndex(StanceStates, t => t.id == labState);
            if (GUI.Button(new Rect(x, y, 26, 26), "◄", button)) labState = StanceStates[(si - 1 + StanceStates.Length) % StanceStates.Length].id;
            if (GUI.Button(new Rect(x + 28, y, cw - 56 - 52, 26), new GUIContent(StateName(labState).ToUpper(), "The pose. Click to pick from all of them."), arenaTabOn)) { labPicking = 7; arenaPickScroll = Vector2.zero; }
            if (GUI.Button(new Rect(x + cw - 78, y, 26, 26), "►", button)) labState = StanceStates[(si + 1) % StanceStates.Length].id;
            if (GUI.Button(new Rect(x + cw - 50, y, 50, 26), "LIST", arenaTabStyle)) { labPicking = 7; arenaPickScroll = Vector2.zero; }
            y += 30;
            bool showing = arena.repeatState != null;
            if (GUI.Button(new Rect(x, y, half, 28), new GUIContent(showing ? "SHOWING: ON" : "SHOW IT", "He keeps doing this pose (walking, running, jumping...) so you can watch your changes."), showing ? buttonOn : button))
                arena.repeatState = showing ? null : labState == "*" ? "idle" : labState;
            if (showing && arena.repeatState != (labState == "*" ? "idle" : labState)) arena.repeatState = labState == "*" ? "idle" : labState;
            if (GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent(game.showDebug ? "HIT ZONES: SHOWN" : "HIT ZONES: HIDDEN", "Shows where he can be hit. Same as the 2 key."), game.showDebug ? arenaTabOn : arenaTabStyle))
                game.showDebug = !game.showDebug;
            y += 32;
            LabSaveRow(arena, doc, x, ref y, cw);

            const float tipH = 58;
            var area = new Rect(x, y, cw, r.yMax - 10 - tipH - 6 - y);
            float iw = area.width - 18;
            stanceScroll = GUI.BeginScrollView(area, stanceScroll, new Rect(0, 0, iw, stanceContentH));
            float ry = 0;
            string st = labState;
            // its clip (not for ALL)
            if (st != "*")
            {
                string clip = doc.StateClip(st, out bool fromRig);
                GUI.Label(new Rect(0, ry, iw, 18), new GUIContent("the animation for this pose" + (fromRig ? " (shared: changing it gives him his own)" : clip == null ? " (using the normal one)" : ""), "The animation he plays in this pose."), arenaLabel);
                ry += 18;
                string pickedS = LabClipRow("pose", clip, doc, iw, ref ry, out bool backS);
                if (pickedS != null) { StanceSetClip(doc, st, pickedS); labStatus = "Now playing " + ClipLabel(pickedS, doc.profile) + " for " + StateName(st) + "."; }
                if (backS && doc.SavedStateClip(st) is string ss) StanceSetClip(doc, st, ss);
                ry += LabRowH + 8;
            }
            var spec = doc.Stance(st) as Dictionary<string, object>;
            double ease = spec != null && spec.TryGetValue("ease", out var ev) && ev is double ed ? ed : 6;
            if (LabNumber("lab:stance:" + st + ":ease", "smoothness", "How smoothly your changes fade in when he gets into this pose. Bigger = smoother.", ease, 1, 30, 1, true, iw, ref ry, out double ne))
            { doc.SetStance(ne, st, "ease"); StanceChanged(doc); }
            ry += 4;

            // hands and feet
            GUI.Label(new Rect(0, ry, iw, 20), "MOVE A HAND OR FOOT", arenaHead);
            ry += 22;
            float qw = (iw - 9) / 4;
            (string label, string tip, (string limb, double ahead, double up, double side)[] add)[] quick =
            {
                ("ARMS OUT", "Both hands swung out wider round the body (a big belly, a broad chest).", new[] { ("arm.r", 0.0, 0.0, 6.0), ("arm.l", 0.0, 0.0, -6.0) }),
                ("GUARD UP", "Both hands up in front, a fighting guard.", new[] { ("arm.r", 4.0, 7.0, 0.0), ("arm.l", 4.0, 7.0, 0.0) }),
                ("HANDS DOWN", "Both hands lower, more relaxed.", new[] { ("arm.r", 0.0, -6.0, 0.0), ("arm.l", 0.0, -6.0, 0.0) }),
                ("WIDE STANCE", "The feet further apart, front and back.", new[] { ("leg.r", 5.0, 0.0, 0.0), ("leg.l", -5.0, 0.0, 0.0) }),
            };
            for (int q = 0; q < quick.Length; q++)
                if (GUI.Button(new Rect(q * (qw + 3), ry, qw, 24), new GUIContent("+ " + quick[q].label, quick[q].tip + " Change the amounts below."), button))
                {
                    foreach (var (limb, ahead, up, side) in quick[q].add)
                        doc.AppendStance(new Dictionary<string, object> { ["limb"] = limb, ["ahead"] = ahead, ["up"] = up, ["side"] = side }, st, "reach");
                    StanceChanged(doc);
                }
            ry += 30;
            var reach = doc.Stance(st, "reach") as List<object> ?? new List<object>();
            for (int i = 0; i < reach.Count; i++)
            {
                if (!(reach[i] is Dictionary<string, object> rc)) continue;
                double R(string k) => rc.TryGetValue(k, out var v) && v is double dv ? dv : 0;
                string limb = rc.TryGetValue("limb", out var lv) ? lv as string : "arm.r";
                Fill(new Rect(0, ry, iw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.25f), false);
                ry += 4;
                float lw = (iw - 34 - 9) / 4;
                for (int l = 0; l < Limbs.Length; l++)
                    if (GUI.Button(new Rect(l * (lw + 3), ry, lw, LabRowH), Limbs[l].name, Limbs[l].id == limb ? arenaTabOn : arenaTabStyle)) { doc.SetStance(Limbs[l].id, st, "reach", i, "limb"); StanceChanged(doc); }
                if (GUI.Button(new Rect(iw - 28, ry, 28, LabRowH), new GUIContent("✕", "Remove this."), arenaTabStyle)) { doc.RemoveStance(st, "reach", i); StanceChanged(doc); break; }
                ry += LabRowH + 4;
                string hand = limb.StartsWith("leg") ? "foot" : "hand";
                foreach (var (k, label, tip) in new[]
                         {
                             ("ahead", "forward / back", $"Slide right: the {hand} goes forward. Slide left: back. (He's about 50 tall.)"),
                             ("up", "up / down", $"Slide right: the {hand} goes higher. Slide left: lower."),
                             ("side", "out / in", $"Slide right: the {hand} moves out toward you. Slide left: tucks in behind."),
                         })
                    if (LabNumber($"lab:stance:{st}:reach{i}.{k}", label, tip, R(k), -40, 40, 0.5, false, iw, ref ry, out double nv)) { doc.SetStance(nv, st, "reach", i, k); StanceChanged(doc); }
                ry += 4;
            }
            ry += 6;

            // bone turns
            GUI.Label(new Rect(0, ry, iw, 20), "TWIST A BODY PART", arenaHead);
            ry += 22;
            var bones = LabView()?.PoseBones() ?? new List<string>();
            var turns = doc.Stance(st, "turns") as List<object> ?? new List<object>();
            for (int i = 0; i < turns.Count; i++)
            {
                if (!(turns[i] is Dictionary<string, object> tb)) continue;
                string bone = tb.TryGetValue("bone", out var bo) ? bo as string : "";
                int bi = bones.IndexOf(bone);
                Fill(new Rect(0, ry, iw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.25f), false);
                ry += 4;
                if (GUI.Button(new Rect(0, ry, 24, LabRowH), "◄", button) && bones.Count > 0) { doc.SetStance(bones[(bi - 1 + bones.Count) % bones.Count], st, "turns", i, "bone"); StanceChanged(doc); }
                if (GUI.Button(new Rect(26, ry, iw - 26 - 26 - 30, LabRowH), new GUIContent(BoneName(bone), "The body part (" + bone + "). Click to pick from all of them."), arenaTabOn)) { labPicking = 6; labPickIndex = i; arenaPickScroll = Vector2.zero; }
                if (GUI.Button(new Rect(iw - 54, ry, 24, LabRowH), "►", button) && bones.Count > 0) { doc.SetStance(bones[(bi + 1) % bones.Count], st, "turns", i, "bone"); StanceChanged(doc); }
                if (GUI.Button(new Rect(iw - 28, ry, 28, LabRowH), new GUIContent("✕", "Remove this turn."), arenaTabStyle)) { doc.RemoveStance(st, "turns", i); StanceChanged(doc); break; }
                ry += LabRowH + 3;
                var rot = tb.TryGetValue("rot", out var ro) ? ro as List<object> : null;
                for (int k = 0; k < 3; k++)
                {
                    double v = rot != null && rot.Count > k ? Num(rot[k], 0) : 0;
                    if (LabNumber($"lab:stance:{st}:turn{i}.{k}", "twist " + (k + 1), "Turns this body part. Try all three twists: which way each one goes depends on the body part.", v, -180, 180, 1, false, iw, ref ry, out double nv))
                    {
                        var nr = new List<object> { 0.0, 0.0, 0.0 };
                        for (int j = 0; j < 3; j++) nr[j] = rot != null && rot.Count > j ? Num(rot[j], 0) : 0.0;
                        nr[k] = nv;
                        doc.SetStance(nr, st, "turns", i, "rot");
                        StanceChanged(doc);
                    }
                }
                ry += 4;
            }
            if (GUI.Button(new Rect(0, ry, iw, 24), new GUIContent("+ TWIST A BODY PART", "Twist a body part (the head, the back, a shoulder...) in this pose."), button))
            {
                string b = bones.Contains("spine") ? "spine" : bones.Count > 0 ? bones[0] : "spine";
                doc.AppendStance(new Dictionary<string, object> { ["bone"] = b, ["rot"] = new List<object> { 0.0, 0.0, 0.0 } }, st, "turns");
                StanceChanged(doc);
            }
            ry += 30;
            if (spec != null && GUI.Button(new Rect(0, ry, iw, 22), new GUIContent("CLEAR THIS POSE", "Removes all your hand, foot and twist changes from this pose (the animation stays)."), arenaTabStyle))
            {
                doc.RemoveStance(st);
                StanceChanged(doc);
            }
            ry += 28;
            GUI.EndScrollView();
            stanceContentH = ry + 10;
            var tipBox = new Rect(x, r.yMax - 10 - tipH, cw, tipH);
            Fill(tipBox, new Color(0.02f, 0.03f, 0.08f, 0.6f));
            string tipNow = GUI.tooltip;
            GUI.Label(new Rect(tipBox.x + 8, tipBox.y + 4, tipBox.width - 16, tipBox.height - 8),
                      tipNow.Length > 0 ? tipNow : "ALL POSES changes every pose except attacks. Changes to one pose go on top. Attacks are changed in ATTACKS.", tipNow.Length > 0 ? arenaTip : arenaNote);
        }

        void StanceSetClip(MoveLabDoc doc, string state, string clip)
        {
            if (clip == null) return;
            doc.SetStateClip(state, clip);
            if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var p)) p.states[state] = clip;
            LabViews(doc.fighter, v => v.SetStateClip(state, clip));
        }

        // --- the animation library (every clip in the game: ClipLibrary) -------------------------------------------------------
        readonly HashSet<string> libOpen = new HashSet<string>();
        string libFind = "", libSource = null; // libSource null: his own clips (the first time), "" any
        int libKind;
        Vector2 libScroll;
        List<ClipLibrary.Entry> libCache;
        string libCacheKey;

        static string ClipLabel(string clipRef, string profile)
        {
            var (name, src) = ClipLibrary.Split(clipRef);
            return name + (src.Length > 0 && src != profile ? "  (from " + ClipLibrary.SourceName(src) + ")" : "");
        }

        List<ClipLibrary.Entry> LibFiltered(string profile)
        {
            string src = libSource ?? profile;
            string key = profile + "|" + src + "|" + libKind + "|" + libFind;
            if (libCache != null && key == libCacheKey) return libCache;
            libCacheKey = key;
            libCache = ClipLibrary.All.FindAll(e =>
                (src.Length == 0 || e.sources.Contains(src)) && (libKind == 0 || e.kind == libKind)
                && (libFind.Length == 0 || e.name.IndexOf(libFind.Trim(), StringComparison.OrdinalIgnoreCase) >= 0));
            return libCache;
        }

        List<string> LibSources()
        {
            var list = new List<string> { "" };
            foreach (var e in ClipLibrary.All) foreach (var s in e.sources) if (!list.Contains(s)) list.Add(s);
            list.Sort((a, b) =>
            {
                int ia = a.Length == 0 ? -1 : a.StartsWith("lib:") ? 9999 : GameData.CharacterOrder.IndexOf(a), ib = b.Length == 0 ? -1 : b.StartsWith("lib:") ? 9999 : GameData.CharacterOrder.IndexOf(b);
                if (ia < 0 && a.Length > 0) ia = 5000;
                if (ib < 0 && b.Length > 0) ib = 5000;
                return ia != ib ? ia.CompareTo(ib) : string.CompareOrdinal(a, b);
            });
            return list;
        }

        // The clip row: ◄ the clip ► (stepping through the library as it's filtered), BROWSE (opens the library under it),
        // BACK (the saved one). Returns the clip picked this frame (a ref: its name, or "<source>::<name>"), else null.
        string LabClipRow(string id, string current, MoveLabDoc doc, float iw, ref float ry, out bool back)
        {
            back = false;
            string picked = null;
            var list = LibFiltered(doc.profile);
            var (curName, _) = ClipLibrary.Split(current);
            int ci = list.FindIndex(e => e.name == curName);
            if (GUI.Button(new Rect(0, ry, 24, LabRowH), new GUIContent("◄", "The animation before this one in the list below."), button) && list.Count > 0)
                picked = ClipLibrary.RefFor(list[(ci - 1 + list.Count) % list.Count], doc.profile);
            GUI.Label(new Rect(26, ry, iw - 52, LabRowH), new GUIContent(current == null ? "(the normal one)" : ClipLabel(current, doc.profile), "The animation playing now."), arenaValue);
            if (GUI.Button(new Rect(iw - 24, ry, 24, LabRowH), new GUIContent("►", "The next animation in the list below."), button) && list.Count > 0)
                picked = ClipLibrary.RefFor(list[(ci + 1) % list.Count], doc.profile);
            ry += LabRowH + 3;
            bool open = libOpen.Contains(id);
            float half = (iw - 6) / 2;
            if (GUI.Button(new Rect(0, ry, half, 24), new GUIContent(open ? "▾ HIDE THE LIST" : "▸ BROWSE ALL ANIMATIONS", "Every animation in the game: his own and every other fighter's (they all fit the same skeleton)."), open ? arenaTabOn : button))
            { if (open) libOpen.Remove(id); else libOpen.Add(id); }
            if (GUI.Button(new Rect(half + 6, ry, half, 24), new GUIContent("BACK TO THE SAVED ONE", "Put back the animation it had when you last saved."), arenaTabStyle)) back = true;
            ry += 28;
            if (!open) return picked;

            // search
            GUI.Label(new Rect(0, ry, 52, 22), "search", arenaLabel);
            string fid = "lab:libfind:" + id;
            GUI.SetNextControlName(fid);
            string typed = GUI.TextField(new Rect(54, ry, iw - 54 - 28, 22), libFind, arenaField);
            if (typed != libFind) libFind = typed;
            if (GUI.Button(new Rect(iw - 24, ry, 24, 22), new GUIContent("✕", "Clear the search."), arenaTabStyle)) libFind = "";
            ry += 26;
            // kind buttons
            float kw = (iw - 3 * 3) / 4;
            for (int k = 0; k < ClipLibrary.Kinds.Length; k++)
            {
                var r = new Rect((k % 4) * (kw + 3), ry + (k / 4) * 24, kw, 22);
                if (GUI.Button(r, ClipLibrary.Kinds[k], libKind == k ? arenaTabOn : arenaTabStyle)) libKind = k;
            }
            ry += 50;
            // from whom
            var sources = LibSources();
            string src = libSource ?? doc.profile;
            int si = Math.Max(0, sources.IndexOf(src));
            GUI.Label(new Rect(0, ry, 40, 22), "from", arenaLabel);
            if (GUI.Button(new Rect(42, ry, 24, 22), "◄", button)) libSource = sources[(si - 1 + sources.Count) % sources.Count];
            string srcName = src.Length == 0 ? "ANY FIGHTER" : src == doc.profile ? "HIS OWN" : ClipLibrary.SourceName(src).ToUpper();
            GUI.Label(new Rect(68, ry, iw - 68 - 26 - 64, 22), new GUIContent(srcName, "Whose animations to show."), arenaValue);
            if (GUI.Button(new Rect(iw - 24 - 64 - 2, ry, 24, 22), "►", button)) libSource = sources[(si + 1) % sources.Count];
            if (GUI.Button(new Rect(iw - 64, ry, 64, 22), new GUIContent("HIS OWN", "Only his own animations."), arenaTabStyle)) libSource = doc.profile;
            ry += 26;
            list = LibFiltered(doc.profile);
            GUI.Label(new Rect(0, ry, iw, 16), list.Count + (list.Count == 1 ? " animation" : " animations") + "  ·  click one to try it on him", arenaNote);
            ry += 18;
            // the list
            const float rowH = 22, listH = 230;
            var area = new Rect(0, ry, iw, listH);
            Fill(area, new Color(0.02f, 0.03f, 0.08f, 0.45f), false);
            libScroll = GUI.BeginScrollView(area, libScroll, new Rect(0, 0, iw - 18, list.Count * rowH));
            int first = Mathf.Max(0, (int)(libScroll.y / rowH) - 1), last = Mathf.Min(list.Count, first + (int)(listH / rowH) + 3);
            for (int i = first; i < last; i++)
            {
                var e = list[i];
                bool on = e.name == curName;
                string from = e.sources.Contains(doc.profile) ? "his own" : ClipLibrary.SourceName(e.sources[0]) + (e.sources.Count > 1 ? " +" + (e.sources.Count - 1) : "");
                if (GUI.Button(new Rect(0, i * rowH, iw - 18, rowH - 2), new GUIContent(e.name + "   ·   " + from, "Play " + e.name + " (" + ClipLibrary.Kinds[e.kind].ToLower() + ") on him."), on ? arenaItemOn : arenaItem))
                    picked = ClipLibrary.RefFor(e, doc.profile);
            }
            GUI.EndScrollView();
            ry += listH + 6;
            return picked;
        }

        // --- FEEL & TIMING (MoveDef.swing) -----------------------------------------------------------------------------------
        void LabFeel(MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("1  HOW THE SWING FEELS", iw, ref ry)) return;
            var sw = doc.Get(labMove, "swing") as Dictionary<string, object>;
            double G(string k, double d) => sw != null && sw.TryGetValue(k, out var v) && v is double dv ? dv : d;
            void Row(string k, string label, string tip, double d, double min, double max, double step, bool integer, ref float y)
            {
                if (LabNumber("lab:" + labMove + ":swing." + k, label, tip, G(k, d), min, max, step, integer, iw, ref y, out double nv))
                    doc.Set(labMove, nv, "swing", k);
            }
            double windup = G("windup", 1), follow = G("follow", 1);
            Row("blendIn", "start smoothness", "How smoothly he moves into the attack. Low = snaps into it fast. High = flows into it. (Normal: 2-3)", G("blendIn", 2) < 0 ? 2 : G("blendIn", 2), 0, 20, 1, true, ref ry);
            Row("blendOut", "finish smoothness", "How smoothly he goes back to standing after. High = slow and smooth. Low = quick. (Normal: about 8)", G("blendOut", 8) < 0 ? 8 : G("blendOut", 8), 0, 30, 1, true, ref ry);
            Row("windup", "wind-up speed", "Slide right: slow start, then a SNAP into the hit (feels heavier). Slide left: fast start that slows down before the hit. 1 = even.", windup, 0.3, 3, 0.05, false, ref ry);
            GUI.Label(new Rect(0, ry - 4, iw, 14), windup > 1.05 ? "      = slow start, then SNAP into the hit" : windup < 0.95 ? "      = fast start, slows down before the hit" : "      = even speed", arenaNote);
            ry += 12;
            Row("hold", "freeze at the hit", "How long the punch stays out at the hit, in frames (60 = 1 second). 0 = it pulls back right away.", G("hold", 0), 0, 20, 1, true, ref ry);
            Row("follow", "after the hit", "Slide right: pulls back fast, then settles gently. Slide left: stays out longer, then snaps back. 1 = even.", follow, 0.3, 3, 0.05, false, ref ry);
            GUI.Label(new Rect(0, ry - 4, iw, 14), follow > 1.05 ? "      = pulls back fast, settles gently" : follow < 0.95 ? "      = stays out longer, then snaps back" : "      = even speed", arenaNote);
            ry += 12;
            Row("smooth", "smooth out shaky bits", "Makes a jerky animation smoother. 0 = off, 1 = the most. Too much and the hit pose gets soft.", G("smooth", 0), 0, 1, 0.05, false, ref ry);
            if (sw != null && GUI.Button(new Rect(0, ry, iw, 22), new GUIContent("PUT THE FEEL BACK TO NORMAL", "Undo everything in this section."), arenaTabStyle)) doc.Remove(labMove, "swing");
            ry += sw != null ? 28 : 4;
        }

        // --- WHERE THE ARM / LEG GOES (MoveDef.reach) ------------------------------------------------------------------------
        static readonly (string id, string name)[] Limbs = { ("arm.r", "RIGHT ARM"), ("arm.l", "LEFT ARM"), ("leg.r", "RIGHT LEG"), ("leg.l", "LEFT LEG") };

        void LabReach(MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("2  MOVE THE HAND OR FOOT", iw, ref ry)) return;
            double total = Num(doc.Get(labMove, "total"), 30);
            GUI.Label(new Rect(0, ry, iw, 30), "Push the fist or foot to a new spot during the attack. The arm or leg bends to follow. Quick start:", arenaNote);
            ry += 30;
            float qw = (iw - 9) / 4;
            string[] quick = { "WIDER", "HIGHER", "LOWER", "LONGER" };
            for (int q = 0; q < 4; q++)
                if (GUI.Button(new Rect(q * (qw + 3), ry, qw, 24), new GUIContent("+ " + quick[q], "Adds a change to the right arm during the hit, making it go " + quick[q].ToLower() + ". You can change the arm and the amounts below."), button))
                {
                    LabWindow(doc, out int f0, out int f1);
                    double ahead = q == 3 ? 10 : 0, up = q == 1 ? 8 : q == 2 ? -8 : 0, side = q == 0 ? 10 : 0;
                    doc.Append(labMove, new Dictionary<string, object> { ["limb"] = "arm.r", ["ahead"] = ahead, ["up"] = up, ["side"] = side, ["from"] = (double)f0, ["to"] = (double)f1, ["ease"] = 5.0 }, "reach");
                }
            ry += 30;
            var list = doc.Get(labMove, "reach") as List<object> ?? new List<object>();
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Dictionary<string, object> rc)) continue;
                double R(string k, double d) => rc.TryGetValue(k, out var v) && v is double dv ? dv : d;
                string limb = rc.TryGetValue("limb", out var lv) ? lv as string : "arm.r";
                Fill(new Rect(0, ry, iw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.25f), false);
                ry += 4;
                float lw = (iw - 34 - 9) / 4;
                for (int l = 0; l < Limbs.Length; l++)
                    if (GUI.Button(new Rect(l * (lw + 3), ry, lw, LabRowH), Limbs[l].name, Limbs[l].id == limb ? arenaTabOn : arenaTabStyle)) doc.Set(labMove, Limbs[l].id, "reach", i, "limb");
                if (GUI.Button(new Rect(iw - 28, ry, 28, LabRowH), new GUIContent("✕", "Remove this."), arenaTabStyle)) { doc.Remove(labMove, "reach", i); break; }
                ry += LabRowH + 4;
                if (rc.ContainsKey("outKeys")) // (made by tools/fighters/move_audit.py: frame by frame, so no sliders)
                {
                    GUI.Label(new Rect(0, ry, iw, 30), new GUIContent("Auto fix: keeps the " + (limb.StartsWith("leg") ? "foot" : "fist") + " from swinging toward or away from you while it hits (it changes every frame). ✕ takes it off.",
                              "Made by the move check (tools/fighters/move_audit.py): it found this limb going off the fight's flat side, into or out of the screen."), arenaNote);
                    ry += 32;
                    continue;
                }
                string hand = limb.StartsWith("leg") ? "foot" : "fist";
                foreach (var (k, label, tip) in new[]
                         {
                             ("ahead", "forward / back", $"Slide right: the {hand} goes further forward (longer reach). Slide left: pulls it back toward the body. (He's about 50 tall.)"),
                             ("up", "up / down", $"Slide right: the {hand} goes higher. Slide left: lower."),
                             ("side", "out / in", $"Slide right: the {hand} swings out toward you (a wider swing, so it doesn't go through a big body). Slide left: tucks it in behind."),
                             ("outward", "away from the body", $"Slide right: the {hand} moves out to its own side (away from the body, whichever way he faces). Slide left: in toward the middle of the body. Only toward / away from you: where it hits stays the same."),
                         })
                    if (LabNumber($"lab:{labMove}:reach{i}.{k}", label, tip, R(k, 0), -40, 40, 0.5, false, iw, ref ry, out double nv)) doc.Set(labMove, nv, "reach", i, k);
                foreach (var (k, label, tip, d, max) in new[]
                         {
                             ("from", "starts on frame", "The frame the hand / foot starts moving to its new spot. (60 frames = 1 second.)", 0.0, total),
                             ("to", "ends on frame", "The frame it's back to normal.", total, total),
                             ("ease", "smoothness", "How many frames it takes to get there and back. Bigger = smoother.", 4.0, 30.0),
                         })
                {
                    double v = R(k, d);
                    if (LabNumber($"lab:{labMove}:reach{i}.{k}", label, tip, v, 0, Math.Max(max, v), 1, true, iw, ref ry, out double nv)) doc.Set(labMove, nv, "reach", i, k);
                }
                if (GUI.Button(new Rect(0, ry, iw, 22), new GUIContent("MOVE THE HIT ZONES WITH IT", "Moves the hit zones the same amount so they still match the " + hand + ". Press it once (each press moves them again)."), arenaTabStyle))
                    LabShiftBoxes(doc, R("ahead", 0), R("up", 0), (int)R("from", 0), (int)R("to", total));
                ry += 28;
            }
        }

        // The swing's hit frames, padded: from a few frames before the first box to a few after the last.
        void LabWindow(MoveLabDoc doc, out int from, out int to)
        {
            var boxes = doc.Get(labMove, "hitboxes") as List<object> ?? new List<object>();
            int total = (int)Num(doc.Get(labMove, "total"), 30), s = int.MaxValue, e = 0;
            foreach (var o in boxes)
                if (o is Dictionary<string, object> hb) { s = Math.Min(s, (int)Num(hb.GetValueOrDefault("start"), 0)); e = Math.Max(e, (int)Num(hb.GetValueOrDefault("end"), 0)); }
            if (s == int.MaxValue) { s = total / 3; e = total / 2; }
            from = Math.Max(0, s - 8);
            to = Math.Min(total, e + 8);
        }

        void LabShiftBoxes(MoveLabDoc doc, double ahead, double up, int from, int to)
        {
            var boxes = doc.Get(labMove, "hitboxes") as List<object> ?? new List<object>();
            int n = 0;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!(boxes[i] is Dictionary<string, object> hb)) continue;
                if (Num(hb.GetValueOrDefault("start"), 0) > to || Num(hb.GetValueOrDefault("end"), 0) < from) continue;
                foreach (var (k, d) in new[] { ("x", ahead), ("y", up), ("x2", ahead), ("y2", up) })
                    if (hb.TryGetValue(k, out var v) && v is double dv && d != 0) doc.Set(labMove, Math.Round(dv + d, 2), "hitboxes", i, k);
                n++;
            }
            labStatus = n == 0 ? "No hitbox is out during those frames." : "Moved " + n + (n == 1 ? " hitbox" : " hitboxes") + $" by {ahead:0.#} ahead, {up:0.#} up.";
        }

        static string BoxLabel(string key) => key switch
        {
            "start" => "comes out (frame)",
            "end" => "gone after (frame)",
            "x" => "ahead",
            "y" => "height",
            "x2" => "stretch: ahead",
            "y2" => "stretch: height",
            "r" => "size",
            "dmg" => "damage %",
            "angle" => "launch angle",
            "bkb" => "base knockback",
            "kbg" => "knockback growth",
            "fkb" => "fixed knockback",
            "hitlag" => "hit freeze",
            "sdi" => "wiggle (SDI)",
            "shieldDmg" => "shield damage",
            _ => key,
        };

        // "upperarm.r" -> "right upper arm"
        static string BoneName(string bone)
        {
            if (string.IsNullOrEmpty(bone)) return "(none)";
            string side = bone.EndsWith(".r") ? "right " : bone.EndsWith(".l") ? "left " : "";
            string b = side.Length > 0 ? bone.Substring(0, bone.Length - 2) : bone;
            string name = b switch
            {
                "upperarm" => "upper arm", "lowerarm" => "forearm", "upperleg" => "thigh", "lowerleg" => "shin",
                _ => b,
            };
            return side + name;
        }

        // --- ANIMATION ----------------------------------------------------------------------------------------------------
        void LabAnimation(VfxArena arena, MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("3  WHICH ANIMATION", iw, ref ry)) return;
            string key = doc.AnimKey(labMove);
            bool has = doc.Clip(key, out string clip, out double impact, out bool fromRig);
            GUI.Label(new Rect(0, ry, iw, 18), new GUIContent("the animation it plays" + (fromRig ? " (shared: changing it gives him his own)" : ""),
                "The animation this attack plays. Attacks that use the same one all change together."), arenaLabel);
            ry += 18;
            string pickedA = LabClipRow("atk", clip, doc, iw, ref ry, out bool backA);
            if (pickedA != null) { LabSetClip(doc, key, pickedA, impact); labStatus = "Now playing " + ClipLabel(pickedA, doc.profile) + ". Move \"hit moment\" until the hit lands when the fist is out."; }
            if (backA && doc.SavedClip(key, out string sc, out double si)) LabSetClip(doc, key, sc, si);
            var sharing = doc.SharingAnim(key);
            if (sharing.Count > 1) { GUI.Label(new Rect(0, ry, iw, 18), "also used by: " + string.Join(", ", sharing), arenaNote); ry += 18; }
            if (has && LabNumber("lab:impact", "hit moment", "Which moment of the animation the hit happens on. 0 = the very start, 1 = the very end. Move it until the hit happens when the fist (or foot) is all the way out.",
                    impact, 0, 1, 0.005, false, iw, ref ry, out double ni))
                LabSetClip(doc, key, clip, ni);
            double total = Num(doc.Get(labMove, "total"), 30);
            LabMoveNumber(doc, "total", total, iw, ref ry);
            double animAt = Num(doc.Get(labMove, "animAt"), -1);
            LabMoveNumber(doc, "animAt", animAt, iw, ref ry, Math.Max(total, 1));
            ry += 6;
        }

        void LabSetClip(MoveLabDoc doc, string key, string clip, double impact)
        {
            if (clip == null) return;
            doc.SetClip(key, clip, impact);
            impact = Math.Round(Math.Max(0, Math.Min(1, impact)), 4);
            if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var p)) p.moves[key] = (clip, (float)impact);
            LabViews(doc.fighter, v => v.SetMoveClip(key, clip, (float)impact));
        }

        // Every view of this fighter in the match (the dummy can be the same one).
        void LabViews(string fighter, Action<FighterView> act)
        {
            var w = game.world;
            if (w == null) return;
            for (int i = 0; i < w.fighters.Count; i++)
                if (w.fighters[i].charId == fighter && game.ViewOf(i) is FighterView v) act(v);
        }

        void LabRevert(MoveLabDoc doc)
        {
            var keys = doc.Revert();
            foreach (var key in keys)
            {
                bool own = doc.models.Has(new object[] { "profiles", doc.profile, "moves", key });
                bool any = doc.Clip(key, out string clip, out double impact, out _);
                if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var p))
                {
                    if (own) p.moves[key] = (clip, (float)impact);
                    else p.moves.Remove(key);
                }
                LabViews(doc.fighter, v => v.SetMoveClip(key, any ? clip : null, (float)impact));
            }
            foreach (var state in new List<string>(doc.TouchedStates))
            {
                string clip = doc.StateClip(state, out bool fromRig);
                bool own = clip != null && !fromRig;
                if (ModelLibrary.Profiles.TryGetValue(doc.profile, out var pp)) { if (own) pp.states[state] = clip; else pp.states.Remove(state); }
                LabViews(doc.fighter, v => v.SetStateClip(state, clip));
            }
            doc.ClearTouchedStates();
            StanceChanged(doc);
            labStatus = "Back to the saved files.";
        }

        // --- POSE ---------------------------------------------------------------------------------------------------------
        void LabPose(MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("5  TWIST ONE BODY PART (EXTRA)", iw, ref ry)) return;
            double total = Num(doc.Get(labMove, "total"), 30);
            var vbs = doc.Get(labMove, "viewBones") as List<object> ?? new List<object>();
            var bones = LabView()?.PoseBones() ?? new List<string>();
            int shown = 0;
            for (int i = 0; i < vbs.Count; i++)
            {
                if (!(vbs[i] is Dictionary<string, object> vb) || !(vb.TryGetValue("add", out var a) && a is bool on && on)) continue;
                shown++;
                string bone = vb.TryGetValue("bone", out var bo) ? bo as string : "";
                int bi = bones.IndexOf(bone);
                Fill(new Rect(0, ry, iw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.25f), false);
                ry += 4;
                if (GUI.Button(new Rect(0, ry, 24, LabRowH), "◄", button) && bones.Count > 0) doc.Set(labMove, bones[(bi - 1 + bones.Count) % bones.Count], "viewBones", i, "bone");
                if (GUI.Button(new Rect(26, ry, iw - 26 - 26 - 30, LabRowH), new GUIContent(BoneName(bone), "The body part (" + bone + "). Click to pick from all of them."), arenaTabOn)) { labPicking = 3; labPickIndex = i; arenaPickScroll = Vector2.zero; }
                if (GUI.Button(new Rect(iw - 54, ry, 24, LabRowH), "►", button) && bones.Count > 0) doc.Set(labMove, bones[(bi + 1) % bones.Count], "viewBones", i, "bone");
                if (GUI.Button(new Rect(iw - 28, ry, 28, LabRowH), new GUIContent("✕", "Remove this offset."), arenaTabStyle)) { doc.Remove(labMove, "viewBones", i); break; }
                ry += LabRowH + 3;
                var rot = vb.TryGetValue("rot", out var ro) ? ro as List<object> : null;
                string[] axes = { "twist 1", "twist 2", "twist 3" };
                for (int k = 0; k < 3; k++)
                {
                    double v = rot != null && rot.Count > k ? Num(rot[k], 0) : 0;
                    if (LabNumber($"lab:pose{i}.{k}", axes[k], "Turns this body part. Try all three twists: which way each one goes depends on the body part.",
                            v, -180, 180, 1, false, iw, ref ry, out double nv))
                    {
                        var nr = new List<object> { 0.0, 0.0, 0.0 };
                        for (int j = 0; j < 3; j++) nr[j] = rot != null && rot.Count > j ? Num(rot[j], 0) : 0.0;
                        nr[k] = nv;
                        doc.Set(labMove, nr, "viewBones", i, "rot");
                    }
                }
                foreach (var (fk, tip, max) in new[] { ("from", "The frame it starts turning. (60 frames = 1 second.)", total), ("to", "The frame it's back to normal.", total), ("ease", "How many frames it takes to turn and come back. Bigger = smoother.", 30.0) })
                {
                    double v = Num(vb.TryGetValue(fk, out var fv) ? fv : null, fk == "ease" ? 4 : 0);
                    if (LabNumber($"lab:pose{i}.{fk}", fk, tip, v, 0, Math.Max(max, v), 1, true, iw, ref ry, out double nv)) doc.Set(labMove, nv, "viewBones", i, fk);
                }
                ry += 4;
            }
            if (shown == 0) { GUI.Label(new Rect(0, ry, iw, 46), "None. Turns one bone on top of the clip for some frames (a head, a spine, a wrist). For hands and feet, section 2 is easier: it moves where they go.", arenaNote); ry += 48; }
            if (GUI.Button(new Rect(0, ry, iw, 24), new GUIContent("+ TWIST A BODY PART", "Adds a twist to a body part (starts on the right upper arm: pick another, then twist it)."), button))
            {
                string b = bones.Contains("upperarm.r") ? "upperarm.r" : bones.Count > 0 ? bones[0] : "upperarm.r";
                doc.Append(labMove, new Dictionary<string, object> { ["bone"] = b, ["add"] = true, ["rot"] = new List<object> { 0.0, 0.0, 0.0 }, ["from"] = 0.0, ["to"] = total, ["ease"] = 4.0 }, "viewBones");
            }
            ry += 30;
        }

        // --- HITBOXES -----------------------------------------------------------------------------------------------------
        void LabHitboxes(MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("4  HIT ZONES (WHAT GETS HIT)", iw, ref ry)) return;
            double total = Num(doc.Get(labMove, "total"), 30);
            var boxes = doc.Get(labMove, "hitboxes") as List<object> ?? new List<object>();
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!(boxes[i] is Dictionary<string, object> hb)) continue;
                string head = "HIT ZONE " + (i + 1) + "  ·  frames " + Num(hb.GetValueOrDefault("start"), 0) + "-" + Num(hb.GetValueOrDefault("end"), 0) + "  ·  " + Num(hb.GetValueOrDefault("dmg"), 0) + "%";
                string fold = "box:" + labMove + ":" + i;
                bool folded = labFolded.Contains(fold);
                Fill(new Rect(0, ry, iw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.25f), false);
                ry += 4;
                if (GUI.Button(new Rect(0, ry, iw - 90, LabRowH), (folded ? "▸ " : "▾ ") + head, arenaSection)) { if (folded) labFolded.Remove(fold); else labFolded.Add(fold); }
                if (GUI.Button(new Rect(iw - 86, ry, 56, LabRowH), new GUIContent("COPY", "Makes a copy of this hit zone."), arenaTabStyle)) { doc.InsertAt(labMove, i + 1, hb, "hitboxes"); break; }
                if (GUI.Button(new Rect(iw - 28, ry, 28, LabRowH), new GUIContent("✕", "Delete this hit zone."), arenaTabStyle)) { doc.Remove(labMove, "hitboxes", i); break; }
                ry += LabRowH + 3;
                if (folded) continue;
                foreach (var key in LabBoxOrder)
                {
                    bool present = hb.ContainsKey(key);
                    if (!present && key != "x2" && key != "y2" && key != "fkb" && key != "shieldDmg") continue;
                    var spec = LabBoxSpecs[key];
                    double max = spec.max;
                    if (key == "start" || key == "end") max = Math.Max(total, 1);
                    if (!present)
                    {
                        // optional ones: shown as an ADD button
                        if (GUI.Button(new Rect(0, ry, iw, 20), new GUIContent("+ " + BoxLabel(key), spec.tip), arenaTabStyle))
                        {
                            double v0 = key == "x2" ? Num(hb.GetValueOrDefault("x"), 0) + 8 : key == "y2" ? Num(hb.GetValueOrDefault("y"), 0) : 0;
                            if (key == "x2" && !hb.ContainsKey("y2")) doc.Set(labMove, Num(hb.GetValueOrDefault("y"), 0), "hitboxes", i, "y2");
                            if (key == "y2" && !hb.ContainsKey("x2")) doc.Set(labMove, Num(hb.GetValueOrDefault("x"), 0), "hitboxes", i, "x2");
                            doc.Set(labMove, v0, "hitboxes", i, key);
                        }
                        ry += 22;
                        continue;
                    }
                    double val = Num(hb[key], 0);
                    if (LabNumber($"lab:hb{i}.{key}", BoxLabel(key), spec.tip, val, Math.Min(spec.min, val), Math.Max(max, val), spec.step, spec.integer, iw, ref ry, out double nv))
                        doc.Set(labMove, nv, "hitboxes", i, key);
                }
                // anything else the box has (freeze, poison, stun...): edited as it is
                foreach (var kv in hb)
                {
                    if (Array.IndexOf(LabBoxOrder, kv.Key) >= 0 || LabBoxSpecs.ContainsKey(kv.Key)) continue;
                    LabTree(doc, new List<object> { "hitboxes", i, kv.Key }, kv.Key, kv.Value, 1, iw, ref ry);
                }
                ry += 4;
            }
            if (GUI.Button(new Rect(0, ry, iw, 24), new GUIContent("+ ADD A HIT ZONE", "Adds a new hit zone (a copy of the last one)."), button))
            {
                object nb = boxes.Count > 0 ? boxes[boxes.Count - 1] : new Dictionary<string, object>
                {
                    ["id"] = 0.0, ["start"] = 8.0, ["end"] = 10.0, ["x"] = 14.0, ["y"] = 24.0, ["r"] = 6.0, ["dmg"] = 5.0, ["angle"] = 361.0,
                    ["bkb"] = 30.0, ["kbg"] = 60.0, ["fkb"] = 0.0, ["hitlag"] = 1.0, ["sdi"] = 1.0, ["shieldDmg"] = 0.0, ["group"] = 0.0, ["rehit"] = 0.0, ["type"] = "hit",
                };
                doc.Append(labMove, nb, "hitboxes");
            }
            ry += 30;
        }

        // --- MORE SETTINGS ------------------------------------------------------------------------------------------------
        void LabMore(MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection("6  ALL OTHER SETTINGS (EXPERT)", iw, ref ry)) return;
            var mv = doc.Move(labMove);
            if (mv == null) return;
            foreach (var kv in mv)
            {
                if (LabOwnSections.Contains(kv.Key)) continue;
                LabTree(doc, new List<object> { kv.Key }, kv.Key, kv.Value, 0, iw, ref ry);
            }
            if (GUI.Button(new Rect(0, ry, iw, 24), new GUIContent("+ ADD A SETTING", "Expert: add any setting an attack can have."), button)) { labPicking = 4; arenaPickScroll = Vector2.zero; }
            ry += 30;
        }

        // One value of the move's data at path (relative to the move), drawn by its type; objects and lists open up.
        void LabTree(MoveLabDoc doc, List<object> path, string label, object value, int depth, float iw, ref float ry)
        {
            float ind = depth * 12;
            string id = "lab:" + labMove + ":" + string.Join("/", path);
            var p = path.ToArray();
            switch (value)
            {
                case double d:
                {
                    var spec = LabMoveSpecs.TryGetValue(label, out var s) ? s : AutoSpec(label, d);
                    if (LabNumber(id, Indent(MoveLabel(label), depth), spec.tip, d, Math.Min(spec.min, d), Math.Max(spec.max, d), spec.step, spec.integer, iw, ref ry, out double nv)) doc.Set(labMove, nv, p);
                    return;
                }
                case bool b:
                    GUI.Label(new Rect(ind, ry, iw * 0.5f, LabRowH), new GUIContent(MoveLabel(label), FieldTip(label)), arenaLabel);
                    if (GUI.Button(new Rect(iw - 120, ry + 1, 70, LabRowH - 2), b ? "ON" : "OFF", b ? buttonOn : button)) doc.Set(labMove, !b, p);
                    if (GUI.Button(new Rect(iw - 44, ry + 1, 44, LabRowH - 2), new GUIContent("✕", "Take this setting out of the move."), arenaTabStyle)) doc.Remove(labMove, p);
                    ry += LabRowH + 3;
                    return;
                case string str:
                {
                    GUI.Label(new Rect(ind, ry, iw * 0.38f, LabRowH), new GUIContent(MoveLabel(label), FieldTip(label)), arenaLabel);
                    string shown = GUI.GetNameOfFocusedControl() == id && labTyping.TryGetValue(id, out var t) ? t : str;
                    GUI.SetNextControlName(id);
                    string typed = GUI.TextField(new Rect(iw * 0.4f, ry, iw * 0.6f - 30, LabRowH), shown, arenaField);
                    if (typed != shown) { labTyping[id] = typed; doc.Set(labMove, typed, p); }
                    if (GUI.Button(new Rect(iw - 26, ry + 1, 26, LabRowH - 2), new GUIContent("✕", "Take this setting out of the move."), arenaTabStyle)) doc.Remove(labMove, p);
                    ry += LabRowH + 3;
                    return;
                }
                case Dictionary<string, object> obj:
                    GUI.Label(new Rect(ind, ry, iw - 30, 20), new GUIContent(MoveLabel(label) + ":", FieldTip(label)), arenaHead);
                    if (depth == 0 && GUI.Button(new Rect(iw - 26, ry, 26, 20), new GUIContent("✕", "Take this setting out of the move."), arenaTabStyle)) { doc.Remove(labMove, p); ry += 22; return; }
                    ry += 22;
                    if (depth >= 3) { GUI.Label(new Rect(ind + 12, ry, iw, 18), "(deeper: edit it in the file)", arenaNote); ry += 20; return; }
                    foreach (var kv in obj)
                    {
                        var sub = new List<object>(path) { kv.Key };
                        LabTree(doc, sub, kv.Key, kv.Value, depth + 1, iw, ref ry);
                    }
                    return;
                case List<object> list:
                    GUI.Label(new Rect(ind, ry, iw - 30, 20), new GUIContent(MoveLabel(label) + " (" + list.Count + ")", FieldTip(label)), arenaHead);
                    if (depth == 0 && GUI.Button(new Rect(iw - 26, ry, 26, 20), new GUIContent("✕", "Take this setting out of the move."), arenaTabStyle)) { doc.Remove(labMove, p); ry += 22; return; }
                    ry += 22;
                    if (depth >= 3) { GUI.Label(new Rect(ind + 12, ry, iw, 18), "(deeper: edit it in the file)", arenaNote); ry += 20; return; }
                    for (int i = 0; i < list.Count; i++)
                    {
                        var sub = new List<object>(path) { i };
                        LabTree(doc, sub, label + " " + (i + 1), list[i], depth + 1, iw, ref ry);
                    }
                    return;
                case null:
                    GUI.Label(new Rect(ind, ry, iw, LabRowH), label + ": null", arenaLabel);
                    ry += LabRowH + 3;
                    return;
            }
        }

        // A setting's name in plain words: the common ones by hand, the rest split out of their camelCase ("landingLag" -> "landing lag").
        static string MoveLabel(string key)
        {
            switch (key)
            {
                case "total": return "attack length";
                case "animAt": return "strike pose on frame";
                case "landingLag": return "stuck after landing";
                case "chargeFrame": return "charge hold frame";
                case "chargeMax": return "longest charge";
                case "chargeDmg": return "extra charge damage";
                case "traction": return "slide to a stop";
                case "airDrift": return "air steering";
                case "kind": return "type of attack";
                case "next": return "next attack in combo";
                case "window": return "combo timing";
                case "autoCancel": return "no-lag landing frames";
                case "intangible": return "can't be hit (frames)";
                case "prop": return "item he holds";
                case "propBone": return "item held in";
                case "sfx": return "sound";
                case "throwData": return "throw";
                case "events": return "timed events";
            }
            if (string.IsNullOrEmpty(key)) return key;
            var b = new System.Text.StringBuilder();
            foreach (char c in key)
            {
                if (char.IsUpper(c) && b.Length > 0) b.Append(' ');
                b.Append(char.ToLowerInvariant(c));
            }
            return b.ToString();
        }

        static string Indent(string label, int depth) => depth == 0 ? label : new string(' ', depth * 2) + label;

        static LabSpec AutoSpec(string key, double v)
        {
            var f = typeof(MoveDef).GetField(key) ?? (FieldInfo)typeof(HitboxDef).GetField(key);
            bool integer = f != null && (f.FieldType == typeof(int) || f.FieldType == typeof(int?));
            if (!integer && v == Math.Floor(v) && Math.Abs(v) >= 2 && (key.EndsWith("From") || key.EndsWith("To") || key.EndsWith("Frame") || key.EndsWith("Frames"))) integer = true;
            double span = Math.Max(10, Math.Abs(v) * 2);
            return S(v < 0 ? -span : Math.Min(0, v), span, integer ? 1 : Math.Abs(v) < 2 ? 0.01 : 0.5, integer, FieldTip(key));
        }

        static string FieldTip(string key) => key switch
        {
            "kind" => "What kind of move it is (ground, air, special, grab, throw...).",
            "window" => "A combo's window: the frames the next press carries on into `next`.",
            "next" => "The move a press during the window carries on into.",
            "autoCancel" => "An aerial's auto-cancel frames: landing in them has no landing lag.",
            "intangible" => "Frames nothing can hit them.",
            "prop" => "A prop model shown during the move.",
            "propBone" => "The bone the prop is held by.",
            "travel" => "How far the move carries them (its clip's own travel).",
            "throwData" => "The throw: where they're thrown, how hard, at what angle.",
            "events" => "Things the move does at certain frames (shots, sounds, effects).",
            "hitboxes" => "The boxes that hit.",
            "sfx" => "The sound the move plays.",
            _ => "An expert setting (\"" + key + "\"). Changing it can change how the attack works.",
        };

        static double Num(object o, double fallback) => o is double d ? d : fallback;

        // A number row: the label, − / slider / +, and the value (typed). True if it was changed (nv: the new value).
        bool LabNumber(string id, string label, string tip, double v, double min, double max, double step, bool integer, float iw, ref float ry, out double nv)
        {
            nv = v;
            float labelW = Mathf.Max(70, iw * 0.3f), valueW = 52;
            GUI.Label(new Rect(0, ry, labelW, LabRowH), new GUIContent(label, tip), arenaLabel);
            float cx = labelW + 2, sw = iw - cx - valueW - 4 - 2 * 22;
            bool changed = false;
            if (GUI.Button(new Rect(cx, ry + 1, 20, LabRowH - 2), new GUIContent("−", tip), arenaTabStyle)) { nv = v - step; changed = true; }
            float sv = GUI.HorizontalSlider(new Rect(cx + 22, ry + 6, sw, 12), (float)v, (float)min, (float)max);
            if (!changed && Math.Abs(sv - (float)v) > 1e-6) { nv = sv; changed = true; }
            if (GUI.Button(new Rect(cx + 24 + sw, ry + 1, 20, LabRowH - 2), new GUIContent("+", tip), arenaTabStyle)) { nv = v + step; changed = true; }
            string shown = GUI.GetNameOfFocusedControl() == id && labTyping.TryGetValue(id, out var t) ? t : Fmt(v, integer);
            GUI.SetNextControlName(id);
            string typed = GUI.TextField(new Rect(iw - valueW, ry, valueW, LabRowH), shown, arenaField);
            if (typed != shown)
            {
                labTyping[id] = typed;
                if (double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out double pv)) { nv = pv; changed = true; }
            }
            ry += LabRowH + 3;
            if (!changed) return false;
            nv = integer ? Math.Round(nv) : Math.Round(nv / step) * step;
            nv = Math.Round(nv, 4);
            return Math.Abs(nv - v) > 1e-9;
        }

        static string Fmt(double v, bool integer) => integer ? v.ToString("0", CultureInfo.InvariantCulture) : v.ToString("0.###", CultureInfo.InvariantCulture);

        void LabMoveNumber(MoveLabDoc doc, string key, double v, float iw, ref float ry, double maxOverride = -1)
        {
            var spec = LabMoveSpecs[key];
            double max = maxOverride > 0 ? maxOverride : spec.max;
            if (LabNumber("lab:" + labMove + ":" + key, MoveLabel(key), spec.tip, v, Math.Min(spec.min, v), Math.Max(max, v), spec.step, spec.integer, iw, ref ry, out double nv))
                doc.Set(labMove, nv, key);
        }

        // --- the grids over the 3D view -------------------------------------------------------------------------------------
        void DrawLabPicker(VfxArena arena, float w, float h)
        {
            var doc = LabDoc(arena);
            if (doc == null) { labPicking = 0; return; }
            string picked = null;
            switch (labPicking)
            {
                case 1:
                    picked = PickerGrid(w, h, GameData.Character(arena.fighter).name.ToUpper() + "'S MOVES", doc.MoveIds(), id => id, labMove);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0) labMove = picked; }
                    break;
                case 2:
                {
                    string key = doc.AnimKey(labMove);
                    doc.Clip(key, out string clip, out double impact, out _);
                    picked = PickerGrid(w, h, "THE CLIP " + labMove.ToUpper() + " PLAYS", LabView()?.ClipNames() ?? new List<string>(), id => id, clip);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0) LabSetClip(doc, key, picked, impact); }
                    break;
                }
                case 3:
                {
                    var vb = doc.Get(labMove, "viewBones", labPickIndex) as Dictionary<string, object>;
                    picked = PickerGrid(w, h, "THE BONE IT TURNS", LabView()?.PoseBones() ?? new List<string>(), BoneName, vb?.GetValueOrDefault("bone") as string);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0 && vb != null) doc.Set(labMove, picked, "viewBones", labPickIndex, "bone"); }
                    break;
                }
                case 5:
                {
                    string cur = doc.StateClip(labState, out _);
                    picked = PickerGrid(w, h, "THE CLIP FOR " + StateName(labState).ToUpper(), LabView()?.ClipNames() ?? new List<string>(), id => id, cur);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0) StanceSetClip(doc, labState, picked); }
                    break;
                }
                case 6:
                {
                    var tb = doc.Stance(labState, "turns", labPickIndex) as Dictionary<string, object>;
                    picked = PickerGrid(w, h, "THE BONE IT TURNS", LabView()?.PoseBones() ?? new List<string>(), BoneName, tb?.GetValueOrDefault("bone") as string);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0 && tb != null) { doc.SetStance(picked, labState, "turns", labPickIndex, "bone"); StanceChanged(doc); } }
                    break;
                }
                case 7:
                {
                    var ids = new List<string>();
                    foreach (var t in StanceStates) ids.Add(t.id);
                    picked = PickerGrid(w, h, "WHICH POSE", ids, id => StateName(id).ToUpper(), labState);
                    if (picked != null) { labPicking = 0; if (picked.Length > 0) labState = picked; }
                    break;
                }
                case 4:
                {
                    var mv = doc.Move(labMove) ?? new Dictionary<string, object>();
                    var names = new List<string>();
                    foreach (var fi in typeof(MoveDef).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    {
                        var t = fi.FieldType;
                        if (mv.ContainsKey(fi.Name) || fi.Name == "id") continue;
                        if (t == typeof(int) || t == typeof(double) || t == typeof(bool) || t == typeof(string) || t == typeof(int?) || t == typeof(double?)) names.Add(fi.Name);
                    }
                    names.Sort(StringComparer.OrdinalIgnoreCase);
                    picked = PickerGrid(w, h, "ADD A SETTING TO " + labMove.ToUpper(), names, id => id, null);
                    if (picked != null)
                    {
                        labPicking = 0;
                        if (picked.Length > 0)
                        {
                            var t = typeof(MoveDef).GetField(picked).FieldType;
                            object v0 = t == typeof(bool) ? true : t == typeof(string) ? (object)"" : 0.0;
                            doc.Set(labMove, v0, picked);
                            labFolded.Remove("6  ALL OTHER SETTINGS (EXPERT)");
                        }
                    }
                    break;
                }
            }
        }
    }
}
