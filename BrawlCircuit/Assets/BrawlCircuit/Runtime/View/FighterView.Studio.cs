// =============================================================================
// FighterView.Studio.cs - what the Move Lab's STUDIO (Runtime/Arena/MoveStudio.cs) needs of a fighter's view: it builds
// one as a puppet (never updated by a match) and poses its bones itself; and the custom animations a match plays
// ("custom::<fighter>/<name>", Sim/Data/CustomAnims.cs), baked onto this skeleton once each (CustomClips.Bake).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        float bodyHeight = 1; // the height the model was fitted to (game units)

        public float BodyHeight => bodyHeight;
        // the body's height in the model's own units (custom animations' offsets are shares of it)
        public float BodyLocalHeight => body != null ? bodyHeight / Mathf.Max(1e-5f, Mathf.Abs(body.transform.localScale.y)) : 1;
        public Transform ModelRoot => body != null ? body.transform : null;
        public ModelProfile Profile => stanceProfile;
        public Dictionary<string, Transform> Bones => bones;

        // A clip by name or ref, as a match would play it on this body.
        public GlbClip ResolveClip(string name) => ClipOf(name);

        // A clip's cached copy dropped (a custom animation changed: baked again next time).
        public void ForgetClip(string name)
        {
            if (name != null) sharedClips.Remove(name);
        }

        // A state's clip (idle, walk...), as this view plays it.
        public string StateClipName(string state) => rig != null && rig.states.TryGetValue(state, out var c) ? c : null;

        // Drawn on its own: no name tag, shield or platform.
        public void StudioSetup()
        {
            root.SetActive(true);
            if (tag != null) tag.gameObject.SetActive(false);
            if (shield != null) shield.SetActive(false);
            if (plat != null) plat.SetActive(false);
        }

        // Every bone back where the model has it.
        public void RestPose()
        {
            foreach (var r in rest.Values)
            {
                if (r.t == null) continue;
                r.t.localPosition = r.p;
                r.t.localRotation = r.r;
                r.t.localScale = r.s;
            }
        }

        // --- hands open / shut -------------------------------------------------------------------------------------------
        // 2: finger bones (ModelProfile.fistCurl: each hand curls, any amount), 1: a fists shape in the model (both hands at
        // once, open or shut), 0: neither (the hands can't change).
        public int HandKind
        {
            get
            {
                if (fistCurl.Count > 0) return 2;
                if (fistMesh == null && body != null) { fistMesh = Meshes("fists"); openHands = Meshes("hands"); }
                return fistMesh != null && fistMesh.Length > 0 ? 1 : 0;
            }
        }

        // Does it make fists in attacks anyway (ModelProfile.fists "all" / "attack")?
        public bool FistsInAttacks => fistStates.Contains("all") || fistStates.Contains("attack");

        // One hand's fingers curled (side ".r" / ".l", 0 open .. 1 shut), from their rest pose like the profile's own fists.
        public void CurlHand(string side, float k)
        {
            int i = side == ".l" ? 0 : 1; // (fistCurl's hands: .l then .r)
            if (i >= fistCurl.Count) return;
            foreach (var c in fistCurl[i])
                if (ViewBoneRest(c.bone, out var r)) Turn(r, c, Mathf.Clamp01(k));
        }

        public List<Transform> FingerBones()
        {
            var list = new List<Transform>();
            foreach (var hand in fistCurl) foreach (var c in hand) if (ViewBoneRest(c.bone, out var r) && r.t != null) list.Add(r.t);
            return list;
        }

        // The fists shape shown in place of the open hands (or not).
        public void ShowFists(bool fist)
        {
            if (fistMesh == null && body != null) { fistMesh = Meshes("fists"); openHands = Meshes("hands"); }
            if (fistMesh == null || fistMesh.Length == 0) return;
            foreach (var r in fistMesh) if (r != null) r.enabled = fist;
            foreach (var r in openHands) if (r != null) r.enabled = !fist;
        }

        // A custom move playing now, and how shut its hands are on its frame (null: none or no hand keys). Used by the fists
        // code in UpdateViewBones so the animation's own open / shut hands win over the profile's fists.
        double? CustomGrip(string part)
        {
            if (appliedClip == null || curKey == null || !curKey.StartsWith("move:")) return null;
            if (!CustomAnims.IsRef(appliedClip.name, out string fighter, out string anim)) return null;
            return CustomAnims.Get(GameData.Dir, fighter, anim)?.Grip(part, appliedT * 60);
        }

        GlbClip BakeCustom(string name)
        {
            if (body == null || !CustomAnims.IsRef(name, out string fighter, out string anim)) return null;
            var a = CustomAnims.Get(GameData.Dir, fighter, anim);
            if (a == null || a.baseClip == null || a.baseClip.StartsWith("custom::")) return null;
            var baseClip = ClipOf(a.baseClip);
            if (baseClip == null) return null;
            return CustomClips.Bake(a, baseClip, bones, Bone, body.transform, BodyLocalHeight, name,
                                    fistCurl.Count > 0 ? CurlHand : (System.Action<string, float>)null, FingerBones());
        }
    }
}
