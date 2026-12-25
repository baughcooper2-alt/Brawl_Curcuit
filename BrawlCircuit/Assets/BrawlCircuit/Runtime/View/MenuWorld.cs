// =============================================================================
// MenuWorld.cs - the menus' persistent 3D arena (the owner's lobby brief): one set that stays up under every menu screen,
// filmed by a camera of its own that blends between a framing per screen (title, home, solo / versus select, customize,
// the other pages). Built from the owner's Meshy models in StreamingAssets/models/menu (FBX originals in
// Assets/BrawlCircuit/Menu/Models):
//   * BC_SelectionArena (the FighterSelect pack): the stadium bowl (12 sectors, 6 floodlight banks) and its clear floor;
//     29.6 m across, the bowl's inner wall 9.5 m out. Missing: the older set is built instead - a navy floor with rings
//     and a ring of BC_Menu_StadiumSeatingModule wedges with an entrance tunnel of arches at the back.
//   * BC_FighterPodium on each fighter spot (deck 0.246 m up); missing: BC_Menu_FighterPlatform (deck 0.392 m); missing
//     too: a plain disc.
//   * a BC_Menu_EntranceArch and the BC_Menu_CustomizationWorkstation at the workshop spot (the customize screen).
// The models' light parts (cyan / gold / flood slots) are drawn as light. Their colours come from the featured fighter's
// environment (MenuEnvironments: data/menu_environments.json), blending when it changes, with particles floating round
// that fighter; the podium rings take each player's colour while they pick.
// Built in metres and scaled to the game's units (Darwin, 24 units, is about 1.75 m). Presentation only; destroyed
// whenever the menus are left.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class MenuWorld
    {
        public const float M = 24f / 1.75f;   // game units per metre
        const float SeatR = 8.56f, SeatScale = 1.35f, Fov = 30, EnvBlend = 0.6f;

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
        class Glow { public Material m; public Slot slot; public float k; } // k: its brightness against the slot's colour

        public readonly GameObject root;
        public readonly Camera cam;
        public readonly bool arena;            // the FighterSelect arena loaded (else the older set)
        readonly Transform[] spots = new Transform[7];
        readonly GameObject[] podiums = new GameObject[7];
        readonly Vector3[] podiumSize = new Vector3[7];
        readonly float[] spotDeck = new float[7];
        readonly List<Material>[] leds = new List<Material>[7];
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

        static readonly Dictionary<string, GlbAsset> assets = new Dictionary<string, GlbAsset>();

        public MenuWorld(Transform parent)
        {
            root = new GameObject("Menu world");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0, -40000, 0); // away from the stage, the results and the pedestals' studio

            var arenaGo = Prop("BC_SelectionArena", Vector3.zero, Quaternion.identity, 1f);
            arena = arenaGo != null;
            if (arena) OpenStands(arenaGo);
            BuildHall();
            if (!arena)
            {
                BuildFloor();
                // the stadium: a ring of wedges round the middle, seats facing in, the back one left out for the tunnel
                for (int i = 1; i < 12; i++)
                {
                    float a = i * 30 * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Prop("BC_Menu_StadiumSeatingModule", dir * SeatR * SeatScale, Quaternion.LookRotation(-dir), SeatScale);
                }
                for (int i = 0; i < 3; i++) Prop("BC_Menu_EntranceArch", new Vector3(0, 0, 10.2f + i * 1.3f), Quaternion.identity, 1.15f);
            }
            // the workshop: an arch behind the spot, the workstation to its left, both turned to the customize camera
            var wsCam = Shots[(int)Shot.Customize].pos;
            var w = SpotAt[(int)Spot.Workshop];
            var into = new Vector3(w.x - wsCam.x, 0, w.z - wsCam.z).normalized;
            var right = new Vector3(into.z, 0, -into.x);
            Prop("BC_Menu_EntranceArch", w + into * 1.9f, Quaternion.LookRotation(-into), 1f);
            var bench = w + into * 1.3f - right * 1.4f;
            Prop("BC_Menu_CustomizationWorkstation", bench, Quaternion.LookRotation(new Vector3(wsCam.x - bench.x, 0, wsCam.z - bench.z)), 1f);
            // the fighters' podiums
            for (int i = 0; i < spots.Length; i++)
            {
                var p = SpotAt[i];
                leds[i] = new List<Material>();
                float deck = 0.246f;
                string ledPart = "Podium_Emission_TopRing";
                var go = Prop("BC_FighterPodium", p, Quaternion.identity, 1f);
                if (go == null) { go = Prop("BC_Menu_FighterPlatform", p, Quaternion.identity, 1f); deck = 0.392f; ledPart = "P11_Cyan_LED"; }
                if (go == null) { go = Disc(p); deck = 0.2f; }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name.StartsWith(ledPart)) foreach (var m in r.sharedMaterials) if (m != null) leds[i].Add(m);
                var t = new GameObject("Spot " + (Spot)i).transform;
                t.SetParent(root.transform, false);
                t.localPosition = new Vector3(p.x, deck, p.z) * M;
                spots[i] = t;
                spotDeck[i] = deck;
                podiums[i] = go;
                podiumSize[i] = go.transform.localScale;
            }
            Podiums(0);
            SidePodium(0);

            var camGo = new GameObject("Menu camera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            if (Camera.main != null && Camera.main != cam) cam.CopyFrom(Camera.main);
            cam.targetTexture = null;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.06f, 0.13f);
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.2f * M;
            cam.farClipPlane = 80 * M;
            cam.depth = (Camera.main != null ? Camera.main.depth : 0) + 5; // over the game's camera while the menus are up

            motes = new Particles(root.transform);
            envFrom = envTo = MenuEnvironments.Default;
            motes.Reset(envTo);
            Go(Shot.Title, true);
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
            podiums[i].transform.localScale = podiumSize[i] * size;
            spots[i].localPosition = new Vector3(at.x, spotDeck[i] * size, at.z) * M;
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

        // ---------------------------------------------------------------- backstage rooms
        // A fighter's own room (the Genetics Lab, the Robotics Garage...) stands backstage: above ground behind the
        // arena's camera side, the rooms side by side along a row (each environment's "at", metres along it), every one
        // with its back to the arena. A hallway runs from a gap in the stands (the bowl sector on the camera side, left
        // out) back to them. Going into a room is one smooth camera move: the camera turns round, heads out through the
        // gap and down the hallway, and settles on the shot's framing turned and carried to the room's front podium
        // (CurrentCam's hall path); the featured fighter steps across once the camera has turned its back. Between two
        // rooms it glides along the row. Every other spot stays in the arena.
        static readonly Vector3 Backstage = new Vector3(0, 0, -26); // metres: the first room's front podium
        static readonly Vector3 RoomDepth = Vector3.back;            // the rooms' front-to-back, away from the arena
        const float HallZ0 = -8.6f, HallZ1 = -19.5f, HallW = 5.2f, HallH = 3.6f; // the hallway (metres)
        static readonly Vector3 HallEye = new Vector3(0, 1.65f, 0);  // the camera's height going down it
        const float SwapAt = 0.3f;                                   // when the fighter steps across (of the move)
        class Room { public GameObject go; public Vector3 front, back, stand; public float deck; }
        readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();
        Room roomOn;
        Spot roomSpot;
        Room leaveRoom; Spot leaveSpot; // the room being left, and its fighter's spot (they stay in it until halfway)
        bool swing; // this blend crosses between the arena and a room (or two rooms)
        int hall;   // +1: out of the arena down the hallway into a room; -1: back up it; 0: along the row / a plain glide
        Vector3 camPos, camAt; // where the camera was last frame (before its drift)

        Room RoomFor(MenuEnv e)
        {
            if (e == null || string.IsNullOrEmpty(e.room)) return null;
            if (rooms.TryGetValue(e.room, out var r)) return r;
            r = null;
            var go = Prop(e.room, Vector3.zero, Quaternion.identity, 1f);
            if (go != null)
            {
                r = new Room { go = go };
                bool Part(string name, out Bounds b)
                {
                    b = default;
                    bool got = false;
                    if (string.IsNullOrEmpty(name)) return false;
                    foreach (var rd in go.GetComponentsInChildren<Renderer>(true))
                        if (rd.gameObject.name.StartsWith(name)) { if (!got) b = rd.bounds; else b.Encapsulate(rd.bounds); got = true; }
                    return got;
                }
                Vector3 Local(Vector3 w) => root.transform.InverseTransformPoint(w) / M;
                if (Part(e.roomFront, out var fb)) { r.front = Local(fb.center); r.deck = Local(fb.max).y; }
                if (Part(e.roomBack, out var bb)) r.back = Local(bb.center);
                else
                {
                    // no back part named: the middle of the whole room (its walls stand behind the front podium)
                    var all = new Bounds();
                    bool got = false;
                    foreach (var rd in go.GetComponentsInChildren<Renderer>(true)) { if (!got) all = rd.bounds; else all.Encapsulate(rd.bounds); got = true; }
                    r.back = got ? Local(all.center) : r.front + Vector3.forward;
                }
                // turned so front-to-back runs away from the arena, the front podium at its place along the row
                var depth = new Vector3(r.back.x - r.front.x, 0, r.back.z - r.front.z);
                var rot = Quaternion.AngleAxis(Vector3.SignedAngle(depth, RoomDepth, Vector3.up), Vector3.up);
                var place = Backstage + Vector3.right * e.roomAt;
                go.transform.localRotation = rot;
                go.transform.localPosition = (place - rot * new Vector3(r.front.x, 0, r.front.z)) * M;
                r.stand = new Vector3(place.x, r.deck, place.z);
                // its decorations, each in the room's own space (metres, Y up; the room's scale makes them its size)
                foreach (var pr in e.roomProps)
                {
                    if (string.IsNullOrEmpty(pr.model)) continue;
                    var pg = Prop(pr.model, Vector3.zero, Quaternion.identity, 1f);
                    if (pg == null) continue;
                    pg.transform.SetParent(go.transform, false);
                    pg.transform.localPosition = pr.pos;
                    pg.transform.localRotation = Quaternion.Euler(0, pr.rotY, 0);
                    pg.transform.localScale = Vector3.one * pr.scale;
                }
            }
            return rooms[e.room] = r;
        }

        void UseRoom(MenuEnv e, Spot at)
        {
            var r = RoomFor(e);
            if (r == roomOn && (r == null || at == roomSpot)) return;
            bool cross = (r == null) != (roomOn == null) || r != null && roomOn != null && r != roomOn;
            hall = r != null && roomOn == null ? 1 : r == null && roomOn != null ? -1 : 0;
            if (roomOn != null && (r != roomOn || at != roomSpot)) { leaveRoom = roomOn; leaveSpot = roomSpot; } // (steps back halfway through)
            roomOn = r;
            roomSpot = at;
            Retarget(cross);
        }

        void SpotHome(Spot s) => spots[(int)s].localPosition = SpotPos(s);
        Vector3 SpotPos(Spot s) { var p0 = SpotAt[(int)s]; return new Vector3(p0.x, spotDeck[(int)s], p0.z) * M; }

        // Shot `s` as framed now: in the arena, or (in a room) turned and carried so it frames the room's front podium
        // as it framed the spot.
        void Frame(Shot s, out Vector3 pos, out Vector3 at)
        {
            pos = Shots[(int)s].pos;
            at = Shots[(int)s].at;
            if (roomOn == null) return;
            var sp = SpotAt[(int)roomSpot];
            var spot = new Vector3(sp.x, spotDeck[(int)roomSpot], sp.z);
            var look = new Vector3(at.x - pos.x, 0, at.z - pos.z);
            var rot = Quaternion.AngleAxis(Vector3.SignedAngle(look, RoomDepth, Vector3.up), Vector3.up);
            pos = roomOn.stand + rot * (pos - spot);
            at = roomOn.stand + rot * (at - spot);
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

        // The bowl sector on the camera side left out (a gap in the stands where the hallway starts; no screen's camera
        // looks that way).
        void OpenStands(GameObject arenaGo)
        {
            Renderer back = null;
            float least = float.MaxValue;
            foreach (var rd in arenaGo.GetComponentsInChildren<Renderer>(true))
            {
                if (!rd.gameObject.name.StartsWith("Arena_Bowl_Sector")) continue;
                float z = root.transform.InverseTransformPoint(rd.bounds.center).z;
                if (z < least) { least = z; back = rd; }
            }
            if (back != null) back.gameObject.SetActive(false);
        }

        // The hallway back to the rooms: a navy corridor (floor, walls, ceiling) from the gap in the stands to the row,
        // a cyan light strip low along each wall and down the ceiling, gold frames across it every 2.5 m. (Stand-in
        // geometry until a modelled hallway is in.)
        void BuildHall()
        {
            var hall = new GameObject("Backstage hallway").transform;
            hall.SetParent(root.transform, false);
            float len = HallZ0 - HallZ1, mid = (HallZ0 + HallZ1) / 2;
            var navy = Mats.Model(new Color(0.07f, 0.12f, 0.24f), null);
            BrawlCircuit.Render.Looks.Apply(navy, "painted");
            navy.SetFloat("_Outline", 0);
            var floorM = Mats.Model(new Color(0.05f, 0.08f, 0.16f), null);
            BrawlCircuit.Render.Looks.Apply(floorM, "painted");
            floorM.SetFloat("_Outline", 0);
            void Box(Vector3 c, Vector3 size, Material m)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(hall, false);
                b.transform.localPosition = c * M;
                b.transform.localScale = size * M;
                b.GetComponent<Renderer>().sharedMaterial = m;
            }
            Material Light(Slot slot, float k)
            {
                var g = Mats.Unlit(Color.white);
                glows.Add(new Glow { m = g, slot = slot, k = k });
                return g;
            }
            var cyan = Light(Slot.Cyan, 1.1f);
            var gold = Light(Slot.Gold, 1.0f);
            float hw = HallW / 2, t = 0.2f;
            Box(new Vector3(0, -0.05f, mid), new Vector3(HallW + 2 * t, 0.1f, len), floorM);
            Box(new Vector3(-hw - t / 2, HallH / 2, mid), new Vector3(t, HallH, len), navy);
            Box(new Vector3(hw + t / 2, HallH / 2, mid), new Vector3(t, HallH, len), navy);
            Box(new Vector3(0, HallH + t / 2, mid), new Vector3(HallW + 2 * t, t, len), navy);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(new Vector3(side * (hw - 0.01f), 0.35f, mid), new Vector3(0.03f, 0.06f, len), cyan);
                Box(new Vector3(side * (hw - 0.01f), HallH - 0.4f, mid), new Vector3(0.03f, 0.04f, len), cyan);
            }
            Box(new Vector3(0, HallH - 0.01f, mid), new Vector3(0.12f, 0.03f, len), cyan);
            for (float z = HallZ0 - 0.6f; z > HallZ1; z -= 2.5f)
            {
                Box(new Vector3(-hw + 0.06f, HallH / 2, z), new Vector3(0.12f, HallH, 0.18f), navy);
                Box(new Vector3(hw - 0.06f, HallH / 2, z), new Vector3(0.12f, HallH, 0.18f), navy);
                Box(new Vector3(0, HallH - 0.08f, z), new Vector3(HallW, 0.16f, 0.18f), navy);
                Box(new Vector3(-hw + 0.13f, HallH / 2, z), new Vector3(0.02f, HallH * 0.8f, 0.06f), gold);
                Box(new Vector3(hw - 0.13f, HallH / 2, z), new Vector3(0.02f, HallH * 0.8f, 0.06f), gold);
                Box(new Vector3(0, HallH - 0.17f, z), new Vector3(HallW * 0.9f, 0.02f, 0.06f), gold);
            }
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
                // room to room: a glide along the row, easing out a little at the middle
                pos = Vector3.Lerp(fromPos, toPos, t) + (Vector3.forward * 1.2f) * Mathf.Sin(Mathf.PI * t);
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
            CurrentCam(now, out var pos, out var at);
            camPos = pos;
            camAt = at;
            // the featured fighter steps onto the room's podium (or back to the arena's) halfway through the move
            float tl = Mathf.Clamp01((now - blendAt) / BlendTime);
            if (leaveRoom != null)
            {
                bool stay = swing && tl < (hall != 0 ? SwapAt : 0.5f) && !(roomOn != null && roomSpot == leaveSpot);
                if (stay) spots[(int)leaveSpot].localPosition = leaveRoom.stand * M;
                else { if (!(roomOn != null && roomSpot == leaveSpot)) SpotHome(leaveSpot); leaveRoom = null; }
            }
            if (roomOn != null)
            {
                float tt = tl;
                spots[(int)roomSpot].localPosition = !swing || tt >= (hall != 0 ? SwapAt : 0.5f) ? roomOn.stand * M : SpotPos(roomSpot);
            }
            if (!calm) pos += new Vector3(Mathf.Sin(now * 0.21f) * 0.12f, Mathf.Sin(now * 0.17f) * 0.05f, 0);
            cam.transform.position = root.transform.TransformPoint(pos * M);
            cam.transform.rotation = Quaternion.LookRotation(root.transform.TransformPoint(at * M) - cam.transform.position);
            var env = Current(now);
            float pulse = calm ? 1 : 0.85f + 0.15f * Mathf.Sin(now * Mathf.PI * 2 / 2.4f);
            foreach (var g in glows)
            {
                if (g.m == null) continue;
                var c = g.slot == Slot.Cyan ? env.cyan : g.slot == Slot.Gold ? env.gold : env.flood;
                float k = g.k * (g.slot == Slot.Flood ? 1 : pulse);
                g.m.SetColor("_Color", new Color(Mathf.Min(1, c.r * k), Mathf.Min(1, c.g * k), Mathf.Min(1, c.b * k), 1));
            }
            for (int i = 0; i < leds.Length; i++)
            {
                var c = ledWant[i].a > 0 ? ledWant[i] : env.gold;
                foreach (var m in leds[i]) if (m != null) m.SetColor("_Color", new Color(c.r * pulse, c.g * pulse, c.b * pulse, 1));
                ledWant[i] = Color.clear;
            }
            motes.Update(spots[(int)envSpot].localPosition, cam.transform, dt, calm ? null : envTo);
        }

        // One prop from StreamingAssets/models/menu at `pos` (m), turned, scaled (x the metres scale); null if it's missing.
        GameObject Prop(string name, Vector3 pos, Quaternion rot, float scale)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "models", "menu", name + ".glb");
            if (!File.Exists(path)) return null;
            if (!assets.TryGetValue(path, out var asset))
            {
                assets[path] = asset = GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
                foreach (var r in asset.template.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && !Glowing(m.name) && !Glass(m.name)) { BrawlCircuit.Render.Looks.Apply(m, "painted"); m.SetFloat("_Outline", 0); }
            }
            var go = asset.Instantiate(root.transform);
            go.name = name;
            go.transform.localPosition = pos * M;
            go.transform.localRotation = rot;
            go.transform.localScale = Vector3.one * (scale * M);
            // the light parts: drawn as light, in their slot's colour (each copy its own materials, so a podium's ring
            // can take a player's colour on its own)
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                bool any = false;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (ms[k] != null && Glass(ms[k].name))
                    {
                        // glass: a faint cyan sheen added over what's behind it (so the chamber's inside shows through)
                        var gl = Mats.Unlit(new Color(0.05f, 0.2f, 0.24f), true);
                        gl.name = ms[k].name;
                        ms[k] = gl;
                        any = true;
                        continue;
                    }
                    if (ms[k] == null || !Glowing(ms[k].name)) continue;
                    if (Accent(ms[k].name, out var ac))
                    {
                        var a = Mats.Unlit(ac);
                        a.name = ms[k].name;
                        ms[k] = a;
                        any = true;
                        continue;
                    }
                    var g = Mats.Unlit(Color.white);
                    g.name = ms[k].name;
                    var slot = SlotOf(ms[k].name);
                    glows.Add(new Glow { m = g, slot = slot, k = slot == Slot.Flood ? 1.1f : ms[k].name.Contains("Side") ? 0.8f : 1.2f });
                    ms[k] = g;
                    any = true;
                }
                if (any) r.sharedMaterials = ms;
            }
            return go;
        }

        static bool Glass(string n) => n != null && n.Contains("Glass");

        // A fighter's own accent light in a room's decorations: a fixed colour of its own (Darwin's violet, Koko's ember).
        static bool Accent(string n, out Color c)
        {
            c = default;
            if (n == null) return false;
            if (n.Contains("Accent_Purple")) { c = new Color(0.72f, 0.42f, 1f); return true; }
            if (n.Contains("Accent_Ember")) { c = new Color(1f, 0.5f, 0.14f); return true; }
            return false;
        }
        static bool Glowing(string n) => n != null && !Glass(n) && (n.Contains("Cyan") || n.Contains("Amber") || n.Contains("Emissi")
                                                       || n.Contains("Diffuser") || n.Contains("WarmInlay") || n.Contains("LED"));

        static Slot SlotOf(string n) =>
            n.Contains("Flood") || n.Contains("Lamp") || n.Contains("Diffuser") ? Slot.Flood
            : n.Contains("Gold") || n.Contains("Amber") || n.Contains("WarmInlay") || n.Contains("Podium_Top") ? Slot.Gold
            : Slot.Cyan;

        // The older floor (no arena model): a big navy disc with glowing rings.
        void BuildFloor()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(floor.GetComponent<Collider>());
            floor.name = "Menu floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = new Vector3(26 * M, 0.01f * M, 26 * M);
            floor.transform.localPosition = new Vector3(0, -0.01f * M, 0);
            floor.GetComponent<Renderer>().sharedMaterial = Mats.Toon(new Color(0.04f, 0.09f, 0.19f));
            Ring(4.3f, 0.07f, Slot.Gold);
            Ring(6.8f, 0.05f, Slot.Cyan);
            Ring(9.4f, 0.09f, Slot.Cyan);
        }

        void Ring(float r, float w, Slot slot)
        {
            const int n = 96;
            var verts = new Vector3[n * 2];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts[i * 2] = d * (r - w) * M + Vector3.up * 0.006f * M;
                verts[i * 2 + 1] = d * (r + w) * M + Vector3.up * 0.006f * M;
                int j = (i + 1) % n;
                tris[i * 6] = i * 2; tris[i * 6 + 1] = j * 2; tris[i * 6 + 2] = i * 2 + 1;
                tris[i * 6 + 3] = i * 2 + 1; tris[i * 6 + 4] = j * 2; tris[i * 6 + 5] = j * 2 + 1;
            }
            var mesh = new Mesh { vertices = verts, triangles = tris };
            mesh.RecalculateBounds();
            var go = new GameObject("Floor ring");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var g = Mats.Unlit(Color.white);
            go.AddComponent<MeshRenderer>().sharedMaterial = g;
            glows.Add(new Glow { m = g, slot = slot, k = 1 });
        }

        // A podium stand-in when no model is there: a navy disc.
        GameObject Disc(Vector3 p)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(d.GetComponent<Collider>());
            d.name = "Podium (stand-in)";
            d.transform.SetParent(root.transform, false);
            d.transform.localScale = new Vector3(2.3f * M, 0.1f * M, 2.3f * M);
            d.transform.localPosition = new Vector3(p.x, 0.1f, p.z) * M;
            d.GetComponent<Renderer>().sharedMaterial = Mats.Toon(new Color(0.08f, 0.1f, 0.18f));
            return d;
        }

        public void Destroy() => Object.Destroy(root);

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
