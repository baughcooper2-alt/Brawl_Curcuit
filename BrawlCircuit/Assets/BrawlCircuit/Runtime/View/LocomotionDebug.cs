// Movement debug overlay (the 9 key, in training, dev mode and the editor only): what each fighter's body and feet are doing.
//   green ring   a foot (or a hand on the floor) planted, where it stands; grey: one in the air
//   red line     how far a planted foot has slid since it came down
//   yellow line  the body's real speed (ten frames of it); blue: the speed it's heading for
//   white bar    the floor under them while grounded
// The readout: speed, the speed they're heading for, acceleration, grounded, clip and its playback speed, traction, feet, slide.
// Read-only. docs/locomotion-2026-12-27.md.
using System.Collections.Generic;
using System.Text;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class LocomotionDebug
    {
        static readonly Color Down = new Color(0.25f, 1f, 0.4f, 1), Up = new Color(0.7f, 0.7f, 0.75f, 0.7f), Slid = new Color(1f, 0.2f, 0.2f, 1),
            Speed = new Color(1f, 0.85f, 0.2f, 1), Target = new Color(0.3f, 0.7f, 1f, 1), Floor = new Color(1, 1, 1, 0.8f);
        readonly Transform root;
        readonly List<LineRenderer> pool = new List<LineRenderer>();
        readonly Dictionary<int, (double vx, double ax, int frame)> last = new Dictionary<int, (double, double, int)>();
        readonly StringBuilder text = new StringBuilder();
        static Material mat;
        const float Front = -12; // (in front of their own feet)
        int used;
        public int Rows { get; private set; }
        public string Text => text.ToString();

        public LocomotionDebug(Transform parent)
        {
            root = new GameObject("Movement debug").transform;
            root.SetParent(parent, false);
            root.gameObject.SetActive(false);
        }

        public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }

        // The speed the rules are taking them to in this state (0: stopping).
        static double Heading(Fighter f, CharacterDef def)
        {
            switch (f.state)
            {
                case FState.WALK: return f.facing * def.walkSpeed * SimWorld.Pace(f, def, m => m.walk);
                case FState.DASH: return f.facing * def.initialDash * SimWorld.Pace(f, def, m => m.dash);
                case FState.RUN: case FState.RUN_TURN: return f.facing * def.runSpeed * SimWorld.Pace(f, def, m => m.run);
                default: return 0;
            }
        }

        public void Draw(SimWorld w, List<FighterView> views, bool on)
        {
            on &= w != null;
            root.gameObject.SetActive(on);
            if (!on) { last.Clear(); return; }
            used = 0;
            Rows = 0;
            text.Clear();
            for (int i = 0; i < w.fighters.Count && i < views.Count; i++)
            {
                var f = w.fighters[i];
                var v = views[i];
                if (!f.IsActive || v == null) continue;
                var def = GameData.Character(f);
                last.TryGetValue(f.port, out var was);
                if (was.frame != w.frame) last[f.port] = was = (f.x - f.prevX, was.frame == 0 ? 0 : (f.x - f.prevX - was.vx) / Mathf.Max(1, w.frame - was.frame), w.frame);
                double heading = Heading(f, def);
                float x = (float)f.x, y = (float)f.y, h = (float)def.height;
                Line(Speed, new Vector3(x, y + h * 1.12f, Front), new Vector3(x + v.ShownSpeed * 10, y + h * 1.12f, Front));
                Line(Target, new Vector3(x, y + h * 1.17f, Front), new Vector3(x + (float)heading * 10, y + h * 1.17f, Front));
                if (f.grounded) Line(Floor, new Vector3(x - h * 0.4f, y, Front), new Vector3(x + h * 0.4f, y, Front));
                float slid = 0;
                string feet = "";
                if (v.Steps != null)
                    foreach (var s in v.Steps)
                    {
                        if (!s.foot && !s.planted) continue;
                        slid = Mathf.Max(slid, s.planted ? s.slidNow : 0);
                        feet += $" {s.name}:{(s.planted ? "DOWN" : "up")}";
                        var at = new Vector3(s.planted ? s.touchAt.x : s.shown.x, s.planted ? y : s.shown.y, Front);
                        Ring(s.planted ? Down : Up, at, h * 0.035f);
                        if (s.planted && s.slidNow > 0.02f * h) Line(Slid, at, at + Vector3.up * s.slidNow * 3);
                    }
                text.Append($"P{f.port + 1} {f.charId,-7} {f.state,-10} speed {v.ShownSpeed,6:0.00}  heading {heading,6:0.00}  accel {was.ax,6:0.000}  {(f.grounded ? "GROUND" : "air   ")}  {v.ClipKey} x{v.StepRate(f):0.00}  traction {def.traction * f.tractionMult:0.000}  slide {slid:0.00} {feet}\n");
                Rows++;
            }
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }

        void Ring(Color c, Vector3 at, float r)
        {
            var l = Next(c, 9);
            for (int i = 0; i < 9; i++) l.SetPosition(i, at + new Vector3(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4), 0) * r);
        }

        void Line(Color c, Vector3 a, Vector3 b)
        {
            var l = Next(c, 2);
            l.SetPosition(0, a);
            l.SetPosition(1, b);
        }

        LineRenderer Next(Color c, int n)
        {
            if (used == pool.Count)
            {
                if (mat == null) mat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 4000 };
                var l = new GameObject("line").AddComponent<LineRenderer>();
                l.transform.SetParent(root, false);
                l.sharedMaterial = mat;
                l.widthMultiplier = 0.35f;
                l.useWorldSpace = true;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pool.Add(l);
            }
            var r = pool[used++];
            r.enabled = true;
            r.positionCount = n;
            r.startColor = r.endColor = c;
            return r;
        }
    }
}
