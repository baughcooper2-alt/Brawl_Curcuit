// Stage visuals built from the sim's stage data (collision lives in the sim).
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class StageView
    {
        public readonly GameObject root;
        readonly Transform ringsRoot;
        Material backdropMat;
        Vector2 crowdBand; // texture v (0 = bottom): top, bottom
        float cheer, cheerTime, lastTime;

        // aspect: the camera's, to size the backdrop so it covers every framing.
        public StageView(Transform parent, StageDef stage, float aspect = 16f / 9f)
        {
            root = new GameObject("Stage " + stage.name);
            root.transform.SetParent(parent, false);
            // a living stage (the Hidden Leaf Village, the Valley of the End): 3D round its painting, wind and water
            if (stage.living != null) living = new LivingStage(root.transform, stage);
            // a scenery stage (the Jade Palace): a modelled set (its own platform) under a moving painted distance
            else if (stage.scenery != null) scenery = new SceneryStage(root.transform, stage);
            if (stage.glass != null && !stage.battlefieldForm) glass = new GlassWalls(root.transform, stage, scenery); // (Titans Tower: Inside's windows)
            lighting = new StageLighting(stage); // (the fighters lit by the stage: its rim, and a living stage's painted light)
            if (stage.look != null && scenery != null) reflection = new StageReflection(scenery); // (the stage mirrored in the fighters' metal)
            atmosphere = new StageAtmosphere(root.transform, stage); // (motes, weather, cloud shadows)
            const float depth = 34;
            var deck = Mats.Toon(Mats.Hex(stage.deck));
            // "tiles": the deck's top is covered in flat Lego tiles (smooth, no studs), the seams between them darker
            var tileMat = stage.style == "tiles" ? Mats.Toon(Mats.Hex(stage.deck)) : null;
            if (tileMat != null) deck = Mats.Toon(Mats.Hex(stage.deck) * 0.62f);
            var trim = Mats.Toon(Mats.Hex(stage.trim));
            trim.SetColor("_Emission", Mats.Hex(stage.trim) * 0.9f);
            var platMat = Mats.Toon(Mats.Hex(stage.platform));
            var under = Mats.Toon(stage.under >= 0 ? Mats.Hex(stage.under) : Mats.Hex(stage.deck) * 0.55f);

            // a painted floor (the Hidden Leaf courtyard, the Country Side island) in place of the built deck
            bool painted = living != null || (scenery != null && !scenery.KeepDeck) || (stage.deckArt != null && BuildDeckArt(stage));
            foreach (var s in stage.solids)
            {
                if (painted) break;
                if (s.stand) continue; // (the set's own model)
                float w = (float)(s.x2 - s.x1), h = (float)(s.y2 - s.y1), cx = (float)(s.x1 + s.x2) / 2;
                var top = Mats.Primitive(PrimitiveType.Cube, root.transform, deck);
                top.transform.localPosition = new Vector3(cx, (float)s.y2 - 2, 0);
                top.transform.localScale = new Vector3(w, 4, depth);
                if (stage.style == "rock") Rock(s, deck, under, depth);
                else
                {
                    var bottom = Mats.Primitive(PrimitiveType.Cylinder, root.transform, under);
                    bottom.transform.localPosition = new Vector3(cx, (float)s.y1 + (h - 4) / 2, 0);
                    bottom.transform.localScale = new Vector3(w * 0.8f, (h - 4) / 2, depth * 0.8f);
                }
                if (stage.style == "road") // a dashed yellow line down the middle of the road
                {
                    var paint = Mats.Toon(new Color(0.95f, 0.78f, 0.2f));
                    for (float dx = (float)s.x1 + 10; dx + 16 <= s.x2 - 6; dx += 32)
                    {
                        var dash = Mats.Primitive(PrimitiveType.Cube, root.transform, paint);
                        dash.transform.localPosition = new Vector3(dx + 8, (float)s.y2 + 0.05f, 0);
                        dash.transform.localScale = new Vector3(16, 0.2f, 1.6f);
                    }
                }
                var edge = Mats.Primitive(PrimitiveType.Cube, root.transform, trim);
                edge.transform.localPosition = new Vector3(cx, (float)s.y2 - 4, 0);
                edge.transform.localScale = new Vector3(w + 0.6f, 0.8f, depth + 0.6f);
                if (tileMat != null)
                    for (float tx = (float)s.x1; tx < s.x2 - 0.5f; tx += 24)
                        for (int row = 0; row < 2; row++)
                        {
                            float tw = Mathf.Min(24, (float)s.x2 - tx);
                            var tile = Mats.Primitive(PrimitiveType.Cube, root.transform, tileMat);
                            tile.transform.localPosition = new Vector3(tx + tw / 2, (float)s.y2 - 0.3f, (row - 0.5f) * depth / 2);
                            tile.transform.localScale = new Vector3(tw - 0.7f, 0.9f, depth / 2 - 0.7f);
                        }
                if (stage.style == "lego") // a Lego brick deck: studs across the top
                    for (float sx = (float)s.x1 + 4; sx < s.x2 - 2; sx += 8)
                        for (float sz = -depth / 2 + 4; sz < depth / 2 - 2; sz += 8)
                        {
                            var stud = Mats.Primitive(PrimitiveType.Cylinder, root.transform, deck);
                            stud.transform.localPosition = new Vector3(sx, (float)s.y2 + 0.5f, sz);
                            stud.transform.localScale = new Vector3(4.8f, 0.5f, 4.8f);
                        }
            }
            foreach (var p in stage.platforms)
            {
                if (scenery != null && scenery.OwnPlatforms) break; // (the set's own modelled platforms)
                float w = (float)(p.x2 - p.x1), cx = (float)(p.x1 + p.x2) / 2;
                var plat = Mats.Primitive(PrimitiveType.Cube, root.transform, platMat);
                plat.transform.localPosition = new Vector3(cx, (float)p.y - 0.8f, 0);
                plat.transform.localScale = new Vector3(w, 1.6f, depth * 0.7f);
                var edge = Mats.Primitive(PrimitiveType.Cube, root.transform, trim);
                edge.transform.localPosition = new Vector3(cx, (float)p.y - 1.7f, 0);
                edge.transform.localScale = new Vector3(w, 0.3f, depth * 0.7f + 0.2f);
            }

            if (living != null || (scenery != null && !scenery.OverBackdrop)) return;
            if (!string.IsNullOrEmpty(stage.backdrop) && BuildBackdrop(stage, aspect)) return;

            // Background: pillars with glowing bands and slowly spinning rings. backdropZoom < 1
            // pushes them further back (smaller on screen) and spreads them wider to still fill the view.
            float zoom = Mathf.Clamp((float)stage.backdropZoom, 0.3f, 2f);
            var pillarMat = Mats.Toon(Mats.Hex(stage.deck) * 0.7f);
            var glow = Mats.Unlit(Mats.Hex(stage.trim, 0.5f), true);
            var rand = new System.Random(7);
            int pillars = Mathf.CeilToInt(26 / zoom);
            for (int i = 0; i < pillars; i++)
            {
                float h = 40 + (float)rand.NextDouble() * 160, w = 8 + (float)rand.NextDouble() * 18;
                float x = -420 / zoom + i * 34 + (float)rand.NextDouble() * 20, z = (160 + (float)rand.NextDouble() * 220) / zoom;
                float y = -140 + h / 2 + (float)rand.NextDouble() * 40;
                var pillar = Mats.Primitive(PrimitiveType.Cube, root.transform, pillarMat);
                pillar.transform.localPosition = new Vector3(x, y, z);
                pillar.transform.localScale = new Vector3(w, h, w);
                var band = Mats.Primitive(PrimitiveType.Cube, root.transform, glow);
                band.transform.localPosition = new Vector3(x, y + h / 2 - 6, z);
                band.transform.localScale = new Vector3(w + 0.5f, 1.2f, w + 0.5f);
            }
            ringsRoot = new GameObject("Rings").transform;
            ringsRoot.SetParent(root.transform, false);
            for (int i = 0; i < 3; i++)
            {
                var ring = new GameObject("Ring" + i).transform;
                ring.SetParent(ringsRoot, false);
                ring.localPosition = new Vector3(0, 40, (260 + i * 60) / zoom);
                float radius = 90 + i * 45;
                for (int k = 0; k < 48; k++)
                {
                    float a = k / 48f * Mathf.PI * 2;
                    var seg = Mats.Primitive(PrimitiveType.Cube, ring, glow);
                    seg.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
                    seg.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    seg.transform.localScale = new Vector3(2.4f, radius * 0.14f, 2.4f);
                }
            }
        }

        // "rock" deck (the Hidden Leaf Village's, until its painted courtyard): a slab of tan rock under the flat walking surface: a
        // solid body, flat chunks of stone jutting out of its front and back faces, and tilted blocks
        // narrowing to a point below (faceted stone). Nothing reaches above the surface, so it never
        // pokes through the fighters' feet. Laid out from a fixed seed: the same every match.
        void Rock(Solid s, Material deck, Material under, float depth)
        {
            var rng = new System.Random(7);
            Color tan = deck.GetColor("_Color");
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // how far a tilted block (up to ~20 degrees) can reach up or down from its centre
            float Reach(Vector3 size) => 0.5f * (size.y + 0.35f * (size.x + size.z));
            void Block(Material m, Vector3 size, Vector3 rot, float x, float top, float z)
            {
                var b = Mats.Primitive(PrimitiveType.Cube, root.transform, m);
                b.transform.localRotation = Quaternion.Euler(rot);
                b.transform.localScale = size;
                b.transform.localPosition = new Vector3(x, top - Reach(size), z);
            }
            float w = (float)(s.x2 - s.x1), cx = (float)(s.x1 + s.x2) / 2, y2 = (float)s.y2;
            var body = Mats.Primitive(PrimitiveType.Cube, root.transform, Mats.Toon(tan * 0.86f));
            body.transform.localPosition = new Vector3(cx, y2 - 4 - 11, 0);
            body.transform.localScale = new Vector3(w - 2, 22, depth - 1);
            var rim = new[] { Mats.Toon(tan * 0.95f), Mats.Toon(tan * 0.8f), deck };
            for (float x = (float)s.x1 + 14; x < s.x2 - 12; x += R(30, 48))
                foreach (float z in new[] { -depth / 2, depth / 2 })
                    Block(rim[rng.Next(rim.Length)], new Vector3(R(24, 38), R(8, 13), R(8, 12)), new Vector3(R(-8, 8), R(-20, 20), R(-8, 8)),
                        x, y2 - 1 - R(0, 12), z);
            var low = new[] { Mats.Toon(tan * 0.74f), Mats.Toon(tan * 0.64f), under };
            float[] spans = { 0.9f, 0.62f, 0.32f };
            float layerTop = y2 - 18;
            foreach (float k in spans)
            {
                float span = w * k;
                int n = Mathf.Max(1, Mathf.RoundToInt(span / 64));
                float size = 0;
                for (int i = 0; i < n; i++)
                {
                    var sz = new Vector3(Mathf.Min(span / n + 12, R(60, 84)), R(30, 40), depth * R(0.7f, 0.9f));
                    Block(low[rng.Next(low.Length)], sz, new Vector3(R(-12, 12), R(-15, 15), R(-14, 14)),
                        cx - span / 2 + span * (i + 0.5f) / n + R(-6, 6), layerTop + R(-3, 3), R(-3, 3));
                    size = Mathf.Max(size, sz.y);
                }
                layerTop -= size * 0.75f;
            }
        }

        // A stage's painted floor (StageDef.deckArt): a transparent picture on a quad just behind the fighters, its `top` row
        // on the main solid's top. An island (left / right given) is sized so its ends are the solid's ends; ground (tile)
        // is drawn at unitsPerPx, centred, mirrored side by side far past anything the camera shows and carried on below.
        bool BuildDeckArt(StageDef stage)
        {
            var da = stage.deckArt;
            if (stage.solids.Count == 0 || string.IsNullOrEmpty(da.file)) return false;
            string file = System.IO.Path.Combine(Application.streamingAssetsPath, "backdrops", da.file + ".png");
            if (!System.IO.File.Exists(file)) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(file))) return false;
            tex.wrapModeU = da.tile ? TextureWrapMode.Mirror : TextureWrapMode.Clamp;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.anisoLevel = 4;
            var shader = Shader.Find("BrawlCircuit/DeckArt");
            if (shader == null) return false;
            var main = stage.solids[0];
            float pw = tex.width, ph = tex.height;
            float upp = da.left >= 0 && da.right > da.left ? (float)((main.x2 - main.x1) / ((da.right - da.left) * pw)) : (float)da.unitsPerPx;
            float imgW = pw * upp, imgH = ph * upp;
            float x0 = da.left >= 0 && da.right > da.left ? (float)(main.x1 - da.left * imgW) : (float)(main.x1 + main.x2) / 2 - imgW / 2;
            float top = (float)(main.y2 + da.top * imgH), bottom = top - imgH;
            float qx0 = da.tile ? x0 - imgW * Mathf.Ceil(1600 / imgW) : x0, qx1 = da.tile ? x0 + imgW * (1 + Mathf.Ceil(1600 / imgW)) : x0 + imgW;
            float qy0 = da.tile ? Mathf.Min(bottom, -900) : bottom;
            var mat = new Material(shader) { mainTexture = tex };
            mat.mainTextureScale = new Vector2((qx1 - qx0) / imgW, (top - qy0) / imgH);
            mat.mainTextureOffset = new Vector2((qx0 - x0) / imgW, (qy0 - bottom) / imgH);
            var quad = Mats.Primitive(PrimitiveType.Quad, root.transform, mat);
            quad.name = "Deck art";
            quad.transform.localPosition = new Vector3((qx0 + qx1) / 2, (top + qy0) / 2, (float)da.z);
            quad.transform.localScale = new Vector3(qx1 - qx0, top - qy0, 1);
            // depth for a flat drawing: copies stacked back from it, each a shade darker (the side and the top of a slab:
            // the grass along the top reads as a surface when seen from above, the rock as its side)
            Texture2D depthTex = null;
            if (!string.IsNullOrEmpty(da.depthFile))
            {
                string df = System.IO.Path.Combine(Application.streamingAssetsPath, "backdrops", da.depthFile + ".png");
                if (System.IO.File.Exists(df))
                {
                    depthTex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (depthTex.LoadImage(System.IO.File.ReadAllBytes(df))) { depthTex.wrapModeU = tex.wrapModeU; depthTex.wrapModeV = tex.wrapModeV; depthTex.anisoLevel = 4; }
                    else depthTex = null;
                }
            }
            if (da.extrude > 0 && da.slices > 0)
                for (int i = 1; i <= da.slices; i++)
                {
                    float k = i / (float)da.slices;
                    var sm = new Material(mat);
                    if (depthTex != null) sm.mainTexture = depthTex; // (no black outlines stacked up into a black slab)
                    float shade = Mathf.Lerp(0.95f, 0.72f, Mathf.Sqrt(k));
                    sm.color = new Color(shade, shade * 0.98f, shade * 1.02f, 1);
                    deckMats.Add(sm);
                    var sq = Mats.Primitive(PrimitiveType.Quad, root.transform, sm);
                    sq.name = "Deck art depth " + i;
                    sq.transform.localPosition = new Vector3((qx0 + qx1) / 2, (top + qy0) / 2, (float)da.z + (float)da.extrude * k);
                    sq.transform.localScale = new Vector3(qx1 - qx0, top - qy0, 1);
                }
            deckMats.Add(mat);
            if (!string.IsNullOrEmpty(da.topFile) && da.extrude > 0) BuildDeckTop(da, (float)main.x1, (float)main.x2, (float)main.y2, shader);
            return true;
        }

        // The slab's flat top (a deckArt "topFile"): a rounded rectangle at the floor's height from the drawing's front (z)
        // back over its depth, tiled with the grass-top picture, and a black line round it (the same shape a little bigger,
        // just under it) so it reads as drawn, like the front.
        void BuildDeckTop(DeckArtDef da, float x1, float x2, float y, Shader shader)
        {
            string file = System.IO.Path.Combine(Application.streamingAssetsPath, "backdrops", da.topFile + ".png");
            if (!System.IO.File.Exists(file)) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(file))) return;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.anisoLevel = 8;
            deckTexs.Add(tex);
            float z0 = (float)da.z, z1 = (float)(da.z + da.extrude), scale = (float)da.topScale;
            Mesh Rounded(float grow, float yy, bool uv)
            {
                float ax = x1 - 3 - grow, bx = x2 + 3 + grow, az = z0 - grow * 0.4f, bz = z1 + grow;
                float rc = Mathf.Min(16, (bz - az) * 0.4f);
                var pts = new System.Collections.Generic.List<Vector3>();
                void Arc(float cx, float cz, float a0)
                {
                    for (int k = 0; k <= 6; k++)
                    {
                        float a = (a0 + k * 15) * Mathf.Deg2Rad;
                        pts.Add(new Vector3(cx + Mathf.Cos(a) * rc, yy, cz + Mathf.Sin(a) * rc));
                    }
                }
                Arc(bx - rc, az + rc, 270); Arc(bx - rc, bz - rc, 0); Arc(ax + rc, bz - rc, 90); Arc(ax + rc, az + rc, 180);
                var verts = new System.Collections.Generic.List<Vector3> { new Vector3((ax + bx) / 2, yy, (az + bz) / 2) };
                verts.AddRange(pts);
                var tris = new System.Collections.Generic.List<int>();
                for (int k = 0; k < pts.Count; k++) { tris.Add(0); tris.Add(1 + (k + 1) % pts.Count); tris.Add(1 + k); }
                var m = new Mesh { name = "Deck top" };
                m.SetVertices(verts);
                m.SetTriangles(tris, 0);
                if (uv)
                {
                    var uvs = new System.Collections.Generic.List<Vector2>();
                    foreach (var v in verts) uvs.Add(new Vector2(v.x / scale, (v.z - az) / scale + 1)); // (v above 0: DeckArt darkens below it)
                    m.SetUVs(0, uvs);
                }
                else m.SetUVs(0, new Vector2[verts.Count]);
                m.RecalculateNormals();
                m.RecalculateBounds();
                deckMeshes.Add(m);
                return m;
            }
            GameObject Show(string name, Mesh m, Material mt)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mt;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }
            var top = new Material(shader) { mainTexture = tex };
            var line = new Material(shader) { mainTexture = Texture2D.whiteTexture, color = new Color(0.02f, 0.02f, 0.02f, 1) };
            deckMats.Add(top);
            deckMats.Add(line);
            Show("Deck top", Rounded(0, y + 0.06f, true), top);
            Show("Deck top line", Rounded(2.2f, y - 0.12f, false), line);
        }

        readonly System.Collections.Generic.List<Material> deckMats = new System.Collections.Generic.List<Material>();
        readonly System.Collections.Generic.List<Mesh> deckMeshes = new System.Collections.Generic.List<Mesh>();
        readonly System.Collections.Generic.List<Texture2D> deckTexs = new System.Collections.Generic.List<Texture2D>();

        // A painted backdrop on a big quad far behind the stage (no fog, unlit).
        bool BuildBackdrop(StageDef stage, float aspect)
        {
            string file = System.IO.Path.Combine(Application.streamingAssetsPath, "backdrops", stage.backdrop + ".png");
            if (!System.IO.File.Exists(file)) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(file))) return false;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 4;
            var shader = Shader.Find("BrawlCircuit/Backdrop");
            if (shader == null) return false;
            var mat = new Material(shader) { mainTexture = tex };
            backdropMat = mat;
            var quad = Mats.Primitive(PrimitiveType.Quad, root.transform, mat);
            if (stage.backdropFloor < 0)
            {
                // 2:1 image. Far enough back to barely parallax, big enough to fill the
                // view at the camera's widest framing anywhere inside the stage bounds.
                const float z = 700, height = 1800;
                quad.transform.localPosition = new Vector3(0, 100, z);
                quad.transform.localScale = new Vector3(height * tex.width / tex.height, height, 1);
                return true;
            }
            // A scene picture (Choomah Island, the Drunken Clam...): sized so it fills the view in
            // normal play, placed so its own floor lines up with the deck, and the quad stretched to
            // cover every framing the camera can reach (beyond the picture its edges carry on, dimmed).
            const float Z = 350;
            float imgAspect = tex.width / (float)tex.height;
            var b = stage.camera;
            float tanV = Mathf.Tan(CameraRig.Fov * 0.5f * Mathf.Deg2Rad);
            float dMax = Mathf.Clamp(Mathf.Max((float)(b.top - b.bottom) / (2 * tanV), (float)(b.right - b.left) / (2 * tanV * aspect)), 100, 800);
            Rect all = ViewSpan(b, 100, dMax, aspect, Z, 1f);
            Rect usual = ViewSpan(b, 100, Mathf.Lerp(100, dMax, 0.5f), aspect, Z, 0.5f);
            float f = (float)stage.backdropFloor;
            float eyeD = 230, eyeY = 24 + eyeD * 0.12f;          // a typical camera
            float yFloor = eyeY - eyeY * (Z + eyeD) / eyeD;      // where it sees the deck's top edge on the backdrop plane
            // the picture covers the usual view above its floor and side to side (below the floor is
            // mostly the deck; the picture's bottom edge carries on there)
            float hi = Mathf.Max((usual.yMax - yFloor) / f, usual.width / imgAspect);
            // backdropZoom < 1 zooms out: the picture shrinks about its floor line (so more of it
            // shows); wide shots then reach its edges, which carry on dimmed
            hi *= Mathf.Clamp((float)stage.backdropZoom, 0.3f, 2f);
            float wi = hi * imgAspect, cy = yFloor + (f - 0.5f) * hi;
            var img = new Rect(-wi / 2, cy - hi / 2, wi, hi);
            var q = Rect.MinMaxRect(Mathf.Min(all.xMin, img.xMin), Mathf.Min(all.yMin, img.yMin), Mathf.Max(all.xMax, img.xMax), Mathf.Max(all.yMax, img.yMax));
            quad.transform.localPosition = new Vector3(q.center.x, q.center.y, Z);
            quad.transform.localScale = new Vector3(q.width, q.height, 1);
            mat.mainTextureScale = new Vector2(q.width / wi, q.height / hi);
            mat.mainTextureOffset = new Vector2((q.xMin - img.xMin) / wi, (q.yMin - img.yMin) / hi);
            if (stage.crowd != null) crowdBand = new Vector2(1 - (float)stage.crowd[0], 1 - (float)stage.crowd[1]);
            return true;
        }

        // The part of the backdrop plane (z) seen over a range of camera framings: centres anywhere
        // within `reach` (0..1) of the stage's camera bounds, distances dMin..dMax (CameraRig's framing).
        static Rect ViewSpan(StageRect b, float dMin, float dMax, float aspect, float z, float reach)
        {
            float tanV = Mathf.Tan(CameraRig.Fov * 0.5f * Mathf.Deg2Rad);
            float cx = (float)(b.left + b.right) / 2, cyc = 30;
            float x0 = Mathf.Lerp(cx, (float)b.left + 42, reach), x1 = Mathf.Lerp(cx, (float)b.right - 42, reach);
            float y0 = Mathf.Lerp(cyc, (float)b.bottom + 24, reach), y1 = Mathf.Lerp(cyc, (float)b.top - 24, reach);
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            foreach (float px in new[] { x0, x1 })
                foreach (float py in new[] { y0, y1 })
                    foreach (float d in new[] { dMin, dMax })
                    {
                        var eye = new Vector3(px, py + d * 0.12f, -d);
                        var fwd = (new Vector3(px, py, 0) - eye).normalized;
                        var right = Vector3.Cross(Vector3.up, fwd).normalized;
                        var up = Vector3.Cross(fwd, right);
                        foreach (int sx in new[] { -1, 1 })
                            foreach (int sy in new[] { -1, 1 })
                            {
                                var dir = fwd + right * (sx * tanV * aspect) + up * (sy * tanV);
                                var p = eye + dir * ((z - eye.z) / dir.z);
                                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                                yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                            }
                    }
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // The crowd in the backdrop (if the stage has one) jumps up: 1 = a KO, less for big hits.
        public void Cheer(float strength)
        {
            if (strength > cheer) { cheer = strength; cheerTime = 0; }
        }

        // The living stage (if this is one): its opening, sounds, the camera shake when its mesa lands.
        public readonly LivingStage living;
        public readonly SceneryStage scenery;
        public readonly GlassWalls glass;
        public readonly StageLighting lighting;
        public readonly StageAtmosphere atmosphere;
        readonly StageReflection reflection;
        // this tick's sim events the stage itself shows (cracks in its glass, the living Security Office's vents kicking)
        public void OnEvents(SimWorld world) { glass?.OnEvents(world); living?.OnEvents(world); }
        // The stage's opening before the entrances (the Hidden Leaf's Gaara, Titans Tower's island rising): a living stage's
        // or a scenery stage's (SceneryStage "intro")
        public float IntroLength => living?.IntroLength ?? scenery?.IntroLength ?? 0;
        public void BeginIntro() { living?.BeginIntro(); scenery?.BeginIntro(); }
        public void Intro(float t) { living?.Intro(t); scenery?.Intro(t); }
        public void SkipIntro() { living?.SkipIntro(); scenery?.SkipIntro(); }
        public bool IntroCamera(out Vector3 pose, out float weight)
        {
            pose = Vector3.zero; weight = 0;
            if (living != null) return living.IntroCamera(out pose, out weight);
            return scenery != null && scenery.IntroCamera(out pose, out weight);
        }
        public float TakeShake() => (living?.TakeShake() ?? 0) + (scenery?.TakeShake() ?? 0);

        public void Update(float time, Camera cam, SimWorld world, float alpha = 1)
        {
            living?.Update(time, cam, world);
            scenery?.Update(time, cam, world, alpha);
            glass?.Sync(world, cam);
            atmosphere?.Update(time, cam, world);
            Update(time);
        }

        public void Update(float time)
        {
            float dt = Mathf.Clamp(time - lastTime, 0, 0.1f);
            lastTime = time;
            if (backdropMat != null && crowdBand != Vector2.zero)
            {
                // a few quick hops that die away
                cheerTime += dt;
                float hop = cheer * 0.008f * Mathf.Abs(Mathf.Sin(cheerTime * 14f)) * Mathf.Exp(-cheerTime * 1.6f);
                if (cheerTime > 3) cheer = 0;
                backdropMat.SetVector("_Crowd", new Vector4(crowdBand.x, crowdBand.y, hop, 0));
            }
            if (ringsRoot == null) return;
            for (int i = 0; i < ringsRoot.childCount; i++)
                ringsRoot.GetChild(i).localRotation = Quaternion.Euler(0, 0, time * (0.02f + i * 0.01f) * Mathf.Rad2Deg);
        }

        public void Destroy()
        {
            lighting?.Release();
            reflection?.Release();
            atmosphere?.Release();
            living?.Release();
            scenery?.Release();
            glass?.Destroy();
            foreach (var m in deckMats) Object.Destroy(m);
            foreach (var m in deckMeshes) Object.Destroy(m);
            foreach (var t in deckTexs) Object.Destroy(t);
            Object.Destroy(root);
        }
    }
}
