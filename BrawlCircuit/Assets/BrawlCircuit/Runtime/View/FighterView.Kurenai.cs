// =============================================================================
// FighterView.Kurenai.cs - Kurenai's own touches on her model (CharacterDef.kurenai; Sim/Engine/Kurenai.cs):
//   * The copies she leaves: her body frozen as it was (a snapshot of the mesh, FoxCopy.shader), standing a while, then coming apart.
//     Phantom Step, the fox behind you, the three clones, and the red trail of herself while her spirit fire burns.
//   * Her ghost (Fighter.ghostOn): the same body posed a second time each frame, see-through and red, doing its own move where the rules
//     have it. And over her head the moon in her sword: how much is in it, or how long the ghost has left.
//   * The sword as what she strikes with, so the swing trails and glints follow the blade, longer while the fire burns.
//   * Her faces, move by move (docs/kurenai-motion.md): calm, then sharp for as long as the cut lasts, then calm again.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly Dictionary<int, FighterView> foxes = new Dictionary<int, FighterView>();
        // Her view in this match, by port (null: she isn't there).
        public static FighterView Fox(int port) => foxes.TryGetValue(port, out var v) && v.body != null ? v : null;

        // Her body as it was at one moment, placed as it was in the match.
        class FoxPose { public Mesh[] mesh; public Matrix4x4[] at; public Vector3 from; public bool shared; }
        class FoxCopy { public FoxPose pose; public float age, stay, go, alpha, flat; public Color tint; public float y; }

        static readonly int FoxTex = Shader.PropertyToID("_MainTex"), FoxTint = Shader.PropertyToID("_Tint"), FoxFlat = Shader.PropertyToID("_Flat"), FoxGone = Shader.PropertyToID("_Gone"),
            FoxLow = Shader.PropertyToID("_Low"), FoxTall = Shader.PropertyToID("_Tall");
        static readonly Color FoxRed = new Color(1f, 0.16f, 0.24f);
        static Material foxMat;
        SkinnedMeshRenderer[] foxSmrs;
        MaterialPropertyBlock foxBlock;
        readonly List<FoxCopy> foxCopies = new List<FoxCopy>();
        readonly Stack<Mesh[]> foxSpare = new Stack<Mesh[]>();
        readonly Dictionary<(int shot, int pose, int facing), FoxPose> clonePoses = new Dictionary<(int, int, int), FoxPose>();
        // What each of the three clones is doing as it goes by: a move of hers, a few frames of it.
        static readonly (string move, int[] frames)[] CloneActs = { ("fair", new[] { 5, 8, 10, 13 }), ("phantomCut", new[] { 4, 7, 9, 13 }), ("fsmash", new[] { 12, 16, 18, 22 }) };
        // What the copies are drawn with: ordinary objects, so every camera sees them (the match's, a cut scene's, the photo's). One is
        // free again when it wasn't placed on this frame.
        class FoxSlot { public GameObject go; public MeshFilter mesh; public MeshRenderer look; public int frame = -1; }
        readonly List<FoxSlot> foxSlots = new List<FoxSlot>();
        GameObject foxBlade;
        float foxTrail;

        FoxPose Snapshot()
        {
            foxSmrs ??= body.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            var p = new FoxPose { mesh = foxSpare.Count > 0 ? foxSpare.Pop() : new Mesh[foxSmrs.Length], at = new Matrix4x4[foxSmrs.Length], from = root.transform.localPosition };
            var home = root.transform.parent.worldToLocalMatrix;
            for (int i = 0; i < foxSmrs.Length; i++)
            {
                var s = foxSmrs[i];
                if (s == null || !s.enabled || s.sharedMesh == null) continue;
                p.mesh[i] ??= new Mesh { name = "fox copy" };
                s.BakeMesh(p.mesh[i], true);
                p.at[i] = home * s.transform.localToWorldMatrix; // (a bake that minds the scale leaves it to be put back on)
            }
            return p;
        }

        // A copy of her as she is on screen now: it stands `stay` frames, then comes apart over `go`.
        public void LeaveCopy(float stay, float go, float alpha = 0.72f, float flat = 0, Color? tint = null)
        {
            if (!isModel || body == null || !body.activeInHierarchy) return;
            foxCopies.Add(new FoxCopy { pose = Snapshot(), stay = stay, go = go, alpha = alpha, flat = flat, tint = tint ?? Color.white, y = root.transform.localPosition.y });
        }

        // One of the three, `age` frames into its run, at (x, y) in the match.
        public void DrawClone(int shot, float age, float life, float x, float y, int facing)
        {
            if (!isModel || body == null) return;
            shot = Mathf.Clamp(shot, 0, CloneActs.Length - 1);
            int i = Mathf.Clamp((int)(age / 4f), 0, CloneActs[shot].frames.Length - 1);
            var p = ClonePose(shot, i, facing);
            if (p == null) return;
            float feet = y - (float)def.height * 0.45f, gone = Mathf.Clamp01((age - life + 7) / 7f);
            DrawFox(p, new Vector3(x, feet, 0) - p.from, 0.86f * Mathf.Clamp01(age / 2f + 0.3f), 0.12f, new Color(1f, 0.62f, 0.64f), gone, feet);
        }

        FoxPose ClonePose(int shot, int i, int facing)
        {
            if (clonePoses.TryGetValue((shot, i, facing), out var p)) return p;
            var (move, frames) = CloneActs[shot];
            var mv = def.Move(move);
            if (mv == null) return null;
            // pose the model at that frame, take it, and put every bone back (as StrikeFor does)
            var sel = MoveSel(move, mv, facing, frames[i]);
            var clip = sel.clip != null && animSource != null ? ClipOf(sel.clip) : null;
            if (clip == null) return null;
            var saved = new List<(Transform t, Vector3 p, Quaternion r, Vector3 sc)>();
            var keptShift = rootShift;
            foreach (var kv in rest) saved.Add((kv.Value.t, kv.Value.t.localPosition, kv.Value.t.localRotation, kv.Value.t.localScale));
            float d = Mathf.Max(0.0001f, clip.duration);
            if (rootParent != null) rootParent.localPosition = rootParentRest;
            clip.Apply(bones, Mathf.Clamp01(sel.value) * d * 0.999f);
            RootRule(true, sel.key);
            p = Snapshot();
            foreach (var sv in saved) { sv.t.localPosition = sv.p; sv.t.localRotation = sv.r; sv.t.localScale = sv.sc; }
            rootShift = keptShift;
            p.shared = true;
            return clonePoses[(shot, i, facing)] = p;
        }

        // --- Her ghost ---------------------------------------------------------------------------------------------------------
        FoxPose ghostPose;
        Vector2 moonGhostAt;
        float ghostAge, ghostGone;
        readonly List<(Transform t, Vector3 p, Quaternion r, Vector3 sc)> ghostKeep = new List<(Transform, Vector3, Quaternion, Vector3)>();
        static readonly Color GhostTint = new Color(1f, 0.50f, 0.55f);

        // They've changed places: it's where she was at once, not on its way there.
        public void GhostJump(float x, float y) { moonGhostAt = new Vector2(x, y); if (ghostAge > 0) ghostAge = Mathf.Max(ghostAge, 9); }

        void DrawGhost(Fighter f, float dtFrames)
        {
            if (f.ghostOn)
            {
                var to = new Vector2((float)f.ghostX, (float)f.ghostY);
                bool fresh = ghostAge <= 0;
                moonGhostAt = fresh || (to - moonGhostAt).sqrMagnitude > 900 ? to : Vector2.Lerp(moonGhostAt, to, 1 - Mathf.Pow(0.35f, dtFrames));
                ghostAge += dtFrames;
                ghostGone = 0;
                PoseGhost(f);
            }
            else if (ghostAge > 0) { ghostGone += dtFrames / 16f; if (ghostGone >= 1) ghostAge = 0; } // (it comes apart where it was)
            if (ghostAge <= 0 || ghostPose == null) return;
            // (it gutters before the sword runs out)
            float dying = f.ghostOn && f.moon < 90 ? 0.72f + 0.28f * Mathf.Sin(ghostAge * 0.7f) : 1, bob = f.ghostMove == null ? 0.7f * Mathf.Sin(ghostAge * 0.07f) + 0.5f : 0;
            DrawFox(ghostPose, new Vector3(moonGhostAt.x, moonGhostAt.y + bob, 0) - ghostPose.from, 0.74f * dying * Mathf.Clamp01(ghostAge / 9f), 0.38f, GhostTint, ghostGone, moonGhostAt.y);
        }

        // Her own bones, put in the ghost's pose, its shape taken, and put back.
        void PoseGhost(Fighter f)
        {
            if (animSource == null) return;
            var mv = f.ghostMove != null ? def.Move(f.ghostMove) : null;
            string key = "idle", name = null;
            float at = 0;
            bool loop = mv == null;
            if (mv != null) { var sel = MoveSel(f.ghostMove, mv, f.ghostFace, f.ghostFrame); key = sel.key; name = sel.clip; at = sel.value; }
            var clip = name != null ? ClipOf(name) : null;
            if (clip == null) { loop = true; key = "idle"; clip = ClipOf("Kurenai_Idle"); }
            if (clip == null) return;
            ghostKeep.Clear();
            foreach (var kv in rest) ghostKeep.Add((kv.Value.t, kv.Value.t.localPosition, kv.Value.t.localRotation, kv.Value.t.localScale));
            var keptShift = rootShift;
            var keptParent = rootParent != null ? rootParent.localPosition : Vector3.zero;
            Quaternion turn = root.transform.localRotation, lean = pivot.localRotation;
            float d = Mathf.Max(0.0001f, clip.duration);
            if (rootParent != null) rootParent.localPosition = rootParentRest;
            clip.Apply(bones, loop ? Mathf.Repeat(ghostAge / 60f, d) : Mathf.Clamp01(at) * d * 0.999f);
            RootRule(true, key);
            root.transform.localRotation = Quaternion.Euler(0, (f.ghostFace > 0 ? 25 : 155) - (mv != null ? MoveYaw * f.ghostFace : 0), 0);
            pivot.localRotation = Quaternion.identity;
            if (ghostPose != null) foxSpare.Push(ghostPose.mesh);
            ghostPose = Snapshot();
            foreach (var sv in ghostKeep) { sv.t.localPosition = sv.p; sv.t.localRotation = sv.r; sv.t.localScale = sv.sc; }
            root.transform.localRotation = turn;
            pivot.localRotation = lean;
            if (rootParent != null) rootParent.localPosition = keptParent;
            rootShift = keptShift;
        }

        // --- The moon over her head: it fills as the sword does, from its lower point to its upper one ----------------------------
        GameObject moonSign;
        Mesh moonFill;
        MeshRenderer moonLight, moonGlow;
        float moonShown, moonPop, moonSide;
        int moonWas;

        void MoonSign(Fighter f, float dtFrames)
        {
            var s = def.kurenai.moon;
            if (moonSign == null)
            {
                if (f.moon <= 0) return;
                moonSign = new GameObject("kurenai moon");
                moonSign.transform.SetParent(root.transform.parent, false);
                MeshRenderer Part(string n, Mesh m, Material mat, float size, float z)
                {
                    var g = new GameObject(n);
                    g.transform.SetParent(moonSign.transform, false);
                    g.transform.localPosition = new Vector3(0, 0, z);
                    g.transform.localScale = Vector3.one * size;
                    g.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    return r;
                }
                var solid = ProjectilesView.MoonShape();
                moonFill = Object.Instantiate(solid);
                Part("edge", solid, Mats.Unlit(new Color(0.10f, 0.01f, 0.03f)), 1.16f, 0.2f);
                Part("empty", solid, Mats.Unlit(new Color(0.42f, 0.10f, 0.15f)), 1f, 0.1f);
                moonLight = Part("full", moonFill, Mats.Unlit(Color.white), 1f, 0);
                moonGlow = Part("glow", ProjectilesView.KrMoon(), Mats.Glow(Color.white, false), 1.35f, 0.3f);
            }
            bool on = f.moon > 0 && f.IsActive && root.activeInHierarchy;
            moonShown = Mathf.MoveTowards(moonShown, on ? 1 : 0, dtFrames / 7f);
            if (f.moon >= s.full && moonWas < s.full) moonPop = 1;
            moonWas = f.moon;
            moonPop = Mathf.MoveTowards(moonPop, 0, dtFrames / 14f);
            bool see = moonShown > 0.01f;
            if (moonSign.activeSelf != see) moonSign.SetActive(see);
            if (!see) return;
            float k = Mathf.Clamp01(f.moon / (float)s.full), beat = 0.5f + 0.5f * Mathf.Sin(Time.time * (f.ghostOn && k < 0.15f ? 22 : 9));
            bool full = f.moon >= s.full;
            var p = root.transform.localPosition;
            bool tagged = tag != null && tag.gameObject.activeSelf;
            var spot = new Vector3(p.x, p.y + (float)def.height + 6.5f, 0);
            if (tagged)
            {
                // over the tag; beside it when there's no room up there (the top of the screen, the clock)
                var t = tag.transform.localPosition;
                moonSide = Mathf.MoveTowards(moonSide, TagDrop(t.x, t.y + TagTall) > 0 ? 1 : 0, dtFrames / 8f);
                spot = t + Vector3.Lerp(new Vector3(0, TagTall + 3.6f, 0), new Vector3(-7.5f, TagTall * 0.5f, 0), Mathf.SmoothStep(0, 1, moonSide));
            }
            moonSign.transform.localPosition = new Vector3(spot.x - 0.9f, spot.y, -4);
            moonSign.transform.localScale = Vector3.one * 3.5f * Mathf.SmoothStep(0, 1, moonShown) * (1 + 0.45f * moonPop + (full ? 0.05f * beat : 0));
            int segs = ProjectilesView.MoonSegs, n = Mathf.Clamp(Mathf.CeilToInt(k * segs), 1, segs) * 6;
            if (moonFill.GetSubMesh(0).indexCount != n) moonFill.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, n));
            var c = full ? Color.Lerp(new Color(1f, 0.90f, 0.86f), Color.white, beat) : f.ghostOn ? Color.Lerp(new Color(1f, 0.50f, 0.56f), new Color(1f, 0.72f, 0.74f), beat) : new Color(1f, 0.20f, 0.28f);
            moonLight.sharedMaterial.color = c;
            moonGlow.enabled = full || moonPop > 0;
        }

        void DrawFox(FoxPose p, Vector3 move, float alpha, float flat, Color tint, float gone, float feet)
        {
            if (gone >= 1 || alpha <= 0.01f) return;
            if (foxMat == null)
            {
                var sh = Resources.Load<Shader>("BrawlCircuit/FoxCopy");
                if (sh == null) return;
                foxMat = new Material(sh);
            }
            foxBlock ??= new MaterialPropertyBlock();
            var par = root.transform.parent;
            var to = Matrix4x4.Translate(move + new Vector3(0, 0, 1.5f)); // (a little behind her)
            foxBlock.SetColor(FoxTint, new Color(tint.r, tint.g, tint.b, alpha));
            foxBlock.SetFloat(FoxFlat, flat);
            foxBlock.SetFloat(FoxGone, gone);
            foxBlock.SetFloat(FoxLow, par.TransformPoint(new Vector3(0, feet, 0)).y);
            foxBlock.SetFloat(FoxTall, (float)def.height * 1.15f * par.lossyScale.y);
            for (int i = 0; i < p.mesh.Length && i < foxSmrs.Length; i++)
            {
                if (p.mesh[i] == null || foxSmrs[i] == null) continue;
                var mats = foxSmrs[i].sharedMaterials;
                var slot = foxSlots.Find(o => o.frame != Time.frameCount);
                if (slot == null)
                {
                    var g = new GameObject("fox copy");
                    slot = new FoxSlot { go = g, mesh = g.AddComponent<MeshFilter>(), look = g.AddComponent<MeshRenderer>() };
                    slot.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    slot.look.receiveShadows = false;
                    foxSlots.Add(slot);
                }
                slot.frame = Time.frameCount;
                var tr = slot.go.transform;
                if (tr.parent != par) tr.SetParent(par, false);
                var at = to * p.at[i];
                tr.localPosition = at.GetColumn(3); tr.localRotation = at.rotation; tr.localScale = at.lossyScale;
                slot.go.layer = foxSmrs[i].gameObject.layer;
                slot.mesh.sharedMesh = p.mesh[i];
                int subs = p.mesh[i].subMeshCount;
                if (slot.look.sharedMaterial != foxMat || slot.look.sharedMaterials.Length != subs)
                {
                    var same = new Material[subs];
                    for (int s = 0; s < subs; s++) same[s] = foxMat;
                    slot.look.sharedMaterials = same;
                }
                for (int s = 0; s < subs; s++)
                {
                    var tex = s < mats.Length && mats[s] != null ? mats[s].mainTexture : null;
                    foxBlock.SetTexture(FoxTex, tex != null ? tex : Texture2D.whiteTexture);
                    slot.look.SetPropertyBlock(foxBlock, s);
                }
                slot.look.enabled = true;
            }
        }

        // After the pose.
        void KurenaiLook(Fighter f, float dtFrames)
        {
            if (def.kurenai == null || body == null || puppet || showClip != null) return;
            foxes[f.port] = this;
            foreach (var s in foxSlots) if (s.frame != Time.frameCount) s.look.enabled = false;
            if (foxBlade != null) foxBlade.transform.localScale = new Vector3(1, f.spiritLeft > 0 ? (float)def.kurenai.spirit.reach : 1, 1);
            // the clones' poses, one a frame while she calls them, so none of them is made in the middle of the fight
            if (f.state == FState.SPECIAL && f.move == "super1")
                for (int n = 0; n < 12; n++)
                    if (!clonePoses.ContainsKey((n / 4, n % 4, f.facing))) { ClonePose(n / 4, n % 4, f.facing); break; }
            // the fire: a red trail of herself whenever she's quick
            bool quick = f.spiritLeft > 0 && f.IsActive && f.hitlag <= 0 && (Mathf.Abs((float)f.vx) + Mathf.Abs((float)f.vy) > 1.1f || Swinging(f.state));
            foxTrail = quick ? foxTrail + dtFrames : 0;
            if (foxTrail >= 4) { foxTrail = 0; LeaveCopy(0, 11, 0.42f, 0.75f, FoxRed); }
            DrawGhost(f, dtFrames);
            TailFire(f, dtFrames); // (FighterView.Tails.cs)
            MoonSign(f, dtFrames);
            for (int i = foxCopies.Count - 1; i >= 0; i--)
            {
                var c = foxCopies[i];
                c.age += dtFrames;
                float gone = Mathf.Clamp01((c.age - c.stay) / Mathf.Max(1, c.go));
                if (gone >= 1) { foxSpare.Push(c.pose.mesh); foxCopies.RemoveAt(i); continue; }
                DrawFox(c.pose, Vector3.zero, c.alpha * (c.stay > 0 ? 1 : 1 - gone), c.flat, c.tint, c.stay > 0 ? gone : 0, c.y);
            }
        }

        // The blade, as a thing to strike with (its bone is in the middle of the grip, the point 0.4875 down it).
        GameObject FoxBlade()
        {
            if (foxBlade != null) return foxBlade;
            var b = Bone("sword");
            if (b == null) return null;
            foxBlade = new GameObject("kurenai blade");
            foxBlade.transform.SetParent(b, false);
            bladeShape[foxBlade] = (true, new Vector3(0, -0.10f, 0), new Vector3(0, -0.4875f, 0));
            return foxBlade;
        }

        void DestroyFoxes()
        {
            DestroyTails();
            foreach (var c in foxCopies) foxSpare.Push(c.pose.mesh);
            if (ghostPose != null) { foxSpare.Push(ghostPose.mesh); ghostPose = null; }
            if (moonSign != null) { foreach (var r in moonSign.GetComponentsInChildren<MeshRenderer>(true)) Object.Destroy(r.sharedMaterial); Object.Destroy(moonSign); }
            if (moonFill != null) Object.Destroy(moonFill);
            foreach (var p in clonePoses.Values) foxSpare.Push(p.mesh);
            foreach (var ms in foxSpare) foreach (var m in ms) if (m != null) Object.Destroy(m);
            foreach (var s in foxSlots) if (s.go != null) Object.Destroy(s.go);
            foxCopies.Clear(); clonePoses.Clear(); foxSpare.Clear(); foxSlots.Clear();
            var mine = new List<int>();
            foreach (var kv in foxes) if (kv.Value == this) mine.Add(kv.Key);
            foreach (int k in mine) foxes.Remove(k);
        }

        // --- Her faces ---------------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, (int from, string look)[]> KurenaiFaces = new Dictionary<string, (int, string)[]>
        {
            ["jab1"] = new[] { (0, "Narrow") }, ["jab2"] = new[] { (0, "Narrow") }, ["jab3"] = new[] { (0, "Narrow"), (8, "Cut"), (22, "Calm") },
            ["dashAttack"] = new[] { (0, "Narrow"), (8, "Cut"), (24, "Calm") },
            ["ftilt"] = new[] { (0, "Narrow"), (6, "Cut"), (18, "Calm") }, ["utilt"] = new[] { (0, "Narrow"), (5, "Cut"), (18, "Calm") }, ["lowCut"] = new[] { (0, "Narrow"), (5, "Cut"), (16, "Calm") },
            ["fsmash"] = new[] { (0, "Shut"), (13, "Kiai"), (26, "Cut"), (36, "Calm") }, ["usmash"] = new[] { (0, "Narrow"), (9, "Kiai"), (24, "Calm") }, ["dsmash"] = new[] { (0, "Shut"), (8, "Kiai"), (26, "Calm") },
            ["nair"] = new[] { (0, "Cut") }, ["fair"] = new[] { (0, "Narrow"), (7, "Cut") }, ["bair"] = new[] { (0, "Side"), (7, "Cut") }, ["uair"] = new[] { (0, "Cut") }, ["dair"] = new[] { (0, "Narrow"), (11, "Kiai"), (22, "Cut") },
            ["grab"] = new[] { (0, "Narrow") }, ["dashGrab"] = new[] { (0, "Narrow") }, ["pivotGrab"] = new[] { (0, "Side") }, ["pummel"] = new[] { (0, "Sly") },
            ["fthrow"] = new[] { (0, "Cut"), (22, "Sly") }, ["bthrow"] = new[] { (0, "Side"), (12, "Cut"), (28, "Sly") }, ["uthrow"] = new[] { (0, "Narrow"), (10, "Cut"), (28, "Calm") }, ["dthrow"] = new[] { (0, "Narrow"), (12, "Kiai"), (28, "Sly") },
            ["nspecial"] = new[] { (0, "Narrow"), (12, "Calm") }, ["moonCut"] = new[] { (0, "Narrow"), (7, "Kiai"), (20, "Calm") },
            ["sspecial"] = new[] { (0, "Narrow"), (5, "Cut"), (18, "Sly") }, ["phantomCut"] = new[] { (0, "Cut"), (16, "Calm"), (30, "Shut") },
            ["uspecial"] = new[] { (0, "Narrow"), (7, "Kiai"), (30, "Calm") },
            ["dtilt"] = new[] { (0, "Shut"), (28, "Oops") }, ["dspecial"] = new[] { (0, "Shut"), (8, "Sly"), (20, "Smug") }, ["foxBehind"] = new[] { (0, "Sly"), (6, "Cut"), (20, "Smug") },
            ["super1"] = new[] { (0, "Shut"), (9, "Sly") }, ["super2"] = new[] { (0, "Shut"), (18, "Cut"), (34, "Fury"), (50, "Cut") },
            ["breaker"] = new[] { (0, "Shut"), (22, "Fury"), (44, "Calm") }, ["breakerThrow"] = new[] { (0, "Fury"), (44, "Shut"), (72, "Smug") },
            ["getupAttack"] = new[] { (0, "Cut") }, ["getupAttackDown"] = new[] { (0, "Cut") }, ["getupAttackTrip"] = new[] { (0, "Cut") }, ["ledgeAttack"] = new[] { (0, "Narrow"), (14, "Cut"), (32, "Calm") },
            ["tauntUp"] = new[] { (0, "Calm"), (30, "Shut"), (92, "Smug") }, ["tauntDown"] = new[] { (0, "Calm"), (30, "Bored"), (76, "Side"), (104, "Smug") },
            ["tauntSide"] = new[] { (0, "Calm"), (24, "Narrow"), (74, "Smug") }, ["tauntLeft"] = new[] { (0, "Smug"), (34, "Shut"), (84, "Sly") },
        };

        float KurenaiFace(Fighter f)
        {
            if (f.move == null || !KurenaiFaces.TryGetValue(f.move, out var when)) return 0;
            string look = when[0].look;
            foreach (var (from, l) in when) if (f.stateFrame >= from) look = l;
            if (f.charging) look = "Shut";
            switch (look)
            {
                case "Calm": F(BrowDown, 0.35f); F(Smile, 0.2f); Lids(0.28f); return 0.16f;
                case "Narrow": F(BrowDown, 0.9f); F(Shut, 0.4f); Lids(0.40f); break;
                case "Cut": F(BrowDown, 1.1f); F(LipUp, 0.75f); F(LipDown, 0.35f); F(Cheek, 0.4f); Lids(0.26f); break;
                case "Kiai": F(BrowDown, 1f); F(Jaw, 0.75f); F(LipUp, 0.6f); F(LipDown, 0.3f); Lids(0.06f); break;
                case "Fury": F(BrowDown, 1.2f); F(Jaw, 1f); F(LipUp, 0.8f); F(LipDown, 0.5f); F(Iris, -0.35f); Lids(-0.05f); break;
                case "Shut": F(BrowDown, 0.45f); F(Shut, 0.5f); Lids(1); break;
                case "Sly": F(Smile, 0.85f); F(BrowDown, 0.6f); F(BrowCock, 0.5f); F(Cheek, 0.4f); Lids(0.42f); break;
                case "Smug": F(Smile, 0.7f); F(BrowCock, 0.8f); Lids(0.46f); return 0.18f;
                case "Side": F(BrowDown, 0.7f); F(LipUp, 0.25f); Lids(0.34f); break;
                case "Bored": F(BrowCock, 0.4f); F(Frown, 0.3f); Lids(0.60f); return 0.16f;
                case "Oops": F(BrowUp, 0.8f); F(BrowSad, 0.4f); F(Jaw, 0.15f); Lids(0); break;
            }
            return 0.5f;
        }
    }
}
