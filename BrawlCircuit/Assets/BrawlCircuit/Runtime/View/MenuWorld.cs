// =============================================================================
// MenuWorld.cs - the 3D arena behind the menus (title, home, character select, CUSTOMIZE, settings...): the league's own
// bowl of stands, sculpted and painted like the maps and the fighters (built in code: tools/stages/menu), with the fighters
// on their podiums. Every hub screen is one shot of this one world; going between screens moves the camera.
//
// The models are models/menu/arena, podium, hall and room_<name>, in game units. They are drawn as a stage's set is
// (SceneryStage: crowd, lamps, scrolling ribbon, spotlights) under a look profile of their own (StageLighting) and the
// match's post stack (PostFx), all from data/menu_arena.json: "scenery" and "look", the same blocks a stage's file has.
// Both are put back in Destroy, so a match never sees them.
//
// Behind the camera a passage leads out of the bowl to the fighters' own rooms (CUSTOMIZE). Only the room being shown is
// there: it stands at the passage's end; the next one stands beside it while the camera glides across.
//
// Lamps called glow_cyan / glow_gold / glow_warmwhite take the environment's colours (MenuEnvironments); a podium's ring
// (glow_ring) takes a player's (Led). Presentation only, on unscaled time.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class MenuWorld
    {
        public const float M = 24f / 1.75f;   // game units per metre
        const float Fov = 30, EnvBlend = 0.6f;
        const float Deck = 0.2457f;           // a podium's deck over the floor (metres; TOP in tools/stages/menu/arena.py)

        // the spots (metres, arena centre at the origin, the camera side -Z)
        public enum Spot { TitleLeft, TitleRight, Home, Side, Workshop, InnerLeft, InnerRight }
        static readonly Vector3[] SpotAt =
        {
            new Vector3(-2.6f, 0, 0), new Vector3(2.6f, 0, 0), new Vector3(0, 0, 1.4f), new Vector3(3.2f, 0, 3.4f), new Vector3(-5.6f, 0, 1.6f),
            new Vector3(-2.0f, 0, 0), new Vector3(2.0f, 0, 0),
        };
        // Three or four players (Shot.Four): the two title podiums step out and shrink, the two inner ones rise between them.
        const float FourOuter = 3.12f, FourScale = 0.58f;
        float four; // 0 the usual podiums .. 1 four in a row
        float side = 1; // the solo select's second podium: 1 up .. 0 away (only that screen uses it)

        // the camera framings: where it stands, what it looks at (metres; solved so the fighters stand where each
        // screen's interface leaves room for them, all inside the bowl's wall)
        public enum Shot { Title, Home, Solo, Versus, Customize, Four, Page }
        static readonly (Vector3 pos, Vector3 at)[] Shots =
        {
            (new Vector3(0, 1.8f, -8.6f), new Vector3(0, 1.45f, 0)),
            (new Vector3(-1.85f, 1.6f, -4.3f), new Vector3(-0.85f, 1.2f, 1.5f)), // (the fighter right of the middle: HOME's tiles are left)
            (new Vector3(-2.0f, 2.2f, -3.0f), new Vector3(-0.5f, 1.2f, 1.5f)),
            (new Vector3(0, 1.6f, -7.6f), new Vector3(0, 1.2f, 0)),
            (new Vector3(-1.5f, 1.2f, -3.0f), new Vector3(-4.66f, 1.26f, 1.17f)), // (the fighter over their name plate, between the roster and the tabs)
            (new Vector3(0, 1.5f, -8.6f), new Vector3(0, 1.0f, 0)),
            (new Vector3(-1.2f, 1.25f, -6.2f), new Vector3(-0.68f, 1.25f, 1.78f)), // (SETTINGS, STATS: one fighter left of the page's column)
        };

        enum Slot { Cyan, Gold, Flood }
        class Glow { public Material m; public Slot slot; }

        public readonly GameObject root;
        public readonly Camera cam;
        readonly SceneryStage set;
        readonly StageLighting light;
        readonly PostFx post;
        readonly GameObject hallway;
        readonly int mainMask;          // the game's camera draws nothing while this world is up (its mask, put back in Destroy)
        readonly Transform[] spots = new Transform[7];
        readonly GameObject[] podiums = new GameObject[7];
        readonly List<Material>[] leds = new List<Material>[7];
        readonly List<Material> roomLeds = new List<Material>();
        readonly Color[] ledWant = new Color[7];
        readonly List<Glow> glows = new List<Glow>();
        Vector3 fromPos, fromAt, toPos, toAt;
        float blendAt = -10;
        Shot shot = (Shot)(-1);

        // the environment: the one blending out, the one blending in
        MenuEnv envFrom, envTo;
        float envAt = -10;
        Spot envSpot = Spot.Home;
        readonly Particles motes;

        public MenuWorld(Transform parent)
        {
            root = new GameObject("Menu world");
            root.transform.SetParent(parent, false);
            // away from the stage, the results and the pedestals' studio: to the side, so heights and depths stay the
            // look's own (its haze and its quieter background read world y and z)
            root.transform.position = new Vector3(-40000, 0, 0);

            var file = Json.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "data", "menu_arena.json")));
            var stage = new StageDef { id = "menu", scenery = Json.Obj(file, "scenery"), look = Json.Obj(file, "look") };
            light = new StageLighting(stage);
            try
            {
                set = new SceneryStage(root.transform, stage);
                Take(root);
                hallway = Add("menu/hall", true);
                if (hallway != null) hallway.SetActive(false);
                for (int i = 0; i < spots.Length; i++)
                {
                    leds[i] = new List<Material>();
                    podiums[i] = Add("menu/podium", false, leds[i]) ?? new GameObject("Podium (missing)");
                    podiums[i].transform.SetParent(root.transform, false);
                    spots[i] = new GameObject("Spot " + (Spot)i).transform;
                    spots[i].SetParent(root.transform, false);
                    Podium(i, SpotAt[i], 1);
                }
            }
            catch { light.Release(); set?.Release(); Object.Destroy(root); throw; }
            Podiums(0);
            SidePodium(0);

            var camGo = new GameObject("Menu camera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            var main = Gfx.cam != null ? Gfx.cam : Camera.main;
            if (main != null) { cam.CopyFrom(main); mainMask = main.cullingMask; }
            cam.targetTexture = null;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.11f, 0.22f); // (dusk: over the roof, past the ends of a room)
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.2f * M;
            cam.farClipPlane = 60 * M;
            cam.depth = (main != null ? main.depth : 0) + 5; // over the game's camera while the menus are up
            post = camGo.AddComponent<PostFx>();
            post.stage = StageGrade.For(stage, light);
            Picture();

            motes = new Particles(root.transform);
            envFrom = envTo = MenuEnvironments.Default;
            motes.Reset(envTo);
            Go(Shot.Title, true);
        }

        // The graphics settings on this camera, as on the game's (they can change in SETTINGS with the arena up), and the
        // game's own camera at rest: nothing of its is in the picture.
        void Picture()
        {
            var s = Gfx.Current;
            post.bloom = s.bloom;
            post.grade = s.post;
            post.fxaa = s.aa == AaMode.Fxaa;
            post.ao = s.ao;
            bool any = post.bloom || post.grade || post.fxaa || post.ao;
            if (post.enabled != any) post.enabled = any;
            Gfx.shadowReach = 14 * M;
            var main = Gfx.cam;
            if (main == null) return;
            cam.allowHDR = main.allowHDR;
            cam.allowMSAA = main.allowMSAA;
            cam.allowDynamicResolution = main.allowDynamicResolution;
            main.cullingMask = 0;
            if (Gfx.post != null && Gfx.post.enabled) Gfx.post.enabled = false;
        }

        // A model of the set's (SceneryStage.Add), its lamps listed.
        GameObject Add(string model, bool still, List<Material> rings = null)
        {
            var go = set.Add(model, root.transform, still);
            if (go != null) Take(go, rings);
            return go;
        }

        void Take(GameObject go, List<Material> rings = null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.StartsWith("glow_ring")) rings?.Add(m);
                    else if (m.name.StartsWith("glow_cyan")) glows.Add(new Glow { m = m, slot = Slot.Cyan });
                    else if (m.name.StartsWith("glow_gold")) glows.Add(new Glow { m = m, slot = Slot.Gold });
                    else if (m.name.StartsWith("glow_warmwhite")) glows.Add(new Glow { m = m, slot = Slot.Flood });
                }
        }

        // The podiums on their way (k 0..1) to four in a row.
        void Podiums(float k)
        {
            four = k;
            float e = Mathf.SmoothStep(0, 1, k);
            for (int side = 0; side < 2; side++)
            {
                var outer = SpotAt[side];
                outer.x = Mathf.Lerp(outer.x, side == 0 ? -FourOuter : FourOuter, e);
                Podium(side, outer, Mathf.Lerp(1, FourScale, e));
                int inner = (int)Spot.InnerLeft + side;
                podiums[inner].SetActive(k > 0);
                Podium(inner, SpotAt[inner], FourScale * Mathf.Max(0.01f, e));
            }
        }

        void SidePodium(float k)
        {
            side = k;
            podiums[(int)Spot.Side].SetActive(k > 0);
            Podium((int)Spot.Side, SpotAt[(int)Spot.Side], Mathf.Max(0.01f, Mathf.SmoothStep(0, 1, k)));
        }

        void Podium(int i, Vector3 at, float size)
        {
            podiums[i].transform.localPosition = at * M;
            podiums[i].transform.localScale = Vector3.one * size;
            spots[i].localPosition = new Vector3(at.x, Deck * size, at.z) * M;
        }

        // Where a spot's fighter stands (on its podium's deck), as a transform in the world.
        public Transform SpotTransform(Spot s) => spots[(int)s];

        // A podium's ring colour this frame (the menu calls it each frame it wants something other than the environment's).
        public void Led(Spot s, Color c) => ledWant[(int)s] = c;

        // The look in force now (its rim colour for the fighters).
        public MenuEnv Environment => envTo;

        // The arena takes environment `e`, its particles round the fighter on `at` (blending from the current look).
        public void SetEnvironment(MenuEnv e, Spot at, bool allowRoom = false)
        {
            envSpot = at;
            UseRoom(allowRoom && e != null ? e : null, at);
            if (e == null || e == envTo) return;
            envFrom = Current(Time.unscaledTime);
            envTo = e;
            envAt = Time.unscaledTime;
            // (the same particle effect for both: it carries on rather than starting over)
            if (envFrom.particles != e.particles || envFrom.sprite != e.sprite || envFrom.count != e.count || envFrom.particleColor != e.particleColor
                || envFrom.speed != e.speed || envFrom.spread != e.spread || envFrom.life != e.life || envFrom.size != e.size)
                motes.Reset(e);
        }

        // ---------------------------------------------------------------- the fighters' rooms
        // A fighter's own room (Darwin's lab, Koko's workshop...) is a front podium with their things round it, open toward
        // the arena. Going in is one smooth camera move: the camera turns round, heads out through the gap in the stands and
        // down the passage, and settles on the shot's framing turned and carried to the room's podium (CurrentCam); the
        // featured fighter steps across once the camera has turned its back. From room to room it glides sideways. Every
        // other spot stays in the arena. (The passage and the rooms' sizes: tools/stages/menu/arena.py and rooms.py.)
        static readonly Vector3 RoomPlace = new Vector3(0, 0, -33); // metres: the podium of the room at the passage's end
        static readonly Vector3 RoomDepth = Vector3.back;           // the rooms' front to back, away from the arena
        const float RoomStep = 11.6f;                               // from one room to the next beside it
        const float HallZ0 = -12.6f, HallZ1 = -26f;                 // the passage's ends
        static readonly Vector3 HallEye = new Vector3(0, 1.65f, 0); // the camera's height going down it
        const float SwapAt = 0.3f;                                  // when the fighter steps across (of the move)
        class Room
        {
            public GameObject go;
            public int order;     // its place in the row (which side the next one stands on)
            public Vector3 at;    // its podium (metres)
            public Vector3 Stand => new Vector3(at.x, Deck, at.z);
            public void Put(Vector3 p) { at = p; go.transform.localPosition = p * M; }
        }
        readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();
        Room roomOn;
        Spot roomSpot;
        Room leaveRoom; Spot leaveSpot; // the room being left, and its fighter's spot (they stay in it until halfway)
        bool swing;  // this blend crosses between the arena and a room (or two rooms)
        bool settled = true; // the last move is over: only the room being shown is up, at the passage's end
        int hall;    // +1: out of the arena down the passage into a room; -1: back up it; 0: room to room / a plain glide
        Vector3 camPos, camAt; // where the camera was last frame (before its drift)

        // The rooms made ready one after another while the menus are up, in short pieces, so CUSTOMIZE opens at once.
        readonly List<MenuEnv> toMake = new List<MenuEnv>(MenuEnvironments.All);
        void MakeRooms()
        {
            if (toMake.Count == 0 || !settled) return;
            var e = toMake[0];
            if (!string.IsNullOrEmpty(e.room) && !rooms.ContainsKey(e.room))
            {
                if (!set.Ready("menu/room_" + e.room)) return;
                RoomFor(e);
            }
            toMake.RemoveAt(0);
        }

        Room RoomFor(MenuEnv e)
        {
            if (e == null || string.IsNullOrEmpty(e.room)) return null;
            if (rooms.TryGetValue(e.room, out var r)) return r;
            var go = new GameObject("Room " + e.room);
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var inside = Add("menu/room_" + e.room, true);
            if (inside == null) { Object.Destroy(go); return rooms[e.room] = null; }
            inside.transform.SetParent(go.transform, false);
            Add("menu/podium", false, roomLeds)?.transform.SetParent(go.transform, false);
            go.SetActive(false);
            return rooms[e.room] = new Room { go = go, order = e.order };
        }

        void UseRoom(MenuEnv e, Spot at)
        {
            var r = RoomFor(e);
            if (r == roomOn && (r == null || at == roomSpot)) return;
            bool cross = r != roomOn;
            hall = r != null && roomOn == null ? 1 : r == null && roomOn != null ? -1 : 0;
            if (cross && r != null)
            {
                if (roomOn == null || r.go.activeSelf && !settled) { if (!r.go.activeSelf) r.Put(RoomPlace); }
                else
                {
                    // beside the one being shown (the camera looks back down the arena's -z: later ones to its right)
                    float to = r.order > roomOn.order ? -RoomStep : RoomStep;
                    var p = roomOn.at + Vector3.right * to;
                    foreach (var o in rooms.Values) if (o != null && o != r && o.go.activeSelf && Mathf.Abs(o.at.x - p.x) < 1) { p.x = roomOn.at.x - to; break; }
                    r.Put(p);
                }
                r.go.SetActive(true);
            }
            if (cross) settled = false;
            if (roomOn != null && (r != roomOn || at != roomSpot)) { leaveRoom = roomOn; leaveSpot = roomSpot; } // (steps back halfway through)
            roomOn = r;
            roomSpot = at;
            Retarget(cross);
        }

        // The move is over: the rooms gone past are put away, and the one being shown is brought (with the camera and its
        // fighter: nothing in the picture changes) to the passage's end, where the way out starts.
        void Settle()
        {
            settled = true;
            foreach (var o in rooms.Values) if (o != null && o != roomOn) o.go.SetActive(false);
            if (roomOn == null) return;
            var by = RoomPlace - roomOn.at;
            if (by.sqrMagnitude < 1e-6f) return;
            foreach (Transform t in root.transform) if (t.name.StartsWith("Menu fighter") && t.localPosition.z < HallZ1 * M) t.localPosition += by * M;
            roomOn.Put(RoomPlace);
            fromPos += by; fromAt += by; toPos += by; toAt += by; camPos += by; camAt += by;
        }

        void SpotHome(Spot s) => spots[(int)s].localPosition = SpotPos(s);
        Vector3 SpotPos(Spot s) { var p0 = SpotAt[(int)s]; return new Vector3(p0.x, Deck, p0.z) * M; }

        // Shot `s` as framed now: in the arena, or (in a room) turned and carried so it frames the room's podium as it framed
        // the spot.
        void Frame(Shot s, out Vector3 pos, out Vector3 at)
        {
            pos = Shots[(int)s].pos;
            at = Shots[(int)s].at;
            if (roomOn == null) return;
            var sp = SpotAt[(int)roomSpot];
            var spot = new Vector3(sp.x, Deck, sp.z);
            var look = new Vector3(at.x - pos.x, 0, at.z - pos.z);
            var rot = Quaternion.AngleAxis(Vector3.SignedAngle(look, RoomDepth, Vector3.up), Vector3.up);
            pos = roomOn.Stand + rot * (pos - spot);
            at = roomOn.Stand + rot * (at - spot);
        }

        // a fresh blend from where the camera is to this screen's framing
        void Retarget(bool cross)
        {
            fromPos = camPos;
            fromAt = camAt;
            Frame(shot < 0 ? Shot.Title : shot, out toPos, out toAt);
            blendAt = Time.unscaledTime;
            swing = cross;
        }

        // The look this moment (mid-blend: a mix of the two).
        MenuEnv Current(float now)
        {
            float t = Mathf.Clamp01((now - envAt) / EnvBlend);
            if (t >= 1 || envFrom == envTo) return envTo;
            return new MenuEnv
            {
                id = envTo.id, cyan = Color.Lerp(envFrom.cyan, envTo.cyan, t), gold = Color.Lerp(envFrom.gold, envTo.gold, t),
                flood = Color.Lerp(envFrom.flood, envTo.flood, t), rim = Color.Lerp(envFrom.rim, envTo.rim, t),
                particles = envTo.particles, sprite = envTo.sprite, count = envTo.count, particleColor = envTo.particleColor,
                speed = envTo.speed, spread = envTo.spread, life = envTo.life, size = envTo.size,
            };
        }

        // Blends the camera to `s` from wherever it is now (instant: cut).
        public void Go(Shot s, bool instant = false)
        {
            if (s == shot && !instant) return;
            shot = s;
            Retarget(false);
            if (instant) { blendAt = -10; Frame(s, out camPos, out camAt); }
        }

        float BlendTime => swing ? (hall != 0 ? Blend * 3.2f : Blend * 1.6f) : Blend;

        void CurrentCam(float now, out Vector3 pos, out Vector3 at)
        {
            float t = Mathf.Clamp01((now - blendAt) / BlendTime);
            t = t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; // easeInOutCubic
            if (!swing)
            {
                pos = Vector3.Lerp(fromPos, toPos, t);
                at = Vector3.Lerp(fromAt, toAt, t);
                return;
            }
            if (hall == 0)
            {
                // room to room: a glide along the row
                pos = Vector3.Lerp(fromPos, toPos, t);
                at = Vector3.Lerp(fromAt, toAt, t);
                return;
            }
            // the hallway: the camera's path a curve from where it was, through the hallway's two ends (its mouth in the
            // stands, its far end), to where it's going; its look turns to face along the hallway first, then onto the new
            // framing. (Out of a room it's the same path the other way.)
            var mouth = new Vector3(HallEye.x, HallEye.y, HallZ0 - 1.0f);
            var deep = new Vector3(HallEye.x, HallEye.y, HallZ1 + 1.5f);
            Vector3 c1 = hall > 0 ? mouth : deep, c2 = hall > 0 ? deep : mouth;
            float u = 1 - t;
            pos = u * u * u * fromPos + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * toPos;
            var d0 = (fromAt - fromPos).normalized;
            var d1 = (toAt - toPos).normalized;
            var along = hall > 0 ? Vector3.back : Vector3.forward;
            along = (along + Vector3.down * 0.03f).normalized;
            float turn = 0.38f;
            var dir = t < turn ? Vector3.Slerp(d0, along, Mathf.SmoothStep(0, 1, t / turn))
                               : Vector3.Slerp(along, d1, Mathf.SmoothStep(0, 1, (t - turn) / (1 - turn)));
            float dist = Mathf.Lerp((fromAt - fromPos).magnitude, (toAt - toPos).magnitude, t);
            at = pos + dir * dist;
        }

        public float Blend = 0.65f;

        // Each frame: the camera (its blend and a slow drift), the lights (the environment's colours, their pulse), the particles.
        public void Update(float now, float dt, bool calm)
        {
            if (calm) { blendAt = -10; envAt = -10; }
            float wantFour = shot == Shot.Four ? 1 : 0;
            if (four != wantFour) Podiums(calm ? wantFour : Mathf.MoveTowards(four, wantFour, dt / Blend));
            float wantSide = shot == Shot.Solo ? 1 : 0;
            if (side != wantSide) SidePodium(calm ? wantSide : Mathf.MoveTowards(side, wantSide, dt / Blend));
            if (!settled && now - blendAt >= BlendTime) Settle();
            MakeRooms();
            Picture();
            CurrentCam(now, out var pos, out var at);
            camPos = pos;
            camAt = at;
            // the featured fighter steps onto the room's podium (or back to the arena's) halfway through the move
            float tl = Mathf.Clamp01((now - blendAt) / BlendTime);
            if (leaveRoom != null)
            {
                bool stay = swing && tl < (hall != 0 ? SwapAt : 0.5f) && !(roomOn != null && roomSpot == leaveSpot);
                if (stay) spots[(int)leaveSpot].localPosition = leaveRoom.Stand * M;
                else { if (!(roomOn != null && roomSpot == leaveSpot)) SpotHome(leaveSpot); leaveRoom = null; }
            }
            if (roomOn != null)
            {
                float tt = tl;
                spots[(int)roomSpot].localPosition = !swing || tt >= (hall != 0 ? SwapAt : 0.5f) ? roomOn.Stand * M : SpotPos(roomSpot);
            }
            if (!calm) pos += new Vector3(Mathf.Sin(now * 0.21f) * 0.12f, Mathf.Sin(now * 0.17f) * 0.05f, 0);
            cam.transform.position = root.transform.TransformPoint(pos * M);
            cam.transform.rotation = Quaternion.LookRotation(root.transform.TransformPoint(at * M) - cam.transform.position);
            // the light keeps coming from the front: turned with the camera as it goes round to the rooms
            var ahead = at - pos;
            float round = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            light.Turn(180 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(70, 150, Mathf.Abs(round))));
            if (hallway != null) hallway.SetActive(!settled && hall != 0);
            set.HoldScroll = calm;
            set.Update(now, cam);
            var env = Current(now);
            float pulse = calm ? 1 : 0.85f + 0.15f * Mathf.Sin(now * Mathf.PI * 2 / 2.4f);
            foreach (var g in glows)
            {
                if (g.m == null) continue;
                var c = g.slot == Slot.Cyan ? env.cyan : g.slot == Slot.Gold ? env.gold : env.flood;
                float k = 1.1f * (g.slot == Slot.Flood ? 1 : pulse);
                g.m.SetColor("_Color", new Color(c.r * k, c.g * k, c.b * k, 1));
            }
            foreach (var m in roomLeds) m.SetColor("_Color", env.gold * (1.1f * pulse));
            for (int i = 0; i < leds.Length; i++)
            {
                var c = ledWant[i].a > 0 ? ledWant[i] : env.gold;
                foreach (var m in leds[i]) if (m != null) m.SetColor("_Color", new Color(c.r * 1.1f * pulse, c.g * 1.1f * pulse, c.b * 1.1f * pulse, 1));
                ledWant[i] = Color.clear;
            }
            motes.Update(spots[(int)envSpot].localPosition, cam.transform, dt, calm ? null : envTo);
        }

        // Everything this world set for the whole game goes back as it was (the light, the picture, the game's camera).
        public void Destroy()
        {
            Gfx.shadowReach = 0;
            if (Gfx.cam != null) Gfx.cam.cullingMask = mainMask;
            if (Gfx.post != null) Gfx.post.enabled = Gfx.post.bloom || Gfx.post.grade || Gfx.post.fxaa || Gfx.post.ao;
            light.Release();
            set.Release();
            cam.enabled = false;
            Object.Destroy(root);
        }

        // ------------------------------------------------------------------ the environment's particles
        // Small glowing sprites round the featured fighter, as one mesh of camera-facing quads rebuilt each frame
        // (rise: drifting up; fall: drifting down; orbit: circling them; sparks: thrown up and falling back; none). Each
        // particle plays its environment's sheet from the 2D asset pack (4 x 2 cells: data bits, embers, motes...) through
        // its life, with its own tint and spin; no sheet: plain glowing squares.
        class Particles
        {
            const int SheetCols = 4, SheetRows = 2, SheetCells = 8;
            readonly Mesh mesh = new Mesh();
            Material mat;
            readonly MeshRenderer mr;
            readonly Shader sheetShader = Shader.Find("BrawlCircuit/MenuParticle");
            static readonly Dictionary<string, Texture2D> sheets = new Dictionary<string, Texture2D>();
            bool sheeted;
            Vector3[] p = new Vector3[0], v = new Vector3[0];
            float[] age = new float[0], life = new float[0], spin = new float[0];
            Color[] tint = new Color[0], cols = new Color[0];
            Vector2[] uvs = new Vector2[0];
            Vector3[] verts = new Vector3[0];
            MenuEnv env;
            readonly System.Random rng = new System.Random(11);

            public Particles(Transform parent)
            {
                var go = new GameObject("Menu particles");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat = Mats.Unlit(Color.white, true);
                mesh.MarkDynamic();
            }

            float R() => (float)rng.NextDouble();

            public void Reset(MenuEnv e)
            {
                env = e;
                int n = e == null || e.particles == "none" ? 0 : e.count;
                p = new Vector3[n]; v = new Vector3[n]; age = new float[n]; life = new float[n]; spin = new float[n];
                tint = new Color[n]; cols = new Color[n * 4]; uvs = new Vector2[n * 4];
                verts = new Vector3[n * 4];
                var tex = e != null ? Sheet(e.sprite) : null;
                sheeted = tex != null && sheetShader != null;
                if (sheeted)
                {
                    if (mat == null || mat.shader != sheetShader) mat = new Material(sheetShader);
                    mat.mainTexture = tex;
                }
                else if (mat == null || mat.shader == sheetShader) mat = Mats.Unlit(Color.white, true);
                mr.sharedMaterial = mat;
                var tris = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    Spawn(i);
                    age[i] = R() * life[i]; // (spread out, not all born at once)
                    tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                    tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
                }
                mesh.Clear();
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                if (e != null) mat.SetColor("_Color", e.particleColor);
            }

            static Texture2D Sheet(string name)
            {
                if (string.IsNullOrEmpty(name) || name == "none") return null;
                if (sheets.TryGetValue(name, out var t)) return t;
                var path = Path.Combine(Application.streamingAssetsPath, "ui", "kit", "bc", "Particles", "Sheets", name + ".png");
                t = null;
                if (File.Exists(path))
                {
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                    if (!t.LoadImage(File.ReadAllBytes(path))) t = null;
                }
                return sheets[name] = t;
            }

            // particle i's start (metres from the fighter's feet)
            void Spawn(int i)
            {
                float a = R() * Mathf.PI * 2, r = (0.3f + 0.7f * R()) * env.spread;
                age[i] = 0;
                life[i] = env.life * (0.6f + 0.8f * R());
                spin[i] = (R() - 0.5f) * 2.5f;
                float b = 0.7f + 0.3f * R();
                tint[i] = new Color(b, b * (0.9f + 0.1f * R()), b, 1);
                switch (env.particles)
                {
                    case "fall":
                        p[i] = new Vector3(Mathf.Cos(a) * r, 2.6f + R(), Mathf.Sin(a) * r);
                        v[i] = new Vector3((R() - 0.5f) * 0.2f, -env.speed, (R() - 0.5f) * 0.2f);
                        break;
                    case "swirl": // a rising spiral round the fighter: born at their feet, circling up and in as it fades
                        p[i] = new Vector3(a, 0.02f + R() * 0.15f, env.spread * (0.75f + 0.35f * R())); // (angle, height, radius)
                        v[i] = new Vector3(env.speed * (0.85f + 0.3f * R()) / Mathf.Max(0.3f, p[i].z), 2.3f / life[i], 0);
                        break;
                    case "orbit":
                        p[i] = new Vector3(a, 0.2f + R() * 1.8f, r); // (angle, height, radius)
                        v[i] = new Vector3(env.speed * (0.6f + 0.8f * R()) / Mathf.Max(0.3f, r), 0.1f * (R() - 0.5f), 0);
                        break;
                    case "sparks":
                        p[i] = new Vector3(Mathf.Cos(a) * r * 0.5f, 0.05f, Mathf.Sin(a) * r * 0.5f);
                        v[i] = new Vector3(Mathf.Cos(a) * 0.4f * env.speed, env.speed * (1 + R()), Mathf.Sin(a) * 0.4f * env.speed);
                        break;
                    default: // rise
                        p[i] = new Vector3(Mathf.Cos(a) * r, R() * 0.5f, Mathf.Sin(a) * r);
                        v[i] = new Vector3((R() - 0.5f) * 0.1f, env.speed * (0.6f + 0.8f * R()), (R() - 0.5f) * 0.1f);
                        break;
                }
            }

            public void Update(Vector3 centre, Transform cam, float dt, MenuEnv on)
            {
                mr.enabled = on != null && p.Length > 0;
                if (!mr.enabled) return;
                var right = mr.transform.InverseTransformDirection(cam.right).normalized;
                var up = mr.transform.InverseTransformDirection(cam.up).normalized;
                dt = Mathf.Min(dt, 0.1f);
                for (int i = 0; i < p.Length; i++)
                {
                    age[i] += dt;
                    if (age[i] >= life[i]) Spawn(i);
                    Vector3 at;
                    if (env.particles == "orbit" || env.particles == "swirl")
                    {
                        p[i].x += v[i].x * dt;
                        p[i].y += v[i].y * dt;
                        float rad = env.particles == "swirl" ? p[i].z * (1 - 0.35f * Mathf.Clamp01(p[i].y / 2.4f)) : p[i].z;
                        at = new Vector3(Mathf.Cos(p[i].x) * rad, p[i].y, Mathf.Sin(p[i].x) * rad);
                    }
                    else
                    {
                        if (env.particles == "sparks") v[i].y -= 2.2f * dt;
                        p[i] += v[i] * dt;
                        at = p[i];
                    }
                    float u = Mathf.Clamp01(age[i] / life[i]), fade = Mathf.Sin(Mathf.PI * u);
                    float s = env.size * (sheeted ? 2.2f : fade) * M; // a sheet fades by its tint; a plain square shrinks
                    var c = centre + at * M;
                    float ang = spin[i] * age[i];
                    var rr = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    var uu = up * Mathf.Cos(ang) - right * Mathf.Sin(ang);
                    verts[i * 4] = c + (-rr - uu) * s;
                    verts[i * 4 + 1] = c + (-rr + uu) * s;
                    verts[i * 4 + 2] = c + (rr + uu) * s;
                    verts[i * 4 + 3] = c + (rr - uu) * s;
                    int f = Mathf.Min(SheetCells - 1, (int)(u * SheetCells));
                    float cx = (f % SheetCols) / (float)SheetCols, cy = 1 - (f / SheetCols + 1f) / SheetRows;
                    float cw = 1f / SheetCols, ch = 1f / SheetRows;
                    uvs[i * 4] = new Vector2(cx, cy);
                    uvs[i * 4 + 1] = new Vector2(cx, cy + ch);
                    uvs[i * 4 + 2] = new Vector2(cx + cw, cy + ch);
                    uvs[i * 4 + 3] = new Vector2(cx + cw, cy);
                    var col = tint[i] * (sheeted ? fade : 1);
                    col.a = 1;
                    cols[i * 4] = cols[i * 4 + 1] = cols[i * 4 + 2] = cols[i * 4 + 3] = col;
                }
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.RecalculateBounds();
            }
        }
    }
}
