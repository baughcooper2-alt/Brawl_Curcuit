// Draws the sim's projectiles and built blocks (presentation only).
//   * fire, acid, ice and energy shots, and laser bolts ("fireball", "acid", "icespike", "freeze", "beam", "bullet",
//     "disintegrate", and any shot without a look of its own): ProjectilesView.Elements.cs
//   * visual "brick" / "joint" / "mug": the prop model, tumbling
//   * visual "rocket": a rocket body with a smoky trail; "none": not drawn (an explosion's
//     blast area - the explosion effect draws it)
//   * visual "smoke": a soft drifting cloud; "smokering": a smoke O-ring (Sassy's blown smoke), widening as it drifts
//   * visual "pee": a small yellow drop; each owner's drops still falling are joined into one unbroken stream from where
//     they leave him (UpdatePee: Sassy's pee)
//   * visual "handcuffs" / "ball": Sassy's handcuffs and volleyball, tumbling
//   * visual "fourwheeler": Donny's riderless four-wheeler driving along the floor; "grenade" tumbling; "mine" lying flat
//   * visual "scourge_anchor": Scourge's anchor and its chain (ProjectilesView.Scourge.cs)
//   * visual "clone": the owner's own fighter model running (Naruto's shadow clones)
//   * visual "slowsign": Mike Nolan's SLOW sign, its octagon on the hitbox: pops up out of the
//     ground with a wobble, stands there, and sinks back down before it's gone
//   * visual "puppetbox": Freddy's Marionette box sitting on the floor, jiggling to its music;
//     "puppetjack": the box opened, the Marionette springing up out of it (and sinking back at the end)
//   * Crazy Dave's: "pvzpea" / "pvzmelon" tumbling; "pvzsquashfall" upright, stretching as it drops; "pvzmine" his potato
//     mine in the dirt (its "buried" node: the stalk and bulb, until it's armed; then its "armed" node pops up);
//     "pvzmelonpultspent" the melon-pult left standing after it's flung him (facing the way he did, shrinking away)
//   * Mr. Monopoly's: "mmtok_<kind>" his silver tokens hopping along upright, facing the way they go, rocking with each hop;
//     "mmcatpounce" the cat on whoever it pounced on, clawing; "mmironpin" the iron pressed down on whoever it pinned, steaming;
//     "mmthimblecap" the thimble on someone's head; "mmmissile" nose first along its flight with a flame; "mmhouse" /
//     "mmhotel" standing on the board, then sliding; "mmhatfly" his top hat flipping over and over; "mmtrain" the Reading
//     Railroad's locomotive charging along
// Blocks (Lego bricks) are drawn as studded bricks in the builder's colour.
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        class Entry
        {
            public GameObject go;
            public Material core, halo;
            public Transform model;
            public int krAge = -1;                  // Kurenai's full moon: the frame it last left petals on
            public bool portalOwn;                  // Darwin's portal: his own model (not the singularity stand-in)
            public Vector3 baseScale = Vector3.one; // the prop model's own drawn scale
            public Transform spikes;                // a spike trap's spikes (shrunk into its plate until it springs)
            public Transform puppet2; // Freddy's Marionette, springing out of its box
            public Transform buried, armed; // Crazy Dave's potato mine: its two looks
            public Transform bulbCore, bulbHalo; // ...and the red glow on its bulb once it's armed
            public Material bulbCoreMat, bulbHaloMat;
            public FighterView puppet;
            public Fighter fake;
            public string visual;
            public int lastAge = -1; // (Jackpot's gusts: the last tick that drew one)
            public Color color;
            public float r;
            public bool seen;
            public bool rolling;      // a boulder: turned as far as it's gone
            public float roll, lastX;
            public ShotLook look;     // an elemental shot's (ProjectilesView.Elements.cs)
            public Transform[] parts; // ...its flames, lumps or stars
            public float shed;        // frames toward its next particles
            public Renderer quad;     // a shot drawn by a shader on a quad (Cuphead's: ProjectilesView.Cuphead.cs)
            public MaterialPropertyBlock block; // ...its own time and seed on the shared material
            public Vector2 dir;       // the way it was last going
        }

        // Crazy Dave's armed potato mine: its bulb glows red and blinks, as in the game (a bright red core on the bulb at the top
        // of its stalk, a soft red halo round it, pulsing about twice a second). Not lit while it's still arming under the dirt.
        // pop: how far up out of the dirt it has popped (the bulb rides on top).
        void MineBulb(Entry e, bool armed, float pop, float time)
        {
            if (e.model == null) return;
            if (e.bulbCore == null)
            {
                e.bulbCoreMat = Mats.Unlit(new Color(1f, 0.15f, 0.08f), true);
                e.bulbHaloMat = Mats.Unlit(new Color(1f, 0.1f, 0.05f, 0.3f), true);
                e.bulbCore = Mats.Primitive(PrimitiveType.Sphere, e.model, e.bulbCoreMat).transform;
                e.bulbHalo = Mats.Primitive(PrimitiveType.Sphere, e.model, e.bulbHaloMat).transform;
                e.bulbCore.name = "bulb glow";
                e.bulbHalo.name = "bulb halo";
            }
            e.bulbCore.gameObject.SetActive(armed);
            e.bulbHalo.gameObject.SetActive(armed);
            if (!armed) return;
            // (the bulb sits on top of the stalk: 0.45 up and a little to the front in the mine model's own units)
            var at = new Vector3(0, 0.45f * pop, -0.096f);
            float blink = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2 * 1.8f);
            float k = 0.35f + 0.65f * blink;
            e.bulbCore.localPosition = at;
            e.bulbCore.localScale = Vector3.one * 0.115f;
            e.bulbCoreMat.SetColor("_Color", new Color(1f, 0.15f + 0.35f * blink, 0.08f + 0.2f * blink, 0.55f + 0.45f * k));
            e.bulbHalo.localPosition = at;
            e.bulbHalo.localScale = Vector3.one * (0.2f + 0.08f * blink);
            e.bulbHaloMat.SetColor("_Color", new Color(1f, 0.1f, 0.05f, 0.35f * k));
        }

        readonly Transform root, parent;
        readonly EffectsView effects;
        readonly int[] alts;
        // Low performance (SETTINGS > PERFORMANCE: LOW, set by GameLoop): fire, acid, ice and energy shots drawn as plain glowing
        // balls (ProjectilesView.Elements.cs), Frozone's ice path as a plain slab per ledge (ProjectilesView.Ice.cs).
        public bool lowFx;
        readonly Dictionary<int, Entry> live = new Dictionary<int, Entry>();
        readonly Dictionary<int, GameObject> blocks = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> items = new Dictionary<int, GameObject>();
        readonly HashSet<int> seenBlocks = new HashSet<int>();
        internal static readonly Color[] BrickColors = { new Color(0.79f, 0.1f, 0.04f), new Color(0.04f, 0.33f, 0.75f), new Color(0.96f, 0.8f, 0.18f), new Color(0.15f, 0.6f, 0.2f) };

        public ProjectilesView(Transform parent, EffectsView effects, int[] alts)
        {
            this.parent = parent;
            this.effects = effects;
            this.alts = alts;
            root = new GameObject("Projectiles").transform;
            root.SetParent(parent, false);
        }

        // Every shot out of sight (Freddy's Power Outage: the lights are out) or back.
        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }

        public void Update(SimWorld w, float alpha, float time, float dtFrames)
        {
            foreach (var e in live.Values) e.seen = false;
            foreach (var p in w.projectiles)
            {
                var def = GameData.Character(p);
                if (!def.projectiles.TryGetValue(p.id, out var pd)) continue;
                if (!live.TryGetValue(p.uid, out var e))
                {
                    // a clone looks like whoever made it (the crewmate's copy of Naruto's: crewmates)
                    var maker = p.owner >= 0 && p.owner < w.fighters.Count ? GameData.Character(w.fighters[p.owner]) : def;
                    e = Create(p, pd, maker);
                    live[p.uid] = e;
                }
                e.seen = true;
                float x = Mathf.Lerp((float)p.prevX, (float)p.x, alpha), y = Mathf.Lerp((float)p.prevY, (float)p.y, alpha);
                var vel = new Vector2((float)p.vx, (float)p.vy);
                if (UpdateKurenai(e, p, pd, x, y, vel, alpha)) continue; // crescents, copies of herself (ProjectilesView.Kurenai.cs)
                if (UpdateJackpot(e, p, pd, x, y, vel, alpha)) continue; // cards, dice, bin lid (ProjectilesView.Jackpot.cs)
                if (UpdateMorana(e, p, pd, x, y, vel, alpha)) continue; // resin, glass (ProjectilesView.Morana.cs)
                if (UpdatePixel(e, p, pd, x, y, vel)) continue; // Terraria Guy's pixel-art things (ProjectilesView.Pixel.cs)
                if (UpdateElemental(e, p, x, y, vel, time, dtFrames)) continue; // fire, acid, ice, energy, bolts (ProjectilesView.Elements.cs)
                switch (e.visual)
                {
                    case "clone":
                        e.fake.prevX = p.prevX; e.fake.x = p.x;
                        e.fake.prevY = p.prevY + pd.visualY; e.fake.y = p.y + pd.visualY;
                        e.fake.vx = p.vx;
                        e.fake.facing = p.facing;
                        e.fake.stateFrame = p.age;
                        e.puppet.Update(e.fake, alpha, time, dtFrames);
                        break;
                    case "none": case AnchorVisual:
                        break;
                    case "rocket":
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90);
                        break;
                    case "kaiser_charge": // tumbling out of his hand; stuck, flat to what it's on (nx, ny; the floor if none), its light blinking faster
                    {
                        e.go.transform.localPosition = new Vector3(x, y, p.id == "breachStuck" ? -8 : -1.5f); // (on somebody: on the near side of them)
                        bool still = p.landed || p.id == "breachStuck";
                        var n = new Vector2((float)p.nx, (float)p.ny);
                        e.model.localRotation = !still ? Quaternion.Euler(p.age * 4f, 0, -p.age * 16f * p.facing)
                            : Quaternion.Euler(0, 0, p.id == "breachStuck" ? 90 : n.sqrMagnitude < 1e-6f ? 0 : Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90) * Quaternion.Euler(-35, 0, 0);
                        break;
                    }
                    case "briggs_boulder": // rolling along the floor, as big as it's grown
                    {
                        float r = (float)(pd.r * p.big);
                        if (!e.rolling) { e.rolling = true; e.lastX = x; }
                        e.roll -= (x - e.lastX) / Mathf.Max(1, r) * Mathf.Rad2Deg;
                        e.lastX = x;
                        e.r = r;
                        e.go.transform.localPosition = new Vector3(x, y + r, -1);
                        e.model.localScale = e.baseScale * (float)p.big;
                        e.model.localRotation = Quaternion.Euler(0, 0, e.roll) * Quaternion.Euler(20 + p.uid * 47, p.uid * 71, 0);
                        break;
                    }
                    case "briggs_cart": case "briggs_bigcart": // nose first, rattling
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Abs(Mathf.Sin(p.age * 0.9f)) * 0.35f, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 18 : 162, 0) * Quaternion.Euler(0, 0, Mathf.Sin(p.age * 1.1f) * 1.8f + Mathf.Clamp(vel.y * 6, -30, 30));
                        break;
                    case "finn_wave": // going on without him: the wave he rides (EffectsView.Finn.cs)
                        e.go.transform.localPosition = Vector3.zero;
                        e.core.SetFloat("_T", time);
                        EffectsView.PoseWave(e.model, x, y, p.facing, 9.5f * Mathf.Clamp01((p.age + 6) / 8f) * Mathf.Clamp01(p.life / 10f), p.age);
                        break;
                    case "finn_bubble": // wobbling along, him or not in it
                    {
                        float wob = 0.07f * Mathf.Sin((p.age + alpha) * 0.42f + p.uid);
                        e.go.transform.localPosition = new Vector3(x, y + (pd.sits ? e.r : 0), -1.5f);
                        e.model.localScale = new Vector3(1 + wob, 1 - wob, 1) * e.r * 2 * Mathf.Clamp01((p.age + 3) / 9f);
                        break;
                    }
                    case "finn_drop": case "finn_gulp": // a gob of water, stretched along the way it's going
                    {
                        float k = 1 + Mathf.Min(0.6f, vel.magnitude * 0.16f);
                        e.go.transform.localPosition = new Vector3(x, y, -1.5f);
                        e.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                        e.model.localScale = new Vector3(k, 1 / Mathf.Sqrt(k), 1 / Mathf.Sqrt(k)) * e.r * 2;
                        e.core.SetFloat("_T", time);
                        break;
                    }
                    case "cairn_shard": // end over end, as big as he tore it off
                    {
                        float r = (float)(pd.r * p.big);
                        e.r = r;
                        e.go.transform.localPosition = new Vector3(x, y, -1.5f);
                        e.model.localScale = Vector3.one * r * Mathf.Clamp01((p.age + 3) / 5f);
                        e.model.localRotation = Quaternion.Euler(0, 0, -(p.age + alpha) * 11 * p.facing) * Quaternion.Euler(18, p.uid * 53, 0);
                        break;
                    }
                    case "cairn_barrage": // points first
                        e.go.transform.localPosition = new Vector3(x, y, -1.5f);
                        e.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90);
                        e.model.localScale = Vector3.one * e.r * Mathf.Clamp01((p.age + 2) / 4f);
                        e.model.localRotation = Quaternion.Euler(0, p.uid * 53 + (p.age + alpha) * 6, 0);
                        break;
                    case "maverick_bomb": // Maverick's: fuse up, swinging a little as it falls, nose over if it was thrown
                        e.go.transform.localPosition = new Vector3(x, y, -1.5f);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(-vel.x * 26, -70, 70) + Mathf.Sin((p.age + alpha) * 0.35f + p.uid) * 9) * Quaternion.Euler(0, p.uid * 71 + (p.age + alpha) * 5, 0);
                        break;
                    case "kroakusCrescent": // spinning flat, tipped a little towards the camera, quicker on its way home
                        e.go.transform.localPosition = new Vector3(x, y, -1.5f);
                        e.model.localRotation = Quaternion.Euler(-32, 14 * p.facing, 0) * Quaternion.Euler(0, 0, -(p.age + alpha) * (p.turnAt > 0 ? 40f : 32f) * p.facing);
                        break;
                    case "kaiser_hook": // prongs first along the line
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg) * Quaternion.Euler(p.age * 14f, 0, 0);
                        break;
                    case "kaiser_flashbang":
                    case "brick":
                    case "joint":
                    case "mug":
                    case "trashcube":
                    case "tophat":
                    case "dumpling":
                    case "dumplingbowl":
                    case "gadget":
                    case "kunai":
                    case "perryhat": // spins flat like a frisbee
                    case "popstophat": // Pops' top hat (thrown like K. Rool's crown)
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.age * 25f, 0);
                        break;
                    case "legoarm":
                    case "shroom":
                    case "mic":
                    case "freddymask":
                    case "wrench":
                    case "idcard":
                    case "gascan":
                    case "vial":
                    case "handcuffs":
                    case "ball":
                    case "grenade":
                    case "bowlingball":
                    case "airball": // Aang's air ball
                    case "trash_can": case "trash_boot": case "trash_fork": case "trash_bulb": case "trash_rubik": case "trash_paper": case "trash_bottle":
                    case "stud": case "minibrick": // the Lego man's thrown studs and little bricks
                    case "flask": // Rick's flask, tossed up
                    case "cpsnowball": // Club Penguin's snowball
                    case "cpwaterballoon": // ...and his water balloon
                    case "tacgrenade": // Jonesy's tactical grenade
                    case "pvzpea": case "pvzmelon": // Crazy Dave's peas and melon
                    case "briggs_tnt": // Briggs's dynamite, over his head
                    case "rycandyb": case "rycandyg": case "rycandyo": // M&M's candies
                    case "cmpoof": // Cartman's Cheesy Poofs
                    case "lzcoke": case "lznorton": case "lzfigure": // Big Lez's Coke bottle, Norton and the action figure, thrown
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(p.age * 9f, p.age * 5f, p.age * 13f * p.facing);
                        break;
                    case "bmfist": // Baymax's rocket fist: knuckles first along its flight, upright either way, spinning slowly
                    {
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        float ang = vel.sqrMagnitude > 1e-6f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : (p.facing > 0 ? 0 : 180);
                        bool left = Mathf.Abs(Mathf.DeltaAngle(ang, 0)) > 90;
                        e.model.localRotation = (left ? Quaternion.Euler(0, 0, ang - 180) * Quaternion.Euler(0, -90, 0) : Quaternion.Euler(0, 0, ang) * Quaternion.Euler(0, 90, 0))
                                                * Quaternion.Euler(0, 0, p.age * 6f);
                        break;
                    }
                    // Mr. Monopoly's tokens: upright, facing the way they hop (built facing front, +Z), tipping with each hop
                    case "mmtok_hat": case "mmtok_cat": case "mmtok_iron": case "mmtok_thimble": case "mmtok_ship":
                    case "lzchoomah": // Big Lez's Choomah, hopping along after the Coke
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0) * Quaternion.Euler(Mathf.Clamp(-vel.y * 7f, -25f, 25f), 0, 0);
                        break;
                    case "mmcatpounce": // the cat on them, leaping and clawing at them
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Abs(Mathf.Sin(p.age * 0.5f)) * 2f, -3);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? -90 : 90, 0) * Quaternion.Euler(Mathf.Sin(p.age * 0.8f) * 18f, 0, 0);
                        break;
                    case "mmironpin": // the iron pressing them flat, steaming
                        e.go.transform.localPosition = new Vector3(x, y, -3);
                        e.model.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, Mathf.Sin(p.age * 1.3f) * 3f);
                        if (p.age % 9 == 0) effects.Smoke(x + 3, y + e.r * 1.6f, 2.5f);
                        break;
                    case "mmthimblecap": // the thimble sitting on their head, wobbling
                        e.go.transform.localPosition = new Vector3(x, y - 2, -2);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 6 + p.uid) * 8f);
                        break;
                    case "mmmissile": // nose first along its flight (built along +X)
                    case "explosive_slug":
                    {
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        float ang = vel.sqrMagnitude > 1e-6f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : (p.facing > 0 ? 0 : 180);
                        e.model.localRotation = Quaternion.Euler(0, 0, ang) * Quaternion.Euler(p.age * 12f, 0, 0);
                        break;
                    }
                    case "mmhouse": case "mmhotel": // standing on the board, a little turned; kicked, sliding with a wobble
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 20 * p.facing, p.armed ? Mathf.Sin(p.age * 0.9f) * 4f : 0);
                        break;
                    case "mmhatfly": // his top hat, flipping over and over (centred)
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, -p.age * 22f * p.facing);
                        break;
                    case "mmtrain": // the Reading Railroad charging along, its wheels on the floor (the hitbox is its middle)
                    case "lztoytrain": // Big Lez's toy train (his forward throw), the same way
                        e.go.transform.localPosition = new Vector3(x, y - e.r * 0.95f + Mathf.Abs(Mathf.Sin(p.age * 0.6f)) * 0.5f, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0);
                        if (p.age % 5 == 0) effects.Smoke(x - p.facing * e.r * 0.4f, y + e.r * 0.9f, 3.5f);
                        break;
                    case "wrbrick": // a chunk of brick wall tumbling through the air
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(p.age * 6f, p.age * 4f * p.facing, -p.age * 9f * p.facing);
                        break;
                    case "jkboardfly": // Jake's hoverboard flying on by itself: level, the way it's going, bobbing a little, fading at the end
                    {
                        float fade = Mathf.Clamp01((p.life - alpha) / 8f);
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Sin(p.age * 0.5f) * 0.6f, -1);
                        e.model.localRotation = Quaternion.Euler(0, (vel.x != 0 ? vel.x : p.facing) > 0 ? 0 : 180, Mathf.Sin(p.age * 0.3f) * 4f);
                        e.model.localScale = e.baseScale * Mathf.Max(0.02f, fade);
                        break;
                    }
                    case "jsjarfly": case "jsbanana": case "jscoconut": // Jack's jar of dirt, his peel and coconut, tumbling
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(p.age * 9f, p.age * 5f, p.age * 13f * p.facing);
                        break;
                    case "jscoin": // the cursed coin: spinning on its edge as it falls, then lying there glinting round
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.age * 8f, 0);
                        break;
                    case "jscannonball": // rolling along the floor
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, -x / Mathf.Max(1, e.r) * Mathf.Rad2Deg);
                        break;
                    case "jskraken": // the tentacle bursting up out of the sand (its hitbox is spawnY over the floor), swaying, sinking back at the end
                    {
                        float up = Mathf.Clamp01((p.age + alpha) / 12f), down = Mathf.Clamp01((p.life - alpha) / 10f);
                        e.go.transform.localPosition = new Vector3(x, y - (float)pd.spawnY, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 0 : 180, Mathf.Sin(p.age * 0.25f) * 10f * up);
                        e.model.localScale = new Vector3(e.baseScale.x, e.baseScale.y * Mathf.Max(0.02f, Mathf.Min(up, down)), e.baseScale.z);
                        break;
                    }
                    case "wrcola": // the bottle on the floor, fizzing harder as it's about to go
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 15, Mathf.Sin(p.age * (0.6f + p.age * 0.01f)) * Mathf.Min(6, p.age * 0.1f));
                        break;
                    case "wrgeyser": // the geyser: cola shooting up out of the bottle
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        break;
                    case "hkshade": // eye forward along its flight, void flicking off behind it
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.go.transform.localScale = new Vector3(vel.x < 0 || (vel.x == 0 && p.facing < 0) ? -1 : 1, 1, 1);
                        if (p.age % 2 == 0) effects.VoidSmoke(x - Mathf.Sign(vel.x == 0 ? p.facing : vel.x) * e.r, y, e.r * 0.6f, 1);
                        if (p.age % 3 == 0) effects.Ink(x, y, 1, 1f, 0.7f);
                        break;
                    case "cpshuriken": // Club Penguin's ninja star: flat to the camera, spinning fast
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, -p.age * 40f * p.facing);
                        break;
                    case "noodlecart": // Po's cart rolls along wheels down, bumping a little
                        e.go.transform.localPosition = new Vector3(x, y - e.r * 0.92f + Mathf.Abs(Mathf.Sin(p.age * 0.7f)) * 0.6f, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0); // built facing front (+Z), handles behind
                        break;
                    case "slowsign":
                    {
                        // pops up fast with a little overshoot, wobbles, and sinks for its last frames
                        float h = SignHeight(pd), age = p.age + alpha;
                        float u = Mathf.Clamp01(age / 6f);
                        float rise = 1 - Mathf.Pow(1 - u, 3) + 0.08f * Mathf.Sin(u * Mathf.PI);
                        if (p.life < 8) rise *= Mathf.Clamp01((p.life - alpha) / 8f);
                        e.go.transform.localPosition = new Vector3(x, y - SignFace * h - (1 - rise) * h, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 0.9f) * 9f * Mathf.Exp(-age / 10f));
                        break;
                    }
                    case "puppetbox":
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 7 + p.uid) * 2.5f);
                        break;
                    case "puppetjack":
                    {
                        // out fast with an overshoot, a wobble, then back down into the box at the end
                        float age = p.age + alpha;
                        float u = Mathf.Clamp01(age / 6f);
                        float rise = 1 - Mathf.Pow(1 - u, 3) + 0.15f * Mathf.Sin(u * Mathf.PI);
                        if (p.life < 14) rise *= Mathf.Clamp01((p.life - alpha) / 14f);
                        e.go.transform.localPosition = new Vector3(x, y - (float)pd.spawnY, -1);
                        if (e.puppet2 != null)
                        {
                            e.puppet2.localPosition = new Vector3(0, Mathf.Lerp(-BoxH * 1.45f, BoxH * 0.35f, rise), 0);
                            e.puppet2.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 0.8f) * 7f * Mathf.Exp(-age / 14f));
                        }
                        break;
                    }
                    case "eve": // WALL-E's EVE flying through: head first along her flight, facing the camera
                        e.go.transform.localPosition = new Vector3(x, y, -2);
                        e.model.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90) * Quaternion.Euler(0, 180, 0);
                        break;
                    case "pee":
                    case "mine":
                    case "leeweights": // Rock Lee's dropped weights: lying where they fell
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        break;
                    case "cppuffle": // Club Penguin's red puffle: flying out face first, then hopping home the same way
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0) * Quaternion.Euler(Mathf.Clamp(-vel.y * 8f, -30f, 30f), 0, 0); // built facing front (+Z)
                        break;
                    // Jonesy's traps and pads: stuck flat to their surface, facing out of it (nx, ny; none: the floor)
                    case "spiketrap":
                    case "zappertrap":
                    case "bouncepad":
                    case "launchpad":
                    {
                        var n = p.nx == 0 && p.ny == 0 ? Vector3.up : new Vector3((float)p.nx, (float)p.ny, 0);
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                        // the spike trap and the bounce pad lie flat over the whole face they're on (their models are 1 wide)
                        if (p.span > 0 && (pd.visual == "spiketrap" || pd.visual == "bouncepad")) e.model.localScale = Vector3.one * (float)(p.span * 2);
                        // the zapper crackles
                        if (pd.visual == "zappertrap") e.model.localScale = e.baseScale * (1 + 0.06f * Mathf.Sin(time * 40));
                        // the spikes stay down in the plate until it springs, then shoot out, then sink back
                        if (pd.visual == "spiketrap")
                        {
                            if (e.spikes == null) e.spikes = FindChild(e.model, "spikes");
                            if (e.spikes != null)
                            {
                                float k = 0.06f;
                                if (p.trig >= 0 && pd.trigger >= 0)
                                {
                                    float t = p.age - p.trig + alpha, outAt = pd.trigger, inAt = pd.trigger + pd.deployFor;
                                    k = t < outAt ? 0.06f : t < outAt + 2 ? Mathf.Lerp(0.06f, 1, (t - outAt) / 2) : t < inAt ? 1 : Mathf.Lerp(1, 0.06f, Mathf.Clamp01((t - inAt) / 10));
                                }
                                e.spikes.localScale = new Vector3(1, k, 1);
                            }
                        }
                        break;
                    }
                    // Crazy Dave's squash: upright and facing his way, stretched long as it drops, squashed as it springs up
                    case "pvzsquashfall":
                    {
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 115 : -115, 0);
                        float st = Mathf.Clamp(-vel.y * 0.05f, -0.2f, 0.3f);
                        e.model.localScale = new Vector3(e.baseScale.x * (1 - st * 0.5f), e.baseScale.y * (1 + st), e.baseScale.z * (1 - st * 0.5f));
                        break;
                    }
                    // his potato mine: just its stalk and bulb out of the dirt, until it arms and its head pops up out of it
                    case "pvzmine":
                    {
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 115 : -115, 0);
                        if (e.armed == null) { e.armed = FindChild(e.model, "armed"); e.buried = FindChild(e.model, "buried"); }
                        bool armed = p.age >= pd.armAfter;
                        if (e.armed != null && e.armed.gameObject.activeSelf != armed) e.armed.gameObject.SetActive(armed);
                        if (e.buried != null && e.buried.gameObject.activeSelf == armed) e.buried.gameObject.SetActive(!armed);
                        float pop = 1;
                        if (armed && e.armed != null)
                        {
                            float t = p.age - pd.armAfter + alpha;
                            float k = t < 8 ? 0.3f + 0.7f * Mathf.Sin(Mathf.Clamp01(t / 8) * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) : 1 + 0.03f * Mathf.Sin(time * 5 + p.uid);
                            e.armed.localScale = new Vector3(1, k, 1);
                            pop = k;
                        }
                        MineBulb(e, armed, pop, time + p.uid * 0.37f);
                        break;
                    }
                    case "pvzmelonpultspent": // the melon-pult he rode, left standing; it shrinks away
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 115 : -115, 0);
                        e.model.localScale = e.baseScale * Mathf.Clamp01((p.life - alpha) / 10f);
                        break;
                    case "snowball": // Jonesy's snowball: tumbling, melting smaller as it rises
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.go.transform.localScale = Vector3.one * (float)Projectiles.Shrink(p, pd);
                        e.model.localRotation = Quaternion.Euler(p.age * 11f, p.age * 7f, 0);
                        break;
                    case "junkcar": case "junkanchor": case "junkcouch": // dropped out of Jonesy's junk rift
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, 20, p.age * 2f * p.facing);
                        break;
                    case "wrkart": // Ralph's kart rolling on by itself, upright, its middle on the projectile
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0); // built facing front (+Z), from his feet forward
                        e.model.localPosition = new Vector3(-p.facing * KartMiddle * e.baseScale.x, 0, 0);
                        break;
                    case "fourwheeler": // riderless, driving on along the floor with a little bounce
                    case "mo":          // WALL-E's M-O racing along the floor, scrubbing
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Abs(Mathf.Sin(p.age * 0.5f)) * 0.5f, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.facing > 0 ? 90 : -90, 0); // built facing front (+Z)
                        break;
                    case "darwindisc":
                    {
                        // lies flat, spinning; armed (ProjectileDef.armAfter), its ring flickers like a live wire
                        e.go.transform.localPosition = new Vector3(x, y + e.r * 0.2f, -1);
                        e.model.localRotation = Quaternion.Euler(0, p.age * 9f, 0);
                        bool live = pd.armAfter <= 0 || p.age >= pd.armAfter;
                        float k = live ? 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * 23 + p.uid)) : 0.25f;
                        e.core.SetColor("_Color", new Color(e.color.r, e.color.g, e.color.b, 1) * (0.4f + 0.6f * k));
                        e.halo.SetColor("_Color", new Color(e.color.r, e.color.g, e.color.b, 0.4f * k));
                        if (live && ((p.age + p.uid) % 9) == 0) effects.EnergyBurst(x, y + e.r * 0.4f, e.color, e.r * 0.5f);
                        break;
                    }
                    case "darwinportal":
                    {
                        // opens over a few frames, swirling, facing the camera
                        float open = Mathf.Clamp01((p.age + alpha) / 8f);
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        e.go.transform.localScale = Vector3.one * open;
                        // (his own faces the camera and swirls by its own look; the singularity's rings spin)
                        e.model.localRotation = e.portalOwn ? Quaternion.Euler(0, 180, Mathf.Sin(time * 3) * 4) : Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, p.age * 14f, 0);
                        e.halo.SetColor("_Color", new Color(e.color.r, e.color.g, e.color.b, 0.3f + 0.15f * Mathf.Sin(time * 9)));
                        break;
                    }
                    case string v when EchoShot(v): MoveEchoShot(e, p, pd, x, y, time); break; // Echo's
                    case "smokering":
                    {
                        // faces the camera, turned a little the way it's going; widens and thins out as it drifts
                        float u = 1 - Mathf.Clamp01((p.life - alpha) / Mathf.Max(1, pd.life));
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Sin(time * 2 + p.uid) * 1f, -1);
                        e.go.transform.localRotation = Quaternion.Euler(0, 35 * p.facing, Mathf.Sin(time * 1.5f + p.uid) * 6);
                        e.go.transform.localScale = Vector3.one * e.r * (0.7f + 0.45f * u);
                        e.halo.SetColor("_Color", new Color(e.color.r, e.color.g, e.color.b, 0.75f * (u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f)));
                        break;
                    }
                    case "smoke":
                        e.go.transform.localPosition = new Vector3(x, y + Mathf.Sin(time * 3 + p.uid) * 1.5f, -1);
                        e.go.transform.localScale = Vector3.one * e.r * (2.2f + 0.35f * Mathf.Sin(time * 5 + p.uid));
                        break;
                    default: // a prop model with no motion of its own
                        e.go.transform.localPosition = new Vector3(x, y, -1);
                        break;
                }
            }
            var gone = new List<int>();
            foreach (var kv in live) if (!kv.Value.seen) gone.Add(kv.Key);
            foreach (var uid in gone)
            {
                var e = live[uid];
                var pos = e.puppet != null ? e.puppet.root.transform.localPosition + Vector3.up * 20 : e.go.transform.localPosition;
                if (GoneElemental(e, pos)) { } // fire bursting, acid splattering, ice shattering (ProjectilesView.Elements.cs)
                else if (e.visual == "clone") effects.Smoke(pos.x, pos.y, 14);
                else if (e.visual == "smokering") effects.Smoke(pos.x, pos.y, 6); // the ring breaks up
                else if (e.visual == "leeweights") effects.Smoke(pos.x, pos.y, 4); // picked back up
                else if (e.visual == "pvzmelonpultspent" || e.visual == "pvzmine" || e.visual == "pvzsquashfall") effects.Smoke(pos.x, pos.y + 6, 5);
                else if (e.visual == "mmhouse" || e.visual == "mmhotel") { effects.Smoke(pos.x, pos.y + e.r, e.r * 0.8f); effects.Burst(pos.x, pos.y + e.r, e.visual == "mmhouse" ? new Color(0.2f, 0.6f, 0.28f) : new Color(0.78f, 0.15f, 0.17f), e.r * 1.4f); }
                else if (e.visual.StartsWith("mmtok_") || e.visual == "mmthimblecap" || e.visual == "mmironpin" || e.visual == "mmcatpounce" || e.visual == "mmhatfly") effects.Smoke(pos.x, pos.y + 4, 4);
                else if (e.visual == "mmtrain") effects.Smoke(pos.x, pos.y, 10);
                else if (e.visual == "hkshade") { effects.VoidSmoke(pos.x, pos.y, e.r, 6); effects.Ink(pos.x, pos.y, 8, 2f); }
                else if (e.visual == "wrbrick") { effects.BrickChunks(pos.x, pos.y, 14, e.r * 0.25f, 0.9f); effects.Smoke(pos.x, pos.y, e.r * 0.6f); } // it breaks apart
                else if (e.visual == "briggs_boulder") effects.RockBreak(pos.x, pos.y, e.r);
                else if (e.visual == "finn_drop") effects.SeaPop(pos.x, pos.y, 2.2f);
                else if (e.visual.StartsWith("finn_")) effects.SeaPop(pos.x, pos.y, e.r);
                else if (KurenaiShot(e.visual)) effects.KrSpent(pos.x, pos.y, e.r, e.visual);
                else if (JackpotShot(e.visual)) effects.JkSpent(pos.x, pos.y, e.r, e.visual);
                else if (MoranaShot(e.visual)) { } // (stuck, or up: its own event)
                else if (e.visual.StartsWith("cairn_")) effects.CrystalBreak(pos.x, pos.y, e.r);
                else if (e.visual == "briggs_cart") effects.Wreck(pos.x, pos.y + 5, 1);
                else if (e.visual == "briggs_tnt" || e.visual == "briggs_bigcart") { } // (up they go: the blast is its own)
                else if (e.visual == "maverick_bomb") { } // (the same)
                else if (e.visual == "wrcola" || e.visual == "wrgeyser") { } // the geyser takes over / it's spent
                else if (e.visual != "none" && e.visual != AnchorVisual && e.visual != "slowsign" && e.visual != "eve" && e.visual != "mo") effects.Burst(pos.x, pos.y, e.color, Mathf.Max(4, e.r * 1.4f));
                Destroy(e);
                live.Remove(uid);
            }
            UpdatePee(w, alpha);
            UpdateAnchors(w, alpha, dtFrames); // Scourge's, and its chain (ProjectilesView.Scourge.cs)
            UpdateBlocks(w);
            UpdateIce(w, dtFrames); // Frozone's ice path (ProjectilesView.Ice.cs)
            UpdateItems(w, time);
        }

        // Projectiles drawn as a spinning prop model: the model's size, and how big it's drawn per hitbox radius.
        static readonly Dictionary<string, (float size, float k)> PropShots = new Dictionary<string, (float, float)>
        {
            { "rocks", (0.24f, 2.4f) }, { "banana", (0.234f, 2.6f) }, { "banana_gun", (0.278f, 2.6f) }, // Darwin's rock and his thrown banana gun
            { "rycandyb", (1f, 2f) }, { "rycandyg", (1f, 2f) }, { "rycandyo", (1f, 2f) }, // M&M's candies (1 across)
            { "lxbulb", (1f, 2.2f) }, { "lxball", (1f, 2f) }, // Luxo Jr.'s bulb and the Pixar ball (1 across)
            { "dhdiamond", (1f, 2.2f) }, // Diamondhead's thrown diamond (1 across)
            { "brick", (0.3f, 2.4f) }, { "mug", (0.22f, 2.6f) }, { "joint", (0.14f, 1.1f) }, // about the size it is in his hand
            { "trashcube", (0.3f, 2.4f) }, { "tophat", (0.32f, 2.8f) }, { "dumpling", (0.22f, 2.6f) }, { "dumplingbowl", (0.5f, 2.4f) }, { "noodlecart", (0.9f, 2.3f) }, { "gadget", (0.32f, 2.6f) }, { "kunai", (0.33f, 2.6f) }, { "legoarm", (0.42f, 2.4f) },
            { "shroom", (0.3f, 2.6f) }, { "perryhat", (0.8f, 2.6f) }, { "mic", (0.36f, 2.6f) }, { "freddymask", (0.64f, 2.4f) },
            { "wrench", (0.32f, 2.8f) }, { "idcard", (0.16f, 2.6f) }, { "gascan", (0.24f, 2.6f) }, { "vial", (0.22f, 2.6f) },
            { "handcuffs", (0.37f, 2.4f) }, { "ball", (0.27f, 2.1f) }, { "stud", (0.22f, 2.2f) }, { "flask", (0.2f, 2.4f) }, { "minibrick", (0.22f, 2.2f) },
            { "fourwheeler", (1f, 1.66f) },
            { "kaiser_flashbang", (0.1f, 2.4f) }, { "kaiser_charge", (0.09f, 1.7f) }, { "kaiser_hook", (0.11f, 2.2f) }, // Kaiser's flashbang, breach charge and grapple hook
            { "kroakusCrescent", (1f, 3.5f) }, // Kroakus's bladed crescent, the size it is on his back
            { "briggs_boulder", (1f, 1f) }, { "briggs_cart", (1f, 4.5f) }, { "briggs_bigcart", (1f, 1.95f) }, { "briggs_tnt", (0.24f, 3.4f) }, // Briggs's (his cart as big as when he's in it)
            { "dar_peel", (0.42f, 3f) }, { "explosive_slug", (0.2f, 3f) }, // Koko's Mag-Dump last round (0.2 long, nose along +X)
            { "trash_can", (0.2f, 1.4f) }, { "trash_boot", (0.2f, 1.4f) }, { "trash_fork", (0.2f, 1.4f) }, { "trash_bulb", (0.16f, 1.4f) },
            { "trash_rubik", (0.1f, 1f) }, { "trash_paper", (0.2f, 1.4f) }, { "trash_bottle", (0.2f, 1.4f) },
            { "bowlingball", (0.24f, 2f) }, { "airball", (1f, 2f) }, { "leeweights", (0.4f, 2.4f) }, { "rockpillar", (1f, 1f) }, { "mo", (0.715f, 2f) }, { "eve", (2.4f, 5.6f) }, { "grenade", (0.2f, 1.5f) }, { "mine", (0.32f, 1.5f) },
            { "cpsnowball", (0.3f, 2.1f) }, { "cpwaterballoon", (0.36f, 2.2f) }, { "cppuffle", (0.4f, 2.2f) }, { "cpshuriken", (0.4f, 2.4f) },
            // Cartman's Cheesy Poof (about 0.12 across) and Pops' lollipop (0.24 across the candy, its stick out to 0.28)
            { "cmpoof", (0.12f, 2.4f) }, { "popstophat", (0.26f, 2.4f) },
            // Big Lez's: the Coke bottle (0.36 tall), the Choomah (1 tall, standing on its origin), Norton (about 1 tall) and the
            // action figure (0.4), the toy train (1.3 long, standing on its origin)
            { "lzcoke", (0.36f, 2.6f) }, { "lzchoomah", (1f, 4.4f) }, { "lznorton", (1f, 3.2f) }, { "lzfigure", (0.4f, 2.6f) },
            { "lztoytrain", (1.3f, 2.2f) },
            // Jonesy's: his traps and pads (and the build pieces his blocks are drawn as: block-sized, k unused)
            { "spiketrap", (1f, 2f) }, { "zappertrap", (1f, 2f) }, { "bouncepad", (1f, 2f) }, { "launchpad", (1f, 2f) },
            { "tacgrenade", (0.2f, 1.6f) }, { "snowball", (0.3f, 2f) }, { "junkcar", (1f, 2.2f) }, { "junkanchor", (1f, 2.2f) }, { "junkcouch", (1f, 2.2f) },
            // Crazy Dave's (built in his own model units: the mine, the squash and the melon-pult drawn at his size, 29 a unit)
            { "pvzpea", (0.2f, 2.4f) }, { "pvzmelon", (0.46f, 2.2f) }, { "pvzsquashfall", (0.5f, 1.32f) }, { "pvzmine", (1f, 3.625f) }, { "pvzmelonpultspent", (1f, 2.9f) },
            // Baymax's rocket fist (built in his own model units, drawn at his size: 32 a unit, r 7)
            { "bmfist", (1f, 4.571f) },
            // Mr. Monopoly's (the tokens, houses and hotel 1 tall standing on their origin; the rest centred)
            { "mmtok_hat", (1f, 2f) }, { "mmtok_cat", (1f, 2f) }, { "mmtok_iron", (1f, 2f) }, { "mmtok_thimble", (1f, 2f) }, { "mmtok_ship", (1f, 2f) },
            { "mmcatpounce", (1f, 1.9f) }, { "mmironpin", (1f, 2.2f) }, { "mmthimblecap", (1f, 1.9f) }, { "mmmissile", (1f, 2.8f) },
            { "mmhouse", (1f, 2.3f) }, { "mmhotel", (1f, 2.4f) }, { "mmhatfly", (0.6f, 1.9f) }, { "mmtrain", (1.25f, 1.9f) },
            // Wreck-It Ralph's: the brick chunk (1 across, centred: bigger the longer it was charged) and the cola bottle (1 tall, standing on its origin)
            { "wrbrick", (1f, 2.1f) }, { "wrcola", (1f, 2.7f) },
            // Iron Man's armour pieces lying about / carried (built in his own model units, centred: 30 a unit)
            { "imarmhelmet", (1f, 5f) }, { "imarmgauntlet", (1f, 6f) }, { "imarmgauntlet2", (1f, 6f) }, { "imarmchest", (1f, 3.3333f) },
            { "imarmboot", (1f, 5f) }, { "imarmboot2", (1f, 5f) },
            // ...and his candy kart rolling on by itself / lying about (built in his own model units, from his feet forward: 31 a unit at r 12)
            { "wrkart", (1f, 2.583f) },
            // Cuphead's: the nuke (about 1 long, centred), a spread dart (1.6 long: drawn 14 long at r 4.5), his straw flying (his own size: 23 a unit at r 7)
            { "chnuke", (1f, 2.4f) }, { "chspread", (1f, 2.0f) }, { "chstrawfly", (1f, 3.3f) },
            // Jack Sparrow's (centred, 1 across): the jar of dirt, the banana peel and coconut he drops, the cursed coin, the
            // cannonball; the kraken's tentacle (1 tall, standing on its origin)
            { "jsjarfly", (1f, 2.2f) }, { "jsbanana", (1f, 2.4f) }, { "jscoconut", (1f, 2.2f) }, { "jscoin", (1f, 1.8f) }, { "jscannonball", (1f, 2f) },
            { "jskraken", (1f, 3.6f) },
            // Jake's hoverboard flying on by itself (1 long, centred: 29 long at r 9)
            { "jkboardfly", (1f, 3.2f) },

        };

        // Visuals drawn with another visual's model (Mr. Monopoly's iron and thimble, riding on someone).
        const float KartMiddle = 1.12f; // Ralph's kart model: how far its middle is in front of its origin (model units)

        static readonly Dictionary<string, string> PropAlias = new Dictionary<string, string> { { "mmironpin", "mmtok_iron" }, { "mmthimblecap", "mmtok_thimble" }, { "chstrawfly", "chstraw" }, { "mmhatfly", "mmhat" } };

        // Prop models a character's shots, items and builds use that its data never names (picked in code).
        static readonly Dictionary<string, string[]> PropExtras = new Dictionary<string, string[]>
        {
            { "jackpot", new[] { "jackpot_spade", "jackpot_heart", "jackpot_club", "jackpot_diamond", "jackpot_joker", "jackpot_die", "jackpot_lid", "jackpot_chip", "jackpot_coin" } },
        };

        // Loads (once) every prop model the match's characters could throw, drop or build, so none of them is read from
        // disk in the middle of the fight the first time it appears (that froze the game for a moment). Any name in a
        // character's data that's also a prop model counts.
        public static void Preload(IEnumerable<string> charIds)
        {
            foreach (var name in Wanted(charIds)) ModelLibrary.Get("assets/models/props/" + name + ".glb");
        }

        // The same, for reading ahead (GameLoop.Loading.cs).
        public static void Files(IEnumerable<string> charIds, List<(string, bool, System.Action)> into)
        {
            foreach (var name in Wanted(charIds)) ModelLibrary.File_("assets/models/props/" + name + ".glb", into);
        }

        static HashSet<string> Wanted(IEnumerable<string> charIds)
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "models", "props");
            if (!Directory.Exists(dir)) return new HashSet<string>();
            var props = new HashSet<string>();
            foreach (var f in Directory.GetFiles(dir, "*.glb")) props.Add(Path.GetFileNameWithoutExtension(f));
            var want = new HashSet<string>();
            foreach (var id in charIds)
            {
                if (id == null) continue;
                string file = Path.Combine(Application.streamingAssetsPath, "data", "characters", id + ".json");
                if (File.Exists(file))
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "\"([a-z0-9_]+)\""))
                    {
                        string name = m.Groups[1].Value;
                        if (PropAlias.TryGetValue(name, out var alias)) name = alias;
                        if (props.Contains(name)) want.Add(name);
                    }
                if (PropExtras.TryGetValue(id, out var extra)) foreach (var e in extra) if (props.Contains(e)) want.Add(e);
            }
            return want;
        }

        // Freddy's Marionette box (the box model is 1 tall): drawn this many units tall, the Marionette at the same scale.
        const float BoxH = 19.2f; // (Freddy's music box: 1.2 times its old 16)

        // The SLOW sign model is 1 tall, its octagon (radius 0.255) centred 0.78 up the pole: drawn
        // so the octagon is the hitbox.
        const float SignFace = 0.78f;
        static float SignHeight(ProjectileDef pd) => (float)pd.r / 0.255f;

        Entry Create(Projectile p, ProjectileDef pd, CharacterDef maker)
        {
            var e = new Entry { visual = pd.visual ?? "orb", color = Mats.Hex(pd.color), r = Mathf.Max(2.5f, (float)(pd.r * p.power * p.big)) };
            if (EffectsView.DrawsShot(p.charId, p.id)) e.visual = "none"; // the art pack's looping sheet is the shot (EffectsView.Moves.cs, KeepShot)
            if (e.visual == "clone")
            {
                e.fake = new Fighter(p.owner, maker, new SpawnPoint { x = p.x, y = p.y + pd.visualY, facing = p.facing }, 1, false);
                e.fake.state = FState.RUN;
                e.fake.grounded = true;
                // a clone doing something (Naruto's throws and down air): that move of his, from its start
                if (pd.cloneMove != null) { e.fake.state = FState.ATTACK; e.fake.move = pd.cloneMove; }
                e.fake.endoStage = pd.cloneStage; // (Iron Man's: Tony out of the suit)
                effects.Smoke((float)p.x, (float)p.y + (float)pd.visualY + 10, 10); // poof
                int alt = alts != null && p.owner < alts.Length ? alts[p.owner] : 0;
                e.puppet = new FighterView(parent, e.fake, maker, alt) { puppet = true };
                return e;
            }
            e.go = new GameObject("Shot " + p.id);
            e.go.transform.SetParent(root, false);
            if (e.visual == "none" || e.visual == "wrgeyser" || e.visual == AnchorVisual) return e; // (the anchor: UpdateAnchors)
            if (KurenaiShot(e.visual)) { CreateKurenai(e); return e; } // (ProjectilesView.Kurenai.cs)
            if (JackpotShot(e.visual)) { CreateJackpot(e, p, pd); return e; } // (ProjectilesView.Jackpot.cs)
            if (MoranaShot(e.visual)) { CreateMorana(e, p); return e; } // (ProjectilesView.Morana.cs)
            if (e.visual.StartsWith("finn_")) // Finn's water and bubbles
            {
                bool wave = e.visual == "finn_wave", bubble = e.visual == "finn_bubble";
                e.core = wave ? EffectsView.SeaMat(4, 4, 1.6f, 0, 0.90f, 0.55f) : bubble ? EffectsView.BubbleMat(EffectsView.SeaPale) : EffectsView.SeaMat(4, 2, 2.4f, 1, 0.82f, 0.45f);
                if (wave)
                {
                    var w = new GameObject("wave");
                    w.transform.SetParent(e.go.transform, false);
                    w.AddComponent<MeshFilter>().sharedMesh = EffectsView.WaveMesh();
                    w.AddComponent<MeshRenderer>().sharedMaterial = e.core;
                    e.model = w.transform;
                }
                else e.model = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, e.core).transform;
                return e;
            }
            if (e.visual == "maverick_bomb") // one off Maverick's crate, the size it is there (tools/fighters/maverick/props.py)
            {
                e.model = ModelLibrary.Get("assets/models/props/maverick_bomb.glb")?.Instantiate(e.go.transform)?.transform;
                if (e.model == null) e.model = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, Mats.Toon(e.color)).transform;
                e.model.localScale = Vector3.one * (p.id == "carpetBomb" ? 27 : 23); // (a little bigger, to be seen falling)
                return e;
            }
            if (e.visual.StartsWith("cairn_")) // Cairn's crystal: one long one and smaller ones grown out of its side
            {
                bool volley = e.visual == "cairn_barrage";
                e.model = new GameObject("crystal").transform;
                e.model.SetParent(e.go.transform, false);
                var pieces = new[]
                {
                    (EffectsView.CrnTeal, new Vector3(0, 0, 0), new Vector3(0.95f, volley ? 3.4f : 2.5f, 0.95f), 0f), (EffectsView.CrnBlue, new Vector3(0.40f, -0.28f, 0.06f), new Vector3(0.62f, 1.5f, 0.62f), -26f),
                    (EffectsView.CrnGreen, new Vector3(-0.38f, -0.36f, -0.10f), new Vector3(0.52f, 1.25f, 0.52f), 30f), (EffectsView.CrnBlue, new Vector3(0.05f, -0.42f, -0.36f), new Vector3(0.44f, 1.0f, 0.44f), 8f),
                };
                foreach (var (c, at, size, lean) in pieces)
                {
                    var g = new GameObject("piece");
                    g.transform.SetParent(e.model, false);
                    g.transform.localPosition = at;
                    g.transform.localRotation = Quaternion.Euler(0, 0, lean);
                    g.transform.localScale = size;
                    g.AddComponent<MeshFilter>().sharedMesh = ElementMeshes.Crystal();
                    g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Ice(new Color(c.r, c.g, c.b, 0.95f));
                }
                var tail = e.go.AddComponent<TrailRenderer>();
                tail.material = Mats.Glow(EffectsView.CrnTeal);
                tail.time = volley ? 0.16f : 0.12f;
                tail.startWidth = e.r * 1.1f;
                tail.endWidth = 0.2f;
                tail.minVertexDistance = 0.5f;
                tail.startColor = new Color(1, 1, 1, 0.55f);
                tail.endColor = new Color(1, 1, 1, 0);
                return e;
            }
            if (e.visual == "hkshade") // the Knight's Shade Soul: a black spirit with one white eye, wisps of void streaming off it
            {
                var body = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, Mats.Unlit(new Color(0.035f, 0.035f, 0.05f), false));
                body.transform.localScale = new Vector3(2.2f, 1.6f, 1.6f) * e.r;
                var eye = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, Mats.Unlit(Color.white, true));
                eye.transform.localPosition = new Vector3(0.55f * e.r, 0.1f * e.r, -0.9f * e.r);
                eye.transform.localScale = new Vector3(0.45f, 0.7f, 0.3f) * e.r;
                var tail = e.go.AddComponent<TrailRenderer>();
                tail.material = Mats.Glow(new Color(0.035f, 0.035f, 0.05f, 0.85f), false); // (vertex-coloured: it fades out along its length)
                tail.time = 0.22f;
                tail.startWidth = e.r * 1.6f;
                tail.endWidth = 0.3f;
                tail.minVertexDistance = 0.5f;
                tail.startColor = new Color(1, 1, 1, 0.9f);
                tail.endColor = new Color(1, 1, 1, 0);
                e.model = e.go.transform;
                return e;
            }
            if (e.visual == "darwindisc") // Darwin's super disc: a dark metal puck with a glowing ring, sparking once it's armed
            {
                e.model = new GameObject("disc").transform;
                e.model.SetParent(e.go.transform, false);
                // the owner's disc model (props/darwin_disc1|2, from his props pack: 0.338 across), else a puck and ring
                var dm = ModelLibrary.Get("assets/models/props/" + (p.id.StartsWith("discTwin") ? "darwin_disc2" : "darwin_disc1") + ".glb");
                e.core = Mats.Unlit(new Color(e.color.r, e.color.g, e.color.b, 1), true);
                if (dm != null)
                {
                    var m = dm.Instantiate(e.model);
                    Mats.GlowParts(m);
                    m.transform.localScale = Vector3.one * e.r * 2.6f / 0.338f;
                }
                else
                {
                    var puck = Mats.Primitive(PrimitiveType.Cylinder, e.model, Mats.Unlit(new Color(0.16f, 0.17f, 0.22f), false));
                    puck.transform.localScale = new Vector3(2.2f, 0.18f, 2.2f) * e.r;
                    var ring = Mats.Primitive(PrimitiveType.Cylinder, e.model, e.core);
                    ring.transform.localScale = new Vector3(1.6f, 0.22f, 1.6f) * e.r;
                }
                e.halo = Mats.Glow(new Color(e.color.r, e.color.g, e.color.b, 0.35f));
                var glow = Mats.Primitive(PrimitiveType.Sphere, e.model, e.halo);
                glow.transform.localScale = new Vector3(3.2f, 0.6f, 3.2f) * e.r;
                return e;
            }
            if (e.visual == "stormcloud") // Darwin's Brainstorm: a thundercloud with the folds of a brain, lit from inside
            {
                e.model = new GameObject("cloud").transform;
                e.model.SetParent(e.go.transform, false);
                var dark = Mats.Toon(new Color(0.23f, 0.13f, 0.36f));
                var pale = Mats.Toon(new Color(0.46f, 0.29f, 0.62f));
                var lobes = new[] { (0f, 0.55f, 2.0f), (-1.25f, 0.35f, 1.6f), (1.25f, 0.35f, 1.6f), (-2.15f, -0.1f, 1.15f), (2.15f, -0.1f, 1.15f), (-0.7f, -0.25f, 1.6f), (0.75f, -0.25f, 1.6f), (-0.55f, 1.1f, 1.2f), (0.6f, 1.05f, 1.15f) };
                for (int i = 0; i < lobes.Length; i++)
                {
                    var (lx, ly, d) = lobes[i];
                    var ball = Mats.Primitive(PrimitiveType.Sphere, e.model, i >= 7 || i == 0 ? pale : dark);
                    ball.transform.localPosition = new Vector3(lx, ly, i % 2 == 0 ? -0.3f : 0.2f) * e.r;
                    ball.transform.localScale = new Vector3(d, d * 0.82f, d * 0.9f) * e.r;
                }
                return e;
            }
            if (e.visual == "darwinportal") // Darwin's ultimate: a swirling portal stood on its edge
            {
                // his portal (props/darwin_portal, from his cinematic pack: 1.965 tall, stood on its base), else the singularity
                var own = ModelLibrary.Get("assets/models/props/darwin_portal.glb");
                var asset = own ?? ModelLibrary.Get("assets/models/props/singularity.glb");
                e.model = new GameObject("portal").transform;
                e.model.SetParent(e.go.transform, false);
                if (asset != null)
                {
                    var m = asset.Instantiate(e.model);
                    Mats.GlowParts(m);
                    // (his: its base on the floor, so dropped by half its height to stand round the projectile's middle)
                    if (own != null) { m.transform.localScale = Vector3.one * e.r * 2.6f / 1.965f; m.transform.localPosition = new Vector3(0, -e.r * 1.3f, 0); }
                    else m.transform.localScale = Vector3.one * e.r * 2 / 0.96f;
                }
                e.portalOwn = own != null;
                e.halo = Mats.Glow(new Color(e.color.r, e.color.g, e.color.b, 0.4f));
                var glow = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, e.halo);
                glow.transform.localScale = new Vector3(2.4f, 2.4f, 0.4f) * e.r;
                return e;
            }
            if (e.visual == "slowsign")
            {
                var sign = ModelLibrary.Get("assets/models/props/slowsign.glb");
                var m = sign != null ? sign.Instantiate(e.go.transform) : new GameObject("model");
                if (sign == null) m.transform.SetParent(e.go.transform, false);
                m.transform.localScale = Vector3.one * SignHeight(pd);
                e.model = m.transform;
                return e;
            }
            if (e.visual == "puppetbox" || e.visual == "puppetjack")
            {
                var box = ModelLibrary.Get("assets/models/props/puppetbox.glb");
                var m = box != null ? box.Instantiate(e.go.transform) : new GameObject("model");
                if (box == null) m.transform.SetParent(e.go.transform, false);
                m.transform.localScale = Vector3.one * BoxH;
                e.model = m.transform;
                if (e.visual == "puppetjack")
                {
                    var pup = ModelLibrary.Get("assets/models/props/puppet.glb");
                    if (pup != null)
                    {
                        var holder = new GameObject("puppet").transform;
                        holder.SetParent(e.go.transform, false);
                        pup.Instantiate(holder).transform.localScale = Vector3.one * BoxH;
                        e.puppet2 = holder;
                    }
                }
                return e;
            }
            if (CreatePixel(e, p, pd)) return e;   // Terraria Guy's pixel-art things (ProjectilesView.Pixel.cs)
            if (PropShots.TryGetValue(e.visual, out var shot))
            {
                var asset = ModelLibrary.Get("assets/models/props/" + (PropAlias.TryGetValue(e.visual, out var alias) ? alias : e.visual) + ".glb");
                if (asset != null)
                {
                    var m = asset.Instantiate(e.go.transform);
                    m.transform.localScale = Vector3.one * e.r * shot.k / shot.size;
                    e.model = m.transform;
                    e.baseScale = m.transform.localScale;
                }
                else e.model = new GameObject("model").transform;
                // the Lego man's thrown studs and little bricks: a streak in their colour, so they read as they fly; Crazy Dave's
                // melon: a green streak behind it; his squash dropping: a very faint green one
                if (e.visual == "stud" || e.visual == "minibrick") AddTrail(e.go, A(Color.Lerp(e.color, Color.white, 0.35f), 0.75f), A(e.color, 0), 0.16f, e.r * 1.4f, 0, true);
                else if (e.visual == "pvzmelon") AddTrail(e.go, new Color(0.55f, 0.95f, 0.35f, 0.7f), new Color(0.3f, 0.75f, 0.2f, 0), 0.22f, e.r * 1.6f, 0, true);
                else if (e.visual == "pvzsquashfall") AddTrail(e.go, new Color(0.6f, 0.9f, 0.4f, 0.22f), new Color(0.6f, 0.9f, 0.4f, 0), 0.25f, e.r * 1.8f, e.r * 0.6f, false);
                else if (e.visual == "kroakusCrescent") AddTrail(e.go, new Color(1, 1, 1, 0.55f), new Color(0.7f, 1f, 0.82f, 0), 0.14f, e.r * 1.5f, 0, true);
                if (e.visual == "kroakusCrescent" && e.go.GetComponentInChildren<TrailRenderer>() is TrailRenderer wake) wake.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.25f, 1), new Keyframe(1, 0)); // (pointed at both ends)
                if (e.visual == "bmfist" || e.visual == "mmmissile") // its rocket: a streak of flame behind it
                {
                    var flame = e.go.AddComponent<TrailRenderer>();
                    flame.material = Mats.Glow(new Color(1f, 0.6f, 0.2f, 0.8f));
                    flame.time = 0.16f;
                    flame.startWidth = e.r * 0.9f;
                    flame.endWidth = 0.4f;
                    flame.minVertexDistance = 0.5f;
                    flame.startColor = new Color(1f, 0.85f, 0.4f);
                    flame.endColor = new Color(1f, 0.35f, 0.1f, 0);
                }
                return e;
            }
            if (e.visual == "pee") // (a drop no wider than the stream through it: UpdatePee)
            {
                e.core = Mats.Unlit(new Color(e.color.r, e.color.g, e.color.b, 0.85f));
                Mats.Primitive(PrimitiveType.Sphere, e.go.transform, e.core).transform.localScale = Vector3.one * e.r * 1.1f;
                return e;
            }
            if (EchoShot(e.visual)) { MakeEchoShot(e, p); return e; } // Echo's (ProjectilesView.Echo.cs)
            if (e.visual == "smokering")
            {
                e.halo = Mats.Unlit(new Color(e.color.r, e.color.g, e.color.b, 0.75f));
                var ring = new GameObject("ring");
                ring.transform.SetParent(e.go.transform, false);
                ring.AddComponent<MeshFilter>().sharedMesh = RingMesh();
                ring.AddComponent<MeshRenderer>().sharedMaterial = e.halo;
                return e;
            }
            if (e.visual == "smoke")
            {
                e.halo = Mats.Unlit(new Color(e.color.r, e.color.g, e.color.b, 0.55f));
                var puff = Mats.Primitive(PrimitiveType.Sphere, e.go.transform, e.halo);
                puff.transform.localScale = Vector3.one;
                return e;
            }
            if (e.visual != "rocket") { CreateElemental(e); return e; } // fire, acid, ice, energy, bolts (ProjectilesView.Elements.cs)
            // a rocket: a pale body with a flame glow round it and a smoky grey trail fading out behind it
            e.core = Mats.Unlit(new Color(0.88f, 0.88f, 0.92f));
            var core = Mats.Primitive(PrimitiveType.Capsule, e.go.transform, e.core);
            core.transform.localScale = new Vector3(e.r * 1.1f, e.r * 3.2f, e.r * 1.1f);
            e.halo = Mats.Unlit(new Color(e.color.r, e.color.g, e.color.b, 0.45f), true);
            var halo = Mats.Primitive(PrimitiveType.Capsule, e.go.transform, e.halo);
            halo.transform.localScale = new Vector3(e.r * 2.6f, e.r * 4.6f, e.r * 2.6f);
            var smoke = new Color(0.75f, 0.75f, 0.78f);
            AddTrail(e.go, A(smoke, 0.7f), A(smoke, 0), 0.35f, e.r * 1.8f, 0, false);
            return e;
        }

        // Pee (Sassy's): drops alone read as a dotted line, so each owner's drops still falling are joined into one unbroken
        // stream, newest first, starting from where they leave him while he's still letting them go (his move's "proj" event
        // for them); a gap wider than a few drops (one landed on someone) ends it. Thick where it leaves him, thinner as it falls.
        readonly Dictionary<int, LineRenderer> peeStreams = new Dictionary<int, LineRenderer>();
        readonly List<(int uid, Vector3 at)> peeDrops = new List<(int, Vector3)>();
        readonly List<Vector3> peeLine = new List<Vector3>();

        void UpdatePee(SimWorld w, float alpha)
        {
            for (int port = 0; port < w.fighters.Count; port++)
            {
                peeDrops.Clear();
                string id = null;
                Entry any = null;
                foreach (var p in w.projectiles)
                {
                    if (p.owner != port || !live.TryGetValue(p.uid, out var e) || e.visual != "pee") continue;
                    peeDrops.Add((p.uid, e.go.transform.localPosition));
                    id = p.id;
                    any = e;
                }
                peeStreams.TryGetValue(port, out var line);
                if (peeDrops.Count == 0)
                {
                    if (line != null) line.enabled = false;
                    continue;
                }
                peeDrops.Sort((a, b) => b.uid.CompareTo(a.uid)); // newest (nearest him) first
                peeLine.Clear();
                // still peeing: the stream starts where the drops leave him
                var f = w.fighters[port];
                var mv = f.move != null ? GameData.Character(f).Move(f.move) : null;
                if (mv != null)
                {
                    int first = int.MaxValue, last = -1;
                    MoveEvent at = null;
                    foreach (var ev in mv.events)
                        if (ev.t == "proj" && ev.id == id) { first = Mathf.Min(first, ev.f); last = Mathf.Max(last, ev.f); at = ev; }
                    if (at != null && f.stateFrame >= first && f.stateFrame <= last + 3)
                    {
                        float fx = Mathf.Lerp((float)f.prevX, (float)f.x, alpha), fy = Mathf.Lerp((float)f.prevY, (float)f.y, alpha);
                        peeLine.Add(new Vector3(fx + f.facing * (float)(at.x ?? 0), fy + (float)(at.y ?? 0), -1));
                    }
                }
                float gap = any.r * 9;
                foreach (var d in peeDrops)
                {
                    if (peeLine.Count > 0 && (d.at - peeLine[peeLine.Count - 1]).magnitude > gap) break;
                    peeLine.Add(d.at);
                }
                if (peeLine.Count < 2)
                {
                    if (line != null) line.enabled = false;
                    continue;
                }
                if (line == null)
                {
                    line = new GameObject("Pee stream").AddComponent<LineRenderer>();
                    line.transform.SetParent(root, false);
                    line.useWorldSpace = false;
                    line.sharedMaterial = Mats.Glow(new Color(any.color.r, any.color.g, any.color.b, 0.85f), false);
                    line.widthCurve = new AnimationCurve(new Keyframe(0, any.r * 1.3f), new Keyframe(1, any.r * 0.85f));
                    line.numCapVertices = 3;
                    line.numCornerVertices = 2;
                    line.startColor = Color.white;
                    line.endColor = new Color(1, 1, 1, 0.8f);
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    peeStreams[port] = line;
                }
                line.enabled = true;
                line.positionCount = peeLine.Count;
                for (int i = 0; i < peeLine.Count; i++) line.SetPosition(i, peeLine[i]);
            }
        }

        // A torus in the XY plane (facing the camera), radius 1, tube 0.3: the smoke ring.
        static Mesh ringMesh;
        internal static Mesh RingMesh()
        {
            if (ringMesh != null) return ringMesh;
            const int seg = 28, side = 10;
            const float R = 1f, r = 0.3f;
            var v = new Vector3[seg * side];
            var n = new Vector3[seg * side];
            var t = new int[seg * side * 6];
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    float a = i * Mathf.PI * 2 / seg, b = j * Mathf.PI * 2 / side;
                    var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    var d = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v[i * side + j] = c * R + d * r;
                    n[i * side + j] = d;
                    int k = (i * side + j) * 6, i2 = (i + 1) % seg, j2 = (j + 1) % side;
                    t[k] = i * side + j; t[k + 1] = i2 * side + j; t[k + 2] = i * side + j2;
                    t[k + 3] = i2 * side + j; t[k + 4] = i2 * side + j2; t[k + 5] = i * side + j2;
                }
            ringMesh = new Mesh { name = "SmokeRing", vertices = v, normals = n, triangles = t };
            ringMesh.RecalculateBounds();
            return ringMesh;
        }

        static void Destroy(Entry e)
        {
            if (e.puppet != null) e.puppet.Destroy();
            if (e.go != null) Object.Destroy(e.go);
        }

        // --- Blocks (Lego bricks) -------------------------------------------------------------
        void UpdateBlocks(SimWorld w)
        {
            seenBlocks.Clear();
            foreach (var b in w.blocks)
            {
                seenBlocks.Add(b.uid);
                if (blocks.ContainsKey(b.uid)) continue;
                blocks[b.uid] = MakeBrick(b);
            }
            UpdateBenches(w); // Terraria Guy's workbenches (ProjectilesView.Pixel.cs)
            // the Lego man's bricks once they hurt (gear tier 3): a hot orange glow pulsing through them
            foreach (var b in w.blocks)
            {
                if (!blocks.TryGetValue(b.uid, out var bgo) || b.owner < 0 || b.owner >= w.fighters.Count) continue;
                if (b.kind != null && b.kind.StartsWith("tg")) { UpdatePixelBlock(b, bgo); continue; }
                var own = w.fighters[b.owner];
                var spec = GameData.Character(own).studs;
                bool hot = spec != null && own.gearTier >= spec.brickTier;
                var emission = hot ? new Color(0.7f, 0.25f, 0.05f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 8 + b.uid)) : Color.black;
                foreach (var r in bgo.GetComponentsInChildren<Renderer>()) r.sharedMaterial.SetColor("_Emission", emission);
            }
            var gone = new List<int>();
            foreach (var kv in blocks) if (!seenBlocks.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var uid in gone)
            {
                Object.Destroy(blocks[uid]);
                blocks.Remove(uid);
            }
        }

        // Loose items (the Lego man's arm): lying on the stage, or in the hand of whoever picked it up.
        void UpdateItems(SimWorld w, float time)
        {
            var seen = new HashSet<int>();
            foreach (var it in w.items)
            {
                if (it.gone > 0) continue;
                seen.Add(it.uid);
                if (!items.TryGetValue(it.uid, out var go))
                {
                    go = new GameObject("Item " + it.kind);
                    go.transform.SetParent(root, false);
                    var asset = ModelLibrary.Get("assets/models/props/" + it.kind + ".glb");
                    float r = 5;
                    if (GameData.Character(it.charId).projectiles.TryGetValue(it.proj, out var pd)) r = (float)pd.r;
                    if (asset != null && PropShots.TryGetValue(it.kind, out var shot))
                        asset.Instantiate(go.transform).transform.localScale = Vector3.one * r * shot.k / shot.size;
                    items[it.uid] = go;
                }
                bool held = it.holder >= 0;
                if (it.kind == "wrkart") // Ralph's kart: upright on its wheels (carried: in front of whoever has it), facing their way
                {
                    int dir = held && it.holder < w.fighters.Count ? w.fighters[it.holder].facing : 1;
                    go.transform.localPosition = new Vector3((float)it.x, (float)it.y, -1);
                    go.transform.localRotation = Quaternion.Euler(0, dir > 0 ? 90 : -90, held ? 8 * dir : 0);
                    if (go.transform.childCount > 0)
                    {
                        var kart = go.transform.GetChild(0);
                        kart.localPosition = new Vector3(0, 0, -KartMiddle * kart.localScale.x);
                    }
                    continue;
                }
                if (it.kind.StartsWith("trash_")) // WALL-E's junk: built lying on the floor; turns slowly so it catches the eye
                {
                    go.transform.localPosition = new Vector3((float)it.x, (float)it.y, -1);
                    go.transform.localRotation = Quaternion.Euler(0, time * 50 + it.uid * 37, 0);
                    continue;
                }
                go.transform.localPosition = new Vector3((float)it.x, (float)it.y + (held ? 0 : 2.5f), -1);
                // lying on its side on the floor; carried upright-ish, bobbing a little
                go.transform.localRotation = held ? Quaternion.Euler(0, 0, 20 + Mathf.Sin(time * 6) * 8) : Quaternion.Euler(0, 0, 90);
            }
            var gone = new List<int>();
            foreach (var kv in items) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var uid in gone)
            {
                Object.Destroy(items[uid]);
                items.Remove(uid);
            }
        }

        static Transform FindChild(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        // Jonesy's wooden pieces: one model (props/woodpanel: 0.125 thick, 1 long, 1 deep) stood up as a wall, laid flat as a
        // roof, or tipped corner to corner across its cell as a ramp, stretched to the piece.
        GameObject MakeWoodPiece(Block b)
        {
            float bw = (float)(b.x2 - b.x1), bh = (float)(b.y2 - b.y1);
            var holder = new GameObject("Build " + b.kind);
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = new Vector3((float)(b.x1 + b.x2) / 2, (float)(b.y1 + b.y2) / 2, 0);
            float angle = 0, thick = bw, length = bh;
            if (b.kind == "buildfloor") { angle = -90; thick = bh; length = bw; }
            else if (b.kind == "buildramp")
            {
                angle = b.dir > 0 ? -45 : 45;
                thick = (float)SimWorld.BUILD_THICK;
                length = Mathf.Sqrt(bw * bw + bh * bh);
                // its top on the slope people walk on (the corner-to-corner line), not its middle
                holder.transform.localPosition += new Vector3(b.dir * thick * 0.3536f, -thick * 0.3536f, 0);
            }
            holder.transform.localRotation = Quaternion.Euler(0, 0, angle);
            if (ModelLibrary.Get("assets/models/props/woodpanel.glb") is GlbAsset pa)
            {
                var m = pa.Instantiate(holder.transform);
                m.transform.localScale = new Vector3(thick / 0.125f, length, 52);
            }
            return holder;
        }

        GameObject MakeBrick(Block b)
        {
            if (b.kind != null && b.kind.StartsWith("tg")) return MakePixelBlock(b); // Terraria Guy's (ProjectilesView.Pixel.cs)
            if (b.kind == "buildwall" || b.kind == "buildfloor" || b.kind == "buildramp") return MakeWoodPiece(b);
            // a thrown prop that landed and turned solid (WALL-E's trash cube): that prop's model, block-sized
            if (b.kind != null && PropShots.TryGetValue(b.kind, out var shot) && ModelLibrary.Get("assets/models/props/" + b.kind + ".glb") is GlbAsset pa)
            {
                float bw = (float)(b.x2 - b.x1), bh = (float)(b.y2 - b.y1);
                var holder = new GameObject("Block " + b.kind);
                holder.transform.SetParent(root, false);
                holder.transform.localPosition = new Vector3((float)(b.x1 + b.x2) / 2, (float)b.y1 + bh / 2, 0);
                var m = pa.Instantiate(holder.transform);
                m.transform.localScale = Vector3.one * Mathf.Max(bw, bh) / shot.size;
                return holder;
            }
            var c = BrickColors[b.owner % BrickColors.Length];
            float w = (float)(b.x2 - b.x1), h = (float)(b.y2 - b.y1), depth = Mathf.Max(24, w * 0.9f);
            var go = new GameObject("Brick");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3((float)(b.x1 + b.x2) / 2, (float)b.y1, 0);
            var mat = Mats.Toon(c, null, 0.0035f);
            mat.SetFloat("_Posterize", 7);
            var body = Mats.Primitive(PrimitiveType.Cube, go.transform, mat);
            body.transform.localScale = new Vector3(w, h, depth);
            body.transform.localPosition = new Vector3(0, h / 2, 0);
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / 9)), nz = Mathf.Max(1, Mathf.RoundToInt(depth / 9));
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    var stud = Mats.Primitive(PrimitiveType.Cylinder, go.transform, mat);
                    stud.transform.localScale = new Vector3(w / nx * 0.55f, 1.4f, depth / nz * 0.55f);
                    stud.transform.localPosition = new Vector3(-w / 2 + (i + 0.5f) * w / nx, h + 1.4f, -depth / 2 + (k + 0.5f) * depth / nz);
                }
            return go;
        }

        public void Destroy()
        {
            foreach (var e in live.Values) Destroy(e);
            DestroyAnchors();
            live.Clear();
            foreach (var g in blocks.Values) Object.Destroy(g);
            blocks.Clear();
            DestroyIce();
            foreach (var g in items.Values) Object.Destroy(g);
            items.Clear();
            peeStreams.Clear(); // (under root)
            Object.Destroy(root.gameObject);
        }
    }
}
