// =============================================================================
// Mp4Writer.cs - a video file from pictures and sound: H.264 and AAC in an .mp4, with the encoder every Windows has built in
// (Media Foundation's sink writer), so nothing is shipped or installed for it. Used by the replays' SAVE CLIP
// (GameLoop.Replay.cs). Media Foundation speaks COM: its objects are called here by their place in their own tables of
// functions (Fn), as mfreadwrite.h and mfobjects.h list them.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace BrawlCircuit.Render
{
    public sealed class Mp4Writer : IDisposable
    {
        [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll")] static extern int MFShutdown();
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")] static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(int size, out IntPtr buffer);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSinkWriterFromURL(string url, IntPtr stream, IntPtr attributes, out IntPtr writer);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Bare(IntPtr me);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetU32(IntPtr me, ref Guid key, int v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetU64(IntPtr me, ref Guid key, long v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetId(IntPtr me, ref Guid key, ref Guid v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AddStreamFn(IntPtr me, IntPtr type, out int index);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetInput(IntPtr me, int index, IntPtr type, IntPtr parameters);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int WriteFn(IntPtr me, int index, IntPtr sample);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int LockFn(IntPtr me, out IntPtr data, IntPtr max, IntPtr length);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetInt(IntPtr me, int v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetLong(IntPtr me, long v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetPtr(IntPtr me, IntPtr v);

        static T Fn<T>(IntPtr me, int slot) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(me), slot * IntPtr.Size));
        static void Free(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; }
        static void Ok(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " (0x" + hr.ToString("X8") + ")"); }

        // mfapi.h's names for what's in a stream
        static Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),
            BitRate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), Interlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"),
            FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"),
            Aspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),
            Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), Rate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"),
            Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), BytesPerSecond = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731"),
            BlockAlign = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d"), Profile = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036"),
            Video = new Guid("73646976-0000-0010-8000-00aa00389b71"), Audio = new Guid("73647561-0000-0010-8000-00aa00389b71"),
            H264 = new Guid("34363248-0000-0010-8000-00aa00389b71"), Rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71"),
            Aac = new Guid("00001610-0000-0010-8000-00aa00389b71"), Pcm = new Guid("00000001-0000-0010-8000-00aa00389b71");

        IntPtr writer;
        readonly int video, audio = -1, width, height, fps, rate, channels;
        readonly WriteFn write;
        long frames, samples;
        bool started;

        // width and height even; rate 44100 or 48000 (0: no sound).
        public Mp4Writer(string path, int width, int height, int fps, int megabits, int rate, int channels)
        {
            (this.width, this.height, this.fps, this.rate, this.channels) = (width, height, fps, rate, channels);
            Ok(MFStartup(0x00020070, 0), "Media Foundation");
            started = true;
            try
            {
                Ok(MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out writer), "the file");
                write = Fn<WriteFn>(writer, 6);
                video = Stream(t =>
                {
                    Id(t, Major, Video); Id(t, Sub, H264); Int(t, BitRate, megabits * 1000000); Int(t, Profile, 100); Picture(t);
                }, t =>
                {
                    Id(t, Major, Video); Id(t, Sub, Rgb32); Int(t, Stride, width * 4); Picture(t);
                }, "the picture");
                if (rate > 0)
                    audio = Stream(t =>
                    {
                        Id(t, Major, Audio); Id(t, Sub, Aac); Sound(t); Int(t, BytesPerSecond, 24000);
                    }, t =>
                    {
                        Id(t, Major, Audio); Id(t, Sub, Pcm); Sound(t); Int(t, BlockAlign, channels * 2); Int(t, BytesPerSecond, rate * channels * 2);
                    }, "the sound");
                Ok(Fn<Bare>(writer, 5)(writer), "starting");
            }
            catch { Dispose(); throw; }
        }

        void Picture(IntPtr t)
        {
            Int(t, Interlace, 2);
            Long(t, FrameSize, ((long)width << 32) | (uint)height);
            Long(t, FrameRate, ((long)fps << 32) | 1);
            Long(t, Aspect, (1L << 32) | 1);
        }

        void Sound(IntPtr t) { Int(t, Bits, 16); Int(t, Rate, rate); Int(t, Channels, channels); }

        static void Id(IntPtr t, Guid key, Guid v) => Ok(Fn<SetId>(t, 24)(t, ref key, ref v), "a setting");
        static void Int(IntPtr t, Guid key, int v) => Ok(Fn<SetU32>(t, 21)(t, ref key, v), "a setting");
        static void Long(IntPtr t, Guid key, long v) => Ok(Fn<SetU64>(t, 22)(t, ref key, v), "a setting");

        int Stream(Action<IntPtr> file, Action<IntPtr> given, string what)
        {
            IntPtr a = IntPtr.Zero, b = IntPtr.Zero;
            try
            {
                Ok(MFCreateMediaType(out a), what);
                file(a);
                Ok(Fn<AddStreamFn>(writer, 3)(writer, a, out int index), what);
                Ok(MFCreateMediaType(out b), what);
                given(b);
                Ok(Fn<SetInput>(writer, 4)(writer, index, b, IntPtr.Zero), what);
                return index;
            }
            finally { Free(ref a); Free(ref b); }
        }

        // One picture: width x height pixels of 4 bytes (blue, green, red, unused), the top row first.
        public void Frame(byte[] bgra) { Put(video, bgra, width * height * 4, frames * 10000000L / fps, (frames + 1) * 10000000L / fps); frames++; }

        // Sound, as 16 bit samples (every channel's in turn).
        byte[] pcm = new byte[0];
        public void Sound(IReadOnlyList<float> s, int count)
        {
            if (audio < 0 || count <= 0) return;
            if (pcm.Length < count * 2) pcm = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                short v = (short)(Math.Max(-1f, Math.Min(1f, s[i])) * 32767);
                pcm[i * 2] = (byte)v;
                pcm[i * 2 + 1] = (byte)(v >> 8);
            }
            int n = count / channels;
            Put(audio, pcm, count * 2, samples * 10000000L / rate, (samples + n) * 10000000L / rate);
            samples += n;
        }

        void Put(int stream, byte[] data, int size, long from, long to)
        {
            IntPtr buffer = IntPtr.Zero, sample = IntPtr.Zero;
            try
            {
                Ok(MFCreateMemoryBuffer(size, out buffer), "memory");
                Ok(Fn<LockFn>(buffer, 3)(buffer, out var at, IntPtr.Zero, IntPtr.Zero), "memory");
                Marshal.Copy(data, 0, at, size);
                Fn<Bare>(buffer, 4)(buffer);
                Ok(Fn<SetInt>(buffer, 6)(buffer, size), "memory");
                Ok(MFCreateSample(out sample), "memory");
                Ok(Fn<SetPtr>(sample, 42)(sample, buffer), "memory");
                Ok(Fn<SetLong>(sample, 36)(sample, from), "memory");
                Ok(Fn<SetLong>(sample, 38)(sample, to - from), "memory");
                Ok(write(writer, stream, sample), "writing");
            }
            finally { Free(ref sample); Free(ref buffer); }
        }

        // The file's end: without it there's no video.
        public void Finish()
        {
            if (writer != IntPtr.Zero) Ok(Fn<Bare>(writer, 11)(writer), "finishing");
        }

        public void Dispose()
        {
            Free(ref writer);
            if (started) { started = false; MFShutdown(); }
        }
    }
}
