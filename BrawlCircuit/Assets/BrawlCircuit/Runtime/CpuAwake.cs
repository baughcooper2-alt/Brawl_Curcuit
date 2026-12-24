// =============================================================================
// CpuAwake.cs - the processor kept at full speed during a match.
//
// With vsync (or a frame cap) on, the game works for a third of each frame and waits for the rest. Windows takes that for a
// light load and slows the processor down, to about half on the machine this was measured on: then a frame with a little more
// to do takes twice as long, misses the screen's refresh and is shown twice (33 ms; 3 to 10 times in a 35 s match, none with
// this). So while a match plays, a thread of the lowest priority counts for nothing on a core that would be idle; anything
// else that wants the core gets it first.
//
// Update calls Beat every frame of a match. The thread sleeps by itself when the calls stop: the menus, a pause, the window
// left. Never on battery, nor on a processor with few cores, nor with the frame rate free (the game keeps it busy then).
// =============================================================================
using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

namespace BrawlCircuit
{
    public static class CpuAwake
    {
        public static bool off; // (Benchmark's awake=0)
        const double KeepSeconds = 0.25, PowerCheckSeconds = 5;
        static long until;
        static float powerCheckAt = -1;
        static bool onBattery;
        static Thread thread;
        static readonly AutoResetEvent wake = new AutoResetEvent(false);

        // On the main thread, every frame of a match.
        public static void Beat()
        {
            if (off || Environment.ProcessorCount < 6 || (QualitySettings.vSyncCount == 0 && Application.targetFrameRate <= 0)) return;
            float now = Time.unscaledTime;
            if (powerCheckAt < 0 || now >= powerCheckAt || now < powerCheckAt - PowerCheckSeconds)
            {
                powerCheckAt = now + (float)PowerCheckSeconds;
                onBattery = SystemInfo.batteryStatus == BatteryStatus.Discharging;
            }
            if (onBattery) return;
            long t = Stopwatch.GetTimestamp();
            bool asleep = t >= Interlocked.Read(ref until);
            Interlocked.Exchange(ref until, t + (long)(KeepSeconds * Stopwatch.Frequency));
            if (thread == null || !thread.IsAlive)
            {
                thread = new Thread(Run) { IsBackground = true, Priority = System.Threading.ThreadPriority.Lowest, Name = "CpuAwake" };
                thread.Start();
            }
            else if (asleep) wake.Set();
        }

        static void Run()
        {
            while (true)
            {
                while (Stopwatch.GetTimestamp() < Interlocked.Read(ref until)) Thread.SpinWait(500);
                wake.WaitOne();
            }
        }
    }
}
