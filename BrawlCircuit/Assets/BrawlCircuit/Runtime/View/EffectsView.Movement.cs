// =============================================================================
// EffectsView.Movement.cs - the movement pack's sheets that other views ask for (EffectsView's part): a puff off each
// running step and the swing smear on a strong blow (FighterView knows where the feet and the swinging limb are, so it
// asks here), and the scuff off the floor when a run brakes or turns (OnFighters, EffectsView.cs).
// A request names a world point and a world size; it plays the next time the effects update, or is dropped if no
// fight is drawing them (a menu's fighters ask too).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        struct SheetRequest
        {
            public string name;
            public Vector3 at;      // the sheet's pivot, in world space
            public float size;      // a cell's width, in world units
            public float rot, speed;
            public bool flip, extra; // extra: a flourish (skipped at Low performance)
            public Color tint;
            public int frame;       // Time.frameCount when asked (stale ones are dropped)
        }

        static readonly List<SheetRequest> requests = new List<SheetRequest>();
        const int MaxRequests = 24;

        // Plays sheet `name` once with its pivot at world point `at`, a cell `size` world units across, turned `rot`
        // degrees, mirrored if flip. A missing sheet doesn't play.
        public static void PlayAt(string name, Vector3 at, float size, Color tint, float rot = 0, bool flip = false, float speed = 1, bool extra = true)
        {
            if (requests.Count >= MaxRequests || !HasSheet(name)) return;
            requests.Add(new SheetRequest { name = name, at = at, size = size, rot = rot, flip = flip, speed = speed, extra = extra, tint = tint, frame = Time.frameCount });
        }

        void PlayRequests()
        {
            if (requests.Count == 0) return;
            float scale = Mathf.Max(1e-4f, Mathf.Abs(root.lossyScale.x));
            foreach (var r in requests)
            {
                if (Time.frameCount - r.frame > 2 || (lowFx && r.extra)) continue;
                var p = root.InverseTransformPoint(r.at);
                Sheet(r.name, p.x, p.y, r.size / scale, r.tint, true, r.rot, r.flip, r.speed);
            }
            requests.Clear();
        }

        // A run braking or turning round on the spot: the pack's scuff off the planted foot, its dust thrown the way the
        // slide pushes it (slideDir: which way they slide; 0 for a turn on the spot, thrown behind where they now face).
        void PivotScuff(Fighter f, float slideDir, float k)
        {
            if (!HasSheet("pivot-scuff")) return;
            float h = (float)GameData.Character(f.charId).height;
            float dir = slideDir != 0 ? slideDir : f.facing;
            Sheet("pivot-scuff", (float)f.x - dir * h * 0.12f, (float)f.y, h * 0.7f * k, new Color(1, 1, 1, 0.42f), false, 0, dir > 0, 1.7f); // small and quick: a scuff, not a wall of dust
        }
    }
}
