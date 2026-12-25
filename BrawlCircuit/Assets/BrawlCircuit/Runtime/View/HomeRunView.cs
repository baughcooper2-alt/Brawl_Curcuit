// =============================================================================
// HomeRunView.cs - what HOME-RUN adds to its field (Sim/Modes/HomeRun.cs): the right glass gone once the bag is through it, the
// bag turning over as it flies with a violet ribbon behind it, dust where it bounces, a gold post at the player's own best.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class HomeRunView
    {
        readonly GameObject root;
        readonly LineRenderer ribbon, core, post;
        readonly List<Vector3> path = new List<Vector3>();
        readonly GameObject glass;
        static Material plain; // (its own colour, not added to what's behind: violet on the grass too)
        float turn, turnBy;
        bool flying;

        public HomeRunView(Transform parent, StageView stage, float best)
        {
            root = new GameObject("HomeRun");
            root.transform.SetParent(parent, false);
            foreach (var t in stage.root.GetComponentsInChildren<Transform>(true)) if (t.name == "GlassRight") glass = t.gameObject;
            ribbon = Line("Ribbon", new Color(0.55f, 0.26f, 0.96f, 0.72f), 13);
            core = Line("Core", new Color(0.86f, 0.70f, 1f, 0.9f), 4.5f);
            if (best <= 0) return;
            post = Line("Best", new Color(1f, 0.78f, 0.25f, 0.9f), 2.2f);
            float x = (float)(HomeRun.Wall + best * HomeRun.Unit);
            post.positionCount = 2;
            post.SetPosition(0, new Vector3(x, (float)HomeRun.FieldY, 0));
            post.SetPosition(1, new Vector3(x, (float)HomeRun.FieldY + 74, 0));
        }

        LineRenderer Line(string name, Color c, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = plain ??= new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            lr.startColor = new Color(c.r, c.g, c.b, 0);
            lr.endColor = c;
            lr.widthMultiplier = width;
            lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.15f), new Keyframe(0.8f, 0.8f), new Keyframe(1, 1));
            lr.numCornerVertices = lr.numCapVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
            return lr;
        }

        // Each frame, after the fighters. bag: its view.
        public void Update(HomeRun run, SimWorld w, FighterView bag, float alpha, float frames)
        {
            if (glass != null && glass.activeSelf == run.broke) glass.SetActive(!run.broke);
            if (run.phase == "hit" && !run.broke) { if (flying) { flying = false; path.Clear(); ribbon.positionCount = core.positionCount = 0; turn = turnBy = 0; } return; }
            if (!run.broke) return;
            var f = w.fighters[1];
            float half = (float)GameData.Character(f).height * 0.5f;
            var at = new Vector3(Mathf.Lerp((float)f.prevX, (float)f.x, alpha), Mathf.Lerp((float)f.prevY, (float)f.y, alpha) + half, 0);
            flying = true;
            float speed = (float)run.vx;
            // it turns as fast as it goes; stopped, it lies on its side
            turnBy = run.phase == "fly" ? speed * 5.2f : 0;
            turn += turnBy * frames;
            if (run.phase == "done") turn = Mathf.MoveTowards(turn, Mathf.Round((turn - 90) / 180) * 180 + 90, frames * 9);
            var m = bag.Holder;
            float low = run.phase == "done" || f.y <= HomeRun.FieldY + 0.1 ? half * 0.42f * Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad)) : 0; // (lying down, it's nearer the grass)
            at.y -= low;
            m.position = at - Quaternion.Euler(0, 0, -turn) * new Vector3(0, half, 0);
            m.rotation = Quaternion.Euler(0, 0, -turn);
            if (run.phase != "fly" || frames <= 0) { Fade(frames); return; }
            if (path.Count == 0 || (path[path.Count - 1] - at).sqrMagnitude > 4) path.Add(at);
            while (path.Count > 70) path.RemoveAt(0);
            Put();
        }

        void Fade(float frames)
        {
            if (path.Count == 0 || frames <= 0) return;
            path.RemoveRange(0, Mathf.Min(path.Count, 2));
            Put();
        }

        void Put()
        {
            ribbon.positionCount = core.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++) { ribbon.SetPosition(i, path[i] + new Vector3(0, 0, 3)); core.SetPosition(i, path[i] + new Vector3(0, 0, 2.5f)); }
        }

        public void Destroy() { if (root != null) Object.Destroy(root); }
    }
}
