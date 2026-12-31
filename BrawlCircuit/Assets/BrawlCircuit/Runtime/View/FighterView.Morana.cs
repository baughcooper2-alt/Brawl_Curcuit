// =============================================================================
// FighterView.Morana.cs - Morana's own touches on her model (CharacterDef.morana; Sim/Engine/Morana.cs):
//   * The clips the rules swap under her: spraying (standing, walking either way, in the air), on top of somebody, the needle in, flying,
//     and the tank filling for as long as her Final Smash takes.
//   * Her mask: a part of the model of its own, worn pushed up on top of her head. Her left hand (the right one is the gun's) pulls it down for the neutral air
//     and before she's in gas of her own, her Final Smash included, and pushes it up again after (the clip Morana_MaskDown, laid over whatever she's doing).
//     When the rules take it off her, it flies off and falls; it's back with a new life.
//   * Her tank: its glass (Morana_Tank) is as full as she has gas and resin left, the top of it level however she holds it; empty when both are gone.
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
        // the mask: 0 up on her head .. 1 over her face; which way it's going, how far through that, how much of it is her arm's doing; frames since she last needed it down
        const float MaskTaken = 9 / 30f, MaskOn = 17 / 30f; // (Morana_MaskDown: her claws have it; it's on)
        static readonly string[] MaskArm = { "shoulder.l", "upperarm.l", "lowerarm.l", "hand.l", "index1.l", "index2.l", "index3.l", "middle1.l", "middle2.l", "middle3.l", "thumb1.l", "thumb2.l", "thumb3.l" };
        static readonly string[] MaskRides = { "mask", "mandible.l", "mandible.r" };
        bool maskDown;
        float maskT = 1, maskArm, maskRate, maskIdle = 999;
        readonly Dictionary<Transform, (Vector3 p, Quaternion r, Vector3 s)> maskWas = new Dictionary<Transform, (Vector3, Quaternion, Vector3)>(), maskPose = new Dictionary<Transform, (Vector3, Quaternion, Vector3)>();

        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> maskFrom = new Dictionary<Transform, (Vector3, Quaternion)>();

        Renderer tank;
        float tankFull = -1, tankTilt, tankTiltV, tankX, tankVX;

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
            if (!puppet && showClip == null && !off) WearMask(f, dtFrames);
            FillTank(f, dtFrames);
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

        // Can her left hand leave what it's doing for it?
        bool MaskHandFree(Fighter f)
        {
            switch (f.state)
            {
                case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID: case FState.TURN: case FState.CROUCH:
                case FState.JUMP_SQUAT: case FState.LANDING: case FState.AIR: case FState.FALL_SPECIAL: return true;
                case FState.AIR_ATTACK: return f.move == "nair";
                case FState.SPECIAL: return f.move == "nspecial" || f.move == def.morana.fume || f.move == def.morana.fumeEnd || f.move == "uspecial" || def.breaker != null && f.move == def.breaker.move;
            }
            return false;
        }

        void WearMask(Fighter f, float dtFrames)
        {
            if (!rig.states.TryGetValue("maskDown", out var name) || ClipOf(name) is not GlbClip clip || Bone("head") is not Transform head || Bone("mask") is not Transform mask) return;
            if (f.state == FState.RESPAWN) { maskDown = false; maskT = 1; maskArm = 0; maskIdle = 999; }
            bool nair = f.state == FState.AIR_ATTACK && f.move == "nair", need = nair || f.ownGas;
            maskIdle = need ? 0 : maskIdle + dtFrames;
            bool want = maskIdle < 40, free = MaskHandFree(f);
            if (want != maskDown && maskT >= 1 && free && (want || !nair))
            {
                maskDown = want;
                maskT = 0;
                maskRate = nair ? 1 / 14f : want ? 1 / 24f : 1 / 30f; // (over her face by the time the needle comes round)
            }
            if (maskT < 1) maskT = Mathf.Min(1, maskT + dtFrames * maskRate);
            maskArm = Mathf.MoveTowards(maskArm, maskT < 1 && free ? 1 : 0, dtFrames / 4f);
            float at = maskDown ? maskT : 1 - maskT; // (up again is the same thing backwards)
            if (at <= 0 && maskArm <= 0) return;     // (every clip has it up already)

            // what the clip has there, read off her own bones and put back
            maskWas.Clear();
            foreach (var b in bones.Values) if (b != null) maskWas[b] = (b.localPosition, b.localRotation, b.localScale);
            clip.Apply(bones, 0);
            var head0 = head.localRotation;
            maskFrom.Clear();
            foreach (var n in MaskRides) if (Bone(n) is Transform b) maskFrom[b] = (b.localPosition, b.localRotation);
            clip.Apply(bones, at * clip.duration);
            maskPose.Clear();
            foreach (var n in MaskRides) if (Bone(n) is Transform b) maskPose[b] = (b.localPosition, b.localRotation, b.localScale);
            foreach (var n in MaskArm) if (Bone(n) is Transform b) maskPose[b] = (b.localPosition, b.localRotation, b.localScale);
            var nod = Quaternion.Inverse(head0) * head.localRotation;
            var hand = Bone("hand.l");
            Vector3 grip = hand != null ? head.InverseTransformPoint(hand.position) : Vector3.zero;
            Quaternion held = hand != null ? Quaternion.Inverse(head.rotation) * hand.rotation : Quaternion.identity;
            foreach (var kv in maskWas) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; kv.Key.localScale = kv.Value.s; }

            foreach (var n in MaskRides)
                if (Bone(n) is Transform b && maskPose.TryGetValue(b, out var to))
                {
                    if (b == mask) { b.localPosition = to.p; b.localRotation = to.r; b.localScale = to.s; continue; }
                    // (her pincers go on opening and shutting as her own clip has them, from where they come out through the mask's holes)
                    b.localPosition += to.p - maskFrom[b].p;
                    b.localRotation *= Quaternion.Inverse(maskFrom[b].r) * to.r;
                }
            // the arm: in as it reaches for it, out once it has let go
            float arm = maskArm * Mathf.SmoothStep(0, 1, Mathf.Min(at / (MaskTaken * 0.7f), (1 - at) / ((1 - MaskOn) * 0.8f)));
            if (arm <= 0 || hand == null) return;
            head.localRotation *= Quaternion.Slerp(Quaternion.identity, nod, arm);
            foreach (var n in MaskArm)
                if (Bone(n) is Transform b && maskPose.TryGetValue(b, out var to)) b.localRotation = Quaternion.Slerp(b.localRotation, to.r, arm);
            // (her head isn't where the clip had it: the hand goes where the mask really is)
            float hold = arm * Mathf.SmoothStep(0, 1, Mathf.Min(at / MaskTaken, (1 - at) / (1 - MaskOn)) * 1.6f);
            CustomClips.Reach(Bone("upperarm.l"), Bone("lowerarm.l"), hand, Vector3.Lerp(hand.position, head.TransformPoint(grip), hold));
            hand.rotation = Quaternion.Slerp(hand.rotation, head.rotation * held, hold);
        }

        // How much is left on her back, its top level in the world and slopping after her. (Seen in a menu, she's full.)
        void FillTank(Fighter f, float dtFrames)
        {
            if (tank == null)
            {
                foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.StartsWith("Morana_Tank")) tank = r;
                if (tank == null) return;
            }
            var s = def.morana;
            if (Bone("tank") is not Transform top || Bone("sting") is not Transform end) return;
            // two thirds of it is gas, the last third her resin: at nothing of either there's nothing in it
            float full = puppet || showClip != null ? 1 : 0.67f * Mathf.Clamp01(f.gas / (float)s.tank) + 0.33f * Mathf.Clamp01(f.resin / (float)Mathf.Max(1, s.resin));
            tankFull = tankFull < 0 || full > tankFull ? full : Mathf.MoveTowards(tankFull, full, 0.01f * dtFrames);
            // the glass: from 0.082 to 0.245 metres down the barrel, 0.0975 across at the widest (barrel.py)
            var along = (end.position - top.position).normalized;
            float k = Mathf.Abs(top.lossyScale.y), high = k * (0.082f * Mathf.Abs(along.y) + 0.092f * Mathf.Sqrt(Mathf.Max(0, 1 - along.y * along.y)));
            var mid = top.position + along * (0.1635f * k);
            if (dtFrames > 0)
            {
                float v = Mathf.Clamp((mid.x - tankX) / dtFrames, -4, 4);
                tankTiltV += (-(v - tankVX) * 0.16f - tankTilt * 0.06f) * dtFrames;
                tankTiltV *= Mathf.Pow(0.90f, dtFrames);
                tankTilt = Mathf.Clamp(tankTilt + tankTiltV * dtFrames, -0.5f, 0.5f);
                tankX = mid.x;
                tankVX = v;
            }
            float y = mid.y + Mathf.Lerp(-high * 1.02f, high * 1.04f, tankFull);
            foreach (var m in tank.sharedMaterials) m.SetVector("_Level", new Vector4(mid.x, y, tankTilt * Mathf.Min(1, 4 * tankFull * (1 - tankFull)), k * 0.010f));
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
