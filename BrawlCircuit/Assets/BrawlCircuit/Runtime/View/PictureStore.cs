// =============================================================================
// PictureStore.cs - the stages' big pictures, kept ready to show.
//
// A stage's maps are JPEGs up to 4096 x 4096. Unpacking one, shrinking it down its mip levels and squeezing it into the
// graphics card's own format (DXT) takes most of a second, and only the main thread may: a stage took 5..10 seconds, the
// screen frozen. The squeezed pictures of a model are kept in one file beside each other the first time it's done, and
// from then on they're only read (on GlbLoader's threads) and handed over.
//
// Where: StreamingAssets/ready (made as the game is built, Editor/ReadyPictures.cs, so a player never waits), else
// ready/ in the player's own data folder (made here: the editor, and a stage added since). A file is only used if the
// model it was made from hasn't changed; one that's gone or broken is simply made again.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class PictureStore
    {
        const uint Magic = 0x31504342; // "BCP1"
        static string shipped, made;

        // On the main thread, before anything is read.
        public static void Begin()
        {
            if (made != null) return;
            shipped = Path.Combine(Application.streamingAssetsPath, "ready");
            made = Path.Combine(Application.persistentDataPath, "ready");
        }

        // One picture in a file: read on any thread, made a texture on the main one.
        internal sealed class Picture
        {
            internal string file;
            internal int width, height, mips, format, length;
            internal long at;
            NativeArray<byte> data;

            internal void Read()
            {
                data = new NativeArray<byte>(length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
                {
                    f.Position = at;
                    var into = data.AsSpan();
                    while (into.Length > 0)
                    {
                        int n = f.Read(into.Slice(0, Math.Min(into.Length, 1 << 20)));
                        if (n <= 0) throw new EndOfStreamException(file);
                        into = into.Slice(n);
                    }
                }
            }

            internal Texture2D Texture()
            {
                if (!data.IsCreated) return null;
                var tex = new Texture2D(width, height, (TextureFormat)format, mips, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
                tex.LoadRawTextureData(data);
                tex.Apply(false, true);
                data.Dispose();
                return tex;
            }
        }

        // The model's name, and a number that changes when the model does.
        static string FileName(string path, byte[] model)
        {
            ulong h = 14695981039346656037;
            void Add(byte b) { h ^= b; h *= 1099511628211; }
            int json = Math.Min(model.Length, 20 + BitConverter.ToInt32(model, 12));
            for (int i = 0; i < json; i++) Add(model[i]);
            for (int i = json; i < model.Length; i += 509) Add(model[i]);
            return Name(path) + "." + h.ToString("x16") + ".pictures";
        }

        static string Name(string path) => Path.GetFileName(Path.GetDirectoryName(path)) + "_" + Path.GetFileNameWithoutExtension(path);

        // A model's pictures if they're ready (null: they aren't; one of them null: it isn't squeezed, read it from the model).
        internal static Picture[] Find(string path, byte[] model, int count)
        {
            if (count == 0) return null;
            string name = FileName(path, model);
            foreach (var dir in new[] { shipped, made })
            {
                string file = Path.Combine(dir, name);
                if (!File.Exists(file)) continue;
                try
                {
                    using (var r = new BinaryReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read)))
                    {
                        if (r.ReadUInt32() != Magic || r.ReadInt32() != count) continue;
                        var all = new Picture[count];
                        long end = 8;
                        for (int i = 0; i < count; i++)
                        {
                            var p = new Picture { file = file, width = r.ReadInt32(), height = r.ReadInt32(), mips = r.ReadInt32(), format = r.ReadInt32(), at = r.ReadInt64(), length = r.ReadInt32() };
                            if (p.length > 0) { all[i] = p; end = Math.Max(end, p.at + p.length); }
                        }
                        if (r.BaseStream.Length < end) continue; // (cut short)
                        return all;
                    }
                }
                catch (IOException) { }
            }
            return null;
        }

        // A picture squeezed into DXT (it may be another texture that comes back, a pixel or two smaller: DXT works in blocks
        // of four). Its data stays readable until Keep has it.
        internal static Texture2D Squeeze(Texture2D tex)
        {
            int w = tex.width & ~3, h = tex.height & ~3;
            if (w != tex.width || h != tex.height)
            {
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(tex, rt);
                var was = RenderTexture.active;
                RenderTexture.active = rt;
                var fit = new Texture2D(w, h, tex.format == TextureFormat.RGB24 ? TextureFormat.RGB24 : TextureFormat.RGBA32, true) { wrapMode = tex.wrapMode, filterMode = tex.filterMode };
                fit.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                fit.Apply(true);
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                Discard(tex);
                tex = fit;
            }
            tex.Compress(true);
            return tex;
        }

        static void Discard(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        static bool Squeezed(Texture2D t) => t != null && t.isReadable && (t.format == TextureFormat.DXT1 || t.format == TextureFormat.DXT5);

        // A model's squeezed pictures into the player's own folder, for the next time; then they needn't stay in main memory.
        internal static void Keep(string path, byte[] model, Texture2D[] pictures)
        {
            var raw = new List<byte[]>();
            foreach (var t in pictures) raw.Add(Squeezed(t) ? t.GetRawTextureData() : null);
            var head = Head(pictures, raw);
            foreach (var t in pictures) if (Squeezed(t)) t.Apply(false, true);
            string dir = made, name = Name(path);
            new System.Threading.Thread(() =>
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    foreach (var old in Directory.GetFiles(dir, name + ".*")) File.Delete(old); // (this model's, as it was before)
                    Write(Path.Combine(dir, FileName(path, model)), head, raw);
                }
                catch (Exception e) { Debug.LogWarning("[BrawlCircuit] pictures of " + name + " not kept: " + e.Message); }
            }) { IsBackground = true, Name = "Pictures kept", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        // The same for the game being built, there and then (Editor/ReadyPictures.cs). Returns the file's size.
        public static long Make(string path, string dir)
        {
            Begin();
            byte[] model = File.ReadAllBytes(path);
            var pictures = GlbLoader.SqueezedPictures(path);
            if (pictures == null) return 0;
            var raw = new List<byte[]>();
            foreach (var t in pictures) raw.Add(Squeezed(t) ? t.GetRawTextureData() : null);
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, FileName(path, model));
            Write(file, Head(pictures, raw), raw);
            foreach (var t in pictures) if (t != null) Discard(t);
            return new FileInfo(file).Length;
        }

        static byte[] Head(Texture2D[] pictures, List<byte[]> raw)
        {
            using (var m = new MemoryStream())
            using (var w = new BinaryWriter(m))
            {
                w.Write(Magic);
                w.Write(pictures.Length);
                long at = 8 + pictures.Length * 28L;
                for (int i = 0; i < pictures.Length; i++)
                {
                    var t = pictures[i];
                    int n = raw[i]?.Length ?? 0;
                    w.Write(n > 0 ? t.width : 0);
                    w.Write(n > 0 ? t.height : 0);
                    w.Write(n > 0 ? t.mipmapCount : 0);
                    w.Write(n > 0 ? (int)t.format : 0);
                    w.Write(at);
                    w.Write(n);
                    at += n;
                }
                w.Flush();
                return m.ToArray();
            }
        }

        static void Write(string file, byte[] head, List<byte[]> raw)
        {
            string part = file + ".part"; // (so one cut short is never taken for a whole one)
            using (var f = new FileStream(part, FileMode.Create, FileAccess.Write))
            {
                f.Write(head, 0, head.Length);
                foreach (var b in raw) if (b != null) f.Write(b, 0, b.Length);
            }
            if (File.Exists(file)) File.Delete(file);
            File.Move(part, file);
        }
    }
}
