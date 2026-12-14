// Effects for the moves between the blows (EffectsView's part), so almost nothing a fighter does goes without one, the way
// Smash Ultimate dresses them:
//   * a strong grounded attack (a smash, a dash attack, a heavy tilt or special) kicks dust sharply out from the feet, away
//     from the way the blow goes, the frame it comes out (hit or miss), more and harder the heavier it is;
//   * rolls (a roll, a get-up roll, a tech roll, a ledge roll) throw dust back off the feet as they start and puff where they
//     stop; a spot dodge puffs both ways and flickers a pale ring round the body; getting up off the floor and climbing up
//     from a ledge puff dust out both sides;
//   * a grab let go of (grabRelease), a drop through a platform (drop) and leaving the respawn platform (respawnLeave).
// Presentation only.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color DodgeRing = new Color(0.82f, 0.92f, 1f);

        static bool Rolling(FState s) => s == FState.ROLL || s == FState.GETUP_ROLL || s == FState.TECH_ROLL || s == FState.LEDGE_ROLL;

        // Each tick, for each fighter (OnFighters, before it remembers their state): prev, last tick's state.
        void MotionFx(Fighter f, FState prev, float size, float puff)
        {
            if (!f.IsActive) return;
            float x = (float)f.x, y = (float)f.y, h = size * 15;
            AttackKick(f, size, puff);
            if (Rolling(f.state) && f.grounded)
            {
                // (the way they roll shows from the second frame: dust thrown back the other way)
                if (f.stateFrame == 2)
                {
                    float dir = f.vx > 0.05 ? 1 : f.vx < -0.05 ? -1 : f.facing;
                    SharpPuffs(x - dir * size * 0.5f, y, -dir, SizedCount(2, size), puff * 0.8f, 1.1f * size);
                }
            }
            else if (Rolling(prev) && f.grounded)
                FootPuffs(x, y, 0, SizedCount(2, size), puff * 0.7f, size * 0.5f);
            if (f.state == FState.SPOT_DODGE && prev != FState.SPOT_DODGE)
            {
                FootPuffs(x - size * 0.4f, y, -0.35f * size, SizedCount(2, size), puff * 0.7f, size * 0.3f);
                FootPuffs(x + size * 0.4f, y, 0.35f * size, SizedCount(2, size), puff * 0.7f, size * 0.3f);
                Ring(x, y + h * 0.5f, DodgeRing, h * 0.32f, 8);
            }
            bool fromFloor = prev == FState.KNOCKDOWN || prev == FState.DOWN_WAIT;
            if ((f.state == FState.GETUP && fromFloor) || (prev == FState.LEDGE_GETUP && f.state != FState.LEDGE_GETUP && f.grounded))
            {
                FootPuffs(x - size * 0.5f, y, -0.4f * size, SizedCount(2, size), puff * 0.8f, size * 0.4f);
                FootPuffs(x + size * 0.5f, y, 0.4f * size, SizedCount(2, size), puff * 0.8f, size * 0.4f);
            }
        }

        // The frame a strong grounded attack comes out: dust shoved out from the feet away from where its hitboxes go.
        void AttackKick(Fighter f, float size, float puff)
        {
            if (!f.grounded || f.charging || f.move == null || (f.state != FState.ATTACK && f.state != FState.SPECIAL)) return;
            var def = GameData.Character(f.charId);
            var m = def.Move(f.move);
            if (m == null || m.hitboxes.Count == 0) return;
            int first = int.MaxValue;
            double dmg = 0;
            int fwd = 0, bwd = 0;
            foreach (var hb in m.hitboxes)
            {
                if (hb.isGrab) continue;
                first = Mathf.Min(first, hb.start);
                dmg = System.Math.Max(dmg, hb.dmg);
                if (hb.x > def.height * 0.25) fwd++;
                else if (hb.x < -def.height * 0.25) bwd++;
            }
            if (f.stateFrame != first || dmg < 8) return;
            float k = Mathf.Clamp01(((float)dmg - 8) / 12f);
            int away = fwd > 0 && bwd == 0 ? -f.facing : bwd > 0 && fwd == 0 ? f.facing : 0;
            int n = SizedCount(2 + Mathf.RoundToInt(3 * k), size);
            float r = puff * (0.8f + 0.5f * k), speed = (1 + 1.4f * k) * size;
            float x = (float)f.x, y = (float)f.y;
            if (away != 0) SharpPuffs(x + away * size * 0.4f, y, away, n, r, speed);
            else
            {
                SharpPuffs(x - size * 0.5f, y, -1, n, r, speed);
                SharpPuffs(x + size * 0.5f, y, 1, n, r, speed);
            }
        }

        // The motion events (OnEvent): true if it drew one.
        bool MotionEvent(SimEvent e, float x, float y)
        {
            float size = MoveSize(e.port);
            switch (e.type)
            {
                case "grabRelease": // the hold broken: a puff between them (the art pack's, bursting both ways), a little flash
                    Flash(x + FacingOf(e) * size * 3, y + size * 7, Color.white, size * 2.2f, 6, 0.7f);
                    Sheet("grab-release", x + FacingOf(e) * HeightOf(e.port) * 0.3f, y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 1.6f, Color.white, false, 0, false, 1.2f, -3.6f);
                    SharpPuffs(x - size * 0.4f, y, -1, SizedCount(2, size), size * MoveDust * 0.7f, 1.0f * size);
                    SharpPuffs(x + size * 0.4f, y, 1, SizedCount(2, size), size * MoveDust * 0.7f, 1.0f * size);
                    return true;
                case "drop": // through a platform: a little puff off it
                    FootPuffs(x, y + 0.5f, 0, SizedCount(2, size), size * MoveDust * 0.6f, size * 0.5f);
                    return true;
                case "respawnLeave": // off the respawn platform: the art pack's pad powering down in their colour, a sparkle and a ring
                    Sheet("respawn-leave", x, y - 1.2f, 17, PlayerTint(e.port, 0.45f), false, 0, false, 1, -3.3f);
                    Ring(x, y, Color.white, size * 4, 12, true);
                    Sparks(x, y, new Color(0.85f, 0.95f, 1f), 8, 1.2f, 16);
                    return true;
            }
            return false;
        }
    }
}
