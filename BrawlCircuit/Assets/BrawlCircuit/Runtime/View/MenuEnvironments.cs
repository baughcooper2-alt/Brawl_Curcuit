// =============================================================================
// MenuEnvironments.cs - which look the menus' 3D arena takes for each fighter, read from
// StreamingAssets/data/menu_environments.json so a new fighter or a new environment is a data edit, not code:
//   environments: id -> the arena's light strips (cyan / gold slots), floodlights, the fighters' rim light, and the
//                 particles floating round the featured fighter (rise / fall / orbit / sparks / none).
//   fighters:     id -> the environment they bring, and their menu moves (entrance, fidget, ready, emote).
// A missing file or entry falls back to built-in defaults, so the menus never fail on it.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class MenuEnv
    {
        public string id = "circuit", name = "Circuit Arena";
        public Color cyan = new Color(0.08f, 0.78f, 1f), gold = new Color(1f, 0.67f, 0.09f), flood = new Color(1f, 0.95f, 0.85f);
        public Color rim = new Color(0.08f, 0.78f, 1f);
        public string particles = "rise";
        public float roomAt; // where along the backstage row its room stands (metres; rooms are about 9 wide)
        public string room, roomFront, roomBack; // a room of its own (models/menu/<room>.glb) the featured fighter stands in, on the part named roomFront, roomBack behind it
        public readonly List<RoomProp> roomProps = new List<RoomProp>(); // the room's decorations (its "props"), in the room's own space
        public sealed class RoomProp { public string model; public Vector3 pos; public float rotY, scale = 1; }
        public string sprite = "mote"; // the particle's sheet: ui/kit/bc/Particles/Sheets/<sprite>.png (the 2D asset pack)
        public Color particleColor = new Color(0.5f, 0.91f, 1f);
        public int count = 40;
        public float size = 0.045f, speed = 0.35f, spread = 3f, life = 4f; // metres, metres a second, metres, seconds
    }

    public class MenuFighterCfg
    {
        public string environment, entrance = "tauntUp", fidget = "tauntSide", ready = "tauntUp", emote = "tauntDown";
    }

    public static class MenuEnvironments
    {
        static Dictionary<string, MenuEnv> envs;
        static Dictionary<string, MenuFighterCfg> fighters;
        static string fallback = "circuit";

        static void Load()
        {
            if (envs != null) return;
            envs = new Dictionary<string, MenuEnv>();
            fighters = new Dictionary<string, MenuFighterCfg>();
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "data", "menu_environments.json");
                if (File.Exists(path))
                {
                    var j = Json.Parse(File.ReadAllText(path));
                    fallback = Json.Str(j, "default", fallback);
                    var shared = Json.Obj(j, "particles"); // one particle effect for every fighter (an environment's own overrides it)
                    var es = Json.Obj(j, "environments");
                    if (es != null)
                        foreach (var kv in es)
                        {
                            var e = new MenuEnv { id = kv.Key };
                            e.name = Json.Str(kv.Value, "name", kv.Key);
                            e.cyan = Col(kv.Value, "cyan", e.cyan);
                            e.gold = Col(kv.Value, "gold", e.gold);
                            e.flood = Col(kv.Value, "flood", e.flood);
                            e.rim = Col(kv.Value, "rim", e.rim);
                            var rm = Json.Obj(kv.Value, "room");
                            if (rm != null)
                            {
                                e.room = Json.Str(rm, "model", null);
                                e.roomFront = Json.Str(rm, "front", null);
                                e.roomBack = Json.Str(rm, "back", null);
                                e.roomAt = (float)Json.Num(rm, "at", 0);
                                foreach (var po in Json.Arr(rm, "props") ?? new List<object>())
                                {
                                    var at = Json.Arr(po, "pos");
                                    e.roomProps.Add(new MenuEnv.RoomProp
                                    {
                                        model = Json.Str(po, "model", null),
                                        pos = at != null && at.Count >= 3 ? new Vector3((float)(double)at[0], (float)(double)at[1], (float)(double)at[2]) : Vector3.zero,
                                        rotY = (float)Json.Num(po, "rotY", 0),
                                        scale = (float)Json.Num(po, "scale", 1),
                                    });
                                }
                            }
                            var p = Json.Obj(kv.Value, "particles") ?? shared;
                            if (p != null)
                            {
                                e.particles = Json.Str(p, "kind", e.particles);
                                e.sprite = Json.Str(p, "sprite", e.sprite);
                                e.particleColor = Col(p, "color", e.particleColor);
                                e.count = Mathf.Clamp(Json.Int(p, "count", e.count), 0, 200);
                                e.size = (float)Json.Num(p, "size", e.size);
                                e.speed = (float)Json.Num(p, "speed", e.speed);
                                e.spread = (float)Json.Num(p, "spread", e.spread);
                                e.life = Mathf.Max(0.2f, (float)Json.Num(p, "life", e.life));
                            }
                            envs[kv.Key] = e;
                        }
                    var fs = Json.Obj(j, "fighters");
                    if (fs != null)
                        foreach (var kv in fs)
                        {
                            var c = new MenuFighterCfg();
                            c.environment = Json.Str(kv.Value, "environment", null);
                            c.entrance = Json.Str(kv.Value, "entrance", c.entrance);
                            c.fidget = Json.Str(kv.Value, "fidget", c.fidget);
                            c.ready = Json.Str(kv.Value, "ready", c.ready);
                            c.emote = Json.Str(kv.Value, "emote", c.emote);
                            fighters[kv.Key] = c;
                        }
                }
            }
            catch (System.Exception ex) { Debug.LogWarning("[BrawlCircuit] menu_environments.json: " + ex.Message); }
            if (!envs.ContainsKey(fallback)) envs[fallback] = new MenuEnv { id = fallback };
        }

        static Color Col(object o, string key, Color dflt)
        {
            var s = Json.Str(o, key, null);
            return s != null && ColorUtility.TryParseHtmlString(s, out var c) ? c : dflt;
        }

        // The arena's look with no fighter featured (the title screen).
        public static MenuEnv Default { get { Load(); return envs[fallback]; } }

        // The environment fighter `id` brings (the default if they have none).
        public static MenuEnv For(string id)
        {
            Load();
            return id != null && fighters.TryGetValue(id, out var c) && c.environment != null && envs.TryGetValue(c.environment, out var e) ? e : envs[fallback];
        }

        // Fighter `id`'s menu moves.
        public static MenuFighterCfg Fighter(string id)
        {
            Load();
            return id != null && fighters.TryGetValue(id, out var c) ? c : new MenuFighterCfg();
        }
    }
}
