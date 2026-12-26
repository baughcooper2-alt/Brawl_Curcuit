// Launch debug (the debug readout: the 2 key, or DEBUG in dev mode's pause menu): every launch a fighter takes, drawn as
// the path they actually fly (white while the hitstun lasts, grey after it, a dot where the hitstun ran out and one at
// the peak), and measured: the launch velocity it left with, its speed-up (Combat.LaunchScale), the gravity and fall
// speed it flew under, its hitstun, its peak, when the hitstun ran out and when they landed (or were KO'd). The last
// one per fighter shows in the readout; each is logged to the console once it's over, while the readout is up. Read-only: sim state and events.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class LaunchDebug
    {
        class Flight
        {
            public double kb, angle, vx, vy, scale, gravity, fall;
            public int hitstun, startFrame, frames, peakFrame, stunEnd = -1, landed = -1, ko = -1;
            public double x0, y0, peakY, endX, endY;
            public readonly List<Vector3> path = new List<Vector3>();
            public bool done;
            public string summary;
        }

        readonly Transform root;
        readonly Dictionary<int, Flight> flights = new Dictionary<int, Flight>();
        readonly Dictionary<int, (LineRenderer stun, LineRenderer after, Transform peak, Transform end)> lines =
            new Dictionary<int, (LineRenderer, LineRenderer, Transform, Transform)>();
        static Material lineMat;
        const int MaxFrames = 600;

        public LaunchDebug(Transform parent)
        {
            root = new GameObject("Launch debug").transform;
            root.SetParent(parent, false);
        }

        // After each sim step.
        public void OnTick(SimWorld w)
        {
            foreach (var e in w.events)
            {
                if (e.port < 0 || e.port >= w.fighters.Count) continue;
                if (e.type == "launch" && e.kb > 0)
                {
                    var f = w.fighters[e.port];
                    var def = GameData.Character(f.charId);
                    double s = e.r > 0 ? e.r : 1;
                    if (flights.TryGetValue(e.port, out var was) && !was.done) Finish(e.port, was, "hit again");
                    flights[e.port] = new Flight
                    {
                        kb = e.kb, angle = e.angle, vx = e.dx, vy = e.dy, scale = s, hitstun = e.stun,
                        gravity = def.gravity * s * s, fall = s > 1 ? s * (def.maxFall - def.gravity) : def.maxFall,
                        startFrame = w.frame, x0 = f.x, y0 = f.y, peakY = f.y,
                    };
                    flights[e.port].path.Add(new Vector3((float)f.x, (float)f.y + 0.5f, -6));
                }
                else if (e.type == "ko" && flights.TryGetValue(e.port, out var kf) && !kf.done)
                {
                    kf.ko = w.frame - kf.startFrame;
                    Finish(e.port, kf, "KO");
                }
            }
            foreach (var kv in flights)
            {
                var fl = kv.Value;
                if (fl.done) continue;
                var f = w.fighters[kv.Key];
                if (f.hitlag > 0) continue;
                int t = w.frame - fl.startFrame;
                fl.frames = t;
                fl.path.Add(new Vector3((float)f.x, (float)f.y + 0.5f, -6));
                fl.endX = f.x;
                fl.endY = f.y;
                if (f.y > fl.peakY) { fl.peakY = f.y; fl.peakFrame = t; }
                if (fl.stunEnd < 0 && f.state != FState.HITSTUN) fl.stunEnd = t;
                if (t > 1 && f.grounded) { fl.landed = t; Finish(kv.Key, fl, "landed"); }
                else if (t >= MaxFrames || !f.IsActive) Finish(kv.Key, fl, "timed out");
            }
        }

        void Finish(int port, Flight fl, string how)
        {
            fl.done = true;
            fl.summary = Summary(port, fl);
            // (only while the readout is up: a line in the log is a write to disk, once over 100 ms in the middle of a fight)
            if (shown) Debug.Log("[BrawlCircuit] launch " + fl.summary + " (" + how + ")");
        }

        static string Summary(int port, Flight fl)
        {
            double speed = System.Math.Sqrt(fl.vx * fl.vx + fl.vy * fl.vy);
            string end = fl.ko >= 0 ? $"KO f{fl.ko}" : fl.landed >= 0 ? $"landed f{fl.landed}" : $"flying f{fl.frames}";
            return $"P{port + 1} kb {fl.kb:0} @{fl.angle:0}°  v0 ({fl.vx:0.00}, {fl.vy:0.00}) = {speed:0.00} x{fl.scale:0.00}  " +
                   $"gravity {fl.gravity:0.000} fall {fl.fall:0.00}  hitstun {fl.hitstun}" + (fl.stunEnd >= 0 ? $" (out f{fl.stunEnd})" : "") +
                   $"  peak +{fl.peakY - fl.y0:0}@f{fl.peakFrame}  {end}  flew {fl.endX - fl.x0:0}, {fl.endY - fl.y0:0}";
        }

        // The readout line for a fighter's latest launch (null: none yet).
        public string Line(int port)
        {
            if (!flights.TryGetValue(port, out var fl)) return null;
            return fl.done ? fl.summary : Summary(port, fl);
        }

        // Per rendered frame: the paths, while the debug readout is on.
        bool shown;

        public void Draw(bool on)
        {
            shown = on;
            root.gameObject.SetActive(on);
            if (!on) return;
            foreach (var kv in flights)
            {
                var fl = kv.Value;
                if (!lines.TryGetValue(kv.Key, out var l)) lines[kv.Key] = l = MakeLines(kv.Key);
                int split = fl.stunEnd >= 0 ? Mathf.Min(fl.stunEnd, fl.path.Count - 1) : fl.path.Count - 1;
                l.stun.positionCount = split + 1;
                for (int i = 0; i <= split; i++) l.stun.SetPosition(i, fl.path[i]);
                int rest = fl.path.Count - split;
                l.after.positionCount = rest > 1 ? rest : 0;
                for (int i = 0; i < rest && rest > 1; i++) l.after.SetPosition(i, fl.path[split + i]);
                l.peak.localPosition = fl.path[Mathf.Clamp(fl.peakFrame, 0, fl.path.Count - 1)];
                l.end.gameObject.SetActive(fl.stunEnd >= 0);
                if (fl.stunEnd >= 0) l.end.localPosition = fl.path[split];
            }
        }

        (LineRenderer, LineRenderer, Transform, Transform) MakeLines(int port)
        {
            if (lineMat == null) lineMat = new Material(Shader.Find("Sprites/Default"));
            var pc = Mats.Hex(FighterView.PortColors[port % 4]);
            LineRenderer Line(string name, Color c, float width)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.sharedMaterial = lineMat;
                lr.startColor = lr.endColor = c;
                lr.startWidth = lr.endWidth = width;
                lr.numCapVertices = 2;
                return lr;
            }
            Transform Dot(string name, Color c)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(go.GetComponent<Collider>());
                go.name = name;
                go.transform.SetParent(root, false);
                go.transform.localScale = Vector3.one * 2.4f;
                go.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(c);
                return go.transform;
            }
            return (Line("P" + (port + 1) + " in hitstun", Color.Lerp(pc, Color.white, 0.6f), 0.7f),
                    Line("P" + (port + 1) + " after", new Color(0.6f, 0.6f, 0.6f, 0.8f), 0.45f),
                    Dot("peak", Color.white), Dot("hitstun over", pc));
        }
    }
}
