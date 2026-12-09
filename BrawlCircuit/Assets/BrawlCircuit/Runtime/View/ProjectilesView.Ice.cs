// Frozone's ice path (ProjectilesView's part). The sim lays it as flat ledges, a step of ice under his feet every few
// frames (SimWorld.LayIce); each slide's ledges (IceLedge.path) are drawn here as one continuous blade of ice following
// his rise and fall: its top where the ledges are, a crowned, faceted crystal body under it with a jagged keel and teeth
// of ice hanging off it, narrowing to a sharp point at both ends. See-through toon ice (the Ice shader), glinting now and
// then. Melting ledges (the oldest end first) thin and fade where they are; a melted one is gone from the path, and the
// path's new end is pointed again.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        class IcePathView
        {
            public GameObject go;
            public Mesh mesh;
            public float seed;
        }

        readonly Dictionary<int, IcePathView> icePaths = new Dictionary<int, IcePathView>();
        readonly Dictionary<int, List<IceLedge>> iceByPath = new Dictionary<int, List<IceLedge>>();
        static Material icePathMat;

        // How the blade is built (world units): its thickness full and melted, its depth (into the screen), the length of
        // its pointed ends, the spacing of its cross-sections.
        const float IceThick = 5.5f, IceThin = 1.2f, IceDepth = 16, IceTipLen = 16, IceStep = 2f;

        // Its cross-section, round from the near top edge (h: down from the top along the path's normal, in thicknesses;
        // z: across its depth, -0.5 the near side), and how bright each corner is (the top frosty white, the keel deep).
        static readonly Vector2[] IceRing =
        {
            new Vector2(-0.12f, -0.5f), new Vector2(0, 0.04f), new Vector2(-0.12f, 0.5f),  // its top: two facets either side of a crown
            new Vector2(-0.5f, 0.44f), new Vector2(-0.92f, 0.12f),                          // the far side, down to the keel
            new Vector2(-1f, -0.14f), new Vector2(-0.48f, -0.45f),                          // the keel, back up the near side
        };
        static readonly float[] IceRingLight = { 1f, 1f, 1f, 0.8f, 0.68f, 0.68f, 0.85f };

        // scratch, reused every frame
        readonly List<Vector2> iceCtl = new List<Vector2>();
        readonly List<float> iceCtlMelt = new List<float>();
        readonly List<Vector3> iceStation = new List<Vector3>(); // x, y, melt (0 gone .. 1 solid)
        readonly List<float> iceAlong = new List<float>();
        readonly List<Vector3> iceV = new List<Vector3>(), iceN = new List<Vector3>();
        readonly List<Color> iceC = new List<Color>();
        readonly List<int> iceT = new List<int>();
        readonly Vector3[] ring = new Vector3[7];
        readonly Vector3[] ringPrev = new Vector3[7];

        void UpdateIce(SimWorld w, float dtFrames)
        {
            if (lowFx) { UpdateIceSlabs(w); return; }
            foreach (var list in iceByPath.Values) list.Clear();
            foreach (var l in w.ice)
            {
                if (!iceByPath.TryGetValue(l.path, out var list)) iceByPath[l.path] = list = new List<IceLedge>();
                list.Add(l);
            }
            foreach (var kv in iceByPath)
            {
                if (kv.Value.Count == 0) continue;
                if (!icePaths.TryGetValue(kv.Key, out var ip))
                {
                    if (icePathMat == null) icePathMat = Mats.Ice(new Color(0.8f, 0.94f, 1f, 0.92f));
                    ip = new IcePathView { go = new GameObject("Ice path"), mesh = new Mesh { name = "ice path" }, seed = kv.Key * 2.39f % 6.28f };
                    ip.mesh.MarkDynamic();
                    ip.go.transform.SetParent(root, false);
                    ip.go.AddComponent<MeshFilter>().sharedMesh = ip.mesh;
                    var mr = ip.go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = icePathMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    icePaths[kv.Key] = ip;
                }
                BuildIcePath(ip, kv.Value, dtFrames);
            }
            List<int> gone = null;
            foreach (var kv in icePaths)
                if (!iceByPath.TryGetValue(kv.Key, out var l) || l.Count == 0) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null)
                foreach (var key in gone)
                {
                    Object.Destroy(icePaths[key].go);
                    Object.Destroy(icePaths[key].mesh);
                    icePaths.Remove(key);
                    iceByPath.Remove(key);
                }
        }

        void DestroyIce()
        {
            foreach (var ip in icePaths.Values) { Object.Destroy(ip.go); Object.Destroy(ip.mesh); }
            icePaths.Clear();
            iceByPath.Clear();
            foreach (var g in iceSlabs.Values) Object.Destroy(g);
            iceSlabs.Clear();
        }

        // Low performance: a translucent slab of ice per ledge (its top is the ledge), thinning as it melts.
        readonly Dictionary<int, GameObject> iceSlabs = new Dictionary<int, GameObject>();
        readonly HashSet<int> seenSlabs = new HashSet<int>();
        static Material iceSlabMat;

        void UpdateIceSlabs(SimWorld w)
        {
            seenSlabs.Clear();
            foreach (var l in w.ice)
            {
                seenSlabs.Add(l.uid);
                if (!iceSlabs.TryGetValue(l.uid, out var go))
                {
                    if (iceSlabMat == null) iceSlabMat = Mats.Unlit(new Color(0.78f, 0.93f, 1f, 0.75f));
                    go = Mats.Primitive(PrimitiveType.Cube, root, iceSlabMat);
                    go.name = "Ice";
                    iceSlabs[l.uid] = go;
                }
                float melt = Melt(l), th = Mathf.Lerp(0.8f, 3.2f, melt);
                go.transform.localPosition = new Vector3((float)(l.x1 + l.x2) / 2, (float)l.y - th / 2, 0);
                go.transform.localScale = new Vector3((float)(l.x2 - l.x1), th, 16 * Mathf.Lerp(0.6f, 1, melt));
            }
            List<int> gone = null;
            foreach (var uid in iceSlabs.Keys) if (!seenSlabs.Contains(uid)) (gone ??= new List<int>()).Add(uid);
            if (gone != null) foreach (var uid in gone) { Object.Destroy(iceSlabs[uid]); iceSlabs.Remove(uid); }
        }

        static float Melt(IceLedge l) => l.life < l.melt ? Mathf.Clamp01(l.life / (float)Mathf.Max(1, l.melt)) : 1;

        void BuildIcePath(IcePathView ip, List<IceLedge> ledges, float dtFrames)
        {
            ledges.Sort((a, b) => a.uid.CompareTo(b.uid)); // the order he laid them
            iceV.Clear(); iceN.Clear(); iceC.Clear(); iceT.Clear();
            // one run per stretch of ledges that meet end to end (a gap - none normally - starts another, pointed again)
            int from = 0;
            for (int i = 1; i <= ledges.Count; i++)
            {
                bool meets = i < ledges.Count && ledges[i].x1 <= ledges[i - 1].x2 + 1 && ledges[i].x2 >= ledges[i - 1].x1 - 1;
                if (meets) continue;
                IceRun(ip, ledges, from, i, dtFrames);
                from = i;
            }
            ip.mesh.Clear();
            ip.mesh.SetVertices(iceV);
            ip.mesh.SetNormals(iceN);
            ip.mesh.SetColors(iceC);
            ip.mesh.SetTriangles(iceT, 0);
            ip.mesh.RecalculateBounds();
        }

        // ledges[from..to): its centre line through the middles of the ledges, from the back of the first to the front of the
        // last, smoothed (Catmull-Rom) and cut into cross-sections every IceStep; then the blade round it.
        void IceRun(IcePathView ip, List<IceLedge> ledges, int from, int to, float dtFrames)
        {
            var first = ledges[from];
            var last = ledges[to - 1];
            float dir = (last.x1 + last.x2) >= (first.x1 + first.x2) ? 1 : -1;
            iceCtl.Clear(); iceCtlMelt.Clear();
            iceCtl.Add(new Vector2((float)(dir > 0 ? first.x1 : first.x2), (float)first.y)); iceCtlMelt.Add(Melt(first));
            for (int i = from; i < to; i++)
            {
                var l = ledges[i];
                iceCtl.Add(new Vector2((float)(l.x1 + l.x2) / 2, (float)l.y));
                iceCtlMelt.Add(Melt(l));
            }
            iceCtl.Add(new Vector2((float)(dir > 0 ? last.x2 : last.x1), (float)last.y)); iceCtlMelt.Add(Melt(last));

            iceStation.Clear(); iceAlong.Clear();
            float along = 0;
            for (int i = 0; i + 1 < iceCtl.Count; i++)
            {
                Vector2 p0 = iceCtl[Mathf.Max(0, i - 1)], p1 = iceCtl[i], p2 = iceCtl[i + 1], p3 = iceCtl[Mathf.Min(iceCtl.Count - 1, i + 2)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / IceStep));
                for (int k = 0; k < n; k++)
                {
                    float u = k / (float)n;
                    var p = CatmullRom(p0, p1, p2, p3, u);
                    if (iceStation.Count > 0) along += Vector2.Distance(p, iceStation[iceStation.Count - 1]);
                    iceStation.Add(new Vector3(p.x, p.y, Mathf.Lerp(iceCtlMelt[i], iceCtlMelt[i + 1], u)));
                    iceAlong.Add(along);
                }
            }
            var end = iceCtl[iceCtl.Count - 1];
            along += Vector2.Distance(end, iceStation[iceStation.Count - 1]);
            iceStation.Add(new Vector3(end.x, end.y, iceCtlMelt[iceCtlMelt.Count - 1]));
            iceAlong.Add(along);
            if (along < 0.5f) return;

            float tip = Mathf.Min(IceTipLen, along * 0.45f), thPrev = 0;
            for (int s = 0; s < iceStation.Count; s++)
            {
                var st = iceStation[s];
                var pos = new Vector2(st.x, st.y);
                // its normal (up off the path), from the line through its neighbours
                var a = iceStation[Mathf.Max(0, s - 1)];
                var b = iceStation[Mathf.Min(iceStation.Count - 1, s + 1)];
                var tan = new Vector2(b.x - a.x, b.y - a.y);
                tan = tan.sqrMagnitude > 1e-6f ? tan.normalized : new Vector2(dir, 0);
                var nrm = new Vector2(-tan.y, tan.x);
                if (nrm.y < 0) nrm = -nrm;
                // pointed at both ends; thinner, shallower and fainter where it's melting; jagged underneath
                float taper = Mathf.Pow(Mathf.Clamp01(Mathf.Min(iceAlong[s], along - iceAlong[s]) / tip), 0.8f);
                float melt = st.z, th = Mathf.Lerp(IceThin, IceThick, melt) * taper, depth = IceDepth * Mathf.Lerp(0.55f, 1, melt) * Mathf.Lerp(0.1f, 1, taper);
                float x = pos.x, sd = ip.seed;
                float jag = 0.85f + 0.3f * (0.5f + 0.5f * Mathf.Sin(x * 0.37f + sd)) * (0.5f + 0.5f * Mathf.Sin(x * 0.91f + sd * 2));
                float tooth = Mathf.Pow(Mathf.Max(0, Mathf.Sin(x * 0.55f + sd * 3)), 8) * 1.3f * melt;
                for (int r = 0; r < IceRing.Length; r++)
                {
                    float h = IceRing[r].x;
                    if (r >= 3) h *= jag;                // the underside uneven...
                    if (r == 4 || r == 5) h -= tooth * (r == 5 ? 1 : 0.55f); // ...and its teeth hanging off the keel
                    var q = pos + nrm * h * th;
                    ring[r] = new Vector3(q.x, q.y, IceRing[r].y * depth);
                }
                float alpha = Mathf.Lerp(0.3f, 1, melt);
                if (s > 0)
                {
                    var mid = (new Vector2(iceStation[s - 1].x, iceStation[s - 1].y) + pos) / 2 - nrm * Mathf.Max(th, thPrev) * 0.45f;
                    var core = new Vector3(mid.x, mid.y, 0);
                    for (int r = 0; r < IceRing.Length; r++)
                    {
                        int r2 = (r + 1) % IceRing.Length;
                        IceTri(ringPrev[r], ring[r], ring[r2], core, IceRingLight[r], IceRingLight[r], IceRingLight[r2], alpha);
                        IceTri(ringPrev[r], ring[r2], ringPrev[r2], core, IceRingLight[r], IceRingLight[r2], IceRingLight[r2], alpha);
                    }
                }
                System.Array.Copy(ring, ringPrev, ring.Length);
                thPrev = th;
            }

            // now and then a glint on it (more of them on a longer path)
            if (Random.value < along / 420f * dtFrames * 0.35f)
            {
                int s = Random.Range(0, iceStation.Count);
                if (iceStation[s].z > 0.5f) effects.IceGlint(iceStation[s].x, iceStation[s].y - 1.5f, Random.Range(2.5f, 4.5f));
            }
        }

        // A triangle of the blade with its own vertices and face normal (flat facets), turned to face away from `core`.
        void IceTri(Vector3 a, Vector3 b, Vector3 c, Vector3 core, float la, float lb, float lc, float alpha)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-8f) return; // (collapsed at a point)
            n.Normalize();
            if (Vector3.Dot(n, (a + b + c) / 3 - core) < 0) { (b, c) = (c, b); (lb, lc) = (lc, lb); n = -n; }
            int k = iceV.Count;
            iceV.Add(a); iceV.Add(b); iceV.Add(c);
            iceN.Add(n); iceN.Add(n); iceN.Add(n);
            iceC.Add(new Color(la, la, 1, alpha)); iceC.Add(new Color(lb, lb, 1, alpha)); iceC.Add(new Color(lc, lc, 1, alpha));
            iceT.Add(k); iceT.Add(k + 1); iceT.Add(k + 2);
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3);
        }
    }
}
