// =============================================================================
// FighterView.Morana.cs - Morana's own touches on her model (CharacterDef.morana; Sim/Engine/Morana.cs):
//   * The clips the rules swap under her: spraying (standing, walking either way, in the air), on top of somebody, the needle in, flying,
//     and the tank filling for as long as her Final Smash takes.
//   * Her mask: a part of the model of its own. When the rules take it off her, it flies off her face and falls; it's back on with a new life.
//   * Her claws' trails: a line for each claw, bright yellow in the wide one of the arm.
//   * Whoever she lets go of after the needle: down to their knees, then lying there until the rules let them up.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly string[,] NeedleBones = { { "sting", "tank" } }, MuzzleBones = { { "muzzle", "gun" } }, HoseBones = { { "line.04", "line.02" } };
        static readonly string[] ClawTips = { "index3", "middle3", "thumb3" };
        static readonly Color ClawCore = new Color(1f, 0.98f, 0.62f);

        List<Renderer> maskParts;
        bool maskOff;
        GameObject maskFlying;
        readonly List<Mesh> maskMeshes = new List<Mesh>();
        Vector3 maskVel, maskSpin;
        float maskAge, maskFloor;

        // The clips the game swaps for what she's doing.
        bool MoranaSel(Fighter f, float time, float fr, out Sel sel)
        {
            sel = default;
            if (def.morana == null || f.state != FState.SPECIAL && f.state != FState.THROW) return false;
            var s = def.morana;
            float total = Mathf.Max(1, def.Move(f.move)?.total ?? 1);
            if (f.move == s.fume)
            {
                float v = (float)f.vx * f.facing;
                sel = !f.grounded ? State("nspecialAir", true, time) : Mathf.Abs(v) < 0.05f ? State("nspecialHold", true, time) : State(v > 0 ? "nspecialWalk" : "nspecialWalkBack", true, time * 1.42f);
            }
            else if (f.move == s.fumeEnd) sel = State("nspecialEnd", false, Mathf.Min(1, fr / total));
            else if (f.move == "fumeDry") sel = State("nspecialDry", false, Mathf.Min(1, fr / total));
            else if (f.move == s.pin) sel = State("sspecialHold", true, time);
            else if (f.move == s.off) sel = State("sspecialEnd", false, Mathf.Min(1, fr / total));
            else if (f.move == "super1") sel = fr <= 16 ? State("inject", false, fr / 150) : State("injectOut", false, Mathf.Lerp(104, 150, (fr - 16) / (total - 16)) / 150); // (missed: straight to pulling it out)
            else if (f.move == "super1Hold") sel = State("inject", false, Mathf.Min(1, (12 + fr) / 150));
            else if (f.move == "uspecial" && fr >= 21) sel = State(fr < 81 ? "uspecialFly" : "fallSpecial", true, time);
            else if (f.move == "uspecial") sel = new Sel { key = "move:uspecial", clip = rig.moves.TryGetValue("uspecial", out var up) ? up.clip : null, value = fr / 26 };
            else if (def.breaker != null && f.move == def.breaker.move)
                sel = fr < 36 ? State("final", false, fr / 36) : fr < s.final.grown ? State("finalHold", true, time) : fr < s.final.burst ? State("finalLast", true, time) : State("finalBurst", false, Mathf.Min(1, (fr - s.final.burst) / (total - s.final.burst)));
            else return false;
            return sel.clip != null;
        }

        // Anyone she has let go of after the needle (Fighter.sunk): their knees go, they fall on their back, and there they stay.
        Sel SunkSel(Fighter f, float time, float fr)
        {
            float fall = f.sunk - 22;
            if (fr < fall) return State("crouch", false, Mathf.Min(1, fr / 12) * (crouchPlay ? 1 : 0.3f));
            return fr < f.sunk ? State("lieDown", false, Mathf.Min(1, (fr - fall) / 22)) : State("lie", true, time);
        }

        // After the pose.
        void MoranaLook(Fighter f, float dtFrames)
        {
            if (def.morana == null || body == null) return;
            if (maskParts == null)
            {
                maskParts = new List<Renderer>();
                foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.StartsWith("Morana_Mask") || r.name.StartsWith("Morana_Lens")) maskParts.Add(r);
            }
            bool off = !puppet && showClip == null && f.unmasked;
            if (off != maskOff)
            {
                if (off) ThrowMask(f);
                maskOff = off;
            }
            foreach (var r in maskParts) if (r.enabled == off) r.enabled = !off;
            if (maskFlying == null) return;
            maskAge += dtFrames;
            maskVel.y -= 0.10f * dtFrames;
            var t = maskFlying.transform;
            var at = t.localPosition + maskVel * dtFrames;
            if (at.y < maskFloor && maskVel.y < 0) { at.y = maskFloor; maskVel = new Vector3(maskVel.x * 0.5f, -maskVel.y * 0.35f, 0); maskSpin *= 0.4f; }
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(maskSpin * dtFrames) * t.localRotation;
            t.localScale = Vector3.one * Mathf.Clamp01((150 - maskAge) / 12);
            if (maskAge >= 150) DropMask();
        }

        // The mask as it is on her this moment, let go of: the same meshes, out of her hands.
        void ThrowMask(Fighter f)
        {
            DropMask();
            if (!body.activeInHierarchy) return;
            Vector3 mid = Vector3.zero;
            foreach (var r in maskParts) mid += r.bounds.center / maskParts.Count;
            maskFlying = new GameObject("Morana's mask");
            maskFlying.transform.SetParent(root.transform.parent, false);
            maskFlying.transform.position = mid;
            foreach (var r in maskParts)
            {
                var mesh = new Mesh { name = "mask" };
                ((SkinnedMeshRenderer)r).BakeMesh(mesh, true);
                maskMeshes.Add(mesh);
                var part = new GameObject(r.name);
                part.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                part.transform.localScale = r.transform.lossyScale;
                part.transform.SetParent(maskFlying.transform, true);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            }
            maskAge = 0;
            maskVel = new Vector3(-f.facing * 0.9f, 2.0f, -0.05f);
            maskSpin = new Vector3(3, 5, f.facing * 11);
            maskFloor = f.grounded ? (float)f.y + 1.2f : -9999;
        }

        void DropMask()
        {
            if (maskFlying != null) Object.Destroy(maskFlying);
            maskFlying = null;
            foreach (var m in maskMeshes) Object.Destroy(m);
            maskMeshes.Clear();
        }

        // A line for each claw of the hand that swings (the wide trail is the arm's). False: it isn't a hand of hers.
        bool ClawTrails(Strike st, float width, float dtFrames)
        {
            if (def.morana == null || st.end == null || !st.end.name.StartsWith("hand.")) return false;
            string side = st.end.name.Substring(4);
            for (int i = 0; i < accents.Length && i < ClawTips.Length; i++)
            {
                var claw = Bone(ClawTips[i] + side);
                if (claw == null) return false;
                accents[i].Style = "clean";
                accents[i].color = ClawCore;
                accents[i].rim = trail.rim;
                accents[i].hot = 0;
                accents[i].life = trail.life * 0.85f;
                accents[i].StepStreak(true, claw.position + (claw.position - claw.parent.position) * 1.2f + Vector3.back * 0.4f, st.from.position, width, dtFrames);
            }
            return true;
        }
    }
}
