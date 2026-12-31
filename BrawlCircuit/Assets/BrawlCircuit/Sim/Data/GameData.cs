// =============================================================================
// GameData.cs - typed character / move / stage data read from the JSON the
// web prototype exports (node tools/export-data.mjs, then
// node tools/sync-unity.mjs copies it into StreamingAssets/data).
// Unity port note: an editor script can turn these into ScriptableObjects;
// the sim only needs these plain classes.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace BrawlCircuit.Sim
{
    public class HitboxDef
    {
        public int id, start, end, group, rehit;
        public double x, y, r, dmg, angle, bkb, kbg, fkb, hitlag = 1, sdi = 1, shieldDmg;
        public double? x2, y2;
        public bool isGrab;
        public bool slash;          // a blade (its "type")
        public bool dirPos;
        public FreezeSpec freeze;   // freeze ray: slows; enough hits freeze the target solid
        public double disintegrate; // >0: instant KO when the target is at least this percent
        public bool mist;           // frosty mist: deals its damage and chills (freeze) without a flinch or hitlag
        public int poisonFrames;    // >0: poisons them that long, poisonDps % a second (Rick's vial)
        public double poisonDps;
        public int burnFrames;      // >0: sets them on fire that long, burnDps % a second (Club Penguin's flame breath)
        public double burnDps;
        public int slipNext;        // >0: the next step they take on the floor within this many frames, they slip (his water balloon)
        public bool noPush;         // flinches without moving them at all (the Lego man's first jab punches: the combo stays in range)
        public int stunFull;        // >0: from a fully charged move, a grounded target is stunned (dizzy) this many frames instead of launched (Freddy's song)
        public int stun;            // >0: always stuns (dizzy) this many frames instead of launching, on the ground or in the air (Naruto's Sexy Jutsu)
        public bool love;           // ...stunned in love (hearts instead of stars; view only)
        public bool full, notFull;  // only out when the move is fully charged / when it isn't (Naruto's Rasengan finisher)
        public int spin;            // >0: the target spins head over heels this many frames as it flies (view only)
        public bool head;           // the hammer head (Club Penguin's mallet): a hit with it uses up his Card-Jitsu enchantment
        public int bury;            // >0: a grounded target is stuck in the floor (BURIED) this many frames instead of launched (Big Lez's stomp)
        public int pin;             // >0: a grounded target is pinned flat to the floor this many frames instead of launched (Mr. Monopoly's iron)
        public int reverse;         // >0: the target's left and right are swapped this many frames (Mr. Monopoly's thimble)
        public double soul;         // >0: SOUL this hit gives its thrower (CharacterDef.soul: the Knight's Dream Nail, 33; his Cyclone Slash's spins)
        public bool spell;          // a spell's hit (the Knight's): his Shaman Stone charm makes it hit harder and reach further
        public bool dream;          // view: a Dream Nail hit (a gold shimmer instead of a spark)
        public bool unblockable;    // a shield doesn't stop it, up in time or not (Cairn's Bedrock Slam)
        public double crystal;      // >0: only out if the move spent at least this share of its crystal cost (Cairn: MoveDef.crystal)
        public bool gas;            // hits harder on whoever has breathed enough of her gas (Morana: Engine/Morana.cs)
        public double alt;          // >0: more damage the further the one it belongs to has dropped (Maverick: Engine/Maverick.cs)
        public bool yields;         // beaten by any blow that lands on him the same moment (Scourge hauling himself down his chain)
        public bool trip;           // a grounded target is tripped flat (KNOCKDOWN) instead of launched (Jack Sparrow's scabbard, his banana)
        public int curse;           // >0: the target is cursed this many frames, taking curseMult x damage meanwhile (Jack's cursed Aztec coin)
        public double curseMult = 1.25;
        public int mark;            // >0: the target is Marked this many frames (Kaiser: ReconSpec); a hit of 0 damage only marks, with no flinch
        public bool exact;          // lands exactly dmg percent: no stale, 1-on-1 or Mark multipliers (Kaiser's drone)
        public bool kneel;          // with stun: they sink to their knees for it (Grudge's side special); someone already down is sent flying instead
        public bool airOnly;        // only hits someone off the ground (Master Chief's Grappleshot: it latches onto airborne opponents)
        public int slow;            // >0: the target is slowed this many frames (Jake's spray paint: held on them, they wade through it)
        public bool sneaker;        // a kick his Super Sneakers power up (Jake: x sneakers.kbMult knockback while they're on)
        public int hold;            // >0: the target is held still where it is (mid-air too) this many frames, then launched by this
        public double lift;         // ...and over its first 40 frames lifted this far up (Darwin's twin discs)
                                    // box's angle and knockback (Darwin's Neural Lock, his psychic dome: Fighter.psyHold)

        // The same box on a body k times the size (another fighter's move done by the crewmate).
        public HitboxDef Scaled(double k)
        {
            var h = (HitboxDef)MemberwiseClone();
            h.x *= k; h.y *= k; h.r *= k;
            if (x2.HasValue) h.x2 = x2.Value * k;
            if (y2.HasValue) h.y2 = y2.Value * k;
            return h;
        }

        public static HitboxDef From(object o)
        {
            var fz = Json.Obj(o, "freeze");
            return new HitboxDef
            {
                freeze = fz == null ? null : new FreezeSpec { slow = Json.Int(fz, "slow"), hits = Json.Int(fz, "hits"), window = Json.Int(fz, "window"), frames = Json.Int(fz, "frames") },
                disintegrate = Json.Num(o, "disintegrate"),
                mist = Json.Bool(o, "mist"),
                poisonFrames = Json.Obj(o, "poison") is object po ? Json.Int(po, "frames") : 0,
                poisonDps = Json.Obj(o, "poison") is object po2 ? Json.Num(po2, "dps") : 0,
                burnFrames = Json.Obj(o, "burn") is object bu ? Json.Int(bu, "frames") : 0,
                burnDps = Json.Obj(o, "burn") is object bu2 ? Json.Num(bu2, "dps") : 0,
                slipNext = Json.Int(o, "slipNext"),
                noPush = Json.Bool(o, "noPush"),
                stunFull = Json.Int(o, "stunFull"),
                stun = Json.Int(o, "stun"),
                love = Json.Bool(o, "love"),
                full = Json.Bool(o, "full"),
                notFull = Json.Bool(o, "notFull"),
                spin = Json.Int(o, "spin"),
                head = Json.Bool(o, "head"),
                pin = Json.Int(o, "pin"),
                bury = Json.Int(o, "bury"),
                reverse = Json.Int(o, "reverse"),
                soul = Json.Num(o, "soul"),
                spell = Json.Bool(o, "spell"),
                dream = Json.Bool(o, "dream"),
                trip = Json.Bool(o, "trip"),
                yields = Json.Bool(o, "yield"),
                unblockable = Json.Bool(o, "unblockable"),
                crystal = Json.Num(o, "crystal"),
                alt = Json.Num(o, "alt"), gas = Json.Bool(o, "gas"),
                curse = Json.Int(o, "curse"),
                curseMult = Json.Num(o, "curseMult", 1.25),
                mark = Json.Int(o, "mark"),
                exact = Json.Bool(o, "exact"),
                kneel = Json.Bool(o, "kneel"),
                airOnly = Json.Bool(o, "airOnly"),
                slow = Json.Int(o, "slow"),
                sneaker = Json.Bool(o, "sneaker"),
                hold = Json.Int(o, "hold"), lift = Json.Num(o, "lift"),
                id = Json.Int(o, "id"),
                start = Json.Int(o, "start"),
                end = Json.Int(o, "end"),
                x = Json.Num(o, "x"),
                y = Json.Num(o, "y"),
                r = Json.Num(o, "r"),
                dmg = Json.Num(o, "dmg"),
                angle = Json.Num(o, "angle"),
                bkb = Json.Num(o, "bkb"),
                kbg = Json.Num(o, "kbg"),
                fkb = Json.Num(o, "fkb"),
                hitlag = Json.Num(o, "hitlag", 1),
                sdi = Json.Num(o, "sdi", 1),
                shieldDmg = Json.Num(o, "shieldDmg"),
                group = Json.Int(o, "group"),
                rehit = Json.Int(o, "rehit"),
                isGrab = Json.Str(o, "type") == "grab", slash = Json.Str(o, "type") == "slash",
                dirPos = Json.Str(o, "dir") == "pos",
                x2 = Json.NumOpt(o, "x2"),
                y2 = Json.NumOpt(o, "y2"),
            };
        }
    }

    public class MoveEvent
    {
        public int f;
        public string t, id;
        public List<string> ids;     // proj: one of these, picked at random (the crewmate's down air drops)
        public double? x, y;
        public double v, speed;
        public int dur;
        public double w, h, rx, ry; // block size / random projectile offset
        public int life;             // block lifetime
        public int max;              // block: at most this many of his up at once (0: BLOCK_MAX_PER_FIGHTER)
        public double charge;        // vel: speed x (1 + charge x held fraction) on a charged move (further dash)
        public bool ifNoTether;      // only if the move's grappling hook found no ledge (Buzz's gadget hook; Tony's emergency booster)
        public string ifDuo;         // M&M's: "with" only while the partner could help (SimWorld.CanAssist), "without" only when it couldn't
        public bool flip;            // proj: thrown the other way (behind him; its x offset mirrored too): WALL-E's junk spray
        public bool onHeld;          // proj: on whoever he's holding (its latch riding them): Iron Man's up throw rocket
        public string big;           // proj: this one instead once the fighter has collected enough trash (WALL-E's big cube); it uses the trash up
        public string to;            // letGo: the move he carries on with once he's let go
        public StormSpec storm;      // storm: a rain of projectiles kept going after the move (Donny's volcano, Aang's Avatar State)
        public string on;            // trap: where it goes (Jonesy's build mode): "wallOrFloor", "ceiling", "facing" (a wall ahead, else the floor ahead / below)
        public double ifAhead;       // proj: only if an opponent is within this far in front of him (Crazy Dave's split pea: its front head only fires at someone)
        public double chargeMin, chargeUnder; // only if the move was charged at least chargeMin / less than chargeUnder of its full charge (0: no limit):
                                              // Cuphead's down smash fires one tail of fire under half a charge, the spiral of two over it

        public MoveEvent Clone() => (MoveEvent)MemberwiseClone();

        public static MoveEvent From(object o) => new MoveEvent
        {
            charge = Json.Num(o, "charge"),
            ifNoTether = Json.Bool(o, "ifNoTether"),
            ifDuo = Json.Str(o, "ifDuo"),
            big = Json.Str(o, "big"),
            on = Json.Str(o, "on"), to = Json.Str(o, "to"),
            ifAhead = Json.Num(o, "ifAhead"),
            chargeMin = Json.Num(o, "chargeMin"), chargeUnder = Json.Num(o, "chargeUnder"),
            flip = Json.Bool(o, "flip"),
            onHeld = Json.Bool(o, "onHeld"),
            f = Json.Int(o, "f"),
            t = Json.Str(o, "t"),
            id = Json.Str(o, "id"),
            ids = Json.Arr(o, "ids")?.ConvertAll(x => (string)x),
            x = Json.NumOpt(o, "x"),
            y = Json.NumOpt(o, "y"),
            v = Json.Num(o, "v"),
            speed = Json.Num(o, "speed"),
            dur = Json.Int(o, "dur"),
            w = Json.Num(o, "w"), h = Json.Num(o, "h"), rx = Json.Num(o, "rx"), ry = Json.Num(o, "ry"), life = Json.Int(o, "life"), max = Json.Int(o, "max"),
            storm = StormSpec.From(Json.Obj(o, "storm")),
        };
    }

    // A storm (a move's "storm" event; SimWorld.TickStorms): for `frames` frames, every `every` frames one of `ids` (its owner's
    // projectiles) appears: from the sky ("sky": anywhere across the stage's camera bounds, above the top), out of the fighter
    // ("self": x, y from his feet, at an angle from angle0 to angle1 degrees above level, either way), or out of the floor ("floor":
    // under an opponent `near` of the time, else anywhere on the stage's floors). speed: its speed (0: its own).
    public class StormSpec
    {
        public List<string> ids = new List<string>();
        public int frames, every = 8;
        public string from = "sky";
        public double speed, angle0, angle1, x, y, near = 0.5;

        public static StormSpec From(object o)
        {
            if (o == null) return null;
            return new StormSpec
            {
                ids = Json.Arr(o, "ids")?.ConvertAll(x => (string)x) ?? new List<string>(),
                frames = Json.Int(o, "frames"), every = System.Math.Max(1, Json.Int(o, "every", 8)), from = Json.Str(o, "from", "sky"),
                speed = Json.Num(o, "speed"), angle0 = Json.Num(o, "angle0"), angle1 = Json.Num(o, "angle1"), x = Json.Num(o, "x"),
                y = Json.Num(o, "y"), near = Json.Num(o, "near", 0.5),
            };
        }
    }

    // grab: a counter that answers with a command grab instead of a strike (Big Lez's choke slam):
    // the attacker is grabbed and this throw move plays.
    // hypno: a melee hit turns the attacker round and walks them away for this many frames instead (Crazy Dave's
    // hypno-shroom); Dave plays `move`.
    // meleeOnly: only blows struck in person set it off (a projectile goes through to hit him as usual).
    // protect: from the moment it catches a blow he can't be hit (through the freeze, on into the counter move, whose own
    // intangible frames carry it on: Beast Boy's mouse dodge)
    public class CounterSpec { public int from, to, hypno; public string move, grab; public double mult, min; public bool meleeOnly, protect; }
    // A morph for part of a move (view): from..to the fighter is this model (models.json profile "morphs"), playing its
    // clip from `at` seconds in at `speed` (hold: frozen there; loop: round and round), rolled `roll` degrees about the way
    // it faces (the elephant onto his back), turning over in the screen plane `spin` degrees a frame (a body tumbling along
    // that has no clip of it), and `hop` units up at its first frame, dropping to the floor by frame hopTo (a jump into a slam).
    // scale: that many times its usual size (the elephant at twice it), set each frame from its usual size (never compounding),
    // and back to it once the window's over; twitch: a small creature's fidget, about that many units (the mouse darting back
    // and sniffing about while it waits).
    public class MorphWin { public string id, clip; public int from, to, hopTo; public double at, speed = 1, roll, spin, hop, scale = 1, twitch; public bool hold, loop; }
    // A move's travel along the ground (the gorilla's roll), the way the clip's own root travels: from the morph window `morph`'s
    // first frame, the fighter is moved forward (the way he faces) dist units in all, along `curve` (0..1: how far along he is by
    // each 60th of a second of the clip, played at that window's speed; morph -1: of the move's own clip, from its first
    // frame: Jack's dash attack). The game moves him (the clip's root travel is taken out).
    public class TravelSpec { public double dist; public double[] curve; public int morph; }
    // A throw move's victim path (where the held victim is, relative to the thrower, by frame)
    // and the hits it takes along the way (ground-and-pound punches, choke-slam slams).
    public class HoldKey { public int f; public double x, y, vh, tilt, z; public bool stay, under, turned, neck, chest; } // vh: plus that many victim heights on y (-1: their head at y);
                                                                                    // stay: from this key on they're left where they are (Donny walks off past them)
                                                                                    // under: he's up over them: they're drawn in under him, not kept clear of his body (Scourge's ink jet)
                                                                                    // turned: facing the way he does (with x < 0: they look at him from behind his back)
                                                                                    // tilt: degrees they're tipped over forward, about their feet; z: drawn that much nearer the camera
                                                                                    // neck: x, y is where their throat is, in his hand, however tall they are (Morana's down throw)
                                                                                    // chest: (with neck) x is where the front of their chest is, however thick they are (her boots, in her back throw)
    public class ThrowHit { public int f; public double dmg; }
    public class FreezeSpec { public int slow, hits, window, frames; }
    // Frozone's ice slide: between frames from..to he glides forward at speed, the stick guiding him up / down
    // (climb, approached by accel), laying one-way ice ledges at his feet (a new ledge each step up / down or
    // every maxW). Each ledge lasts life frames. The path drops one icicle per icicleEvery units of its length
    // (from the ledge laid at that point), during the ledge's last melt frames, drip frames apart.
    public class IcePathSpec { public int from, to, life, melt, drip; public double speed, climb, accel, step, maxW, pad, icicleEvery; public string icicle; }
    // A held recovery (Frozone's mist rise): from..to, holding the special burns fuel (frames) and rises, faster
    // the longer it's held (v0, +accel a frame, up to vmax); let go and he falls while the speed bleeds off,
    // press again to carry on. Out of fuel (or past `to`): it winds down. fx: an effect every `every` frames.
    // A tractor beam (the crewmate's up special): from..to, opponents in its column (w either side of him, from his feet
    // up h) are caught: out of their own control (hitstun) and lifted at vy, drawn to its middle, until it ends or they're out of it.
    public class BeamSpec { public int from, to; public double w, h, vy; }
    public class ThrustSpec { public int from, to, every, fuel; public double v0, accel, vmax; public string fx; public bool holdUp, auto; } // auto: it just goes (WALL-E's extinguisher flight), no button held // holdUp: rises while the stick is held up (Freddy's balloons) instead of the special button
    public class PuddleSpec { public double w; public int life; public string kind; } // kind: what it looks like (view: a beer spill by default; "sand", "banana"...)
    // Rick's gun: one shot type on the weapon wheel (Buzz's utility belt: one gadget). regen: charge
    // back per frame on its own (Buzz's gadgets recharge over time; Rick's only by landing hits).
    public class ShotDef { public string id, name, move, dir; public double cost, gain, regen; public int color; }
    // A move that blows up (Po's firework chair): from..to, touching an opponent with it or flying into
    // the stage (floor, wall, ceiling) sets off `proj` where he is; it also goes off on `to` if nothing
    // did. Then he drops helpless.
    public class BoomSpec { public string proj; public int from, to; }
    // Po's bowl: `count` dumplings thrown one at a time by `move`; with none left that move throws the
    // bowl itself (`bowl`), and then nothing until he KOs someone or loses a stock. A thrown dumpling
    // lands as `food` (a world item only he can pick up: he eats it) and lies there `foodLife` frames.
    public class DumplingSpec { public int count, foodLife; public string move, bowl, food; }
    // Po's energy: each special costs `cost` (a move's own `stamina` overrides it). Under `tiredAt` he's
    // tired: he sits out every `slow`th tick and hits x tiredDmg. At 0 he passes out for `passOut` frames
    // (at the next free moment) and wakes with `wake`. Eating a dumpling gives `eat` back, and every one
    // he's eaten this stock adds eatBonus to his damage (up to eatMax).
    public class StaminaSpec { public double max = 100, cost, tiredAt, tiredDmg = 1, wake, eat, eatBonus, eatMax; public int slow, passOut; }
    // Buzz's jetpack: `max` fuel; moves with a `jet` cost burn it (not enough: the move's `jetOut`
    // instead, or nothing). It refuels `delay` frames after the last burn: groundRegen a frame on the
    // ground, airRegen in the air.
    public class JetSpec { public double max = 100, groundRegen, airRegen; public int delay; }
    // Baymax's battery: every attack he starts uses `cost` of it (a move's own "battery" overrides it). Flat (0) he's
    // slowed (sits out every `emptySlow`th tick) and hits x emptyDmg, until he recharges it (MoveDef.recharge). Full again
    // after a lost stock.
    public class BatterySpec { public double max = 100, cost, emptyDmg = 1; public int emptySlow; }
    // The Knight's SOUL: a Nail hit gives perHit (a hitbox's own `soul` overrides it), up to max; spells cost `cost`
    // (MoveDef.soulCost); Focus turns one spell's worth into health. Each stock starts with `start`.
    public class SoulSpec { public double max = 99, start, perHit = 11, cost = 33, perDamage; public string hud; }
    // Cuphead's super meter is the same thing, shown as cards (hud "cards": max 500, five cards of 100): perDamage > 0 fills it
    // by the damage any of his hits deal (his moves and shots alike; a hitbox's own `soul` instead, -1: none), not just Nail hits.
    // ...his flintlock: `shots` per stock (one). Out of them, `move` plays `empty` instead (the click that flusters anyone
    // close); held on the ground through that move's `reload` window for `reload` frames, it's loaded again.
    public class PistolSpec { public int shots = 1, reload = 180; public string move, empty; }
    // Master Chief's shield gauge (Fighter.overshield, empty at each stock): the damage he deals (x perDealt) and takes (x perTaken)
    // fills it, as does a move's "overshield" event (v); full, it becomes his Overshield for `frames` frames: hits that deal
    // armorDmg or less (light attacks; not throws) don't flinch him meanwhile (Combat.ApplyDamage). The gauge doesn't fill
    // while it's up, and it's empty again after.
    public class OvershieldSpec { public double max = 100, perDealt = 1, perTaken = 1, armorDmg = 9; public int frames = 300; }
    // A charm (the Knight's, picked before the match: PlayerConfig.charm): haste on Nail moves (Quick Slash), Nail reach
    // (Mark of Pride), SOUL a Nail hit (Soul Catcher), spell damage and size (Shaman Stone); every charm is also a gear
    // tag "charm:<id>" (gearMoves: Sharp Shadow's Shade Cloak).
    public class CharmDef { public string id, name, desc; public double haste, reach = 1, perHit, spellDmg = 1, spellSize = 1; }
    // Jonesy's chug jug: `max` frames of drinking a stock, each healing `heal` %; refilled when he loses a stock.
    public class JugSpec { public double max = 300, heal = 0.1; }
    // WALL-E's compactor: from..to, opponents in front of him within range (and world items) are pulled
    // toward him at speed; an item that reaches him is crushed.
    // Aang's Water Parry (his down attack): from..to, flying projectiles and thrown items of his opponents that come within r
    // of his middle are caught in a ring of water (up to max at once, each once an activation), circle him (orbit) for hold
    // frames, then fly back at whoever threw them (gone: back the way they came) at `speed` x their own speed (at least
    // minSpeed), his now. After an activation he can't catch again for cooldown frames (counted from its start).
    public class ParrySpec
    {
        public int from, to, hold = 14, max = 2, cooldown = 45; public double r = 28, orbit = 18, speed = 1.25, minSpeed = 5;
        // A single blob of water (Aang's) instead of a ring: it follows `blob.path` ([frame, x ahead, y up from his feet]
        // keys) round him, and only what touches it (within blobR) is caught; it then swirls round him with it in it.
        // A key's 4th number is the blob's size there (Aang's: a droplet in his hands that spreads into a shield of water).
        public double[] blobF, blobX, blobY, blobRk; public double blobR;
        // release > 0: what it caught is let go on this frame of the move (his push) instead of after `hold` frames.
        // miss: nothing caught by the end of the window, the move cuts to this one (the water splashes out of his hands).
        public int release; public string miss;

        // Where the blob is on this frame of the move (relative to him, x ahead) and how big, or false outside its path.
        public bool BlobAt(int frame, out double x, out double y) => BlobAt(frame, out x, out y, out _);

        public bool BlobAt(int frame, out double x, out double y, out double r)
        {
            x = y = 0;
            r = blobR;
            if (blobF == null || frame < blobF[0] || frame > blobF[blobF.Length - 1]) return false;
            int i = 0;
            while (i < blobF.Length - 2 && frame > blobF[i + 1]) i++;
            double u = blobF[i + 1] > blobF[i] ? (frame - blobF[i]) / (blobF[i + 1] - blobF[i]) : 0;
            u = u * u * (3 - 2 * u);
            x = blobX[i] + (blobX[i + 1] - blobX[i]) * u;
            y = blobY[i] + (blobY[i + 1] - blobY[i]) * u;
            if (blobRk != null) r = blobRk[i] + (blobRk[i + 1] - blobRk[i]) * u;
            return true;
        }

        public ParrySpec Scaled(double k)
        {
            var c = (ParrySpec)MemberwiseClone();
            c.r *= k; c.orbit *= k; c.blobR *= k;
            if (blobX != null) { c.blobX = System.Array.ConvertAll(blobX, v => v * k); c.blobY = System.Array.ConvertAll(blobY, v => v * k); }
            if (blobRk != null) c.blobRk = System.Array.ConvertAll(blobRk, v => v * k);
            return c;
        }
    }
    public class SuckSpec { public int from, to; public double range, speed; public bool metal, push; } // metal: only metal fighters (CharacterDef.metal) get pulled, and items aren't crushed (WALL-E's magnet grab)
    // push: a gust that blows opponents away from him instead (the hawk's wing gust); items are left alone
    // Carrying a grabbed opponent overhead (Beast Boy's gorilla, like Donkey Kong's cargo carry): from `from`,
    // he walks (speed / accel) and hops (jump) with them; a flick of the stick back or up, or the right stick, throws
    // that way, Attack / Grab / Special throws forward (overhead with the stick up). At `max` he throws forward anyway.
    public class CarrySpec { public int from, max; public double speed, accel, jump; public string forward, back, up, down; }
    // A thrown cube that lands stays where it landed as a solid block (WALL-E's trash cube): w x h, life frames.
    public class BlockSpec { public double w, h; public int life; }
    // Rock Lee's ankle weights: dropped (a move's "weightsOff" event), he's `haste` faster for `frames` frames
    // (an extra tick of everything he does now and then: see SimWorld.Haste) but takes kbMult x knockback;
    // then they go back on and he can't drop them again for `cooldown` frames.
    public class WeightsSpec { public int frames, cooldown; public double haste, kbMult = 1; }
    // Jake's Super Sneakers: put on (a move's "sneakers" event) they last `frames`: `haste` faster on the move (walking,
    // running, in the air: not his attacks), jumps x `jump`, and his `sneaker` kicks launch x kbMult; then they're off and
    // can't go on again for `cooldown` frames.
    // Bill Cipher's hover: holding Jump in the air while he's falling hangs him there (no fall), for `frames` a jump at most,
    // drifting at `drift` x his air drift (Actions.Hover).
    public class HoverSpec { public int frames = 90; public double drift = 0.7; }
    // Bill's deals (his down special's contract, ProjectileDef.deal): the offers it makes, one after another. heal: v % healed;
    // power: the next hit deals v x the damage (Fighter.cashBuff); wind: the air jump and the up special back (helpless: out of it).
    // self: what he gets when nobody takes it. A taker is Bound for `bound` frames; the contract hangs there `life` frames.
    public class DealOffer { public string id, name, effect; public double v, self; }
    public class DealSpec { public int bound = 480, life = 240; public List<DealOffer> offers = new List<DealOffer>(); }
    // Bill's possession (his grab on someone he's Bound): he's inside them (`move`, hidden) for up to `frames`, each press of
    // theirs taking `mash` off; Attack makes them punch themselves (dmg, `hits` times at most); Special or the end bursts him
    // out (`outMove`), launching them by one of `throws` (forward / back / up / down: the way he holds the stick).
    public class PossessSpec
    {
        public int frames = 90, mash = 6, hits = 3;
        public double dmg = 4;
        public string move, outMove;
        public Dictionary<string, string> throws = new Dictionary<string, string>();
    }
    // Bill's Nightmare Express (up special): from..to he flies at `speed` the way the stick pointed at `from` (up with it
    // neutral); the special pressed again between turnFrom and turnTo turns him once, to where the stick points then. Walls,
    // ceilings and floors bounce him off (SimWorld.ExpressBounce).
    public class ExpressSpec { public int from, to, turnFrom, turnTo; public double speed; }
    // View only: from..to the fighter is drawn `scale` times his size (eased in / out over `ease` frames: Bill's Seeing Red),
    // or tinted toward `color` (0xRRGGBB) the same way.
    public class GrowSpec { public int from, to, ease = 6; public double scale = 1; }
    public class TintSpec { public int from, to, ease = 6, color; }
    public class SneakersSpec { public int frames = 300, cooldown = 600; public double haste, jump = 1, kbMult = 1; }
    // Jake's spray can: its colours (0xRRGGBB, view); each use takes the next one, and held, it moves on every `every` frames.
    public class PaintSpec { public List<int> colors = new List<int>(); public int every = 40; }
    // Rock Lee's Eight Inner Gates: held, his gate move opens one gate every openFrames (up to max); every gate
    // open makes his hits deal dmg more (x (1 + dmg x gates)), adds haste, and costs drain % a second. They stay
    // open until he's KO'd; with all of them open, holding the move again for closeFrames shuts them.
    public class GatesSpec { public int max = 4, openFrames = 40, closeFrames = 30; public double drain = 1, dmg = 0.1, haste = 0.08; }
    // Donny's high meter.
    public class HighSpec { public double maxBonus, peakBonus, decayPerSecond, decayDelay; public int peakFrames, crashFrames; } // decay: the meter wears off, decayDelay s after a rip
    // chute > 0: instead of launching, the victim floats on a parachute (Perry's up throw): it lifts them
    // chute x their height, then they drift down steering, mashing to get free (CHUTE state).
    // maskFrames > 0: the victim comes away wearing an animatronic mask (Freddy's jumpscare): maskDps % a second
    // for that long, and the thrower's command grab won't take them until it's off.
    public class ThrowSpec // releaseVh: as HoldKey.vh; releaseStay: thrown from wherever they are (no releaseX / Y)
    {
        public bool releaseStay;
        public int frame, maskFrames;
        public double dmg, angle, bkb, kbg, chute, releaseVh, maskDps;
        public int bury; public double buryPerPercent; // bury > 0: no launch, stuck in the floor that long (+ per % of theirs)
        public int cage;           // view: they fly off in Mr. Monopoly's jail cell, turning over, for this many frames
        public double? releaseX, releaseY;
        public double dmgPerPercent; // plus this much damage per % the victim has (Jake's back throw: the higher, the harder he kicks the board)
        public double killAt;        // a Circuit Breaker's last throw: a victim at this percent or more when it began is launched to a KO
                                     // (Mech.BREAKER_KILL_KB) instead (Freddy's jumpscare)
        public ThrowSpec Clone() => (ThrowSpec)MemberwiseClone();
    }

    // A reflector in front of him (Luxo Jr.'s Reflector Flash): from..to, other fighters' projectiles (ProjectileDef.Reflectable)
    // whose circle reaches the one r round (x ahead, y up) and that are flying toward him are turned back, `speed` x as
    // fast and `dmg` x as strong, now his.
    public class ReflectSpec
    {
        public int from, to;
        public double x, y, r, speed, dmg;
        public bool fling;   // shots from any side, flung off any which way (XLR8's tornado) instead of straight back
    }

    public class MoveDef
    {
        public string id, kind, anim, next, landMove;
        public string nextHold; // with Attack still held at the end of its combo window it goes into this instead (Koko's rapid jab out of his jab 2)
        // presentation: from frame animThenFrom on, the move plays clip animThen instead (Rick bursting out of his portal into a
        // flying punch): timed so its impact lands on the first hitbox from that frame on
        public string animThen;
        public int animThenFrom = -1;
        public string swapIfItem, swapTo; // special hands off to swapTo while this item is held
        public string prop, propBone;     // presentation: a prop model shown during the move
        public string prop2, propBone2;   // presentation: a second prop (Big Lez's other pistol)
        public int prop2From;             // ...shown only from this frame (Jonesy's shotgun after the boogie bomb)
        public int propUntil = -1;        // presentation: the prop disappears after this frame (thrown)
        public List<string> propChoice;   // presentation: one of these props, a different one each time (a random coloured brick)
        public int propFrom;              // ...and only shows from this frame (WALL-E's cube out of his compactor)
        public string morph;              // presentation: the fighter turns into this model for the move (Petercopter)
        public string tool;               // Terraria Guy: the tool it swings ("sword", "pickaxe", "hatchet"): a contact wears it down
        // presentation: the whole body rolls about the way it faces, rollTurns times round from rollFrom to rollTo (viewRoll:
        // Cuphead spinning as he fires his Energy Beam lying flat)
        public int rollFrom = -1, rollTo;
        public double rollTurns;
        public List<MorphWin> morphs;     // presentation: ...or into these, each only for its own frames (Beast Boy's animals)
        public TravelSpec travel;         // the fighter moved along with a morph clip's own travel (the gorilla's roll)
        public bool edgeStop;             // on the ground, the move stops at the edge of the floor instead of carrying on off it
        public int propStayFrom = -1;     // presentation: from this frame the move's prop stays where it is (Jack's cannon, as he flies)
        public int wheelFrame = -1;       // weapon wheel (Rick's gun): tap fires, held past this frame opens the wheel
        public int wheelHold;             // ...held this many frames more (let go before then: it still fires)
        public string wheelEmpty;         // move played when the selected shot type is out of charge
        public int animAt = -1;
        public string hideBone;          // presentation: a bone (and what hangs off it) hidden from hideFrom to the end (a thrown-off arm)
        public int hideFrom;           // presentation: frame the anim's impact pose lands on (default: first active frame)
        public int hideUntil = -1;     // presentation: ...and only until this frame (Crazy Dave's saucepan, back on his head)
        public string propClip;        // presentation: the move's prop plays this clip of its own (default: one named like the fighter's clip)
        public double propGrow;        // presentation: a charged move's prop is drawn (1 + propGrow x charge) times its size (the cherry bomb swelling)
        public int total;
        public List<HitboxDef> hitboxes = new List<HitboxDef>();
        public List<MoveEvent> events = new List<MoveEvent>();
        public int[] window, autoCancel, intangible, hidden; // hidden: frames the fighter isn't drawn (in a portal)
        public int[] guard;               // frames melee blows bounce off him harmlessly (Darwin's neutral air forcefield; Combat.Guarding)
        public int[] hover;               // frames an aerial holds him still in the air: no drift, no fall, no fast fall (the Lego man's down air)
        public int[] bodyHidden;          // presentation: frames his body (and what he holds) isn't drawn, the move's props are (inside Jack's cannon)
        public int chargeFrame = -1, chargeMax;
        public CrystalCost crystal;       // what it takes off Cairn's bar, and what that buys (Engine/Cairn.cs)
        public double chargeDmg = 0.4;    // damage x (1 + chargeDmg x held fraction) when fully charged
        public Dictionary<string, string> swaps; // special: held item -> move (Sassy's joint: inhale / blow smoke / throw)
        public int swimFrom = -1, swimTo; // steer both ways toward the stick (neutral = up): Sassy's swim
        public double swimSpeed, swimAccel;
        public bool swimLevel;            // ...flying like a plane (Cuphead's): its nose along the way it goes, and neutral it keeps on ahead
        // Throw sequences (Big Lez): hold path, hits, then the next throw move. A move with loopMax
        // repeats: loopBase + victim percent / loopPerPercent times (max loopMax); mash = each Attack
        // press adds one.
        public List<HoldKey> hold = new List<HoldKey>();
        public List<ThrowHit> hits = new List<ThrowHit>();
        public string then;
        // a fully charged move carries on into this one instead of `then` (Cartman's tantrum: thrown down flailing)
        public string thenFull;
        // throws his hat (Pops' top hat): can't be used while it's off his head (flying, or lying somewhere)
        public bool hatThrow;
        public bool punch;     // a punch: Darwin's gauntlets power it up and it wears them down (GauntletSpec)
        public string gauntlet; // "right" / "left": at this move's gauntlet event that hand gets its gauntlet (GauntletSpec)
        public bool stopOnHit; // a lunge that stops at whoever it hits or is shielded by (Combat.StopAt: Naruto's Rasengan dash)
        public int loopBase, loopMax;
        public double loopPerPercent;
        public bool mash;
        public string victimPose; // how the held victim is shown ("lieBack": pinned on their back)
        public bool victimChest;  // ...with the front of their body square to whoever holds them, for one who doesn't stand upright (ModelProfile.chest: Finn)
        public bool standBeside;  // view: a victim lying in front isn't knelt on, he stands beside them (Sassy peeing on them)
        public IcePathSpec icePath;
        public ThrustSpec thrust;
        public BeamSpec beam;
        public int craft;          // >0: the Lego man's crafting, held this many frames builds his next gear (let go: cancelled)
        public TetherSpec tether;  // grappling hook (the Lego man's up special once he has it)
        public double pullSpeed, pullStop; // pulled to the fighter his hook hit (Perry's flying kick): speed, and how close it stops
        public int reel;           // the victim is reeled in from where the grab caught them over this many frames (Master Chief's Grappleshot; Sassy pulling them into his hands)
        public string oneOut;      // a projectile only one of which can be out at a time (Perry's hat): can't use the move while it is
        public int spinFrom, spinTo; public double spinTurns; // view only: the model turns spinTurns times in the screen plane (Perry's cartwheel)
        public int faceFrom = -1, faceTo;  // view only: the fighter turns to face the camera between these frames (Freddy's down smash)
        public int readyFrom = -1, readyTo; // view only: blue ability glints at his hands between these frames as he brings a weapon up (Donny's sniper, until it's aimed)
        public CmdGrabSpec cmdGrab;        // a special with grab boxes (Freddy's lunge): grabs like a grab, or straight into a throw move
        public bool mimic;                 // side special: replays the last attack that hit him (the crewmate); nothing kept: no move
        public string mimicGrab;           // ...a kept throw: this command grab of his catches them first (its scare: "copied")
        public bool groundOnly;            // only from the ground (the crewmate's vent)
        public string airMove;             // in the air the special is this move instead (Ralph shoving his kart off ahead of him)
        public bool faceAway;              // he turns his back on the way it's pressed (Maverick's Backblast)
        public int jumpFrom;               // a ground attack he can jump out of from this frame on (Maverick's Runway)
        public GustSpec gust;              // wind straight down under him (Maverick's Downdraft)
        public string lockItem;            // nothing while his item of this kind is out on the stage, lying or flying (Ralph's kart)
        public List<ViewBone> viewBones = new List<ViewBone>(); // view: bones the move turns / stretches (the crewmate's lid and tongue)
        public SwingSpec swing;                 // view: how its clip plays (ease in / out, wind-up, hold, follow-through, smoothing)
        public List<ReachSpec> reach = new List<ReachSpec>(); // view: hands / feet moved and the limb bent to reach (IK)
        public string detonate2; // ...or this one (Kaiser's charge once it's stuck on someone)
        public string detonate, detonateMove; // pressing the special again while this projectile of his is out sets it off (Freddy's box), playing detonateMove
        public int balloonCount;           // Freddy's balloons (up special): poppable one by one, each pop slows the rise, none left: he falls
        public double balloonY, balloonR;  // ...where they float (above his feet) and how big a target they make
        public BoomSpec boom;              // blows up on contact (Po's firework chair)
        public int stamina = -1;           // stamina this special costs (Po; -1 = his usual cost)
        public int holdFrom, holdTo, holdMax; // held special: from holdTo it goes back to holdFrom while the button's held, holdMax frames at most (WALL-E's extinguisher spray)
        public int blowFrom = -1, blowTo;  // ...and blows other people's projectiles along: within blowR of (blowX, blowY), vx += blowPush (forward)
        public double blowX, blowY, blowR, blowPush;
        public double landBounce;          // an aerial that lands bounces back up at this speed instead of landing (WALL-E's divebomb)
        public bool weights;               // Rock Lee's weight drop: only while his weights are on and off cooldown
        public int gateHold = -1;          // Rock Lee's gates: held, the move stays on this frame opening gates (CharacterDef.gates)
        public double buff;                // >0: damage x this while the fighter has gloveBuff (Donny's glove attacks after his joint)
        public UsesSpec uses;              // only so many in a row, then a wait (Brotato's mini turret)
        public int cooldown;               // frames before it can be used again (Donny's four-wheeler); meanwhile cooldownElse comes out
        public string cooldownElse;
        public JumpOffSpec jumpOff;        // ridden (Donny's four-wheeler): jump off and the vehicle carries on without him
        public string dropProj;            // during the move, Attack with up (an up smash) drops this projectile once (Donny's grenade)
        public double dropX, dropY;
        public double jetCost;             // jetpack fuel this move burns (Buzz)
        public string jetOut;              // ...played instead when there isn't enough (null: the move doesn't come out)
        public double hurtScale = 1;       // hurtboxes shrunk to this share of their height and size (Beast Boy's mouse)
        public int hurtFrom, hurtTo;       // ...between these frames
        public List<Hurtbox> body;         // hurtboxes of a body of its own instead of his (Beast Boy's animals: the gorilla, the elephant)
        public int bodyFrom, bodyTo;       // ...between these frames (offsets from the feet, x toward the way he faces)
        public SuckSpec suck;              // pulls opponents and items in (WALL-E's compactor)
        public ParrySpec parry;            // catches and turns back projectiles and thrown items (Aang's Water Parry)
        public ReflectSpec reflect;        // turns back projectiles in front of him, faster (Luxo Jr.'s Reflector Flash)
        public int aimFrom = -1, aimTo;    // the stick aims his next aimProj between these frames, a glow showing where (Luxo's Bulb Shot)
        public bool victimHide;            // presentation: the held victim isn't drawn (inside WALL-E's compactor)
        public int victimHideFrom, victimHideTo = int.MaxValue; // ...only between these frames ([from, to]: swallowed by Crazy Dave's chomper)
        public bool holdBeam, victimBubble; // presentation: a beam from his gun to the held victim, a bubble round them (Rick's gravity ray)
        public int drinkFrom = -1, drinkTo = -1; // Jonesy's chug jug: each frame in here he drinks (CharacterDef.jug), healing; an empty jug ends it
        public int pressCancel = -1;      // from this frame any new button press drops him out of the move into a free fall (Jonesy's glider)
        public double propSpin;           // presentation: the move's prop spins this many degrees a frame about its own long axis (the twirled pickaxe)
        public int frostFrom = -1, frostTo = -1; // presentation: the held victim frosts over, icy blue, from..to (Frozone's forward throw)
        public List<string> meshOff, meshOn; public int meshFrom = -1, meshTo; // presentation: these model meshes hidden / shown
                                           // over those frames (Iron Man's left gauntlet opening on Tony's own hand: his back throw)
        public int neckFrom = -1, neckTo;  // presentation: the head pops up out of the body (WALL-E's neck)...
        public double neckUp;              // ...this share of his height at full stretch
        public int? landingLag, ledgeGrabFrom, armorFrom, armorTo;
        public double armorMax;            // ...>0: only against a hit of up to this much (Scourge planting his anchor)
        public double? traction, airDrift;
        public bool slide, crouch, turn, oncePerAir, helpless, useCounterDamage;
        public int flipFrom, flipTo; public double flipTurns; // view only: the whole body somersaults (MoveDef viewFlip: Koko's break's backflip; + is backwards)
        public bool breaksGrab; // an amplified special that can be set off while held (Meter.cs: Darwin's Total Recall breaks the grab)
        public CounterSpec counter;
        public AssistSpec duo;            // M&M's: what the partner adds to this move when it can (SimWorld duo, Duo.cs)
        public ThrowSpec throwData;
        public int pummelFrame = -1;
        public double pummelDmg;
        public int steerFrom = -1, steerTo;
        public double steerSpeed, steerBase, steerAccel = 0.12;

        public string onHit;               // a melee hit with this move goes straight into this one (the cheetah's pounce -> claw combo)
        public int maxOut = 1;             // ...with oneOut: how many of that projectile can be out at once (Club Penguin's snowballs: two)
        public CarrySpec carry;            // a throw move that carries the victim around (Beast Boy's gorilla)
        public double battery = -1;        // battery this move uses (Baymax; -1 = his usual cost)
        // Baymax's recharge: each frame from..to he gets `rate` battery back, healing as it charges (below); started with a
        // flat battery it's his medical scan. (Its holdLoop keeps going while held, until he's full, or for as long as he
        // holds it while scanning; `heal`: a scan's % a frame when healLow / healHigh aren't given.)
        public int rechargeFrom = -1, rechargeTo;
        public double rechargeRate, rechargeHeal;
        // ...and it heals him while it charges, healLow a second if he started it flat, healHigh from healHighFrom of his
        // battery up, in between in proportion (Actions: set as it starts)
        public double rechargeHealLow, rechargeHealHigh, rechargeHealHighFrom = 0.8;
        // Waits on waitFrame while its projectile waitProj of his is out (Baymax's rocket fist: he steers it);
        // pressing the special again calls it back. Once it's back (caught) the move carries on.
        public string waitProj;
        public int waitFrame = -1;
        public bool needsBattery;          // can't be used on a flat battery (Baymax's armour up)
        public int reloadFrom = -1, reloadTo; // Jack's reload: from..to (with a holdLoop), held on the ground long enough refills his pistol (CharacterDef.pistol)
        public int tokenCycle = -1;        // Mr. Monopoly's token pick: held, the move waits on this frame, a new token every tokens.every frames;
                                           // let go, he keeps the one showing in his hand (CharacterDef.tokens)
        public bool chance;                // Mr. Monopoly's Chance card: only once he has hit someone since the last one (CharacterDef.chance)
        public bool freeHands;             // view: the always-held item (his cane) is put away for this move
        // view: the always-held item goes on his back (the model profile's "stow": Aang's staff) between these frames, back
        // in his hand after (null: never)
        public int[] stow;
        public bool propUnfoldLong;        // view: ...along the hand's grip (y: Kaiser's collapsible baton) instead of its span (x)
        public int propUnfold;             // view: the prop opens out over this many frames from propFrom (Aang's glider)
        public int propInflate;            // view: its balloons blow up over this many frames, rising from his hand to the end of their strings (Freddy's)
        public bool propReplacesHeld;      // view: while the prop is out, the always-held item isn't (the staff IS the glider)
        // The Knight (CharacterDef.soul): a Nail move's hits give him SOUL; a spell costs soulCost of it (paid on frame
        // soulAt), and short of it soulElse comes out instead (none: the move doesn't). holdInto: still holding the special
        // on that frame, it turns into that move (his neutral special into the Dream Nail). focus: from..to his SOUL drains
        // into him (one spell's worth), healing focusHeal % at `to` (his Focus; its holdLoop goes again while it's held
        // and there's SOUL). onShield: onHit fires on a shield hit too (his pogo bounces off anything).
        public bool nail, spell, onShield;
        public double soulCost;
        public int soulAt = 1;
        public string soulElse;
        public int holdIntoFrame = -1;
        public string holdIntoMove;
        public int focusFrom = -1, focusTo;
        public double focusHeal;
        // Wreck-It Ralph's Sugar Rush: from crashFrom to crashTo, running into a wall (or off the edge of the floor) turns the
        // move into crashMove (the kart bursts). morphSync (view): the move's morph plays its clip on the move's own frames.
        public string crashMove, crashEdge; // crashEdge: off the edge it's this move instead (the kart rolls off on its own)
        public int crashFrom, crashTo;
        public bool morphSync;
        public bool steerFace;             // steer: the stick picks the way he goes (neutral: on the way he faces), and he turns to face
                                           // the way he's moving (Baymax's flight)
        // Jake's hoverboard: pressing the special again between pressIntoFrom and pressIntoTo turns the move into pressIntoMove
        // (jumping off into a kick). landKeep: landing doesn't end it (he rides on along the floor). paintCycle: his spray can's
        // colour moves on every paint.every frames for as long as the move runs (held).
        public int pressIntoFrom = -1, pressIntoTo;
        public string pressIntoMove;
        public bool landKeep, paintCycle;
        // Bill: shotProof: frames other people's projectiles pass through him (Edge-On: he's a thin line); express: his
        // Nightmare Express flight; grow / tint (view only): drawn bigger / tinted (Seeing Red)
        public int[] shotProof;
        public ExpressSpec express;
        public GrowSpec grow;
        public TintSpec tint;

        public bool HasCharge => chargeFrame >= 0;
        // A smash attack (forward / up / down smash with a charge): held Mech.SMASH_EXTRA_HOLD frames past its full charge.
        public bool IsSmash => HasCharge && (BaseId == "fsmash" || BaseId == "usmash" || BaseId == "dsmash");

        // The plain move this is his other set's version of ("fsmashH": Koko's Hand Stance; "fsmashG1", "fsmashG2": Darwin in one gauntlet or two;
        // "fsmashJ1".."J3": Jackpot with an umbrella, a bin lid, a rubbish bag).
        public string BaseId => Plain(id);
        public static string Plain(string id) => id == null ? null : id.EndsWith("G1") || id.EndsWith("G2") || SimWorld.JunkMove(id) ? id.Substring(0, id.Length - 2) : id.EndsWith("H") ? id.Substring(0, id.Length - 1) : id;
        // How long it can be held (frames).
        public int ChargeLimit => IsSmash ? chargeMax + Mech.SMASH_EXTRA_HOLD : chargeMax;
        // The charge frames its damage, projectiles and speed-ups are worked out from: held frames as they are up to
        // chargeMax; past that (a smash's longer hold) only enough more that the full hold is SMASH_CHARGE_EXTRA (9%)
        // stronger than the old full charge.
        public double EffCharge(int frames)
        {
            if (!IsSmash || frames <= chargeMax || chargeMax <= 0) return frames;
            double d = chargeDmg > 0 ? chargeDmg : 0.4, full = 1 + d * chargeMax / 60.0;
            double extraFrames = Mech.SMASH_CHARGE_EXTRA * full * 60 / d; // effective frames that add 9% of the old full charge
            double k = Math.Min(1, (frames - chargeMax) / (double)Math.Max(1, ChargeLimit - chargeMax));
            return chargeMax + extraFrames * k;
        }
        // 0..1 through the whole hold.
        public double ChargeFraction(int frames) => ChargeLimit > 0 ? Math.Min(1, frames / (double)ChargeLimit) : 0;

        // This move done by a body k times the size (the crewmate replaying another fighter's move): its
        // hitboxes, where it fires and builds from, where it holds a victim and lets go of them, its
        // balloons and how close a pull stops all scale; speeds, timings and damage stay as they are.
        public MoveDef Scaled(double k)
        {
            var m = (MoveDef)MemberwiseClone();
            m.hitboxes = hitboxes.ConvertAll(h => h.Scaled(k));
            m.events = events.ConvertAll(e =>
            {
                var c = e.Clone();
                if (c.x.HasValue) c.x = c.x.Value * k;
                if (c.y.HasValue) c.y = c.y.Value * k;
                c.rx *= k;
                c.ry *= k;
                return c;
            });
            m.hold = hold.ConvertAll(h => new HoldKey { f = h.f, x = h.x * k, y = h.y * k, vh = h.vh, stay = h.stay, under = h.under });
            if (throwData != null)
            {
                var t = throwData.Clone();
                if (t.releaseX.HasValue) t.releaseX = t.releaseX.Value * k;
                if (t.releaseY.HasValue) t.releaseY = t.releaseY.Value * k;
                m.throwData = t;
            }
            if (cmdGrab != null && cmdGrab.hit != null)
                m.cmdGrab = new CmdGrabSpec { scare = cmdGrab.scare, pct = cmdGrab.pct, pctBoosted = cmdGrab.pctBoosted, boostAt = cmdGrab.boostAt, hit = cmdGrab.hit.Scaled(k), air = cmdGrab.air, leave = cmdGrab.leave };
            if (suck != null) m.suck = new SuckSpec { from = suck.from, to = suck.to, range = suck.range * k, speed = suck.speed, metal = suck.metal, push = suck.push };
            if (parry != null) m.parry = parry.Scaled(k);
            m.balloonY *= k;
            m.balloonR *= k;
            m.pullStop *= k;
            return m;
        }

        static int[] Pair(object o, string key)
        {
            var a = Json.Arr(o, key);
            return a == null ? null : new[] { (int)(double)a[0], (int)(double)a[1] };
        }

        static int? IntOpt(object o, string key)
        {
            var v = Json.NumOpt(o, key);
            return v.HasValue ? (int)v.Value : (int?)null;
        }

        public static MoveDef From(string id, object o)
        {
            var m = new MoveDef
            {
                id = id,
                kind = Json.Str(o, "kind"),
                anim = Json.Str(o, "anim"),
                animThen = Json.Obj(o, "animThen") is object at ? Json.Str(at, "anim") : null,
                animThenFrom = Json.Obj(o, "animThen") is object at2 ? Json.Int(at2, "from") : -1,
                next = Json.Str(o, "next"),
                nextHold = Json.Str(o, "nextHold"),
                landMove = Json.Str(o, "landMove"),
                swapIfItem = Json.Str(o, "swapIfItem"),
                swapTo = Json.Str(o, "swapTo"),
                prop = Json.Str(o, "prop"),
                propBone = Json.Str(o, "propBone"),
                prop2 = Json.Str(o, "prop2"), prop2From = Json.Int(o, "prop2From"),
                propBone2 = Json.Str(o, "propBone2"),
                then = Json.Str(o, "then"),
                thenFull = Json.Str(o, "thenFull"),
                mash = Json.Bool(o, "mash"),
                victimPose = Json.Str(o, "victimPose"), victimChest = Json.Bool(o, "victimChest"), standBeside = Json.Bool(o, "standBeside"),
                propUntil = Json.Int(o, "propUntil", -1),
                propChoice = Json.Arr(o, "propChoice")?.ConvertAll(x => (string)x),
                propFrom = Json.Int(o, "propFrom", 0),
                morph = Json.Str(o, "morph"),
                tool = Json.Str(o, "tool"),
                animAt = Json.Int(o, "animAt", -1),
                hideBone = Json.Obj(o, "hide") is object hd ? Json.Str(hd, "bone") : null,
                hideFrom = Json.Obj(o, "hide") is object hf ? Json.Int(hf, "from") : 0,
                hideUntil = Json.Obj(o, "hide") is object hu ? Json.Int(hu, "until", -1) : -1,
                propClip = Json.Str(o, "propClip"),
                propGrow = Json.Num(o, "propGrow"),
                total = Json.Int(o, "total"),
                window = Pair(o, "window"),
                hover = Pair(o, "hover"),
                autoCancel = Pair(o, "autoCancel"),
                intangible = Pair(o, "intangible"), guard = Pair(o, "guard"),
                hidden = Pair(o, "hidden"),
                bodyHidden = Pair(o, "bodyHidden"),
                landingLag = IntOpt(o, "landingLag"),
                ledgeGrabFrom = IntOpt(o, "ledgeGrabFrom"),
                traction = Json.NumOpt(o, "traction"),
                airDrift = Json.NumOpt(o, "airDrift"),
                slide = Json.Bool(o, "slide"),
                crouch = Json.Bool(o, "crouch"),
                turn = Json.Bool(o, "turn"),
                oncePerAir = Json.Bool(o, "oncePerAir"),
                helpless = Json.Bool(o, "helpless"),
                useCounterDamage = Json.Bool(o, "useCounterDamage"),
                breaksGrab = Json.Bool(o, "breaksGrab"),
            };
            var hbs = Json.Arr(o, "hitboxes");
            if (hbs != null) foreach (var h in hbs) m.hitboxes.Add(HitboxDef.From(h));
            var evs = Json.Arr(o, "events");
            if (evs != null) foreach (var e in evs) m.events.Add(MoveEvent.From(e));
            var ch = Json.Obj(o, "charge");
            var cry = Json.Obj(o, "crystal");
            if (cry != null) m.crystal = new CrystalCost { cost = Json.Num(cry, "cost"), most = Json.Num(cry, "most"), add = Json.Num(cry, "add"), least = Json.Num(cry, "least"), charge = Json.Bool(cry, "charge") };
            if (ch != null) { m.chargeFrame = Json.Int(ch, "frame"); m.chargeMax = Json.Int(ch, "max"); m.chargeDmg = Json.Num(ch, "dmg", 0.4); }
            var sw = Json.Obj(o, "swaps");
            if (sw != null) { m.swaps = new Dictionary<string, string>(); foreach (var kv in sw) m.swaps[kv.Key] = (string)kv.Value; }
            var swim = Json.Obj(o, "swim");
            if (swim != null) { m.swimFrom = Json.Int(swim, "from"); m.swimTo = Json.Int(swim, "to"); m.swimSpeed = Json.Num(swim, "speed"); m.swimAccel = Json.Num(swim, "accel", 0.2); m.swimLevel = Json.Bool(swim, "level"); }
            var ip = Json.Obj(o, "icePath");
            if (ip != null)
                m.icePath = new IcePathSpec
                {
                    from = Json.Int(ip, "from"), to = Json.Int(ip, "to"), speed = Json.Num(ip, "speed"), climb = Json.Num(ip, "climb"), accel = Json.Num(ip, "accel", 0.3),
                    step = Json.Num(ip, "step", 4), maxW = Json.Num(ip, "maxW", 28), pad = Json.Num(ip, "pad", 5),
                    life = Json.Int(ip, "life", 240), melt = Json.Int(ip, "melt", 120), drip = Json.Int(ip, "drip", 24), icicle = Json.Str(ip, "icicle"),
                    icicleEvery = Json.Num(ip, "icicleEvery", 30),
                };
            m.craft = Json.Int(o, "craft");
            var pl = Json.Obj(o, "pull");
            if (pl != null) { m.pullSpeed = Json.Num(pl, "speed"); m.pullStop = Json.Num(pl, "stop"); }
            m.oneOut = Json.Str(o, "oneOut");
            m.reel = Json.Int(o, "reel");
            m.maxOut = Json.Int(o, "maxOut", 1);
            var vr = Json.Obj(o, "viewRoll");
            if (vr != null) { m.rollFrom = Json.Int(vr, "from"); m.rollTo = Json.Int(vr, "to"); m.rollTurns = Json.Num(vr, "turns"); }
            var vfl = Json.Obj(o, "viewFlip");
            if (vfl != null) { m.flipFrom = Json.Int(vfl, "from"); m.flipTo = Json.Int(vfl, "to"); m.flipTurns = Json.Num(vfl, "turns"); }
            var vf = Json.Obj(o, "viewFace");
            if (vf != null) { m.faceFrom = Json.Int(vf, "from"); m.faceTo = Json.Int(vf, "to"); }
            var rd = Json.Obj(o, "ready");
            if (rd != null) { m.readyFrom = Json.Int(rd, "from"); m.readyTo = Json.Int(rd, "to"); }
            m.mimic = Json.Bool(o, "mimic");
            m.mimicGrab = Json.Str(o, "mimicGrab");
            m.groundOnly = Json.Bool(o, "groundOnly");
            m.airMove = Json.Str(o, "airMove");
            m.faceAway = Json.Bool(o, "faceAway");
            m.jumpFrom = Json.Int(o, "jumpFrom");
            m.gust = GustSpec.From(Json.Obj(o, "gust"));
            m.lockItem = Json.Str(o, "lockItem");
            foreach (var vb in Json.Arr(o, "viewBones") ?? new List<object>())
                m.viewBones.Add(new ViewBone
                {
                    bone = Json.Str(vb, "bone"), from = Json.Int(vb, "from"), to = Json.Int(vb, "to"), turn = Json.Num(vb, "turn"), stretch = Json.Num(vb, "stretch"),
                    ease = Json.Int(vb, "ease", 4), axis = Json.Str(vb, "axis") ?? "x", keep = Json.Bool(vb, "keep"), spin = Json.Bool(vb, "spin"), spring = Json.Bool(vb, "spring"),
                    move = Json.Arr(vb, "move")?.ConvertAll(x => (double)x).ToArray(), fist = Json.Str(vb, "fist"),
                    add = Json.Bool(vb, "add"), rot = Json.Arr(vb, "rot")?.ConvertAll(x => (double)x).ToArray(),
                });
            if (Json.Obj(o, "swing") is object swg)
                m.swing = new SwingSpec
                {
                    blendIn = Json.Int(swg, "blendIn", -1), blendOut = Json.Int(swg, "blendOut", -1), hold = Json.Int(swg, "hold"),
                    windup = Json.Num(swg, "windup", 1), follow = Json.Num(swg, "follow", 1), smooth = Json.Num(swg, "smooth"),
                };
            foreach (var rch in Json.Arr(o, "reach") ?? new List<object>())
            {
                var rs = new ReachSpec
                {
                    limb = Json.Str(rch, "limb") ?? "arm.r", ahead = Json.Num(rch, "ahead"), up = Json.Num(rch, "up"), side = Json.Num(rch, "side"), outward = Json.Num(rch, "outward"),
                    from = Json.Int(rch, "from"), to = Json.Int(rch, "to"), ease = Json.Int(rch, "ease", 4),
                };
                if (Json.Arr(rch, "outKeys") is List<object> ok)
                {
                    rs.outKeys = new List<double[]>();
                    foreach (var kv in ok)
                        if (kv is List<object> pr && pr.Count >= 2 && pr[0] is double kf && pr[1] is double kvv) rs.outKeys.Add(new[] { kf, kvv });
                    rs.outKeys.Sort((x, y) => x[0].CompareTo(y[0]));
                    if (rs.outKeys.Count > 0) { rs.from = (int)Math.Floor(rs.outKeys[0][0]); rs.to = (int)Math.Ceiling(rs.outKeys[rs.outKeys.Count - 1][0]); }
                }
                m.reach.Add(rs);
            }
            var cg = Json.Obj(o, "commandGrab");
            if (cg != null)
                m.cmdGrab = new CmdGrabSpec
                {
                    scare = Json.Str(cg, "scare"), pct = Json.Num(cg, "pct"), pctBoosted = Json.Num(cg, "pctBoosted"), boostAt = Json.Num(cg, "boostAt"),
                    hit = Json.Obj(cg, "hit") is object cgh ? HitboxDef.From(cgh) : null, air = Json.Bool(cg, "air"), leave = Json.Bool(cg, "leave"),
                };
            var dt = Json.Obj(o, "detonate");
            if (dt != null) { m.detonate = Json.Str(dt, "proj"); m.detonate2 = Json.Str(dt, "proj2"); m.detonateMove = Json.Str(dt, "move"); }
            var bl = Json.Obj(o, "balloons");
            if (bl != null) { m.balloonCount = Json.Int(bl, "count"); m.balloonY = Json.Num(bl, "y"); m.balloonR = Json.Num(bl, "r"); }
            var bo = Json.Obj(o, "boom");
            if (bo != null) m.boom = new BoomSpec { proj = Json.Str(bo, "proj"), from = Json.Int(bo, "from"), to = Json.Int(bo, "to") };
            m.stamina = Json.Int(o, "stamina", -1);
            m.buff = Json.Num(o, "buff");
            m.landBounce = Json.Num(o, "landBounce");
            m.weights = Json.Bool(o, "weights");
            m.gateHold = Json.Int(o, "gateHold", -1);
            var lp = Json.Obj(o, "holdLoop");
            if (lp != null) { m.holdFrom = Json.Int(lp, "from"); m.holdTo = Json.Int(lp, "to"); m.holdMax = Json.Int(lp, "max", 120); }
            var bw = Json.Obj(o, "blow");
            if (bw != null)
            {
                m.blowFrom = Json.Int(bw, "from"); m.blowTo = Json.Int(bw, "to"); m.blowX = Json.Num(bw, "x"); m.blowY = Json.Num(bw, "y");
                m.blowR = Json.Num(bw, "r"); m.blowPush = Json.Num(bw, "push");
            }
            var us0 = Json.Obj(o, "uses");
            if (us0 != null) m.uses = new UsesSpec { max = Json.Int(us0, "max", 3), refill = Json.Int(us0, "refill", 1800), one = Json.Str(us0, "one") };
            var cdn = Json.Obj(o, "cooldown");
            if (cdn != null) { m.cooldown = Json.Int(cdn, "frames"); m.cooldownElse = Json.Str(cdn, "else"); }
            var jo = Json.Obj(o, "jumpOff");
            if (jo != null)
                m.jumpOff = new JumpOffSpec { from = Json.Int(jo, "from"), auto = Json.Int(jo, "auto"), proj = Json.Str(jo, "proj"), x = Json.Num(jo, "x"), y = Json.Num(jo, "y"), vy = Json.Num(jo, "vy") };
            var dr = Json.Obj(o, "drop");
            if (dr != null) { m.dropProj = Json.Str(dr, "proj"); m.dropX = Json.Num(dr, "x"); m.dropY = Json.Num(dr, "y"); }
            var jt = Json.Obj(o, "jet");
            if (jt != null) { m.jetCost = Json.Num(jt, "cost"); m.jetOut = Json.Str(jt, "out"); }
            var sk = Json.Obj(o, "suck");
            if (sk != null) m.suck = new SuckSpec { from = Json.Int(sk, "from"), to = Json.Int(sk, "to"), range = Json.Num(sk, "range"), speed = Json.Num(sk, "speed"), metal = Json.Bool(sk, "metal"), push = Json.Bool(sk, "push") };
            var rf = Json.Obj(o, "reflect");
            if (rf != null)
                m.reflect = new ReflectSpec { from = Json.Int(rf, "from"), to = Json.Int(rf, "to"), x = Json.Num(rf, "x"), y = Json.Num(rf, "y"),
                                              r = Json.Num(rf, "r", 20), speed = Json.Num(rf, "speed", 1.5), dmg = Json.Num(rf, "dmg", 1.5),
                                              fling = Json.Bool(rf, "fling") };
            var am = Json.Arr(o, "aim");
            if (am != null && am.Count == 2) { m.aimFrom = (int)(double)am[0]; m.aimTo = (int)(double)am[1]; }
            var pa = Json.Obj(o, "parry");
            if (pa != null)
                m.parry = new ParrySpec
                {
                    from = Json.Int(pa, "from"), to = Json.Int(pa, "to"), hold = Json.Int(pa, "hold", 14), max = Json.Int(pa, "max", 2), cooldown = Json.Int(pa, "cooldown", 45),
                    r = Json.Num(pa, "r", 28), orbit = Json.Num(pa, "orbit", 18), speed = Json.Num(pa, "speed", 1.25), minSpeed = Json.Num(pa, "minSpeed", 5),
                    release = Json.Int(pa, "release"), miss = Json.Str(pa, "miss"),
                };
            var pblob = pa != null ? Json.Obj(pa, "blob") : null;
            if (pblob != null)
            {
                var path = Json.Arr(pblob, "path");
                int n = path.Count;
                m.parry.blobR = Json.Num(pblob, "r", 9);
                m.parry.blobF = new double[n]; m.parry.blobX = new double[n]; m.parry.blobY = new double[n];
                for (int i = 0; i < n; i++)
                {
                    var key = (System.Collections.Generic.List<object>)path[i];
                    m.parry.blobF[i] = System.Convert.ToDouble(key[0]); m.parry.blobX[i] = System.Convert.ToDouble(key[1]); m.parry.blobY[i] = System.Convert.ToDouble(key[2]);
                    if (key.Count > 3)
                    {
                        if (m.parry.blobRk == null) m.parry.blobRk = new double[n];
                        m.parry.blobRk[i] = System.Convert.ToDouble(key[3]);
                    }
                }
                if (m.parry.blobRk != null) // (keys without a size: the blob's own)
                    for (int i = 0; i < n; i++)
                        if (((System.Collections.Generic.List<object>)path[i]).Count <= 3) m.parry.blobRk[i] = m.parry.blobR;
            }
            m.onHit = Json.Str(o, "onHit");
            m.battery = Json.Num(o, "battery", -1);
            m.needsBattery = Json.Bool(o, "needsBattery");
            m.tokenCycle = Json.Int(o, "tokenCycle", -1);
            m.chance = Json.Bool(o, "chance");
            m.freeHands = Json.Bool(o, "freeHands");
            var stw = Json.Arr(o, "stow");
            if (stw != null && stw.Count == 2) m.stow = new[] { (int)(double)stw[0], (int)(double)stw[1] };
            m.propUnfold = Json.Int(o, "propUnfold");
            m.propUnfoldLong = Json.Bool(o, "propUnfoldLong");
            m.propReplacesHeld = Json.Bool(o, "propReplacesHeld");
            var rl = Json.Arr(o, "reload");
            if (rl != null && rl.Count == 2) { m.reloadFrom = (int)System.Convert.ToDouble(rl[0]); m.reloadTo = (int)System.Convert.ToDouble(rl[1]); }
            var rc = Json.Obj(o, "recharge");
            if (rc != null)
            {
                m.rechargeFrom = Json.Int(rc, "from"); m.rechargeTo = Json.Int(rc, "to"); m.rechargeRate = Json.Num(rc, "rate"); m.rechargeHeal = Json.Num(rc, "heal");
                m.rechargeHealLow = Json.Num(rc, "healLow"); m.rechargeHealHigh = Json.Num(rc, "healHigh"); m.rechargeHealHighFrom = Json.Num(rc, "healHighFrom", 0.8);
            }
            var wt0 = Json.Obj(o, "wait");
            if (wt0 != null) { m.waitProj = Json.Str(wt0, "proj"); m.waitFrame = Json.Int(wt0, "frame"); }
            var ca = Json.Obj(o, "carry");
            if (ca != null)
                m.carry = new CarrySpec
                {
                    from = Json.Int(ca, "from", 8), max = Json.Int(ca, "max", 120), speed = Json.Num(ca, "speed", 1), accel = Json.Num(ca, "accel", 0.15),
                    jump = Json.Num(ca, "jump"), forward = Json.Str(ca, "forward"), back = Json.Str(ca, "back"), up = Json.Str(ca, "up"), down = Json.Str(ca, "down"),
                };
            var vhd = Json.Arr(o, "victimHide");
            if (vhd != null && vhd.Count == 2) { m.victimHide = true; m.victimHideFrom = (int)(double)vhd[0]; m.victimHideTo = (int)(double)vhd[1]; }
            else m.victimHide = Json.Bool(o, "victimHide");
            m.holdBeam = Json.Bool(o, "holdBeam");
            m.propInflate = Json.Int(o, "propInflate");
            m.victimBubble = Json.Bool(o, "victimBubble");
            var drk = Json.Arr(o, "drink");
            if (drk != null && drk.Count == 2) { m.drinkFrom = (int)(double)drk[0]; m.drinkTo = (int)(double)drk[1]; }
            m.pressCancel = Json.Int(o, "pressCancel", -1);
            m.hatThrow = Json.Bool(o, "hatThrow");
            m.punch = Json.Bool(o, "punch");
            m.gauntlet = Json.Str(o, "gauntlet");
            m.stopOnHit = Json.Bool(o, "stopOnHit");
            m.propSpin = Json.Num(o, "propSpin");
            var vfr = Json.Arr(o, "victimFrost");
            if (vfr != null && vfr.Count == 2) { m.frostFrom = (int)(double)vfr[0]; m.frostTo = (int)(double)vfr[1]; }
            var nk = Json.Obj(o, "viewNeck");
            if (nk != null) { m.neckFrom = Json.Int(nk, "from"); m.neckTo = Json.Int(nk, "to"); m.neckUp = Json.Num(nk, "up"); }
            var msw = Json.Obj(o, "meshSwap");
            if (msw != null)
            {
                m.meshOff = Json.Arr(msw, "off")?.ConvertAll(x => (string)x);
                m.meshOn = Json.Arr(msw, "on")?.ConvertAll(x => (string)x);
                m.meshFrom = Json.Int(msw, "from"); m.meshTo = Json.Int(msw, "to");
            }
            var hs = Json.Obj(o, "shrink");
            if (hs != null) { m.hurtScale = Json.Num(hs, "scale", 1); m.hurtFrom = Json.Int(hs, "from"); m.hurtTo = Json.Int(hs, "to"); }
            var hbx = Json.Obj(o, "hurt");
            if (hbx != null)
            {
                m.bodyFrom = Json.Int(hbx, "from");
                m.bodyTo = Json.Int(hbx, "to", 9999);
                m.body = new List<Hurtbox>();
                foreach (var h in Json.Arr(hbx, "boxes"))
                    m.body.Add(new Hurtbox { x1 = Json.Num(h, "x1"), y1 = Json.Num(h, "y1"), x2 = Json.Num(h, "x2"), y2 = Json.Num(h, "y2"), r = Json.Num(h, "r") });
            }
            var mws = Json.Arr(o, "morphs");
            if (mws != null)
            {
                m.morphs = new List<MorphWin>();
                foreach (var x in mws)
                    m.morphs.Add(new MorphWin
                    {
                        id = Json.Str(x, "id"), clip = Json.Str(x, "clip"), from = Json.Int(x, "from"), to = Json.Int(x, "to", 9999),
                        at = Json.Num(x, "at"), speed = Json.Num(x, "speed", 1), roll = Json.Num(x, "roll"), spin = Json.Num(x, "spin"), hold = Json.Bool(x, "hold"),
                        loop = Json.Bool(x, "loop"), hop = Json.Num(x, "hop"), hopTo = Json.Int(x, "hopTo"), scale = Json.Num(x, "scale", 1),
                        twitch = Json.Num(x, "twitch"),
                    });
            }
            var trv = Json.Obj(o, "travel");
            if (trv != null)
            {
                var cv = Json.Arr(trv, "curve");
                m.travel = new TravelSpec { dist = Json.Num(trv, "dist"), morph = Json.Int(trv, "morph"), curve = new double[cv != null ? cv.Count : 0] };
                for (int i = 0; i < m.travel.curve.Length; i++) m.travel.curve[i] = (double)cv[i];
            }
            m.edgeStop = Json.Bool(o, "edgeStop");
            m.propStayFrom = Json.Int(o, "propStayFrom", -1);
            var vs = Json.Obj(o, "viewSpin");
            if (vs != null) { m.spinFrom = Json.Int(vs, "from"); m.spinTo = Json.Int(vs, "to"); m.spinTurns = Json.Num(vs, "turns"); }
            var teth = Json.Obj(o, "tether");
            if (teth != null) m.tether = new TetherSpec { from = Json.Int(teth, "from"), range = Json.Num(teth, "range"), speed = Json.Num(teth, "speed"), fly = Json.Num(teth, "fly"), air = Json.Bool(teth, "air") };
            var bm = Json.Obj(o, "beam");
            if (bm != null) m.beam = new BeamSpec { from = Json.Int(bm, "from"), to = Json.Int(bm, "to"), w = Json.Num(bm, "w"), h = Json.Num(bm, "h"), vy = Json.Num(bm, "vy") };
            var thr = Json.Obj(o, "thrust");
            if (thr != null)
                m.thrust = new ThrustSpec { from = Json.Int(thr, "from"), to = Json.Int(thr, "to"), every = Json.Int(thr, "every", 4), fuel = Json.Int(thr, "fuel", 100), v0 = Json.Num(thr, "v0"), accel = Json.Num(thr, "accel"), vmax = Json.Num(thr, "vmax"), fx = Json.Str(thr, "fx"), holdUp = Json.Bool(thr, "holdUp"), auto = Json.Bool(thr, "auto") };
            var hold = Json.Arr(o, "hold");
            if (hold != null) foreach (var k in hold) m.hold.Add(new HoldKey { f = Json.Int(k, "f"), x = Json.Num(k, "x"), y = Json.Num(k, "y"), vh = Json.Num(k, "vh"), stay = Json.Bool(k, "stay"), under = Json.Bool(k, "under"), tilt = Json.Num(k, "tilt"), z = Json.Num(k, "z"), turned = Json.Bool(k, "turned"), neck = Json.Bool(k, "neck"), chest = Json.Bool(k, "chest") });
            var hits = Json.Arr(o, "hits");
            if (hits != null) foreach (var k in hits) m.hits.Add(new ThrowHit { f = Json.Int(k, "f"), dmg = Json.Num(k, "dmg") });
            var loop = Json.Obj(o, "loop");
            if (loop != null) { m.loopBase = Json.Int(loop, "base"); m.loopMax = Json.Int(loop, "max"); m.loopPerPercent = Json.Num(loop, "perPercent"); }
            var ar = Json.Obj(o, "armor");
            if (ar != null) { m.armorFrom = Json.Int(ar, "from"); m.armorTo = Json.Int(ar, "to"); m.armorMax = Json.Num(ar, "max"); }
            var du = Json.Obj(o, "duo");
            if (du != null)
                m.duo = new AssistSpec
                {
                    move = Json.Str(du, "move"), at = Json.Int(du, "at"), pummel = Json.Num(du, "pummel"),
                    kb = Json.Num(du, "kb", 1), dmg = Json.Num(du, "dmg"),
                };
            var co = Json.Obj(o, "counter");
            if (co != null)
                m.counter = new CounterSpec { from = Json.Int(co, "from"), to = Json.Int(co, "to"), move = Json.Str(co, "move"), grab = Json.Str(co, "grab"), mult = Json.Num(co, "mult"), min = Json.Num(co, "min"), hypno = Json.Int(co, "hypno"), meleeOnly = Json.Bool(co, "meleeOnly"), protect = Json.Bool(co, "protect") };
            var th = Json.Obj(o, "throw");
            if (th != null)
                m.throwData = new ThrowSpec
                {
                    frame = Json.Int(th, "frame"), dmg = Json.Num(th, "dmg"), angle = Json.Num(th, "angle"), bkb = Json.Num(th, "bkb"), kbg = Json.Num(th, "kbg"),
                    releaseX = Json.NumOpt(th, "releaseX"), releaseY = Json.NumOpt(th, "releaseY"), releaseStay = Json.Bool(th, "releaseStay"), releaseVh = Json.Num(th, "releaseVh"), chute = Json.Num(th, "chute"),
                    bury = Json.Obj(th, "bury") is object bu ? Json.Int(bu, "frames") : 0,
                    buryPerPercent = Json.Obj(th, "bury") is object bu2 ? Json.Num(bu2, "perPercent") : 0,
                    maskFrames = Json.Obj(th, "mask") is object mk ? Json.Int(mk, "frames") : 0,
                    maskDps = Json.Obj(th, "mask") is object mk2 ? Json.Num(mk2, "dps") : 0,
                    cage = Json.Int(th, "cage"),
                    killAt = Json.Num(th, "killAt"),
                    dmgPerPercent = Json.Num(th, "dmgPerPercent"),
                };
            var pm = Json.Obj(o, "pummel");
            if (pm != null) { m.pummelFrame = Json.Int(pm, "frame"); m.pummelDmg = Json.Num(pm, "dmg"); }
            var st = Json.Obj(o, "steer");
            if (st != null)
            {
                m.steerFrom = Json.Int(st, "from"); m.steerTo = Json.Int(st, "to"); m.steerSpeed = Json.Num(st, "speed");
                m.steerBase = Json.Num(st, "base"); m.steerAccel = Json.Num(st, "accel", 0.12); m.steerFace = Json.Bool(st, "face");
            }
            var wh = Json.Obj(o, "wheel");
            if (wh != null) { m.wheelFrame = Json.Int(wh, "frame"); m.wheelEmpty = Json.Str(wh, "empty"); m.wheelHold = Json.Int(wh, "hold", 0); }
            m.nail = Json.Bool(o, "nail");
            m.spell = Json.Bool(o, "spell");
            m.onShield = Json.Bool(o, "onShield");
            var sl = Json.Obj(o, "soul");
            if (sl != null) { m.soulCost = Json.Num(sl, "cost"); m.soulElse = Json.Str(sl, "else"); m.soulAt = Json.Int(sl, "at", 1); }
            var cr = Json.Obj(o, "crash");
            if (cr != null) { m.crashMove = Json.Str(cr, "move"); m.crashEdge = Json.Str(cr, "edge"); m.crashFrom = Json.Int(cr, "from"); m.crashTo = Json.Int(cr, "to", 9999); }
            m.morphSync = Json.Bool(o, "morphSync");
            var pi = Json.Obj(o, "pressInto");
            if (pi != null) { m.pressIntoFrom = Json.Int(pi, "from"); m.pressIntoTo = Json.Int(pi, "to", 9999); m.pressIntoMove = Json.Str(pi, "move"); }
            m.landKeep = Json.Bool(o, "landKeep");
            m.paintCycle = Json.Bool(o, "paintCycle");
            m.shotProof = Pair(o, "shotProof");
            var ex = Json.Obj(o, "express");
            if (ex != null) m.express = new ExpressSpec { from = Json.Int(ex, "from"), to = Json.Int(ex, "to"), turnFrom = Json.Int(ex, "turnFrom", -1), turnTo = Json.Int(ex, "turnTo", -1), speed = Json.Num(ex, "speed") };
            var gr = Json.Obj(o, "grow");
            if (gr != null) m.grow = new GrowSpec { from = Json.Int(gr, "from"), to = Json.Int(gr, "to"), ease = Json.Int(gr, "ease", 6), scale = Json.Num(gr, "scale", 1) };
            var tn = Json.Obj(o, "tint");
            if (tn != null) m.tint = new TintSpec { from = Json.Int(tn, "from"), to = Json.Int(tn, "to"), ease = Json.Int(tn, "ease", 6), color = (int)Json.Num(tn, "color") };
            var hi = Json.Obj(o, "holdInto");
            if (hi != null) { m.holdIntoFrame = Json.Int(hi, "frame"); m.holdIntoMove = Json.Str(hi, "move"); }
            var fc = Json.Obj(o, "focus");
            if (fc != null) { m.focusFrom = Json.Int(fc, "from"); m.focusTo = Json.Int(fc, "to"); m.focusHeal = Json.Num(fc, "heal"); }
            return m;
        }
    }

    // Brotato's mini turret: once it's landed it turns to the nearest opponent and fires `shots` in turn, the first `first`
    // frames after it's out, then every `every`, from (mx forward, my up).
    public class TurretSpec { public int first = 30, every = 45; public List<string> shots = new List<string>(); public double mx, my; }
    // A character's fuel for its `fuel` shots (Brotato's flamethrower): each shot uses `use` of it (1 full) and is that much shorter
    // as it runs low (down to `min`); it comes back `regen` a frame.
    public class FuelSpec { public double use = 0.02, regen = 0.004, min = 0.3; public string move; } // move: the one that stops when it runs dry
    // A move with a few uses (Brotato's mini turret): `max` in a row, then none until `refill` frames after the last; `one`: only
    // while none of this projectile of his is out.
    public class UsesSpec { public int max = 3, refill = 1800; public string one; }

    public class ProjectileDef
    {
        public string id;
        public double speed, gravity, r;
        public int life;
        public HitboxDef hitbox;
        public int color;
        public string visual;  // view only: "clone" = drawn as the owner running (Naruto's shadow clones), "beam" = a laser bolt
        public double visualY; // view only: offset from the hitbox centre to the drawn model's feet
        public bool smokeTrail; // view only: a thin, light smoke trail left hanging along its flight (Donny's sniper round)
        public string cloneMove; // view only, visual "clone": the clone plays this move of its maker's instead of running
        public int cloneStage;   // view only, visual "clone": that many endo parts off the clone (Iron Man's: 4 is Tony out of the suit)
        public int untilFrame;   // > 0: it stays where it was put beside its owner, and is gone (a poof) once he's out of the move that
                                 // made it or past this frame of it (the shadow clone forming Naruto's Rasengan with him)
        public double vy;      // initial upward speed (lobbed: Peter's beer mug)
        public bool noRecharge; // Rick's own gun shots don't refill his gun
        public double explode; // >0: explodes on contact (radius, presentation)
        public PuddleSpec puddle; // spills on the floor, leaving a puddle enemies slip on
        public string burst;   // when it hits someone or something, this projectile appears in its place (an explosion); "a,b": both
        public bool sticks;       // stops dead on the first floor, wall or platform it meets and stays there (Kaiser's breach charge)
        public string stickBurst; // ...but when it hits someone, this one instead (Master Chief's plasma grenade: stuck on them, its
                                  // latch riding them until its fuse sets off the blast; on the floor its own fuse does)
        public bool pierce;    // hits every opponent it touches once and keeps going (an explosion's blast)
        public string item;    // when it stops (lands, hits something, runs out) it lies there as this world item (the Lego arm)
        public int returnAt;   // >0: a boomerang (Perry's hat): from this age it flies back to its thrower at returnSpeed, who catches it
        public double returnSpeed;
        public int returnAfterHit; // >0 (with pierce and returnAt): once it hits someone it flies on this many frames past them, then turns back early, pulling them in on its way home (Echo's disc)
        // Scourge's anchor (Engine/Scourge.cs flies it): how far it carries before it drops, charged all the way (reach2); the age it
        // turns for home at; home off whoever it hits; how far under him it falls before the chain snaps tight, and how fast that drags him down
        public bool anchor, rebound;
        public double reach, reach2, taut, tautPull;
        public int homeAt;
        public bool rope;      // a rope is drawn from the thrower to it (Perry's grappling hook)
        public string pullMove; // when it hits someone, the thrower goes into this move, pulled to them (Perry's hook -> flying kick)
        public int hitFrames;  // >0: only hits during its first hitFrames frames, then it's just scenery (Mike Nolan's SLOW sign)
        public bool inert;     // never hits anyone (Freddy's box: just sits there until it opens)
        public bool sits;      // falls and comes to rest on the floor instead of breaking on it
        public bool fuse;      // goes off (its burst) when its life runs out
        public string sound;   // a sound that plays from when it appears until it's gone (the box's music)
        public double spawnY;  // as a burst: this far above where the thing that burst was (the Marionette springing out of his box)
        public BlockSpec block; // a `sits` projectile that lands turns into this solid block (WALL-E's trash cube)
        public bool round;     // x, y is where it touches the floor and it stands `r` up from there (Briggs's boulders and carts); it breaks on walls
        public bool rolls;     // a `sits` projectile that keeps going along the floor once it lands (Donny's four-wheeler)
        public int bounces;    // bounces this many times off the stage floor before it breaks (WALL-E's trash cube)
        public bool hitsAll;   // hits anyone, its thrower and his team too, from age armAt on (Donny's mines)
        public int armAt;
        // Thrown from a charged move: x (1 + powerPerSec x seconds held) damage, x (1 + speedPerSec x seconds) speed (a
        // packed snowball hits harder but flies slower); grow: its hitbox grows with the power too (bigger snowball).
        public double powerPerSec = 0.4, speedPerSec = 0.35;
        public bool grow;
        // runBack > 0: once it has bounced its `bounces` times it hops back along the floor to its thrower at this
        // speed, hitting for afterBounce x its damage, and is gone when it reaches him (Club Penguin's red puffle).
        public double runBack, afterBounce = 1;
        public int rehitEvery; // >0 (with pierce): it can hit the same fighter again this often (Jonesy's spike and zapper traps)
        public double shrink;  // >0: by the end of its life it's this fraction of its size and damage (Jonesy's melting snowball)
        public double pad;     // >0: a bounce pad: anyone (its owner too) who touches it is launched this fast along its normal
        public int trigger = -1, deployFor, rearm; // a trap that springs (Jonesy's spikes): an opponent close in front of it sets it off; trigger
                                                   // frames later it hits (only) for deployFor frames, then rearms after rearm more
        // Wreck-It Ralph's kart: a `sits` / `rolls` one slows by `friction` a frame once it's on the floor and, stopped, lies
        // there as its `item` (anyone can pick it up and throw it). Lying untouched itemLife frames it's gone; itemHp of
        // damage from hits, or being thrown itemThrows times, breaks it ("itemBreak").
        public double friction, itemHp;
        public int itemLife, itemThrows;
        public bool mine;      // an opponent touching it sets it off (its burst), once it's armed (Crazy Dave's potato mine)
        public int armAfter;   // ...it arms this many frames after it's out ("mineArmed"); until then nothing sets it off
        // A deployed explosive (the potato mine, Donny's mines and grenades, Jonesy's grenade): any projectile flying into it (a
        // thrown item too: Freddy's head) or a loose item falling onto it sets it off ("shotOff"). Every new explosive gets it.
        public bool detonates;
        public bool landBurst; // a `sits` projectile that bursts (and is gone) where it lands (Crazy Dave's squash)
        public double drift;   // let go of, it keeps this much of how fast its owner was moving (Maverick's bombs)
        public bool landedInert; // a `sits` one that has landed hits nobody (Master Chief's plasma grenade sticks to whoever it flies
                                 // into, its burst latched on them, not to whoever walks over it lying on the floor)
        // Baymax's rocket fist: while he holds the move that fired it (MoveDef.waitProj) the stick turns it, at most
        // `steer` degrees a frame; returnOnHit: hitting anyone or anything sends it back to him (returnSpeed) instead
        // of breaking it (it flies back through walls, and can't hit the same fighter twice).
        public double steer;
        public bool returnOnHit;
        // Caught and turned back by a parry (Aang's Water Parry: MoveDef.parry)? On unless "reflect": false; never for what's set
        // down, stuck, tethered, steered, a blast or a boomerang (Reflectable).
        public bool reflect = true;
        public bool hatBreaks;     // a hat item (CharacterDef.hatItem) that breaks on whoever it hits instead of dropping (Darwin's banana gun)
        public bool single;        // one of his at a time: a new one takes his old one (flying, or lying as its item) off (Luxo Jr.'s Pixar ball)
        public bool fuel;          // Club Penguin's flame breath: each one uses his flame fuel (EnchantSpec.flameUse), and reaches less as it runs low
                                   // (anyone else's: their CharacterDef.fuel, Brotato's flamethrower)
        public TurretSpec turret;  // a `sits` one that shoots once it's down (Brotato's mini turret): turret.shots in turn, every `every` frames
        public int brokenWait;     // broken (fragile), its owner can't use his `uses` moves for this many frames (Fighter.usesWait)
        public bool fragileOwn;    // its owner's attacks and shots break it too (the plank: he can set it off himself)
        public bool fragile;       // any opponent's hit (an attack's box, a shot of theirs) breaks it at once (its burst, if it has one: the plank)
        public double healOwner;   // flies back to its owner (returnAt) and heals him this much when it gets there (the turret's heal shot)
        public bool noSpawnInWall; // fired from inside a wall or the floor it bursts there at once (Aang's fire kick) instead of flying out of it
        public bool Reflectable => reflect && !pierce && !sits && !inert && !mine && !rope && !returnOnHit && steer <= 0 && latch == null && trigger < 0
                                   && pad <= 0 && returnAt <= 0 && dome <= 0 && !kickable;
        // Mr. Monopoly's tokens: a `sits` one that lands hops on again (vy hopVy, keeping its speed) `hops` times, then it's gone.
        public int hops;
        public double hopVy;
        // latch: it rides on the fighter it was burst off (Projectile.target): "head", "body" or "feet" (the cat on them, the iron
        // pinning them, the thimble on their head); gone once they are.
        public string latch;
        public double homing;  // turns toward its target (or the nearest opponent) by at most this many degrees a frame (the battleship's missile)
        public double homeBound; // turns toward a fighter its thrower has Bound by at most this many degrees a frame (Bill's eye beam); none Bound: straight
        public bool deal;      // Bill's contract: touched, torn or left to run out (SimWorld.Deals); never hits anyone (inert)
        public int hitFrom;    // doesn't hit until it's this many frames old (the cat's pounce)
        public bool kickable;  // lies there harmless until its thrower's "kick" event sends it sliding (Mr. Monopoly's houses and hotel)
        // Cuphead's roundabout: accelX is added to its speed every frame along the way it was fired (negative: it slows, stops and
        // comes back the other way, on past him); his lobber: bounceK is how much of its fall speed a bounce keeps (0.55 by default),
        // and vanishAtPeak: once it has bounced its `bounces` times it's gone at the top of its next arc.
        public double accelX, bounceK = 0.55;
        public double wave, waveRate = 0.2; // a flutter: its rise or fall rocks up and down by `wave` (Terraria Guy's paper airplane)
        public bool vanishAtPeak;
        public double chip, chipLeast; // chip > 0 (with bounces): each bounce leaves it this share of its size and damage; smaller than chipLeast, it breaks on the first (Cairn's shard)
        // Damage over its flight (Cuphead's lobber, hardest as it falls the first time): full at age peakAge, less either side of
        // it, down to peakMin of it peakWidth frames away (and further). 0: always full.
        public int peakAge;
        public double peakWidth = 1, peakMin = 1;
        public string rareBurst; // when it bursts, with a chance of rareChance (the sim's random stream), this projectile comes too (Jack's kraken)
        public double rareChance;
        // Master Chief's bubble shield: a `sits` projectile that, once it has landed and is domeAt frames old, is a dome of radius
        // `dome` over where it stands. Other people's projectiles that come into it break on it, and no hit gets through it either
        // way (one of attacker and victim inside it, the other out): Projectiles.DomeBetween.
        public double dome;
        public int domeAt;
        // Wind (Aang's Avatar State gusts): touching an opponent it blows them along the way it flies, push units a frame, instead
        // of hitting them (no damage, no flinch); on the floor that carries them off its edge (Combat.Wind).
        public double push;
        // A walker (Rick's Mr. Meeseeks): a `sits` + `rolls` one that, on the floor, wanders it at about `wander` units a frame
        // (each its own pace), now and then turning round or hopping (wanderHop: the chance a frame, hopVy high), turning back
        // at the floor's ends; `chase` of them (by uid) go after anyone hanging on a ledge or off the stage instead, leaping off
        // the edge at them (Projectiles.Wander).
        public double wander, wanderHop, chase;
        // Nudged in flight by its thrower's stick (Bill's final form's fireballs): vx += the stick's x times this, a frame.
        public double nudge;
    }

    public class Hurtbox { public double x1, y1, x2, y2, r; }

    // The Surge Meter's SUPERS mode (WorldConfig.supers; Meter.cs): 1 bar plays super1, 2 bars super2, the full meter the
    // fighter's Circuit Breaker as before. names: the HUD's three stage chips (SUPER 1, SUPER 2, the ultimate). bars: how many the whole
    // meter is in for this fighter (0: Mech.SURGE_BARS; Morana's is in two halves: one is her super, both the ultimate).
    public class SupersSpec { public int bars; public string super1, super2; public string[] names = { "SUPER 1", "SUPER 2", "ULTIMATE" }; }

    // Darwin's gauntlets (down special, SimWorld.Gauntlets): each finished build puts one on a hand (the right first, then
    // the left: its build is leftMove); while one is on, his punches (MoveDef.punch) deal mult x damage, and each landed
    // punch wears the hand it's on down by one, breaking it after hits.
    public class GauntletSpec { public int hits = 5; public double mult = 1.5, breakMult = 1.5; public string leftMove; } // (breakMult: the blow that breaks it)

    // Darwin's banana shield and anti-gravity boots (Engine/Darwin.cs).
    public class WardSpec
    {
        public string none;                 // the move he does without one to throw
        public double hp, h, w, toss, speed; // its health, height, half thickness; how fast it leaves his hand; a shot sent back: x its speed
        public int cool, rise;               // frames without one once it's gone; frames till it's up
        public static WardSpec From(object o) => o == null ? null : new WardSpec
        {
            none = Json.Str(o, "none"), hp = Json.Num(o, "hp", 20), h = Json.Num(o, "h", 26), w = Json.Num(o, "w", 1.4), toss = Json.Num(o, "toss", 0.7), speed = Json.Num(o, "speed", 1.15),
            cool = Json.Int(o, "cool", 240), rise = Json.Int(o, "rise", 8),
        };
    }
    public class BootsSpec
    {
        public string buildR, buildL, fly, roof, wall; // the moves
        public int frames, from;                       // on for that long; how far into the flip they can take hold
        public double rise, pull, speed, jumpX, jumpY, loop; // how fast he falls up, and gets there; walking; kicking off; how far one round of the walk goes
        public bool Is(string m) => m != null && (m == fly || m == roof || m == wall);
        public static BootsSpec From(object o) => o == null ? null : new BootsSpec
        {
            buildR = Json.Str(o, "buildR"), buildL = Json.Str(o, "buildL"), fly = Json.Str(o, "fly"), roof = Json.Str(o, "roof"), wall = Json.Str(o, "wall"),
            frames = Json.Int(o, "frames", 360), from = Json.Int(o, "from", 6), rise = Json.Num(o, "rise", 1.35), pull = Json.Num(o, "pull", 0.11), speed = Json.Num(o, "speed", 0.6),
            jumpX = Json.Num(o, "jumpX", 1.3), jumpY = Json.Num(o, "jumpY", 2.0), loop = Json.Num(o, "loop", 16),
        };
    }

    // Koko's Ammo Swap / Overcharge (his down special, "overcharge" event): his next `shots` projectiles are bigger (x size) and
    // hit harder (x mult: damage, so knockback too). Used within `window` frames of landing a hit (mid-combo) his down special
    // is `tapMove` instead: a quick shockwave, no reload.
    public class OverchargeSpec
    {
        public int shots = 3; public double mult = 1.5, size = 1.6; public int window = 40; public string tapMove;
        // load > 0: it fills up by itself instead, `loads` for each of these shots that lands (SimWorld.LoadCannon), and only the shots in
        // `only` spend it, each made that many times harder.
        public int load;
        public Dictionary<string, int> loads = new Dictionary<string, int>();
        public Dictionary<string, double> only = new Dictionary<string, double>();
        public static OverchargeSpec From(object o)
        {
            if (o == null) return null;
            var c = new OverchargeSpec { shots = Json.Int(o, "shots", 3), mult = Json.Num(o, "mult", 1.5), size = Json.Num(o, "size", 1.6), window = Json.Int(o, "window", 40), tapMove = Json.Str(o, "tapMove"), load = Json.Int(o, "load") };
            if (Json.Obj(o, "loads") is Dictionary<string, object> ls) foreach (var kv in ls) c.loads[kv.Key] = Json.Int(ls, kv.Key);
            if (Json.Obj(o, "only") is Dictionary<string, object> os) foreach (var kv in os) c.only[kv.Key] = Json.Num(os, kv.Key);
            return c;
        }
    }

    // Darwin's Galvanized Mind (Eureka): each gadget or psychic hit he lands (a projectile's, or a special's) adds a stack,
    // max of them; his next physical strike (a ground or air attack) spends them all, per x stacks faster and per x stacks
    // more knockback.
    public class EurekaSpec { public int max = 3; public double per = 0.1; }

    // Darwin's Exposed Cortex: a hit whose box is above top x his height (the brain on top of his head) does mult x
    // damage and holds him in a static jolt stun more frames of hitstun.
    public class CortexSpec { public double top = 0.8, mult = 1.5; public int stun = 12; }

    // WALL-E's trash: some of his moves (a "trash" event) leave a piece of harmless junk lying nearby (one of kinds,
    // at most max of his out, each gone after life frames). He picks them up by moving over them; once he has
    // need, his next neutral special makes the big cube (its proj event's "big") and uses them up. A KO empties it.
    public class TrashSpec { public int need, max, life; public List<string> kinds = new List<string>(); }

    // Riding a vehicle (Donny's four-wheeler): from `from`, Jump hops him off (vy up) and the vehicle carries on alone as
    // the projectile `proj` (spawned at x, y); at `auto`, or once he's stopped (at a ledge), he hops off by himself.
    public class JumpOffSpec { public int from, auto; public string proj; public double x, y, vy; }

    // The Lego man's studs: perDamage studs per % he deals. Holding the craft move (down special) builds the
    // next piece of gear once he has tiers[gearTier] studs (studs aren't spent). Gear: 1 sword, 2 grappling
    // hook + helmet (damage taken × helmet), 3 bricks hurt (brickHit, each enemy at most every brickCooldown
    // frames), 4 blaster. Gear is lost on a KO. His thrown arm (armBone) lies on the stage as an item.
    // Each brick he builds (neutral special) costs brickCost studs: without them he can't build one.
    public class StudSpec
    {
        public double perDamage = 4, helmet = 1, brickCost;
        public int[] tiers = new int[0];
        public int brickTier = 3, brickCooldown = 40, armRespawn = 300;
        public HitboxDef brickHit;
        public string armBone, armItem;
        public List<GearProp> props = new List<GearProp>();
    }
    // A piece of gear shown on the model from `tier` on (not during the moves in hideIn).
    public class GearProp { public string prop, bone; public int tier; public List<string> hideIn = new List<string>(); }
    // A command grab (Freddy's side special): when they're at pct or more (pctBoosted once the grabber himself
    // is at boostAt or more) it goes straight into the `scare` throw move; below that it just hits them with
    // `hit` (no hit: an ordinary grab).
    // air: also takes someone in the air above (the crewmate's up smash clap).
    public class CmdGrabSpec { public string scare; public double pct, pctBoosted, boostAt; public HitboxDef hit; public bool air, leave; } // leave: whoever it is stays where they were caught (Maverick)
    // View: a bone a move turns about one of its own axes (the crewmate's lid opening: turn degrees about axis, as the
    // glTF has it; the pose viewer's turn= shows which), or stretches along itself (his tongue: stretch x long, shown
    // only then) between frames from..to, easing in and out over ease frames.
    // keep: a bone that's always there, stretched from its own length (WALL-E's telescoping arm). move: the bone
    // slides out this far (side = his left, up, forward; in his heights) and back, its children with it (the Lego
    // man coming apart); spin: the turn goes all the way round once over from..to instead of easing out and back
    // (his head's flip); spring: a coiled spring drawn from where the bone belongs to where it is.
    public class ViewBone
    {
        public string bone, axis = "x";
        public int from, to, ease;
        public double turn, stretch;
        public bool keep, spin, spring;
        public double[] move;
        public string fist; // with move: the bone (and what hangs off it) is hidden and this prop flies out along the move and
                            // back instead, pointing the way the bone does (Baymax's rocket fists: up smash, down air, forward throw)
        // A pose offset (the Move Lab's): "add" with "rot" [x, y, z] degrees turns the bone that much on top of what its clip
        // does (not from its rest pose), easing in and out over from..to (a big body's punching arm swung out to clear it).
        public bool add;
        public double[] rot;
    }

    // How a move's clip plays (the Move Lab's "TIMING & FEEL"; presentation only, the sim never reads it): the frames it eases
    // in from the pose before and back out after (-1: the usual), the wind-up's shape (u^windup up to the hit: >1 slow then
    // a snap, <1 quick then a slow last stretch), frames the hit pose is held, the follow-through's shape (1-(1-v)^follow: >1
    // leaves the hit fast and settles softly, <1 lingers at the hit then snaps back) and smoothing (0..1: the clip averaged
    // with its own moments either side, softening a jerky swing).
    public class SwingSpec
    {
        public int blendIn = -1, blendOut = -1, hold;
        public double windup = 1, follow = 1, smooth;
    }

    // Where a limb goes (the Move Lab's "WHERE THE ARM / LEG GOES"; presentation only): over from..to (easing in and out over
    // `ease` frames) the hand ("arm.r" / "arm.l") or foot ("leg.r" / "leg.l") is moved by ahead / up / side game units (the
    // fighter about 50 tall; side: out toward the camera, a wider swing) and the arm or leg bent to reach it (two-bone IK).
    public class ReachSpec
    {
        public string limb = "arm.r";
        public double ahead, up, side;
        // outward: along the depth only, out to the limb's own side (+) or in across the body (-), whichever way they face
        // (tools/fighters/move_audit.py's fixes: a limb kept on the fight's plane, out of the body)
        public double outward;
        // outKeys: outward changing over the move ([frame, outward] pairs, straight lines between, nothing outside them): a
        // swing sweeping across the depth kept on the plane frame by frame (move_audit.py)
        public List<double[]> outKeys;
        public int from, to, ease = 4;

        public double OutwardAt(double fr)
        {
            if (outKeys == null || outKeys.Count == 0) return outward;
            if (fr <= outKeys[0][0] || fr >= outKeys[outKeys.Count - 1][0]) return 0;
            for (int i = 1; i < outKeys.Count; i++)
                if (fr <= outKeys[i][0])
                {
                    double a = outKeys[i - 1][0], b = outKeys[i][0];
                    double u = b > a ? (fr - a) / (b - a) : 1;
                    return outKeys[i - 1][1] + (outKeys[i][1] - outKeys[i - 1][1]) * u;
                }
            return 0;
        }
    }
    // Freddy's endoskeleton: his costume comes apart as he takes damage. At stages[0] percent his face mask
    // (maskBone) falls off as a world item anyone can pick up and throw (item, flying as proj), showing the
    // endoskeleton head (endoBone); at each later stage another part comes off (parts[i]: the view swaps the
    // costume_<part> mesh for endo_<part>). With n parts off his hits deal dmgMult[n-1] x (until he's KO'd).
    // jawBone drops open during the jawIn moves (view only).
    public class EndoSpec
    {
        public List<double> stages = new List<double>(), dmgMult = new List<double>();
        public List<string> parts = new List<string>(), jawIn = new List<string>();
        public string item, proj, maskBone, endoBone, jawBone;
        // Iron Man's armour: each part's pieces fall off as world items (pieces[part] = item kinds; each throws as the projectile of
        // the same id). They lie where they land until their projectile's itemLife runs out or he's KO'd.
        public Dictionary<string, List<string>> pieces = new Dictionary<string, List<string>>();
        public string blast; // ...and each blows up as this projectile when he's KO'd (SimWorld.BlowPieces)
        public bool IsPiece(string kind) { foreach (var l in pieces.Values) if (l.Contains(kind)) return true; return false; }
        public double Mult(int stage) => stage <= 0 || dmgMult.Count == 0 ? 1 : dmgMult[Math.Min(stage, dmgMult.Count) - 1];
    }
    // M&M's (Red and Yellow): one character played as two fighters, Ice Climbers style (SimWorld duo, Duo.cs). The leader (Red)
    // takes the player's input; the partner (Yellow, added after the players, drawn with partnerProfile) follows it `follow` behind
    // and adds to its moves (MoveDef.duo) while it's within range / rangeY of the leader and free to act. jumpAfter: frames
    // after the leader's jump that the partner jumps too. regroup: further off than this, the partner just heads back.
    // gap: how far behind the leader the partner starts and comes back.
    public class DuoSpec
    {
        public string leader, partner, partnerProfile;
        public double gap, follow, range, rangeY, regroup;
        public int jumpAfter;
    }
    // What the partner adds to one of the leader's moves: at the leader's frame `at` (of this move, the same instance), the
    // partner does `move` from where it stands (a ground move only on the ground, an aerial only in the air, a special
    // either). A grab's: one pummel of `pummel` % on whoever's held (once a grab). A throw's: kb x its knockback (and + dmg %)
    // when the partner's there as it lets go.
    public class AssistSpec { public string move; public int at; public double pummel, kb = 1, dmg; }

    // Grappling hook: at frame `from`, hooks the nearest ledge within range and reels him to it at speed
    // (air: only when he's off the ground - Buzz's gadget hook fires at people from the ground).
    // fly: >0, the hook flies out this fast (units a frame) and only pulls him once it's reached the ledge (the Lego man's);
    // 0, it's there at once
    public class TetherSpec { public int from; public double range, speed, fly; public bool air; }

    // Club Penguin's Card-Jitsu enchantment: his down special enchants the mallet with the next element of `cycle`
    // (fire, water, snow, round again); the next hammer-head hit (HitboxDef.head) uses it up. Fire: + fireDmg %.
    // Water: knockback x waterKb, sent flatter (its angle x waterFlat; a Sakurai angle becomes 25). Snow: the
    // victim is slowed (Fighter.slowTimer) for snowSlow frames.
    public class EnchantSpec
    {
        public List<string> cycle = new List<string>(); public double fireDmg = 4, waterKb = 1.25, waterFlat = 0.6; public int snowSlow = 150;
        public int burnFrames, wetFrames, slideFrames; public double burnDps, slick = 0.25; // fire: on fire; water: soaked, a landing splashes and slides
        public bool keep;                                // the element stays on the mallet (until his next card) instead of being used up
        public double flameUse = 0.012, flameRegen = 0.006, flameMin = 0.35; // his flame breath's fuel: used a frame, back a frame, its smallest flame
    }
    // ...and his belts: every enchanted hit he lands earns the next belt (beltNames); the last one is his black belt: he
    // becomes a ninja for `frames` frames (the "ninja" gearMoves tag swaps in his ninja moves), then starts again.
    // Ben 10's Omnitrix (Sim/Engine/Omnitrix.cs): his neutral special's "omnitrix" event turns him into the next alien of
    // `cycle` (from his own human form: the first), each a character of its own (its "formOf" him) whose moves, stats and
    // body he takes; the percent, stocks and everything else stay his. KO'd, he comes back as himself.
    // Terraria Guy (Sim/Engine/Terraria.cs): every number of his systems, from his character file's "terraria".
    public class TerrariaSpec
    {
        public double[] armorCut = { 0.03, 0.06, 0.09, 0.12, 0.15 };   // incoming damage taken off, by armour tier (wood..gold)
        public int[] armorCost = { 0, 4, 5, 6, 8 };                    // ore for a set of that tier
        public int swordCost = 2, pickCost = 3, hatchetCost = 1, repairWood = 1;
        public int[] kitCost = { 0, 3, 4, 4, 5 };                       // ore for his whole kit (sword, pickaxe, hatchet, armour) of that tier
        public int[] uses = { 0, 30, 40, 50, 60 };                     // an upgraded tool's contacts / uses (wood: never breaks)
        public int[] mineFrames = { 24, 21, 18, 15, 12 };              // a mining cycle by pickaxe tier (twice as quick as the first pass)
        public double[] odds = { 8, 8, 6, 30, 24, 16, 8 };              // dirt, wood, stone, copper, iron, silver, gold (ores far likelier than blocks)
        public int[] caps = { 30, 30, 30, 15, 15, 15, 15 };
        public int[] start = { 6, 4, 0, 0, 0, 0, 0 };
        public int blockMax = 6, blockEvery = 12, blockLife = 480, blockHp = 12; public double blockSize = 16;
        public int benchHp = 20, benchRespawn = 300; public double benchReach = 16, chestReach = 32; // (benchReach: he stands in front of it, overlapping it)
        public int craftFrames = 45, fuelFrames = 54; public double thrust = 0.55, riseMax = 3.4, steer = 0.12, steerMax = 2.2;
        public int campLife = 300, campHeal = 5, campEvery = 60; public double campReach = 44;
        public List<string> chestWeapons = new List<string> { "bladeofgrass", "beamsword", "swordfish", "bananarang", "kocannon" };
        public string mineMove = "nspecial", buildMove = "nspecialAir", craftMove = "craft", openMove = "chestOpen", rocketMove = "uspecial";
    }
    public class FormsSpec { public List<string> cycle = new List<string>(); }
    public class NinjaSpec { public List<string> beltNames = new List<string>(); public int frames = 1200; }
    // Mr. Monopoly's tokens: his neutral special held cycles through `kinds` (a new one every `every` frames, shown in his
    // hand); let go, he keeps the one showing (in `bone`); the next press plays `deploy`, which throws it (its proj event's
    // id is "<proj><kind>").
    public class TokenSpec { public List<string> kinds = new List<string>(); public int every = 42; public string deploy, proj, bone, held; } // held: the prop in his hand (+ its kind)
    // Mr. Monopoly's Chance cards: his down special draws one at random (by weight), once he has hit someone since the
    // last; otherwise it plays `empty` (no card). The move's "chance" event does what the card says.
    public class ChanceCard { public string id, name, effect, proj; public double v, weight = 1; public int frames; }
    public class ChanceSpec { public List<ChanceCard> cards = new List<ChanceCard>(); public string empty; }

    // A fighter's own Circuit Breaker (character "breaker"; Sim/Engine/Surge.cs, Breaker.cs). name: its call-out. move: the special it
    // plays (its "cutscene" event, from a throw move, holds the match still for sceneFrames while the cutscene `scene` plays: data/
    // breakers.json, with sceneHits dealt along the way; its "outage" event is Freddy's blackout: OutageSpec). reach: the CPU only
    // unleashes it with a rival this close in front (0: anywhere).
    // pose: what their body does through the call-out (the match held still): frames from..to of a move of theirs (a taunt), its face
    // and its turn toward the camera the view's (FighterView.Calling).
    public class BreakerSpec
    {
        public string name, move = "breaker", scene, pose;
        public double poseFrom, poseTo;
        public int sceneFrames;
        public List<ThrowHit> sceneHits = new List<ThrowHit>();
        public OutageSpec outage;
        public MateSpec mate;
        public double reach;

        public static BreakerSpec From(object o)
        {
            if (o == null) return null;
            var b = new BreakerSpec
            {
                name = Json.Str(o, "name"), move = Json.Str(o, "move", "breaker"), scene = Json.Str(o, "scene"),
                pose = Json.Str(Json.Obj(o, "pose"), "move"), poseFrom = Json.Num(Json.Obj(o, "pose"), "from"), poseTo = Json.Num(Json.Obj(o, "pose"), "to"),
                sceneFrames = Json.Int(o, "sceneFrames"), reach = Json.Num(o, "reach"),
            };
            foreach (var h in Json.Arr(o, "sceneHits") ?? new List<object>()) b.sceneHits.Add(new ThrowHit { f = Json.Int(h, "f"), dmg = Json.Num(h, "dmg") });
            var ou = Json.Obj(o, "outage");
            if (ou != null) b.outage = new OutageSpec { frames = Json.Int(ou, "frames", 480), find = Json.Str(ou, "find") };
            var ma = Json.Obj(o, "mate");
            if (ma != null)
            {
                b.mate = new MateSpec
                {
                    finish = Json.Str(ma, "finish"), hits = Json.Int(ma, "hits", 3), every = Json.Int(ma, "every", 16), wait = Json.Int(ma, "wait", 30),
                    gap = Json.Num(ma, "gap", 9), dmg = Json.Num(ma, "dmg", 4), launchDmg = Json.Num(ma, "launchDmg", 14), bkb = Json.Num(ma, "bkb", 60),
                    kbg = Json.Num(ma, "kbg", 85), angle = Json.Num(ma, "angle", 40), killAt = Json.Num(ma, "killAt"), slowmo = Json.Num(ma, "slowmo"),
                };
                foreach (var s in Json.Arr(ma, "strikes") ?? new List<object>()) b.mate.strikes.Add((string)s);
            }
            return b;
        }
    }

    // Freddy's Power Outage: for `frames` frames the lights are out and every opponent is frozen where they stand, unseen; walking
    // into one (his body touching theirs) catches them into the throw move `find` (SimWorld.TickOutage).
    public class OutageSpec { public int frames; public string find; }

    // Darwin's Checkmate ("checkmate" event; SimWorld.StartMate): a pulse over the whole stage freezes every rival where they
    // stand (out of reach, as Freddy's outage), each with the line they'll be launched along (angle degrees up and away from
    // him). After `wait` frames he darts to them one after another, `hits` strikes in all (each `every` frames apart, `dmg`
    // apiece; round the rivals in turn), `gap` units off their near side, playing the `strikes` moves in turn. Then he's back
    // where he cast it and plays `finish`, whose "mateLaunch" event launches them all (launchDmg, bkb / kbg; a rival at killAt
    // percent or more when it began goes for a KO, as Mech.BREAKER_KILL_KB). slowmo: seconds of slow motion as it freezes them.
    public class MateSpec
    {
        public List<string> strikes = new List<string>();
        public string finish;
        public int hits, every, wait;
        public double gap, dmg, launchDmg, bkb, kbg, angle, killAt, slowmo;
    }

    // Kaiser's Recon Mode ("recon" move event: his goggles down or up): how much slower he moves in it, and what a Mark on
    // someone does to every hit they take (damage and knockback multipliers).
    // Koko's Hand Stance is the same switch (pose "hands"): both blasters in his own hands instead of on his backpack's arms.
    public class ReconSpec
    {
        public string pose; // what his clips for it are listed under in models.json ("<pose>:idle")
        public double walk, dash, run, crawl, markDmg, markKb;
        public string swapMove; public int swapWindow, swapWait; // Koko's Swap Blast (SimWorld.SwapCancel, Genius.cs)
        public static ReconSpec From(object o) => o == null ? null : new ReconSpec
        {
            pose = Json.Str(o, "pose", "recon"),
            walk = Json.Num(o, "walk", 1), dash = Json.Num(o, "dash", 1), run = Json.Num(o, "run", 1), crawl = Json.Num(o, "crawl", 1),
            swapMove = Json.Str(o, "swapMove"), swapWindow = Json.Int(o, "swapWindow", 18), swapWait = Json.Int(o, "swapWait", 90),
            markDmg = Json.Num(o, "markDmg", 1), markKb = Json.Num(o, "markKb", 1),
        };
    }

    // Kaiser's Recon Drone ("drone" move event, v: its level): hovers `up` over the stage for frames1 / frames2, keeping every
    // opponent Marked; at level 2 it also fires projectile `shot` at the nearest one every `every` frames.
    public class DroneSpec
    {
        public int frames1, frames2, every;
        public double up;
        public string shot;
        public static DroneSpec From(object o) => o == null ? null : new DroneSpec
        {
            frames1 = Json.Int(o, "frames1", 480), frames2 = Json.Int(o, "frames2", 720), every = Json.Int(o, "every", 240),
            up = Json.Num(o, "up", 60), shot = Json.Str(o, "shot"),
        };
    }

    // Scourge's kit (Engine/Scourge.cs, which says what each of these is).
    public class AwaySpec
    {
        public double weight, walk, dash, run, air, crawl;
        public static AwaySpec From(object o) => o == null ? null : new AwaySpec
        {
            weight = Json.Num(o, "weight", 100), walk = Json.Num(o, "walk", 1), dash = Json.Num(o, "dash", 1), run = Json.Num(o, "run", 1), air = Json.Num(o, "air", 1), crawl = Json.Num(o, "crawl", 1),
        };
    }

    public class AnchorSpec
    {
        public double chain, reel, reelFast, yank, yankDmg, heave, heaveDmg, haul;
        public int haulFrom;
        public HitboxDef back, riposte; // what it hits with on its way home; yanked through someone
        public AwaySpec away;
        public static AnchorSpec From(object o) => o == null ? null : new AnchorSpec
        {
            chain = Json.Num(o, "chain", 90), reel = Json.Num(o, "reel", 2.4), reelFast = Json.Num(o, "reelFast", 4.6), yank = Json.Num(o, "yank", 9), yankDmg = Json.Num(o, "yankDmg", 11),
            heave = Json.Num(o, "heave", 8), heaveDmg = Json.Num(o, "heaveDmg", 10), haul = Json.Num(o, "haul", 5.4), haulFrom = Json.Int(o, "haulFrom", 10),
            back = Json.Obj(o, "back") is object b ? HitboxDef.From(b) : null, riposte = Json.Obj(o, "riposte") is object q ? HitboxDef.From(q) : null, away = AwaySpec.From(Json.Obj(o, "away")),
        };
    }

    // His Final Smash (Engine/Kraken.cs). below: how far under the main floor the sea comes up to; mash, mashPerPercent: presses it takes
    // to get out of it; escape: the percent there's no getting out at.
    public class KrakenSpec
    {
        public int frames;
        public string slap, back;
        public double below, dps, escape, mash, mashPerPercent;
        public static KrakenSpec From(object o) => o == null ? null : new KrakenSpec
        {
            frames = Json.Int(o, "frames", 780), slap = Json.Str(o, "slap"), back = Json.Str(o, "back"), below = Json.Num(o, "below", 13), dps = Json.Num(o, "dps", 7),
            escape = Json.Num(o, "escape", 160), mash = Json.Num(o, "mash", 5), mashPerPercent = Json.Num(o, "mashPerPercent", 0.12),
        };
    }

    public class RegenSpec
    {
        public int after;
        public double perSecond;
        public static RegenSpec From(object o) => o == null ? null : new RegenSpec { after = Json.Int(o, "after", 600), perSecond = Json.Num(o, "perSecond", 1) };
    }

    // Grudge's kit (Engine/Grudge.cs, which says what each of these is).
    public class GrudgeSpec
    {
        public double[] at, dmg;
        public double armorAt;
        public static GrudgeSpec From(object o) => o == null ? null : new GrudgeSpec { at = Json.Nums(o, "at"), dmg = Json.Nums(o, "dmg"), armorAt = Json.Num(o, "armorAt", 150) };
    }

    public class HoneySpec
    {
        public double max, cost, heal, regen, swirl, reach;
        public int swirlFrom, swirlTo, slow;
        public string dry;
        public static HoneySpec From(object o) => o == null ? null : new HoneySpec
        {
            max = Json.Num(o, "max", 100), cost = Json.Num(o, "cost", 34), heal = Json.Num(o, "heal", 5), regen = Json.Num(o, "regen"), swirl = Json.Num(o, "swirl"), reach = Json.Num(o, "reach", 60),
            swirlFrom = Json.Int(o, "swirlFrom", 10), swirlTo = Json.Int(o, "swirlTo", 29), slow = Json.Int(o, "slow", 360), dry = Json.Str(o, "dry"),
        };
    }

    public class ShrugSpec
    {
        public int frames;
        public double take;
        public string tired;
        public static ShrugSpec From(object o) => o == null ? null : new ShrugSpec { frames = Json.Int(o, "frames", 300), take = Json.Num(o, "take", 0.5), tired = Json.Str(o, "tired") };
    }

    public class ClimbSpec
    {
        public int from, frames;                // (from: the first frame of the up special that can dig in)
        public double speed, jumpX, jumpY, loop; // loop: how far one round of the climbing clips carries her
        public string wall, roof;
        public static ClimbSpec From(object o) => o == null ? null : new ClimbSpec
        {
            from = Json.Int(o, "from", 9), frames = Json.Int(o, "frames", 150), speed = Json.Num(o, "speed", 0.85), jumpX = Json.Num(o, "jumpX", 1.5), jumpY = Json.Num(o, "jumpY", 2.1),
            loop = Json.Num(o, "loop", 16), wall = Json.Str(o, "wall"), roof = Json.Str(o, "roof"),
        };
    }

    // Master Kroakus's kit (Engine/Kroakus.cs says what each is for).
    public class KroakusSpec
    {
        public int bladeReady, bladeTap, bladeHold, chainReady, chainHold, dropAt, smokeFrames, smokeOut, wallFrames, cutsFirst, cutsLast, cutsEvery;
        public int fallAbove, fallSummon, fallDrop, fallStrike, fallBurst; // Thousand Cuts' end, the Jade Fall: he is above them, the kunai comes, it falls, it has them on the floor, it bursts
        public int[] fallSigns;                                          // (and the frames of his hand signs)
        public double fallUp, fallBack, fallDmg;                         // how far above and behind them he hangs; the strike's own damage (the burst is a shot of his: fallShot)
        public string fallShot;
        public double bladeNear, bladeFar, bladeSpeed, gap, size, ledge, zipSpeed, smokeSpeed, smokeReach, wallSlide, wallJumpX, wallJumpY, cutsDmg;
        public string dash, dashEnd, flurry, throwMove, kick, reel, zip, dropShot, dropFloat, dropSlam, wallMove, serpent, cutsMove, recall;
        public List<string> crescentMoves;
        public Dictionary<string, ChainArc> arcs = new Dictionary<string, ChainArc>();
        public static KroakusSpec From(object o)
        {
            if (o == null) return null;
            object b = Json.Obj(o, "blade"), c = Json.Obj(o, "chain"), d = Json.Obj(o, "drop"), s = Json.Obj(o, "smoke"), w = Json.Obj(o, "wall"), t = Json.Obj(o, "cuts"), j = Json.Obj(Json.Obj(o, "cuts"), "fall");
            var k = new KroakusSpec
            {
                bladeReady = Json.Int(b, "ready"), bladeTap = Json.Int(b, "tap"), bladeHold = Json.Int(b, "hold"), bladeNear = Json.Num(b, "near"), bladeFar = Json.Num(b, "far"),
                bladeSpeed = Json.Num(b, "speed"), dash = Json.Str(b, "dash"), dashEnd = Json.Str(b, "end"), flurry = Json.Str(b, "flurry"), gap = Json.Num(b, "gap"),
                chainReady = Json.Int(c, "ready"), chainHold = Json.Int(c, "hold"), throwMove = Json.Str(c, "throw"), kick = Json.Str(c, "kick"), reel = Json.Str(c, "reel"), zip = Json.Str(c, "zip"),
                size = Json.Num(c, "size"), ledge = Json.Num(c, "ledge"), zipSpeed = Json.Num(c, "zipSpeed"),
                dropAt = Json.Int(d, "at"), dropShot = Json.Str(d, "proj"), dropFloat = Json.Str(d, "float"), dropSlam = Json.Str(d, "slam"),
                smokeFrames = Json.Int(s, "frames"), smokeSpeed = Json.Num(s, "speed"), smokeReach = Json.Num(s, "reach"), smokeOut = Json.Int(s, "out"),
                wallMove = Json.Str(w, "move"), wallFrames = Json.Int(w, "frames"), wallSlide = Json.Num(w, "slide"), wallJumpX = Json.Num(w, "jumpX"), wallJumpY = Json.Num(w, "jumpY"),
                serpent = Json.Str(o, "serpent"), cutsMove = Json.Str(t, "move"), cutsFirst = Json.Int(t, "first"), cutsLast = Json.Int(t, "last"), cutsEvery = Math.Max(1, Json.Int(t, "every")), cutsDmg = Json.Num(t, "dmg"),
                fallAbove = Json.Int(j, "above"), fallSummon = Json.Int(j, "summon"), fallDrop = Json.Int(j, "drop"), fallStrike = Json.Int(j, "strike"), fallBurst = Json.Int(j, "burst"),
                fallSigns = (Json.Arr(j, "signs") ?? new List<object>()).ConvertAll(x => Convert.ToInt32(x)).ToArray(), fallUp = Json.Num(j, "up"), fallBack = Json.Num(j, "back"), fallDmg = Json.Num(j, "dmg"), fallShot = Json.Str(j, "proj"),
                recall = Json.Str(o, "recall"), crescentMoves = (Json.Arr(o, "crescentMoves") ?? new List<object>()).ConvertAll(x => (string)x),
            };
            if (Json.Obj(o, "arcs") is Dictionary<string, object> a)
                foreach (var kv in a)
                    k.arcs[kv.Key] = new ChainArc { from = Json.Num(kv.Value, "from"), to = Json.Num(kv.Value, "to"), a0 = Json.Num(kv.Value, "a0"), a1 = Json.Num(kv.Value, "a1"), r = Json.Num(kv.Value, "r"),
                        flat = Json.Str(kv.Value, "plane") == "flat", tip = Json.Str(kv.Value, "tip"), grow = Json.Num(kv.Value, "grow", 4) };
            return k;
        }
    }
    // Finn's kit (Engine/Finn.cs says what each is for).
    public class FinnSpec
    {
        public PoolSpec puddle;
        public InhaleSpec inhale;
        public WaveSpec wave;
        public WhirlSpec whirl;
        public static FinnSpec From(object o)
        {
            if (o == null) return null;
            object p = Json.Obj(o, "puddle"), i = Json.Obj(o, "inhale"), w = Json.Obj(o, "wave"), v = Json.Obj(o, "whirl");
            return new FinnSpec
            {
                puddle = new PoolSpec { max = Json.Int(p, "max", 5), grace = Json.Int(p, "grace"), speed = Json.Num(p, "speed", 1), accel = Json.Num(p, "accel", 1) },
                inhale = new InhaleSpec
                {
                    move = Json.Str(i, "move"), gulp = Json.Str(i, "gulp"), squirt = Json.Str(i, "squirt"), spit = Json.Str(i, "spit"), shot = Json.Str(i, "shot"),
                    from = Json.Int(i, "from"), to = Json.Int(i, "to"), min = Json.Int(i, "min"), at = Json.Int(i, "at"),
                    x = Json.Num(i, "x"), y = Json.Num(i, "y"), r = Json.Num(i, "r"), @base = Json.Num(i, "base"), mult = Json.Num(i, "mult", 1), cap = Json.Num(i, "cap"),
                },
                wave = new WaveSpec
                {
                    ready = Json.Int(w, "ready"), frames = Json.Int(w, "frames"), min = Json.Int(w, "min"), air = Json.Int(w, "air"), move = Json.Str(w, "move"), outMove = Json.Str(w, "out"),
                    shot = Json.Str(w, "shot"), speed = Json.Num(w, "speed"), accel = Json.Num(w, "accel"), jump = Json.Num(w, "jump"), puddle = Json.Num(w, "puddle"),
                },
                whirl = new WhirlSpec
                {
                    move = Json.Str(v, "move"), from = Json.Int(v, "from"), to = Json.Int(v, "to"), at = Json.Int(v, "at"), life = Json.Int(v, "life"),
                    reach = Json.Num(v, "reach"), high = Json.Num(v, "high"), pull = Json.Num(v, "pull"), lift = Json.Num(v, "lift"), puddle = Json.Num(v, "puddle"),
                },
            };
        }
    }
    // In one of his own puddles (`max` at once) and for `grace` frames after, he's `speed` x as fast, getting there `accel` x as fast.
    public class PoolSpec { public int max, grace; public double speed, accel; }
    // Neutral special: from..to, an opponent's shot within r of (x, y) goes down; spat out on frame `at` it does `mult` x its damage, base..cap.
    public class InhaleSpec { public int from, to, min, at; public double x, y, r, @base, mult, cap; public string move, gulp, squirt, spit, shot; }
    public class WaveSpec { public int ready, frames, min, air; public double speed, accel, jump, puddle; public string move, outMove, shot; }
    public class WhirlSpec { public int from, to, at, life; public double reach, high, pull, lift, puddle; public string move; }

    // Jackpot's kit (Engine/Jackpot.cs says what each is for).
    public class JackpotSpec
    {
        public DiceSpec dice;
        public DeckSpec deck;
        public SlotSpec slot;
        public BrollySpec brolly;
        public DeckBarrage barrage;
        public WheelSpec wheel;
        public List<string> junkShots; // projectiles that count as a blow with what he's holding
        public static JackpotSpec From(object o)
        {
            if (o == null) return null;
            object d = Json.Obj(o, "dice"), k = Json.Obj(o, "deck"), s = Json.Obj(o, "slot"), u = Json.Obj(o, "umbrella"), b = Json.Obj(o, "barrage"), w = Json.Obj(o, "wheel");
            return new JackpotSpec
            {
                dice = new DiceSpec { shot = Json.Str(d, "shot"), boom = Json.Str(d, "boom"), card = Json.Str(d, "card"), big = Json.Str(d, "big"), roll = Json.Int(d, "roll"), fizz = Json.Int(d, "fizz"), pop = Json.Int(d, "pop"), fuse = Json.Int(d, "fuse"), apart = Json.Num(d, "apart", 1) },
                deck = new DeckSpec { card = Json.Str(k, "card"), joker = Json.Str(k, "joker"), low = Json.Num(k, "low", 1), high = Json.Num(k, "high", 1) },
                slot = new SlotSpec { move = Json.Str(s, "move"), win = Json.Str(s, "win"), lose = Json.Str(s, "lose"), pull = Json.Int(s, "pull"), stop = Json.Int(s, "stop"), hits = Json.Int(s, "hits", 5) },
                brolly = new BrollySpec { frames = Json.Int(u, "frames"), fall = Json.Num(u, "fall", 1), drift = Json.Num(u, "drift", 1) },
                barrage = new DeckBarrage { move = Json.Str(b, "move"), shot = Json.Str(b, "shot"), end = Json.Str(b, "end"), from = Json.Int(b, "from"), count = Json.Int(b, "count"), last = Json.Int(b, "last"), ring = Json.Num(b, "ring"), spread = Json.Num(b, "spread") },
                wheel = new WheelSpec { move = Json.Str(w, "move"), from = Json.Int(w, "from"), to = Json.Int(w, "to"), reach = Json.Num(w, "reach"), high = Json.Num(w, "high"), pull = Json.Num(w, "pull") },
                junkShots = (Json.Arr(o, "junkShots") ?? new List<object>()).ConvertAll(x => (string)x),
            };
        }
    }
    // They stop at age `roll`; then `fizz` frames to the bang, `pop` to the cards, or `fuse` to the big die. The second's thrown `apart` x as fast.
    public class DiceSpec { public string shot, boom, card, big; public int roll, fizz, pop, fuse; public double apart; }
    // A two does `low` x the card's damage, an ace `high` x.
    public class DeckSpec { public string card, joker; public double low, high; }
    public class SlotSpec { public string move, win, lose; public int pull, stop, hits; }
    public class BrollySpec { public int frames; public double fall, drift; }
    public class DeckBarrage { public string move, shot, end; public int from, count, last; public double ring, spread; }
    public class WheelSpec { public string move; public int from, to; public double reach, high, pull; }

    // Cairn's kit (Engine/Cairn.cs says what each is for).
    public class CairnSpec
    {
        public CrystalBar bar;
        public GeodeSpec geode;
        public ShardSpec shard;
        public PlatingSpec plating;
        public CairnTurret turret;
        public static CairnSpec From(object o)
        {
            if (o == null) return null;
            object b = Json.Obj(o, "bar"), g = Json.Obj(o, "geode"), s = Json.Obj(o, "shard"), p = Json.Obj(o, "plating"), t = Json.Obj(o, "turret");
            return new CairnSpec
            {
                bar = new CrystalBar
                {
                    full = Json.Num(b, "full", 100), start = Json.Num(b, "start"), perSecond = Json.Num(b, "perSecond"), geode = Json.Int(b, "geode", 1), pause = Json.Int(b, "pause"),
                    perDamage = Json.Num(b, "perDamage"), least = Json.Num(b, "least"), most = Json.Num(b, "most"),
                },
                geode = new GeodeSpec { into = Json.Str(g, "in"), hold = Json.Str(g, "hold"), outMove = Json.Str(g, "out"), ready = Json.Int(g, "ready") },
                shard = new ShardSpec { least = Json.Num(s, "least"), weak = Json.Num(s, "weak") },
                plating = new PlatingSpec { frames = Json.Int(p, "frames"), armor = Json.Num(p, "armor") },
                turret = new CairnTurret
                {
                    aim = Json.Str(t, "aim"), end = Json.Str(t, "end"), shot = Json.Str(t, "shot"), frames = Json.Int(t, "frames"), every = Json.Int(t, "every", 20), count = Json.Int(t, "count", 1),
                    arc = Json.Num(t, "arc", 180), turn = Json.Num(t, "turn"), spread = Json.Num(t, "spread"), outBy = Json.Num(t, "out"), up = Json.Num(t, "up"),
                },
            };
        }
    }
    // What a move takes off his bar: `cost` (`most` > 0: up to that, the longer it's charged; charge: a quarter of it uncharged). For all of it,
    // `add` more damage; `least`: the share of its height a "boost" has with none.
    public class CrystalCost { public double cost, most, add, least; public bool charge; }
    // The bar: `start` on a new stock; perSecond more a second, `geode` x that in his shell. A blow takes perDamage for each percent, least..most, and stops it for `pause` frames.
    public class CrystalBar { public double full, start, perSecond, perDamage, least, most; public int geode, pause; }
    public class GeodeSpec { public string into, hold, outMove; public int ready; }
    // The smallest shard, as a share of the whole one (ProjectileDef: r, its hitbox's dmg), and what that does.
    public class ShardSpec { public double least, weak; }
    public class PlatingSpec { public int frames; public double armor; }
    public class CairnTurret { public string aim, end, shot; public int frames, every, count; public double arc, turn, spread, outBy, up; }

    // Kurenai's kit (Engine/Kurenai.cs says what each is for).
    public class KurenaiSpec
    {
        public StepSpec step;
        public FoxSpec fox;
        public ClonesSpec clones;
        public SpiritSpec spirit;
        public MoonSpec moon;
        public GhostSpec ghost;
        public static KurenaiSpec From(object o)
        {
            if (o == null) return null;
            object s = Json.Obj(o, "step"), x = Json.Obj(o, "fox"), c = Json.Obj(o, "clones"), p = Json.Obj(o, "spirit"), m = Json.Obj(o, "moon"), g = Json.Obj(o, "ghost");
            return new KurenaiSpec
            {
                moon = new MoonSpec { hold = Json.Str(m, "hold"), cut = Json.Str(m, "cut"), shot = Json.Str(m, "shot"), whole = Json.Str(m, "whole"), full = Json.Int(m, "full", 1), gain = Json.Int(m, "gain", 1), from = Json.Int(m, "from"), at = Json.Int(m, "at"), least = Json.Num(m, "least", 1), slow = Json.Num(m, "slow", 1) },
                ghost = new GhostSpec { back = Json.Num(g, "back"), up = Json.Num(g, "up"), reach = Json.Num(g, "reach"), share = Json.Num(g, "share", 1), rest = Json.Num(g, "rest", 1), call = Json.Str(g, "call"), tap = Json.Int(g, "tap"), hold = Json.Int(g, "hold"), after = Json.Int(g, "after"), stay = Json.Int(g, "stay"), cost = Json.Int(g, "cost") },
                step = new StepSpec { first = Json.Str(s, "first"), cut = Json.Str(s, "cut"), from = Json.Int(s, "from"), again = Json.Int(s, "again"), to = Json.Int(s, "to"), uses = Json.Int(s, "uses", 1), copy = Json.Int(s, "copy"), speed = Json.Num(s, "speed") },
                fox = new FoxSpec { move = Json.Str(x, "move"), reach = Json.Num(x, "reach") },
                clones = new ClonesSpec { shots = Json.Arr(c, "shots").ConvertAll(q => (string)q), heights = Json.Arr(c, "heights").ConvertAll(q => System.Convert.ToDouble(q)), every = Json.Int(c, "every"), back = Json.Num(c, "back") },
                spirit = new SpiritSpec { frames = Json.Int(p, "frames"), echo = Json.Int(p, "echo"), haste = Json.Num(p, "haste"), reach = Json.Num(p, "reach", 1), share = Json.Num(p, "share") },
            };
        }
    }
    // Special again from..to (from `again` in a later dash): `cut`, up to `uses` times. copy: frames the copy she leaves stands there (view).
    public class StepSpec { public string first, cut; public int from, again, to, uses, copy; public double speed; }
    public class FoxSpec { public string move; public double reach; }
    public class ClonesSpec { public List<string> shots; public List<double> heights; public int every; public double back; }
    // Her sword's charge: `hold` gathers `gain` a frame, first at frame `from`, and at `at` it's either held on or let go: let go with power
    // from before in it, she's into `cut`, which sends `shot` (from `least` of its power and `slow` of its speed up), or `whole` when it's `full`.
    public class MoonSpec { public string hold, cut, shot, whole; public int full, gain, from, at; public double least, slow; }
    // Her ghost: `back` behind her and `up`; it steps `reach` in front of her to strike, worth `share`; free again `rest` of the way through a move,
    // and it stands where it struck for `stay` frames. `call` brings it out. Pressed again with it out and let go by `hold` (from `tap` on): the two of them
    // change places, for `cost` of the power, and she goes on from frame `after` of the move. Held on: it goes back.
    public class GhostSpec { public string call; public int tap, hold, after, stay, cost; public double back, up, reach, share, rest; }
    public class SpiritSpec { public int frames, echo; public double haste, reach, share; }

    // Maverick's kit (Engine/Maverick.cs says what each is for).
    public class MaverickSpec
    {
        public int bombs, reload, glideFrames, swoopFrom, swoopTo; // the rack, frames a bomb takes; the glide; when in his swoop he can let one go
        public double altPer, altMost, glideFall;
        public string bomb, dropMove, swoopMove; // the shot out of the rack (its ring); the move that drops them in the air; the swoop
        public MoveEvent swoopBomb;
        public CarpetSpec carpet;
        public static MaverickSpec From(object o)
        {
            if (o == null) return null;
            object r = Json.Obj(o, "rack"), a = Json.Obj(o, "alt"), g = Json.Obj(o, "glide"), s = Json.Obj(o, "swoop"), c = Json.Obj(o, "carpet");
            return new MaverickSpec
            {
                bombs = Json.Int(r, "bombs", 4), reload = Json.Int(r, "reload", 45), bomb = Json.Str(r, "shot"), dropMove = Json.Str(r, "move"),
                altPer = Json.Num(a, "per", 4), altMost = Json.Num(a, "most"), glideFrames = Json.Int(g, "frames"), glideFall = Json.Num(g, "fall", 1),
                swoopMove = Json.Str(s, "move"), swoopFrom = Json.Int(s, "from"), swoopTo = Json.Int(s, "to"),
                swoopBomb = new MoveEvent { t = "bomb", id = Json.Str(r, "shot"), x = Json.NumOpt(s, "x"), y = Json.NumOpt(s, "y") },
                carpet = new CarpetSpec
                {
                    move = Json.Str(c, "move"), count = Json.Int(c, "count", 8), every = Json.Int(c, "every", 8), pair = Json.Int(c, "pair", 3), up = Json.Int(c, "up"), from = Json.Int(c, "from"), drop = Json.Int(c, "drop"),
                    to = Json.Int(c, "to"), down = Json.Int(c, "down"), landed = Json.Int(c, "landed"), rise = Json.Num(c, "rise"), high = Json.Num(c, "high"),
                },
            };
        }
    }
    // Morana's kit (Engine/Morana.cs says what each is for).
    public class MoranaSpec
    {
        public int tank, life, every, least, resin, choke, immune, pinFrames, pinMash;      // frames of gas a life; a puff's life, one every so many frames; the shortest spray; globs a life
        public double r, push, dps, walk, accel, hop, fall, x, y, airX, airY;               // a puff's size, how it leaves the nozzle, what it does a second; how she moves while she sprays, where the nozzle is
        public double maskAt, maskShare, up, down, mark, markDmg, markKb, pinDrop;
        public string fume, fumeEnd, pin, clawR, clawL, needle, off;
        public CloudSpec final;
        public static MoranaSpec From(object o)
        {
            if (o == null) return null;
            object g = Json.Obj(o, "gas"), f = Json.Obj(o, "fume"), m = Json.Obj(o, "mask"), e = Json.Obj(o, "expose"), p = Json.Obj(o, "pin"), c = Json.Obj(o, "final");
            return new MoranaSpec
            {
                tank = Json.Int(g, "tank"), life = Json.Int(g, "life"), r = Json.Num(g, "r"), every = System.Math.Max(1, Json.Int(g, "every", 6)), push = Json.Num(g, "push"), dps = Json.Num(g, "dps"),
                fume = Json.Str(f, "move"), fumeEnd = Json.Str(f, "end"), walk = Json.Num(f, "walk"), accel = Json.Num(f, "accel"), hop = Json.Num(f, "hop"), fall = Json.Num(f, "fall", 1), least = Json.Int(f, "least"),
                x = Json.Num(f, "x"), y = Json.Num(f, "y"), airX = Json.Num(f, "airX"), airY = Json.Num(f, "airY"), resin = Json.Int(o, "resin"),
                maskAt = Json.Num(m, "at"), maskShare = Json.Num(m, "share"), up = Json.Num(e, "up"), down = Json.Num(e, "down"), mark = Json.Num(e, "mark"), markDmg = Json.Num(e, "dmg"), markKb = Json.Num(e, "kb", 1),
                choke = Json.Int(e, "choke"), immune = Json.Int(e, "immune"),
                pin = Json.Str(p, "move"), clawR = Json.Str(p, "clawR"), clawL = Json.Str(p, "clawL"), needle = Json.Str(p, "needle"), off = Json.Str(p, "off"),
                pinFrames = Json.Int(p, "frames"), pinMash = Json.Int(p, "mash"), pinDrop = Json.Num(p, "drop"),
                final = new CloudSpec
                {
                    from = Json.Int(c, "from"), grown = Json.Int(c, "grown"), burst = Json.Int(c, "burst"), shards = Json.Int(c, "shards"), shard = Json.Str(c, "shard"), share = Json.Num(c, "share"), least = Json.Num(c, "least"),
                    up = Json.Num(c, "up"), dps = Json.Num(c, "dps"), dmg = Json.Num(c, "dmg"), angle = Json.Num(c, "angle"), bkb = Json.Num(c, "bkb"), kbg = Json.Num(c, "kbg"),
                },
            };
        }
    }
    // Her Final Smash's cloud, in the move's frames: from `least` across to `share` of the stage's floor (its radius), its middle `up` from her feet; then the blast and the glass.
    public class CloudSpec { public int from, grown, burst, shards; public string shard; public double share, least, up, dps, dmg, angle, bkb, kbg; }
    // Carpet Rollout, in the move's frames: he goes up, comes over from..to with the first of `count` bombs at `drop`: in pairs, `pair`
    // frames apart, one every `every` frames all told; he's down again by `landed`. high: how far up the screen he crosses (0..1).
    public class CarpetSpec { public int After(int i) => every * 2 * (i / 2) + pair * (i % 2); public string move; public int count, every, pair, up, from, drop, to, down, landed; public double rise, high; }
    // Wind straight down from..to: anybody in the air within w to either side and h under him goes down at `push` or faster.
    public class GustSpec
    {
        public int from, to; public double w, h, push;
        public static GustSpec From(object o) => o == null ? null : new GustSpec { from = Json.Int(o, "from"), to = Json.Int(o, "to"), w = Json.Num(o, "w"), h = Json.Num(o, "h"), push = Json.Num(o, "push") };
    }

    // Briggs's kit (Engine/Briggs.cs says what each is for).
    public class BriggsSpec
    {
        public BoulderSpec boulder;
        public CartSpec cart;
        public BurrowSpec burrow;
        public CargoSpec cargo;
        public SinkSpec sink;
        public string ballMove;     // view: this throw's victim is packed into a ball of rock from ballFrom on
        public int ballFrom;
        public static BriggsSpec From(object o)
        {
            if (o == null) return null;
            object b = Json.Obj(o, "boulder"), c = Json.Obj(o, "cart"), u = Json.Obj(o, "burrow"), g = Json.Obj(o, "cargo"), s = Json.Obj(o, "sink"), l = Json.Obj(o, "ball");
            return new BriggsSpec
            {
                boulder = new BoulderSpec
                {
                    ready = Json.Int(b, "ready"), hold = Json.Int(b, "hold"), shot = Json.Str(b, "shot"), move = Json.Str(b, "move"), off = Json.Str(b, "off"), push = Json.Num(b, "push"), gap = Json.Num(b, "gap"),
                    size = Json.Num(b, "size", 1), power = Json.Num(b, "power", 1), grow = Json.Num(b, "grow", 100), slow = Json.Num(b, "slow"), fast = Json.Num(b, "fast"),
                },
                cart = new CartSpec
                {
                    ready = Json.Int(c, "ready"), frames = Json.Int(c, "frames"), air = Json.Int(c, "air", 14), move = Json.Str(c, "move"), outMove = Json.Str(c, "out"), crash = Json.Str(c, "crash"), shot = Json.Str(c, "shot"),
                    speed = Json.Num(c, "speed"), accel = Json.Num(c, "accel"), jump = Json.Num(c, "jump"),
                },
                burrow = new BurrowSpec
                {
                    ready = Json.Int(u, "ready"), land = Json.Int(u, "land"), frames = Json.Int(u, "frames"), min = Json.Int(u, "min"), speed = Json.Num(u, "speed"),
                    move = Json.Str(u, "move"), outMove = Json.Str(u, "out"), dive = Json.Str(u, "dive"), landMove = Json.Str(u, "landMove"),
                },
                cargo = new CargoSpec { move = Json.Str(g, "move"), floor = Json.Int(g, "base"), max = Json.Int(g, "max"), perPercent = Json.Num(g, "perPercent"), armor = Json.Num(g, "armor") },
                sink = new SinkSpec { move = Json.Str(s, "move"), from = Json.Int(s, "from"), to = Json.Int(s, "to"), reach = Json.Num(s, "reach"), pull = Json.Num(s, "pull") },
                ballMove = Json.Str(l, "move"), ballFrom = Json.Int(l, "from"),
            };
        }
    }
    // Neutral special: out of the floor at `ready`; pushed at `push` for up to `hold` frames, its near side `gap` ahead of him; `size` x as big and `power` x
    // as hard after `grow` units of floor; let go, it rolls at slow..fast by how big it is.
    public class BoulderSpec { public int ready, hold; public double push, gap, size, power, grow, slow, fast; public string shot, move, off; }
    public class CartSpec { public int ready, frames, air; public double speed, accel, jump; public string move, outMove, crash, shot; }
    public class BurrowSpec { public int ready, land, frames, min; public double speed; public string move, outMove, dive, landMove; }
    // Up throw: they're in the crate for floor + perPercent x their damage (max at most); a hit of `armor` or less doesn't shake them out.
    public class CargoSpec { public string move; public int floor, max; public double perPercent, armor; }
    public class SinkSpec { public string move; public int from, to; public double reach, pull; }

    // View: a move that swings the chain. Its end goes from a0 to a1 degrees (0 ahead of him; up over his head, or flat round him) between
    // two frames, r out from the hand, let out over the first `grow` frames; `tip`: what's on the end.
    public class ChainArc { public double from, to, a0, a1, r, grow; public bool flat; public string tip; }

    public class LungeSpec
    {
        public string move, into;
        public int at, stop;
        public static LungeSpec From(object o) => o == null ? null : new LungeSpec { move = Json.Str(o, "move"), into = Json.Str(o, "into"), at = Json.Int(o, "at"), stop = Json.Int(o, "stop") };
    }

    public class BarrageSpec
    {
        public int shots, aim;
        public double up, side, turn, length, speed;
        public double[] arc;
        public string leap, hold, dash, dig;
        public static BarrageSpec From(object o) => o == null ? null : new BarrageSpec
        {
            shots = Json.Int(o, "shots", 2), aim = Json.Int(o, "aim", 300), up = Json.Num(o, "up", 78), side = Json.Num(o, "side", 0.6), turn = Json.Num(o, "turn", 3.6), length = Json.Num(o, "length", 150),
            speed = Json.Num(o, "speed", 11), arc = Json.Nums(o, "arc"), leap = Json.Str(o, "leap"), hold = Json.Str(o, "hold"), dash = Json.Str(o, "dash"), dig = Json.Str(o, "dig"),
        };
    }

    public class CharacterDef
    {
        // Smash's jostle strengths follow weight loosely (Pichu 62 -> 1.5, Jigglypuff 68 -> 2.8, Pit 96 -> 5.6, Donkey Kong
        // 127 -> 8.2, King K. Rool 133 -> 9, Bowser 135 -> 10): this line fits them to within about a point.
        public static double JostleFromWeight(double weight) => Math.Max(1.5, Math.Min(10, 1.5 + (weight - 60) * 0.11));

        public string id, name, description, modelProfile, modelStyle;
        public int modelColor, modelAccent;
        public double weight, walkSpeed, walkAccel, initialDash, runSpeed, runAccel, traction, airSpeed, airAccelBase, airAccelAdd,
            airFriction, gravity, maxFall, fastFall, fullHop, shortHop, doubleJump, jumpHSpeed, jumpMomentum, height;
        // gravity and fall cap without Mech.MOVEMENT_PACE (MovementFeel.Use): what launches and specials fall by, so a
        // slower movement pace never changes how far a hit sends someone or how high a special rises
        public double hitGravity, hitMaxFall;
        public double dodgeScale = 1, dodgeSpeed = 1; // roll distances / air dodge speed vs a ~23-unit fighter
        public int dashFrames, doubleJumps;
        public double ecbW, ecbH, ledgeHangX, ledgeHangY, shieldY, shieldR;
        // Jostling (SimWorld.PushFighters): how hard this fighter pushes and resists being pushed (Smash's jostle strength,
        // 1.5 Pichu .. 10 Bowser; data "jostle", else from the weight), and the half-width of its push box (data "jostleW",
        // else ecbW x BODY_PUSH_WIDTH). Set independently of the model's size: a big body doesn't push harder by itself.
        public double jostle, jostleW;
        public List<Hurtbox> hurtboxes = new List<Hurtbox>();
        public Dictionary<string, MoveDef> moves = new Dictionary<string, MoveDef>();
        public Dictionary<string, ProjectileDef> projectiles = new Dictionary<string, ProjectileDef>();
        public Dictionary<string, Dictionary<string, string>> itemMoves = new Dictionary<string, Dictionary<string, string>>();
        public Dictionary<string, int> itemUses = new Dictionary<string, int>();
        public List<ShotDef> shots = new List<ShotDef>(); // Rick's weapon wheel (empty for everyone else)
        public HighSpec high;                                // Donny's high meter (null for everyone else)
        public StudSpec studs;                               // the Lego man's studs and gear (null for everyone else)
        public EndoSpec endo;                                // Freddy's face mask / endoskeleton (null for everyone else)
        public DuoSpec duo;                                  // M&M's: two fighters for one player (null for everyone else)
        public DumplingSpec dumplings;                       // Po's bowl of dumplings (null for everyone else)
        public TrashSpec trash;                              // WALL-E's trash collecting (null for everyone else)
        public WeightsSpec weights;                          // Rock Lee's ankle weights (null for everyone else)
        public SneakersSpec sneakers;                        // Jake's Super Sneakers (null for everyone else)
        public PaintSpec paint;                              // Jake's spray can colours (null for everyone else)
        public GatesSpec gates;                              // Rock Lee's Eight Inner Gates (null for everyone else)
        public EnchantSpec enchant;                          // Club Penguin's Card-Jitsu mallet (null for everyone else)
        public FuelSpec fuel;                                // Brotato's flamethrower fuel (null for everyone else)
        public NinjaSpec ninja;                              // ...his belts and ninja form (null for everyone else)
        public StaminaSpec stamina;                          // Po's energy (null for everyone else)
        public JetSpec jet;                                  // Buzz's jetpack fuel (null for everyone else)
        public JugSpec jug;                                  // Jonesy's chug jug (null for everyone else)
        public BatterySpec battery;                          // Baymax's battery (null for everyone else)
        public TokenSpec tokens;                             // Mr. Monopoly's game tokens (null for everyone else)
        public ChanceSpec chance;                            // ...and his Chance cards
        public BreakerSpec breaker;                          // the fighter's own Circuit Breaker (null: the placeholder blast; Surge.cs)
        public SupersSpec supers;                            // the meter's SUPERS mode moves (null: CLASSIC even in SUPERS mode; Meter.cs)
        public GauntletSpec gauntlets;                       // Darwin's gauntlets (null for everyone else)
        public OverchargeSpec overcharge;                    // Koko's overcharged shots (null for everyone else)
        public WardSpec ward;                                // Darwin's banana shield...
        public BootsSpec boots;                              // ...and his anti-gravity boots
        public EurekaSpec eureka;                            // Darwin's Eureka stacks (null for everyone else)
        public CortexSpec cortex;                            // Darwin's Exposed Cortex weak spot (null for everyone else)
        public double crawlLow = 0.62;                       // his height while crawling, as a share of standing (Kaiser: flat on his belly, 0.42)
        public AnchorSpec anchor;                            // Scourge's anchor on its chain, and him without it (Engine/Scourge.cs)
        public KrakenSpec kraken;                            // ...his Final Smash (Engine/Kraken.cs)
        public RegenSpec regen;                              // ...heals once nobody has hit him for a while
        public ReconSpec recon;                              // Kaiser's Recon Mode and Marks (null for everyone else)
        public DroneSpec drone;                              // ...and his Recon Drone supers
        public GrudgeSpec grudge;                            // Grudge's kit (Engine/Grudge.cs; null for everyone else)
        public Dictionary<string, CpuUse> cpu;               // where a CPU finds each special and super worth using (data/cpu.json)
        public HoneySpec honey;
        public ShrugSpec shrug;
        public ClimbSpec climb;
        public LungeSpec lunge;
        public KroakusSpec kroakus;                          // Master Kroakus's kit (Engine/Kroakus.cs; null for everyone else)
        public BriggsSpec briggs;                            // Briggs's kit (Engine/Briggs.cs; null for everyone else)
        public JackpotSpec jackpot;                          // Jackpot's kit (Engine/Jackpot.cs; null for everyone else)
        public CairnSpec cairn;                              // Cairn's kit (Engine/Cairn.cs; null for everyone else)
        public KurenaiSpec kurenai;                          // Kurenai's kit (Engine/Kurenai.cs)
        public MaverickSpec maverick;                        // Maverick's kit (Engine/Maverick.cs)
        public MoranaSpec morana;                            // Morana's kit (Engine/Morana.cs)
        public FinnSpec finn;                                // Finn's kit (Engine/Finn.cs; null for everyone else)
        public BarrageSpec barrage;
        // How their weight starts, stops and turns (JSON "ground"): brake, how much harder than standing friction they stop once a
        // dash or run is let go; dashRise, frames a dash takes to reach full speed (1: at once; a heavy body pushes off first);
        // runTurn, frames a run takes to turn round (0: mechanics.json's).
        public double brake = 2;
        public int dashRise = 1, runTurnFrames;
        public double crawlSpeed;                            // >0: crouched, the stick crawls him along this fast (Darwin)
        public int hatRespawn = 300;                         // frames a hat item that broke or left the stage takes to drop back on
        public SoulSpec soul;                                // the Knight's SOUL (null for everyone else)
        public PistolSpec rifle;                             // Master Chief's assault rifle: its jab fires (full auto while held) from a
                                                             // 30-round magazine; empty, the jab is the reload (empty)
        public PistolSpec pistol;                            // ...and his flintlock's one shot (null for everyone else); Master Chief's two rockets
        public OvershieldSpec overshield;                    // Master Chief's shield gauge (null for everyone else)
        public HoverSpec hover;                              // Bill Cipher: hold Jump in the air to hang there (null for everyone else)
        public DealSpec deal;                                // ...his contract's offers (null for everyone else)
        public PossessSpec possess;                          // ...his grab on someone he's Bound takes their body (null for everyone else)
        public TerrariaSpec terraria;                        // Terraria Guy's armour, tools, materials, building, chests (null for everyone else; Terraria.cs)
        public FormsSpec forms;                              // Ben 10's Omnitrix: the aliens he turns into (null for everyone else; Omnitrix.cs)
        public string formOf;                                // one of those aliens: the character whose form it is (on the "extras" roster)
        public string focus;                                 // ...his Focus move: shield + special on the ground
        public List<CharmDef> charms = new List<CharmDef>(); // ...the charms he can pick from before a match
        public CharmDef Charm(string id) => id == null ? null : charms.Find(ch => ch.id == id);
        public List<GearProp> buildProps = new List<GearProp>(); // view: props he holds while in build mode (Jonesy's blueprint)
        public bool noGrab;                                  // can't grab
        public string grabCarry;                             // a grab goes straight into this carrying throw move (MoveDef.carry: the gorilla)
        public string grabProp;                              // view: a prop shown while he holds someone (GRAB_HOLD: Crazy Dave's chomper)
        public HoldKey holdAt;                               // where a grabbed victim is held (and pummelled), instead of just in front of him (Sassy: in his hands)
        public bool metal;                                   // a metal body (WALL-E, Freddy): magnets pull on it (WALL-E's magnet grab)
        public bool copiesHits;                              // the crewmate: the last attack that hit him is kept (Fighter.copied) for his side special
        public List<string> hiddenBones = new List<string>(); // view: bones shrunk away except while a move shows them (the crewmate's tongue)
        public List<string> handBones = new List<string>(); // view: bones only shown while he's using his hands (a move, a grab, a ledge): the crewmate's floating hands
        public List<string> handsHideIn = new List<string>(); // view: ...but not during these moves (his eye laser, his tongue stab: no hands in them)
        public List<string> fistBones = new List<string>(), fistIn = new List<string>(); // view: during the fistIn moves his fistBones (hidden
                                                                                       // bones) show in place of his handBones: fists, not open hands
        public string solidMesh, openMesh, openBone;      // view: solidMesh shown in place of openMesh while openBone is at rest (the crewmate's head, seamless until the lid opens)
        public ViewBone mouth;                               // view: how his mouth opens (the crewmate's lid), for copied moves whose owner opens a jaw
        public string hatBone;                               // a hat on its own bone (Perry's fedora): hidden while it's thrown
        public string hatItem;                               // ...that, not caught, lies on the stage as this item (Pops' top hat, like K. Rool's crown)
        public List<string> hatHideIn = new List<string>();  // ...and during these moves (taken off)
        public string ropeBone = "handslot.l";               // view: the hand a grappling hook's rope comes from
        // Moves that change with gear (the Lego man): gearMoves[move] = [(tags, move)], the first whose tags
        // ("sword", "grapple", "bricks", "blaster", "onearm", joined with +) are all active is used.
        public Dictionary<string, List<(string[] tags, string move)>> gearMoves = new Dictionary<string, List<(string[], string)>>();

        // A move by id; "@<character>:<move>" is another fighter's move (the crewmate replaying an attack that hit him),
        // sized to this body (MoveDef.Scaled, by the two heights) and kept.
        readonly Dictionary<string, MoveDef> borrowed = new Dictionary<string, MoveDef>();

        public MoveDef Move(string id)
        {
            if (id == null) return null;
            if (moves.TryGetValue(id, out var m)) return m;
            if (id.StartsWith("itemThrow") && StageItems.Move(id) is MoveDef away) return away; // (everyone's: StageItems.cs)
            if (borrowed.TryGetValue(id, out m)) return m;
            int c = id.Length > 1 && id[0] == '@' ? id.IndexOf(':') : -1;
            if (c <= 1 || !GameData.Characters.TryGetValue(id.Substring(1, c - 1), out var other)) return null;
            m = other.Move(id.Substring(c + 1));
            if (m != null && other != this && other.height > 0 && Math.Abs(other.height - height) > 1e-9) m = m.Scaled(height / other.height);
            borrowed[id] = m;
            return m;
        }

        // The character a move id belongs to (another fighter's, for "@<character>:<move>").
        public CharacterDef MoveOwner(string id)
        {
            int c = id != null && id.Length > 1 && id[0] == '@' ? id.IndexOf(':') : -1;
            return c > 1 && GameData.Characters.TryGetValue(id.Substring(1, c - 1), out var other) ? other : this;
        }

        public static CharacterDef From(object o)
        {
            var c = new CharacterDef
            {
                id = Json.Str(o, "id"), name = Json.Str(o, "name"), description = Json.Str(o, "description"),
                weight = Json.Num(o, "weight"), walkSpeed = Json.Num(o, "walkSpeed"), walkAccel = Json.Num(o, "walkAccel"),
                initialDash = Json.Num(o, "initialDash"), dashFrames = Json.Int(o, "dashFrames"), runSpeed = Json.Num(o, "runSpeed"),
                runAccel = Json.Num(o, "runAccel"), traction = Json.Num(o, "traction"), airSpeed = Json.Num(o, "airSpeed"),
                airAccelBase = Json.Num(o, "airAccelBase"), airAccelAdd = Json.Num(o, "airAccelAdd"), airFriction = Json.Num(o, "airFriction"),
                gravity = Json.Num(o, "gravity"), maxFall = Json.Num(o, "maxFall"), fastFall = Json.Num(o, "fastFall"),
                fullHop = Json.Num(o, "fullHop"), shortHop = Json.Num(o, "shortHop"), doubleJump = Json.Num(o, "doubleJump"),
                doubleJumps = Json.Int(o, "doubleJumps"), jumpHSpeed = Json.Num(o, "jumpHSpeed"), jumpMomentum = Json.Num(o, "jumpMomentum"),
                height = Json.Num(o, "height"), shieldY = Json.Num(o, "shieldY"), shieldR = Json.Num(o, "shieldR"),
                dodgeScale = Json.Num(o, "dodgeScale", 1), dodgeSpeed = Json.Num(o, "dodgeSpeed", 1),
            };
            c.hitGravity = c.gravity; // (until MovementFeel.Use sets the match's)
            c.hitMaxFall = c.maxFall;
            var ecb = Json.Obj(o, "ecb");
            c.ecbW = Json.Num(ecb, "w");
            c.ecbH = Json.Num(ecb, "h");
            c.jostle = Json.Num(o, "jostle", JostleFromWeight(c.weight));
            c.jostleW = Json.Num(o, "jostleW", c.ecbW * Mech.BODY_PUSH_WIDTH);
            var lh = Json.Obj(o, "ledgeHang");
            c.ledgeHangX = Json.Num(lh, "x");
            c.ledgeHangY = Json.Num(lh, "y");
            foreach (var h in Json.Arr(o, "hurtboxes"))
                c.hurtboxes.Add(new Hurtbox { x1 = Json.Num(h, "x1"), y1 = Json.Num(h, "y1"), x2 = Json.Num(h, "x2"), y2 = Json.Num(h, "y2"), r = Json.Num(h, "r") });
            var model = Json.Obj(o, "model");
            if (model != null)
            {
                c.modelProfile = Json.Str(model, "profile");
                c.modelStyle = Json.Str(model, "style");
                c.modelColor = (int)Json.Num(model, "color");
                c.modelAccent = (int)Json.Num(model, "accent");
            }
            foreach (var kv in Json.Obj(o, "moves")) c.moves[kv.Key] = MoveDef.From(kv.Key, kv.Value);
            var projs = Json.Obj(o, "projectiles");
            if (projs != null)
                foreach (var kv in projs)
                    c.projectiles[kv.Key] = new ProjectileDef
                    {
                        id = kv.Key, speed = Json.Num(kv.Value, "speed"), life = Json.Int(kv.Value, "life"), gravity = Json.Num(kv.Value, "gravity"),
                        r = Json.Num(kv.Value, "r"), hitbox = HitboxDef.From(Json.Obj(kv.Value, "hitbox")), color = (int)Json.Num(kv.Value, "color"),
                        visual = Json.Str(kv.Value, "visual"), visualY = Json.Num(kv.Value, "visualY"), smokeTrail = Json.Bool(kv.Value, "smokeTrail"),
                        vy = Json.Num(kv.Value, "vy"), noRecharge = Json.Bool(kv.Value, "noRecharge"), explode = Json.Num(kv.Value, "explode"),
                        puddle = Json.Obj(kv.Value, "puddle") is object pu ? new PuddleSpec { w = Json.Num(pu, "w"), life = Json.Int(pu, "life"), kind = Json.Str(pu, "kind") } : null,
                        burst = Json.Str(kv.Value, "burst"), pierce = Json.Bool(kv.Value, "pierce"),
                        hitFrames = Json.Int(kv.Value, "hitFrames"),
                        item = Json.Str(kv.Value, "item"),
                        returnAt = Json.Int(kv.Value, "returnAt"), returnSpeed = Json.Num(kv.Value, "returnSpeed"), returnAfterHit = Json.Int(kv.Value, "returnAfterHit"),
                        anchor = Json.Bool(kv.Value, "anchor"), rebound = Json.Bool(kv.Value, "rebound"), reach = Json.Num(kv.Value, "reach"), reach2 = Json.Num(kv.Value, "reach2"),
                        taut = Json.Num(kv.Value, "taut"), tautPull = Json.Num(kv.Value, "tautPull"), homeAt = Json.Int(kv.Value, "homeAt"),
                        rope = Json.Bool(kv.Value, "rope"), pullMove = Json.Str(kv.Value, "pullMove"),
                        inert = Json.Bool(kv.Value, "inert"), sits = Json.Bool(kv.Value, "sits"), fuse = Json.Bool(kv.Value, "fuse"), sound = Json.Str(kv.Value, "sound"), spawnY = Json.Num(kv.Value, "spawnY"),
                        block = Json.Obj(kv.Value, "block") is object bk ? new BlockSpec { w = Json.Num(bk, "w"), h = Json.Num(bk, "h"), life = Json.Int(bk, "life") } : null,
                        cloneMove = Json.Str(kv.Value, "cloneMove"), untilFrame = Json.Int(kv.Value, "untilFrame"), cloneStage = Json.Int(kv.Value, "cloneStage"),
                        rolls = Json.Bool(kv.Value, "rolls"), round = Json.Bool(kv.Value, "round"), bounces = Json.Int(kv.Value, "bounces"), hitsAll = Json.Bool(kv.Value, "hitsAll"), armAt = Json.Int(kv.Value, "armAt"),
                        powerPerSec = Json.Num(kv.Value, "powerPerSec", 0.4), speedPerSec = Json.Num(kv.Value, "speedPerSec", 0.35), grow = Json.Bool(kv.Value, "grow"),
                        runBack = Json.Num(kv.Value, "runBack"), afterBounce = Json.Num(kv.Value, "afterBounce", 1),
                        rehitEvery = Json.Int(kv.Value, "rehitEvery"), shrink = Json.Num(kv.Value, "shrink"), pad = Json.Num(kv.Value, "pad"),
                        trigger = Json.Int(kv.Value, "trigger", -1), deployFor = Json.Int(kv.Value, "deployFor"), rearm = Json.Int(kv.Value, "rearm"),
                        mine = Json.Bool(kv.Value, "mine"), armAfter = Json.Int(kv.Value, "armAfter"), friction = Json.Num(kv.Value, "friction"), itemHp = Json.Num(kv.Value, "itemHp"),
                        itemLife = Json.Int(kv.Value, "itemLife"), itemThrows = Json.Int(kv.Value, "itemThrows"), sticks = Json.Bool(kv.Value, "sticks"), drift = Json.Num(kv.Value, "drift"), detonates = Json.Bool(kv.Value, "detonates"), landBurst = Json.Bool(kv.Value, "landBurst"), landedInert = Json.Bool(kv.Value, "landedInert"), stickBurst = Json.Str(kv.Value, "stickBurst"),
                        steer = Json.Num(kv.Value, "steer"), returnOnHit = Json.Bool(kv.Value, "returnOnHit"),
                        hops = Json.Int(kv.Value, "hops"), hopVy = Json.Num(kv.Value, "hopVy"), latch = Json.Str(kv.Value, "latch"),
                        homeBound = Json.Num(kv.Value, "homeBound"), deal = Json.Bool(kv.Value, "deal"),
                        homing = Json.Num(kv.Value, "homing"), hitFrom = Json.Int(kv.Value, "hitFrom"), kickable = Json.Bool(kv.Value, "kickable"),
                        accelX = Json.Num(kv.Value, "accelX"), wave = Json.Num(kv.Value, "wave"), waveRate = Json.Num(kv.Value, "waveRate", 0.2), bounceK = Json.Num(kv.Value, "bounceK", 0.55), chip = Json.Num(kv.Value, "chip"), chipLeast = Json.Num(kv.Value, "chipLeast"), vanishAtPeak = Json.Bool(kv.Value, "vanishAtPeak"),
                        peakAge = Json.Int(kv.Value, "peakAge"), peakWidth = Json.Num(kv.Value, "peakWidth", 1), peakMin = Json.Num(kv.Value, "peakMin", 1),
                        rareBurst = Json.Str(kv.Value, "rareBurst"), rareChance = Json.Num(kv.Value, "rareChance"),
                        dome = Json.Num(kv.Value, "dome"), domeAt = Json.Int(kv.Value, "domeAt"), push = Json.Num(kv.Value, "push"),
                        wander = Json.Num(kv.Value, "wander"), wanderHop = Json.Num(kv.Value, "wanderHop"), chase = Json.Num(kv.Value, "chase"),
                        nudge = Json.Num(kv.Value, "nudge"),
                        reflect = !Json.Has(kv.Value, "reflect") || Json.Bool(kv.Value, "reflect"), noSpawnInWall = Json.Bool(kv.Value, "noSpawnInWall"), single = Json.Bool(kv.Value, "single"), hatBreaks = Json.Bool(kv.Value, "hatBreaks"), fuel = Json.Bool(kv.Value, "fuel"),
                        turret = Json.Obj(kv.Value, "turret") is object tu ? new TurretSpec { first = Json.Int(tu, "first", 30), every = Json.Int(tu, "every", 45),
                            shots = Json.Arr(tu, "shots")?.ConvertAll(x => (string)x) ?? new List<string>(), mx = Json.Num(tu, "mx"), my = Json.Num(tu, "my") } : null,
                        fragile = Json.Bool(kv.Value, "fragile"), fragileOwn = Json.Bool(kv.Value, "fragileOwn"), brokenWait = Json.Int(kv.Value, "brokenWait"), healOwner = Json.Num(kv.Value, "healOwner"),
                    };
            // Held items that swap attacks (the Lego man's sword): itemMoves[item][move] = move, itemUses[item] = swings.
            var im = Json.Obj(o, "itemMoves");
            if (im != null)
                foreach (var kv in im)
                {
                    var map = new Dictionary<string, string>();
                    foreach (var m in Json.Obj(im, kv.Key)) map[m.Key] = (string)m.Value;
                    c.itemMoves[kv.Key] = map;
                }
            var iu = Json.Obj(o, "itemUses");
            if (iu != null) foreach (var kv in iu) c.itemUses[kv.Key] = (int)(double)kv.Value;
            var shots = Json.Arr(o, "shots");
            if (shots != null)
                foreach (var sh in shots)
                    c.shots.Add(new ShotDef
                    {
                        id = Json.Str(sh, "id"), name = Json.Str(sh, "name"), move = Json.Str(sh, "move"), dir = Json.Str(sh, "dir"),
                        cost = Json.Num(sh, "cost"), gain = Json.Num(sh, "gain"), regen = Json.Num(sh, "regen"), color = (int)Json.Num(sh, "color"),
                    });
            var tr = Json.Obj(o, "trash");
            if (tr != null)
                c.trash = new TrashSpec
                {
                    need = Json.Int(tr, "need", 3), max = Json.Int(tr, "max", 4), life = Json.Int(tr, "life", 600),
                    kinds = Json.Arr(tr, "kinds")?.ConvertAll(x => (string)x) ?? new List<string>(),
                };
            var wt = Json.Obj(o, "weights");
            if (wt != null)
                c.weights = new WeightsSpec { frames = Json.Int(wt, "frames", 720), cooldown = Json.Int(wt, "cooldown", 480), haste = Json.Num(wt, "haste"), kbMult = Json.Num(wt, "kbMult", 1) };
            var hv = Json.Obj(o, "hover");
            if (hv != null) c.hover = new HoverSpec { frames = Json.Int(hv, "frames", 90), drift = Json.Num(hv, "drift", 0.7) };
            var dl = Json.Obj(o, "deal");
            if (dl != null)
            {
                c.deal = new DealSpec { bound = Json.Int(dl, "bound", 480), life = Json.Int(dl, "life", 240) };
                foreach (var of in Json.Arr(dl, "offers") ?? new List<object>())
                    c.deal.offers.Add(new DealOffer { id = Json.Str(of, "id"), name = Json.Str(of, "name"), effect = Json.Str(of, "effect"), v = Json.Num(of, "v"), self = Json.Num(of, "self") });
            }
            if (Json.Obj(o, "terraria") is object tj)
            {
                var ts = new TerrariaSpec();
                double[] D(string k, double[] d) { var a = Json.Arr(tj, k); return a == null ? d : a.ConvertAll(x => (double)x).ToArray(); }
                int[] I(string k, int[] d) { var a = Json.Arr(tj, k); return a == null ? d : a.ConvertAll(x => (int)(double)x).ToArray(); }
                ts.armorCut = D("armorCut", ts.armorCut); ts.armorCost = I("armorCost", ts.armorCost); ts.kitCost = I("kitCost", ts.kitCost); ts.uses = I("uses", ts.uses);
                ts.mineFrames = I("mineFrames", ts.mineFrames); ts.odds = D("odds", ts.odds); ts.caps = I("caps", ts.caps); ts.start = I("start", ts.start);
                ts.swordCost = Json.Int(tj, "swordCost", 2); ts.pickCost = Json.Int(tj, "pickCost", 3); ts.hatchetCost = Json.Int(tj, "hatchetCost", 1);
                ts.repairWood = Json.Int(tj, "repairWood", 1); ts.blockMax = Json.Int(tj, "blockMax", 6); ts.blockEvery = Json.Int(tj, "blockEvery", 12);
                ts.blockLife = Json.Int(tj, "blockLife", 480); ts.blockHp = Json.Int(tj, "blockHp", 12); ts.blockSize = Json.Num(tj, "blockSize", 16);
                ts.benchHp = Json.Int(tj, "benchHp", 20); ts.benchRespawn = Json.Int(tj, "benchRespawn", 300); ts.benchReach = Json.Num(tj, "benchReach", 16);
                ts.chestReach = Json.Num(tj, "chestReach", 32); ts.craftFrames = Json.Int(tj, "craftFrames", 45); ts.fuelFrames = Json.Int(tj, "fuelFrames", 54);
                ts.thrust = Json.Num(tj, "thrust", 0.55); ts.riseMax = Json.Num(tj, "riseMax", 3.4); ts.steer = Json.Num(tj, "steer", 0.12); ts.steerMax = Json.Num(tj, "steerMax", 2.2);
                ts.campLife = Json.Int(tj, "campLife", 300); ts.campHeal = Json.Int(tj, "campHeal", 5); ts.campEvery = Json.Int(tj, "campEvery", 60); ts.campReach = Json.Num(tj, "campReach", 44);
                var cw = Json.Arr(tj, "chestWeapons");
                if (cw != null) ts.chestWeapons = cw.ConvertAll(x => (string)x);
                c.terraria = ts;
            }
            c.forms = Json.Obj(o, "forms") is object fo ? new FormsSpec { cycle = Json.Arr(fo, "cycle")?.ConvertAll(x => (string)x) ?? new List<string>() } : null;
            c.formOf = Json.Str(o, "formOf");
            var ps = Json.Obj(o, "possess");
            if (ps != null)
            {
                c.possess = new PossessSpec { frames = Json.Int(ps, "frames", 90), mash = Json.Int(ps, "mash", 6), hits = Json.Int(ps, "hits", 3), dmg = Json.Num(ps, "dmg", 4),
                    move = Json.Str(ps, "move"), outMove = Json.Str(ps, "out") };
                var pth = Json.Obj(ps, "throws");
                if (pth != null) foreach (var kv in pth) c.possess.throws[kv.Key] = (string)kv.Value;
            }
            var sn = Json.Obj(o, "sneakers");
            if (sn != null)
                c.sneakers = new SneakersSpec { frames = Json.Int(sn, "frames", 300), cooldown = Json.Int(sn, "cooldown", 600), haste = Json.Num(sn, "haste"),
                                                jump = Json.Num(sn, "jump", 1), kbMult = Json.Num(sn, "kbMult", 1) };
            var pt = Json.Obj(o, "paint");
            if (pt != null)
                c.paint = new PaintSpec { colors = Json.Arr(pt, "colors")?.ConvertAll(x => (int)(double)x) ?? new List<int>(), every = Json.Int(pt, "every", 40) };
            var fu0 = Json.Obj(o, "fuel");
            if (fu0 != null) c.fuel = new FuelSpec { use = Json.Num(fu0, "use", 0.02), regen = Json.Num(fu0, "regen", 0.004), min = Json.Num(fu0, "min", 0.3), move = Json.Str(fu0, "move") };
            var en0 = Json.Obj(o, "enchant");
            if (en0 != null)
                c.enchant = new EnchantSpec
                {
                    cycle = Json.Arr(en0, "cycle")?.ConvertAll(x => (string)x) ?? new List<string>(), fireDmg = Json.Num(en0, "fireDmg", 4),
                    waterKb = Json.Num(en0, "waterKb", 1.25), waterFlat = Json.Num(en0, "waterFlat", 0.6), snowSlow = Json.Int(en0, "snowSlow", 150),
                    burnFrames = Json.Int(en0, "burnFrames"), burnDps = Json.Num(en0, "burnDps"), wetFrames = Json.Int(en0, "wetFrames"),
                    slideFrames = Json.Int(en0, "slideFrames"), slick = Json.Num(en0, "slick", 0.25), keep = Json.Bool(en0, "keep"),
                    flameUse = Json.Num(en0, "flameUse", 0.012), flameRegen = Json.Num(en0, "flameRegen", 0.006), flameMin = Json.Num(en0, "flameMin", 0.35),
                };
            var nj = Json.Obj(o, "ninja");
            if (nj != null)
                c.ninja = new NinjaSpec { beltNames = Json.Arr(nj, "beltNames")?.ConvertAll(x => (string)x) ?? new List<string>(), frames = Json.Int(nj, "frames", 1200) };
            var ga = Json.Obj(o, "gates");
            if (ga != null)
                c.gates = new GatesSpec
                {
                    max = Json.Int(ga, "max", 4), openFrames = Json.Int(ga, "openFrames", 40), closeFrames = Json.Int(ga, "closeFrames", 30),
                    drain = Json.Num(ga, "drain", 1), dmg = Json.Num(ga, "dmg", 0.1), haste = Json.Num(ga, "haste", 0.08),
                };
            var du = Json.Obj(o, "dumplings");
            if (du != null)
                c.dumplings = new DumplingSpec { count = Json.Int(du, "count"), move = Json.Str(du, "move"), bowl = Json.Str(du, "bowl"), food = Json.Str(du, "food"), foodLife = Json.Int(du, "foodLife", 600) };
            var sa = Json.Obj(o, "stamina");
            if (sa != null)
                c.stamina = new StaminaSpec
                {
                    max = Json.Num(sa, "max", 100), cost = Json.Num(sa, "cost"), tiredAt = Json.Num(sa, "tiredAt"), tiredDmg = Json.Num(sa, "tiredDmg", 1),
                    slow = Json.Int(sa, "slow"), passOut = Json.Int(sa, "passOut"), wake = Json.Num(sa, "wake"), eat = Json.Num(sa, "eat"),
                    eatBonus = Json.Num(sa, "eatBonus"), eatMax = Json.Num(sa, "eatMax"),
                };
            var je = Json.Obj(o, "jet");
            if (je != null)
                c.jet = new JetSpec { max = Json.Num(je, "max", 100), groundRegen = Json.Num(je, "groundRegen"), airRegen = Json.Num(je, "airRegen"), delay = Json.Int(je, "delay") };
            var jg = Json.Obj(o, "jug");
            if (jg != null) c.jug = new JugSpec { max = Json.Num(jg, "max", 300), heal = Json.Num(jg, "heal", 0.1) };
            var bt = Json.Obj(o, "battery");
            if (bt != null)
                c.battery = new BatterySpec { max = Json.Num(bt, "max", 100), cost = Json.Num(bt, "cost"), emptyDmg = Json.Num(bt, "emptyDmg", 1), emptySlow = Json.Int(bt, "emptySlow") };
            var tk = Json.Obj(o, "tokens");
            if (tk != null)
                c.tokens = new TokenSpec
                {
                    kinds = Json.Arr(tk, "kinds")?.ConvertAll(x => (string)x) ?? new List<string>(), every = Json.Int(tk, "every", 42),
                    deploy = Json.Str(tk, "deploy"), proj = Json.Str(tk, "proj"), bone = Json.Str(tk, "bone"), held = Json.Str(tk, "held"),
                };
            var chc = Json.Obj(o, "chance");
            if (chc != null)
            {
                c.chance = new ChanceSpec { empty = Json.Str(chc, "empty") };
                foreach (var cd in Json.Arr(chc, "cards") ?? new List<object>())
                    c.chance.cards.Add(new ChanceCard
                    {
                        id = Json.Str(cd, "id"), name = Json.Str(cd, "name"), effect = Json.Str(cd, "effect"), proj = Json.Str(cd, "proj"),
                        v = Json.Num(cd, "v"), weight = Json.Num(cd, "weight", 1), frames = Json.Int(cd, "frames"),
                    });
            }
            c.breaker = BreakerSpec.From(Json.Obj(o, "breaker"));
            var sup = Json.Obj(o, "supers");
            if (sup != null)
            {
                c.supers = new SupersSpec { super1 = Json.Str(sup, "super1"), super2 = Json.Str(sup, "super2"), bars = Json.Int(sup, "bars") };
                var nm = Json.Arr(sup, "names");
                if (nm != null && nm.Count == 3) c.supers.names = new[] { (string)nm[0], (string)nm[1], (string)nm[2] };
            }
            var gau = Json.Obj(o, "gauntlets");
            if (gau != null) c.gauntlets = new GauntletSpec { hits = Json.Int(gau, "hits", 5), mult = Json.Num(gau, "mult", 1.5), leftMove = Json.Str(gau, "leftMove"), breakMult = Json.Num(gau, "breakMult", Json.Num(gau, "mult", 1.5)) };
            c.ward = WardSpec.From(Json.Obj(o, "ward"));
            c.boots = BootsSpec.From(Json.Obj(o, "boots"));
            var ovc = Json.Obj(o, "overcharge");
            c.overcharge = OverchargeSpec.From(ovc);
            var eu = Json.Obj(o, "eureka");
            if (eu != null) c.eureka = new EurekaSpec { max = Json.Int(eu, "max", 3), per = Json.Num(eu, "per", 0.1) };
            var cx = Json.Obj(o, "cortex");
            if (cx != null) c.cortex = new CortexSpec { top = Json.Num(cx, "top", 0.8), mult = Json.Num(cx, "mult", 1.5), stun = Json.Int(cx, "stun", 12) };
            if (Json.Obj(o, "ground") is Dictionary<string, object> gr)
            {
                c.brake = Json.Num(gr, "brake", 2);
                c.dashRise = (int)Json.Num(gr, "dashRise", 1);
                c.runTurnFrames = (int)Json.Num(gr, "runTurn", 0);
            }
            c.crawlSpeed = Json.Num(o, "crawlSpeed");
            c.crawlLow = Json.Num(o, "crawlLow", 0.62);
            c.recon = ReconSpec.From(Json.Obj(o, "recon"));
            c.anchor = AnchorSpec.From(Json.Obj(o, "anchor"));
            c.kraken = KrakenSpec.From(Json.Obj(o, "kraken"));
            c.regen = RegenSpec.From(Json.Obj(o, "regen"));
            c.drone = DroneSpec.From(Json.Obj(o, "drone"));
            c.grudge = GrudgeSpec.From(Json.Obj(o, "grudge"));
            c.honey = HoneySpec.From(Json.Obj(o, "honey"));
            c.shrug = ShrugSpec.From(Json.Obj(o, "shrug"));
            c.climb = ClimbSpec.From(Json.Obj(o, "climb"));
            c.kroakus = KroakusSpec.From(Json.Obj(o, "kroakus"));
            c.briggs = BriggsSpec.From(Json.Obj(o, "briggs"));
            c.finn = FinnSpec.From(Json.Obj(o, "finn"));
            c.cairn = CairnSpec.From(Json.Obj(o, "cairn"));
            c.kurenai = KurenaiSpec.From(Json.Obj(o, "kurenai"));
            c.maverick = MaverickSpec.From(Json.Obj(o, "maverick"));
            c.morana = MoranaSpec.From(Json.Obj(o, "morana"));
            c.jackpot = JackpotSpec.From(Json.Obj(o, "jackpot"));
            c.lunge = LungeSpec.From(Json.Obj(o, "lunge"));
            c.barrage = BarrageSpec.From(Json.Obj(o, "barrage"));
            c.hatRespawn = Json.Int(o, "hatRespawn", 300);
            var so = Json.Obj(o, "soul");
            if (so != null) c.soul = new SoulSpec { max = Json.Num(so, "max", 99), start = Json.Num(so, "start"), perHit = Json.Num(so, "perHit", 11), cost = Json.Num(so, "cost", 33),
                                                    perDamage = Json.Num(so, "perDamage"), hud = Json.Str(so, "hud") };
            var ri = Json.Obj(o, "rifle");
            if (ri != null) c.rifle = new PistolSpec { shots = Json.Int(ri, "shots", 30), move = Json.Str(ri, "move"), empty = Json.Str(ri, "empty"), reload = 0 };
            var pi = Json.Obj(o, "pistol");
            if (pi != null) c.pistol = new PistolSpec { shots = Json.Int(pi, "shots", 1), move = Json.Str(pi, "move"), empty = Json.Str(pi, "empty"), reload = Json.Int(pi, "reload", 180) };
            var os = Json.Obj(o, "overshield");
            if (os != null) c.overshield = new OvershieldSpec { max = Json.Num(os, "max", 100), perDealt = Json.Num(os, "perDealt", 1), perTaken = Json.Num(os, "perTaken", 1),
                                                                armorDmg = Json.Num(os, "armorDmg", 9), frames = Json.Int(os, "frames", 300) };
            c.focus = Json.Str(o, "focus");
            foreach (var ch in Json.Arr(o, "charms") ?? new List<object>())
                c.charms.Add(new CharmDef
                {
                    id = Json.Str(ch, "id"), name = Json.Str(ch, "name"), desc = Json.Str(ch, "desc"), haste = Json.Num(ch, "haste"), reach = Json.Num(ch, "reach", 1),
                    perHit = Json.Num(ch, "perHit"), spellDmg = Json.Num(ch, "spellDmg", 1), spellSize = Json.Num(ch, "spellSize", 1),
                });
            foreach (var g in Json.Arr(o, "buildProps") ?? new List<object>())
                c.buildProps.Add(new GearProp { prop = Json.Str(g, "prop"), bone = Json.Str(g, "bone") });
            c.noGrab = Json.Bool(o, "noGrab");
            c.grabCarry = Json.Str(o, "grabCarry");
            c.grabProp = Json.Str(o, "grabProp");
            var ha = Json.Obj(o, "holdAt");
            if (ha != null) c.holdAt = new HoldKey { x = Json.Num(ha, "x"), y = Json.Num(ha, "y"), vh = Json.Num(ha, "vh") };
            var hi = Json.Obj(o, "high");
            if (hi != null)
                c.high = new HighSpec
                {
                    maxBonus = Json.Num(hi, "maxBonus"), peakBonus = Json.Num(hi, "peakBonus"), peakFrames = Json.Int(hi, "peakFrames"), crashFrames = Json.Int(hi, "crashFrames"),
                    decayPerSecond = Json.Num(hi, "decayPerSecond", 0), decayDelay = Json.Num(hi, "decayDelay", 0),
                };
            var st = Json.Obj(o, "studs");
            if (st != null)
            {
                var ss = new StudSpec
                {
                    perDamage = Json.Num(st, "perDamage", 4), helmet = Json.Num(st, "helmet", 1), brickTier = Json.Int(st, "brickTier", 3),
                    brickCooldown = Json.Int(st, "brickCooldown", 40), armRespawn = Json.Int(st, "armRespawn", 300), brickCost = Json.Num(st, "brickCost", 0),
                    armBone = Json.Str(st, "armBone"), armItem = Json.Str(st, "armItem"),
                    brickHit = Json.Obj(st, "brickHit") is object bh ? HitboxDef.From(bh) : null,
                };
                var tiers = Json.Arr(st, "tiers");
                if (tiers != null) ss.tiers = tiers.ConvertAll(t => (int)(double)t).ToArray();
                var gp = Json.Arr(st, "props");
                if (gp != null)
                    foreach (var g in gp)
                    {
                        var prop = new GearProp { prop = Json.Str(g, "prop"), bone = Json.Str(g, "bone"), tier = Json.Int(g, "tier") };
                        var hide = Json.Arr(g, "hideIn");
                        if (hide != null) foreach (var h in hide) prop.hideIn.Add((string)h);
                        ss.props.Add(prop);
                    }
                c.studs = ss;
            }
            var dd = Json.Obj(o, "duo");
            if (dd != null)
                c.duo = new DuoSpec
                {
                    leader = Json.Str(dd, "leader", "Red"), partner = Json.Str(dd, "partner", "Yellow"),
                    partnerProfile = Json.Str(dd, "partnerProfile"),
                    gap = Json.Num(dd, "gap", 18), follow = Json.Num(dd, "follow", 16),
                    range = Json.Num(dd, "range", 70), rangeY = Json.Num(dd, "rangeY", 45),
                    jumpAfter = Json.Int(dd, "jumpAfter", 4), regroup = Json.Num(dd, "regroup", 260),
                };
            var en = Json.Obj(o, "endo");
            if (en != null)
            {
                c.endo = new EndoSpec
                {
                    item = Json.Str(en, "item"), proj = Json.Str(en, "proj"),
                    maskBone = Json.Str(en, "maskBone"), endoBone = Json.Str(en, "endoBone"), jawBone = Json.Str(en, "jawBone"),
                };
                foreach (var v in Json.Arr(en, "stages") ?? new List<object>()) c.endo.stages.Add((double)v);
                foreach (var v in Json.Arr(en, "dmgMult") ?? new List<object>()) c.endo.dmgMult.Add((double)v);
                foreach (var v in Json.Arr(en, "parts") ?? new List<object>()) c.endo.parts.Add((string)v);
                foreach (var v in Json.Arr(en, "jawIn") ?? new List<object>()) c.endo.jawIn.Add((string)v);
                c.endo.blast = Json.Str(en, "blast");
                var pcs = Json.Obj(en, "pieces");
                if (pcs != null)
                    foreach (var kv in pcs)
                    {
                        var l = new List<string>();
                        foreach (var v in Json.Arr(pcs, kv.Key)) l.Add((string)v);
                        c.endo.pieces[kv.Key] = l;
                    }
            }
            c.copiesHits = Json.Bool(o, "copiesHits");
            c.metal = Json.Bool(o, "metal");
            foreach (var hb in Json.Arr(o, "hiddenBones") ?? new List<object>()) c.hiddenBones.Add((string)hb);
            foreach (var hb in Json.Arr(o, "handBones") ?? new List<object>()) c.handBones.Add((string)hb);
            foreach (var hide in Json.Arr(o, "handsHideIn") ?? new List<object>()) c.handsHideIn.Add((string)hide);
            foreach (var fb in Json.Arr(o, "fistBones") ?? new List<object>()) c.fistBones.Add((string)fb);
            foreach (var fi in Json.Arr(o, "fistIn") ?? new List<object>()) c.fistIn.Add((string)fi);
            var sm = Json.Obj(o, "solidMesh");
            if (sm != null) { c.solidMesh = Json.Str(sm, "solid"); c.openMesh = Json.Str(sm, "open"); c.openBone = Json.Str(sm, "bone"); }
            var mo = Json.Obj(o, "mouth");
            if (mo != null) c.mouth = new ViewBone { bone = Json.Str(mo, "bone"), axis = Json.Str(mo, "axis") ?? "x", turn = Json.Num(mo, "turn"), ease = Json.Int(mo, "ease", 4) };
            c.hatBone = Json.Str(o, "hatBone");
            c.hatItem = Json.Str(o, "hatItem");
            c.ropeBone = Json.Str(o, "ropeBone") ?? "handslot.l";
            var hh = Json.Arr(o, "hatHideIn");
            if (hh != null) foreach (var h in hh) c.hatHideIn.Add((string)h);
            var gm = Json.Obj(o, "gearMoves");
            if (gm != null)
                foreach (var kv in gm)
                {
                    var list = new List<(string[], string)>();
                    foreach (var e in Json.Arr(gm, kv.Key))
                    {
                        var pair = (List<object>)e;
                        list.Add((((string)pair[0]).Split('+'), (string)pair[1]));
                    }
                    c.gearMoves[kv.Key] = list;
                }
            return c;
        }
    }

    // stand: what holds a floating deck up (a tower, a trunk, a rock pillar: stage JSON "stand"): a wall all the way down, with no
    // top of its own to stand on (StageDef.TopOf). It starts a little up inside the deck: no seam between the two to slip into.
    public class Solid { public double x1, x2, y1, y2; public bool ledges, stand; }

    public class RoofDef { public double y; } // (a closed box's ceiling: StageDef.roof)

    // Breakable glass in a closed stage's side walls (stage JSON "glass": Titans Tower: Inside's windows). Each wall (a solid,
    // by index) takes `hits` slams before it shatters; a slam is a fighter driven into it at launch speed of at least
    // `minSpeed` toward it (walking, jumping beside it or resting on it never counts). Played by Physics.TryGlass, its state
    // per match in SimWorld (glassHits / glassBroken).
    public class GlassDef
    {
        public List<int> solids = new List<int>();
        public List<string> nodes = new List<string>();   // (presentation: each wall's set node, hidden once it's smashed)
        public double minSpeed = 2.0;
        public int hits = 3;
    }
    public class Surface
    {
        public double x1, x2, y; public bool solid; public int solidIndex;
        public double rise;            // a lift's climb this tick (StageLayouts): what it passes, going up, it catches
        public double y2 = double.NaN; // a slope (Jonesy's ramps): its height at x2 (y is at x1); NaN: flat
        public bool Sloped => !double.IsNaN(y2);
        // its height at x (clamped to its ends)
        public double YAt(double x) => Sloped ? y + (y2 - y) * System.Math.Max(0, System.Math.Min(1, (x - x1) / (x2 - x1))) : y;
    }
    public class Ledge { public double x, y; public int side, solidIndex; }
    // An opening in a closed stage's wall that leads round to another (the Security Office's doors and vents: stage JSON
    // "portals"): its wall's face at x, the side it's on (-1 left, 1 right), its heights y1..y2, the opening it comes out of
    // (index). Someone knocked into it comes out of that one, everything else about them kept (Physics.TryPortal).
    public class Portal { public double x, y1, y2; public int side, pair; }
    public class SpawnPoint { public double x, y; public int facing; }
    public class StageRect { public double left, right, top, bottom; }

    // A stage's painted floor (presentation only; collision is still the stage's solids): a transparent picture
    // (StreamingAssets/backdrops/<file>.png) drawn just behind the fighters in place of the built deck. top: the row the
    // fighters stand on (0 = the picture's top, 1 = its bottom), lined up with the main solid's top. Either left / right:
    // the picture's columns at the main solid's two ends (a floating island: its ledges where the art's are), or
    // unitsPerPx and tile (ground that carries on: the picture centred, mirrored side by side across the whole view and
    // carried on below its bottom edge, darkening). z: how far behind the fighters' plane it's drawn. extrude: the drawing
    // given depth (Microsoft Paint's island): copies of it stacked back from z over this many units ("slices" of them),
    // each a little darker, so the flat drawing reads as a solid slab from the side and from above. depthFile: the picture
    // those copies wear (the drawing with its black lines filled in: its top reads as grass, not a stack of outlines).
    // topFile: a flat top over the slab (the surface the fighters stand on, seen from above like Mushroom Kingdom II's
    // platforms), from z back over extrude, wearing that picture tiled every topScale units, a black line round it.
    public class DeckArtDef
    {
        public string file, depthFile, topFile;
        public double topScale = 96;
        public double top, left = -1, right = -1, unitsPerPx = 0.2, z = 8, extrude;
        public int slices;
        public bool tile;
    }

    public class StageDef
    {
        public string id, name, description;
        public List<Solid> solids = new List<Solid>();
        public List<Surface> platforms = new List<Surface>();
        public List<Surface> surfaces = new List<Surface>();
        public List<Ledge> ledges = new List<Ledge>();
        public List<SpawnPoint> spawns = new List<SpawnPoint>();
        public List<SpawnPoint> respawn = new List<SpawnPoint>();
        public StageRect blast, camera;
        // How close the camera may come in (0: the camera's own MinDist; stage JSON "minCamDist"). A walk-off's Battlefield form can ask for more
        // ("battlefieldView": {"minDist", "camera"}): pulled back to show the whole place behind the platform.
        public double minCamDist;
        public double bfMinDist;
        public StageRect bfCamera;
        public StageRect bfBlast; // ("battlefieldView" "blast": that form's own blast zones: Pizza Planet's roof, its bottom at the car park below)
        public int sky, fog, deck, trim, platform;
        public string backdrop; // optional painted backdrop (StreamingAssets/backdrops/<name>.png); presentation only
        public string thumb;    // the stage select's picture (backdrops/<thumb>.png) when it isn't the backdrop itself
        // Presentation only: where the backdrop picture's own floor is (0 = top, 1 = bottom; the picture is
        // placed so it lines up with the deck; -1 = the old fixed placement), the deck's underside colour
        // (-1 = a darker deck colour) and a deck style ("lego": studs on top).
        public double backdropFloor = -1;
        public double backdropZoom = 1; // presentation: < 1 shows more of the background (zoomed out)
        public int under = -1;
        public string style;
        public double[] crowd; // presentation: rows of the backdrop holding a crowd [top, bottom] (0 = top), which cheers on big hits
        public DeckArtDef deckArt; // presentation: a painted floor in place of the built deck (StageView.BuildDeckArt)
        public object living; // presentation: a 3D stage built round its painting, alive with wind and water (the raw JSON: LivingStage)
        public object scenery; // presentation: a modelled 3D set under a moving painted distance (the raw JSON: SceneryStage)
        public object grade;   // presentation: the stage's colour grade and light (the raw JSON "grade": Runtime/Render/StageGrade)
        // A walk-off's Battlefield form with a set of its own ("battlefieldScenery": Pizza Planet's and Doofenshmirtz's Lab's
        // raised forms, its own model with its own deck): played instead of the stage's scenery in that form
        public List<Portal> portals = new List<Portal>(); // (the Security Office's doors and vents: Physics.TryPortal)
        public GlassDef glass; // (breakable glass walls: Titans Tower: Inside's windows; null: none)
        // A closed box's roof (stage JSON "roof": {"y"}: the living Security Office's ceiling): wall to wall at y, its
        // underside what fighters hit (Physics.TryRoof: a bounce, or, launched hard enough to have gone out the top, straight
        // through it and on to the blast zone); not a solid, so shots and thrown things still fly out. null: no roof.
        public RoofDef roof;
        // A stage with no Battlefield form (stage JSON "fixedForm": true, Perry's Lair: its walls and roof are its rules): no
        // second tile on the stage select, AsBattlefield leaves it as it is.
        public bool fixedForm;
        public object lighting; // presentation: how the stage lights the fighters (stage JSON "lighting": StageLighting)
        public object look;     // presentation: the stage's whole look profile (stage JSON "look": Runtime/Render/StageLook; over "lighting" / "grade")
        public List<string> replaces = new List<string>(); // the older stages this one takes the place of (stage JSON "replaces")
        public string origin; // presentation: where it's from, when that isn't its series (stage JSON "origin": Microsoft Paint)
        public object atmosphere; // presentation: motes, weather, cloud shadows (stage JSON "atmosphere": StageAtmosphere)
        public double reflect;    // presentation: how glossy the main floor is (stage JSON "reflect" 0..1: FloorReflection)
        public object bfScenery;
        public bool bfOwnScenery; // (this Battlefield form wears bfScenery: its set's own deck is the floor)

        public HazardDef hazard;          // what the stage does with HAZARDS on (Hazards.cs); null: nothing
        public string ownLayout;          // the layout it is fought on (stage JSON "layout": StageLayouts); null: its platforms as built
        // The layout this copy is in (StageLayouts.Apply; null: as built): which modelled piece each platform is (0 left, 1 right,
        // 2 centre), the platforms that move, how much wider its deck is than the one built.
        public string layout;
        public List<int> pieces;
        public List<LiftDef> lifts;
        public bool slantedUnder;         // the deck's underside slopes in below its ledges (stage JSON "slantedUnder"); else it's flat
        // How far in under a ledge an up special may bump the underside and still be slid round to it.
        public double LedgeGrace => slantedUnder ? Mech.LEDGE_GRACE_SLANTED : Mech.LEDGE_GRACE_FLAT;
        public double deckScale = 1;

        public StageDef ShallowCopy() => (StageDef)MemberwiseClone();

        // The stage's type, shown on the stage select: a walk-off stage's main floor runs out past both side blast zones
        // (the Drunken Clam's road, Pizza Planet's parking lot: walk far enough either way and you're out); every other
        // stage is a battlefield (a platform with ledges, open air off its ends).
        public bool WalkOff => solids.Count > 0 && blast != null && solids[0].x1 <= blast.left && solids[0].x2 >= blast.right;

        // A closed stage (the OWCA Lair, the Lava Room): its floor runs wall to wall, a solid wall up each side reaching
        // past the top blast zone, so nobody goes out the sides or under: KOs are up through the top only.
        public bool Closed => solids.Count >= 3 && blast != null && !WalkOff
            && solids.Exists(s => s.x2 <= solids[0].x1 + 1 && s.y2 >= blast.top && s.y1 <= solids[0].y1)
            && solids.Exists(s => s.x1 >= solids[0].x2 - 1 && s.y2 >= blast.top && s.y1 <= solids[0].y1);

        // A closed box (the living Security Office): a closed stage with a roof under its top blast zone, so only a launch
        // that smashes through the roof KOs (the stage select's Closed Box emblem; the open-roof closed stages keep theirs).
        public bool Boxed => Closed && blast != null && ((roof != null && roof.y < blast.top)
            || solids.Exists(s => s.x1 <= solids[0].x1 + 1 && s.x2 >= solids[0].x2 - 1 && s.y1 > solids[0].y2 && s.y1 < blast.top)); // (or a solid roof: Perry's Lair)

        // The stage with a standard set of pass-through platforms added (the stage select's PLATFORMS switch),
        // Battlefield-style over its main deck (a walk-off stage's: over its middle 410): one each side, 45 up, and one in the middle, 90 up, each about
        // a fifth of the deck's width, with clear gaps between them. A stage that has platforms of its own is left as it is.
        public StageDef WithPlatforms()
        {
            if (platforms.Count > 0 || solids.Count == 0) return this;
            var s = ShallowCopy();
            var main = solids[0];
            double w = main.x2 - main.x1, cx = (main.x1 + main.x2) / 2, top = main.y2;
            if (WalkOff) { w = 410; cx = 0; } // a walk-off's floor runs on past the blast zones: the platforms over its middle, as on a 410-wide deck
            double half = w * 0.105, off = w * 0.30;
            s.platforms = new List<Surface>
            {
                new Surface { x1 = cx - off - half, x2 = cx - off + half, y = top + 45, solidIndex = -1 },
                new Surface { x1 = cx + off - half, x2 = cx + off + half, y = top + 45, solidIndex = -1 },
                new Surface { x1 = cx - half, x2 = cx + half, y = top + 90, solidIndex = -1 },
            };
            s.surfaces = new List<Surface>(surfaces);
            foreach (var p in s.platforms) s.surfaces.Add(new Surface { x1 = p.x1, x2 = p.x2, y = p.y, solid = false, solidIndex = -1 });
            return s;
        }
        // The stage's Flat form (the stage select's BATTLEFIELD / FLAT switch): its pass-through platforms taken away, every
        // solid and wall kept. StageView hides a scenery set's own platform meshes to match.
        public StageDef WithoutPlatforms()
        {
            if (platforms.Count == 0) return this;
            var s = ShallowCopy();
            s.platforms = new List<Surface>();
            s.surfaces = surfaces.FindAll(x => x.solid || x.solidIndex >= 0);
            return s;
        }

        // A walk-off or closed stage's Battlefield form (the stage select's BATTLEFIELD FORMS switch): its floor cut down to a
        // 410-wide platform with a ledge at each end (y -80 .. its top, open air off both ends; a closed stage's walls gone),
        // no platforms over it (the PLATFORMS switch beside it adds the standard three). The stage's scenery stays; StageView builds the platform (a scenery set's
        // own "bfdeck" node if it has one, else a plain one; the set's own floor and walls hidden). Any other stage is left as it is.
        public bool battlefieldForm; // this is a walk-off's / closed stage's Battlefield form
        public StageDef AsBattlefield()
        {
            if ((!WalkOff && !Closed) || fixedForm) return this;
            var s = ShallowCopy();
            var main = solids[0];
            s.battlefieldForm = true;
            if (bfMinDist > 0) s.minCamDist = bfMinDist;   // ("battlefieldView": the camera pulled back, the whole place in view)
            if (bfCamera != null) s.camera = bfCamera;
            if (bfBlast != null) s.blast = bfBlast;
            if (bfScenery != null) { s.scenery = bfScenery; s.bfOwnScenery = true; }
            s.portals = new List<Portal>(); // (no walls in that form, so no doors in them)
            s.glass = null;                 // (nor glass)
            s.roof = null;                  // (nor a roof: out the top like any Battlefield)
            s.solids = new List<Solid> { main };
            for (int i = 1; i < solids.Count; i++) // (a closed stage's walls go: the rest stay)
                if (!(blast != null && solids[i].y2 >= blast.top && (solids[i].x2 <= main.x1 + 1 || solids[i].x1 >= main.x2 - 1))) s.solids.Add(solids[i]);
            s.solids[0] = new Solid { x1 = -205, x2 = 205, y1 = main.y2 - 80, y2 = main.y2, ledges = true };
            s.surfaces = new List<Surface>();
            s.ledges = new List<Ledge>();
            for (int i = 0; i < s.solids.Count; i++)
            {
                var so = s.solids[i];
                s.surfaces.Add(new Surface { x1 = so.x1, x2 = so.x2, y = so.y2, solid = true, solidIndex = i });
                if (so.ledges)
                {
                    s.ledges.Add(new Ledge { x = so.x1, y = so.y2, side = -1, solidIndex = i });
                    s.ledges.Add(new Ledge { x = so.x2, y = so.y2, side = 1, solidIndex = i });
                }
            }
            s.platforms = new List<Surface>();
            foreach (var p in platforms) { s.platforms.Add(p); s.surfaces.Add(new Surface { x1 = p.x1, x2 = p.x2, y = p.y, solid = false, solidIndex = -1 }); }
            return s; // (no platforms over it unless the PLATFORMS switch is on too: SimWorld.StageAsPlayed)
        }

        public int blockSolid0 = -1; // a world's copy: index of its first block slot in solids (SimWorld)

        static StageRect RectFrom(object o) => new StageRect { left = Json.Num(o, "left"), right = Json.Num(o, "right"), top = Json.Num(o, "top"), bottom = Json.Num(o, "bottom") };

        // A solid's top as a floor. A stand's is put out of reach (as an empty block slot's is): every solid keeps its surface at its
        // own index, and nothing lands on, or is placed on, the inside of the deck.
        public static Surface TopOf(Solid so, int i) => so.stand
            ? new Surface { x1 = 1e9, x2 = 1e9, y = -1e9, solid = true, solidIndex = i }
            : new Surface { x1 = so.x1, x2 = so.x2, y = so.y2, solid = true, solidIndex = i };

        public static StageDef From(object o)
        {
            var s = new StageDef { id = Json.Str(o, "id"), name = Json.Str(o, "name"), description = Json.Str(o, "description"), backdrop = Json.Str(o, "backdrop"),
                backdropFloor = Json.Num(o, "backdropFloor", -1), backdropZoom = Json.Num(o, "backdropZoom", 1) };
            var art = Json.Obj(o, "deckArt");
            if (art != null)
                s.deckArt = new DeckArtDef
                {
                    file = Json.Str(art, "file"), top = Json.Num(art, "top"), left = Json.Num(art, "left", -1), right = Json.Num(art, "right", -1),
                    unitsPerPx = Json.Num(art, "unitsPerPx", 0.2), tile = Json.Bool(art, "tile"), z = Json.Num(art, "z", 8),
                    extrude = Json.Num(art, "extrude", 0), slices = Json.Int(art, "slices", 0), depthFile = Json.Str(art, "depthFile"),
                    topFile = Json.Str(art, "topFile"), topScale = Json.Num(art, "topScale", 96),
                };
            s.living = Json.Obj(o, "living");
            s.thumb = Json.Str(o, "thumb");
            s.scenery = Json.Obj(o, "scenery");
            s.grade = Json.Obj(o, "grade");
            s.bfScenery = Json.Obj(o, "battlefieldScenery");
            var crowd = Json.Arr(o, "crowd");
            if (crowd != null) s.crowd = new[] { (double)crowd[0], (double)crowd[1] };
            foreach (var x in Json.Arr(o, "solids"))
                s.solids.Add(new Solid { x1 = Json.Num(x, "x1"), x2 = Json.Num(x, "x2"), y1 = Json.Num(x, "y1"), y2 = Json.Num(x, "y2"), ledges = Json.Bool(x, "ledges"), stand = Json.Bool(x, "stand") });
            foreach (var x in Json.Arr(o, "platforms"))
                s.platforms.Add(new Surface { x1 = Json.Num(x, "x1"), x2 = Json.Num(x, "x2"), y = Json.Num(x, "y"), solidIndex = -1 });
            foreach (var x in Json.Arr(o, "spawns"))
                s.spawns.Add(new SpawnPoint { x = Json.Num(x, "x"), y = Json.Num(x, "y"), facing = Json.Int(x, "facing", 1) });
            foreach (var x in Json.Arr(o, "respawn"))
                s.respawn.Add(new SpawnPoint { x = Json.Num(x, "x"), y = Json.Num(x, "y") });
            s.blast = RectFrom(Json.Obj(o, "blast"));
            var bv = Json.Obj(o, "battlefieldView");
            if (bv != null)
            {
                s.bfMinDist = Json.Num(bv, "minDist", 0);
                if (Json.Obj(bv, "camera") != null) s.bfCamera = RectFrom(Json.Obj(bv, "camera"));
                if (Json.Obj(bv, "blast") != null) s.bfBlast = RectFrom(Json.Obj(bv, "blast"));
            }
            s.camera = RectFrom(Json.Obj(o, "camera"));
            foreach (var x in Json.Arr(o, "portals") ?? new List<object>())
                s.portals.Add(new Portal { x = Json.Num(x, "x"), y1 = Json.Num(x, "y1"), y2 = Json.Num(x, "y2"), side = Json.Int(x, "side", 1), pair = Json.Int(x, "pair", 0) });
            s.minCamDist = Json.Num(o, "minCamDist", 0); // (a stage that keeps the camera further back: Brown Town)
            s.fixedForm = Json.Bool(o, "fixedForm");
            s.origin = Json.Str(o, "origin");
            s.ownLayout = Json.Str(o, "layout");
            s.slantedUnder = Json.Bool(o, "slantedUnder");
            s.hazard = HazardDef.Parse(Json.Obj(o, "hazard"));
            s.lighting = Json.Obj(o, "lighting");
            s.look = Json.Obj(o, "look");
            foreach (var r in Json.Arr(o, "replaces") ?? new List<object>()) if (r is string rs) s.replaces.Add(rs);
            s.atmosphere = Json.Obj(o, "atmosphere");
            s.reflect = Json.Num(o, "reflect", 0);
            var rf = Json.Obj(o, "roof");
            if (rf != null) s.roof = new RoofDef { y = Json.Num(rf, "y", 330) };
            var gl = Json.Obj(o, "glass");
            if (gl != null)
            {
                s.glass = new GlassDef { minSpeed = Json.Num(gl, "minSpeed", 2.0), hits = Math.Max(1, Json.Int(gl, "hits", 3)) };
                foreach (var i in Json.Arr(gl, "solids") ?? new List<object>()) s.glass.solids.Add((int)(double)i);
                foreach (var nm in Json.Arr(gl, "nodes") ?? new List<object>()) s.glass.nodes.Add(nm as string);
            }
            var theme = Json.Obj(o, "theme");
            if (theme != null)
            {
                s.sky = (int)Json.Num(theme, "sky"); s.fog = (int)Json.Num(theme, "fog"); s.deck = (int)Json.Num(theme, "deck");
                s.trim = (int)Json.Num(theme, "trim"); s.platform = (int)Json.Num(theme, "platform");
                s.under = (int)Json.Num(theme, "under", -1); s.style = Json.Str(theme, "style");
            }
            // Derived geometry (same rules as buildStageGeometry in src/data/stages.js).
            for (int i = 0; i < s.solids.Count; i++)
            {
                var so = s.solids[i];
                s.surfaces.Add(TopOf(so, i));
                if (so.ledges)
                {
                    s.ledges.Add(new Ledge { x = so.x1, y = so.y2, side = -1, solidIndex = i });
                    s.ledges.Add(new Ledge { x = so.x2, y = so.y2, side = 1, solidIndex = i });
                }
            }
            foreach (var p in s.platforms) s.surfaces.Add(new Surface { x1 = p.x1, x2 = p.x2, y = p.y, solid = false, solidIndex = -1 });
            return s;
        }
    }

    // All game data, loaded once.
    public static partial class GameData
    {
        public static readonly Dictionary<string, CharacterDef> Characters = new Dictionary<string, CharacterDef>();
        public static readonly Dictionary<string, StageDef> Stages = new Dictionary<string, StageDef>();
        public static readonly List<string> CharacterOrder = new List<string>();

        // The roster with each fighter's forms (Ben 10's aliens: a character whose "formOf" is them) right after them, in the
        // order the roster's extras list them: the test arena's / Move Lab's fighter select (they can be worked on, and a
        // test match started as one, though a real match only reaches them through their fighter).
        public static List<string> WithForms()
        {
            var forms = new List<CharacterDef>();
            foreach (var c in Characters.Values) if (c.formOf != null && !CharacterOrder.Contains(c.id)) forms.Add(c);
            var list = new List<string>();
            foreach (var id in CharacterOrder)
            {
                list.Add(id);
                foreach (var f in forms) if (f.formOf == id) list.Add(f.id);
            }
            return list;
        }
        public static readonly List<string> StageOrder = new List<string>();
        // Stages offered only in training (roster.json "trainingStages": the Frame Lab), after the others; never in Random.
        public static readonly List<string> TrainingStageOrder = new List<string>();

        public static CharacterDef Character(string id)
        {
            if (!Characters.TryGetValue(id, out var c)) throw new ArgumentException("Unknown character " + id);
            return c;
        }

        // A fighter's (or a shot's) numbers at their own size (Fighter.size: a mode's giants and small ones; GameData.Sizes.cs).
        public static CharacterDef Character(Fighter f) => f.size == 1 ? Character(f.charId) : Sized(f.charId, f.size);
        public static CharacterDef Character(Projectile p) => p.size == 1 ? Character(p.charId) : Sized(p.charId, p.size);

        public static StageDef Stage(string id)
        {
            if (!Stages.TryGetValue(id, out var s)) throw new ArgumentException("Unknown stage " + id);
            return s;
        }

        // dir: folder containing mechanics.json, roster.json, characters/, stages/
        public static string Dir; // the data folder it was loaded from (StreamingAssets/data)

        public static void LoadFromDirectory(string dir)
        {
            Dir = dir;
            Characters.Clear();
            sized.Clear();
            dataDir = dir;
            Stages.Clear();
            CharacterOrder.Clear();
            StageOrder.Clear();
            TrainingStageOrder.Clear();
            string mechanics = File.ReadAllText(Path.Combine(dir, "mechanics.json"));
            Mech.Load(mechanics);
            MovementFeel.Load(Json.Parse(mechanics)); // (the GAME RULES' MOVEMENT presets; CLASSIC until a match picks one)
            var roster = Json.Parse(File.ReadAllText(Path.Combine(dir, "roster.json")));
            foreach (var id in Json.Arr(roster, "characters"))
            {
                var c = CharacterDef.From(Json.Parse(File.ReadAllText(Path.Combine(dir, "characters", (string)id + ".json"))));
                Characters[c.id] = c;
                CharacterOrder.Add(c.id);
            }
            // Fighters kept out of the selectable roster (still loaded, e.g. for
            // the parity tests' recorded matches).
            foreach (var id in Json.Arr(roster, "extras") ?? new List<object>())
            {
                var c = CharacterDef.From(Json.Parse(File.ReadAllText(Path.Combine(dir, "characters", (string)id + ".json"))));
                Characters[c.id] = c;
            }
            string story = Path.Combine(dir, "story.json");
            if (File.Exists(story)) Story.Load(Json.Parse(File.ReadAllText(story))); // (Sim/Modes/StoryRun.cs)
            string cpu = Path.Combine(dir, "cpu.json");
            if (File.Exists(cpu))
                foreach (var kv in (Dictionary<string, object>)Json.Parse(File.ReadAllText(cpu)))
                    if (kv.Value is Dictionary<string, object> moves && Characters.TryGetValue(kv.Key, out var who))
                    {
                        who.cpu = new Dictionary<string, CpuUse>();
                        foreach (var m in moves) who.cpu[m.Key] = CpuUse.From(m.Value);
                    }
            foreach (var id in Json.Arr(roster, "stages"))
            {
                string file = Path.Combine(dir, "stages", (string)id + ".json");
                if (!File.Exists(file)) continue; // (a stage taken out, its file gone: "replaces" below)
                var s = StageDef.From(Json.Parse(File.ReadAllText(file)));
                Stages[s.id] = s;
                StageOrder.Add(s.id);
            }
            foreach (var id in Json.Arr(roster, "trainingStages") ?? new List<object>())
            {
                string file = Path.Combine(dir, "stages", (string)id + ".json");
                if (!File.Exists(file)) continue;
                var s = StageDef.From(Json.Parse(File.ReadAllText(file)));
                Stages[s.id] = s;
                TrainingStageOrder.Add(s.id);
            }
            // Stages kept out of the stage select (still loaded for the parity tests' recorded matches).
            foreach (var id in Json.Arr(roster, "extraStages") ?? new List<object>())
            {
                string file = Path.Combine(dir, "stages", (string)id + ".json");
                if (!File.Exists(file)) continue;
                var s = StageDef.From(Json.Parse(File.ReadAllText(file)));
                Stages[s.id] = s;
            }
            // A stage that replaces older ones (stage JSON "replaces": their ids; the owner's remade maps): the old ones are
            // out of the stage select and their ids lead to it (the story mode's fights, saved setups, anything else that
            // names them), so a remade map just takes the old one's place.
            foreach (var s in new List<StageDef>(Stages.Values))
                foreach (var old in s.replaces)
                {
                    if (old == s.id) continue;
                    Stages[old] = s;
                    StageOrder.Remove(old);
                }
            Emblems.Load(dir); // (fighter / series emblems: presentation only)
        }
    }
}
