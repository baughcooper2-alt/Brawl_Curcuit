using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // Four-frame flipbook cameos (the owner's animated cameo pack: StreamingAssets/sprites/cameos/<id>.png + .json, played by
    // StageCameoFlipbook) placed by a stage's own data: living or scenery JSON "cameos": [{"sprite", "feet": [x, y, z] (where its
    // feet stand, in the stage's world units, behind the fighters), "height" (its visible height there), "phase" (seconds into
    // its loop), "mirror" (faces the other way), "tilt" (degrees leaned about the feet, + to the left: Sasuke against the Valley's
    // rock), "walk" (walks back and forth: CameoWalker), "queue" (draw order, default 2945)}]. Kakashi and Shikamaru on the Hidden
    // Leaf, Sasuke at the Valley of the End, the dancing penguins in the Night Club and the Plaza, Choomahs at Brown Town,
    // Quagmire at the Drunken Clam. Presentation only.
    public static class StageCameos
    {
        static Vector3 ReadVector(object cfg,string key,Vector3 fallback)
        {
            var a=Json.Arr(cfg,key);return a!=null&&a.Count>=3?new Vector3((float)(double)a[0],(float)(double)a[1],(float)(double)a[2]):fallback;
        }
        public static void Spawn(Transform parent, object list)
        {
            foreach (var c in (list as List<object>) ?? new List<object>())
            {
                var f = Json.Arr(c, "feet");
                string id = Json.Str(c, "sprite");
                if (f == null || f.Count < 3 || string.IsNullOrEmpty(id)) continue;
                var feet = new Vector3((float)(double)f[0], (float)(double)f[1], (float)(double)f[2]);
                StageCameoFlipbook cam;
                try { cam = StageCameoFlipbook.Spawn(parent, id, feet, (float)Json.Num(c, "height", 50), (float)Json.Num(c, "phase", 0), Json.Int(c, "queue", 2945)); }
                catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] Cameo " + id + " failed: " + e.Message); continue; }
                if (cam != null && Json.Bool(c, "mirror")) cam.transform.localScale = new Vector3(-1, 1, 1);
                if (cam != null && Json.Has(c, "tilt")) cam.transform.localRotation = Quaternion.Euler(0, 0, (float)Json.Num(c, "tilt", 0));
                var walk = Json.Obj(c, "walk"); // (walking back and forth instead of standing: CameoWalker, the Plaza's penguins)
                if (cam != null && walk != null)
                    cam.gameObject.AddComponent<CameoWalker>().Init(cam, (float)Json.Num(walk, "from", feet.x - 60), (float)Json.Num(walk, "to", feet.x + 60),
                        (float)Json.Num(walk, "speed", 30), (float)Json.Num(walk, "pause", 1.5), (float)Json.Num(walk, "phase", 0), (float)Json.Num(c, "height", 50));
                // A cosmetic motion owner only; never combine it with walk on the same actor.
                var motion = Json.Obj(c, "motion");
                if(cam != null && motion != null && walk == null)
                {
                    var from=ReadVector(motion,"from",feet);var to=ReadVector(motion,"to",feet);
                    cam.gameObject.AddComponent<CameoAmbientMotion>().Init(cam,Json.Str(motion,"kind"),from,to,
                        (float)Json.Num(motion,"duration",12),(float)Json.Num(motion,"gap",18),
                        (float)Json.Num(motion,"phase",0),(float)Json.Num(motion,"sway",6),(float)Json.Num(motion,"bob",10));
                }
            }
        }
    }
}
