// =============================================================================
// FighterView.Briggs.cs - what's particular to Briggs on screen, drawn from the sim's state (Sim/Engine/Briggs.cs):
//   * whoever's in the crate on his back: head down in it, only their legs out of the top, kicking (the sim holds them at its rim)
//   * whoever he takes under the floor with him: gone with him till he comes up
//   * his own faces, over the ones everybody has
// The things he pulls out (rail, dynamite, cart, nugget, lunch) are bones his clips carry (tools/fighters/briggs/gear.py). His boulders
// and carts out on their own: ProjectilesView. The dirt, the ridge he digs and the ball of rock: EffectsView.Briggs.cs. Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly FighterView[] onStage = new FighterView[16]; // the match's fighters by port (whose crate is it?)
        float crated;                                                 // how far into it they are, 0..1
        Transform crateSpine;
        Vector3 crateSpineScale;

        // Under the floor with him: nothing of either of them to see.
        static bool TakenUnder(Fighter f, Fighter partner)
        {
            if (partner == null || partner.move == null || partner.state != FState.THROW || (f.state != FState.THROWN && f.state != FState.GRABBED)) return false;
            var pd = GameData.Character(partner);
            var m = pd?.briggs != null ? pd.Move(partner.move) : null;
            return m?.hidden != null && partner.stateFrame >= m.hidden[0] && partner.stateFrame <= m.hidden[1];
        }

        // How far into his crate whoever he's got is, this frame of his move.
        static float CrateDepth(Fighter f, Fighter partner, float sub)
        {
            if (partner == null || partner.state != FState.THROW || (f.state != FState.THROWN && f.state != FState.GRABBED)) return 0;
            var pd = GameData.Character(partner);
            if (pd?.briggs == null || !SimWorld.Crated(pd, partner.move)) return 0;
            float t = partner.stateFrame + sub;
            switch (partner.move)
            {
                case "cargoForward": return 1 - Mathf.SmoothStep(0, 1, (t - 8) / 5);
                case "cargoBack": return 1 - Mathf.SmoothStep(0, 1, (t - 24) / 4);
                case "cargoDown": return t < 40 ? 1 : 0;
                case "cargoUp": return t < 48 ? 1 : 0;
                default: return Mathf.SmoothStep(0, 1, (t - 12) / 8);
            }
        }

        // Where the top of the crate is (stage space), and the way it opens. Measured on the crate itself ("pack": its z runs up the
        // crate): the rocks ("ore") sink to its floor when it's emptied, so they can't say which way is up.
        static readonly Vector3 CrateRim = new Vector3(0, 0.135f, 0.15f);
        bool CrateMouth(out Vector3 at, out Vector3 up)
        {
            at = up = default;
            if (!bones.TryGetValue("pack", out var pack)) return false;
            at = ToStage(pack.TransformPoint(CrateRim));
            up = (at - ToStage(pack.TransformPoint(CrateRim - Vector3.forward * 0.2f))).normalized;
            return true;
        }

        // The middle of the body as it's drawn now (world space): what a ball of rock is packed round.
        public static bool MiddleOf(int port, out Vector3 at)
        {
            at = default;
            var v = port >= 0 && port < onStage.Length ? onStage[port] : null;
            Transform hips = v?.Bone("hips"), chest = v?.Bone("chest") ?? v?.Bone("head");
            if (hips == null || chest == null) return false;
            at = (hips.position + chest.position) * 0.5f;
            return true;
        }

        void CrateRestore()
        {
            if (crateSpine != null) { crateSpine.localScale = crateSpineScale; crateSpine = null; }
        }

        // Turned over into the crate: their hips at its rim, what's below them out of sight in it, their legs going.
        void InTheCrate(Fighter f, Fighter partner, float time)
        {
            float to = CrateDepth(f, partner, subFrame);
            crated = to;
            if (to <= 0.001f || !isModel || partner.port < 0 || partner.port >= onStage.Length) return;
            var holderView = onStage[partner.port];
            if (holderView == null || !holderView.CrateMouth(out var rim, out var up) || !bones.TryGetValue("hips", out var hips)) return;
            var yaw = root.transform.localRotation;
            float tip = Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
            tip *= Mathf.Lerp(0.4f, 1, Mathf.Abs(tip) / 90); // (the crate leans, and so do they: a little as he walks, clear of his head; all the way when he's down)
            float struggle = PostFxCalm ? 0 : Mathf.Sin(time * 9.5f) * 7;
            pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.Euler(0, 0, (180 * -partner.facing) * to - (tip - struggle) * to) * yaw * Quaternion.Slerp(pivot.localRotation, Quaternion.identity, to);
            if (to > 0.75f && bones.TryGetValue("spine", out var spine)) // (their top half is down in it, whoever they are and however long)
            {
                crateSpine = spine;
                crateSpineScale = spine.localScale;
                spine.localScale = Vector3.one * 0.02f;
            }
            // their legs straight up out of it, clear of his head, scissoring; the knees give as they come forward
            var stage = root.transform.parent;
            var away = Quaternion.Euler(0, 0, -tip) * Vector3.up;
            float w = time * 15, legs = 0;
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "l" : "r";
                if (!bones.TryGetValue("upperleg" + s, out var ul) || !bones.TryGetValue("lowerleg" + s, out var ll)) continue;
                bones.TryGetValue("foot" + s, out var ft);
                float swing = Mathf.Sin(w + i * Mathf.PI), bend = 0.5f + 0.5f * Mathf.Sin(w + i * Mathf.PI + 1.1f);
                Aim(ul, ll.position, swing * 26 - 8);
                if (ft != null) { Aim(ll, ft.position, swing * 26 - 8 - bend * 42); legs = Mathf.Max(legs, Vector3.Distance(ToStage(ul.position), ToStage(ll.position)) + Vector3.Distance(ToStage(ll.position), ToStage(ft.position))); }
            }
            // a bone turned so what hangs from it points `deg` from straight out of the crate (the way he faces: forward)
            void Aim(Transform bone, Vector3 end, float deg)
            {
                var want = stage.TransformDirection(Quaternion.Euler(0, 0, -deg * partner.facing) * away);
                bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(end - bone.position, want), to) * bone.rotation;
            }
            if (legs > 0) rim += away * Mathf.Clamp((5.5f - legs) * 0.3f, 0, 0.7f); // (short legs: not so deep in it)
            root.transform.localPosition += (rim - ToStage(hips.position)) * to;
        }

        // His own faces: how fast he gets there, or 0 for the usual one. A good-natured tough: the half smile, heavy lids; teeth when he
        // strains or when something's about to blow up.
        float BriggsFace(Fighter f, MoveDef m, float time)
        {
            float t = f.stateFrame;
            void Heave(float k) { Grit(k); Lids(0.55f); F(Cheek, 0.6f); }
            void Glee(float k) { F(Smile, k); F(BrowUp, 0.7f * k); F(Cheek, 0.4f); F(Jaw, 0.45f * k); Lids(-0.08f); }
            void Braced() { Lids(1); F(BrowDown, 0.6f); F(Cheek, 0.8f); F(LipUp, 0.5f); }
            switch (f.move)
            {
                case "uthrow": // over his shoulder; then off for a walk, very pleased
                    if (t < 22) { Heave(1); return 0.4f; }
                    F(Smile, 0.8f); F(BrowCock, 0.7f); F(Cheek, 0.3f); Lids(0.3f);
                    return 0.12f;
                case "cargoUp": // the detonator: the grin gets wider, then eyes shut at the bang
                    if (t < 40) { F(Smile, Mathf.Clamp01(0.4f + t / 40)); F(BrowDown, 0.5f); F(BrowCock, 0.8f); F(LipUp, 0.4f); Lids(0.25f); return 0.2f; }
                    if (t < 66) { Braced(); return 0.7f; }
                    Lids(0.5f); F(BrowSad, 0.5f); F(Jaw, 0.4f);
                    return 0.2f;
                case "usmash":
                    if (f.charging || t < 17) { F(Smile, 0.9f); F(BrowDown, 0.6f); F(LipUp, 0.5f); return 0.3f; }
                    if (t < 40) { Braced(); return 0.6f; }
                    return 0;
                case "nspecial": case "boulderPush": case "super2":
                    Heave(1);
                    if (f.move == "boulderPush") F(LipDown, 0.5f + 0.3f * Mathf.Sin(time * 20));
                    return 0.35f;
                case "cartRide": // wind in his face
                    F(Jaw, 0.6f + 0.12f * Mathf.Sin(time * 18)); F(Smile, 1); F(BrowUp, 0.4f); F(Cheek, 0.5f); Lids(0.1f);
                    return 0.3f;
                case "tauntLeft": // digging, digging... gold!
                    if (t < 62) { F(BrowDown, 0.8f); F(LipUp, 0.4f); Lids(0.3f); return 0.25f; }
                    Glee(1); F(Iris, 0.5f);
                    return 0.4f;
                case "tauntSide":
                    if (t < 20) { F(BrowCock, 0.8f); Lids(0.2f); return 0.2f; }
                    if (t < 100) { Glee(1); return 0.3f; }
                    F(Smile, 0.7f); Lids(0.55f); // pocketed, and nobody saw
                    return 0.2f;
                case "tauntUp": // looking about by the light of his lamp
                    F(BrowCock, 0.9f); faceTo[LidL] = 0.55f; faceTo[LidR] = 0.05f; F(Narrow, 0.3f);
                    return 0.2f;
                case "tauntDown": // lunch
                {
                    bool bite = t > 60 && t < 176 && (t - 62) % 36 < 8;
                    if (t < 50) { F(Smile, 0.4f); Lids(0.3f); return 0.2f; }
                    if (bite) { F(Jaw, 1); F(BrowUp, 0.5f); return 0.6f; }
                    F(Jaw, 0.14f + 0.14f * Mathf.Sin(time * 16)); F(Smile, 0.35f); F(Cheek, 0.7f); Lids(1);
                    return 0.4f;
                }
            }
            return 0;
        }
    }
}
