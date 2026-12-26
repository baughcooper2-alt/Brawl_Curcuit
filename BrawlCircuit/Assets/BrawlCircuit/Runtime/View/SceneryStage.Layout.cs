// The modelled set made to fit the layout being played (Sim StageLayouts): its own three platforms moved, resized or put away, its
// deck stretched or narrowed, and the platforms that glide carried along each frame. Runs before the set is batched.
using System.Collections.Generic;
using UnityEngine;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    public partial class SceneryStage
    {
        // A modelled platform, hung from a pivot at the middle of the top it was built with.
        class Piece { public Transform at; public int platform = -1; public float cx, y, w; }
        readonly List<Piece> pieces = new List<Piece>();
        StageDef laid; // the stage as played

        const float Thin = 0.55f; // (built chunky: at full depth their undersides hide a tall fighter's head)

        static bool IsPlatform(string n) => n.StartsWith("Platform", System.StringComparison.Ordinal) || n.StartsWith("Plat_", System.StringComparison.Ordinal);
        static bool IsDeck(string n) => n.StartsWith("MainDeck", System.StringComparison.Ordinal) || n.StartsWith("Deck_", System.StringComparison.Ordinal)
            || n.StartsWith("Tower", System.StringComparison.Ordinal) || n.StartsWith("Legs", System.StringComparison.Ordinal);

        void FitLayout(GameObject set)
        {
            if (!OwnPlatforms || laid == null) return;
            var built = GameData.Stage(laid.id);
            if (built == null || built.platforms.Count == 0 || (laid.layout == null && laid.platforms.Count > 0)) return;

            for (int i = 0; i < built.platforms.Count; i++)
            {
                var p = built.platforms[i];
                var pivot = new GameObject("Layout piece " + i).transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3((float)(p.x1 + p.x2) / 2, (float)p.y, 0);
                pieces.Add(new Piece { at = pivot, cx = pivot.localPosition.x, y = pivot.localPosition.y, w = (float)(p.x2 - p.x1) });
            }
            var nodes = new List<Transform>();
            var deck = new List<Transform>();
            foreach (var r in set.GetComponentsInChildren<Renderer>(true))
                if (IsPlatform(r.name)) nodes.Add(r.transform);
                else if (IsDeck(r.name)) deck.Add(r.transform);
            foreach (var n in nodes) // each to the platform it was built as: the nearest
            {
                var c = root.InverseTransformPoint(n.GetComponent<Renderer>().bounds.center);
                Piece best = null;
                foreach (var p in pieces)
                    if (best == null || new Vector2(c.x - p.cx, c.y - p.y).sqrMagnitude < new Vector2(c.x - best.cx, c.y - best.y).sqrMagnitude) best = p;
                n.SetParent(best.at, true);
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                pieces[i].platform = laid.pieces != null ? laid.pieces.IndexOf(i) : -1;
                if (pieces[i].platform < 0) pieces[i].at.gameObject.SetActive(false);
                else Place(pieces[i], laid.platforms[pieces[i].platform], 0, 0);
            }
            // the deck about its middle
            if (System.Math.Abs(laid.deckScale - 1) > 1e-6)
            {
                var main = built.solids[0];
                var pivot = new GameObject("Layout deck").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3((float)(main.x1 + main.x2) / 2, 0, 0);
                foreach (var d in deck) d.SetParent(pivot, true);
                pivot.localScale = new Vector3((float)laid.deckScale, 1, 1);
                pieces.Add(new Piece { at = pivot });
            }
        }

        static void Place(Piece p, Surface s, float dx, float dy)
        {
            float w = (float)(s.x2 - s.x1) / p.w;
            p.at.localPosition = new Vector3((float)(s.x1 + s.x2) / 2 + dx, (float)s.y + dy, 0);
            p.at.localScale = new Vector3(w, Thin, 1);
        }

        // The platforms that move, between the rules' last tick and this one (alpha), as the fighters on them are drawn.
        void MoveLifts(SimWorld world, float alpha)
        {
            if (laid?.lifts == null) return;
            foreach (var l in laid.lifts)
                foreach (var p in pieces)
                    if (p.platform == l.platform && p.w > 0)
                    {
                        float k = Mathf.Lerp((float)l.At(world.liftFrame - 1), (float)l.At(world.liftFrame), alpha);
                        Place(p, laid.platforms[l.platform], (float)l.dx * k, (float)l.dy * k);
                    }
        }
    }
}
