// =============================================================================
// GameLoop.MeshyTest.cs - TEMPORARY test harness for the Meshy motion pack on the live Darwin (training mode only).
// Darwin's model is now the Meshy one (tools/rigfix/meshy_swap.py): his clips are the old moves retargeted onto it plus
// the Meshy clips as authored, named "Meshy_<name>". This harness shows those and maps them onto states and moves for
// this match's Darwin views only (undone when it's switched off, or the match is rebuilt); it saves nothing.
//
//   F10      clip viewer on / off: the first Darwin in the match loops the chosen Meshy clip at the gameplay camera
//   [  ]     previous / next clip          (4 frame step, 5 next frame, 3 slow motion and 7 ghosts work as usual)
//   F11      temporary mapping on / off: every Darwin plays Meshy clips for idle / walk / run, hit (Hit_Reaction_1),
//            big hits (Hit_Reaction, the blow-back: a heavy grounded hit plays it out as "hitStagger", a launch holds its
//            pose as "hitHeavy"), forward smash (Calculated Haymaker) and side special
//            (Tesla Banana Tap Throw), each attack's impact set to the contact frame found in the clip
// Remove this file, FighterView.MeshyTest.cs and the hook lines (search "MeshyTest") when the test is done.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameLoop
    {
        // the clips in the test file (their Meshy names, "Meshy_" in front), and what the frame check found (frames at 30 a
        // second as authored; x2 for sim frames at native speed)
        static readonly (string clip, string note)[] MeshyClips =
        {
            ("Calcualted_Haymaker", "one strike: f7 left-fist spinning backhand at head height; no gut punch / uppercut found"),
            ("Tesla_Banana__Tap_Throw_", "underhand: hand low f17-18, release ~f19 rising; feet slide ~11% body height (not planted)"),
            ("Tesla_Banana__Magnetic_Trap_", "left hand peak f23"),
            ("Cranial_Guard", "guard up f6-7, down f54-55"),
            ("Gravity_Gauntlet", "left hand peaks f10, f31"),
            ("Synapse_Surge", "both hands f4-5, small"),
            ("Momentum_Swing___Meteor_Slam_", "swing f20, slam f39 (both hands)"),
            ("_1000_IQ_SIngularity", "no fast strike (6 s)"),
            ("Hit_Reaction", "BIG BLOW-BACK: knocked back 0.7 m in source (travel stripped in game)"),
            ("Hit_Reaction_1", "light flinch, 1.2 s"),
            ("Face_Punch_Reaction", "head snap, 2.8 s"),
            ("Slap_Reaction", "slap spin, 4.8 s"),
            ("Darwin_Idle", ""),
            ("Darwin_Walk", ""),
            ("Darwin_Jog", ""),
            ("Darwin_Run___Alternating_KNuckle_Drive", "knuckle run; facing estimate unsure (hips pitched)"),
            ("Walking", ""),
            ("Running", ""),
        };

        // the temporary mapping: (state or move, clip, impact share of the clip; -1 for a state)
        static readonly (string key, string clip, float impact)[] MeshyMap =
        {
            ("idle", "Darwin_Idle", -1), ("walk", "Darwin_Walk", -1), ("run", "Darwin_Jog", -1), ("dash", "Darwin_Jog", -1),
            ("hit", "Hit_Reaction_1", -1), ("hitStagger", "Hit_Reaction", -1), ("hitHeavy", "Hit_Reaction", -1),
            ("fsmash", "Calcualted_Haymaker", 7f / 30f / 1.9667f),
            ("sspecial", "Tesla_Banana__Tap_Throw_", 19f / 30f / 1.9667f),
        };

        bool meshyViewer, meshyMapOn;
        int meshyIdx;
        float meshyStart;
        readonly Dictionary<FighterView, List<(string key, bool move, string clip, float impact)>> meshySaved =
            new Dictionary<FighterView, List<(string, bool, string, float)>>();
        GUIStyle meshyStyle;

        static string MeshyRef(string clip) => "Meshy_" + clip; // (the Meshy clips as authored, inside darwin.glb: tools/rigfix/meshy_swap.py)

        static bool IsDarwin(Fighter f) => f.charId == "darwin";

        // (HandleHotkeys) true: the key was the test's
        bool MeshyTestKeys(Keyboard kb)
        {
            if (!training || world == null) return false;
            if (kb.f10Key.wasPressedThisFrame)
            {
                meshyViewer = !meshyViewer;
                meshyStart = gameTime;
                Toast("Meshy clip viewer " + (meshyViewer ? "ON  ( [ ] to switch )" : "OFF"));
                return true;
            }
            if (kb.f11Key.wasPressedThisFrame)
            {
                meshyMapOn = !meshyMapOn;
                if (!meshyMapOn) MeshyUnmapAll();
                Toast("Meshy temporary mapping " + (meshyMapOn ? "ON" : "OFF"));
                return true;
            }
            if (meshyViewer && (kb.leftBracketKey.wasPressedThisFrame || kb.rightBracketKey.wasPressedThisFrame))
            {
                int d = kb.rightBracketKey.wasPressedThisFrame ? 1 : -1;
                meshyIdx = (meshyIdx + d + MeshyClips.Length) % MeshyClips.Length;
                meshyStart = gameTime;
                return true;
            }
            return false;
        }

        // (the view loop, before view.Update) the viewer's clip and the mapping onto this match's Darwin views
        void MeshyTestDrive(int i, Fighter f, FighterView view)
        {
            bool first = false;
            if (training && meshyViewer && IsDarwin(f))
            {
                first = true;
                for (int k = 0; k < i; k++) if (IsDarwin(world.fighters[k])) { first = false; break; }
            }
            view.previewClip = first ? MeshyRef(MeshyClips[meshyIdx].clip) : null;
            view.previewTime = first ? gameTime - meshyStart : 0;
            if (training && meshyMapOn && IsDarwin(f) && !meshySaved.ContainsKey(view)) MeshyMapView(view);
        }

        void MeshyMapView(FighterView view)
        {
            var saved = new List<(string, bool, string, float)>();
            foreach (var m in MeshyMap)
            {
                if (m.impact < 0)
                {
                    saved.Add((m.key, false, view.StateClip(m.key), 0));
                    view.SetStateClip(m.key, MeshyRef(m.clip));
                }
                else
                {
                    var was = view.MoveClip(m.key);
                    saved.Add((m.key, true, was?.clip, was?.impact ?? 0));
                    view.SetMoveClip(m.key, MeshyRef(m.clip), m.impact);
                }
            }
            meshySaved[view] = saved;
        }

        void MeshyUnmapAll()
        {
            foreach (var kv in meshySaved)
            {
                if (kv.Key == null) continue;
                foreach (var s in kv.Value)
                    if (s.move) kv.Key.SetMoveClip(s.key, s.clip, s.impact);
                    else kv.Key.SetStateClip(s.key, s.clip);
            }
            meshySaved.Clear();
        }

        // (OnGUI) the viewer's card, top left
        void MeshyTestGUI()
        {
            if (!training || mode != Mode.Match || (!meshyViewer && !meshyMapOn)) return;
            meshyStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = true, normal = { textColor = Color.white } };
            var sb = new System.Text.StringBuilder("<b>MESHY TEST</b>  (F10 viewer, [ ] clip, F11 mapping " + (meshyMapOn ? "<color=#7CFC7C>ON</color>" : "off") + ")\n");
            if (meshyViewer)
            {
                var (clip, note) = MeshyClips[meshyIdx];
                float dur = 0, t = gameTime - meshyStart;
                foreach (var f in world.fighters)
                    if (IsDarwin(f)) { dur = fighterViews[world.fighters.IndexOf(f)].ClipLength(MeshyRef(clip)); break; }
                float lt = dur > 0 ? Mathf.Repeat(t, dur) : 0;
                sb.Append($"{meshyIdx + 1}/{MeshyClips.Length}  <b>{clip}</b>  {dur:0.000}s\n");
                sb.Append(dur > 0 ? $"frame {lt * 30:0.0} @30  ·  sim frame {lt * 60:0}\n" : "<color=#FF8080>no Darwin in this match, or clip missing</color>\n");
                if (note.Length > 0) sb.Append(note).Append('\n');
            }
            if (meshyMapOn) sb.Append("mapped: idle walk run, hit=Hit_Reaction_1, big hit / launch=Hit_Reaction (blow-back), fsmash=Haymaker, sspecial=Tesla throw\n");
            var r = new Rect(10, 60, 560, 130);
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8), sb.ToString(), meshyStyle);
        }
    }
}
