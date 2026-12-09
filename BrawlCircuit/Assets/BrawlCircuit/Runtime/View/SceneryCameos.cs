using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // Flat 2D cameo characters standing in a scenery set (scenery "spriteCameos": Cartman's House's South Park kids, the
    // owner's sprite pack, tools/props/southpark_cameos.py -> backdrops/spc_*). Each is one static full-body picture on a
    // card stood upright at its feet in the set's own space (model units, like the movers), facing the camera; the motion
    // is cut-out motion of the whole picture, not frames: walking along "walk" [x0, x1] at "speed" (units a second) with a
    // step bob and a rock about the feet, turning round (mirrored) at each end, now and then stopping ("rest": seconds)
    // to stand, breathing and swaying; or just standing ("walk" left out). "height" in model units, "at" [x, y, z] where
    // its feet stand, "phase" seconds into its loop. Presentation only.
    public class SceneryCameos
    {
        class Cameo
        {
            public Transform t;
            public float height, aspect, speed, rest, phase, x0, x1;
            public Vector3 at;
            public bool walks;
        }

        readonly List<Cameo> cameos = new List<Cameo>();

        public SceneryCameos(Transform space, object list, Func<string, Texture2D> tex, Func<Texture2D, Material> mat, List<Mesh> meshes)
        {
            foreach (var c in (list as List<object>) ?? new List<object>())
            {
                var t = tex(Json.Str(c, "file"));
                if (t == null) continue;
                var a = Json.Arr(c, "at");
                if (a == null || a.Count < 3) continue;
                var w = Json.Arr(c, "walk");
                var cm = new Cameo
                {
                    height = (float)Json.Num(c, "height", 66),
                    aspect = t.width / (float)t.height,
                    speed = (float)Json.Num(c, "speed", 40),
                    rest = (float)Json.Num(c, "rest", 4),
                    phase = (float)Json.Num(c, "phase", 0),
                    at = new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]),
                    walks = w != null && w.Count == 2,
                };
                if (cm.walks) { cm.x0 = (float)(double)w[0]; cm.x1 = (float)(double)w[1]; }
                // a card standing on its bottom edge (the feet), as wide as the picture
                var mesh = new Mesh { name = "Cameo " + Json.Str(c, "file") };
                float hw = cm.height * cm.aspect / 2;
                mesh.SetVertices(new List<Vector3> { new Vector3(-hw, 0, 0), new Vector3(hw, 0, 0), new Vector3(hw, cm.height, 0), new Vector3(-hw, cm.height, 0) });
                mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                mesh.RecalculateBounds();
                meshes.Add(mesh);
                var go = new GameObject("Cameo " + Json.Str(c, "file"));
                go.transform.SetParent(space, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat(t);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                cm.t = go.transform;
                cameos.Add(cm);
                Pose(cm, 0);
            }
        }

        public void Step(float clock)
        {
            foreach (var c in cameos) Pose(c, clock);
        }

        // Where it is and how it stands at this time: out and back along its walk with a rest at each end.
        static void Pose(Cameo c, float clock)
        {
            float time = clock + c.phase, x = c.at.x, bob = 0, rock, breathe = 1;
            int dir = 1;
            bool walking = false;
            if (c.walks && c.speed > 0)
            {
                float len = Mathf.Abs(c.x1 - c.x0), leg = len / c.speed, cycle = 2 * (leg + c.rest);
                float u = ((time % cycle) + cycle) % cycle;
                if (u < leg) { x = Mathf.Lerp(c.x0, c.x1, u / leg); walking = true; dir = c.x1 >= c.x0 ? 1 : -1; }
                else if (u < leg + c.rest) { x = c.x1; dir = c.x1 >= c.x0 ? 1 : -1; }
                else if (u < 2 * leg + c.rest) { x = Mathf.Lerp(c.x1, c.x0, (u - leg - c.rest) / leg); walking = true; dir = c.x1 >= c.x0 ? -1 : 1; }
                else { x = c.x0; dir = c.x1 >= c.x0 ? -1 : 1; }
            }
            if (walking)
            {
                // a step about every 0.32 s: up off the ground and a rock from foot to foot
                float s = time * Mathf.PI / 0.32f;
                bob = Mathf.Abs(Mathf.Sin(s)) * c.height * 0.045f;
                rock = Mathf.Sin(s) * 4f;
            }
            else
            {
                rock = Mathf.Sin(time * 1.3f) * 1.6f;
                breathe = 1 + Mathf.Sin(time * 2.1f) * 0.012f;
            }
            c.t.localPosition = new Vector3(x, c.at.y + bob, c.at.z);
            c.t.localRotation = Quaternion.Euler(0, 0, rock);
            c.t.localScale = new Vector3(dir, breathe, 1);
        }
    }
}
