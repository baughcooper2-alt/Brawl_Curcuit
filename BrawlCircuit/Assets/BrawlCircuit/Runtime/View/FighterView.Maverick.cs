// =============================================================================
// FighterView.Maverick.cs - Maverick's own touches on his model (CharacterDef.maverick; Sim/Engine/Maverick.cs):
//   * The two bombs on his crate are the last two of his rack: with one left there is one on it, with none it's bare.
//   * His faces, clip by clip and frame by frame, as approved (data/faces.json, written by tools/fighters/maverick/publish.py). His
//     sculpted face, determined and half smiling, is his calm one: a clip with nothing to say leaves it alone.
//   * The map he reads, turns, turns again and eats.
//   * The bomb of a throw once it's out of his hands: set down at their feet (up), let fall after them (down).
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        class FaceKey { public float at; public readonly float[] part = new float[FaceParts]; public Vector2 look; }

        static Dictionary<string, List<FaceKey>> mavFaces;
        Vector2 mavGaze;
        float mavLeft = 1, mavLast = 1;
        GameObject mavMap, mavLoose;

        static Dictionary<string, List<FaceKey>> LoadFaces(string id)
        {
            var all = new Dictionary<string, List<FaceKey>>();
            string path = Path.Combine(Application.streamingAssetsPath, "data", "faces.json");
            if (File.Exists(path) && Json.Obj(Json.Parse(File.ReadAllText(path)), id) is Dictionary<string, object> clips)
                foreach (var kv in clips)
                {
                    var keys = all[kv.Key] = new List<FaceKey>();
                    foreach (var o in (List<object>)kv.Value)
                    {
                        var k = new FaceKey { at = (float)Json.Num(o, "f"), look = new Vector2((float)Json.Num(o, "x"), (float)Json.Num(o, "y")) };
                        for (int i = 0; i < FaceShapes.Length; i++) k.part[i] = (float)Json.Num(o, FaceShapes[i]);
                        k.part[Jaw] = (float)Json.Num(o, "jaw");
                        k.part[LidL] = k.part[LidR] = (float)Json.Num(o, "lids");
                        keys.Add(k);
                    }
                }
            return all;
        }

        // Instead of what his face would show; returned: how fast it gets there.
        float MaverickFace(float speed)
        {
            mavGaze = Vector2.zero;
            if (mavFaces == null) mavFaces = LoadFaces("maverick");
            if (curClip == null || !mavFaces.TryGetValue(curClip.name, out var keys)) return speed;
            float at = curTime * 60;
            int i = 0;
            while (i < keys.Count - 1 && keys[i + 1].at <= at) i++;
            var a = keys[i];
            var b = keys[Mathf.Min(i + 1, keys.Count - 1)];
            float u = b.at > a.at ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.at, b.at, at)) : 0;
            for (int k = 0; k < FaceParts; k++) faceTo[k] = Mathf.Lerp(a.part[k], b.part[k], u);
            mavGaze = Vector2.Lerp(a.look, b.look, u);
            return 0.6f;
        }

        const float MetreUnits = 17.655f; // a metre of his model in the match (he is 20 tall)

        // Where a throw's bomb is between his hands and the bang (ahead of him, and up from his feet).
        public static bool LooseBomb(Fighter f, out float ahead, out float up)
        {
            ahead = up = 0;
            if (f.state != FState.THROW) return false;
            if (f.move == "uthrow" && f.stateFrame >= 34 && f.stateFrame < 48) { ahead = 6.6f; up = 2.1f; return true; }
            if (f.move != "dthrow" || f.stateFrame < 25 || f.stateFrame >= 31) return false;
            float t = (f.stateFrame - 25) / 6f;
            ahead = Mathf.Lerp(3.5f, 1, t);
            up = Mathf.Lerp(26, 17, t * t);
            return true;
        }

        // After the pose: what's left on his crate, his map, and a bomb he has let go of in a throw.
        void MaverickLook(Fighter f, float dtFrames)
        {
            if (def.maverick == null || body == null) return;
            bool match = !puppet && showClip == null; // (a menu, a cutscene: as he was made)
            // (the one he reaches for is on the side turned to us; the other goes first. A throw always finds one)
            bool needs = f.state == FState.THROW && (f.move == "uthrow" || f.move == "dthrow");
            float step = dtFrames / 7f;
            mavLeft = !match ? 1 : Mathf.MoveTowards(mavLeft, f.bombs >= 2 ? 1 : 0, step);
            mavLast = !match || needs ? 1 : Mathf.MoveTowards(mavLast, f.bombs >= 1 ? 1 : 0, step);
            string near = f.facing < 0 ? ".l" : ".r", far = f.facing < 0 ? ".r" : ".l";
            Shrink("bomb" + near, mavLast);
            Shrink("bomb" + far, mavLeft);

            float ahead1 = 0, up1 = 0;
            bool loose = match && LooseBomb(f, out ahead1, out up1);
            if (mavLoose == null && loose) mavLoose = ModelLibrary.Get("assets/models/props/maverick_bomb.glb")?.Instantiate(root.transform.parent);
            if (mavLoose != null)
            {
                if (mavLoose.activeSelf != loose) mavLoose.SetActive(loose);
                if (loose)
                {
                    mavLoose.transform.localPosition = new Vector3((float)f.x + f.facing * ahead1, (float)f.y + up1, -5);
                    mavLoose.transform.localScale = Vector3.one * MetreUnits;
                }
            }

            bool reads = f.move == "tauntLeft" && f.stateFrame >= 12 && f.stateFrame < 130;
            if (mavMap == null && reads) mavMap = ModelLibrary.Get("assets/models/props/maverick_map.glb")?.Instantiate(root.transform);
            if (mavMap == null) return;
            if (mavMap.activeSelf != reads) mavMap.SetActive(reads);
            Transform l = Bone("handslot.l"), r = Bone("handslot.r"), chest = Bone("chest");
            if (!reads || l == null || r == null || chest == null) return;
            var way = (l.position - r.position) / 2 + r.position - chest.position;
            Vector3 up = root.transform.up, ahead = Vector3.ProjectOnPlane(way, up).normalized, across = l.position - r.position;
            var side = Vector3.Cross(up, ahead);
            var face = Vector3.Cross(side, up * 0.83f + ahead * 0.55f); // (it leans away from him: this way out of the paper)
            across = Vector3.ProjectOnPlane(across, face);
            float unit = chest.lossyScale.x, wide = Mathf.Clamp(across.magnitude / unit + 0.05f, 0.05f, 0.44f);
            var tall = Vector3.Cross(across, face).normalized; // (up out of his hands, and round with them as he turns it)
            mavMap.transform.position = (l.position + r.position) / 2 + tall * 0.05f * unit;
            mavMap.transform.rotation = Quaternion.LookRotation(-face, tall);
            mavMap.transform.localScale = new Vector3(wide, 0.40f, 0.40f) * unit / Mathf.Max(1e-4f, root.transform.lossyScale.x);
        }

        void Shrink(string bone, float k)
        {
            var b = Bone(bone);
            if (b != null && k < 1) b.localScale *= Mathf.Max(0.001f, k);
        }
    }
}
