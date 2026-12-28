// =============================================================================
// EffectsView.Kaiser.cs - Kaiser's gear and marks, drawn from the sim's state and events (Sim/Engine/Gadgets.cs):
//   * the Recon Drone over the stage (its rotors spinning, leaning into its patrol, a scan line sweeping from its eye), and in
//     his hand as he launches it; the armed one's shot
//   * the green reticle on whoever is Marked, blinking as it runs out: it's drawn over everything, so nobody hides from it
//   * his laser sight while he aims, the bark's shockwaves, the flashbang's white flash, the breach charge, the baton's current
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color NightGreen = new Color(0.32f, 1f, 0.42f);
        const float DroneScale = 36;                 // game units to the model's metre (0.4 m across the rotors): bigger than life, to be seen up there

        class DroneFx { public GameObject go; public List<Transform> rotors = new List<Transform>(); public LineRenderer scan; public bool armed; public float lean, lastX; }
        class MarkFx { public GameObject go; public Material mat; public float age; }

        readonly Dictionary<int, DroneFx> drones = new Dictionary<int, DroneFx>();
        readonly Dictionary<int, MarkFx> marks = new Dictionary<int, MarkFx>();
        readonly Dictionary<int, LineRenderer> sights = new Dictionary<int, LineRenderer>();

        // One-shots; true if the event is fully handled here.
        bool KaiserEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, h = HeightOf(e.port);
            switch (e.type)
            {
                case "reconOn":
                    Flash(x, y, NightGreen, h * 0.8f, 12);
                    ShockRing(x, y, h * 0.9f, 14, NightGreen, false);
                    return true;
                case "reconOff":
                    Flash(x, y, NightGreen, h * 0.35f, 8, 0.5f);
                    return true;
                case "marked":
                    ShockRing(x, y, h * 1.3f, 14, NightGreen, false);
                    Flash(x, y, NightGreen, h * 0.6f, 10, 0.7f);
                    return true;
                case "kaiserBark": // three shockwaves out of his mouth, one after another
                {
                    float side = e.dx < 0 ? -1 : 1, mx = x + (float)e.dx * 0.6f, my = y + (float)e.dy;
                    for (int i = 0; i < 3; i++)
                    {
                        int n = i;
                        Later(i * 2.5f, () => ShockCones(mx + side * n * 4.5f, my - n * 0.6f, new Vector2(side, 0), h * 0.8f, 0.45f + n * 0.12f, new Color(1f, 0.96f, 0.82f)));
                    }
                    Streak(mx, my, new Vector2(side, 0.25f), 9, 0.6f, Color.white, 8);
                    Streak(mx, my, new Vector2(side, -0.25f), 9, 0.6f, Color.white, 8);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                }
                case "kaiserBarkUp":
                {
                    float mx = x + (float)e.dx, my = y + (float)e.dy;
                    for (int i = 0; i < 3; i++)
                    {
                        int n = i;
                        Later(i * 2.5f, () => ShockCones(mx, my + n * 5, Vector2.up, h * 0.8f, 0.45f + n * 0.12f, new Color(1f, 0.96f, 0.82f)));
                    }
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                }
                case "droneOn":
                    ShockRing(x, y, 12, 14, NightGreen, false);
                    return true;
                case "droneShot":
                {
                    var d = new Vector2((float)e.dx, (float)e.dy).normalized;
                    Flash(x + d.x * 3, y + d.y * 3 - 1, NightGreen, 7, 8);
                    Streak(x + d.x * 6, y + d.y * 6 - 1, d, 12, 1.1f, Color.white, 7);
                    return true;
                }
                case "droneOff":
                    Sparks(x, y, NightGreen, 8, 1.2f, 16);
                    Smoke(x, y, 4);
                    return true;
                case "chargeStuck":
                    Flash(x, y, new Color(1f, 0.25f, 0.2f), 6, 9);
                    Sparks(x, y, new Color(1f, 0.7f, 0.4f), 5, 0.9f, 12);
                    return true;
                case "explode" when e.id == "flashBurst": // the flashbang over his head: white, for a moment everywhere
                    Sheet("flashbang-burst", x, y, 28, Color.white);
                    Flash(x, y, Color.white, 15, 12, 1);
                    ScreenFlash(Color.white, 0.22f, 9);
                    PropSmoke(x, y, 14);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
            }
            return false;
        }

        void ClearKaiser()
        {
            foreach (var d in drones.Values) Object.Destroy(d.go);
            foreach (var m in marks.Values) { Object.Destroy(m.go); Object.Destroy(m.mat); }
            foreach (var l in sights.Values) if (l != null) Object.Destroy(l.gameObject);
            drones.Clear();
            marks.Clear();
            sights.Clear();
        }

        void KaiserLoops(SimWorld w)
        {
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                if (def == null) continue;
                MarkReticle(w, f, (float)def.height);
                if (def.drone != null) DroneLoop(w, f);
                if (def.recon == null || def.recon.pose != "recon") continue;
                LaserSight(f, (float)def.height);
                // the baton crackling: a spit of it as the charge nears full, then all along it, held and through the slam
                if (f.move == "fsmash" && (f.charging || f.stateFrame < 26) && def.Move("fsmash") is MoveDef sm && bonePos?.Invoke(f.port, "handslot.r") is Vector3 hand)
                {
                    float charge = (float)sm.ChargeFraction(f.chargeFrames);
                    if (charge < 0.6f || w.frame % (charge >= 0.98f ? 1 : 3) != 0) continue;
                    // (cocked back over his shoulder while he holds it, out ahead and down once it's swung)
                    var along = f.charging ? new Vector2(-0.86f * f.facing, 0.5f) : new Vector2(0.8f * f.facing, -0.6f);
                    var at = (Vector2)hand + along * Random.Range(1f, 8f);
                    var blue = new Color(0.45f, 0.8f, 1f);
                    Streak(at.x, at.y, Random.insideUnitCircle.normalized, Random.Range(5f, 10f) * charge, 0.7f, blue, 5);
                    Streak(at.x, at.y, Random.insideUnitCircle.normalized, Random.Range(3f, 6f) * charge, 0.35f, Color.white, 4);
                    if (charge >= 0.98f) { Flash(at.x, at.y, blue, 5, 5, 0.6f); Sparks(at.x, at.y, blue, 1, 1.2f, 8); }
                }
            }
        }

        // --- the drone ----------------------------------------------------------------------------------------------------------
        void DroneLoop(SimWorld w, Fighter f)
        {
            // still in his hand: over the palm he launches it from, till the move's "drone" event
            int level = f.droneLeft > 0 ? f.droneLevel : 0;
            Vector2? at = level > 0 ? new Vector2((float)f.droneX, (float)f.droneY) : (Vector2?)null;
            if (f.state == FState.SPECIAL && (f.move == "super1" || f.move == "super2"))
            {
                int held = f.move == "super2" ? 2 : 1;
                int go = 0;
                foreach (var e in GameData.Character(f).Move(f.move).events) if (e.t == "drone") go = e.f;
                if (f.stateFrame >= 6 && f.stateFrame < go && bonePos?.Invoke(f.port, held == 2 ? "handslot.l" : "handslot.r") is Vector3 palm)
                {
                    level = held;
                    at = new Vector2(palm.x, palm.y + 2.2f);
                }
            }
            drones.TryGetValue(f.port, out var d);
            if (d != null && (at == null || d.armed != level >= 2)) { Object.Destroy(d.go); drones.Remove(f.port); d = null; }
            if (at == null) return;
            var p = at.Value;
            if (d == null)
            {
                var asset = ModelLibrary.Get("assets/models/props/kaiser_drone" + (level >= 2 ? "_armed" : "") + ".glb");
                if (asset == null || root == null) return;
                d = new DroneFx { go = asset.Instantiate(root), armed = level >= 2, lastX = p.x };
                d.go.name = "Recon Drone P" + (f.port + 1);
                Mats.GlowParts(d.go);
                foreach (var t in d.go.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = root.gameObject.layer;
                    if (t.name.StartsWith("rotor")) d.rotors.Add(t);
                }
                // (painted near black: lifted, so its body stands out from a dark stage's sky, and edged in its lamps' colour)
                foreach (var r in d.go.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.materials) // (its own copies)
                    {
                        if (m.HasProperty("_Color")) { var c = m.color; m.color = new Color(c.r * 2.8f, c.g * 2.9f, c.b * 2.8f, c.a); }
                        if (m.HasProperty("_Rim")) m.SetColor("_Rim", d.armed ? new Color(1f, 0.55f, 0.42f) : new Color(0.62f, 1f, 0.6f));
                    }
                d.go.transform.localScale = Vector3.one * DroneScale;
                d.scan = SightLine(d.go.name + " scan", 1.1f);
                d.scan.transform.SetParent(d.go.transform, true);
                drones[f.port] = d;
            }
            float t60 = w.frame;
            bool flying = f.droneLeft > 0 && level == f.droneLevel && at.Value.x == (float)f.droneX;
            d.lean = Mathf.Lerp(d.lean, Mathf.Clamp((p.x - d.lastX) * 14, -18, 18), 0.12f);
            d.lastX = p.x;
            float bob = flying ? Mathf.Sin(t60 * 0.09f) * 0.7f : 0;
            // about to go: it blinks out
            d.go.SetActive(!(flying && f.droneLeft < 60 && f.droneLeft / 4 % 2 == 0));
            d.go.transform.localPosition = new Vector3(p.x, p.y + bob, -3);
            d.go.transform.localRotation = Quaternion.Euler(-14, 28 + Mathf.Sin(t60 * 0.02f) * 16, -d.lean);
            for (int i = 0; i < d.rotors.Count; i++) d.rotors[i].localRotation = Quaternion.Euler(0, t60 * (i % 2 == 0 ? 47 : -47), 0);
            // its lamps, green and pulsing (the armed one's red), so it reads against any sky; its scan sweeping the floor
            if (flying && w.frame % 5 == 0) Flash(p.x, p.y + bob - 0.6f, d.armed ? new Color(1f, 0.35f, 0.25f) : NightGreen, 6.5f + 1.5f * Mathf.Sin(t60 * 0.15f), 10, 0.5f);
            d.scan.enabled = flying;
            if (flying)
            {
                float sweep = Mathf.Sin(t60 * 0.05f) * 26;
                var from = root.TransformPoint(new Vector3(p.x, p.y + bob - 1, -2.9f));
                d.scan.SetPosition(0, from);
                d.scan.SetPosition(1, root.TransformPoint(new Vector3(p.x + sweep, p.y - 58, -2.9f)));
                d.scan.startColor = new Color(NightGreen.r, NightGreen.g, NightGreen.b, 0.6f);
                d.scan.endColor = new Color(NightGreen.r, NightGreen.g, NightGreen.b, 0);
            }
        }

        LineRenderer SightLine(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.layer = root.gameObject.layer;
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Mats.Glow(Color.white);
            l.useWorldSpace = true;
            l.positionCount = 2;
            float k = root.lossyScale.x;
            l.startWidth = width * k;
            l.endWidth = width * k;
            l.numCapVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }

        // --- the Mark -------------------------------------------------------------------------------------------------------------
        // Four corner brackets closing in on them, then turning slowly with a dot in the middle.
        void MarkReticle(SimWorld w, Fighter f, float h)
        {
            marks.TryGetValue(f.port, out var m);
            bool on = f.markTimer > 0 && f.IsActive;
            if (!on)
            {
                if (m != null) { Object.Destroy(m.go); Object.Destroy(m.mat); marks.Remove(f.port); }
                return;
            }
            if (m == null)
            {
                m = new MarkFx { go = new GameObject("Mark P" + (f.port + 1)), mat = Mats.Unlit(new Color(NightGreen.r, NightGreen.g, NightGreen.b, 0.9f), true) };
                m.mat.renderQueue = 3900; // (over whatever they're standing behind)
                m.go.transform.SetParent(root, false);
                for (int i = 0; i < 4; i++)
                {
                    var corner = new GameObject("corner").transform;
                    corner.SetParent(m.go.transform, false);
                    corner.localRotation = Quaternion.Euler(0, 0, 90 * i);
                    foreach (var (p, s) in new[] { (new Vector3(0.38f, 0.5f, 0), new Vector3(0.26f, 0.035f, 0.01f)), (new Vector3(0.4925f, 0.38f, 0), new Vector3(0.035f, 0.26f, 0.01f)) })
                    {
                        var bar = Mats.Primitive(PrimitiveType.Cube, corner, m.mat).transform;
                        bar.localPosition = p;
                        bar.localScale = s;
                    }
                }
                Mats.Primitive(PrimitiveType.Sphere, m.go.transform, m.mat).transform.localScale = Vector3.one * 0.06f;
                foreach (var t in m.go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
                marks[f.port] = m;
            }
            m.age++;
            float close = Mathf.SmoothStep(0, 1, Mathf.Clamp01(m.age / 12f));
            // (a drone's Mark is renewed every tick, so its timer sits low: only his laser's winds down to a blink)
            bool blink = f.markTimer > 6 && f.markTimer < 70 && f.markTimer / 5 % 2 == 0;
            m.go.SetActive(!blink);
            m.go.transform.localPosition = new Vector3((float)f.x, (float)f.y + h * 0.52f, -4);
            m.go.transform.localRotation = Quaternion.Euler(0, 0, 45 * (1 - close) + Mathf.Sin(w.frame * 0.04f) * 6);
            m.go.transform.localScale = Vector3.one * h * Mathf.Lerp(1.7f, 0.78f, close);
        }

        // --- his laser sight, from the goggles along his aim, while he lines the Mark up --------------------------------------------
        void LaserSight(Fighter f, float h)
        {
            sights.TryGetValue(f.port, out var l);
            bool on = f.state == FState.SPECIAL && f.move == "nspecialRecon" && f.stateFrame >= 5 && f.stateFrame < 17 && bonePos != null;
            if (!on) { if (l != null) l.enabled = false; return; }
            if (l == null) sights[f.port] = l = SightLine("Laser sight P" + (f.port + 1), 0.35f);
            var from = bonePos(f.port, "goggles") ?? new Vector3((float)f.x, (float)f.y + h * 0.84f, 0);
            var dir = new Vector2((float)f.aimX, (float)f.aimY);
            if (dir.sqrMagnitude < 0.04f) dir = new Vector2(f.facing, 0);
            dir.Normalize();
            l.enabled = true;
            l.SetPosition(0, root.TransformPoint(new Vector3(from.x, from.y, -3)));
            l.SetPosition(1, root.TransformPoint(new Vector3(from.x + dir.x * 90, from.y + dir.y * 90, -3)));
            float a = 0.35f + 0.3f * Mathf.InverseLerp(5, 16, f.stateFrame);
            l.startColor = new Color(NightGreen.r, NightGreen.g, NightGreen.b, a);
            l.endColor = new Color(NightGreen.r, NightGreen.g, NightGreen.b, 0);
        }
    }
}
