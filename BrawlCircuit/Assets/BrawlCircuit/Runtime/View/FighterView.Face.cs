// Faces. A fighter whose model has a face (tools/fighters/kit/face.py: a jaw, eyelids, eyes, and shapes for brows, cheeks and
// lips) wears an expression for whatever they are doing: teeth gritted through a wind-up and a shout on the blow, a wince when
// hit (a scream when hit hard), wide eyes when sent flying, dazed, straining in a shield or on a ledge, pleased with a hit that
// landed, tired when badly hurt; and at rest they blink and watch their nearest rival. It goes on after the clip and the hit
// reaction, wherever a fighter is drawn (matches, menus, results). A model without a face is left alone. Presentation only.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // the model's shapes, by face.py's names; then what the joints do
        const int BrowDown = 0, BrowUp = 1, BrowSad = 2, Smile = 3, Frown = 4, LipUp = 5, LipDown = 6, Shut = 7, Cheek = 8, Narrow = 9, Iris = 10, BrowCock = 11,
                  Stuffed = 12, KickL = 13, KickR = 14, KickF = 15, // (Finn's own: somebody in his mouth, and where they kick)
                  Jaw = 16, LidL = 17, LidR = 18, FaceParts = 19; // Jaw 0..1 of as far as it goes; lids 0 as sculpted .. 1 shut, a little below 0 wide
        static readonly string[] FaceShapes = { "browDown", "browUp", "browSad", "smile", "frown", "lipUp", "lipDown", "shut", "cheek", "narrow", "iris", "browCock", "stuffed", "kickL", "kickR", "kickF" };

        // How each one wears it. jaw: degrees at a full shout; lidU / lidD: degrees that shut each lid; look: how far the eyes turn;
        // sour: how far the mouth's corners must drop to turn down (a sculpted grin's start high up);
        // pinch: how far the lips may draw together (0: as far as anyone's; a very wide mouth's gums would show past them);
        // worry: how much more the brows need to look upset (0: no more; heavy, slanting brows go on looking cross);
        // grin: his mouth is sculpted in an open grin (it closes to concentrate); cocky / fierce: what his face falls back to.
        struct FaceKind { public float jaw, lidU, lidD, look, cocky, fierce, sour, pinch, worry; public bool grin; }
        static FaceKind KindOf(string id)
        {
            switch (id)
            {
                case "darwin": return new FaceKind { jaw = 17, lidU = 58, lidD = 32, look = 13, cocky = 0.5f, fierce = 0.2f, sour = 2.3f, grin = true };
                case "duddud": return new FaceKind { jaw = 25, lidU = 64, lidD = 28, look = 11, cocky = 0.9f, fierce = 0, sour = 2.3f, grin = true };
                case "echo": return new FaceKind { jaw = 36, lidU = 58, lidD = 30, look = 12, cocky = 0.7f, fierce = 0.2f, sour = 2 };
                case "kaiser": return new FaceKind { jaw = 30, lidU = 75, lidD = 20, look = 14, cocky = 0, fierce = 0.8f, sour = 1 };
                case "grudge": return new FaceKind { jaw = 28, lidU = 62, lidD = 30, look = 12, cocky = 0.2f, fierce = 1, sour = 1 };
                case "kroakus": return new FaceKind { jaw = 18, lidU = 68, lidD = 28, look = 12, cocky = 0.6f, fierce = 0.4f, sour = 1.8f, pinch = 0.3f, worry = 1.5f };
                case "briggs": return new FaceKind { jaw = 13, lidU = 62, lidD = 30, look = 12, cocky = 0.7f, fierce = 0.1f, sour = 2.2f, pinch = 0.4f, worry = 1.4f };
                case "finn": return new FaceKind { jaw = 30, lidU = 140, lidD = 48, look = 10, cocky = 0.4f, fierce = 0, sour = 2, pinch = 0.3f, worry = 1.4f };
                case "jackpot": return new FaceKind { jaw = 24, lidU = 62, lidD = 30, look = 12, cocky = 0.9f, fierce = 0.3f, sour = 1.8f, pinch = 0.4f, worry = 1.2f };
                case "kurenai": return new FaceKind { jaw = 26, lidU = 62, lidD = 26, look = 13, cocky = 0.7f, fierce = 0.5f, sour = 1.4f, pinch = 0.4f, worry = 1.2f };
                case "morana": return new FaceKind { jaw = 20, lidU = 60, lidD = 26, look = 11, cocky = 0, fierce = 0.35f, sour = 1, pinch = 0.3f, worry = 0.7f }; // (cold: her sculpted stare is her calm face, and little moves it)
                case "cairn": return new FaceKind { jaw = 26, lidU = 62, lidD = 28, look = 10, cocky = 0, fierce = 0, sour = 1.2f, worry = 0.8f }; // (his sculpted scowl is his calm face)
                case "maverick": return new FaceKind { jaw = 24, lidU = 72, lidD = 17, look = 13, cocky = 0.5f, fierce = 0.4f, sour = 1 }; // (his faces are a table: FighterView.Maverick.cs)
                default: return new FaceKind { jaw = 22, lidU = 62, lidD = 28, look = 12, cocky = 0.3f, fierce = 0.3f, sour = 1 };
            }
        }

        bool faceLooked, hasFace;
        FaceKind face;
        Transform faceHead, faceJaw;
        readonly Transform[] faceBall = new Transform[2], faceLidU = new Transform[2], faceLidD = new Transform[2]; // left, right
        readonly Quaternion[] faceRest = new Quaternion[6];
        Vector3 jawAxis;
        Quaternion jawWas;
        bool jawTurned;
        SkinnedMeshRenderer[] faceMeshes;
        int[][] faceIndex;
        readonly float[] faceTo = new float[FaceParts], faceNow = new float[FaceParts], faceShown = new float[FaceShapes.Length];
        Vector2 gaze;
        int faceSerial, winceSide;
        float faceHit = 99, faceHitPower, blinkAt = 60, faceClock;

        void SetUpFace()
        {
            faceLooked = true;
            if (body == null || !bones.TryGetValue("lidu.l", out faceLidU[0]) || !bones.TryGetValue("jaw", out faceJaw) || !bones.TryGetValue("head", out faceHead)) return;
            bones.TryGetValue("lidu.r", out faceLidU[1]);
            bones.TryGetValue("lidd.l", out faceLidD[0]); bones.TryGetValue("lidd.r", out faceLidD[1]);
            bones.TryGetValue("ball.l", out faceBall[0]); bones.TryGetValue("ball.r", out faceBall[1]);
            for (int i = 0; i < 2; i++)
            {
                if (faceLidU[i] == null || faceLidD[i] == null || faceBall[i] == null) return;
                faceRest[i] = faceLidU[i].localRotation; faceRest[2 + i] = faceLidD[i].localRotation; faceRest[4 + i] = faceBall[i].localRotation;
            }
            // the jaw opens about the model's sideways axis, as that lies in the jaw's own space at rest (an eye's own axes are the model's)
            var eye = faceBall[0].parent;
            var headAxis = eye.localRotation * Vector3.right;
            jawAxis = rest.TryGetValue("jaw", out var jr) && faceJaw.parent == faceHead ? Quaternion.Inverse(jr.Item3) * headAxis : Vector3.right;
            face = KindOf(def.id);
            var ms = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && r.sharedMesh.blendShapeCount > 0) ms.Add(r);
            faceMeshes = ms.ToArray();
            faceIndex = new int[faceMeshes.Length][];
            for (int i = 0; i < faceMeshes.Length; i++)
            {
                faceIndex[i] = new int[FaceShapes.Length];
                for (int k = 0; k < FaceShapes.Length; k++) faceIndex[i][k] = faceMeshes[i].sharedMesh.GetBlendShapeIndex(FaceShapes[k]);
            }
            blinkAt = 40 + 47 * (port + 1);
            hasFace = true;
        }

        // Before the clip poses the bones: the face's own joints back as they were (the clips may move the jaw too).
        void FaceRestore()
        {
            if (!hasFace) return;
            if (jawTurned) { faceJaw.localRotation = jawWas; jawTurned = false; }
            for (int i = 0; i < 2; i++) { faceLidU[i].localRotation = faceRest[i]; faceLidD[i].localRotation = faceRest[2 + i]; faceBall[i].localRotation = faceRest[4 + i]; }
        }

        // After everything that poses the bones: this frame's expression.
        void UpdateFace(Fighter f, float time, float dtFrames)
        {
            if (!faceLooked) SetUpFace();
            if (!hasFace) return;
            faceClock += dtFrames;
            if (react.Serial != faceSerial)
            {
                faceSerial = react.Serial;
                faceHit = 0; faceHitPower = react.Power;
                winceSide = 1 - winceSide; // one eye screwed up tighter, a different one each hit
            }
            else if (f.hitlag <= 0) faceHit += dtFrames;

            System.Array.Clear(faceTo, 0, FaceParts);
            float speed = Express(f, time);
            if (def.maverick != null) speed = MaverickFace(speed); // (his own, clip by clip: FighterView.Maverick.cs)
            if (LookingAbout) speed = SceneFace(); // (a cutscene has them looking for something: FighterView.SceneLook.cs)
            if (ouch > 0) { System.Array.Clear(faceTo, 0, FaceParts); Wince(Mathf.Min(1, ouch)); F(Jaw, 0.9f * Mathf.Min(1, ouch)); ouch -= 0.018f * Mathf.Max(0.3f, dtFrames); speed = 0.75f; }
            if (def.finn != null) speed = Mouthful(f, time, speed);
            if (def.cairn != null) faceTo[Smile] = 0; // (Cairn has nothing to smile about)
            if (face.pinch > 0) faceTo[Narrow] = Mathf.Min(faceTo[Narrow], face.pinch);
            if (face.worry > 0) { faceTo[BrowSad] *= face.worry; if (faceTo[BrowSad] > 0.5f) faceTo[BrowUp] *= 0.7f; }
            Blink(f, dtFrames);
            float ease = speed >= 1 ? 1 : 1 - Mathf.Pow(1 - speed, dtFrames);
            for (int i = 0; i < FaceParts; i++) faceNow[i] = Mathf.Lerp(faceNow[i], faceTo[i], ease);

            // a clip that works the jaw itself (Kaiser's bark, a bite) keeps it: the face only ever opens it further
            float open = faceNow[Jaw] * face.jaw;
            jawWas = faceJaw.localRotation;
            if (rest.TryGetValue("jaw", out var jr)) open = Mathf.Max(0, open - Quaternion.Angle(jr.Item3, jawWas));
            if (open > 0.05f) { faceJaw.localRotation = jawWas * Quaternion.AngleAxis(open, jawAxis); jawTurned = true; }

            var aim = Gaze(f);
            gaze = Vector2.Lerp(gaze, aim, 1 - Mathf.Pow(0.72f, dtFrames));
            for (int i = 0; i < 2; i++)
            {
                float lid = faceNow[LidL + i];
                // the lids follow the eye up and down a little, as real ones do
                float up = lid * face.lidU - gaze.y * 0.5f * (1 - Mathf.Clamp01(lid)), low = Mathf.Clamp01(lid) * face.lidD + faceNow[Cheek] * 6;
                faceLidU[i].localRotation = faceRest[i] * Quaternion.AngleAxis(Mathf.Clamp(up, -12, face.lidU + 6), Vector3.right);
                faceLidD[i].localRotation = faceRest[2 + i] * Quaternion.AngleAxis(-low, Vector3.right);
                faceBall[i].localRotation = faceRest[4 + i] * Quaternion.Euler(-gaze.y, gaze.x, 0);
            }
            for (int k = 0; k < FaceShapes.Length; k++)
            {
                float v = Mathf.Clamp(faceNow[k], 0, 2.5f) * 100;
                if (Mathf.Abs(v - faceShown[k]) < 0.4f && !(v < 0.4f && faceShown[k] != 0)) continue;
                if (v < 0.4f) v = 0;
                faceShown[k] = v;
                for (int i = 0; i < faceMeshes.Length; i++) if (faceIndex[i][k] >= 0 && faceMeshes[i] != null) faceMeshes[i].SetBlendShapeWeight(faceIndex[i][k], v);
            }
        }

        // Struck in a cutscene: this hard (0..1), and it shows on their face until it has worn off.
        float ouch;
        public void Ouch(float k) { ouch = Mathf.Max(ouch, 0.6f + 0.6f * k); winceSide = 1 - winceSide; }

        void F(int part, float v) => faceTo[part] = Mathf.Max(faceTo[part], v);
        void Lids(float v) { faceTo[LidL] = v; faceTo[LidR] = v; }

        // --- the expressions, k: how strongly ---
        void Focus(float k) // eyes on it, mouth set
        {
            F(BrowDown, 0.9f * k); Lids(0.16f * k);
            if (face.grin) F(Shut, 0.75f * k); else F(LipUp, 0.2f * k);
        }

        void Grit(float k) // teeth clenched
        {
            F(BrowDown, 1.1f * k); F(LipUp, 0.85f * k); F(LipDown, 0.8f * k); F(Cheek, 0.7f * k); Lids(0.28f * k);
        }

        void Shout(float k)
        {
            F(BrowDown, 0.95f); F(Jaw, k); F(LipUp, 0.7f * k); F(LipDown, 0.4f * k); F(Cheek, 0.5f * k); Lids(-0.05f * k);
        }

        void Wince(float k) // hurt: eyes screwed up, mouth pulled wide
        {
            F(BrowSad, 1.05f * k); F(Cheek, 0.7f * k); F(LipUp, 0.5f * k); F(LipDown, 0.6f * k); F(Frown, (0.4f + 0.55f * k) * face.sour); F(Narrow, 0.3f * (face.sour - 1)); F(Jaw, 0.15f + 0.8f * Mathf.InverseLerp(0.45f, 1, k));
            faceTo[LidL + winceSide] = Mathf.Lerp(0.55f, 1, k); faceTo[LidR - winceSide] = Mathf.Lerp(0.3f, 1, k * k);
        }

        void Shock(float k) // sent flying, falling, caught
        {
            F(BrowUp, 0.85f * k); F(BrowSad, 0.75f * k); F(Iris, 0.9f * k); F(Narrow, 0.55f * k + 0.3f * (face.sour - 1)); F(Frown, 0.65f * (face.sour - 0.6f) * k); F(Jaw, 0.85f * k); Lids(-0.18f * k);
        }

        void Grin(float k)
        {
            F(Smile, k); F(Cheek, 0.55f * k); F(BrowCock, 0.8f * k * (0.4f + face.cocky)); F(BrowDown, 0.35f * k * face.fierce); Lids(0.12f * k);
        }

        // What their face shows now; returned: how fast it gets there (a frame's share of the way; 1 at once).
        float Express(Fighter f, float time)
        {
            float power = Mathf.Clamp01(faceHitPower);
            bool shake = !PostFxCalm;
            if (Calling >= 0) // their ultimate's call-out: teeth clenched, then the shout with its name
            {
                if (Calling < 0.2f) Grit(1); else { Shout(1); F(BrowDown, 1); }
                return 0.35f;
            }
            if (showClip != null)
            {
                string c = showClip.ToLowerInvariant();
                if (c.Contains("clap") || c.Contains("applau")) { F(BrowSad, 1); F(Frown, face.sour); F(LipDown, 0.15f); if (face.grin) F(Shut, 0.8f); Lids(0.3f); } // the ones who lost
                else if (c.EndsWith("_trophy") && showClipTime > 0.42f && showClipTime < 1.25f) Shout(0.75f); // (a shout as the trophy goes up, then the grin)
                else if (c.Contains("hurt") || c.Contains("hit")) Wince(0.8f);
                else if (c.Contains("attack") || c.Contains("punch") || c.Contains("kick") || c.Contains("roar") || c.Contains("shout")) Shout(0.9f);
                else Grin(0.8f);
                return 0.18f;
            }
            switch (f.state)
            {
                case FState.HITSTUN:
                case FState.TUMBLE:
                case FState.LEDGE_TRUMPED:
                    // the blow itself, held through the freeze; then, sent flying, the fright of it
                    if (f.hitlag > 0 || faceHit < 7 + 9 * power) { Wince(0.5f + 0.5f * power); return faceHit < 0.5f ? 1 : 0.5f; }
                    if (f.tumble || f.state == FState.TUMBLE) Shock(f.state == FState.TUMBLE && !f.grounded && faceHit > 60 ? 0.6f : 1); else Wince(0.45f);
                    return 0.3f;
                case FState.KO: Shock(1.1f); return 0.6f;
                case FState.THROWN: case FState.GRABBED: case FState.CHUTE:
                    if (faceHit < 8) { Wince(0.5f + 0.5f * power); return 0.8f; }
                    if (f.state == FState.THROWN) Shock(0.9f); else { F(BrowSad, 0.8f); F(Frown, 0.8f * face.sour); F(LipDown, 0.8f); F(LipUp, 0.5f); F(Jaw, 0.2f); Lids(-0.1f); }
                    return 0.35f;
                case FState.FROZEN: Shock(0.8f); F(LipDown, 0.7f); return 0.6f;
                case FState.BURIED: F(BrowDown, 0.8f); F(Frown, 0.9f * face.sour); if (face.grin) F(Shut, 0.7f); Lids(0.2f); return 0.25f;
                case FState.KNOCKDOWN: case FState.DOWN_WAIT:
                    Wince(f.stateFrame < 10 && f.state == FState.KNOCKDOWN ? 0.9f : 0.45f); return 0.35f;
                case FState.SHIELD_BREAK: Shock(1); return 0.6f;
                case FState.DIZZY:
                    if (f.loveStun) { Grin(1); F(BrowUp, 0.8f); return 0.2f; }
                    F(BrowSad, 0.9f); F(Frown, 0.7f * face.sour); F(Jaw, 0.35f + 0.08f * Mathf.Sin(time * 3)); faceTo[LidL] = 0.5f; faceTo[LidR] = 0.38f;
                    return 0.15f;
                case FState.SHIELD: Grit(0.55f + 0.3f * (1 - Mathf.Clamp01((float)f.shieldHP / 50f))); return 0.4f;
                case FState.SHIELD_STUN: Grit(1.1f); Lids(0.6f); return 0.8f;
                case FState.PARRY: Focus(0.6f); F(Smile, 0.8f); return 0.6f;
                case FState.LEDGE_CATCH: case FState.LEDGE_HANG: Grit(f.stateFrame < 14 && f.state == FState.LEDGE_CATCH ? 0.9f : 0.5f); return 0.3f;
                case FState.LEDGE_GETUP: case FState.LEDGE_ROLL: case FState.LEDGE_JUMP: case FState.GETUP: case FState.GETUP_ROLL: case FState.TECH: case FState.TECH_ROLL:
                    Grit(0.6f); return 0.3f;
                case FState.SPOT_DODGE: case FState.ROLL: case FState.AIR_DODGE: Focus(0.8f); F(Cheek, 0.4f); return 0.4f;
                case FState.GRAB: Shout(0.4f); return 0.4f;
                case FState.GRAB_HOLD: F(BrowDown, 0.9f); F(Smile, 0.5f + 0.5f * face.cocky); F(LipUp, 0.5f * face.fierce); Lids(0.15f); return 0.25f;
                case FState.ATTACK: case FState.AIR_ATTACK: case FState.SPECIAL: case FState.THROW: case FState.PUMMEL: case FState.REBOUND:
                    var m = f.move != null ? def.Move(f.move) : null;
                    if (m != null) return MoveFace(f, m, time, shake);
                    Focus(0.7f); return 0.35f;
                case FState.FALL_SPECIAL: Shock(0.45f); return 0.15f;
            }
            Rested(f, time);
            return 0.16f;
        }

        // A move: jaw set through the wind-up (straining harder the longer it charges), the shout on the blow, as big as the blow,
        // and let go of over the recovery; pleased when it landed.
        float MoveFace(Fighter f, MoveDef m, float time, bool shake)
        {
            if (def.kroakus != null && KroakusFace(f, m, time) is float own && own > 0) return own; // (FighterView.Kroakus.cs)
            if (def.briggs != null && BriggsFace(f, m, time) is float bri && bri > 0) return bri; // (FighterView.Briggs.cs)
            if (def.finn != null && FinnFace(f, m, time) is float fin && fin > 0) return fin; // (FighterView.Finn.cs)
            if (def.jackpot != null && JackpotFace(f, m) is float jac && jac > 0) return jac; // (FighterView.Jackpot.cs)
            if (def.kurenai != null && KurenaiFace(f) is float kur && kur > 0) return kur; // (FighterView.Kurenai.cs)
            if (def.cairn != null && CairnFace(f) is float cai && cai > 0) return cai; // (FighterView.Cairn.cs)
            if (f.move.StartsWith("taunt")) { TauntFace(f, m, time); return 0.22f; }
            int next = int.MaxValue, last = -1;
            float dmg = 0;
            foreach (var hb in m.hitboxes)
            {
                if (hb.end >= f.stateFrame && hb.start < next) next = hb.start;
                if (hb.end > last) last = hb.end;
                dmg = Mathf.Max(dmg, (float)hb.dmg);
            }
            bool big = def.breaker != null && f.move == def.breaker.move || f.move.StartsWith("super") || f.move.StartsWith("breaker") || f.move == "burst";
            if (last < 0) // nothing that strikes (a throw of something, a counter, a build): the effort peaks where its clip does
            {
                int at = m.animAt > 0 ? m.animAt : Mathf.Max(6, (int)(m.total * 0.3f));
                next = f.stateFrame <= at + 8 ? at : int.MaxValue; last = at + 8;
                dmg = 8;
            }
            float k = big ? 1.1f : Mathf.Clamp01(0.28f + dmg / 17f);
            if (f.charging)
            {
                float c = Mathf.Clamp01(f.chargeFrames / 50f);
                Grit(0.65f + 0.45f * c);
                if (shake) F(LipDown, 0.7f + 0.3f * Mathf.Sin(time * 38) * c);
                return 0.4f;
            }
            if (next != int.MaxValue)
            {
                int to = next - f.stateFrame;
                if (to > 2) { if (k > 0.65f) Grit(0.8f); else Focus(0.9f); return 0.4f; }
                Shout(k); // (it opens a couple of frames early, so it's wide on the hit)
                return 0.75f;
            }
            float after = f.stateFrame - last;
            if (FaceLanded(f)) { Grin(0.75f); F(BrowDown, 0.5f); return 0.14f; }
            if (after < 6 + 8 * k) { Shout(k * 0.7f); return 0.25f; }
            Rested(f, time); F(BrowDown, 0.4f);
            return 0.12f;
        }

        // Has the move they're in hit someone?
        static bool FaceLanded(Fighter f) => f.hitVictims.Count > 0;

        void TauntFace(Fighter f, MoveDef m, float time)
        {
            float u = f.stateFrame / Mathf.Max(1f, m.total);
            Grin(u < 0.9f ? 1 : 0.5f);
            if (u > 0.25f && u < 0.75f) F(Jaw, face.fierce > 0.5f ? 0.75f : 0.4f + 0.18f * Mathf.Sin(time * 15)); // a laugh; the fierce ones roar
            if (face.fierce > 0.5f) { F(BrowDown, 0.8f); F(LipUp, 0.6f); }
        }

        // Nothing much happening: their own face, moving or badly hurt showing on it.
        void Rested(Fighter f, float time)
        {
            F(BrowDown, 0.12f * face.fierce);
            bool pant = f.percent > 90 && !puppet;
            switch (f.state)
            {
                case FState.DASH: case FState.RUN: case FState.SKID: case FState.RUN_TURN: Focus(0.55f); break;
                case FState.CROUCH: case FState.JUMP_SQUAT: Focus(0.45f); break;
                case FState.AIR: F(BrowUp, f.vy > 0 ? 0.3f : 0.12f); F(Jaw, f.vy > 0.6 ? 0.22f : 0.06f); break;
                case FState.LANDING: F(Cheek, 0.4f); Lids(0.35f); break;
                default:
                    if (pant)
                    {
                        float tired = Mathf.InverseLerp(90, 150, (float)f.percent);
                        F(BrowSad, 0.35f + 0.45f * tired); F(Frown, (0.3f + 0.4f * tired) * face.sour); F(Jaw, 0.2f + (PostFxCalm ? 0 : 0.1f * Mathf.Sin(time * 5.5f))); Lids(0.15f + 0.12f * tired);
                        return;
                    }
                    // now and then a look comes over them: a smirk, a cocked brow
                    float beat = Mathf.Repeat(time * 0.11f + port * 0.37f, 1);
                    if (beat > 0.72f) { F(Smile, 0.6f * (0.3f + face.cocky)); F(BrowCock, 0.9f * face.cocky); F(LipUp, 0.35f * face.fierce); }
                    else F(Smile, 0.15f * face.cocky);
                    break;
            }
        }

        void Blink(Fighter f, float dtFrames)
        {
            blinkAt -= dtFrames;
            if (blinkAt > 0) return;
            float t = -blinkAt; // two frames down, one shut, four up
            if (t > 7 || faceTo[LidL] < -0.1f || faceTo[LidL] > 0.45f) // (not while wide open or already shut)
            {
                blinkAt = 95 + 150 * Mathf.Abs(Mathf.Sin(faceClock * 12.9898f + port));
                return;
            }
            float v = t < 2 ? t / 2 : t < 3 ? 1 : 1 - (t - 3) / 4;
            for (int i = LidL; i <= LidR; i++) { faceTo[i] = Mathf.Max(faceTo[i], v); faceNow[i] = Mathf.Max(faceNow[i], v); }
        }

        // Where the eyes turn (degrees right and up, as the face sees it): their nearest rival; rolling when dazed.
        Vector2 Gaze(Fighter f)
        {
            if (LookingAbout) return SceneGaze();
            if (def.maverick != null && mavGaze != Vector2.zero) return mavGaze;
            if (f.state == FState.DIZZY && !f.loveStun)
                return PostFxCalm ? Vector2.zero : new Vector2(Mathf.Cos(faceClock * 0.13f), Mathf.Sin(faceClock * 0.13f)) * 10;
            if (faceNow[LidL] > 0.8f || (f.state == FState.HITSTUN && f.hitlag > 0)) return gaze;
            var eye = faceBall[0].parent;
            Vector3 best = Vector3.zero;
            float near = float.MaxValue;
            if (!puppet)
                foreach (var kv in Heads)
                {
                    if (kv.Key == port || kv.Value.team == f.team || Time.frameCount - kv.Value.seen > 2) continue;
                    var d = kv.Value.head - faceHead.position;
                    if (d.sqrMagnitude < near) { near = d.sqrMagnitude; best = d; }
                }
            if (near == float.MaxValue)
            {
                // alone (a menu, a pose): now and then a glance aside
                float g = Mathf.Repeat(faceClock * 0.0031f + port * 0.29f, 1);
                return g > 0.8f ? new Vector2(face.look * 0.6f, 0) : g > 0.62f ? new Vector2(-face.look * 0.5f, 2) : Vector2.zero;
            }
            var v = eye.InverseTransformDirection(best);
            if (v.z < 0) v.z = 0; // (behind: as far round as they go)
            float yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, up = Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(yaw * 0.5f, -face.look, face.look), Mathf.Clamp(up * 0.6f, -9, 9));
        }

        // The inside of a mouth stays its own colours when the fur is another (two players on the same fighter), and out of the rim
        // light; only the eyelids, on the same little picture, take the fur's turn of hue.
        static readonly System.Collections.Generic.Dictionary<(Texture, int), Texture2D> mouthPictures = new System.Collections.Generic.Dictionary<(Texture, int), Texture2D>();

        static void StyleMouth(Material m, int altIndex, SkinTable table = null)
        {
            m.SetFloat("_RimKeep", 0.12f);
            m.SetFloat("_TintAmt", 0);
            float hue = m.GetFloat("_Hue");
            if (hue == 0 && table == null) return;
            m.SetFloat("_Hue", 0);
            if (table != null) m.SetFloat("_SkinOn", 0);
            if (!(m.GetTexture("_MainTex") is Texture2D was) || !was.isReadable) return;
            if (!mouthPictures.TryGetValue((was, altIndex), out var t) || t == null)
            {
                t = new Texture2D(was.width, was.height, TextureFormat.RGBA32, true) { name = was.name + " alt", wrapMode = was.wrapMode, filterMode = was.filterMode };
                var px = was.GetPixels();
                int cell = was.width / 8; // (face.py CELLS: the fifth is the lids)
                for (int i = 0; i < px.Length; i++)
                {
                    if (i % was.width / cell != 4) continue;
                    if (table != null) { px[i] = table.Paint(px[i]); continue; }
                    Color.RGBToHSV(px[i], out float h, out float s, out float v);
                    px[i] = Color.HSVToRGB(Mathf.Repeat(h + hue, 1), s, v);
                }
                t.SetPixels(px);
                t.Apply(true, false);
                mouthPictures[(was, altIndex)] = t;
            }
            m.SetTexture("_MainTex", t);
        }

        static bool PostFxCalm => BrawlCircuit.Render.PostFx.reducedMotion;
    }
}
