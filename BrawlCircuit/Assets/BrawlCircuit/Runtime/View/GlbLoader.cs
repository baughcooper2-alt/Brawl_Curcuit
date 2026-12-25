// =============================================================================
// GlbLoader.cs - a small, dependency-free glTF 2.0 binary (.glb) loader for
// the game's CC0 character models (no glTFast / package registry needed).
// Supports: node hierarchy (TRS or matrix), meshes (positions, normals, UV0,
// indices), skins (joints + inverse bind matrices), base-colour textures
// (PNG/JPEG), shapes (morph targets, sparse too) and TRS animations (LINEAR / STEP / CUBICSPLINE).
//
// Coordinates: glTF is right-handed, Unity left-handed. We mirror the X axis:
// position (x,y,z) -> (-x,y,z), rotation (x,y,z,w) -> (x,-y,-z,w), triangle
// winding flipped, inverse bind matrices conjugated by diag(-1,1,1,1).
//
// Animations are kept as raw keyframes and sampled by GlbClip.Apply(), so the
// view can scrub them by the sim's state frame (frame-exact, freezes in
// hitlag, works in slow-mo / frame-step) and cross-fade between clips.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class GlbChannel
    {
        public string node; // target node name (bound by name, like three.js)
        public int path; // 0 translation, 1 rotation, 2 scale
        public float[] times;
        public float[] values; // 3 or 4 floats per key (cubic spline: value part only)
        public bool step;
    }

    public class GlbClip
    {
        public string name;
        public float duration;
        public List<GlbChannel> channels = new List<GlbChannel>();

        // How far into the clip (0..1) its motion stops: the last key where any bone still turns more than half a degree
        // from the key before. A clip that ends on a long still hold (a jab left frozen arms-out) settles early.
        public float Settle
        {
            get
            {
                if (settle >= 0) return settle;
                float last = 0;
                foreach (var c in channels)
                {
                    if (c.path != 1 || c.step) continue;
                    var v = c.values;
                    for (int i = c.times.Length - 1; i > 0 && c.times[i] > last; i--)
                    {
                        var a = new Quaternion(v[i * 4], v[i * 4 + 1], v[i * 4 + 2], v[i * 4 + 3]);
                        var b = new Quaternion(v[i * 4 - 4], v[i * 4 - 3], v[i * 4 - 2], v[i * 4 - 1]);
                        if (Quaternion.Angle(a, b) > 0.5f) { last = c.times[i]; break; }
                    }
                }
                settle = duration > 0 ? Mathf.Clamp01(last / duration) : 1;
                return settle;
            }
        }
        float settle = -1;

        // Samples the clip at time t and writes TRS into the bound transforms.
        public void Apply(Dictionary<string, Transform> bones, float t)
        {
            foreach (var c in channels)
            {
                if (!bones.TryGetValue(c.node, out var tr) || tr == null) continue;
                int n = c.times.Length;
                if (n == 0) continue;
                int i1 = 0;
                if (t <= c.times[0]) i1 = 0;
                else if (t >= c.times[n - 1]) i1 = n - 1;
                else
                {
                    int lo = 0, hi = n - 1;
                    while (hi - lo > 1)
                    {
                        int mid = (lo + hi) >> 1;
                        if (c.times[mid] <= t) lo = mid;
                        else hi = mid;
                    }
                    i1 = hi;
                    int i0 = lo;
                    float span = c.times[i1] - c.times[i0];
                    float u = c.step || span <= 0 ? 0 : (t - c.times[i0]) / span;
                    ApplyKey(tr, c, i0, i1, u);
                    continue;
                }
                ApplyKey(tr, c, i1, i1, 0);
            }
        }

        static void ApplyKey(Transform tr, GlbChannel c, int i0, int i1, float u)
        {
            var v = c.values;
            if (c.path == 1)
            {
                var a = new Quaternion(v[i0 * 4], v[i0 * 4 + 1], v[i0 * 4 + 2], v[i0 * 4 + 3]);
                var b = new Quaternion(v[i1 * 4], v[i1 * 4 + 1], v[i1 * 4 + 2], v[i1 * 4 + 3]);
                tr.localRotation = Quaternion.Slerp(a, b, u);
            }
            else
            {
                var a = new Vector3(v[i0 * 3], v[i0 * 3 + 1], v[i0 * 3 + 2]);
                var b = new Vector3(v[i1 * 3], v[i1 * 3 + 1], v[i1 * 3 + 2]);
                if (c.path == 0) tr.localPosition = Vector3.LerpUnclamped(a, b, u);
                else tr.localScale = Vector3.LerpUnclamped(a, b, u);
            }
        }
    }

    // A parsed .glb: an inactive template hierarchy plus its clips.
    public class GlbAsset
    {
        public string path;
        public GameObject template;
        public List<GlbClip> clips = new List<GlbClip>();

        public GameObject Instantiate(Transform parent)
        {
            var go = UnityEngine.Object.Instantiate(template, parent, false);
            go.name = template.name;
            go.SetActive(true);
            return go;
        }

        // Its model, meshes, materials and textures out of memory (nothing made from it may be in use any more).
        public void Release()
        {
            if (template == null) return;
            var gone = new HashSet<UnityEngine.Object>();
            foreach (var r in template.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null) gone.Add(mesh);
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !gone.Add(m)) continue;
                    foreach (int id in m.GetTexturePropertyNameIDs()) if (m.GetTexture(id) is Texture2D t && t != null) gone.Add(t);
                }
            }
            gone.Remove(Texture2D.whiteTexture);
            foreach (var o in gone) UnityEngine.Object.Destroy(o);
            UnityEngine.Object.Destroy(template);
            template = null;
        }

        public GlbClip Clip(string name)
        {
            foreach (var c in clips) if (c.name == name) return c;
            return null;
        }
    }

    public static class GlbLoader
    {
        // A detailed, textured model (one with a normal map: the owner's fighters) is cut along its texture seams, and its
        // exporter gave the two sides of each cut different normals (10 degrees apart on average, over 30 in places): every
        // texture island shaded as a separate piece, like a jigsaw. Vertices at the same spot share one averaged normal
        // here, except across a real hard edge (more than 60 degrees).
        static void WeldSeamNormals(Mesh mesh)
        {
            var pos = mesh.vertices;
            var nrm = mesh.normals;
            if (nrm == null || nrm.Length != pos.Length || pos.Length == 0) return;
            float extent = Mathf.Max(mesh.bounds.size.x, Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.z));
            float cell = Mathf.Max(extent * 1e-5f, 1e-7f);
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < pos.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(pos[i].x / cell), Mathf.RoundToInt(pos[i].y / cell), Mathf.RoundToInt(pos[i].z / cell));
                if (!groups.TryGetValue(key, out var g)) groups[key] = g = new List<int>(2);
                g.Add(i);
            }
            const float hard = 0.5f; // cos 60
            var outN = (Vector3[])nrm.Clone();
            bool changed = false;
            foreach (var g in groups.Values)
            {
                if (g.Count < 2) continue;
                foreach (int i in g)
                {
                    var sum = Vector3.zero;
                    foreach (int k in g) if (Vector3.Dot(nrm[i], nrm[k]) > hard) sum += nrm[k];
                    if (sum.sqrMagnitude > 1e-12f) { outN[i] = sum.normalized; changed = true; }
                }
            }
            if (changed) mesh.normals = outN;
        }

        // One-pixel occlusion / roughness / metal maps (glTF channel order: R occlusion, G roughness, B metal), one per value
        // pair, shared by every model that asks for it and kept for the whole run (a few bytes each).
        static readonly Dictionary<int, Texture2D> flatOrms = new Dictionary<int, Texture2D>();
        static Texture2D FlatOrm(float roughness, float metal)
        {
            byte r = (byte)Mathf.RoundToInt(Mathf.Clamp01(roughness) * 255), m = (byte)Mathf.RoundToInt(Mathf.Clamp01(metal) * 255);
            int key = r << 8 | m;
            if (flatOrms.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "flat orm", wrapMode = TextureWrapMode.Clamp };
            t.SetPixel(0, 0, new Color32(255, r, m, 255));
            t.Apply(false, true);
            return flatOrms[key] = t;
        }

        static Transform templateRoot;

        // TEXTURE QUALITY (Gfx): models loaded from now on get their textures compressed (the ones already loaded keep theirs).
        public static bool compressTextures;

        // A model read ahead on a thread of its own (Prepare), for the next Load of it. Its packed pictures (image/x-bc1z:
        // tools/stages/menu/pack.py) are unpacked there too, and TextureStep hands them to the graphics card one at a time,
        // so what's left for Load is short.
        public sealed class Prepared
        {
            internal Ctx ctx;
            internal byte[][] blocks;
            internal Texture2D[] tex;
            internal int next;
            internal volatile bool read;
            internal Exception error;
            public bool Read => read; // (off its thread)

            // One picture onto the graphics card; false once there are none left.
            public bool TextureStep()
            {
                if (!read || error != null) return false;
                while (next < blocks.Length && blocks[next] == null) next++;
                if (next >= blocks.Length) return false;
                tex[next] = Bc1Texture(blocks[next]);
                blocks[next++] = null;
                return true;
            }
        }

        static readonly Dictionary<string, Prepared> ahead = new Dictionary<string, Prepared>();

        // Starts reading a model that will be wanted soon (once: the same one is handed back until it's loaded).
        public static Prepared Prepare(string path)
        {
            if (ahead.TryGetValue(path, out var p)) return p;
            ahead[path] = p = new Prepared();
            var job = p;
            new System.Threading.Thread(() =>
            {
                try { ReadInto(path, job); }
                catch (Exception e) { job.error = e; }
                job.read = true;
            }) { IsBackground = true, Name = "Model reading", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
            return p;
        }

        static void ReadInto(string path, Prepared p)
        {
            byte[] data = File.ReadAllBytes(path);
            if (data.Length < 20 || BitConverter.ToUInt32(data, 0) != 0x46546C67) throw new Exception("Not a GLB: " + path);
            int jsonLen = BitConverter.ToInt32(data, 12);
            var gltf = (Dictionary<string, object>)Json.Parse(Encoding.UTF8.GetString(data, 20, jsonLen));
            p.ctx = new Ctx { gltf = gltf, data = data, binOffset = 20 + jsonLen + 8 };
            var images = Json.Arr(gltf, "images") ?? new List<object>();
            p.tex = new Texture2D[images.Count];
            p.blocks = new byte[images.Count][];
            for (int i = 0; i < images.Count; i++)
                if (Json.Str(images[i], "mimeType") == PackedType) p.blocks[i] = Unpack(p.ctx.BufferViewBytes(Json.Int(images[i], "bufferView", -1)));
        }

        // A picture already in the graphics card's format: "BC1Z", its width, height and mip levels, then the levels'
        // blocks deflated (tools/stages/menu/pack.py). Unpacked: the same 16 bytes, then the blocks.
        const string PackedType = "image/x-bc1z";
        const int PackedHeader = 16;
        static byte[] Unpack(byte[] z)
        {
            int w = BitConverter.ToInt32(z, 4), h = BitConverter.ToInt32(z, 8), mips = BitConverter.ToInt32(z, 12), size = PackedHeader;
            for (int i = 0; i < mips; i++) size += (Mathf.Max(1, w >> i) + 3) / 4 * ((Mathf.Max(1, h >> i) + 3) / 4) * 8;
            var o = new byte[size];
            Buffer.BlockCopy(z, 0, o, 0, PackedHeader);
            using (var from = new System.IO.Compression.DeflateStream(new MemoryStream(z, PackedHeader, z.Length - PackedHeader), System.IO.Compression.CompressionMode.Decompress))
                for (int at = PackedHeader; at < size;)
                {
                    int n = from.Read(o, at, size - at);
                    if (n <= 0) throw new Exception("A packed picture ends early");
                    at += n;
                }
            return o;
        }

        static Texture2D Bc1Texture(byte[] b)
        {
            var tex = new Texture2D(BitConverter.ToInt32(b, 4), BitConverter.ToInt32(b, 8), TextureFormat.DXT1, BitConverter.ToInt32(b, 12), false)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(b, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { tex.LoadRawTextureData(pin.AddrOfPinnedObject() + PackedHeader, b.Length - PackedHeader); }
            finally { pin.Free(); }
            tex.Apply(false, true);
            return tex;
        }

        public static GlbAsset Load(string path, Func<Texture2D, Color, Material> makeMaterial)
        {
            // (read ahead: what's left of it finished here; not: all of it, here)
            if (ahead.TryGetValue(path, out var pre))
            {
                ahead.Remove(path);
                while (!pre.read) System.Threading.Thread.Sleep(1);
            }
            else ReadInto(path, pre = new Prepared());
            if (pre.error != null) throw pre.error;
            pre.read = true;
            while (pre.TextureStep()) { }
            var ctx = pre.ctx;
            var gltf = ctx.gltf;

            if (templateRoot == null)
            {
                var holder = new GameObject("[GLB templates]");
                holder.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(holder);  // (edit mode: editor tools load models too)
                templateRoot = holder.transform;
            }

            var asset = new GlbAsset { path = path };
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            root.transform.SetParent(templateRoot, false);
            asset.template = root;

            // Textures & materials.
            var images = Json.Arr(gltf, "images") ?? new List<object>();
            var textures = Json.Arr(gltf, "textures") ?? new List<object>();
            // pixel art (a texture whose sampler asks for nearest: Terraria Guy and what he holds): drawn point-sampled and
            // without mipmaps (small mips average its pixels with the see-through ones round them: a thin sword went black)
            var pixelArt = new HashSet<int>();
            var samplerList = Json.Arr(gltf, "samplers");
            foreach (var t in textures)
            {
                int si = Json.Int(t, "sampler", -1);
                if (samplerList != null && si >= 0 && si < samplerList.Count && Json.Int(samplerList[si], "magFilter", 0) == 9728)
                    pixelArt.Add(Json.Int(t, "source", -1));
            }
            var texList = pre.tex;
            for (int i = 0; i < images.Count; i++)
            {
                if (texList[i] != null) continue; // (a packed one)
                var bytes = ctx.BufferViewBytes(Json.Int(images[i], "bufferView", -1));
                if (bytes == null) continue;
                bool pixels = pixelArt.Contains(i);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, !pixels);
                tex.LoadImage(bytes);
                tex.wrapMode = pixels ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                tex.filterMode = pixels ? FilterMode.Point : FilterMode.Bilinear;
                if (!pixels)
                {
                    tex.anisoLevel = 4; // (decks and floors seen at a slant stay crisp)
                    // TEXTURE QUALITY below the top: compressed to DXT (a quarter of the memory, faster to sample); pixel art
                    // never is (the blocks would smear)
                    if (compressTextures && tex.width >= 64 && tex.height >= 64 && tex.width % 4 == 0 && tex.height % 4 == 0) tex.Compress(true); // (DXT blocks are 4x4)
                }
                texList[i] = tex;
            }
            var mats = new List<Material>();
            var bumped = new HashSet<int>(); // fighter materials with a normal map: their meshes need tangents
            var sceneryBumped = new HashSet<int>(); // stage normals keep their authored hard edges
            foreach (var m in Json.Arr(gltf, "materials") ?? new List<object>())
            {
                var pbr = Json.Obj(m, "pbrMetallicRoughness");
                Color color = Color.white;
                Texture2D tex = null;
                if (pbr != null)
                {
                    var f = Json.Arr(pbr, "baseColorFactor");
                    if (f != null) color = new Color((float)(double)f[0], (float)(double)f[1], (float)(double)f[2], (float)(double)f[3]);
                    var bt = Json.Obj(pbr, "baseColorTexture");
                    if (bt != null)
                    {
                        int ti = Json.Int(bt, "index");
                        int src = ti < textures.Count ? Json.Int(textures[ti], "source", -1) : -1;
                        if (src >= 0 && src < texList.Length) tex = texList[src];
                    }
                }
                var made = makeMaterial(tex, color);
                made.name = Json.Str(m, "name") ?? "material"; // e.g. "fur" (FighterView keys effects off it)
                // the normal map and the occlusion / roughness / metal map, for the Toon shader's "painted" look (Looks.cs turns
                // them on; every other look leaves them off)
                Texture2D TexOf(object info)
                {
                    if (info == null) return null;
                    int ti = Json.Int(info, "index", -1);
                    int src = ti >= 0 && ti < textures.Count ? Json.Int(textures[ti], "source", -1) : -1;
                    return src >= 0 && src < texList.Length ? texList[src] : null;
                }
                if (made.HasProperty("_SceneryMaterialDetail"))
                {
                    // Stage-only path: retain the existing fighter map import below. The loader currently supports
                    // UV0 only; ignore maps authored on another UV set rather than applying them to the wrong UVs.
                    Texture2D TexUv0(object info) => info != null && Json.Int(info, "texCoord", 0) == 0 ? TexOf(info) : null;
                    var normalInfo = Json.Obj(m, "normalTexture");
                    var stageNormal = TexUv0(normalInfo);
                    if (stageNormal != null)
                    {
                        made.SetTexture("_BumpMap", stageNormal);
                        made.SetFloat("_SceneryNormalStrength", Mathf.Clamp((float)Json.Num(normalInfo, "scale", 1), 0, 2));
                        sceneryBumped.Add(mats.Count);
                    }
                    var mr = pbr != null ? TexUv0(Json.Obj(pbr, "metallicRoughnessTexture")) : null;
                    if (mr != null)
                    {
                        made.SetTexture("_OrmMap", mr);
                        made.SetFloat("_SceneryHasMR", 1);
                    }
                    // Preserve explicit glTF factors. A texture uses glTF's default multiplier of 1; legacy untextured
                    // stage materials without factors use a conservative rough dielectric instead of unintended chrome.
                    if (pbr != null)
                    {
                        made.SetFloat("_SceneryRoughness", Mathf.Clamp01((float)Json.Num(pbr, "roughnessFactor", mr != null ? 1 : 0.8)));
                        made.SetFloat("_SceneryMetallic", Mathf.Clamp01((float)Json.Num(pbr, "metallicFactor", mr != null ? 1 : 0)));
                    }
                    var aoInfo = Json.Obj(m, "occlusionTexture");
                    var aoTex = TexUv0(aoInfo);
                    if (aoTex != null)
                    {
                        made.SetTexture("_SceneryAoMap", aoTex);
                        made.SetFloat("_SceneryAoStrength", Mathf.Clamp01((float)Json.Num(aoInfo, "strength", 1)));
                    }
                    var emissive = TexUv0(Json.Obj(m, "emissiveTexture"));
                    if (emissive != null) made.SetTexture("_SceneryEmissionMap", emissive);
                    var ef = Json.Arr(m, "emissiveFactor");
                    if (ef != null && ef.Count >= 3)
                        made.SetColor("_SceneryEmissionColor", new Color((float)(double)ef[0], (float)(double)ef[1], (float)(double)ef[2], 1));
                }
                else
                {
                    var normalTex = TexOf(Json.Obj(m, "normalTexture"));
                    var ormTex = pbr != null ? TexOf(Json.Obj(pbr, "metallicRoughnessTexture")) : null;
                    // no map but a stated roughness / metalness (the v6 fighters' fur, fists and steel): a one-pixel map of those
                    // values, so the "painted" look's gloss and chrome follow them instead of treating the part as full gloss metal
                    if (ormTex == null && pbr != null && (Json.Has(pbr, "roughnessFactor") || Json.Has(pbr, "metallicFactor")))
                        ormTex = FlatOrm((float)Json.Num(pbr, "roughnessFactor", 1), (float)Json.Num(pbr, "metallicFactor", 1));
                    if (normalTex != null && made.HasProperty("_BumpMap")) { made.SetTexture("_BumpMap", normalTex); bumped.Add(mats.Count); }
                    if (ormTex != null && made.HasProperty("_OrmMap")) made.SetTexture("_OrmMap", ormTex);
                }
                // Transparent materials (decal cards for eyes, mouths...) render as cut-outs.
                string alphaMode = Json.Str(m, "alphaMode");
                if ((alphaMode == "MASK" || alphaMode == "BLEND") && made.HasProperty("_Cutoff"))
                {
                    made.SetFloat("_Cutoff", (float)Json.Num(m, "alphaCutoff", alphaMode == "BLEND" ? 0.3 : 0.5)); // low for BLEND: thin lines survive mipmapping
                    // the camera's depth + normals pass (ambient occlusion) cuts these out too, not whole cards
                    made.SetOverrideTag("RenderType", "TransparentCutout");
                }
                mats.Add(made);
            }
            if (mats.Count == 0) mats.Add(makeMaterial(null, Color.white));

            // Nodes.
            var nodes = Json.Arr(gltf, "nodes") ?? new List<object>();
            var nodeGo = new GameObject[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                string name = Json.Str(nodes[i], "name") ?? ("node" + i);
                nodeGo[i] = new GameObject(name);
            }
            var isChild = new bool[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                var children = Json.Arr(nodes[i], "children");
                if (children == null) continue;
                foreach (var c in children)
                {
                    int ci = (int)(double)c;
                    nodeGo[ci].transform.SetParent(nodeGo[i].transform, false);
                    isChild[ci] = true;
                }
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!isChild[i]) nodeGo[i].transform.SetParent(root.transform, false);
                SetLocalTransform(nodeGo[i].transform, nodes[i]);
            }

            // Meshes (after the hierarchy exists so skins can reference bones).
            var meshes = Json.Arr(gltf, "meshes") ?? new List<object>();
            var skins = Json.Arr(gltf, "skins") ?? new List<object>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!Json.Has(nodes[i], "mesh")) continue;
                var meshJ = meshes[Json.Int(nodes[i], "mesh")];
                int skinIdx = Json.Int(nodes[i], "skin", -1);
                int pi = 0;
                foreach (var prim in Json.Arr(meshJ, "primitives"))
                {
                    var mesh = ctx.BuildMesh(prim, skinIdx >= 0, Json.Has(meshJ, "extras") ? Json.Arr(Json.Obj(meshJ, "extras"), "targetNames") : null);
                    var matIdx = Json.Int(prim, "material", 0);
                    var mat = mats[Mathf.Clamp(matIdx, 0, mats.Count - 1)];
                    int materialIndex = Mathf.Clamp(matIdx, 0, mats.Count - 1);
                    if (bumped.Contains(materialIndex))
                    {
                        WeldSeamNormals(mesh);
                        if (mesh.tangents == null || mesh.tangents.Length == 0) mesh.RecalculateTangents();
                    }
                    // Do not apply the fighter UV-seam smoothing to environment meshes: it can soften beveled edges.
                    else if (sceneryBumped.Contains(materialIndex) && mesh.uv.Length == mesh.vertexCount &&
                             mesh.normals.Length == mesh.vertexCount && mesh.tangents.Length != mesh.vertexCount)
                        mesh.RecalculateTangents();
                    mesh.Optimize(); // (its triangles in an order the graphics card draws with the least repeated work: the picture is the same)
                    var pgo = new GameObject(nodeGo[i].name + "_p" + pi++);
                    if (skinIdx >= 0)
                    {
                        // glTF ignores a skinned mesh node's own transform: put the
                        // renderer at the model root so bind poses line up.
                        pgo.transform.SetParent(root.transform, false);
                        var skin = skins[skinIdx];
                        var joints = Json.Arr(skin, "joints");
                        var bones = new Transform[joints.Count];
                        for (int j = 0; j < joints.Count; j++) bones[j] = nodeGo[(int)(double)joints[j]].transform;
                        var ibm = ctx.ReadFloats(Json.Int(skin, "inverseBindMatrices", -1));
                        var binds = new Matrix4x4[joints.Count];
                        for (int j = 0; j < joints.Count; j++)
                        {
                            var mtx = Matrix4x4.identity;
                            if (ibm != null)
                                for (int k = 0; k < 16; k++) mtx[k % 4, k / 4] = ibm[j * 16 + k]; // column-major
                            binds[j] = MirrorX(mtx);
                        }
                        mesh.bindposes = binds;
                        var smr = pgo.AddComponent<SkinnedMeshRenderer>();
                        smr.sharedMesh = mesh;
                        smr.bones = bones;
                        smr.rootBone = bones.Length > 0 ? bones[0] : null;
                        smr.sharedMaterial = mat;
                        smr.updateWhenOffscreen = true;
                    }
                    else
                    {
                        pgo.transform.SetParent(nodeGo[i].transform, false);
                        pgo.AddComponent<MeshFilter>().sharedMesh = mesh;
                        pgo.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    }
                }
            }

            // Animations.
            foreach (var anim in Json.Arr(gltf, "animations") ?? new List<object>())
            {
                var clip = new GlbClip { name = Json.Str(anim, "name") ?? "clip" };
                var samplers = Json.Arr(anim, "samplers");
                foreach (var ch in Json.Arr(anim, "channels"))
                {
                    var target = Json.Obj(ch, "target");
                    if (!Json.Has(target, "node")) continue;
                    string p = Json.Str(target, "path");
                    int path2 = p == "translation" ? 0 : p == "rotation" ? 1 : p == "scale" ? 2 : -1;
                    if (path2 < 0) continue; // morph weights not supported
                    var s = samplers[Json.Int(ch, "sampler")];
                    string interp = Json.Str(s, "interpolation") ?? "LINEAR";
                    var times = ctx.ReadFloats(Json.Int(s, "input"));
                    var vals = ctx.ReadFloats(Json.Int(s, "output"));
                    int comps = path2 == 1 ? 4 : 3;
                    if (interp == "CUBICSPLINE")
                    {
                        // keep only the value (middle) of in-tangent / value / out-tangent
                        var v2 = new float[times.Length * comps];
                        for (int k = 0; k < times.Length; k++)
                            for (int cpt = 0; cpt < comps; cpt++) v2[k * comps + cpt] = vals[(k * 3 + 1) * comps + cpt];
                        vals = v2;
                    }
                    for (int k = 0; k < times.Length; k++)
                    {
                        if (path2 == 0) vals[k * 3] = -vals[k * 3];
                        else if (path2 == 1)
                        {
                            vals[k * 4 + 1] = -vals[k * 4 + 1];
                            vals[k * 4 + 2] = -vals[k * 4 + 2];
                        }
                    }
                    clip.channels.Add(new GlbChannel
                    {
                        node = nodeGo[Json.Int(target, "node")].name,
                        path = path2,
                        times = times,
                        values = vals,
                        step = interp == "STEP",
                    });
                    if (times.Length > 0) clip.duration = Mathf.Max(clip.duration, times[times.Length - 1]);
                }
                asset.clips.Add(clip);
            }
            return asset;
        }

        static Matrix4x4 MirrorX(Matrix4x4 m)
        {
            var s = Matrix4x4.Scale(new Vector3(-1, 1, 1));
            return s * m * s;
        }

        static void SetLocalTransform(Transform t, object node)
        {
            var matrix = Json.Arr(node, "matrix");
            if (matrix != null)
            {
                var m = Matrix4x4.identity;
                for (int k = 0; k < 16; k++) m[k % 4, k / 4] = (float)(double)matrix[k];
                m = MirrorX(m);
                t.localPosition = m.GetColumn(3);
                t.localRotation = m.rotation;
                t.localScale = m.lossyScale;
                return;
            }
            var tr = Json.Arr(node, "translation");
            if (tr != null) t.localPosition = new Vector3(-(float)(double)tr[0], (float)(double)tr[1], (float)(double)tr[2]);
            var r = Json.Arr(node, "rotation");
            if (r != null) t.localRotation = new Quaternion((float)(double)r[0], -(float)(double)r[1], -(float)(double)r[2], (float)(double)r[3]);
            var s = Json.Arr(node, "scale");
            if (s != null) t.localScale = new Vector3((float)(double)s[0], (float)(double)s[1], (float)(double)s[2]);
        }

        // --- Accessor reading ----------------------------------------------------------------
        internal class Ctx
        {
            public Dictionary<string, object> gltf;
            public byte[] data;
            public int binOffset;

            public byte[] BufferViewBytes(int view)
            {
                if (view < 0) return null;
                var bv = Json.Arr(gltf, "bufferViews")[view];
                int off = binOffset + Json.Int(bv, "byteOffset");
                int len = Json.Int(bv, "byteLength");
                var o = new byte[len];
                Buffer.BlockCopy(data, off, o, 0, len);
                return o;
            }

            static int Components(string type)
            {
                switch (type)
                {
                    case "SCALAR": return 1;
                    case "VEC2": return 2;
                    case "VEC3": return 3;
                    case "VEC4": return 4;
                    case "MAT4": return 16;
                    default: return 1;
                }
            }

            static int ComponentSize(int ct) => ct == 5120 || ct == 5121 ? 1 : ct == 5122 || ct == 5123 ? 2 : 4;

            // Reads any accessor as floats (normalized ints are converted).
            public float[] ReadFloats(int accessor)
            {
                if (accessor < 0) return null;
                var acc = Json.Arr(gltf, "accessors")[accessor];
                int count = Json.Int(acc, "count");
                int comps = Components(Json.Str(acc, "type"));
                int ct = Json.Int(acc, "componentType");
                bool norm = Json.Bool(acc, "normalized");
                var result = new float[count * comps];
                if (!Json.Has(acc, "bufferView")) return result;
                var bv = Json.Arr(gltf, "bufferViews")[Json.Int(acc, "bufferView")];
                int baseOff = binOffset + Json.Int(bv, "byteOffset") + Json.Int(acc, "byteOffset");
                int csize = ComponentSize(ct);
                int stride = Json.Int(bv, "byteStride", comps * csize);
                if (stride == 0) stride = comps * csize;
                for (int i = 0; i < count; i++)
                {
                    int o = baseOff + i * stride;
                    for (int c = 0; c < comps; c++)
                    {
                        int p = o + c * csize;
                        float v;
                        switch (ct)
                        {
                            case 5126: v = BitConverter.ToSingle(data, p); break;
                            case 5121: v = data[p]; if (norm) v /= 255f; break;
                            case 5120: v = (sbyte)data[p]; if (norm) v = Mathf.Max(v / 127f, -1f); break;
                            case 5123: v = BitConverter.ToUInt16(data, p); if (norm) v /= 65535f; break;
                            case 5122: v = BitConverter.ToInt16(data, p); if (norm) v = Mathf.Max(v / 32767f, -1f); break;
                            default: v = BitConverter.ToUInt32(data, p); break;
                        }
                        result[i * comps + c] = v;
                    }
                }
                return result;
            }

            public int[] ReadInts(int accessor)
            {
                var f = ReadFloats(accessor);
                if (f == null) return null;
                var o = new int[f.Length];
                for (int i = 0; i < f.Length; i++) o[i] = (int)f[i];
                return o;
            }

            public Mesh BuildMesh(object prim, bool skinned, List<object> shapes = null)
            {
                var attrs = Json.Obj(prim, "attributes");
                var pos = ReadFloats(Json.Int(attrs, "POSITION", -1));
                int n = pos.Length / 3;
                var verts = new Vector3[n];
                for (int i = 0; i < n; i++) verts[i] = new Vector3(-pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
                var mesh = new Mesh();
                if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = verts;
                var nrm = Json.Has(attrs, "NORMAL") ? ReadFloats(Json.Int(attrs, "NORMAL")) : null;
                if (nrm != null)
                {
                    var ns = new Vector3[n];
                    for (int i = 0; i < n; i++) ns[i] = new Vector3(-nrm[i * 3], nrm[i * 3 + 1], nrm[i * 3 + 2]);
                    mesh.normals = ns;
                }
                // The exporter's own (MikkTSpace) tangents: the space the normal map was baked in. Guessed tangents differ
                // on the two sides of every texture seam, and the normal map then lit each seam as a thin line. Mirrored
                // in x like the positions, which flips the bitangent's handedness.
                var tan = Json.Has(attrs, "TANGENT") ? ReadFloats(Json.Int(attrs, "TANGENT")) : null;
                if (tan != null && tan.Length == n * 4)
                {
                    var ts = new Vector4[n];
                    for (int i = 0; i < n; i++) ts[i] = new Vector4(-tan[i * 4], tan[i * 4 + 1], tan[i * 4 + 2], -tan[i * 4 + 3]);
                    mesh.tangents = ts;
                }
                var uv =Json.Has(attrs, "TEXCOORD_0") ? ReadFloats(Json.Int(attrs, "TEXCOORD_0")) : null;
                if (uv != null)
                {
                    var us = new Vector2[n];
                    for (int i = 0; i < n; i++) us[i] = new Vector2(uv[i * 2], 1 - uv[i * 2 + 1]);
                    mesh.uv = us;
                }
                int[] idx = Json.Has(prim, "indices") ? ReadInts(Json.Int(prim, "indices")) : null;
                if (idx == null)
                {
                    idx = new int[n];
                    for (int i = 0; i < n; i++) idx[i] = i;
                }
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int t = idx[i + 1];
                    idx[i + 1] = idx[i + 2];
                    idx[i + 2] = t;
                }
                mesh.triangles = idx;
                if (skinned && Json.Has(attrs, "JOINTS_0") && Json.Has(attrs, "WEIGHTS_0"))
                {
                    var j = ReadFloats(Json.Int(attrs, "JOINTS_0"));
                    var w = ReadFloats(Json.Int(attrs, "WEIGHTS_0"));
                    var bw = new BoneWeight[n];
                    for (int i = 0; i < n; i++)
                    {
                        float sum = w[i * 4] + w[i * 4 + 1] + w[i * 4 + 2] + w[i * 4 + 3];
                        if (sum <= 0) sum = 1;
                        bw[i] = new BoneWeight
                        {
                            boneIndex0 = (int)j[i * 4], weight0 = w[i * 4] / sum,
                            boneIndex1 = (int)j[i * 4 + 1], weight1 = w[i * 4 + 1] / sum,
                            boneIndex2 = (int)j[i * 4 + 2], weight2 = w[i * 4 + 2] / sum,
                            boneIndex3 = (int)j[i * 4 + 3], weight3 = w[i * 4 + 3] / sum,
                        };
                    }
                    mesh.boneWeights = bw;
                }
                if (nrm == null) mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AddShapes(mesh, prim, shapes, n);
                return mesh;
            }

            // Shapes (glTF morph targets): a face's brows and lips (tools/fighters/kit/face.py). Only the corners each one moves
            // are stored; mirrored in x like the rest.
            void AddShapes(Mesh mesh, object prim, List<object> names, int n)
            {
                var targets = Json.Arr(prim, "targets");
                if (targets == null) return;
                var dp = new Vector3[n];
                var dn = new Vector3[n];
                for (int i = 0; i < targets.Count; i++)
                {
                    Deltas(Json.Int(targets[i], "POSITION", -1), dp);
                    Deltas(Json.Int(targets[i], "NORMAL", -1), dn);
                    mesh.AddBlendShapeFrame(names != null && i < names.Count ? names[i] as string : "shape" + i, 100, dp, dn, null);
                }
            }

            void Deltas(int accessor, Vector3[] into)
            {
                Array.Clear(into, 0, into.Length);
                if (accessor < 0) return;
                var acc = Json.Arr(gltf, "accessors")[accessor];
                if (Json.Has(acc, "bufferView"))
                {
                    var v = ReadFloats(accessor);
                    for (int i = 0; i < into.Length; i++) into[i] = new Vector3(-v[i * 3], v[i * 3 + 1], v[i * 3 + 2]);
                }
                var sp = Json.Obj(acc, "sparse");
                if (sp == null) return;
                var views = Json.Arr(gltf, "bufferViews");
                var si = Json.Obj(sp, "indices");
                var sv = Json.Obj(sp, "values");
                int io = binOffset + Json.Int(views[Json.Int(si, "bufferView")], "byteOffset") + Json.Int(si, "byteOffset");
                int vo = binOffset + Json.Int(views[Json.Int(sv, "bufferView")], "byteOffset") + Json.Int(sv, "byteOffset");
                int size = ComponentSize(Json.Int(si, "componentType"));
                for (int k = 0, count = Json.Int(sp, "count"); k < count; k++)
                {
                    int at = size == 4 ? (int)BitConverter.ToUInt32(data, io + k * 4) : size == 2 ? BitConverter.ToUInt16(data, io + k * 2) : data[io + k];
                    into[at] = new Vector3(-BitConverter.ToSingle(data, vo + k * 12), BitConverter.ToSingle(data, vo + k * 12 + 4), BitConverter.ToSingle(data, vo + k * 12 + 8));
                }
            }
        }
    }
}
