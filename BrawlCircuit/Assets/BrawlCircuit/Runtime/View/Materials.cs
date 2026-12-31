// Material factory for the game's shaders (Resources/BrawlCircuit/*.shader).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public static class Mats
    {
        static Shader toon, unlit, ice, glow;

        static Shader ToonShader => toon != null ? toon : (toon = Shader.Find("BrawlCircuit/Toon") ?? Shader.Find("Standard"));
        static Shader IceShader => ice != null ? ice : (ice = Shader.Find("BrawlCircuit/Ice") ?? Shader.Find("Sprites/Default"));
        static Shader GlowShader => glow != null ? glow : (glow = Shader.Find("BrawlCircuit/Trail") ?? Shader.Find("Sprites/Default"));
        static Shader UnlitShader => unlit != null ? unlit : (unlit = Shader.Find("BrawlCircuit/Unlit") ?? Shader.Find("Sprites/Default"));

        // Every shader of ours loaded and compiled at the start (GameLoop.Awake), one at a time. Never Shader.WarmupAllShaders: in Unity
        // before 6000.0.38 it sometimes crashes the editor as Play is pressed (UUM-73239), and no try / catch can stop that.
        public static void WarmUp()
        {
            var mesh = new ShaderWarmupSetup // (how our models' and quads' points are laid out)
            {
                vdecl = new[]
                {
                    new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
                },
            };
            foreach (var shader in Resources.LoadAll<Shader>("BrawlCircuit")) ShaderWarmup.WarmupShader(shader, mesh);
        }

        public static Color Hex(int rgb, float a = 1) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Material Toon(Color color, Texture tex = null, float outline = 0)
        {
            var m = new Material(ToonShader);
            m.SetColor("_Color", color);
            if (tex != null) m.SetTexture("_MainTex", tex);
            m.SetFloat("_Outline", outline);
            m.SetColor("_Rim", Color.black);
            m.SetFloat("_TintAmt", 0);
            m.SetFloat("_Posterize", 64); // stage & props: no visible posterize
            return m;
        }

        // A .glb model's material (fighters, their props, thrown things): lit so its sunlit side shows its own colours.
        public static Material Model(Color color, Texture tex)
        {
            var m = Toon(color, tex, 0.0035f);
            m.SetFloat("_TrueColour", 1);
            return m;
        }

        // A fighter's part you can see through (glass, an insect's wing), as much as its picture's alpha says; its shadow stays as it was.
        public static void SeeThrough(Material m)
        {
            m.SetFloat("_See", 1);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.renderQueue = 2990; // (before the smoke and flashes in front of them)
        }

        public static Material Unlit(Color c, bool additive = false) => SetUnlit(new Material(UnlitShader), c, additive);

        // A prop's parts whose material is named "glow_..." drawn as light in their colour (Bill Cipher's ghostly hands, his
        // contract's blue flame): see-through, adding to what's behind.
        public static void GlowParts(GameObject go, Color? light = null) // (light: instead of the material's own colour, for a beam of many thin layers: Briggs's headlamp)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || !ms[i].name.StartsWith("glow_")) continue;
                    var c = ms[i].HasProperty("_Color") ? ms[i].GetColor("_Color") : Color.white;
                    ms[i] = Unlit(light ?? new Color(c.r, c.g, c.b, 0.8f), true);
                    any = true;
                }
                if (any) r.sharedMaterials = ms;
            }
        }

        // A model's "hull_..." parts (a shape's copy a little bigger: Brown Town's set, the giant Choomah) drawn as its black
        // outline, as SceneryStage draws them: only their far side, flat. Returns the materials it made (the caller destroys them).
        public static List<Material> HullParts(GameObject go)
        {
            var made = new List<Material>();
            var shader = Shader.Find("BrawlCircuit/SceneryLit");
            if (shader == null) return made;
            Material line = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || !ms[i].name.StartsWith("hull_")) continue;
                    if (line == null)
                    {
                        line = new Material(shader) { name = "hull_line" };
                        line.SetColor("_Color", Color.black);
                        line.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
                        line.SetFloat("_Shade", 0);
                        line.SetFloat("_Toon", 0);
                        line.SetVector("_Haze", new Vector4(0, 1, 0, 0));          // (no haze...
                        line.SetVector("_MistY", new Vector4(-1e9f, -2e9f, 0, 0)); // ...nor mist: a cutscene is far below the stage)
                        made.Add(line);
                    }
                    ms[i] = line;
                    any = true;
                }
                if (any) r.sharedMaterials = ms;
            }
            return made;
        }

        // (Re)sets an Unlit material's colour and blending: a new one, or one reused from the effects pool.
        public static Material SetUnlit(Material m, Color c, bool additive)
        {
            m.SetColor("_Color", c);
            m.SetFloat("_SrcBlend", additive ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return m;
        }

        // See-through toon ice (the Ice shader): c its colour and alpha, x the mesh's vertex colours.
        public static Material Ice(Color c)
        {
            var m = new Material(IceShader);
            m.SetColor("_Color", c);
            return m;
        }

        // Vertex-coloured light or smoke (the Trail shader: glow meshes, flames, trail renderers that fade along their length).
        public static Material Glow(Color c, bool additive = true)
        {
            var m = new Material(GlowShader);
            m.SetColor("_Color", c);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return m;
        }

        // Primitive without its collider (the sim owns all collision).
        public static GameObject Primitive(PrimitiveType type, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
