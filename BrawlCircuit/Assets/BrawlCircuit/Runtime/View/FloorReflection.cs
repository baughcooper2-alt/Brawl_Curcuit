// The fighters mirrored in a glossy floor (stage JSON "reflect": 0..1, the polished floors: Perry's Lair, the offices, the
// nightclub's disco floor, the lab). A second camera, mirrored in the floor's plane and cut off at it (an oblique near
// plane), sees only the fighters (their own layer, FighterLayer) at half resolution; a sheet lying on the floor shows
// what it saw where the floor is, faded with distance from the fighters' lane. Off with SETTINGS > GRAPHICS >
// REFLECTIONS. Presentation only.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class FloorReflection
    {
        public const int FighterLayer = 9; // (an unused layer: only this camera tells the fighters apart by it)
        readonly Camera main, cam;
        readonly RenderTexture rt;
        readonly GameObject sheet;
        readonly Material mat;
        readonly float floorY;
        int relayerTick;

        FloorReflection(Camera main, Transform parent, StageDef st, float amount)
        {
            this.main = main;
            var so = st.solids[0];
            floorY = (float)so.y2;
            var go = new GameObject("Floor reflection camera");
            go.transform.SetParent(parent, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << FighterLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            rt = new RenderTexture(Mathf.Max(64, Screen.width / 2), Mathf.Max(64, Screen.height / 2), 16, RenderTextureFormat.ARGB32) { name = "floor reflection" };
            cam.targetTexture = rt;
            var shader = Shader.Find("BrawlCircuit/FloorReflection");
            mat = new Material(shader);
            mat.SetTexture("_ReflTex", rt);
            mat.SetFloat("_Amount", amount);
            sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(sheet.GetComponent<Collider>());
            sheet.name = "Floor reflection";
            sheet.transform.SetParent(parent, false);
            float x0 = Mathf.Max((float)so.x1, -900), x1 = Mathf.Min((float)so.x2, 900);
            sheet.transform.localPosition = new Vector3((x0 + x1) / 2, floorY + 0.12f, 0);
            sheet.transform.localRotation = Quaternion.Euler(90, 0, 0);
            sheet.transform.localScale = new Vector3(x1 - x0, 120, 1);
            var r = sheet.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // A stage with a glossy floor gets one (none in a Battlefield form: its floor's a different piece, or with reflections off).
        public static FloorReflection Create(Camera main, Transform parent, StageDef st)
        {
            if (main == null || st == null || st.reflect <= 0 || st.battlefieldForm || st.solids.Count == 0) return null;
            if (!Render.Gfx.Current.reflections) return null;
            if (Shader.Find("BrawlCircuit/FloorReflection") == null) return null;
            return new FloorReflection(main, parent, st, Mathf.Clamp01((float)st.reflect));
        }

        public void Update(List<FighterView> views)
        {
            if (cam == null || main == null) return;
            // the fighters (and anything they hold) on the reflected layer: every few frames, to catch props put in hand
            if (--relayerTick <= 0)
            {
                relayerTick = 15;
                foreach (var v in views)
                    if (v != null && v.root != null)
                        foreach (var t in v.root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = FighterLayer;
            }
            // mirrored in the floor's plane, cut off at it
            var plane = new Vector4(0, 1, 0, -floorY - 0.05f);
            var reflect = ReflectionMatrix(plane);
            cam.CopyFrom(main);
            cam.cullingMask = 1 << FighterLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.targetTexture = rt;
            cam.depthTextureMode = DepthTextureMode.None;
            cam.worldToCameraMatrix = main.worldToCameraMatrix * reflect;
            var p = cam.worldToCameraMatrix.MultiplyPoint(new Vector3(0, floorY, 0));
            var n = cam.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            cam.projectionMatrix = main.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
            float shadows = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = 0; // (no shadows in the reflection: cheaper, and they'd only be under the floor)
            GL.invertCulling = true;
            cam.Render();
            GL.invertCulling = false;
            QualitySettings.shadowDistance = shadows;
        }

        static Matrix4x4 ReflectionMatrix(Vector4 p)
        {
            var m = Matrix4x4.identity;
            m.m00 = 1 - 2 * p.x * p.x; m.m01 = -2 * p.x * p.y; m.m02 = -2 * p.x * p.z; m.m03 = -2 * p.w * p.x;
            m.m10 = -2 * p.y * p.x; m.m11 = 1 - 2 * p.y * p.y; m.m12 = -2 * p.y * p.z; m.m13 = -2 * p.w * p.y;
            m.m20 = -2 * p.z * p.x; m.m21 = -2 * p.z * p.y; m.m22 = 1 - 2 * p.z * p.z; m.m23 = -2 * p.w * p.z;
            m.m30 = 0; m.m31 = 0; m.m32 = 0; m.m33 = 1;
            return m;
        }

        public void Destroy()
        {
            if (sheet != null) Object.Destroy(sheet);
            if (cam != null) Object.Destroy(cam.gameObject);
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
            if (mat != null) Object.Destroy(mat);
        }
    }
}
