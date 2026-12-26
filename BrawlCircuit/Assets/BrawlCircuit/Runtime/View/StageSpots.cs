// =============================================================================
// StageSpots.cs - a stage's moving spotlights (scenery "spots": SceneryStage): up to six cones of light swept over the
// stage, fed to the fighters' Toon shader and the set's SceneryLit as globals (a pool of light on the deck and the field,
// a lift and a rim on the fighters inside it), each with an optional visible beam (BrawlCircuit/LightBeam) and an
// optional moving shadow under the fighters it falls on (ContactShadows reads Reach / shadow here).
// The shaders' own forward pass only takes the sun, so these are not Unity lights: cheap, and no extra passes.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class StageSpots
    {
        public const int Max = 6;
        public static int Count;
        // xyz the light's position, w its reach (beyond it the light is gone)
        public static readonly Vector4[] pos = new Vector4[Max];
        // xyz where it points (unit), w the cosine of the cone's outer edge
        public static readonly Vector4[] dir = new Vector4[Max];
        // rgb its colour x intensity, w the cosine of the cone's inner edge (full strength inside)
        public static readonly Vector4[] col = new Vector4[Max];
        // how dark the fighters' shadow from each light is (0: none)
        public static readonly float[] shadow = new float[Max];

        static readonly int PosId = Shader.PropertyToID("_BC_SpotPos"), DirId = Shader.PropertyToID("_BC_SpotDir"),
                            ColId = Shader.PropertyToID("_BC_SpotCol"), CountId = Shader.PropertyToID("_BC_SpotN");

        public static void Push()
        {
            Shader.SetGlobalVectorArray(PosId, pos);
            Shader.SetGlobalVectorArray(DirId, dir);
            Shader.SetGlobalVectorArray(ColId, col);
            Shader.SetGlobalFloat(CountId, Count);
        }

        public static void Clear()
        {
            Count = 0;
            for (int i = 0; i < Max; i++) { pos[i] = dir[i] = col[i] = Vector4.zero; shadow[i] = 0; }
            Push();
        }

        // How much of light i reaches point p (0 outside its cone or reach, 1 in its core): the shaders' own falloff.
        public static float Reach(int i, Vector3 p)
        {
            if (i >= Count) return 0;
            Vector3 lp = pos[i];
            var d = p - lp;
            float dist = d.magnitude;
            if (dist < 1e-3f || dist > pos[i].w) return 0;
            float cos = Vector3.Dot(d / dist, (Vector3)dir[i]);
            float t = Mathf.InverseLerp(dir[i].w, col[i].w, cos);
            return t * t * (3 - 2 * t);
        }
    }
}
