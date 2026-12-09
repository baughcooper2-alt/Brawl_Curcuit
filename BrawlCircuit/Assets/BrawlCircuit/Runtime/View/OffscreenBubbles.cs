// =============================================================================
// OffscreenBubbles.cs - Smash's magnifying bubbles: a fighter who's left the camera's view shows up in a
// round bubble at the edge of the screen nearest them, with an arrow pointing their way, a live picture of
// them inside. Each fighter has a small camera of its own, rendered into a texture only while they're off
// screen, looking at them the way the main camera does (close up, its far plane short of the backdrop).
// The HUD draws the bubbles (GameUI.DrawBubbles). Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class OffscreenBubbles
    {
        public class Bubble
        {
            public Camera cam;
            public RenderTexture tex;
            public bool on;          // off screen: show the bubble
            public Vector2 viewport; // where they are, in the main camera's viewport (0..1 = on screen)
        }

        public readonly List<Bubble> bubbles = new List<Bubble>();
        const int Size = 192;

        public OffscreenBubbles(Transform parent, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Bubble camera P" + (i + 1));
                go.transform.SetParent(parent, false);
                var cam = go.AddComponent<Camera>();
                cam.enabled = false; // rendered by hand, only while needed
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.12f, 0.2f);
                cam.fieldOfView = 30;
                var tex = new RenderTexture(Size, Size, 16) { name = "Bubble P" + (i + 1) };
                cam.targetTexture = tex;
                bubbles.Add(new Bubble { cam = cam, tex = tex });
            }
        }

        // After the main camera has moved for this frame.
        public void Update(SimWorld w, Transform viewRoot, Camera main)
        {
            for (int i = 0; i < bubbles.Count; i++)
            {
                var b = bubbles[i];
                b.on = false;
                if (i >= w.fighters.Count) continue;
                var f = w.fighters[i];
                if (!f.IsActive || f.state == FState.RESPAWN) continue;
                float h = (float)GameData.Character(f.charId).height;
                var feet = viewRoot.TransformPoint(new Vector3((float)f.x, (float)f.y, 0));
                var head = viewRoot.TransformPoint(new Vector3((float)f.x, (float)f.y + h, 0));
                Vector3 vf = main.WorldToViewportPoint(feet), vh = main.WorldToViewportPoint(head);
                bool visible = Mathf.Max(vf.x, vh.x) >= 0 && Mathf.Min(vf.x, vh.x) <= 1 && Mathf.Max(vf.y, vh.y) >= 0 && Mathf.Min(vf.y, vh.y) <= 1;
                if (visible) continue;
                var centre = (feet + head) / 2;
                var vc = main.WorldToViewportPoint(centre);
                b.on = true;
                b.viewport = new Vector2(vc.x, vc.y);
                // frame them about one and a half body heights tall, seen the way the main camera sees them
                float d = h * 0.75f / Mathf.Tan(b.cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                b.cam.transform.rotation = main.transform.rotation;
                b.cam.transform.position = centre - main.transform.forward * d;
                b.cam.nearClipPlane = Mathf.Max(0.3f, d * 0.2f);
                b.cam.farClipPlane = d + h * 1.5f; // short of the stage backdrop
                b.cam.Render();
            }
        }

        public void Destroy()
        {
            foreach (var b in bubbles)
            {
                if (b.cam != null) Object.Destroy(b.cam.gameObject);
                if (b.tex != null) { b.tex.Release(); Object.Destroy(b.tex); }
            }
            bubbles.Clear();
        }
    }
}
