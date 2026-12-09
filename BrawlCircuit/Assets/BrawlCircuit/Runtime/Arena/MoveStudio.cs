// =============================================================================
// MoveStudio.cs - the Move Lab's STUDIO (GameUI.MoveStudio.cs draws its panels, docs/MOVE_LAB.md): one fighter alone on a
// dark background, on the right of the screen, posed by hand instead of by a match:
//   * a puppet FighterView (the game's own model, look, props and size) far below the arena, with a camera of its own
//     drawing only it (the arena's camera keeps drawing the match under it: nothing about the match changes);
//   * playback of any clip (the library's, his own) or of an animation being made (Sim/Data/CustomAnims.cs): play once,
//     loop, pause, step a frame, scrub, speed;
//   * making one: a part (hand, foot, body) dragged with the mouse sets a key on the frame shown, eased between keys
//     (CustomClips.Pose); each part's path over the animation and the hit points are worked out for drawing;
//   * the camera: side on, turned with the right mouse button, moved with the middle one, zoomed with the wheel.
// VfxArena.Update calls Update each frame while it's open.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit.Arena
{
    public class MoveStudio
    {
        static readonly Vector3 Home = new Vector3(0, -12000, 0);
        public static readonly Color Background = new Color(0.055f, 0.06f, 0.085f);

        GameObject rootGo;
        Camera cam;
        public FighterView view;
        public string fighter;
        public CharacterDef def;

        // what's shown: a clip (clipRef) or an animation being made (edit)
        public string clipRef;
        public CustomAnim edit;
        GlbClip clip, baseClip;
        string baseFor;
        public bool dirty = true; // the animation changed: paths / hit points worked out again

        public float frame;
        public bool playing = true, loop = true;
        public float speed = 1;
        public Rect viewport = new Rect(0.35f, 0, 0.65f, 1);

        public float yaw, zoom = 1;
        public Vector2 pan;
        public bool showPaths = true;

        // worked out after a change: each part's handle on every frame, each hit point's place on its frame (world)
        public readonly Dictionary<string, Vector3[]> paths = new Dictionary<string, Vector3[]>();
        public readonly List<Vector3> hitWorld = new List<Vector3>();
        readonly Dictionary<string, Vector3> ends = new Dictionary<string, Vector3>();

        public bool Open => rootGo != null;
        public Camera Cam => cam;
        public float Height => view != null ? view.BodyHeight : 40;
        public Vector3 Origin => rootGo != null ? rootGo.transform.position : Home;

        public int Frames => edit != null ? Mathf.Max(2, edit.frames) : clip != null ? Mathf.Max(2, Mathf.RoundToInt(clip.duration * 60) + 1) : 2;
        public int Frame => Mathf.Clamp(Mathf.RoundToInt(frame), 0, Frames - 1);
        public bool HasClip => edit != null ? baseClip != null : clip != null;

        // --- opening / closing ------------------------------------------------------------------------------------------
        public void Show(string fighterId)
        {
            if (rootGo != null && fighter == fighterId) return;
            Close();
            fighter = fighterId;
            def = GameData.Character(fighterId);
            rootGo = new GameObject("Move Lab studio");
            rootGo.transform.position = Home;
            var fake = new Fighter(0, def, new SpawnPoint { x = 0, y = 0, facing = 1 }, 1, false) { grounded = true };
            view = new FighterView(rootGo.transform, fake, def, 0) { puppet = true };
            view.StudioSetup();
            var camGo = new GameObject("Move Lab studio camera");
            camGo.transform.SetParent(rootGo.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.fieldOfView = 30;
            cam.nearClipPlane = 1;
            cam.farClipPlane = 4000;
            cam.depth = 60;
            cam.allowHDR = false;
            yaw = 0;
            zoom = 1;
            pan = Vector2.zero;
            edit = null;
            clipRef = view.StateClipName("idle");
            frame = 0;
            playing = true;
            loop = true;
            Resolve();
        }

        public void Close()
        {
            view?.Destroy();
            view = null;
            if (rootGo != null) UnityEngine.Object.Destroy(rootGo);
            rootGo = null;
            cam = null;
            clip = baseClip = null;
            baseFor = null;
        }

        // --- what's playing -------------------------------------------------------------------------------------------------
        public void PlayClip(string reference)
        {
            edit = null;
            clipRef = reference;
            frame = 0;
            playing = true;
            Resolve();
        }

        public void Edit(CustomAnim a)
        {
            edit = a;
            frame = Mathf.Min(frame, Frames - 1);
            dirty = true;
            Resolve();
        }

        void Resolve()
        {
            if (view == null) return;
            if (edit != null)
            {
                if (baseFor != edit.baseClip) { baseFor = edit.baseClip; baseClip = edit.baseClip != null ? view.ResolveClip(edit.baseClip) : null; }
            }
            else clip = clipRef != null ? view.ResolveClip(clipRef) : null;
        }

        // A new animation of his own from what's showing (a clip, or the one being made), from frame `from` on.
        public CustomAnim MakeFrom(string name)
        {
            var a = edit != null ? edit.Copy() : new CustomAnim { baseClip = clipRef, frames = Frames };
            a.name = name;
            return a;
        }

        // --- each frame -------------------------------------------------------------------------------------------------------
        public void Update(float dt)
        {
            if (view == null) return;
            if (edit != null && baseFor != edit.baseClip) Resolve();
            int n = Frames;
            if (playing)
            {
                frame += dt * 60 * speed;
                if (frame > n - 1)
                {
                    if (loop) frame = frame % Mathf.Max(1, n - 1);
                    else { frame = n - 1; playing = false; }
                }
            }
            frame = Mathf.Clamp(frame, 0, n - 1);
            if (dirty) WorkOut();
            PoseAt(playing ? frame : Frame);
            PlaceCamera();
        }

        public void PoseAt(float f)
        {
            if (view == null) return;
            view.RestPose();
            int hands = view.HandKind;
            if (edit != null)
            {
                ends.Clear();
                CustomClips.Pose(edit, baseClip, view.Bones, view.Bone, view.ModelRoot, view.BodyLocalHeight, f, ends,
                                 hands == 2 ? view.CurlHand : (Action<string, float>)null);
            }
            else clip?.Apply(view.Bones, f / 60f);
            // a fists shape: shut where the animation says, else as the fighter has them in attacks
            if (hands == 1) view.ShowFists(edit?.Grip("hands", f) is double g ? g > 0.5 : view.FistsInAttacks);
            else if (hands == 2) view.ShowFists(edit != null && (edit.HasGrip("hand.l") || edit.HasGrip("hand.r")) ? false : view.FistsInAttacks); // (a fists mesh as well: the open hands while the fingers are keyed)
        }

        // The paths and hit points, from every frame posed once.
        void WorkOut()
        {
            dirty = false;
            paths.Clear();
            hitWorld.Clear();
            if (edit == null || view == null) return;
            int n = Frames;
            foreach (var p in CustomAnim.Parts) paths[p] = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                PoseAt(i);
                foreach (var p in CustomAnim.Parts) if (ends.TryGetValue(p, out var e)) paths[p][i] = e;
            }
            foreach (var h in edit.hits)
            {
                PoseAt(Mathf.Clamp(h.f, 0, n - 1));
                hitWorld.Add(CustomClips.PartPos(view.Bone, h.part, Height));
            }
        }

        // Where the hit points are in game units (ahead / up from his feet, facing right).
        public List<(double x, double y)> HitGame()
        {
            if (dirty) WorkOut();
            var list = new List<(double, double)>();
            var o = Origin;
            foreach (var w in hitWorld) list.Add((Math.Round(w.x - o.x, 1), Math.Round(w.y - o.y, 1)));
            return list;
        }

        // A part's handle now (world), or null.
        public Vector3? HandleNow(string part)
        {
            return view != null ? CustomClips.HandlePos(view.Bone, part) : null;
        }

        public Vector3 HitPartNow(string part) => view != null ? CustomClips.PartPos(view.Bone, part, Height) : Origin;

        // --- dragging a part: the move (world) turned into a change of its key on this frame ------------------------------------
        public void Drag(string part, Vector3 worldDelta)
        {
            if (edit == null || view?.ModelRoot == null) return;
            int f = Frame;
            var d = view.ModelRoot.InverseTransformVector(worldDelta) / Mathf.Max(1e-5f, view.BodyLocalHeight);
            edit.Offset(part, f, out double ah, out double up, out double side);
            edit.SetKey(part, f, Math.Round(ah + d.z, 4), Math.Round(up + d.y, 4), Math.Round(side + d.x, 4));
            dirty = true;
        }

        // The world point under a screen point, on the plane facing the camera through `through`.
        public bool ScreenToPlane(Vector2 screen, Vector3 through, out Vector3 world)
        {
            world = through;
            if (cam == null) return false;
            var plane = new Plane(-cam.transform.forward, through);
            var ray = cam.ScreenPointToRay(screen);
            if (!plane.Raycast(ray, out float t)) return false;
            world = ray.GetPoint(t);
            return true;
        }

        public Vector3 WorldToScreen(Vector3 w) => cam != null ? cam.WorldToScreenPoint(w) : Vector3.zero;

        // --- camera ---------------------------------------------------------------------------------------------------------
        void PlaceCamera()
        {
            if (cam == null) return;
            cam.rect = viewport;
            float h = Height;
            var rot = Quaternion.Euler(8, yaw, 0);
            var target = Origin + new Vector3(0, h * 0.55f, 0) + rot * new Vector3(pan.x, pan.y, 0); // (pan: in the camera's plane)
            float dist = h * 3.1f / Mathf.Max(0.2f, zoom);
            cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * dist, rot);
        }

        public void Orbit(float dx) => yaw = Mathf.Repeat(yaw + dx * 0.4f + 180, 360) - 180;
        public void Zoom(float k) => zoom = Mathf.Clamp(zoom * k, 0.4f, 4f);
        public void Pan(Vector2 screenDelta, float viewHeightPx)
        {
            float worldPerPx = 2 * Height * 3.1f / Mathf.Max(0.2f, zoom) * Mathf.Tan(15 * Mathf.Deg2Rad) / Mathf.Max(1, viewHeightPx);
            pan -= screenDelta * worldPerPx;
        }
    }
}
