// The stage mirrored in the fighters' metal and gloss (Toon.shader's _BC_EnvCube): one small picture of the set taken all
// round from over the deck as the match loads, before the fighters are there, its blurrier copies (mips) used for rougher
// metal. Only on a stage with a look profile; off with SETTINGS > GRAPHICS > REFLECTIONS (_BC_Reflect scales it).
// Presentation only.
using UnityEngine;

namespace BrawlCircuit.View
{
    public class StageReflection
    {
        const int Size = 128;
        static readonly int CubeId = Shader.PropertyToID("_BC_EnvCube"), AmtId = Shader.PropertyToID("_BC_EnvAmt");
        RenderTexture cube;

        public StageReflection(SceneryStage scenery)
        {
            if (!Render.Gfx.Current.reflections) return;
            cube = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32)
            {
                name = "stage reflection", dimension = UnityEngine.Rendering.TextureDimension.Cube, useMipMap = true, autoGenerateMips = false,
                filterMode = FilterMode.Trilinear
            };
            var go = new GameObject("Stage reflection camera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.transform.position = new Vector3(0, 40, 0);
            cam.nearClipPlane = 2; cam.farClipPlane = 3500;
            cam.fieldOfView = 90; cam.aspect = 1;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.ambientEquatorColor;
            cam.allowHDR = false; cam.allowMSAA = false;
            scenery.Pose(cam);
            bool ok = cam.RenderToCubemap(cube);
            Object.Destroy(go);
            if (!ok) { Release(); return; }
            cube.GenerateMips();
            Shader.SetGlobalTexture(CubeId, cube);
            Shader.SetGlobalFloat(AmtId, 1);
        }

        public void Release()
        {
            Shader.SetGlobalFloat(AmtId, 0);
            if (cube == null) return;
            cube.Release();
            Object.Destroy(cube);
            cube = null;
        }
    }
}
