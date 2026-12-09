using System;

namespace BrawlCircuit.Sim
{
    // A cover between two menu screens (the main menu to the fighter select): it comes across, the screens are swapped
    // once while everything is covered, it leaves. No drawing and no Unity in it (Runtime/UI/GameUI.Title.cs draws the
    // same red sweep as the title's, or a fade with reduced motion; checked by Tests/Editor/MenuChecks.cs). While it's
    // Active the menus take no input, so a second click can't start it again or press what's under it.
    public sealed class ScreenWipe
    {
        public float time = 0.4f;   // across and away (the swap half way)
        Action swap;
        float t = -1;
        bool swapped;

        public bool Active => t >= 0;
        public bool Swapped => Active && swapped;

        // 0..1: how far the cover has come across, how far it has left (as MainMenuFlow.CoverIn / CoverOut).
        public float CoverIn => !Active ? 0 : swapped ? 1 : Clamp01(t / Half);
        public float CoverOut => !Active ? 1 : swapped ? Clamp01((t - Half) / Half) : 0;

        float Half => Math.Max(time, 1e-3f) * 0.5f;
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // Starts the cover; `swap` runs once, when the screen is fully covered. False (and nothing happens) if one is
        // already running.
        public bool Begin(Action swap)
        {
            if (Active) return false;
            this.swap = swap;
            t = 0;
            swapped = false;
            return true;
        }

        public void Tick(float dt)
        {
            if (!Active) return;
            t += Math.Max(0, dt);
            if (!swapped && t >= Half)
            {
                swapped = true;
                t = Half; // (a long frame: the way out still plays from its start)
                var s = swap;
                swap = null;
                s?.Invoke();
            }
            else if (swapped && t >= Half * 2) t = -1;
        }
    }
}
