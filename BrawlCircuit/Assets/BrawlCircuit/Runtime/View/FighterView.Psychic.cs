// =============================================================================
// FighterView.Psychic.cs - Darwin's telekinesis made visible (FighterView's part):
//  * motes: small purple sparks orbiting his right hand (the one he holds out). Each is born round the palm and left in
//    the world as the hand moves on, so they trail every gesture. Calm in his stance; they swarm, grow and brighten when
//    he attacks, more the longer a smash is charged.
//  * levitation: a soft purple glow under his feet, drifting down and out, streaming behind him the faster he goes.
// Colours: deep purple #351064, aura #7928CA, bright particles #B65CFF, impact core #F0D5FF.
// The project has no particle module, so this is a small pool of cards moved here each frame. With the art pack's
// Darwin sheets (ui/kit/fx) the motes are its eight particles (orb, sparkle, neuron, synapse, hex node, brainwave, ring,
// diamond: psy-motes, one per row, each looping its own four frames), his palm holds the steady charge sphere
// (psy-palm-glow), and the levitation glow is EffectsView's (psy-hover under his feet, psy-wisp as he moves:
// EffectsView.Moves.cs, DarwinLoops), so no motes drop from his feet. Without them: plain glowing spheres.
// On for the fighter whose id is "darwin". Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly Color PsyAura = new Color(0x79 / 255f, 0x28 / 255f, 0xCA / 255f);
        static readonly Color PsyBright = new Color(0xB6 / 255f, 0x5C / 255f, 0xFF / 255f);
        static readonly Color PsyCore = new Color(0xF0 / 255f, 0xD5 / 255f, 0xFF / 255f);

        class Mote
        {
            public Transform t;
            public Renderer r;
            public Vector3 pos, vel, centre; // centre: the palm as it was when the mote was born (it circles that)
            public float age, life, size, spin, phase, radius;
            public bool orbit;
            public int row, frame0; // the pack's particle (its row of psy-motes) and where in its four frames it starts
        }

        Mote[] psyMotes;
        Transform psyHolder;
        Transform psyHand, psyFootL, psyFootR;
        MaterialPropertyBlock psyBlock;
        float psyHandDebt, psyLiftDebt; // fractional motes owed (spawn rate x time)
        int psyNext;
        static Mesh moteMesh;
        bool psySheet, psyHoverSheet; // the pack's psy-motes are the motes; its psy-hover is the levitation glow
        int moteCols = 4, moteRows = 8;
        float moteFps = 24;
        Transform psyPalm; Renderer psyPalmR; // the pack's charge sphere in his palm
        int palmCols, palmRows, palmFrames;
        float palmFps, psyTime, palmK = 1;
        static readonly int SheetFrameId = Shader.PropertyToID("_Frame"), SheetColorId = Shader.PropertyToID("_Color");
        // where Darwin's feet are (world space, by port) for EffectsView's levitation glow under them; set while he's shown
        public static readonly System.Collections.Generic.Dictionary<int, Vector3> PsyFeet = new System.Collections.Generic.Dictionary<int, Vector3>();
        // how often each of the pack's particles is picked: mostly orbs and sparkles, the shapes now and then
        static readonly float[] MoteRowOdds = { 0.30f, 0.17f, 0.14f, 0.11f, 0.08f, 0.08f, 0.06f, 0.06f };

        void BuildPsychic(Transform parent)
        {
            if (def.id != "darwin" || !EffectsView.DarwinPsyFx) return;
            psyHand = Bone("hand.r");
            psyFootL = Bone("foot.l");
            psyFootR = Bone("foot.r");
            if (psyHand == null) return;
            if (moteMesh == null)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                moteMesh = s.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(s);
            }
            var sheetMat = EffectsView.SheetMaterial("psy-motes", out moteCols, out moteRows, out _, out moteFps);
            psySheet = sheetMat != null;
            psyHoverSheet = EffectsView.HasSheet("psy-hover");
            // additive, colour from _Color only (the sphere has no vertex colours; the pack's particles are grey, so the
            // same colour ramp tints them)
            var mat = psySheet ? sheetMat : Mats.Unlit(Color.white, true);
            var mesh = psySheet ? EffectsView.SheetCardMesh() : moteMesh;
            psyBlock = new MaterialPropertyBlock();
            var holder = psyHolder = new GameObject("psyMotes").transform;
            holder.SetParent(parent, false);
            var palmMat = EffectsView.SheetMaterial("psy-palm-glow", out palmCols, out palmRows, out palmFrames, out palmFps);
            if (palmMat != null)
            {
                var pg = new GameObject("psyPalm");
                pg.transform.SetParent(holder, false);
                pg.AddComponent<MeshFilter>().sharedMesh = EffectsView.SheetCardMesh();
                psyPalmR = pg.AddComponent<MeshRenderer>();
                psyPalmR.sharedMaterial = palmMat;
                psyPalmR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psyPalmR.receiveShadows = false;
                psyPalm = pg.transform;
                pg.SetActive(false);
            }
            psyMotes = new Mote[96];
            for (int i = 0; i < psyMotes.Length; i++)
            {
                var go = new GameObject("mote");
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                psyMotes[i] = new Mote { t = go.transform, r = r, age = 1, life = 0 };
            }
        }

        Mote NextMote()
        {
            var m = psyMotes[psyNext];
            psyNext = (psyNext + 1) % psyMotes.Length;
            return m;
        }

        // Each frame: new motes round his palm (as many and as big as what he's doing calls for) and under his feet; every
        // mote moved on, faded through his palette and put away when it's done.
        void UpdatePsychic(Fighter f, bool hidden, float dtFrames)
        {
            if (psyMotes == null) return;
            float dt = Mathf.Max(0, dtFrames) / 60f;
            bool on = !hidden && root.activeSelf;
            float h = (float)def.height;
            var cam = Camera.main;
            var camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 feetNow = psyFootL != null && psyFootR != null ? (psyFootL.position + psyFootR.position) * 0.5f : psyHand.position;
            if (on) PsyFeet[f.port] = feetNow; else PsyFeet.Remove(f.port);
            psyTime += dt;
            if (on && dt > 0)
            {
                bool acting = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL
                              || f.state == FState.THROW || f.state == FState.GRAB;
                float charge = f.charging ? Mathf.Clamp01(f.chargeFrames / 60f) : 0;
                float k = acting ? 1.35f + 0.9f * charge : 1;
                psyHandDebt += (acting ? 55 + 70 * charge : 16) * dt;
                var palm = psyHand.position;
                while (psyHandDebt >= 1)
                {
                    psyHandDebt -= 1;
                    var m = NextMote();
                    m.orbit = true;
                    m.centre = palm;
                    m.radius = h * Random.Range(0.025f, 0.06f) * (acting ? 1.2f : 1);
                    m.phase = Random.Range(0f, Mathf.PI * 2);
                    m.spin = Random.Range(2.2f, 3.6f) * (Random.value < 0.5f ? -1 : 1) * (acting ? 1.6f : 1);
                    m.vel = new Vector3(0, Random.Range(0.4f, 1.2f), 0) * h * 0.02f; // the orbit itself drifts up a little
                    m.age = 0;
                    m.life = Random.Range(0.55f, 1.0f);
                    m.size = h * Random.Range(0.010f, 0.022f) * k;
                    m.pos = palm;
                    m.row = PickMoteRow();
                    m.frame0 = Random.Range(0, 4);
                    m.t.gameObject.SetActive(true);
                }
                // the levitation glow: between his feet, at their height (he floats over the floor), streaming behind him
                bool floating = f.grounded && f.state != FState.KNOCKDOWN && f.state != FState.DOWN_WAIT
                                && f.state != FState.LEDGE_HANG && f.state != FState.LEDGE_CATCH;
                float speed = Mathf.Abs((float)f.vx);
                psyLiftDebt += psyHoverSheet ? 0 : (floating ? 20 + 18 * Mathf.Min(1, speed / 1.5f) : f.grounded ? 0 : 5) * dt;
                Vector3 feet = feetNow;
                while (psyLiftDebt >= 1)
                {
                    psyLiftDebt -= 1;
                    var m = NextMote();
                    m.orbit = false;
                    float a = Random.Range(0f, Mathf.PI * 2), r = h * 0.09f * Mathf.Sqrt(Random.value);
                    m.pos = feet + new Vector3(Mathf.Cos(a) * r, -h * 0.01f, Mathf.Sin(a) * r * 0.6f);
                    m.vel = new Vector3(-(float)f.vx * 18f + Random.Range(-1f, 1f), -h * Random.Range(0.02f, 0.05f), 0);
                    m.age = 0;
                    m.life = Random.Range(0.45f, 0.85f);
                    m.size = h * Random.Range(0.018f, 0.04f);
                    m.row = 0;
                    m.frame0 = Random.Range(0, 4);
                    m.t.gameObject.SetActive(true);
                }
            }
            foreach (var m in psyMotes)
            {
                if (m.age >= m.life) continue;
                if (!on) { m.age = m.life; m.t.gameObject.SetActive(false); continue; }
                m.age += dt;
                float u = m.age / m.life;
                if (u >= 1) { m.t.gameObject.SetActive(false); continue; }
                if (m.orbit)
                {
                    // round the palm where it was born, the ring tightening as it fades (drawn back in)
                    m.phase += m.spin * dt * Mathf.PI;
                    m.centre += m.vel * dt;
                    float rr = m.radius * (1 - 0.45f * u);
                    m.pos = m.centre + new Vector3(Mathf.Cos(m.phase) * rr, Mathf.Sin(m.phase * 0.7f) * rr * 0.6f, Mathf.Sin(m.phase) * rr);
                }
                else m.pos += m.vel * dt;
                m.t.position = m.pos;
                float grow = u < 0.2f ? 0.4f + 3 * u : 1 - 0.8f * (u - 0.2f) / 0.8f;
                // (a pack particle is drawn about a third of its card across, with its glow round it: the card is bigger)
                m.t.localScale = Vector3.one * m.size * grow * (psySheet ? 3f : 1);
                if (psySheet)
                {
                    m.t.rotation = camRot; // a card, so it faces the camera
                    int fr = m.row * moteCols + (m.frame0 + (int)(m.age * moteFps * 0.5f)) % moteCols;
                    psyBlock.SetVector(SheetFrameId, new Vector4(moteCols, moteRows, fr, 0));
                }
                // core-white when new, bright violet, then the deep aura as it goes
                Color c = u < 0.35f ? Color.Lerp(PsyCore, PsyBright, u / 0.35f) : Color.Lerp(PsyBright, PsyAura, (u - 0.35f) / 0.65f);
                c.a = (u < 0.15f ? u / 0.15f : 1 - (u - 0.15f) / 0.85f) * (psySheet ? 1 : 0.9f);
                psyBlock.SetColor(SheetColorId, c);
                m.r.SetPropertyBlock(psyBlock);
            }
            // the pack's charge sphere held in his palm: calm in his stance, bigger and hotter as he attacks or charges
            if (psyPalm != null)
            {
                if (psyPalm.gameObject.activeSelf != on) psyPalm.gameObject.SetActive(on);
                if (on)
                {
                    bool acting = f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.SPECIAL
                                  || f.state == FState.THROW || f.state == FState.GRAB;
                    float charge = f.charging ? Mathf.Clamp01(f.chargeFrames / 60f) : 0;
                    palmK = Mathf.MoveTowards(palmK, acting ? 1.35f + 0.9f * charge : 1, dt * 4);
                    psyPalm.position = psyHand.position;
                    psyPalm.rotation = camRot;
                    psyPalm.localScale = Vector3.one * h * 0.2f * palmK;
                    psyBlock.SetVector(SheetFrameId, new Vector4(palmCols, palmRows, Mathf.Floor(psyTime * palmFps) % Mathf.Max(1, palmFrames), 0));
                    var pc = Color.Lerp(PsyBright, PsyCore, 0.25f + 0.25f * (palmK - 1));
                    pc.a = 0.85f;
                    psyBlock.SetColor(SheetColorId, pc);
                    psyPalmR.SetPropertyBlock(psyBlock);
                }
            }
        }

        static int PickMoteRow()
        {
            float r = Random.value;
            for (int i = 0; i < MoteRowOdds.Length; i++)
            {
                r -= MoteRowOdds[i];
                if (r <= 0) return i;
            }
            return 0;
        }
    }
}
