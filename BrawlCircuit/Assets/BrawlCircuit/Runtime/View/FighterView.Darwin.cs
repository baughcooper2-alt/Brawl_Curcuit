// =============================================================================
// FighterView.Darwin.cs - Darwin the other way up: while his anti-gravity boots are on (Sim/Engine/Darwin.cs) his soles go to what
// holds him, the underside he hangs from or the wall he stands out from, and he turns over about his own middle to get there.
// Drawing only: his clips are made the right way up.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        Quaternion bootsTurn = Quaternion.identity;
        Vector2 bootsSole; // where his soles are, from his middle, past where they'd be standing up

        void BootsTurn(Fighter f, float dtFrames)
        {
            if (def.boots == null) return;
            var turn = Quaternion.identity;
            var sole = Vector2.zero;
            float half = (float)def.ecbH * 0.5f;
            bool on = f.state == FState.SPECIAL && def.boots.Is(f.move);
            if (on && f.move == def.boots.wall)
            {
                turn = Quaternion.AngleAxis(90 * f.facing, Vector3.forward);
                sole = new Vector2(f.facing * (float)def.ecbW, half);
            }
            else if (on)
            {
                turn = Quaternion.AngleAxis(180, Vector3.right);
                sole = new Vector2(0, half * 2);
            }
            float k = 1 - Mathf.Pow(on ? 0.74f : 0.66f, dtFrames);
            bootsTurn = Quaternion.Slerp(bootsTurn, turn, k);
            bootsSole = Vector2.Lerp(bootsSole, sole, k);
            if (!on && Quaternion.Angle(bootsTurn, turn) < 0.5f) { bootsTurn = turn; bootsSole = sole; return; }
            root.transform.localPosition += new Vector3(bootsSole.x, bootsSole.y, 0);
            root.transform.localRotation = bootsTurn * root.transform.localRotation;
        }
    }
}
