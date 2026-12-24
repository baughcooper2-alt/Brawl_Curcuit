// =============================================================================
// CodeWarmup.cs - the game's code compiled while the menus are up, not in the middle of a fight.
//
// Mono compiles a method the first time it's called. A move, an effect or a knockout nobody has seen yet runs dozens of
// new ones at once: 10..20 ms on that one frame. Here a thread of its own, below the game's in priority, asks for every
// method of the game once as it opens (a player only: the editor has its own compiler going).
//
// Compiling a method also runs its class's static set-up, and some of ours makes Unity objects, which only the main thread
// may. So classes with a set-up of their own are left alone, except those named in Begin, set up there first.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

namespace BrawlCircuit
{
    public static class CodeWarmup
    {
        public static volatile bool done;
        static bool begun;

        // On the main thread, once the game data is loaded.
        public static void Begin()
        {
            if (begun) return;
            begun = true;
            if (Application.isEditor) { done = true; return; }
            var ready = new HashSet<Type>();
            foreach (var t in new[]
            {
                typeof(Sim.SimWorld), typeof(Sim.GameData), typeof(View.EffectsView), typeof(View.FighterView), typeof(View.ProjectilesView),
                typeof(View.StageView), typeof(View.SceneryStage), typeof(Feel.CombatFeel), typeof(View.CameraRig), typeof(GameLoop), typeof(GameUI),
            })
                try { RuntimeHelpers.RunClassConstructor(t.TypeHandle); ready.Add(t); }
                catch (Exception e) { Debug.LogWarning("[BrawlCircuit] code warm-up: " + t.Name + ": " + e.Message); }
            new Thread(() => Work(ready)) { IsBackground = true, Name = "Code warm-up", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work(HashSet<Type> ready)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int n = 0, left = 0;
            const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            try
            {
                foreach (var asm in new[] { typeof(Sim.SimWorld).Assembly, typeof(GameLoop).Assembly })
                    foreach (var t in asm.GetTypes())
                    {
                        if (t.ContainsGenericParameters || t.IsInterface) continue;
                        // (a "<>c" only makes itself: the lambdas' class)
                        if (t.TypeInitializer != null && !ready.Contains(t) && !t.Name.StartsWith("<>c", StringComparison.Ordinal)) { left++; continue; }
                        foreach (var m in t.GetMethods(All)) if (Compile(m)) n++;
                        foreach (var m in t.GetConstructors(All)) if (!m.IsStatic && Compile(m)) n++;
                    }
            }
            catch (Exception e) { Debug.LogWarning("[BrawlCircuit] code warm-up stopped: " + e.Message); }
            done = true;
            Debug.Log("[BrawlCircuit] code warm-up: " + n + " methods in " + clock.ElapsedMilliseconds + " ms, " + left + " classes left for later");
        }

        static bool Compile(MethodBase m)
        {
            if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0
                || (m.GetMethodImplementationFlags() & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime)) != 0) return false;
            try { return m.MethodHandle.GetFunctionPointer() != IntPtr.Zero; } // (Mono compiles it to answer; its PrepareMethod does nothing)
            catch { return false; }
        }
    }
}
