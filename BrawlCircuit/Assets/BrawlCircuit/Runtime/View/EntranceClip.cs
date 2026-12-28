// EntranceClip.cs - an entrance that is one of the fighter's own clips, played once on their spot (Jackpot stepping out from
// behind a giant card). entrances.json: "script": "clip", "clip" its name, "ready" / "length" seconds on the entrances' clock,
// "sounds": a list of [real seconds into the clip, sound id, volume]. The clip plays at its own speed whatever the entrances' speed is.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class EntranceClip : EntranceScript
    {
        readonly string clip;
        readonly List<(float at, string id, float vol)> sounds = new List<(float, string, float)>();

        public EntranceClip(EntranceDef d, EntranceContext c) : base(d, c)
        {
            clip = d.S("clip");
            if (d.o.TryGetValue("sounds", out var v) && v is List<object> l)
                foreach (var o in l)
                    if (o is List<object> a && a.Count >= 2 && a[0] is double at && a[1] is string id) sounds.Add(((float)at, id, a.Count > 2 && a[2] is double vol ? (float)vol : 0.8f));
        }

        protected override void Pose(float t, float dt)
        {
            float k = 1 / EntranceData.Speed;
            Show(clip, t * k, true, 0);
            foreach (var s in sounds) if (Passed(t * k, dt * k, s.at)) Play(s.id, s.vol);
        }

        protected override Vector3 Shot(float t) => new Vector3(x0 + side * h * 0.3f, y0 + h * 0.62f, h * d.F("distance", 4.6f));
    }
}
