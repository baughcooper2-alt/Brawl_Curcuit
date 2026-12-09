// A living stage (stage JSON "living": the Hidden Leaf Village, the Valley of the End): built in 3D around the owner's
// painting of it, Smash style, instead of a flat backdrop behind a deck.
//
//   * The painting, grown out to everything the camera can see (tools/backdrops/living_stages.py), stands far back on
//     a plane (z = "plane"), cut into layers by how far away its parts are ("layers": the Hidden Leaf's sky and the
//     village through the gate behind its wall, its trees in front; the Valley's statues and side cliffs in front of its
//     falls), each at its own depth and scaled about the reference eye ("eye", a typical camera), so from there
//     everything lines up exactly as painted and from anywhere else they slide past each other like the real distances.
//   * The ground or water in front of it is a real surface ("ground" / "water") wearing the painting the same way
//     (StageGround.shader), carried on with a texture of its own past it. The Hidden Leaf's courtyard ends at the lip of
//     a sand pit the stage stands in; the Valley's river runs under everything.
//   * The platform the fighters stand on is a 3D model built from its painting (tools/props/build_stage_platforms.py).
//   * It's alive: the wind gusts (leaves and branches in the painting sway with it, drawn by its effects mask; anime
//     wind lines streak past in the gusts; leaves blow through; dust drifts over the ground), falling water pours, the
//     river ripples and glints and foams round the pillar's foot, mist rolls off the falls, birds cross the sky, clouds
//     drift, and a fighter who falls into the water makes a splash. LivingStage.Gaara.cs: the Hidden Leaf's opening
//     (Gaara raises the sand mesa).
// Presentation only: the sim's stage is the same plain solid as ever.
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class LivingStage
    {
        readonly Transform root;
        readonly object cfg;
        readonly StageDef stage;
        readonly Vector3 eye;
        readonly float planeZ;
        readonly Rect rect;
        readonly List<Material> windMats = new List<Material>(); // everything that sways / ripples with the wind
        readonly List<Material> platformMats = new List<Material>();
        GameObject platform;
        readonly SpriteBatch skyFx, midFx, nearFx; // drawn among the layers: clouds / birds and mist / everything nearer
        readonly float baseWind;
        float wind = 0.6f, windT, gustPrev, lastTime = -1;
        readonly Color leafA, leafB, dust;
        readonly bool hasLeaves, hasDust;
        float waterY = float.NaN, groundY = float.NaN, groundZ0; // (set as the ground / water are built)
        readonly List<Vector4> mists = new List<Vector4>(); // waterfall feet: x, y, z, width
        readonly int birds, clouds;
        float leafAcc, dustAcc, mistAcc, lapAcc, trickleAcc, birdT = 3, lineT = 1;
        readonly System.Random rng = new System.Random(5);
        float[] lastY = new float[0];

        static Texture2D noise;
        public static Texture2D Noise => noise != null ? noise : (noise = MakeNoise(128, 16, 7));

        public LivingStage(Transform parent, StageDef stage)
        {
            this.stage = stage;
            cfg = stage.living;
            root = new GameObject("Living stage").transform;
            root.SetParent(parent, false);
            // living.scale: the whole painted stage (layers, model, cameos, effects) shrunk about its origin, its sim data
            // (solids, blast zones, spawns, camera) scaled by the same in the stage JSON: a smaller map, the fighters bigger in
            // it (the LEGO Cantina, Perry's Lair, Titans Tower: Inside)
            float stageScale = (float)Json.Num(cfg, "scale", 1);
            if (stageScale > 0 && stageScale != 1) root.localScale = Vector3.one * stageScale;
            var e = Json.Arr(cfg, "eye");
            eye = e != null ? new Vector3((float)(double)e[0], (float)(double)e[1], (float)(double)e[2]) : new Vector3(0, 51.6f, -230);
            planeZ = (float)Json.Num(cfg, "plane", 500);
            var r = Json.Arr(cfg, "rect");
            rect = Rect.MinMaxRect((float)(double)r[0], (float)(double)r[1], (float)(double)r[2], (float)(double)r[3]);
            baseWind = (float)Json.Num(cfg, "wind", 0.6);

            var fxTex = LoadTex(Json.Str(cfg, "fx"), true, TextureWrapMode.Clamp);
            // the layers, furthest first: the furthest opaque, the rest cut out and drawn back to front, each scaled about
            // the eye so from there they line up with the painting (the one on the plane wears the ground too)
            var layers = new List<object>(Json.Arr(cfg, "layers") ?? new List<object>());
            layers.Sort((a, b) => Json.Num(b, "z").CompareTo(Json.Num(a, "z")));
            Texture2D onPlane = null;
            int planeRank = 0;
            for (int i = 0; i < layers.Count; i++)
            {
                var tex = LoadTex(Json.Str(layers[i], "file"), false, TextureWrapMode.Clamp);
                if (tex == null) continue;
                float z = (float)Json.Num(layers[i], "z", planeZ), k = (z - eye.z) / (planeZ - eye.z);
                var m = CanvasMat(tex, fxTex, i > 0, 2900 + 10 * i);
                // (a layer may have a rect of its own: Titans Tower's T, kept whole)
                var lr = Json.Arr(layers[i], "rect");
                var layerRect = lr == null ? rect : Rect.MinMaxRect((float)(double)lr[0], (float)(double)lr[1], (float)(double)lr[2], (float)(double)lr[3]);
                var q = Mats.Primitive(PrimitiveType.Quad, root, m);
                q.name = "Layer " + Json.Str(layers[i], "file");
                q.transform.localPosition = new Vector3(eye.x + (layerRect.center.x - eye.x) * k, eye.y + (layerRect.center.y - eye.y) * k, z);
                q.transform.localScale = new Vector3(layerRect.width * k, layerRect.height * k, 1);
                Quiet(q);
                if (Mathf.Abs(z - planeZ) < 1) { onPlane = tex; planeRank = i; }
                if (i == 0) farZ = z;
            }
            var far = onPlane;
            BuildGround(far);
            BuildPlatform();

            leafA = Hex(Json.Str(cfg, "leaves"), new Color(0.35f, 0.62f, 0.2f));
            leafB = Color.Lerp(leafA, new Color(0.85f, 0.8f, 0.3f), 0.35f);
            hasLeaves = Json.Has(cfg, "leaves");
            dust = Hex(Json.Str(cfg, "dust"), new Color(0.85f, 0.72f, 0.48f));
            hasDust = Json.Has(cfg, "dust");
            birds = Json.Int(cfg, "birds", 0);
            clouds = Json.Int(cfg, "clouds", 0);
            foreach (var m in Json.Arr(cfg, "mist") ?? new List<object>())
            {
                var a = (List<object>)m;
                mists.Add(new Vector4((float)(double)a[0], (float)(double)a[1], (float)(double)a[2], (float)(double)a[3]));
            }
            skyFx = new SpriteBatch(root, 2905);                    // (just in front of the furthest layer: clouds)
            midFx = new SpriteBatch(root, 2905 + 10 * planeRank);   // (just in front of the painting's plane: birds, mist)
            nearFx = new SpriteBatch(root, 3010);                   // (in front of every layer)
            for (int i = 0; i < clouds; i++) SpawnCloud(true);
            StageCameos.Spawn(root, Json.Arr(cfg, "cameos")); // (flipbook cameos placed by the stage's data: Kakashi, Sasuke, the penguins...)
        }

        float farZ;
        float openingGust; // seconds left of an opening gust's petal flurry (the Peach Tree Summit)

        Material CanvasMat(Texture2D tex, Texture2D fx, bool cutout, int queue)
        {
            var m = new Material(Shader.Find("BrawlCircuit/StageCanvas")) { mainTexture = tex };
            if (fx != null) m.SetTexture("_FxTex", fx);
            m.SetTexture("_NoiseTex", Noise);
            if (cutout)
            {
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.renderQueue = queue;
            }
            windMats.Add(m);
            return m;
        }

        // The courtyard (ground) or the river (water) in front of the painting, and the Hidden Leaf's sand pit.
        void BuildGround(Texture2D far)
        {
            var shader = Shader.Find("BrawlCircuit/StageGround");
            if (shader == null) return;
            Material Mat(int mode)
            {
                var m = new Material(shader) { mainTexture = far };
                m.SetTexture("_NoiseTex", Noise);
                m.SetVector("_Eye", eye);
                m.SetFloat("_PlaneZ", planeZ);
                m.SetVector("_Rect", new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
                m.SetFloat("_Mode", mode);
                windMats.Add(m);
                return m;
            }
            void Plane(Material m, Vector3 centre, Vector2 size, bool flat, string name)
            {
                var q = Mats.Primitive(PrimitiveType.Quad, root, m);
                q.name = name;
                q.transform.localPosition = centre;
                if (flat) q.transform.localRotation = Quaternion.Euler(90, 0, 0);
                q.transform.localScale = new Vector3(size.x, size.y, 1);
                var rr = q.GetComponent<Renderer>();
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = true;
            }
            var g = Json.Obj(cfg, "ground");
            if (g != null)
            {
                float y = (float)Json.Num(g, "y", -120), z0 = (float)Json.Num(g, "z0", 60), pit = (float)Json.Num(g, "pit", -560);
                groundY = y;
                groundZ0 = z0;
                Color a = Hex(Json.Str(g, "tileA"), new Color(0.78f, 0.6f, 0.38f)), b = Hex(Json.Str(g, "tileB"), new Color(0.62f, 0.45f, 0.27f));
                var tile = MakeTile(256, a, b, 11);
                var ground = Mat(0);
                ground.SetTexture("_TileTex", tile);
                ground.SetFloat("_TileScale", (float)Json.Num(g, "tileScale", 140));
                float zFar = planeZ + 2;
                // the courtyard up to the pit's ragged lip, and the pit's sandy back wall below it, sloping away down
                var xs = new List<float>();
                for (float x = -3000; x <= 3000; x += 25) xs.Add(x);
                var gv = new List<Vector3>();
                var wv = new List<Vector3>();
                foreach (float x in xs)
                {
                    float lip = Lip(x);
                    gv.Add(new Vector3(x, y, lip)); gv.Add(new Vector3(x, y, zFar));
                    wv.Add(new Vector3(x, y, lip)); wv.Add(new Vector3(x, y - 26, lip + 5 + 3 * Mathf.Sin(x * 0.07f)));
                    wv.Add(new Vector3(x, pit, lip + 40));
                }
                MeshObject("Ground", ground, gv, xs.Count, 2);
                var pitTile = MakeTile(256, Hex(Json.Str(g, "pitA"), a * 0.9f), Hex(Json.Str(g, "pitB"), b * 0.8f), 12);
                var wall = Mat(1);
                wall.SetTexture("_TileTex", pitTile);
                wall.SetFloat("_TileScale", 160);
                wall.SetVector("_Dark", new Vector4(pit, y, 0, 0));
                wall.SetVector("_Rect", new Vector4(1e6f, 1e6f, 2e6f, 2e6f)); // (the painting isn't on the wall)
                MeshObject("Pit wall", wall, wv, xs.Count, 3);
                var floor = Mat(0);
                floor.SetTexture("_TileTex", pitTile);
                floor.SetFloat("_TileScale", 160);
                floor.SetColor("_TileTint", new Color(0.3f, 0.26f, 0.22f));
                floor.SetVector("_Rect", new Vector4(1e6f, 1e6f, 2e6f, 2e6f));
                Plane(floor, new Vector3(0, pit, (z0 - 2400) / 2), new Vector2(6000, z0 + 2400), true, "Pit floor");
            }
            var w = Json.Obj(cfg, "water");
            if (w != null)
            {
                waterY = (float)Json.Num(w, "y", -220);
                var water = Mat(2);
                water.SetColor("_Deep", Hex(Json.Str(w, "deep"), new Color(0.05f, 0.3f, 0.38f)));
                var f = Json.Arr(w, "foam");
                if (f != null) water.SetVector("_Foam", new Vector4((float)(double)f[0], (float)(double)f[1], (float)(double)f[2], (float)(double)f[3]));
                float zFar = planeZ + 2, zNear = -2600;
                Plane(water, new Vector3(0, waterY, (zNear + zFar) / 2), new Vector2(7000, zFar - zNear), true, "Water");
            }
        }

        // The pit's lip: where the courtyard ends, wandering back and forth a little (z for each x).
        float Lip(float x) => groundZ0 + 12 * Mathf.Sin(x * 0.011f + 0.7f) + 7 * Mathf.Sin(x * 0.037f + 2.1f) + 3.5f * Mathf.Sin(x * 0.093f);

        // A strip of quads from columns of `rows` vertices each (column-major), drawn with m, taking fighters' shadows.
        void MeshObject(string name, Material m, List<Vector3> v, int cols, int rows)
        {
            var tris = new List<int>();
            for (int c = 0; c < cols - 1; c++)
                for (int r = 0; r < rows - 1; r++)
                {
                    int i = c * rows + r, j = (c + 1) * rows + r;
                    tris.Add(i); tris.Add(i + 1); tris.Add(j + 1);
                    tris.Add(i); tris.Add(j + 1); tris.Add(j);
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rr = go.AddComponent<MeshRenderer>();
            rr.sharedMaterial = m;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rr.receiveShadows = true;
        }

        readonly List<Mesh> meshes = new List<Mesh>();

        void BuildPlatform()
        {
            var p = Json.Obj(cfg, "platform");
            if (p == null) return;
            string path = Path.Combine(Application.streamingAssetsPath, "models", "stages", Json.Str(p, "model") + ".glb");
            if (!File.Exists(path)) return;
            var shader = Shader.Find("BrawlCircuit/StageArt");
            if (shader == null) return;
            float bottom = (float)Json.Num(p, "bottom", -400);
            if (!platformAssets.TryGetValue(path, out var asset))
                platformAssets[path] = asset = GlbLoader.Load(path, (tex, col) => new Material(shader) { mainTexture = tex, color = col });
            platform = asset.Instantiate(root);
            platform.name = "Platform";
            // a model with a Battlefield form of its own ("bfdeck" / "bfdeck_base": the living Security Office's): that
            // floor alone in the Battlefield form (the room's deck, walls and vents gone), else it's left out
            Transform bfDeck = null;
            foreach (var t in platform.GetComponentsInChildren<Transform>(true)) if (t.name == "bfdeck") bfDeck = t;
            if (bfDeck != null)
                foreach (var t in platform.GetComponentsInChildren<Transform>(true))
                {
                    if (t == platform.transform || t.parent != bfDeck.parent) continue;
                    bool bfPiece = t.name.StartsWith("bfdeck");
                    t.gameObject.SetActive(stage.battlefieldForm ? bfPiece : !bfPiece);
                }
            foreach (var rr in platform.GetComponentsInChildren<Renderer>())
            {
                var mats = rr.materials;
                foreach (var m in mats)
                {
                    m.SetTexture("_NoiseTex", Noise);
                    m.SetVector("_Span", new Vector4(bottom, 0, 0, 0));
                    bool face = m.name.StartsWith("face");
                    m.SetFloat("_Cutoff", face ? 0.5f : 0);
                    if (face && m.mainTexture != null) m.mainTexture.wrapMode = TextureWrapMode.Clamp;
                    platformMats.Add(m);
                }
                rr.materials = mats;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                rr.receiveShadows = true;
            }
        }

        static readonly Dictionary<string, GlbAsset> platformAssets = new Dictionary<string, GlbAsset>();

        static void Quiet(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // --- Every frame --------------------------------------------------------------------------------------------
        public void Update(float time, Camera cam, SimWorld world)
        {
            float dt = lastTime < 0 ? 0 : Mathf.Clamp(time - lastTime, 0, 0.1f);
            lastTime = time;
            // the wind: a steady breeze that gusts now and then
            windT += dt;
            float gust = Mathf.Clamp01((Mathf.PerlinNoise(windT * 0.21f, 0.37f) - 0.35f) * 2.2f);
            wind = baseWind * (0.55f + 0.75f * gust);
            if (baseWind > 0 && gust > 0.62f && gustPrev <= 0.62f) play?.Invoke("stage/wind_gust", 0.3f + 0.25f * baseWind);
            gustPrev = gust;
            Ambience();
            foreach (var m in windMats) m.SetFloat("_Wind", wind);
            var windVel = new Vector3(18 + 70 * wind, 0, 0); // units a second

            if (cam != null)
            {
                // leaves blowing through (in from the upwind side and from above), dust drifting along the courtyard
                if (hasLeaves)
                {
                    leafAcc += dt * (1.2f + 4f * gust);
                    // an opening gust (the Peach Tree Summit's): a flurry of petals off the tree for its first seconds
                    if (openingGust > 0) { leafAcc += dt * 11 * Mathf.Sin(Mathf.PI * (1 - openingGust / 3.2f)); openingGust -= dt; }
                    while (leafAcc >= 1) { leafAcc -= 1; SpawnLeaf(cam); }
                }
                if (hasDust && !float.IsNaN(groundY))
                {
                    dustAcc += dt * (0.8f + 3f * gust);
                    while (dustAcc >= 1) { dustAcc -= 1; SpawnDust(); }
                }
                // sand trickling over the pit's lip
                if (!float.IsNaN(groundY))
                {
                    trickleAcc += dt * 2.5f;
                    while (trickleAcc >= 1) { trickleAcc -= 1; SpawnTrickle(cam); }
                }
                // wind lines in the gusts
                lineT -= dt * (0.4f + 1.6f * gust);
                if (baseWind > 0 && lineT <= 0) { lineT = 1 + (float)rng.NextDouble() * 1.5f; SpawnWindLine(cam, gust); }
                // mist rolling off the falls' feet
                if (mists.Count > 0)
                {
                    mistAcc += dt * 9;
                    while (mistAcc >= 1) { mistAcc -= 1; SpawnMist(mists[rng.Next(mists.Count)]); }
                }
                // the river lapping round the pillar's foot: little puffs of spray
                if (!float.IsNaN(waterY))
                {
                    lapAcc += dt * 3;
                    while (lapAcc >= 1) { lapAcc -= 1; SpawnLap(); }
                }
                birdT -= dt;
                if (birds > 0 && birdT <= 0) { birdT = 7 + (float)rng.NextDouble() * 9; SpawnFlock(); }
                if (clouds > 0 && rng.NextDouble() < dt * 0.05) SpawnCloud(false);
            }
            if (world != null) Splashes(world);
            skyFx.Step(dt, windVel);
            midFx.Step(dt, windVel);
            nearFx.Step(dt, windVel);
            if (cam != null)
            {
                skyFx.Build(cam);
                midFx.Build(cam);
                nearFx.Build(cam);
            }
        }

        // The part of the plane z = depth the camera sees (for spawning things in view).
        // (in the living stage's own units: its root may be scaled, living.scale)
        Rect ViewAt(Camera cam, float depth)
        {
            var p = root.InverseTransformPoint(cam.transform.position);
            float d = depth - p.z, halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), halfW = halfH * cam.aspect;
            var f = root.InverseTransformDirection(cam.transform.forward);
            float cy = p.y + f.y / Mathf.Max(f.z, 0.01f) * d, cx = p.x + f.x / Mathf.Max(f.z, 0.01f) * d;
            return new Rect(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
        }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void SpawnLeaf(Camera cam)
        {
            float z = R(-70, 220);
            var v = ViewAt(cam, z);
            bool fromSide = rng.NextDouble() < 0.6;
            var pos = fromSide ? new Vector3(v.xMin - 20, R(v.yMin, v.yMax + 40), z) : new Vector3(R(v.xMin - 60, v.xMax), v.yMax + 15, z);
            nearFx.Add(new SpriteBatch.P
            {
                pos = pos, vel = new Vector3(R(10, 40), R(-14, -4), 0), size = R(2.2f, 3.6f), life = R(5, 9), cell = rng.NextDouble() < 0.5 ? 1 : 2,
                col = Color.Lerp(leafA, leafB, (float)rng.NextDouble()), spin = R(-4, 4), flutter = R(5, 9), windK = R(0.6f, 1), gravity = -6,
                drag = 0.8f, wobble = R(6, 14),
            });
        }

        void SpawnDust()
        {
            float z = R(groundZ0 + 10, planeZ - 60);
            nearFx.Add(new SpriteBatch.P
            {
                pos = new Vector3(R(-900, 900), groundY + R(1, 14), z), vel = new Vector3(R(8, 30), R(1, 5), 0), size = R(10, 26), grow = 1.6f,
                life = R(3, 5), cell = 0, col = new Color(dust.r, dust.g, dust.b, R(0.12f, 0.22f)), windK = 0.7f, drag = 0.6f,
            });
        }

        void SpawnWindLine(Camera cam, float gust)
        {
            int n = 1 + (gust > 0.5f ? rng.Next(2) : 0);
            for (int i = 0; i < n; i++)
            {
                float z = R(-90, 160);
                var v = ViewAt(cam, z);
                nearFx.AddLine(new SpriteBatch.Line
                {
                    start = new Vector3(R(v.xMin - 40, v.center.x), R(v.yMin + v.height * 0.25f, v.yMax - v.height * 0.1f), z),
                    length = R(0.35f, 0.7f) * v.width, amp = R(4, 12) * v.height / 160, waves = R(0.8f, 1.8f), phase = R(0, 6.28f),
                    width = R(0.5f, 0.9f) * v.height / 160, life = R(1.1f, 1.6f), curl = rng.NextDouble() < 0.5 ? R(6, 12) * v.height / 160 : 0,
                    alpha = R(0.35f, 0.55f),
                });
            }
        }

        void SpawnTrickle(Camera cam)
        {
            var v = ViewAt(cam, groundZ0);
            float x = R(v.xMin, v.xMax), lip = Lip(x);
            for (int i = 0; i < 8; i++)
                nearFx.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x + R(-3, 3), groundY - R(0, 4), lip - 1), vel = new Vector3(R(-2, 2), R(-20, -5), -R(0, 4)), size = R(1, 1.8f),
                    life = R(1.5f, 2.5f), cell = 3, col = SandCol(), gravity = -90, drag = 0.2f,
                });
        }

        void SpawnLap()
        {
            var f = Json.Arr(Json.Obj(cfg, "water"), "foam");
            float hw = f != null ? (float)(double)f[2] : 210, hd = f != null ? (float)(double)f[3] : 48;
            float a = R(0, Mathf.PI * 2);
            nearFx.Add(new SpriteBatch.P
            {
                pos = new Vector3(Mathf.Cos(a) * hw * R(0.95f, 1.1f), waterY + R(1, 5), Mathf.Sin(a) * hd * R(0.95f, 1.1f)),
                vel = new Vector3(R(-6, 6), R(6, 16), 0), size = R(5, 10), grow = 1.4f, life = R(0.7f, 1.2f), cell = 0,
                col = new Color(1, 1, 1, R(0.3f, 0.5f)), drag = 1, windK = 0.2f,
            });
        }

        void SpawnMist(Vector4 m)
        {
            midFx.Add(new SpriteBatch.P
            {
                pos = new Vector3(m.x + R(-m.w, m.w) * 0.5f, m.y + R(-6, 10), m.z - R(0, 30)), vel = new Vector3(R(-12, 12), R(8, 22), R(-14, -4)),
                size = R(18, 34), grow = 1.8f, life = R(2.5f, 4), cell = 0, col = new Color(1, 1, 1, R(0.18f, 0.32f)), windK = 0.15f, drag = 0.4f,
            });
        }

        void SpawnFlock()
        {
            int n = 3 + rng.Next(4);
            bool right = rng.NextDouble() < 0.6;
            float z = planeZ - R(40, 120), y = R(rect.yMax * 0.35f, rect.yMax * 0.7f);
            float x0 = right ? rect.xMin * 0.8f : rect.xMax * 0.8f, speed = R(55, 80) * (right ? 1 : -1);
            for (int i = 0; i < n; i++)
                midFx.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x0 - Mathf.Sign(speed) * (i * R(14, 22)), y + (i % 2 == 0 ? 1 : -1) * i * R(4, 7), z + R(-10, 10)),
                    vel = new Vector3(speed, R(-2, 3), 0), size = R(4.5f, 6), life = 2 * (rect.width * 0.8f) / Mathf.Abs(speed),
                    cell = 5, flap = R(7, 10), col = new Color(0.16f, 0.18f, 0.22f, 0.9f), drag = 0, windK = 0, mirror = speed < 0,
                });
        }

        void SpawnCloud(bool anywhere)
        {
            float y = R(rect.yMax * 0.45f, rect.yMax * 0.95f), x = anywhere ? R(rect.xMin, rect.xMax) : rect.xMin - 60;
            float k = (farZ - 12 - eye.z) / (planeZ - eye.z); // (the sky's rect at its depth)
            skyFx.Add(new SpriteBatch.P
            {
                pos = new Vector3(eye.x + (x - eye.x) * k, eye.y + (y - eye.y) * k, farZ - 12), vel = new Vector3(R(5, 9) * k, 0, 0), size = R(60, 110) * k,
                life = (rect.width + 120) / 7f,
                cell = 8, col = new Color(1, 1, 1, R(0.22f, 0.38f)), drag = 0, windK = 0, stretch = R(1.6f, 2.4f), fade = 0.08f,
            });
        }

        // A fighter falling into the river: a splash (a crown of drops and a spreading ring).
        void Splashes(SimWorld world)
        {
            if (lastY.Length != world.fighters.Count) { lastY = new float[world.fighters.Count]; for (int i = 0; i < lastY.Length; i++) lastY[i] = (float)world.fighters[i].y; }
            for (int i = 0; i < world.fighters.Count; i++)
            {
                var f = world.fighters[i];
                float y = (float)f.y;
                if (!float.IsNaN(waterY) && lastY[i] > waterY && y <= waterY) Splash((float)f.x, (float)f.vy);
                lastY[i] = y;
            }
        }

        public void Splash(float x, float vy)
        {
            float k = Mathf.Clamp01(Mathf.Abs(vy) / 8f) * 0.6f + 0.4f;
            play?.Invoke("stage/splash", 0.35f + 0.4f * k);
            for (int i = 0; i < 26; i++)
            {
                float a = R(0, Mathf.PI * 2), s = R(10, 60) * k;
                nearFx.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x, waterY + 1, 0), vel = new Vector3(Mathf.Cos(a) * s, R(70, 170) * k, Mathf.Sin(a) * s * 0.6f), size = R(1.6f, 3.2f),
                    life = R(0.7f, 1.2f), cell = 4, col = new Color(0.85f, 0.95f, 1, 0.95f), gravity = -260, drag = 0.1f, windK = 0, killBelow = waterY,
                });
            }
            for (int i = 0; i < 2; i++)
                nearFx.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x, waterY + 0.6f, 0), size = 10 + i * 6, grow = 4 + i * 2, life = 1.1f + i * 0.4f, cell = 7, flat = true,
                    col = new Color(1, 1, 1, 0.7f), drag = 0, windK = 0,
                });
            for (int i = 0; i < 6; i++)
                nearFx.Add(new SpriteBatch.P
                {
                    pos = new Vector3(x + R(-10, 10), waterY + R(2, 10), R(-6, 6)), vel = new Vector3(R(-10, 10), R(10, 30), 0), size = R(10, 18), grow = 1.5f,
                    life = R(0.8f, 1.4f), cell = 0, col = new Color(1, 1, 1, 0.4f), drag = 0.5f, windK = 0.2f,
                });
        }

        // The meshes and materials made for this match (the GameObjects go with the stage's root).
        public void Release()
        {
            skyFx.Destroy();
            midFx.Destroy();
            nearFx.Destroy();
            foreach (var m in meshes) Object.Destroy(m);
            foreach (var m in windMats) Object.Destroy(m);
            foreach (var m in platformMats) Object.Destroy(m);
        }

        // --- Helpers ------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        // backdrops/<name>.png (or .jpg); masks (linear) keep their values as they are.
        public static Texture2D LoadTex(string name, bool linear, TextureWrapMode wrap)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string key = name + (linear ? "#l" : "");
            if (texCache.TryGetValue(key, out var t) && t != null) return t;
            string dir = Path.Combine(Application.streamingAssetsPath, "backdrops");
            string file = Path.Combine(dir, name + ".png");
            if (!File.Exists(file)) file = Path.Combine(dir, name + ".jpg");
            if (!File.Exists(file)) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            if (!t.LoadImage(File.ReadAllBytes(file))) return null;
            t.wrapMode = wrap;
            t.anisoLevel = 4;
            texCache[key] = t;
            return t;
        }

        static Color Hex(string s, Color fallback) => !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString("#" + s.TrimStart('#'), out var c) ? c : fallback;

        // Tileable value noise (r = g = b), cells per side `cells`.
        static Texture2D MakeNoise(int size, int cells, int seed)
        {
            var rnd = new System.Random(seed);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            float[] Layer(int c)
            {
                var g = new float[c * c];
                for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
                var o = new float[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x * c / (float)size, fy = y * c / (float)size;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = Mathf.SmoothStep(0, 1, fx - x0), ty = Mathf.SmoothStep(0, 1, fy - y0);
                        float a = g[(y0 % c) * c + x0 % c], b = g[(y0 % c) * c + (x0 + 1) % c];
                        float cc = g[((y0 + 1) % c) * c + x0 % c], d = g[((y0 + 1) % c) * c + (x0 + 1) % c];
                        o[y * size + x] = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(cc, d, tx), ty);
                    }
                return o;
            }
            var l1 = Layer(cells / 2); var l2 = Layer(cells); var l3 = Layer(cells * 2);
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt((l1[i] * 0.5f + l2[i] * 0.33f + l3[i] * 0.17f) * 255), 0, 255);
                px[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        // A plain tileable ground texture of its own: two colours mottled with noise, flecked.
        static Texture2D MakeTile(int size, Color a, Color b, int seed)
        {
            var n = MakeNoise(size, 8, seed).GetPixels32();
            var fine = MakeNoise(size, 32, seed + 1).GetPixels32();
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                float k = Mathf.Clamp01((n[i].r / 255f - 0.5f) * 1.8f + 0.5f), f = fine[i].r / 255f;
                var c = Color.Lerp(a, b, k) * (0.88f + 0.24f * f);
                c.a = 1;
                px[i] = c;
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
