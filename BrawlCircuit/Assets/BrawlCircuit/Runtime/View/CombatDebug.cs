// Combat debug overlay (the debug readout: the 2 key, or DEBUG in dev mode's pause menu): what the sim's combat really
// sees, drawn over the fighters at their sim positions, every tick. Read-only: sim state and the dev records the sim keeps
// while it's on (SimWorld.devContacts, SimWorld.devJostle; null and free otherwise).
//   red        an attack box out this tick (where it is now: a filled ring)
//   orange     ...the same box stretched back to where it was last tick (hitbox interpolation: what it really tests)
//   grey       the move's other boxes, not out this tick (where they'll be / were)
//   purple     a grab box
//   yellow     hurtboxes (where they can be hit); light blue while intangible / invincible
//   green      the body (ECB diamond: what stands on the stage)
//   cyan       the jostle box (what pushes other fighters); brighter while it's pushing someone
//   white      the shield bubble while shielding
//   dots       contacts: green a hit / shield / grab that landed, red one that touched and didn't (the readout says why)
// Frame step (4, then 5) walks a move tick by tick; the readout shows each fighter's startup / active / recovery frame.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public class CombatDebug
    {
        static readonly Color HitNow = new Color(1f, 0.15f, 0.15f, 0.95f), HitSwept = new Color(1f, 0.55f, 0.1f, 0.8f),
            HitIdle = new Color(0.6f, 0.6f, 0.6f, 0.45f), Grab = new Color(0.75f, 0.35f, 1f, 0.9f), Hurt = new Color(1f, 0.9f, 0.2f, 0.75f),
            HurtSafe = new Color(0.5f, 0.8f, 1f, 0.6f), Body = new Color(0.3f, 1f, 0.4f, 0.8f), Jostle = new Color(0.2f, 0.9f, 1f, 0.45f),
            Pushing = new Color(0.4f, 1f, 1f, 0.95f), Shield = new Color(1f, 1f, 1f, 0.6f), Landed = new Color(0.2f, 1f, 0.3f, 1f),
            Missed = new Color(1f, 0.1f, 0.2f, 1f);
        const float Z = -1f, Width = 0.45f;
        const int Segs = 12, ContactTicks = 40;

        readonly Transform root;
        readonly List<LineRenderer> pool = new List<LineRenderer>();
        int used;
        static Material mat;
        readonly List<(DevContact c, int until)> contacts = new List<(DevContact, int)>();
        readonly List<Vector3> pts = new List<Vector3>(64);
        int tick;

        public CombatDebug(Transform parent)
        {
            root = new GameObject("Combat debug").transform;
            root.SetParent(parent, false);
            root.gameObject.SetActive(false);
        }

        // After each sim step: what it recorded (and, while on, have it record).
        public void OnTick(SimWorld w, bool on)
        {
            tick++;
            if (!on)
            {
                w.devContacts = null;
                w.devJostle = null;
                contacts.Clear();
                return;
            }
            if (w.devContacts == null)
            {
                w.devContacts = new List<DevContact>();
                w.devJostle = new List<(int, int, double, double)>();
            }
            foreach (var c in w.devContacts) contacts.Add((c, tick + ContactTicks));
            contacts.RemoveAll(c => c.until < tick);
        }

        // The readout's lines: each fighter's move phase, this tick's pushes, the latest contacts and why.
        public string Lines(SimWorld w)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var f in w.fighters)
            {
                string ph = Combat.Phase(f);
                if (ph != null) sb.Append($"P{f.port + 1} {f.move}: {ph}   ");
            }
            if (sb.Length > 0) sb.Append('\n');
            if (w.devJostle != null)
                foreach (var j in w.devJostle) sb.Append($"jostle P{j.a + 1}<>P{j.b + 1} overlap {j.overlap:0.0} push {j.push:0.00}   ");
            if (w.devJostle != null && w.devJostle.Count > 0) sb.Append('\n');
            for (int i = Mathf.Max(0, contacts.Count - 4); i < contacts.Count; i++)
            {
                var c = contacts[i].c;
                sb.Append($"{(c.accepted ? "+" : "x")} P{c.attacker + 1} {c.move} box {c.hitbox} f{c.frame} -> P{c.victim + 1}: {c.result}\n");
            }
            return sb.ToString();
        }

        public int Rows(SimWorld w)
        {
            int n = 0;
            foreach (var f in w.fighters) if (Combat.Phase(f) != null) { n = 1; break; }
            if (w.devJostle != null && w.devJostle.Count > 0) n++;
            return n + Mathf.Min(4, contacts.Count);
        }

        // Per rendered frame.
        public void Draw(SimWorld w, bool on)
        {
            root.gameObject.SetActive(on && w != null);
            if (!on || w == null) return;
            used = 0;
            var pushing = new HashSet<int>();
            if (w.devJostle != null) foreach (var j in w.devJostle) { pushing.Add(j.a); pushing.Add(j.b); }
            foreach (var f in w.fighters)
            {
                if (!f.IsActive || f.state == FState.KO || f.state == FState.RESPAWN && f.stateFrame < 2) continue;
                var def = GameData.Character(f.charId);
                // the body: ECB diamond, the jostle box
                Poly(Body, false, new Vector3((float)f.x, (float)f.y, Z), new Vector3((float)(f.x + def.ecbW), (float)(f.y + def.ecbH / 2), Z),
                    new Vector3((float)f.x, (float)(f.y + def.ecbH), Z), new Vector3((float)(f.x - def.ecbW), (float)(f.y + def.ecbH / 2), Z));
                float jx0 = (float)(f.x - def.jostleW), jx1 = (float)(f.x + def.jostleW), jy0 = (float)f.y, jy1 = (float)(f.y + def.ecbH);
                Poly(pushing.Contains(f.port) ? Pushing : Jostle, false, new Vector3(jx0, jy0, Z), new Vector3(jx1, jy0, Z), new Vector3(jx1, jy1, Z), new Vector3(jx0, jy1, Z));
                // hurtboxes
                bool safe = Combat.IsIntangible(f);
                foreach (var c in Combat.GetHurtboxes(f, def)) Capsule(c, safe ? HurtSafe : Hurt);
                if (f.state == FState.SHIELD || f.state == FState.SHIELD_STUN) Capsule(Combat.ShieldCapsule(f), Shield);
                // the move's boxes: out now (stretched back over last tick), and the rest of them where they'd be
                var active = Combat.GetActiveHitboxes(f);
                var m = f.move != null ? Actions.MoveOf(f) : null;
                if (m != null)
                    foreach (var hb in m.hitboxes)
                    {
                        if (active.Exists(a => a.hb == hb)) continue;
                        double x = f.x + hb.x * f.facing, y = f.y + hb.y;
                        Capsule(new Capsule { ax = x, ay = y, bx = hb.x2.HasValue ? f.x + hb.x2.Value * f.facing : x, by = hb.y2.HasValue ? f.y + hb.y2.Value : y, r = hb.r }, HitIdle);
                    }
                foreach (var c in active)
                {
                    var col = c.hb.isGrab ? Grab : HitNow;
                    if (c.ax != c.bx || c.ay != c.by) Capsule(c, c.hb.isGrab ? Grab : HitSwept);
                    Capsule(new Capsule { ax = c.ax, ay = c.ay, bx = c.ax, by = c.ay, r = c.r }, col);
                }
            }
            foreach (var (c, _) in contacts)
            {
                float s = 1.6f;
                var p = new Vector3((float)c.x, (float)c.y, Z - 0.5f);
                Line(c.accepted ? Landed : Missed, p + new Vector3(-s, -s), p + new Vector3(s, s));
                Line(c.accepted ? Landed : Missed, p + new Vector3(-s, s), p + new Vector3(s, -s));
            }
            for (int i = used; i < pool.Count; i++) pool[i].positionCount = 0;
        }

        void Capsule(Capsule c, Color col)
        {
            pts.Clear();
            float ax = (float)c.ax, ay = (float)c.ay, bx = (float)c.bx, by = (float)c.by, r = (float)c.r;
            float ang = Mathf.Atan2(by - ay, bx - ax);
            if (ax == bx && ay == by) ang = 0;
            // round the b end (from +90 to -90 about its direction), then the a end
            for (int i = 0; i <= Segs; i++)
            {
                float t = ang + Mathf.PI / 2 - Mathf.PI * i / Segs;
                pts.Add(new Vector3(bx + Mathf.Cos(t) * r, by + Mathf.Sin(t) * r, Z));
            }
            for (int i = 0; i <= Segs; i++)
            {
                float t = ang - Mathf.PI / 2 - Mathf.PI * i / Segs;
                pts.Add(new Vector3(ax + Mathf.Cos(t) * r, ay + Mathf.Sin(t) * r, Z));
            }
            Emit(col, true);
        }

        void Poly(Color col, bool open, params Vector3[] ps)
        {
            pts.Clear();
            pts.AddRange(ps);
            Emit(col, !open);
        }

        void Line(Color col, Vector3 a, Vector3 b)
        {
            pts.Clear();
            pts.Add(a);
            pts.Add(b);
            Emit(col, false);
        }

        void Emit(Color col, bool loop)
        {
            if (used >= pool.Count) pool.Add(Make());
            var lr = pool[used++];
            lr.loop = loop;
            lr.startColor = lr.endColor = col;
            lr.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
        }

        LineRenderer Make()
        {
            if (mat == null)
            {
                // drawn over everything (no depth test), so a box inside a model still shows
                var sh = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default"); // (the debug launch paths' shader, if that's stripped)
                mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 4000 };
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_Cull", (int)CullMode.Off);
                mat.SetInt("_ZWrite", 0);
                mat.SetInt("_ZTest", (int)CompareFunction.Always);
            }
            var go = new GameObject("box");
            go.transform.SetParent(root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = mat;
            lr.startWidth = lr.endWidth = Width;
            lr.numCornerVertices = 1;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }
    }
}
