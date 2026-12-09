// Debug drawing for the match camera (CameraRig adds it to the camera).
using UnityEngine;

namespace BrawlCircuit.View
{
    // The match camera's working, drawn in the editor (Scene view, and the Game view with Gizmos on): the tracking bounds
    // (yellow), the stage bounds the view stays inside (cyan), the fighters' padded box (green) and the camera's view
    // (white frustum, its footprint on the fighters' plane in grey).
    public class CameraRigGizmos : MonoBehaviour
    {
        public CameraRig rig;

        void OnDrawGizmos()
        {
            if (rig == null || rig.cam == null) return;
            DrawRect(rig.DebugTracking, new Color(1f, 0.85f, 0.2f));
            DrawRect(rig.DebugStageBounds, new Color(0.2f, 0.9f, 1f));
            if (rig.DebugHasBox) DrawRect(rig.DebugBox, new Color(0.3f, 1f, 0.4f));
            DrawRect(rig.ViewRect(), new Color(1f, 1f, 1f, 0.35f));
            var c = rig.cam;
            Gizmos.color = Color.white;
            Gizmos.matrix = Matrix4x4.TRS(c.transform.position, c.transform.rotation, Vector3.one);
            float far = Mathf.Abs(c.transform.position.z) * 1.1f;
            Gizmos.DrawFrustum(Vector3.zero, c.fieldOfView, far, c.nearClipPlane, c.aspect);
            Gizmos.matrix = Matrix4x4.identity;
        }

        static void DrawRect(Rect r, Color col)
        {
            if (r.width > 1e4f) return; // (unbounded)
            Gizmos.color = col;
            var a = new Vector3(r.xMin, r.yMin, 0); var b = new Vector3(r.xMax, r.yMin, 0);
            var cc = new Vector3(r.xMax, r.yMax, 0); var d = new Vector3(r.xMin, r.yMax, 0);
            Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, cc); Gizmos.DrawLine(cc, d); Gizmos.DrawLine(d, a);
        }
    }
}
