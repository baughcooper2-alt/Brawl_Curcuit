// =============================================================================
// SheetLoader.cs - unpacks the effect sheets (EffectsView.Sheets.cs) without holding up a frame.
//
// A sheet is a PNG a megapixel or two big: unpacking one takes 15..70 ms, which, done as its effect first showed, was the
// hitch on a fight's first hits, shields and dodges. Here two threads of their own unpack them and the main thread only
// hands the finished pixels to the graphics card, one sheet a frame. EffectsView.PreloadSheets asks for what a match's
// fighters use as it's set up (they're done before the countdown is); one that wasn't foreseen is asked for as it's first
// played, ahead of the others, and shows the few frames later it's ready.
//
// The pixel buffers are lent out and handed back (BufferCount of them), so a match's loading doesn't leave the
// garbage collector hundreds of megabytes.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class SheetLoader
    {
        public sealed class Job
        {
            public string file, name;
            public bool mips;
            public int width, height;
            internal byte[] pixels;     // RGBA, bottom row first, its mip levels one after another
            internal Exception error;
            internal bool started;
            public Action<Texture2D> done; // (on the main thread; null: it couldn't be read)
        }

        const int Threads = 2, BufferCount = 3;
        static readonly object gate = new object();
        static readonly LinkedList<Job> waiting = new LinkedList<Job>();
        static readonly Queue<Job> ready = new Queue<Job>();
        static readonly Stack<byte[]> buffers = new Stack<byte[]>();
        static int buffersMade;
        static bool running;

        // Sheets still on their way.
        public static int Pending { get; private set; }

        // urgent: about to be seen, so ahead of the others.
        public static void Ask(Job job, bool urgent)
        {
            Pending++;
            lock (gate)
            {
                if (!running)
                {
                    running = true;
                    for (int i = 0; i < Threads; i++)
                        new Thread(Work) { IsBackground = true, Name = "Effect sheets", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
                }
                if (urgent) waiting.AddFirst(job); else waiting.AddLast(job);
                Monitor.PulseAll(gate);
            }
        }

        // One already asked for is wanted now.
        public static void Hurry(Job job)
        {
            lock (gate)
                if (!job.started && waiting.Remove(job)) waiting.AddFirst(job);
        }

        // Once a frame, on the main thread: at most `most` finished sheets on to the graphics card.
        public static void Pump(int most = 1)
        {
            if (Pending == 0) return;
            for (int i = 0; i < most; i++)
            {
                Job job;
                lock (gate)
                {
                    if (ready.Count == 0) return;
                    job = ready.Dequeue();
                }
                Hand(job);
            }
        }

        // Here and now (the offline captures, where every frame of an effect counts).
        public static void Now(Job job)
        {
            Pending++;
            job.pixels = null;
            try { Unpack(job, null); }
            catch (Exception e) { job.error = e; }
            Hand(job);
        }

        static void Hand(Job job)
        {
            Pending--;
            Texture2D tex = null;
            if (job.error == null) tex = Texture(job, false, TextureWrapMode.Clamp, 1);
            else Debug.LogWarning("Effect sheet " + job.file + ": " + job.error.Message);
            GiveBack(job);
            job.done?.Invoke(tex);
        }

        // An unpacked picture onto the graphics card (`readable`: a copy of it kept in main memory).
        internal static Texture2D Texture(Job job, bool readable, TextureWrapMode wrap, int aniso)
        {
            var tex = new Texture2D(job.width, job.height, TextureFormat.RGBA32, job.mips) { name = job.name, wrapMode = wrap, anisoLevel = aniso };
            int at = 0;
            for (int m = 0; m < tex.mipmapCount; m++)
            {
                tex.SetPixelData(job.pixels, m, at);
                at += Math.Max(1, job.width >> m) * Math.Max(1, job.height >> m) * 4;
            }
            tex.Apply(false, !readable);
            return tex;
        }

        static void GiveBack(Job job)
        {
            var b = job.pixels;
            job.pixels = null;
            if (b == null) return;
            lock (gate)
            {
                buffers.Push(b);
                Monitor.PulseAll(gate);
            }
        }

        static void Work()
        {
            byte[] file = null;
            while (true)
            {
                Job job;
                byte[] buffer = null;
                lock (gate)
                {
                    while (waiting.Count == 0 || (buffers.Count == 0 && buffersMade >= BufferCount)) Monitor.Wait(gate);
                    job = waiting.First.Value;
                    waiting.RemoveFirst();
                    job.started = true;
                    if (buffers.Count > 0) buffer = buffers.Pop(); else buffersMade++;
                }
                job.pixels = buffer;
                try { file = Unpack(job, file); }
                catch (Exception e) { job.error = e; }
                if (job.pixels == null) job.pixels = buffer ?? new byte[0]; // (the buffer it was lent still goes back)
                lock (gate) ready.Enqueue(job);
            }
        }

        // Reads an 8-bit RGBA PNG (what every sheet is) into job.pixels, growing its buffer if it's too small. `file`: a buffer
        // to read the file into, used again for the next.
        static byte[] Unpack(Job job, byte[] file)
        {
            int length;
            using (var s = new FileStream(job.file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                length = (int)s.Length;
                if (file == null || file.Length < length) file = new byte[length + length / 2];
                for (int got = 0; got < length;)
                {
                    int n = s.Read(file, got, length - got);
                    if (n <= 0) throw new EndOfStreamException();
                    got += n;
                }
            }
            Unpack(job, file, 0, length, file);
            return file;
        }

        // Whether Unpack can read the picture at `start` (an 8-bit RGB or RGBA PNG, not interlaced).
        internal static bool Reads(byte[] file, int start, int length) => Header(file, start, length, out _, out _, out _);

        // The picture in `file` at `start`, into job.pixels as RGBA. `scratch`: where its packed data is put together (the file's
        // own buffer, or null: one of its own, and `file` stays as it is).
        internal static void Unpack(Job job, byte[] file, int start, int length, byte[] scratch = null)
        {
            if (!Header(file, start, length, out int w, out int h, out int bpp)) throw new InvalidDataException("not an 8-bit RGB or RGBA PNG");
            // the image data's chunks, moved together
            int put = 0, end = start + length;
            scratch ??= new byte[length];
            for (int at = start + 8; at + 12 <= end;)
            {
                int len = Int(file, at);
                if (len < 0 || at + 12 + len > end) throw new InvalidDataException("cut short");
                if (file[at + 4] == 'I' && file[at + 5] == 'D' && file[at + 6] == 'A' && file[at + 7] == 'T')
                {
                    Buffer.BlockCopy(file, at + 8, scratch, put, len);
                    put += len;
                }
                at += 12 + len;
            }
            int need = 0;
            for (int mw = w, mh = h; ; mw = Math.Max(1, mw >> 1), mh = Math.Max(1, mh >> 1))
            {
                need += mw * mh * 4;
                if (!job.mips || (mw == 1 && mh == 1)) break;
            }
            var px = job.pixels;
            if (px == null || px.Length < need) job.pixels = px = new byte[need];
            int row = w * 4;
            using (var z = new DeflateStream(new MemoryStream(scratch, 2, put - 2), CompressionMode.Decompress))
            {
                if (bpp == 3) { RgbRows(z, px, w, h); goto rows; }
                var line = new byte[row + 1];
                for (int y = 0; y < h; y++)
                {
                    for (int got = 0; got <= row;)
                    {
                        int n = z.Read(line, got, row + 1 - got);
                        if (n <= 0) throw new EndOfStreamException();
                        got += n;
                    }
                    int o = (h - 1 - y) * row, up = y > 0 ? o + row : -1; // (the row above it in the picture)
                    switch (line[0])
                    {
                        case 0: Buffer.BlockCopy(line, 1, px, o, row); break;
                        case 1:
                            for (int i = 0; i < row; i++) px[o + i] = (byte)(line[i + 1] + (i >= 4 ? px[o + i - 4] : 0));
                            break;
                        case 2:
                            for (int i = 0; i < row; i++) px[o + i] = (byte)(line[i + 1] + (up >= 0 ? px[up + i] : 0));
                            break;
                        case 3:
                            for (int i = 0; i < row; i++) px[o + i] = (byte)(line[i + 1] + (((i >= 4 ? px[o + i - 4] : 0) + (up >= 0 ? px[up + i] : 0)) >> 1));
                            break;
                        case 4:
                            for (int i = 0; i < row; i++)
                            {
                                int a = i >= 4 ? px[o + i - 4] : 0, b = up >= 0 ? px[up + i] : 0, c = i >= 4 && up >= 0 ? px[up + i - 4] : 0;
                                int pa = b - c, pb = a - c, pc = pa + pb;
                                if (pa < 0) pa = -pa;
                                if (pb < 0) pb = -pb;
                                if (pc < 0) pc = -pc;
                                px[o + i] = (byte)(line[i + 1] + (pa <= pb && pa <= pc ? a : pb <= pc ? b : c));
                            }
                            break;
                        default: throw new InvalidDataException("bad row");
                    }
                }
                rows: ;
            }
            if (job.mips) Mips(px, w, h);
            job.width = w;
            job.height = h;
        }

        // The rows of a picture without alpha: read as they are, then spread out to four bytes a pixel.
        static void RgbRows(Stream z, byte[] px, int w, int h)
        {
            int row = w * 3;
            byte[] line = new byte[row], above = new byte[row];
            for (int y = 0; y < h; y++)
            {
                int kind = z.ReadByte();
                for (int got = 0; got < row;)
                {
                    int n = z.Read(line, got, row - got);
                    if (n <= 0) throw new EndOfStreamException();
                    got += n;
                }
                switch (kind)
                {
                    case 0: break;
                    case 1:
                        for (int i = 3; i < row; i++) line[i] += line[i - 3];
                        break;
                    case 2:
                        for (int i = 0; i < row; i++) line[i] += above[i];
                        break;
                    case 3:
                        for (int i = 0; i < row; i++) line[i] += (byte)(((i >= 3 ? line[i - 3] : 0) + above[i]) >> 1);
                        break;
                    case 4:
                        for (int i = 0; i < 3; i++) line[i] += above[i];
                        for (int i = 3; i < row; i++)
                        {
                            int a = line[i - 3], b = above[i], c = above[i - 3];
                            int pa = b - c, pb = a - c, pc = pa + pb;
                            if (pa < 0) pa = -pa;
                            if (pb < 0) pb = -pb;
                            if (pc < 0) pc = -pc;
                            line[i] += (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
                        }
                        break;
                    default: throw new InvalidDataException("bad row");
                }
                for (int i = 0, o = (h - 1 - y) * w * 4; i < row; i += 3, o += 4)
                {
                    px[o] = line[i];
                    px[o + 1] = line[i + 1];
                    px[o + 2] = line[i + 2];
                    px[o + 3] = 255;
                }
                (line, above) = (above, line);
            }
        }

        // Each level the average of the one above it, four pixels to one.
        static void Mips(byte[] px, int w, int h)
        {
            int from = 0;
            while (w > 1 || h > 1)
            {
                int nw = Math.Max(1, w >> 1), nh = Math.Max(1, h >> 1), to = from + w * h * 4, dx = w > 1 ? 4 : 0, dy = h > 1 ? w * 4 : 0;
                for (int y = 0; y < nh; y++)
                    for (int x = 0; x < nw; x++)
                    {
                        int s = from + (h > 1 ? y * 2 : y) * w * 4 + (w > 1 ? x * 2 : x) * 4, d = to + (y * nw + x) * 4;
                        for (int c = 0; c < 4; c++) px[d + c] = (byte)((px[s + c] + px[s + c + dx] + px[s + c + dy] + px[s + c + dx + dy] + 2) >> 2);
                    }
                from = to;
                w = nw;
                h = nh;
            }
        }

        static int Int(byte[] b, int at) => b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3];

        // `bpp`: bytes a pixel (3 or 4).
        static bool Header(byte[] b, int s, int length, out int w, out int h, out int bpp)
        {
            w = h = bpp = 0;
            if (length < 33 || b[s] != 0x89 || b[s + 1] != 'P' || b[s + 2] != 'N' || b[s + 3] != 'G') return false;
            w = Int(b, s + 16);
            h = Int(b, s + 20);
            bpp = b[s + 25] == 6 ? 4 : 3;
            return b[s + 24] == 8 && (b[s + 25] == 6 || b[s + 25] == 2) && b[s + 28] == 0 && w > 0 && h > 0 && w <= 8192 && h <= 8192;
        }
    }
}
