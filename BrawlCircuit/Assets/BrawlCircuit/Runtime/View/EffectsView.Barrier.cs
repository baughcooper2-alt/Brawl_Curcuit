// The arena's edge: the line a fighter is knocked out past, shown as a wall of hexagon light (Barrier.shader) that runs away
// into the screen. It lights up in the player's colour round anyone flying at it, and when they go through, the wall breaks
// open where they did: a ring runs out across it and its plates are blown inward, in front of the stage and behind it.
// The line itself is off the camera's edge, so the wall stands just inside the screen (on the KO layer).
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        class EdgeWall
        {
            public Fx fx;
            public Vector2 into;       // the way in: across the wall, toward the stage
            public Vector2 at;         // where they're heading for on the line, in the world
            public float want, show;   // how lit it should be, and is
            public float seen;         // the clock when it was last wanted
        }
        readonly System.Collections.Generic.Dictionary<int, EdgeWall> edgeWalls = new System.Collections.Generic.Dictionary<int, EdgeWall>();
        static Shader barrierShader;
        static Mesh wallMesh;
        static readonly int WallShow = Shader.PropertyToID("_Show"), WallBreak = Shader.PropertyToID("_Break");
        const float WallNear = 60;     // it starts to show this far from the line

        static Color WallColor(Color player) => Color.Lerp(player, new Color(0.35f, 0.92f, 1f), 0.35f);

        Color PortColor(SimWorld w, int port)
        {
            int who = port >= 0 && port < w.fighters.Count ? w.fighters[port].player : port; // (an M&M's partner: its player's)
            return Mats.Hex(FighterView.PortColors[Mathf.Max(0, who) % 4]);
        }

        // The nearest of the stage's four lines to a point: the way in from it, the point on it, how far off it is.
        static float NearestEdge(SimWorld w, double x, double y, out Vector2 into, out Vector2 on)
        {
            into = Vector2.zero;
            on = new Vector2((float)x, (float)y);
            var b = w.Stage?.blast;
            if (b == null) return float.MaxValue;
            float l = (float)(x - b.left), r = (float)(b.right - x), t = (float)(b.top - y), d = (float)(y - b.bottom);
            float m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(t, d));
            if (m == l) { into = Vector2.right; on.x = (float)b.left; }
            else if (m == r) { into = Vector2.left; on.x = (float)b.right; }
            else if (m == t) { into = Vector2.down; on.y = (float)b.top; }
            else { into = Vector2.up; on.y = (float)b.bottom; }
            return m;
        }

        // Every frame: the wall lit for whoever is flying at it.
        void UpdateEdgeWalls(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                if (f.grounded || f.state == FState.KO || f.state == FState.ELIMINATED || f.state == FState.RESPAWN) continue;
                float off = NearestEdge(w, f.x, f.y, out var into, out var on);
                if (off > WallNear || off < -20) continue;
                double outward = -((f.vx + f.kbx) * into.x + (f.vy + f.kby) * into.y);
                if (outward <= 0.2) continue; // on their way back
                if (!edgeWalls.TryGetValue(f.port, out var e) || e.into != into)
                {
                    e = MakeWall(into, WallColor(PortColor(w, f.port)));
                    if (e == null) return;
                    edgeWalls[f.port] = e;
                }
                e.at = on;
                e.want = Mathf.SmoothStep(0.25f, 1, 1 - Mathf.Max(0, off) / WallNear);
                e.seen = clock;
            }
        }

        EdgeWall MakeWall(Vector2 into, Color c)
        {
            if (barrierShader == null) barrierShader = Shader.Find("BrawlCircuit/Barrier");
            if (barrierShader == null) return null;
            if (wallMesh == null)
            {
                var v = new[] { new Vector3(0, -1.5f, -1.5f), new Vector3(0, 1.5f, -1.5f), new Vector3(0, 1.5f, 1.5f), new Vector3(0, -1.5f, 1.5f) };
                wallMesh = new Mesh { name = "edge wall", vertices = v, uv = new[] { new Vector2(-1.5f, -1.5f), new Vector2(1.5f, -1.5f), new Vector2(1.5f, 1.5f), new Vector2(-1.5f, 1.5f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                wallMesh.RecalculateBounds();
            }
            PlaceKoLayer();
            var mat = new Material(barrierShader) { renderQueue = 3097 };
            mat.SetColor("_Color", c);
            mat.SetFloat(WallBreak, -1);
            mat.SetFloat(WallShow, 0);
            var e = new EdgeWall { into = into, seen = clock };
            e.fx = new Fx
            {
                go = KoObject(wallMesh, mat, Vector2.zero, Quaternion.Euler(0, 0, Mathf.Atan2(into.y, into.x) * Mathf.Rad2Deg)), mat = mat, life = 60,
                update = (fx, t) =>
                {
                    e.show = Mathf.MoveTowards(e.show, clock - e.seen > 3 ? 0 : e.want, 0.09f);
                    fx.go.transform.localPosition = WallPlace(e.at, e.into);
                    fx.mat.SetFloat(WallShow, e.show);
                    fx.mat.SetFloat(KoAgeId, clock);
                    fx.age = clock - e.seen > 3 && e.show <= 0 ? fx.life : 1; // (it stays while it's wanted)
                },
            };
            live.Add(e.fx);
            return e;
        }

        // A point on a line, on the KO layer: pulled in to just inside the screen's edge.
        Vector2 WallPlace(Vector2 on, Vector2 into)
        {
            var v = viewRect != null ? viewRect() : new Rect(-200, -60, 400, 240);
            float h = v.height / 2, halfW = v.width / 2 / h;
            var p = (on - v.center) / h;
            p.x = Mathf.Clamp(p.x, -halfW + (into.x != 0 ? 0.13f : 0.3f), halfW - (into.x != 0 ? 0.13f : 0.3f));
            p.y = Mathf.Clamp(p.y, -1 + (into.y != 0 ? 0.1f : 0.25f), 1 - (into.y != 0 ? 0.1f : 0.25f));
            return p;
        }

        // Out: the wall broken where they went through it.
        void BreakWall(SimWorld w, SimEvent ev, Color player)
        {
            edgeWalls.TryGetValue(ev.port, out var e);
            edgeWalls.Remove(ev.port);
            if (NearestEdge(w, ev.x, ev.y, out var into, out var on) > 30) return; // (KO'd inside the lines: nothing to break)
            if (e == null || e.into != into || e.fx.age >= e.fx.life) e = MakeWall(into, WallColor(player));
            if (e == null) return;
            var at = WallPlace(on, into);
            e.fx.go.transform.localPosition = at;
            e.fx.age = 0;
            e.fx.life = 40;
            e.fx.update = (fx, t) => { fx.mat.SetFloat(WallBreak, fx.age); fx.mat.SetFloat(KoAgeId, clock); };
            e.fx.update(e.fx, 0);
            if (ko3dShader == null) ko3dShader = Shader.Find("BrawlCircuit/KoSolid");
            if (ko3dShader != null)
                KoSolidBurst(KoBurst3D.Style.Barrier, at, Mathf.Atan2(into.y, into.x) * Mathf.Rad2Deg, 0, 1, 1, lowFx || BrawlCircuit.Render.PostFx.reducedMotion, WallColor(player));
        }
    }
}
