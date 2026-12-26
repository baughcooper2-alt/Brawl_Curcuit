// =============================================================================
// ResultsStage.cs - the fighters on the results screen (Smash Ultimate style).
//
// Every fighter of the match is rebuilt as a puppet (a FighterView of a stand-in Fighter) well away from the
// stage, out of the match camera's sight. The winners (Sim Victory.Celebrants: the winner, a winning team, an M&M's
// partner only if she's still standing) play their own victory sequence (VictorySequence, data/victories.json: an
// entrance, a celebration, a final pose, then a looping hold), in the version the match calls for (Victory.Variant: Iron
// Man's armour as it ended, which M&M's are left). Their shot fills the screen: a camera of its own, moving as the
// sequence says, on the victory stage (Smash 4's: an endless glowing grid floor under a sunset, VictoryGrid / VictorySky
// shaders, a shadow under each winner), into a texture GameUI draws under the results. A fighter with no sequence plays their
// own victory move or up taunt as before. Every player also gets a little camera of their own for their card on the
// placements (cardTex: the winners in their pose, the losers clapping: their "clap" state), the stage left out of those.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // On a camera: some things are not drawn in its picture, only in the other cameras'.
    public class LeaveOut : MonoBehaviour
    {
        public List<GameObject> roots;
        readonly List<Renderer> found = new List<Renderer>(), hidden = new List<Renderer>();

        void OnPreCull()
        {
            hidden.Clear();
            foreach (var go in roots)
            {
                if (go == null) continue;
                go.GetComponentsInChildren(found);
                foreach (var r in found) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
            }
        }

        void OnPostRender()
        {
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
        }
    }

    public class ResultsStage
    {
        public class Shot
        {
            public int port;
            public Fighter fake;
            public FighterView view;
            public CharacterDef def;
            public bool winner;
            public string victory; // no sequence: the move they celebrate with (one of their "victory<n>" moves, else the up taunt)
            public VictorySequence seq;
        }

        // A fighter's victory move: one of their own "victory1", "victory2"... (Jack Sparrow's) at random, else their up taunt.
        static string VictoryMove(CharacterDef def)
        {
            var own = new List<string>();
            for (int i = 1; def.Move("victory" + i) != null; i++) own.Add("victory" + i);
            return own.Count > 0 ? own[UnityEngine.Random.Range(0, own.Count)] : "tauntUp";
        }

        readonly GameObject root;
        public readonly List<Shot> winners = new List<Shot>(), losers = new List<Shot>();
        // The victory set (models/stages/victory.glb, the owner's): an arena stage with three podiums, gold in the middle,
        // silver left, bronze right. The winner stands on the gold one (teammates on the others), the next placed fighters
        // clap from the rest ("guests": their own puppets; their cards still film the losers' copies far off). The trophy
        // (models/props/trophy.glb) is held up by the winner (their entry in victories.json: tools/anim/podium.py), or stands
        // beside one who has no victory of their own. Without the set: the glowing grid floor as before.
        readonly List<Shot> guests = new List<Shot>();
        GameObject victorySet, trophy;
        readonly Vector2[] podiums = new Vector2[3]; // each podium's standing point (x, top), in the root's space
        float setScale;                              // the set's units to the fighters' (0: no set)
        int settle;
        public bool HasSet => victorySet != null;
        static GlbAsset setAsset, trophyAsset;
        const float SetPerHeight = 0.366f;           // the set's scale per fighter height: the podiums 1.5 heights apart
        const int CardPx = 720; // (the card pictures: square, as tall as the biggest card draws them)
        public RenderTexture winnerTex;                                          // the winners' shot, the whole screen
        public readonly Dictionary<int, RenderTexture> loserTex = new Dictionary<int, RenderTexture>(); // by port
        public readonly Dictionary<int, RenderTexture> cardTex = new Dictionary<int, RenderTexture>();  // every player's card picture, by port
        const int StageLayer = 31; // the victory stage's sky and floor: only in the winners' shot, not the cards'
        Material skyMat, gridMat;
        Transform sky, floor;
        readonly Vector4[] shadowSpots = new Vector4[4];
        readonly List<(Camera cam, RenderTexture rt)> cams = new List<(Camera, RenderTexture)>();
        readonly Shot leader;
        readonly EffectsView fx;
        readonly AudioSource audio;
        Camera winCam;
        readonly bool still, reducedMotion;
        float t0 = -1, maxH, span;
        const float LoserSpacing = 400, WinnerSpacing = 70, Fov = 24;

        readonly bool Pair;
        const float GoldSide = 1.2f; // (how far each of the two stands from its middle, in the set's units)

        readonly int[] alts; // each fighter's colour in the match

        // The leader's sequence (the winner's: the call, the beat it lands on, the colours), if they have one.
        public VictoryDef Victory => leader?.seq?.def;
        // Seconds into the results screen's sequence.
        public float SeqTime { get; private set; }
        public float WinsAt => Victory?.winsAt ?? 0.75f;
        public float EndAt => Victory?.end ?? 0;
        public bool Skipped => leader?.seq != null && leader.seq.Skipped;
        // "<NAME> WINS!" is up (its beat reached, or skipped to the end)
        public bool WinsShown => Skipped || SeqTime >= WinsAt;
        // the cinematic is over: the final pose is holding
        public bool Holding => Skipped || SeqTime >= EndAt;
        public List<(string text, float t, float dur, Color c)> Banners => leader?.seq?.banners;

        public ResultsStage(Transform parent, SimWorld w, Camera main, int[] alts = null, Func<string, AudioClip> loadClip = null,
                            float volume = 1, bool still = false, bool reducedMotion = false, bool lowFx = false)
        {
            this.alts = alts;
            this.still = still;
            this.reducedMotion = reducedMotion;
            root = new GameObject("Results stage");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0, -20000, 0); // far below the stage: no match camera looks here
            fx = new EffectsView(root.transform) { lowFx = lowFx }; // (Low performance: lighter effects)
            audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            // the winners: who's standing to celebrate (the winner first)
            var winPorts = Sim.Victory.Celebrants(w);
            var order = new List<int>();
            foreach (int p in winPorts) if (!w.fighters[p].duoSecond || !winPorts.Contains(w.fighters[p].duoMate)) order.Add(p); // (a partner celebrating with her leader is in his sequence)
            float tallest = 1;
            foreach (int p in order) tallest = Mathf.Max(tallest, (float)GameData.Character(w.fighters[p].baseChar ?? w.fighters[p].charId).height);
            LoadSet(tallest);
            Pair = HasSet && w.teams && order.Count == 2; // (a team of two: both of them on the gold step)
            for (int i = 0; i < order.Count; i++)
            {
                int port = order[i];
                float x = (i % 2 == 1 ? -1 : 1) * ((i + 1) / 2) * WinnerSpacing; // the winner in the middle, teammates either side
                float y = 0;
                if (Pair) { x = (i == 0 ? 1 : -1) * GoldSide * setScale; y = podiums[0].y; }
                else if (HasSet && i < 3) { x = podiums[i].x; y = podiums[i].y; }
                var s = Make(port, w, x, -1, y);
                s.winner = true;
                winners.Add(s);
                maxH = Mathf.Max(maxH, (float)s.def.height);
                span = Mathf.Max(span, Mathf.Abs(x) * 2);
                var src = w.fighters[port];
                var vd = VictoryData.For(s.def.id, Sim.Victory.Variant(w, src));
                // the M&M partner celebrating with her leader: hers to the sequence's "mate"
                Shot mate = null;
                if (src.duoMate >= 0 && winPorts.Contains(src.duoMate))
                {
                    mate = Make(src.duoMate, w, x, -1, y);
                    mate.winner = true;
                }
                if (vd != null)
                    s.seq = new VictorySequence(vd, root.transform, fx, s.view, s.fake, s.def, mate?.view, mate?.fake, mate?.def,
                                                AltOf(port, w), x, i > 0, audio, loadClip, y) { reducedMotion = reducedMotion, lowFx = lowFx, volume = volume };
                else s.victory = VictoryMove(s.def);
                if (mate != null)
                {
                    // (driven by her leader's sequence when it has her in it; else her own victory move)
                    if (s.seq != null && vd.actors.Exists(a => a.ch == "mate")) mate.seq = s.seq;
                    else mate.victory = VictoryMove(mate.def);
                    winners.Add(mate);
                }
            }
            leader = winners.Count > 0 ? winners[0] : null;
            if (HasSet)
            {
                // the next placed fighters on the podiums the winners left empty
                var places = BrawlCircuit.GameUI.Placings(w);
                var rest = w.fighters.FindAll(f => !f.duoSecond && !winPorts.Contains(f.port));
                rest.Sort((a, b) => places[a.port] != places[b.port] ? places[a.port].CompareTo(places[b.port]) : a.port.CompareTo(b.port));
                for (int k = Pair ? 1 : order.Count, j = 0; k < 3 && j < rest.Count; k++, j++)
                    guests.Add(Make(rest[j].port, w, podiums[k].x, podiums[k].x < 0 ? 1 : -1, podiums[k].y));
                if (leader != null && leader.seq == null) MakeTrophy(leader); // (in a victory of their own it's in their hands)
            }
            int li = 0;
            foreach (var f in w.fighters)
            {
                if (winPorts.Contains(f.port) || f.duoSecond) continue;
                float lx = 2000 + li++ * LoserSpacing;
                var s = Make(f.port, w, lx, 1);
                losers.Add(s);
                // M&M's: Yellow applauds beside Red, in his window
                if (f.duoMate >= 0 && !winPorts.Contains(f.duoMate)) losers.Add(Make(f.duoMate, w, lx - 13, 1));
            }
            if (winners.Count > 0) MakeWinnerCamera();
            foreach (var s in losers)
            {
                if (w.fighters[s.port].duoSecond) continue; // (in her leader's window)
                float h = (float)s.def.height;
                loserTex[s.port] = cardTex[s.port] = MakeCamera("Results P" + (s.port + 1), main, new Vector3((float)s.fake.x, h * 0.55f, 0), h * 1.25f, CardPx, CardPx);
            }
            // the winners' cards: each filmed where they stand on the stage, the stage itself left out
            foreach (var s in winners)
            {
                if (w.fighters[s.port].duoSecond || cardTex.ContainsKey(s.port)) continue;
                float h = (float)s.def.height;
                cardTex[s.port] = MakeCamera("Results card P" + (s.port + 1), main, new Vector3((float)s.fake.x, (float)s.fake.y + h * 0.55f, 0), h * 1.3f, CardPx, CardPx);
                HideTheRest(s);
            }
        }

        // A card shows one player: teammates and guests stand close by on the podium, so its camera leaves them out.
        void HideTheRest(Shot mine)
        {
            var roots = new List<GameObject>();
            foreach (var s in winners)
            {
                if (s == mine || (mine.seq != null && s.seq == mine.seq)) continue; // (a partner in the same victory stays)
                if (s.seq != null) s.seq.AddRoots(roots); else roots.Add(s.view.root);
            }
            foreach (var s in guests) roots.Add(s.view.root);
            if (roots.Count == 0) return;
            foreach (var (cam, tex) in cams)
                if (tex == cardTex[mine.port]) cam.gameObject.AddComponent<LeaveOut>().roots = roots;
        }

        int AltOf(int port, SimWorld w) =>
            alts != null && port < alts.Length && GameData.Character(w.fighters[port].baseChar ?? w.fighters[port].charId).id == w.fighters[port].charId ? alts[port] : 0;

        // The victory set, sized to the tallest winner, turned to face the camera (GlbLoader mirrors x, so the source's
        // front, its -y in Blender, would face away), its podiums' standing points kept (the handoff's anchors).
        void LoadSet(float tallest)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "models", "stages", "victory.glb");
            if (!System.IO.File.Exists(path)) return;
            if (setAsset == null) setAsset = LoadPainted(path);
            if (setAsset == null) return;
            setScale = tallest * SetPerHeight;
            victorySet = setAsset.Instantiate(root.transform);
            victorySet.name = "Victory set";
            // (the anchors stand 1 unit in front of the arch: brought to the fighters' plane, z 0)
            victorySet.transform.localPosition = new Vector3(0, 0, setScale);
            victorySet.transform.localRotation = Quaternion.Euler(0, 180, 0);
            victorySet.transform.localScale = Vector3.one * setScale;
            foreach (var t in victorySet.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = StageLayer;
            podiums[0] = new Vector2(0, 3.40f * setScale);              // gold, the middle
            podiums[1] = new Vector2(-4.1f * setScale, 2.85f * setScale); // silver, left
            podiums[2] = new Vector2(4.1f * setScale, 2.28f * setScale);  // bronze, right
        }

        static GlbAsset LoadPainted(string path)
        {
            var asset = GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
            if (asset == null) return null;
            foreach (var r in asset.template.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null) { BrawlCircuit.Render.Looks.Apply(m, "painted"); m.SetFloat("_Outline", 0); }
            return asset;
        }

        // The trophy on the gold podium beside the winner, a little behind them.
        void MakeTrophy(Shot by)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "models", "props", "trophy.glb");
            if (!System.IO.File.Exists(path)) return;
            if (trophyAsset == null) trophyAsset = LoadPainted(path);
            if (trophyAsset == null) return;
            float h = (float)by.def.height, k = h * 0.15f; // (3 units tall: 0.45 of the winner's height)
            trophy = trophyAsset.Instantiate(root.transform);
            trophy.name = "Trophy";
            trophy.transform.localScale = Vector3.one * k;
            trophy.transform.localRotation = Quaternion.Euler(0, 180, 0);
            trophy.transform.localPosition = new Vector3((float)by.fake.x + h * 0.55f, (float)by.fake.y, setScale * 1.2f);
            foreach (var t in trophy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = StageLayer;
        }

        // Each fighter on a podium stood on its top: the model is grounded on its bind pose, and the pose it stands in puts
        // its feet a little higher, so once posed its lowest point is measured and it's lowered onto the podium.
        void GroundOnPodiums()
        {
            void One(Shot s)
            {
                if (s?.view?.root == null) return;
                float low = PedestalStage.LowestPoint(s.view.root, root.transform);
                float off = low - (float)s.fake.y, h = (float)s.def.height;
                if (low == float.MaxValue || Mathf.Abs(off) > h * 0.3f) return;
                s.fake.y -= off;
            }
            foreach (var s in winners) if (s.seq == null) One(s);
            foreach (var s in guests) One(s);
        }

        // The winners' cards, once their victory has settled: back far enough to take in the trophy they hold up.
        int held;
        void FrameWinnerCards()
        {
            foreach (var s in winners)
            {
                if (s.seq == null || !cardTex.TryGetValue(s.port, out var rt)) continue;
                float h = (float)s.def.height, y = (float)s.fake.y, top = Mathf.Max(h, s.seq.PropsTop(root.transform) - y), span = Mathf.Max(h * 1.35f, top + h * 0.2f);
                foreach (var (cam, tex) in cams)
                {
                    if (tex != rt) continue;
                    float d = span * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    cam.transform.position = root.transform.TransformPoint(new Vector3((float)s.fake.x, y + span * 0.5f - h * 0.1f, 0)) - cam.transform.forward * d;
                    cam.nearClipPlane = Mathf.Max(0.3f, d * 0.3f);
                    cam.farClipPlane = d * 2.5f;
                }
            }
        }

        Shot Make(int port, SimWorld w, float x, int facing, float y = 0)
        {
            var src = w.fighters[port];
            var def = GameData.Character(src.baseChar ?? src.charId);
            var fake = new Fighter(port, def, new SpawnPoint { x = x, y = y, facing = facing }, 1, false)
            {
                grounded = true, duoSecond = src.duoSecond, player = src.player, // (an M&M's partner: drawn as herself)
                endoStage = def.id == src.charId ? src.endoStage : 0,          // (Iron Man's armour as the match left it)
            };
            var view = new FighterView(root.transform, fake, def, AltOf(port, w)) { puppet = true };
            return new Shot { port = port, fake = fake, view = view, def = def };
        }

        // The winners' camera: the whole screen, on the victory stage, moved each frame by the leader's sequence.
        void MakeWinnerCamera()
        {
            int sh = Mathf.Clamp(UnityEngine.Screen.height, 360, 1080), sw = Mathf.Max(1, Mathf.RoundToInt(sh * (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height)));
            var go = new GameObject("Results winners");
            go.transform.SetParent(root.transform, false);
            winCam = go.AddComponent<Camera>();
            winCam.allowHDR = false; // (its see-through background: the HDR format, R11G11B10, holds no alpha)
            winCam.clearFlags = CameraClearFlags.SolidColor;
            winCam.backgroundColor = new Color(0.02f, 0.05f, 0.15f, 1);
            winCam.fieldOfView = Fov;
            winnerTex = new RenderTexture(sw, sh, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Results winners" };
            winCam.targetTexture = winnerTex;
            cams.Add((winCam, winnerTex));
            BuildVictoryStage(go.transform);
            PlaceCamera(0);
        }

        // A camera filming `centre` (in the stage root's space) `span` tall, into a texture of its own.
        RenderTexture MakeCamera(string name, Camera main, Vector3 centre, float span, int w, int h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var cam = go.AddComponent<Camera>();
            cam.allowHDR = false; // (its see-through background: the HDR format, R11G11B10, holds no alpha)
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.fieldOfView = Fov;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = name };
            cam.targetTexture = rt;
            float d = span * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var world = root.transform.TransformPoint(centre);
            go.transform.rotation = main.transform.rotation;
            go.transform.position = world - main.transform.forward * d;
            cam.nearClipPlane = Mathf.Max(0.3f, d * 0.3f);
            cam.farClipPlane = d * 2.5f;
            cam.cullingMask = ~(1 << StageLayer);
            cams.Add((cam, rt));
            return rt;
        }

        // The victory stage (Smash 4's): the grid floor, a big flat plane at the fighters' feet stretching off to the horizon,
        // and the sunset, a quad riding with the winners' camera out by its far plane (VictoryGrid / VictorySky shaders; plain
        // colours if they're missing). Only the winners' camera sees them.
        void BuildVictoryStage(Transform camT)
        {
            var gs = Shader.Find("BrawlCircuit/VictoryGrid");
            var ss = Shader.Find("BrawlCircuit/VictorySky");
            float H = Mathf.Max(1, maxH);
            var accent = Victory?.accent ?? new Color(0.2f, 0.75f, 1f);
            if (HasSet)
            {
                // (the arena set has no sky of its own: the camera clears to clear, the results background drawn under it)
                if (winCam != null)
                {
                    winCam.backgroundColor = new Color(0, 0, 0, 0);
                    winCam.cullingMask = ~0;
                }
                return;
            }
            if (gs != null)
            {
                gridMat = new Material(gs);
                gridMat.SetFloat("_Cell", H * 0.62f);
                gridMat.SetVector("_Center", new Vector4(root.transform.position.x, root.transform.position.y, root.transform.position.z, H * 1.6f + span * 0.5f));
                gridMat.SetColor("_Accent", accent);
                gridMat.SetVectorArray("_Shadows", shadowSpots);
                var q = Mats.Primitive(PrimitiveType.Quad, root.transform, gridMat);
                q.name = "Victory grid floor";
                q.layer = StageLayer;
                floor = q.transform;
                floor.localPosition = Vector3.zero;
                floor.localRotation = Quaternion.Euler(90, 0, 0); // (flat, facing up)
                floor.localScale = new Vector3(H * 160, H * 160, 1);
            }
            if (ss != null)
            {
                skyMat = new Material(ss);
                skyMat.SetColor("_Accent", accent);
                var q = Mats.Primitive(PrimitiveType.Quad, camT, skyMat);
                q.name = "Victory sunset";
                q.layer = StageLayer;
                sky = q.transform;
            }
            if (winCam != null)
            {
                winCam.backgroundColor = new Color(1.00f, 0.78f, 0.70f); // (the haze: what shows past both, if anything)
                winCam.cullingMask = ~0;
            }
        }

        // The winners' shot now: the leader's sequence's camera (dist: x the distance that fits them full length with room; x, y:
        // the point looked at, in heights; pitch, yaw: degrees; u: where they stand across the screen), a bump for a heavy
        // impact. Without a sequence: a still full-length shot.
        void PlaceCamera(float time)
        {
            if (winCam == null) return;
            var seq = leader?.seq;
            float H = Mathf.Max(1, maxH);
            float C(string k, float fb) => seq != null ? seq.Cam(k, SeqTime, fb) : fb;
            float aspect = winnerTex.width / (float)winnerTex.height, tanH = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float tall = Mathf.Max(H / 0.72f, (span + H) / Mathf.Max(0.5f, aspect * 0.45f));
            float lift = 0, uSet = -1;
            if (HasSet)
            {
                // the three podiums and the winner on top, the arch behind: from the floor to above the winner's head
                float top = podiums[0].y + H * 1.25f, wide = 12.8f * setScale;
                tall = Mathf.Max(top * 1.2f, wide / Mathf.Max(0.5f, aspect) * 1.15f);
                lift = tall * 0.5f - C("y", 0.55f) * H;
                uSet = 0.54f;
            }
            float dist = tall * 0.5f / tanH * C("dist", 1);
            var rot = Quaternion.Euler(C("pitch", 4), C("yaw", 0), 0);
            var target = root.transform.TransformPoint(new Vector3(C("x", 0) * H, C("y", 0.55f) * H + lift, 0));
            float u = uSet >= 0 ? uSet : C("u", span > 0 ? 0.6f : 0.64f), halfW = dist * tanH * aspect;
            var pos = target - rot * Vector3.forward * dist - rot * Vector3.right * (u - 0.5f) * 2 * halfW;
            float shake = seq != null ? seq.Shake(SeqTime) : 0;
            if (shake > 0)
                pos += rot * new Vector3(Mathf.PerlinNoise(time * 30, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time * 30) - 0.5f, 0) * 2 * shake * H * 0.04f;
            winCam.transform.SetPositionAndRotation(pos, rot);
            winCam.nearClipPlane = Mathf.Max(0.3f, dist * 0.15f);
            winCam.farClipPlane = Mathf.Max(dist * 8, H * 60);
            if (sky != null)
            {
                // (filling the view out by the far plane; its colour comes from the direction, so it can't show an edge)
                float z = winCam.farClipPlane * 0.92f, bh = 2 * z * tanH * 1.08f;
                sky.localPosition = new Vector3(0, 0, z);
                sky.localRotation = Quaternion.identity;
                sky.localScale = new Vector3(bh * aspect * 1.08f, bh, 1);
            }
            if (gridMat != null)
            {
                float far = winCam.farClipPlane;
                gridMat.SetVector("_Fog", new Vector4(far * 0.28f, far * 0.85f, 0, 0)); // (into the haze before the far plane)
            }
        }

        // The victory stage each frame: the sky's drift, the flare as "<NAME> WINS!" lands, a shadow under each winner (the
        // shadow fading as they leave the floor). Still with Reduced Motion.
        void UpdateVictoryStage()
        {
            float flare = WinsShown && !reducedMotion ? Mathf.Exp(-Mathf.Max(0, SeqTime - WinsAt) / 0.6f) : 0;
            float time = reducedMotion ? 30 : Mathf.Repeat(Time.unscaledTime, 3600);
            if (skyMat != null)
            {
                skyMat.SetFloat("_T", time);
                skyMat.SetFloat("_Flare", flare);
            }
            if (gridMat == null) return;
            gridMat.SetFloat("_Flare", flare);
            int k = 0;
            foreach (var s in winners)
            {
                if (k >= shadowSpots.Length || s.view == null || s.view.root == null || !s.view.root.activeInHierarchy) continue;
                var p = s.view.root.transform.position;
                float hgt = (float)s.def.height, up = p.y - root.transform.position.y;
                float fade = Mathf.Clamp01(1 - up / (hgt * 1.5f));
                shadowSpots[k++] = new Vector4(p.x, root.transform.position.y, p.z, hgt * 0.32f * Mathf.Max(0.05f, fade));
            }
            for (; k < shadowSpots.Length; k++) shadowSpots[k] = Vector4.zero;
            gridMat.SetVectorArray("_Shadows", shadowSpots);
        }

        // Straight to the final pose (A during the cinematic): the sequences jump to their end, the effects on the way go.
        public void Skip()
        {
            foreach (var s in winners) if (s.seq != null && s.seq.def != null) s.seq.Skip();
            fx.Clear();
        }

        // How a fighter claps for the winner: their own clap, else the shared one.
        static string ClapOf(FighterView v) => v.StateClip("clap") is string own && v.HasClip(own) ? own : v.HasClip("Brawl_Applause") ? "Brawl_Applause" : v.HasClip("Brawl_Clap") ? "Brawl_Clap" : null;

        public void Update(float time, float dt)
        {
            if (t0 < 0) t0 = time;
            SeqTime = time - t0;
            float t = SeqTime, dtFrames = Mathf.Min(4, dt * 60);
            var updated = new HashSet<VictorySequence>();
            foreach (var s in winners)
                if (s.seq != null && updated.Add(s.seq)) s.seq.Update(t, time, dt);
            // winners without a sequence: their victory move (their up taunt, else a cheer), a moment standing, again
            var lm = leader != null && leader.seq == null ? leader.def.Move(leader.victory ?? "tauntUp") : null;
            float period = (lm != null ? lm.total / 60f : 2.2f) + 2.4f, lt = Mathf.Repeat(t - 0.35f, period);
            foreach (var s in winners)
            {
                if (s.seq != null) continue;
                var m = s.def.Move(s.victory ?? "tauntUp");
                var f = s.fake;
                if (m != null && t > 0.35f && lt * 60 < m.total)
                {
                    float fr = lt * 60;
                    if (f.state != FState.ATTACK) f.EnterState(FState.ATTACK, s.victory ?? "tauntUp");
                    f.stateFrame = 1 + (int)fr;
                    s.view.showClip = null;
                    s.view.Update(f, fr - (int)fr, time, dtFrames);
                }
                else
                {
                    if (f.state != FState.IDLE) f.EnterState(FState.IDLE);
                    s.view.showClip = m == null && s.view.HasClip("Cheer") ? "Cheer" : null;
                    s.view.showClipTime = t;
                    s.view.Update(f, 1, time, dtFrames);
                }
                // turned mostly to the camera, toward the losers (on the podium, with guests either side: to the camera)
                s.view.root.transform.localRotation = Quaternion.Euler(0, ModelLibrary.ShowYaw(s.def, HasSet && guests.Count > 1 ? 90 : 112), 0);
            }
            // the guests on the other podiums applaud, turned toward the winner
            for (int i = 0; i < guests.Count; i++)
            {
                var s = guests[i];
                s.view.showClip = ClapOf(s.view);
                s.view.showClipTime = t + 0.21f + i * 0.13f;
                s.view.Update(s.fake, 1, time, dtFrames);
                s.view.root.transform.localRotation = Quaternion.Euler(0, ModelLibrary.ShowYaw(s.def, s.fake.x < 0 ? 112 : 68), 0);
            }
            if (HasSet && ++settle == 12) GroundOnPodiums();
            if (Holding && ++held == 3) FrameWinnerCards();
            fx.Update(dtFrames);
            PlaceCamera(time);
            UpdateVictoryStage();
            // the losers applaud (a little out of step with each other)
            for (int i = 0; i < losers.Count; i++)
            {
                var s = losers[i];
                s.view.showClip = ClapOf(s.view);
                s.view.showClipTime = t + i * 0.13f;
                s.view.Update(s.fake, 1, time, dtFrames);
                s.view.root.transform.localRotation = Quaternion.Euler(0, ModelLibrary.ShowYaw(s.def, 72), 0); // to the camera, toward the winner
            }
        }

        // Everything goes with the screen: the sequences' props and extra actors, every effect, the sounds still playing.
        public void Destroy()
        {
            var done = new HashSet<VictorySequence>();
            foreach (var s in winners) if (s.seq != null && done.Add(s.seq)) s.seq.Destroy();
            foreach (var s in winners) s.view.Destroy();
            foreach (var s in losers) s.view.Destroy();
            foreach (var s in guests) s.view.Destroy();
            fx.Clear();
            if (audio != null) audio.Stop();
            foreach (var (cam, rt) in cams)
            {
                if (cam != null) UnityEngine.Object.Destroy(cam.gameObject);
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            }
            if (skyMat != null) UnityEngine.Object.Destroy(skyMat);
            if (gridMat != null) UnityEngine.Object.Destroy(gridMat);
            UnityEngine.Object.Destroy(root);
        }
    }
}
