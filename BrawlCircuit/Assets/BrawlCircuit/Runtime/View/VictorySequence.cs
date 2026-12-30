// =============================================================================
// VictorySequence.cs - plays one fighter's victory (a VictoryDef from data/victories.json) on the results stage.
//
// Everything a viewer sees is worked out from the sequence's clock alone (where each actor is, what clip they're in and how far,
// what they hold, the shot), so jumping the clock (a skip straight to the final pose) lands exactly where playing it through
// would. Only the one-shot events (effects, sounds, a camera bump, a banner) fire as the clock passes them, and a skip passes
// over them. Actors: [0] the winner (ResultsStage's puppet), then the extras the entry lists: the M&M partner (ResultsStage's
// puppet of her, only when she's standing at the end: Sim Victory.Celebrants), or puppets made here (Naruto's clones, Beast
// Boy's gorilla), destroyed with the sequence. Props hang off bones or stand in the scene; effects go to the stage's
// EffectsView, sounds to its own AudioSource: all of it stops and goes when the screen does (Destroy).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class VictorySequence
    {
        class Actor
        {
            public FighterView view;
            public Fighter fake;
            public CharacterDef def;
            public bool own;     // made here (destroyed with the sequence)
            public int baseEndo; // Iron Man's armour as the match left it
            public VicActor spec;
        }

        class PropState
        {
            public VicProp spec;
            public GameObject go;
            public int phase = -2;
            public bool snapped;
            public Vector3 snapPos;
            public Quaternion snapRot;
        }

        public readonly VictoryDef def;
        readonly Transform stage;
        readonly EffectsView fx;
        readonly List<Actor> actors = new List<Actor>();
        readonly List<PropState> props = new List<PropState>();

        // Everything this sequence draws besides effects: its actors and its props.
        public void AddRoots(List<GameObject> into)
        {
            foreach (var a in actors) if (a?.view?.root != null) into.Add(a.view.root);
            foreach (var p in props) if (p.go != null) into.Add(p.go);
        }

        // The highest point of the props on show, in the given space.
        public float PropsTop(Transform space)
        {
            float top = float.MinValue;
            foreach (var p in props)
                if (p.go != null && p.go.activeInHierarchy)
                    foreach (var r in p.go.GetComponentsInChildren<Renderer>())
                        if (r.enabled) top = Mathf.Max(top, space.InverseTransformPoint(r.bounds.max).y);
            return top;
        }
        readonly float slotX, slotY, H; // where they stand (slotY: the top of their podium)
        readonly bool teammate;
        readonly AudioSource audio;
        readonly Func<string, AudioClip> loadClip;
        readonly List<(float t, float amount, float dur)> shakes = new List<(float, float, float)>();
        public readonly List<(string text, float t, float dur, Color c)> banners = new List<(string, float, float, Color)>();
        readonly float[] emitAcc;
        float lastS = -1;
        bool skipped;
        public bool reducedMotion;
        public bool lowFx; // Low performance: half the effects (the shot still moves)
        public float volume = 1;

        float victimTall; // the cutscene's victim's height (game units)

        public VictorySequence(VictoryDef d, Transform stage, EffectsView fx, FighterView mainView, Fighter mainFake, CharacterDef mainDef,
                               FighterView mateView, Fighter mateFake, CharacterDef mateDef, int alt, float slotX, bool teammate,
                               AudioSource audio, Func<string, AudioClip> loadClip, float slotY = 0)
        {
            def = d;
            this.stage = stage;
            this.fx = fx;
            this.slotX = slotX;
            this.slotY = slotY;
            this.teammate = teammate;
            this.audio = audio;
            this.loadClip = loadClip;
            H = (float)mainDef.height;
            actors.Add(new Actor { view = mainView, fake = mainFake, def = mainDef, baseEndo = mainFake.endoStage, spec = d.actors[0] });
            for (int i = 1; i < d.actors.Count; i++)
            {
                var spec = d.actors[i];
                if (spec.ch == "mate" || spec.ch == "victim") // (a cutscene's victim comes in the mate's place: BreakerScene.cs)
                {
                    actors.Add(mateView != null ? new Actor { view = mateView, fake = mateFake, def = mateDef, spec = spec } : null);
                    if (spec.ch == "victim" && mateDef != null) victimTall = (float)mateDef.height;
                    continue;
                }
                var cd = GameData.Character(spec.ch);
                if (cd == null) { actors.Add(null); continue; }
                var fake = new Fighter(90 + i, cd, new SpawnPoint { x = slotX, y = 0, facing = -1 }, 1, false) { grounded = true };
                var view = new FighterView(stage, fake, cd, cd.id == mainDef.id ? alt : 0) { puppet = true, forceHidden = true };
                actors.Add(new Actor { view = view, fake = fake, def = cd, own = true, spec = spec });
            }
            foreach (var a in actors) a?.view.SetRim(d.light);
            foreach (var p in d.props) props.Add(new PropState { spec = p, go = MakeProp(p) });
            emitAcc = new float[d.emitters.Count];
        }

        GameObject MakeProp(VicProp p)
        {
            GameObject go = null;
            if (p.id != null)
            {
                var asset = ModelLibrary.Get("assets/models/props/" + p.id + ".glb");
                if (asset == null) { Debug.LogWarning("Victory prop missing: " + p.id); return null; }
                go = asset.Instantiate(stage);
            }
            else if (p.shape == "spot" || p.shape == "glow")
            {
                // a light: a cone from above, or a soft disc, added on in its colour
                go = new GameObject(p.shape);
                go.transform.SetParent(stage, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.shape == "spot" ? EffectsView.SpotMesh() : EffectsView.DiscMesh();
                go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(p.color, true);
            }
            else if (p.shape != null)
            {
                var type = p.shape == "cylinder" ? PrimitiveType.Cylinder : p.shape == "sphere" ? PrimitiveType.Sphere : p.shape == "quad" ? PrimitiveType.Quad : PrimitiveType.Cube;
                go = Mats.Primitive(type, stage, Mats.Toon(p.color, null, 0.0035f));
            }
            if (go != null) go.SetActive(false);
            return go;
        }

        // The point in the clock a sequence plays at: a teammate in a team battle skips the entrance (they're already on their spot).
        float Clock(float s) => teammate ? Mathf.Max(s, def.enterUntil) : s;

        // Where an actor stands at time s (stage space), and which way they face.
        // "vy": heights of the cutscene's victim on top of "y" (Luxo Jr. landing on their head, whoever they are)
        Vector3 Pos(int i, float s) => new Vector3(slotX + VictoryData.Eval(def.path, "x", s, 0, i) * H,
                                                   slotY + VictoryData.Eval(def.path, "y", s, 0, i) * H + VictoryData.Eval(def.path, "vy", s, 0, i) * victimTall,
                                                   VictoryData.Eval(def.path, "z", s, i == 0 ? 0 : 0.15f, i) * H);
        float Yaw(int i, float s) => VictoryData.Eval(def.path, "yaw", s, 90, i);

        public bool Skipped => skipped;

        public float Real; // the cutscene's own clock, going on while a blow holds the picture still (BreakerScene.Held)

        // Straight to the final pose: the clock jumps to the end; the one-shots on the way are passed over.
        public void Skip() { skipped = true; banners.Clear(); }

        public void Update(float seqTime, float time, float dt)
        {
            float s = Clock(seqTime), dtFrames = Mathf.Min(4, dt * 60);
            bool jumped = skipped && lastS < def.end;
            if (skipped && s < def.end) s = def.end;
            // one-shot events the clock went past (none on a skip's jump)
            if (!jumped)
                foreach (var e in def.events)
                    if (e.t > lastS && e.t <= s && (!teammate || e.t >= def.enterUntil)) Fire(e, s);
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (a == null) continue;
                bool on = i == 0 || (s >= a.spec.on0 && (a.spec.on1 < 0 || s < a.spec.on1));
                if (i == 0) foreach (var (o0, o1) in def.mainOff) if (s >= o0 && s < o1) on = false;
                a.view.forceHidden = !on;
                a.view.hideAttached = def.hideHeld;
                var p = Pos(i, s);
                a.fake.x = a.fake.prevX = p.x;
                a.fake.y = a.fake.prevY = p.y;
                a.fake.grounded = p.y - slotY <= 0.01f * H;
                if (a.fake.state != FState.IDLE) a.fake.EnterState(FState.IDLE);
                // states held from their event on: a morph, armour off, the rim light
                string morph = null;
                int endo = 0;
                bool hatOut = false, fists = false, handsOut = false;
                string morphClip = null;
                float morphScale = 1, morphFrom = 0;
                foreach (var e in def.events)
                {
                    if (e.t > s) break;
                    if (e.actor != i) continue;
                    if (e.hasMorph)
                    {
                        morph = string.IsNullOrEmpty(e.morph) ? null : e.morph;
                        morphClip = e.morphClip;
                        morphScale = e.morphScale;
                        morphFrom = e.t;
                    }
                    if (e.hasEndo) endo += e.endo;
                    if (e.hasRim) a.view.SetRim(e.rim);
                    if (e.hasHat) hatOut = e.hatOut;
                    if (e.hasFists) fists = e.fists;
                    if (e.hasHands) handsOut = e.hands;
                }
                a.fake.hatOut = hatOut;
                a.view.forceFists = fists;
                a.view.forceHands = handsOut;
                a.view.forceMorph = morph;
                a.view.forceMorphClip = morphClip;
                a.view.forceMorphScale = morphScale;
                a.view.forceMorphAt = s - morphFrom;
                if (a.def.endo != null) a.fake.endoStage = Mathf.Clamp(a.baseEndo + endo, 0, Mathf.Max(a.def.endo.stages.Count, a.def.endo.parts.Count + 1));
                PlayClip(i, a, s);
                a.view.busySlot = null;
                foreach (var ps in props)
                {
                    if (ps.spec.actor != i || ps.go == null) continue;
                    int k = PhaseAt(ps.spec, s);
                    if (k >= 0 && ps.spec.phases[k].bone != null && ps.spec.phases[k].bone.Contains("handslot")) a.view.busySlot = a.view.Bone(ps.spec.phases[k].bone);
                }
                a.view.ward = VictoryData.Eval(def.path, "ward", s, 0, i); // (hands held out in front to keep somebody off: FighterView.Ward.cs)
                a.view.lookYaw = VictoryData.Eval(def.path, "lookYaw", s, 0, i); // (looking about, and up, and taking fright: FighterView.SceneLook.cs)
                a.view.lookPitch = VictoryData.Eval(def.path, "lookPitch", s, 0, i);
                a.view.shock = VictoryData.Eval(def.path, "shock", s, 0, i);
                a.view.sit = VictoryData.Eval(def.path, "sit", s, 0, i); // (sat in a chair, shocked in it: FighterView.SceneSit.cs)
                a.view.sceneLamp = VictoryData.Eval(def.path, "lamp", s, 0, i); // (Finn's spots, brighter or put out: FighterView.Finn.cs)
                a.view.zap = VictoryData.Eval(def.path, "zap", s, 0, i) * (reducedMotion ? 0.35f : 1);
                if (a.view.zap > 0.4f && !BrawlCircuit.Render.PostFx.reducedFlashes && Mathf.FloorToInt(s * 11) != Mathf.FloorToInt(lastS * 11)) a.view.Blink(new Color(0.30f, 0.62f, 0.80f), 1, 3);
                a.view.Update(a.fake, 1, time, dtFrames);
                var rt = a.view.root.transform;
                // turned to its yaw, then tipped: tilt (degrees) pitches it forward about its feet (90: flat, head first, the way it
                // faces: a flight), bank rolls it about the way it faces (its root's +X)
                rt.localRotation = Quaternion.Euler(0, Yaw(i, s), 0) * Quaternion.Euler(0, 0, -VictoryData.Eval(def.path, "tilt", s, 0, i))
                                   * Quaternion.Euler(VictoryData.Eval(def.path, "bank", s, 0, i), 0, 0);
                rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, p.z);
                // just hit: shaking where they are, hard and then less
                if (!reducedMotion)
                    foreach (var e in def.events)
                        if (e.hit > 0 && e.actor == i && Real >= e.t && Real < e.t + 0.22f)
                        {
                            float left = 1 - (Real - e.t) / 0.22f;
                            rt.localPosition += new Vector3(Mathf.Sin(Real * 190) * 0.075f, Mathf.Sin(Real * 143) * 0.035f, 0) * H * left * (0.5f + 0.5f * e.hit);
                        }
                // squash and stretch (Cuphead's bounces): across and up, about the feet
                rt.localScale = new Vector3(VictoryData.Eval(def.path, "sx", s, 1, i), VictoryData.Eval(def.path, "sy", s, 1, i), VictoryData.Eval(def.path, "sx", s, 1, i));
            }
            foreach (var a in actors) // sat down: their hips on the seat (everyone drawn to the chair's size, big or small)
            {
                if (a == null || a.view.sit <= 0) continue;
                var rt = a.view.root.transform;
                float tall = (float)a.def.height, k = Mathf.Clamp(H * 1.22f / tall, 0.4f, 1.6f);
                rt.localScale *= Mathf.Lerp(1, k, a.view.sit);
                var hips = a.view.Bone("hips");
                if (hips != null) rt.position += (rt.position + stage.up * tall * k * 0.10f - hips.position) * a.view.sit;
            }
            foreach (var ps in props) PlaceProp(ps, s);
            // emitters: kept going while their window's open (half as many with Reduced Motion)
            for (int k = 0; k < def.emitters.Count; k++)
            {
                var em = def.emitters[k];
                if (s < em.from || (em.to >= 0 && s >= em.to)) continue;
                var a = em.actor < actors.Count ? actors[em.actor] : null;
                if (a == null || (em.bone != null && a.view.forceHidden)) continue; // (one placed off a hidden actor's spot still runs: an anchor)
                emitAcc[k] += em.rate * dt * (reducedMotion || lowFx ? 0.5f : 1);
                while (emitAcc[k] >= 1)
                {
                    emitAcc[k] -= 1;
                    fx.VictoryFx(em.fx, At(a, em.actor, em.bone, em.at, s), em.color, H / 45f * em.size);
                }
            }
            for (int b = banners.Count - 1; b >= 0; b--) if (s > banners[b].t + banners[b].dur) banners.RemoveAt(b);
            lastS = s;
        }

        // A point on an actor: one of their bones, else `at` (heights) from where they stand.
        Vector3 At(Actor a, int i, string bone, Vector3 at, float s)
        {
            var b = bone != null ? a.view.Bone(bone) : null;
            if (b != null) return stage.InverseTransformPoint(b.position) + at * H;
            return Pos(i, s) + at * H;
        }

        void Fire(VicEvent e, float s)
        {
            var a = e.actor < actors.Count ? actors[e.actor] : null;
            if (e.fx != null && a != null && (!reducedMotion || e.fx != "flash"))
                fx.VictoryFx(e.fx, At(a, e.actor, e.bone, e.at, s), e.color, H / 45f * e.size, reducedMotion || lowFx ? e.count / 2 : e.count, e.dur);
            if (e.hit > 0 && a != null)
            {
                // (on the body, however it's turned: `at` is where they stand)
                string on = e.bone ?? (a.view.Bone("chest") != null ? "chest" : a.view.Bone("spine") != null ? "spine" : null);
                if (a.view.zap <= 0) fx.SceneBlow(At(a, e.actor, on, on != null ? new Vector3(0, 0, e.at.z) : e.at, s), e.dir, (float)a.def.height, e.hit);
                a.view.Ouch(e.hit);
            }
            if (e.sfx != null && audio != null)
            {
                var clip = loadClip?.Invoke(e.sfx);
                if (clip != null) audio.PlayOneShot(clip, e.vol * volume);
            }
            if (e.shake && !reducedMotion) shakes.Add((e.t, e.amount, e.dur));
            if (e.banner != null) banners.Add((e.banner, e.t, e.dur, e.color));
        }

        // The camera bump now (0..1 of a fighter's height x 0.04): only heavy impacts have one, none with Reduced Motion.
        public float Shake(float seqTime)
        {
            float s = Clock(seqTime), sum = 0;
            foreach (var (t, amount, dur) in shakes)
                if (s >= t && s < t + dur) sum += amount * (1 - (s - t) / dur);
            return reducedMotion ? 0 : sum;
        }

        // The shot at time s: Reduced Motion holds the final one throughout.
        public float Cam(string key, float seqTime, float fallback)
        {
            float s = Clock(seqTime);
            if (reducedMotion) s = 1e6f;
            return VictoryData.Eval(def.camera, key, s, fallback);
        }

        void PlayClip(int i, Actor a, float s)
        {
            VicClip c = null, first = null;
            foreach (var k in def.clips)
            {
                if (k.actor != i) continue;
                first ??= k;
                if (k.t <= s) c = k;
            }
            c ??= first;
            if (c == null) { a.view.showClip = null; return; }
            a.view.showFade = c.fade;
            if (c.state != null)
            {
                string name = a.view.StateClip(c.state);
                a.view.showClip = name;
                a.view.showOnce = c.once;
                float len = Mathf.Max(0.0001f, a.view.ClipLength(name));
                if (c.state == "walk" || c.state == "run" || c.state == "dash")
                {
                    // in step with the ground covered since this clip began: no sliding feet
                    var d0 = Pos(i, s) - Pos(i, Mathf.Min(s, c.t));
                    float dist = new Vector2(d0.x, d0.z).magnitude;
                    a.view.showClipTime = dist / Mathf.Max(0.01f, a.view.StrideLength(c.state)) * len;
                }
                else a.view.showClipTime = (s - c.t) * c.speed;
                return;
            }
            a.view.showClip = c.clip;
            a.view.showOnce = !c.loop;
            a.view.showClipTime = c.from + Mathf.Max(0, s - c.t) * c.speed;
        }

        static int PhaseAt(VicProp p, float s)
        {
            int k = -1;
            for (int i = 0; i < p.phases.Count; i++) if (p.phases[i].t <= s) k = i;
            return k;
        }

        // Where a prop is in one of its phases, not moving (on its bone, or set down in the scene). A light (a spotlight cone, a
        // glow) always faces the camera.
        (Vector3 pos, Quaternion rot, float scale) Target(VicProp p, VicPhase ph, Actor a)
        {
            bool light = p.shape == "spot" || p.shape == "glow";
            var refBone = a.view.Bone("handslot.r") ?? a.view.Holder;
            float scale = p.id != null ? refBone.lossyScale.x : H;
            var bone = ph.bone == "model" ? a.view.Model : ph.bone != null ? a.view.Bone(ph.bone) : null;
            if (bone != null)
            {
                if (p.id != null) scale = bone.lossyScale.x;
                return (bone.TransformPoint(ph.pos), light ? stage.rotation * Quaternion.Euler(ph.rot) : bone.rotation * Quaternion.Euler(ph.rot), scale);
            }
            var f = ph.floor ?? Vector3.zero;
            return (stage.TransformPoint(new Vector3(slotX + f.x * H, slotY + f.y * H, f.z * H)), stage.rotation * Quaternion.Euler(ph.rot), scale);
        }

        void PlaceProp(PropState ps, float s)
        {
            if (ps.go == null) return;
            var p = ps.spec;
            var a = p.actor < actors.Count ? actors[p.actor] : null;
            int k = PhaseAt(p, s);
            bool show = a != null && !a.view.forceHidden && k >= 0 && !p.phases[k].hide;
            if (k != ps.phase)
            {
                // entering a phase: from wherever it was showing, else from where its last phase put it (a phase can be over
                // within a frame: a brick that appears up high and falls at once still falls)
                ps.snapped = false;
                if (ps.go.activeSelf)
                {
                    ps.snapped = true;
                    ps.snapPos = ps.go.transform.position;
                    ps.snapRot = ps.go.transform.rotation;
                }
                else if (a != null && k > 0 && !p.phases[k - 1].hide)
                {
                    var (sp, sr, _) = Target(p, p.phases[k - 1], a);
                    ps.snapped = true;
                    ps.snapPos = sp;
                    ps.snapRot = sr;
                }
                ps.phase = k;
            }
            if (ps.go.activeSelf != show) ps.go.SetActive(show);
            if (!show) return;
            var ph = p.phases[k];
            var (pos, rot, baseScale) = Target(p, ph, a);
            if (ph.dur > 0 && ps.snapped && s < ph.t + ph.dur)
            {
                float u = Mathf.Clamp01((s - ph.t) / ph.dur);
                if (ph.fall) pos = Vector3.Lerp(ps.snapPos, pos, u * u);
                else if (ph.arc >= 0) pos = Vector3.Lerp(ps.snapPos, pos, u) + stage.up * ph.arc * H * 4 * u * (1 - u);
                else pos = Vector3.Lerp(ps.snapPos, pos, Mathf.SmoothStep(0, 1, u));
                rot = Quaternion.Slerp(ps.snapRot, rot, ph.arc >= 0 || ph.fall ? u : Mathf.SmoothStep(0, 1, u));
                if (ph.spin != 0) rot = rot * Quaternion.Euler(0, 0, ph.spin * (s - ph.t));
            }
            float grow = 1;
            if (ph.scale != 1 || (k > 0 && p.phases[k - 1].scale != 1))
            {
                float from = k > 0 ? p.phases[k - 1].scale : 1;
                grow = ph.dur > 0 ? Mathf.Lerp(from, ph.scale, Mathf.SmoothStep(0, 1, Mathf.Clamp01((s - ph.t) / ph.dur))) : ph.scale;
            }
            float pop = grow;
            if (p.pop > 0)
            {
                float u = Mathf.Clamp01((s - p.phases[0].t) / p.pop);
                pop *= u < 1 ? Mathf.Sin(u * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f) : 1;
            }
            var tr = ps.go.transform;
            tr.position = pos;
            tr.rotation = rot;
            tr.localScale = (p.id != null ? Vector3.one * baseScale * p.scale : p.size * H * p.scale) * pop;
        }

        public void Destroy()
        {
            foreach (var ps in props) if (ps.go != null) UnityEngine.Object.Destroy(ps.go);
            props.Clear();
            foreach (var a in actors) if (a != null && a.own) a.view.Destroy();
            actors.Clear();
            banners.Clear();
        }
    }
}
