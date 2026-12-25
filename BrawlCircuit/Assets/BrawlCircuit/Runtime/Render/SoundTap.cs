// =============================================================================
// SoundTap.cs - what the players would hear, written to a WAV file instead of
// the speakers: the speed test's sounds=<file> (Benchmark.cs), so a match's mix
// can be measured (its loudness, its peaks) and looked at. Every speed test runs
// silent. Sits on the listener after the MixLimiter: the finished mix.
// Beside it, <file>.csv: every sound that started, and when.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BrawlCircuit.Render
{
    public class SoundTap : MonoBehaviour
    {
        readonly List<float[]> blocks = new List<float[]>();
        readonly StringBuilder log = new StringBuilder("seconds,sound,loudness,pitch\n");
        string path;
        double began;
        int channels = 2;
        bool on;

        public float scale = 1; // (written this much quieter: a mix measured with its limiter off goes over the top)

        // A note in the list of sounds: what's being recorded from here (Benchmark's stems).
        public void Mark(string what) { if (on) log.AppendLine(FormattableString.Invariant($"{AudioSettings.dspTime - began:0.000},#{what},1,1")); }

        public static SoundTap On(string path)
        {
            var ear = FindFirstObjectByType<AudioListener>();
            if (ear == null) return null;
            var tap = ear.gameObject.AddComponent<SoundTap>();
            tap.path = string.IsNullOrEmpty(path) ? null : path;
            return tap;
        }

        // From here on (the first match's start).
        public void Begin()
        {
            if (path == null || on) return;
            began = AudioSettings.dspTime;
            on = true;
            Audio.CombatAudio.heard = (id, vol, pitch, when) => log.AppendLine(FormattableString.Invariant($"{when - began:0.000},{id},{vol:0.000},{pitch:0.00}"));
        }

        void OnAudioFilterRead(float[] data, int ch)
        {
            channels = ch;
            if (on) lock (blocks) blocks.Add((float[])data.Clone());
            Array.Clear(data, 0, data.Length); // (nothing out of the speakers)
        }

        public void Save()
        {
            if (!on) return;
            on = false;
            Audio.CombatAudio.heard = null;
            int rate = AudioSettings.outputSampleRate, n = 0;
            lock (blocks)
            {
                foreach (var b in blocks) n += b.Length;
                using (var w = new BinaryWriter(File.Create(path)))
                {
                    w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                    w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                    w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                    foreach (var b in blocks) foreach (var x in b) w.Write((short)(Mathf.Clamp(x * scale, -1, 1) * 32767));
                }
                blocks.Clear();
            }
            File.WriteAllText(path + ".csv", log.ToString());
        }
    }
}
