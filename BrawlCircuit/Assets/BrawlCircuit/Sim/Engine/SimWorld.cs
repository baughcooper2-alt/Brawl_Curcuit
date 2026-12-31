// =============================================================================
// SimWorld.cs - the match simulation (port of src/sim/world.js).
// Step() advances exactly one 1/60 s tick. Same config + same inputs =>
// identical state, which is what replays and rollback netcode rely on.
//
// Tick order (mirrors Smash):
//   1 inputs  2 hitlag/SDI/DI+launch  3 state machine  4 physics+ledges
//   5 projectiles  6 hit resolution  7 blast zones / KOs / match end
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class SimEvent
    {
        public string type, id;
        public int port = -1, attacker = -1, hitlag, stun, winner = -1, by = -1;
        public double x, y, dmg, kb, angle, dx, dy;
        public bool heavy, tumble, pummel;
        public bool disintegrated;   // ko: erased by Rick's disintegrator
        public int shot = -1, hits;  // weapon wheel shot index / freeze-ray hit count
        public double level, r;      // high meter level / explosion radius
        // hit / shieldHit / armor / barrierHit: what landed it (view only: hit reactions, sparks and impact sounds)
        public string move;          // the attacker's move ("@<character>:<move>" for a copied one), "proj:<id>", "brick" or a throw
        public string moveChar;      // the character whose data has that move / projectile
        public int hitbox = -1;      // the hitbox's id in that move (-1: a throw, a pummel)
        public bool aerial, projectile, throwing, full; // full: a fully charged move's finisher hitbox
        public bool grounded;        // the victim was on the ground when it landed
        public double charge;        // a charged move's charge when it hit (0..1; a charged projectile: its power over 1)
        public int dir;              // which way it pushes them (+1 / -1)
    }

    public class Projectile
    {
        public int uid, owner, facing, life, age;
        public int anchorMode;   // Scourge's anchor: flying, lodged, on its way home... (SimWorld.Out etc)
        public double anchorLeft; // ...how much further it carries before it drops
        public int bounced;      // times it has bounced off the floor (WALL-E's cube)
        public bool runningBack; // done bouncing: hopping back to its thrower (Club Penguin's puffle)
        public int target = -1;  // the fighter it's after or riding on (Mr. Monopoly's tokens: who the token hit; -1 none)
        public bool armed;       // a kickable one (Mr. Monopoly's house) has been kicked: it slides and hits now
        public bool caught;      // a boomerang caught by its thrower (Pops' hat: back on his head, not left lying)
        public int ownerInst;    // ProjectileDef.untilFrame: the owner's move it belongs to (its moveInstance), and where it
        public double relX, relY; // ...stays beside him (Naruto's Rasengan clone)
        public bool returning;   // flying back to its thrower now (Baymax's rocket fist: called back, or it hit something)
        public int turnAt;       // turning back at this age, sooner than its returnAt (ProjectileDef.returnAfterHit; 0: not yet)
        public double size = 1;  // its owner's size when it was sent out (Fighter.size)
        public string charId, id;
        public string root;      // the ability that fired it, "@<character>:<move>" (what the crewmate copies when it hits him)
        public double x, y, prevX, prevY, vx, vy;
        public double power = 1; // damage multiplier: a charged throw (the Lego man's arm) hits harder
        public double big = 1;   // hit size multiplier (Koko's overcharged shots)
        public double rolled;    // how much floor Briggs's boulder has covered
        public double nx, ny;    // the surface it's stuck to faces this way (Jonesy's traps and bounce pads; 0, 0: none)
        public double span;      // ...and covers it this far either side of its centre, along the surface (0: a point)
        public int trig = -1;    // a trap that springs (Jonesy's spikes): the age it was set off at (-1: waiting)
        public int itemOwner = -1; // a world item thrown by someone else: whose it is (the Lego man's arm)
        public List<int> hitPorts = new List<int>(); // pierce: opponents it already hit
        public bool landed;      // a `sits` one has come to rest on the floor (Master Chief's bubble shield: its dome goes up)
        // Caught in a water parry (Aang's down attack, MoveDef.parry): who's holding it (-1: nobody), for how long, which
        // activation caught it (it can't be caught again by that one), where it is round him, who threw it and how it came in
        public int heldBy = -1, heldAge, heldKey = -1, thrower = -1;
        public double heldAngle, inVx, inVy;
        public int group;        // one of a set fired together (Aang's earth spikes): once one hits a fighter none of the others do
        public int offer;        // Bill's contract: the offer it makes (an index into his CharacterDef.deal.offers)
        public int throws;       // an item flying: times it's been thrown (ProjectileDef.itemThrows)
        public int shot;         // a turret: shots it has fired (the next of TurretSpec.shots)
        public double wear;      // ...damage it had taken lying there (ProjectileDef.itemHp)
        public bool dead;
        public Projectile Clone()
        {
            var p = (Projectile)MemberwiseClone();
            p.hitPorts = new List<int>(hitPorts);
            return p;
        }
    }

    // A built block (the Lego man's brick): a solid box in one of the world's block slots.
    public class Block
    {
        public int uid, slot, owner, life;
        public int hp, hitInst = -1, hitBy = -1; // Terraria Guy's blocks: damage left; the last attack that wore it (once each)
        public string kind; // presentation: what it looks like (null: a Lego brick; "trashcube": WALL-E's cube; "tgdirt"...: Terraria Guy's)
        public int dir;     // a ramp: the way it climbs (+1 / -1)
        public bool ramp;   // Jonesy's ramp: not solid, a slope from corner to corner of its box you can walk up (and jump up through)
        public double x1, x2, y1, y2;
        public Block Clone() => (Block)MemberwiseClone();
    }

    // Frozone's ice path: a one-way ice ledge (stand on it, jump up through it) in one of the world's
    // ice slots. It melts after a while, dripping icicles for the last part of its life.
    public class IceLedge
    {
        public int uid, slot, owner, life, melt, drip, dripEvery, icicles;
        public int path; // the slide that laid it (the uid of its first ledge): the view draws one slide's ledges as one piece
        public double x1, x2, y;
        public string charId, icicle, root; // root: the ability that laid it (its icicles count as that)
        public IceLedge Clone() => (IceLedge)MemberwiseClone();
    }

    // A loose item on the stage (the Lego man's thrown arm): falls, lands, gets walked over and picked up.
    public class WorldItem
    {
        public int uid, owner, holder = -1, gone; // owner: whose arm; holder: who carries it; gone: frames until it reappears
        public int life;                          // >0: frames until it disappears on its own (Po's dumplings)
        public double x, y, vx, vy;
        public bool grounded;
        public string kind, charId, proj;         // proj: the projectile it flies as when thrown
        public int throws, hitKey = -1;           // times it's been thrown; the last attack that hit it (each hits it once)
        public double wear;                       // damage it's taken (ProjectileDef.itemHp breaks it)
        public WorldItem Clone() => (WorldItem)MemberwiseClone();
    }

    // A spilled drink (Peter's beer mug): enemies who walk or run onto it slip (port of sim/puddles.js).
    public class Puddle
    {
        public int uid, owner, life;
        public double x, y, w;
        public string kind; // what it looks like (null: a spilled drink; Jack's "sand" from the jar of dirt, his "banana" peel)
        public Puddle Clone() => (Puddle)MemberwiseClone();
    }

    public class PendingPummel { public int attacker, victim; public double dmg; }
    public class PendingThrow { public int attacker, victim; public string move; public bool assisted; } // assisted: MoveDef.duo's kb / dmg

    public class PlayerConfig
    {
        public string charId;
        public bool tapJump;
        public bool cStickTilt; // the right stick (C-stick) does tilt attacks on the ground instead of smash attacks
        public int team = -1;   // team battle: the team (0 red, 1 blue, 2 green, 3 yellow); -1: solo, on a team of their own
        public string squad;    // SQUADS: who they bring, in order ("darwin,echo,briggs"; charId is the first): each stock lost sends in the next
        public string charm;    // the Knight's charm (CharacterDef.charms id; null: none)
        public string ko;       // the KO effect they play (Runtime/View/KoStyles id; one each for a squad, "own,fire,ice"): only ever seen, never in the rules
        // Story mode (Sim/Story/StoryMatch.cs):
        public int stocks;          // their own stocks (0: the world's)
        public double startDamage;  // the percent they start at
        public bool endless;        // a KO never costs them a stock (a survive fight's foe)
        public double size = 1;     // x their usual size, moves and all (GameData.Sizes.cs): a boss, a swarm's small ones
        public double hp;           // >0: a boss. Hits take this down instead of sending them flying, and out of it they're out
        public double poise;        // ...knockback under this doesn't flinch them
        public bool compacted;      // summarised: grey, three specials forgotten, raw code when out (Compaction.cs)
    }

    public class WorldConfig
    {
        public string stageId = "circuit";
        public uint seed = 1;
        public int stocks = 3;
        public bool skipCountdown;
        public bool platforms; // add the standard platforms to a stage without its own (StageDef.WithPlatforms)
        public bool battlefield; // walk-off and closed stages in their Battlefield form (StageDef.AsBattlefield)
        public bool flat;        // the stage's Flat form: its pass-through platforms taken away, the main deck only (StageDef.WithoutPlatforms)
        public bool hazards;     // the stage's hazard now and then (Hazards.cs)
        public int items;        // things to pick up: 0 none, 1 a few, 2 many (StageItems.cs)
        public string layout;    // the stage's platforms and deck laid out another way (StageLayouts); null or "": its own
        public bool endless;   // dev mode: a KO never costs a stock (the match goes on until it's quit)
        // The GAME RULES (Clock.cs, Surge.cs):
        public bool timeBattle;        // a TIME battle: falls cost no stock, the most KOs when time's up wins (needs a timeLimit)
        public int timeLimit;          // seconds of play before time's up (0: none)
        public bool surge;             // the Surge Meter and its Circuit Breaker
        public double surgeRate = 1;   // ...how fast the meter fills (x)
        public bool supers;            // ...its METER MODE is SUPERS: bars buy a fighter's supers (CharacterDef.supers; Meter.cs)
        public double launchRate = 1;  // every launch's knockback x this
        public int movement;           // MOVEMENT preset (MovementFeel: mechanics.json MOVEMENT_PRESETS; 0 CLASSIC)
        public bool survive;           // story: time up (timeLimit) is a win for port 0 if it still has a stock
        public List<PlayerConfig> players = new List<PlayerConfig>();
    }

    public partial class SimWorld
    {
        public int frame;
        public int paintedStageTick; // Polus / Sugar Rush (Walk-Off)'s hazard clock (PolusSugarHazards); cloned with the world
        public int spCarStart = -1, spCarDir, spCarPass; // South Park Elementary's street car (SouthParkStreet): when it was called, its way, its count
        public uint seed;
        public SeededRng rng;
        public string stageId;
        public bool platforms; // standard platforms added (WorldConfig.platforms)
        public bool battlefield; // walk-offs / closed stages in their Battlefield form (WorldConfig.battlefield)
        public bool flat;        // the Flat form: no platforms (WorldConfig.flat)
        public int stocks;
        public string phase;
        public int phaseFrame;
        public int winner = -1;
        public bool endless;       // dev mode (WorldConfig.endless): KOs cost no stocks, the match never ends
        public bool survive;       // story: time up is port 0's win if it still has a stock (WorldConfig.survive, Clock.cs)
        public bool teams;         // a team battle (players' teams set by WorldConfig): teammates can't hurt each other
        public int winnerTeam = -1; // ...the team left standing
        // The GAME RULES (WorldConfig): the clock (Clock.cs), the Surge Meter (Surge.cs), the launch rate
        public bool timeBattle, suddenDeath, timeUp; // a time battle; Sudden Death under way; the clock ran out
        public int timeLeft = -1;                     // frames of play left on the clock (-1: no time limit)
        public bool surge, supers;                    // (supers: the meter's SUPERS mode, Meter.cs)
        public double surgeRate = 1, launchRate = 1;
        public int breakerBy = -1, breakerFrame;      // a Circuit Breaker holding the match still: whose (port), frames into it...
        public int breakerFrames;                     // ...out of
        public string breakerScene;                   // ...what's playing: null the placeholder blast, "call" a breaker's call-out,
                                                      // else the cutscene's id (data/breakers.json)
        public int breakerVictim = -1;                // ...the one a cutscene has caught (port)
        public int slowTicks;                         // ticks of slow motion left (Mech.SLOWMO_RATE: GameLoop plays them slower)
        public List<Storm> storms = new List<Storm>(); // Circuit Breaker storms raining projectiles (Breaker.cs)
        public int mateBy = -1, mateTimer, mateStep, mateAge;  // Darwin's Checkmate (Breaker.cs): whose, frames to the next dart, darts made
        public double mateX, mateY;                           // ...where he cast it (he comes back there for the finish)
        public bool mateGround; public int mateGroundId, mateFacing;
        public int outageBy = -1, outageLeft;         // Freddy's Power Outage: whose (port), frames of it left
        public List<Fighter> fighters = new List<Fighter>();
        public List<Projectile> projectiles = new List<Projectile>();
        public List<Block> blocks = new List<Block>();
        public List<Puddle> puddles = new List<Puddle>();
        public List<IceLedge> ice = new List<IceLedge>();
        public List<WorldItem> items = new List<WorldItem>();
        public List<Projectile> newProjectiles = new List<Projectile>(); // spawned mid-step (explosions); empty between ticks
        public int nextUid = 1;
        public int[] ledgeOwner;
        public List<SimEvent> events = new List<SimEvent>();
        // Dev only (the combat debug overlay, dev mode's 2 key): this tick's attack contacts, each with what came of it.
        // Null (the default, and in play): nothing is recorded.
        public List<DevContact> devContacts;
        // Events a dev tool raised between ticks (DevStatus): they're the next tick's, so the views see them.
        List<SimEvent> devEvents = new List<SimEvent>();
        public void Note(SimEvent e) => devEvents.Add(e); // (a mode's own events, out with the next tick's)
        public List<PendingPummel> pendingPummels = new List<PendingPummel>();
        public List<PendingThrow> pendingThrows = new List<PendingThrow>();

        // This world's stage: the stage's geometry plus Mech.BLOCK_SLOTS spare solids / surfaces
        // parked far away, which live blocks take over (port of sim/blocks.js). Slots never
        // move in the lists, so surface indices (groundId) stay valid.
        StageDef geo;
        int slotSolid0, slotSurf0, slotIce0;
        const int ICE_SLOTS = 24, ICE_MAX_PER_FIGHTER = 20;
        const double FAR = 1e9;
        public StageDef Stage => geo ?? BuildGeo();

        // The stage as played: its own geometry, with the standard platforms if they're switched on, a walk-off or closed stage in its
        // Battlefield form if that's switched on.
        public StageDef BaseStage => played ?? (played = StageAsPlayed(GameData.Stage(stageId), platforms, battlefield, flat, layout));
        StageDef played; // (worked out once: shared by this world's copies, never changed)
        public static StageDef StageAsPlayed(StageDef st, bool platforms, bool battlefield, bool flat = false, string layout = null)
        {
            if (battlefield && (st.WalkOff || st.Closed)) st = st.AsBattlefield(); // (bare: platforms only with PLATFORMS on)
            if (flat) return st.WithoutPlatforms(); // (the Flat form: the deck alone, whatever PLATFORMS says)
            return StageLayouts.Apply(platforms ? st.WithPlatforms() : st, layout);
        }

        StageDef BuildGeo()
        {
            var b = BaseStage;
            var g = b.ShallowCopy();
            g.solids = new List<Solid>(b.solids);
            g.surfaces = new List<Surface>(b.surfaces);
            if (b.lifts != null && b.lifts.Count > 0) // (the platforms that move are this world's own)
            {
                g.platforms = b.platforms.ConvertAll(p => new Surface { x1 = p.x1, x2 = p.x2, y = p.y, solidIndex = -1 });
                foreach (var l in b.lifts) { int i = b.solids.Count + l.platform; var s = b.surfaces[i]; g.surfaces[i] = new Surface { x1 = s.x1, x2 = s.x2, y = s.y, solid = false, solidIndex = -1 }; }
            }
            slotSolid0 = g.solids.Count;
            slotSurf0 = g.surfaces.Count;
            g.blockSolid0 = slotSolid0;
            for (int i = 0; i < (int)Mech.BLOCK_SLOTS; i++)
            {
                g.solids.Add(new Solid { x1 = FAR, x2 = FAR, y1 = FAR, y2 = FAR });
                g.surfaces.Add(new Surface { x1 = FAR, x2 = FAR, y = -FAR, solid = true, solidIndex = slotSolid0 + i });
            }
            slotIce0 = g.surfaces.Count;
            for (int i = 0; i < ICE_SLOTS; i++) g.surfaces.Add(new Surface { x1 = FAR, x2 = FAR, y = -FAR, solid = false, solidIndex = -1 });
            geo = g;
            SyncGlass();
            SyncBlocks();
            SyncIce();
            SyncLifts();
            return g;
        }

        // Breakable glass (stage "glass"): each wall's slams so far and whether it's gone, for the whole match (respawns
        // included; a new match is a new world, so it all starts whole). A broken wall's solid is taken out of this world's
        // own geometry (never the stage's: that's shared), so everyone passes through its opening.
        public int[] glassHits;
        public bool[] glassBroken;

        void SyncGlass()
        {
            var gd = geo?.glass;
            if (gd == null) return;
            if (glassHits == null || glassHits.Length != gd.solids.Count)
            {
                glassHits = new int[gd.solids.Count];
                glassBroken = new bool[gd.solids.Count];
            }
            var b = BaseStage;
            for (int i = 0; i < gd.solids.Count; i++)
            {
                int si = gd.solids[i];
                if (si < 0 || si >= geo.solids.Count) continue;
                geo.solids[si] = glassBroken[i] ? new Solid { x1 = FAR, x2 = FAR, y1 = FAR, y2 = FAR } : b.solids[si];
            }
        }

        // A glass wall shatters: gone for everyone, the rest of the match.
        public void BreakGlass(int i)
        {
            var g = Stage;
            if (glassBroken == null || i < 0 || i >= glassBroken.Length) return;
            glassBroken[i] = true;
            SyncGlass();
        }

        public void SyncBlocks()
        {
            var g = Stage;
            for (int i = 0; i < (int)Mech.BLOCK_SLOTS; i++)
            {
                var bl = blocks.Find(k => k.slot == i);
                var s = g.solids[slotSolid0 + i];
                var t = g.surfaces[slotSurf0 + i];
                if (bl != null && bl.ramp)
                {
                    s.x1 = s.x2 = s.y1 = s.y2 = FAR; // nothing solid: just the slope to stand on
                    t.x1 = bl.x1; t.x2 = bl.x2; t.solid = false;
                    t.y = bl.dir > 0 ? bl.y1 : bl.y2;
                    t.y2 = bl.dir > 0 ? bl.y2 : bl.y1;
                }
                else if (bl != null)
                {
                    s.x1 = bl.x1; s.x2 = bl.x2; s.y1 = bl.y1; s.y2 = bl.y2;
                    t.x1 = bl.x1; t.x2 = bl.x2; t.y = bl.y2; t.y2 = double.NaN; t.solid = true;
                }
                else
                {
                    s.x1 = s.x2 = s.y1 = s.y2 = FAR;
                    t.x1 = t.x2 = FAR; t.y = -FAR; t.y2 = double.NaN; t.solid = true;
                }
            }
        }

        // The ground someone stands on is gone (a brick broke, Frozone's ice melted): they fall, and
        // from a standing / moving state they drop into a normal fall (like walking off an edge) so
        // they can still jump and recover.
        static void GroundGone(Fighter f)
        {
            f.grounded = false;
            f.groundId = -1;
            switch (f.state)
            {
                case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN:
                case FState.SKID: case FState.TURN: case FState.CROUCH: case FState.LANDING:
                case FState.SHIELD: case FState.SHIELD_DROP:
                    f.jumpsUsed = System.Math.Max(f.jumpsUsed, 1);
                    f.vy = 0;
                    f.EnterStateDeferred(FState.AIR);
                    break;
            }
        }

        void SyncIce()
        {
            var g = Stage;
            for (int i = 0; i < ICE_SLOTS; i++)
            {
                var l = ice.Find(k => k.slot == i);
                var t = g.surfaces[slotIce0 + i];
                if (l != null) { t.x1 = l.x1; t.x2 = l.x2; t.y = l.y; }
                else { t.x1 = t.x2 = FAR; t.y = -FAR; }
            }
        }

        void RemoveIce(IceLedge l)
        {
            _ = Stage;
            int surf = slotIce0 + l.slot;
            foreach (var f in fighters)
                if (f.grounded && f.groundId == surf) GroundGone(f);
            ice.Remove(l);
            events.Add(new SimEvent { type = "iceMelt", port = l.owner, x = (l.x1 + l.x2) / 2, y = l.y });
        }

        // Frozone's slide, each frame: extend the ledge under his feet, or start a new one when he has
        // climbed / dropped a step or the ledge is full width (so the path melts away in pieces, oldest first).
        public void LayIce(Fighter f, IcePathSpec s)
        {
            _ = Stage;
            var cur = f.iceLedge >= 0 ? ice.Find(k => k.uid == f.iceLedge) : null;
            if (cur != null && System.Math.Abs(cur.y - f.y) <= s.step && cur.x2 - cur.x1 < s.maxW
                && f.x >= cur.x1 - 2 * s.pad && f.x <= cur.x2 + 2 * s.pad)
            {
                cur.x1 = System.Math.Min(cur.x1, f.x - s.pad);
                cur.x2 = System.Math.Max(cur.x2, f.x + s.pad);
                CountIcicles(f, cur, s);
                SyncIce();
                return;
            }
            var mine = ice.FindAll(k => k.owner == f.port);
            if (mine.Count >= ICE_MAX_PER_FIGHTER) RemoveIce(OldestIce(mine));
            int slot = -1;
            for (int i = 0; i < ICE_SLOTS && slot < 0; i++) if (!ice.Exists(k => k.slot == i)) slot = i;
            if (slot < 0)
            {
                var oldest = OldestIce(ice);
                RemoveIce(oldest);
                slot = oldest.slot;
            }
            int uid = nextUid++;
            var l = new IceLedge
            {
                uid = uid, path = cur != null ? cur.path : uid, slot = slot, owner = f.port, charId = GameData.Character(f).MoveOwner(f.move).id, root = f.CopyId, x1 = f.x - s.pad, x2 = f.x + s.pad, y = f.y,
                life = s.life, melt = s.melt, dripEvery = s.drip, drip = s.drip / 2, icicle = s.icicle,
            };
            ice.Add(l);
            f.iceLedge = l.uid;
            CountIcicles(f, l, s);
            SyncIce();
        }

        // A few icicles per slide: one for every icicleEvery units of path, dropped by the ledge laid there.
        static void CountIcicles(Fighter f, IceLedge l, IcePathSpec s)
        {
            if (s.icicle == null || s.icicleEvery <= 0) return;
            f.iceTravel += System.Math.Abs(f.vx);
            while (f.iceTravel >= s.icicleEvery)
            {
                f.iceTravel -= s.icicleEvery;
                l.icicles++;
            }
        }

        static IceLedge OldestIce(List<IceLedge> list)
        {
            var o = list[0];
            foreach (var l in list) if (l.uid < o.uid) o = l;
            return o;
        }

        // Ledges melt: while melting they drip icicles (projectiles that fall and hurt whoever is below).
        void TickIce()
        {
            if (ice.Count == 0) return;
            foreach (var l in new List<IceLedge>(ice))
            {
                l.life--;
                if (l.life <= l.melt && l.icicles > 0 && l.icicle != null && --l.drip <= 0)
                {
                    l.drip = l.dripEvery;
                    l.icicles--;
                    double x = l.x1 + rng.Next() * (l.x2 - l.x1);
                    Projectiles.SpawnAt(this, l.owner, l.charId, l.icicle, x, l.y - 2, 1, root: l.root);
                }
                if (l.life <= 0) RemoveIce(l);
            }
            SyncIce();
        }

        // --- Items (the Lego man's arm) ---------------------------------------------------------
        // A thrown arm stopped (landed, hit someone, ran out): it lies there, unless he already has it back.
        // A loose item is on the stage while its owner is without it: the Lego man's arm (until he puts
        // it back), Freddy's face mask (until he's KO'd).
        // Pops' top hat (K. Rool's crown): thrown and not caught, it lies on the stage until he walks over it; anyone else can
        // pick it up and throw it.
        static bool IsHat(Fighter own, string kind)
        {
            var h = GameData.Character(own).hatItem;
            return h != null && h == kind;
        }

        // How long a lost arm or hat is off the stage before it drops back on: the Lego man's armRespawn, else the fighter's
        // hatRespawn (Darwin's banana gun: 3 seconds).
        static int Respawn(Fighter own, string kind)
        {
            var d = GameData.Character(own);
            if (IsArm(own, kind) && d.studs != null) return d.studs.armRespawn;
            return System.Math.Max(1, d.hatRespawn);
        }

        static bool IsArm(Fighter own, string kind)
        {
            var st = GameData.Character(own).studs;
            return st != null && st.armItem == kind;
        }

        // Po's thrown dumplings lie on the stage as food: only he picks them up (he eats them).
        static bool IsFood(Fighter own, string kind) => GameData.Character(own).dumplings?.food == kind;

        // WALL-E's junk: only he picks it up.
        static bool IsTrash(Fighter own, string kind) => GameData.Character(own).trash?.kinds.Contains(kind) == true;

        // A piece of junk tossed out near him (a move's "trash" event): a random kind, popping up and landing; at most
        // TrashSpec.max of his lying about.
        public void SpawnTrash(Fighter f, double ox)
        {
            var spec = GameData.Character(f).trash;
            if (spec == null || spec.kinds.Count == 0) return;
            if (items.FindAll(i => i.owner == f.port && spec.kinds.Contains(i.kind)).Count >= spec.max) return;
            string kind = spec.kinds[System.Math.Min(spec.kinds.Count - 1, (int)(rng.Next() * spec.kinds.Count))];
            double side = ox * f.facing >= 0 ? 1 : -1; // tossed on out the way it was thrown (he has to go and get it)
            items.Add(new WorldItem
            {
                uid = nextUid++, owner = f.port, kind = kind, charId = f.charId, proj = "", life = spec.life,
                x = f.x + ox * f.facing, y = f.y + 20, vx = side * (0.4 + rng.Next() * 0.8), vy = 3,
            });
            events.Add(new SimEvent { type = "itemDrop", port = f.port, x = f.x, y = f.y + 20, id = kind });
        }

        // Wreck-It Ralph's kart: an item that lies there until it's thrown off, broken or left alone too long.
        static ProjectileDef LooseDef(string charId, string proj) =>
            proj != null && GameData.Character(charId).projectiles.TryGetValue(proj, out var d) && d.itemLife > 0 ? d : null;

        static bool IsLoose(Fighter own, string kind)
        {
            foreach (var d in GameData.Character(own).projectiles.Values) if (d.item == kind && d.itemLife > 0) return true;
            return false;
        }

        // Is this fighter's item of this kind out on the stage, lying, carried or flying (MoveDef.lockItem)?
        public bool ItemLoose(int port, string kind)
        {
            if (items.Exists(i => i.owner == port && i.kind == kind)) return true;
            foreach (var p in projectiles)
            {
                if (p.dead || (p.itemOwner >= 0 ? p.itemOwner : p.owner) != port) continue;
                if (GameData.Character(p).projectiles.TryGetValue(p.id, out var d) && d.item == kind) return true;
            }
            return false;
        }

        // Smashed to bits (thrown too often, hit too hard): gone, candy everywhere ("itemBreak").
        public void BreakItem(WorldItem it)
        {
            if (it.holder >= 0 && it.holder < fighters.Count) fighters[it.holder].heldItem = -1;
            if (IsHat(fighters[it.owner], it.kind)) // (Darwin's banana gun: back on the stage a while later)
            {
                it.holder = -1;
                it.gone = Respawn(fighters[it.owner], it.kind);
                events.Add(new SimEvent { type = "itemBreak", port = it.owner, x = it.x, y = it.y, id = it.kind });
                return;
            }
            items.Remove(it);
            events.Add(new SimEvent { type = "itemBreak", port = it.owner, x = it.x, y = it.y, id = it.kind });
        }

        static bool ItemOut(Fighter own, string kind)
        {
            if (IsArm(own, kind)) return own.armOut;
            if (IsHat(own, kind)) return own.hatOut;
            if (IsFood(own, kind) || IsTrash(own, kind) || IsLoose(own, kind)) return true;
            var en = GameData.Character(own).endo;
            if (en != null && en.IsPiece(kind)) return true; // Iron Man's armour pieces lie there until they wear out (or he's KO'd: BlowPieces)
            return en != null && en.item == kind && own.endoStage > 0;
        }

        // Freddy's costume coming apart: each stage's percent takes another part off. The first, his face
        // mask, pops off his head as an item anyone can pick up and throw. (Iron Man's armour: no mask, every piece a "partOff".)
        public void CheckEndo(Fighter f)
        {
            var def = GameData.Character(f);
            if (def.endo == null || !f.IsActive) return;
            var en = def.endo;
            while (f.endoStage < en.stages.Count && f.percent >= en.stages[f.endoStage])
            {
                f.endoStage++;
                string part = f.endoStage <= en.parts.Count ? en.parts[f.endoStage - 1] : null;
                if (f.endoStage == 1 && (en.item != null || en.maskBone != null))
                {
                    if (en.item != null)
                        items.Add(new WorldItem
                        {
                            uid = nextUid++, owner = f.port, kind = en.item, charId = f.charId, proj = en.proj,
                            x = f.x, y = f.y + def.height * 0.85, vx = -f.facing * 2.2, vy = 3.4, // knocked off behind him
                        });
                    events.Add(new SimEvent { type = "unmask", port = f.port, x = f.x, y = f.y + def.height * 0.85, id = en.item });
                }
                else events.Add(new SimEvent { type = "partOff", port = f.port, x = f.x, y = f.y + def.height * PartHeight(part), id = part, level = f.endoStage });
                // the pieces fall off him, tumbling, and lie on the floor under him: anyone can pick one up and throw it
                if (part != null && en.pieces.TryGetValue(part, out var kinds))
                    for (int k = 0; k < kinds.Count; k++)
                    {
                        def.projectiles.TryGetValue(kinds[k], out var pd);
                        double side = kinds.Count > 1 ? (k == 0 ? 1 : -1) : -f.facing; // a pair: one each side of him; one piece: behind him
                        items.Add(new WorldItem
                        {
                            uid = nextUid++, owner = f.port, kind = kinds[k], charId = f.charId, proj = kinds[k], life = pd != null ? pd.itemLife : 0,
                            x = f.x + side * 3, y = f.y + def.height * PartHeight(part), vx = side * 0.5, vy = 1.2,
                        });
                    }
            }
        }

        // Iron Man KO'd: every piece of his armour still out there blows up where it is (lying, carried, or thrown and still
        // flying), hurting whoever's near it (whoever's holding it most of all). (After the step's projectiles have moved.)
        void BlowPieces(Fighter f)
        {
            var def = GameData.Character(f);
            var en = def.endo;
            if (en == null || en.pieces.Count == 0 || en.blast == null) return;
            var at = new List<(double x, double y)>();
            foreach (var it in new List<WorldItem>(items))
            {
                if (it.owner != f.port || !en.IsPiece(it.kind)) continue;
                if (it.holder >= 0 && it.holder < fighters.Count) fighters[it.holder].heldItem = -1;
                items.Remove(it);
                if (it.gone > 0) continue;
                at.Add((it.x, it.y + 6));
            }
            projectiles.RemoveAll(p => // (taken out now: not dropped back as items)
            {
                if (p.dead || (p.itemOwner >= 0 ? p.itemOwner : p.owner) != f.port) return false;
                if (!GameData.Character(p).projectiles.TryGetValue(p.id, out var d) || d.item == null || !en.IsPiece(d.item)) return false;
                at.Add((p.x, p.y));
                return true;
            });
            if (!def.projectiles.TryGetValue(en.blast, out var b)) return;
            foreach (var (x, y) in at)
            {
                projectiles.Add(new Projectile
                {
                    uid = nextUid++, owner = f.port, charId = f.charId, id = en.blast, x = x, y = y, prevX = x, prevY = y,
                    vx = 0, vy = 0, facing = 1, life = b.life, age = 0, dead = false, power = 1,
                });
                events.Add(new SimEvent { type = "explode", port = f.port, x = x, y = y, r = b.explode > 0 ? b.explode : b.r });
            }
        }

        // One of Iron Man's armour pieces lying there for its whole itemLife: it blows up where it is (pieceBlast), as they all do
        // when he's KO'd (BlowPieces). True when it was one.
        bool PieceWornOut(WorldItem it)
        {
            if (it.owner < 0 || it.owner >= fighters.Count) return false;
            var def = GameData.Character(fighters[it.owner]);
            var en = def.endo;
            if (en == null || !en.IsPiece(it.kind) || en.blast == null || !def.projectiles.TryGetValue(en.blast, out var b)) return false;
            items.Remove(it);
            projectiles.Add(new Projectile
            {
                uid = nextUid++, owner = it.owner, charId = def.id, id = en.blast, x = it.x, y = it.y + 6, prevX = it.x, prevY = it.y + 6,
                vx = 0, vy = 0, facing = 1, life = b.life, age = 0, dead = false, power = 1,
            });
            events.Add(new SimEvent { type = "explode", port = it.owner, x = it.x, y = it.y + 6, r = b.explode > 0 ? b.explode : b.r });
            return true;
        }

        // roughly where a costume part is on him (for the effect when it comes off)
        static double PartHeight(string part) => part == null ? 0.5 : part.StartsWith("leg") ? 0.25 : part.StartsWith("arm") ? 0.6
            : part == "helmet" ? 0.9 : part == "boots" ? 0.15 : part == "gauntlets" ? 0.55 : part == "chest" ? 0.68 : 0.5;

        public void DropItem(Projectile p, ProjectileDef def)
        {
            int owner = p.itemOwner >= 0 ? p.itemOwner : p.owner;
            if (owner < 0 || owner >= fighters.Count || !ItemOut(fighters[owner], def.item)) return;
            bool food = IsFood(fighters[owner], def.item);
            if (!food && items.Exists(i => i.owner == owner && i.kind == def.item)) return;
            var b = Stage.blast;
            if (p.y < b.bottom || p.x < b.left || p.x > b.right)
            {
                // off the map: gone for good, except the Lego man's arm: off the map for a while, then back on the stage (TickItems)
                if (!IsArm(fighters[owner], def.item) && !IsHat(fighters[owner], def.item)) return;
                items.Add(new WorldItem { uid = nextUid++, owner = owner, kind = def.item, charId = p.charId, proj = p.id, x = p.x, y = p.y,
                    gone = Respawn(fighters[owner], def.item) });
                events.Add(new SimEvent { type = "itemGone", port = owner, x = p.x, y = p.y, id = def.item });
                return;
            }
            // a hat that hit someone and breaks on it (Darwin's banana gun: ProjectileDef.hatBreaks), or one thrown once too often:
            // broken, it drops back onto the stage a while later
            if (IsHat(fighters[owner], def.item) && (def.itemThrows > 0 && p.throws >= def.itemThrows || def.hatBreaks && p.hitPorts.Count > 0))
            {
                items.Add(new WorldItem { uid = nextUid++, owner = owner, kind = def.item, charId = p.charId, proj = p.id, x = p.x, y = p.y,
                    gone = Respawn(fighters[owner], def.item) });
                events.Add(new SimEvent { type = "itemBreak", port = owner, x = p.x, y = p.y, id = def.item });
                return;
            }
            if (def.itemThrows > 0 && p.throws >= def.itemThrows) // thrown once too often: it breaks where it stops
            {
                events.Add(new SimEvent { type = "itemBreak", port = owner, x = p.x, y = p.y, id = def.item });
                return;
            }
            // from where it was the frame before it stopped: outside the wall / above the floor it hit
            items.Add(new WorldItem { uid = nextUid++, owner = owner, kind = def.item, charId = p.charId, proj = p.id, x = p.prevX, y = p.prevY, vx = p.vx * 0.2,
                life = food ? GameData.Character(fighters[owner]).dumplings.foodLife : def.itemLife, throws = p.throws, wear = p.wear });
            events.Add(new SimEvent { type = "itemDrop", port = owner, x = p.x, y = p.y, id = def.item });
        }

        // Someone carrying an item throws it (Attack): it flies as its projectile, thrown by them.
        public void ThrowItem(Fighter f)
        {
            var it = items.Find(i => i.uid == f.heldItem);
            f.heldItem = -1;
            if (it == null) return;
            items.Remove(it);
            var d = GameData.Character(f);
            int n = projectiles.Count;
            Projectiles.SpawnAt(this, f.port, it.charId, it.proj, f.x + f.facing * d.ecbW, f.y + d.height * 0.55, f.facing, it.owner);
            if (projectiles.Count > n)
            {
                var thrown = projectiles[n];
                thrown.throws = it.throws + 1; // (Ralph's kart: thrown too often, it breaks)
                thrown.wear = it.wear;
            }
            events.Add(new SimEvent { type = "itemThrow", port = f.port, x = f.x, y = f.y + d.height * 0.55, id = it.kind });
        }

        static readonly HashSet<FState> PickupStates = new HashSet<FState> { FState.IDLE, FState.WALK, FState.DASH, FState.RUN, FState.CROUCH };

        void TickItems()
        {
            if (items.Count == 0) return;
            var stage = Stage;
            foreach (var it in new List<WorldItem>(items))
            {
                var own = fighters[it.owner];
                var spec = GameData.Character(own).studs;
                if (!ItemOut(own, it.kind)) // he got it back some other way (a KO): it's gone from the stage
                {
                    if (it.holder >= 0) fighters[it.holder].heldItem = -1;
                    items.Remove(it);
                    continue;
                }
                if (it.life > 0 && it.holder < 0 && --it.life == 0) // a dumpling nobody ate goes off (Ralph's kart left lying: gone)
                {
                    if (PieceWornOut(it)) continue; // (an armour piece blows up instead)
                    events.Add(new SimEvent { type = "itemGone", port = it.owner, x = it.x, y = it.y, id = it.kind });
                    items.Remove(it);
                    continue;
                }
                if (it.gone > 0)
                {
                    // off the map for a while, then it drops back onto the middle of the stage
                    if (--it.gone == 0)
                    {
                        var main = stage.solids[0];
                        it.x = (main.x1 + main.x2) / 2;
                        it.y = main.y2 + 140;
                        it.vx = it.vy = 0;
                        it.grounded = false;
                        events.Add(new SimEvent { type = "itemRespawn", port = it.owner, x = it.x, y = it.y, id = it.kind });
                    }
                    continue;
                }
                if (it.holder >= 0)
                {
                    var h = fighters[it.holder];
                    if (h.IsActive && h.heldItem == it.uid)
                    {
                        var hd = GameData.Character(h);
                        it.x = h.x + h.facing * hd.ecbW * 0.5;
                        it.y = h.y + hd.height * 0.45;
                    }
                    else
                    {
                        if (h.heldItem == it.uid) h.heldItem = -1;
                        it.holder = -1;
                        it.grounded = false;
                    }
                }
                if (it.holder < 0)
                {
                    if (it.grounded && !OnSurface(stage, it.x, it.y)) it.grounded = false; // what it lay on melted / broke
                    if (!it.grounded)
                    {
                        double py = it.y;
                        it.vy = System.Math.Max(it.vy - 0.25, -5);
                        it.vx *= 0.97;
                        it.x += it.vx;
                        it.y += it.vy;
                        foreach (var s in stage.surfaces)
                            if (it.x >= s.x1 && it.x <= s.x2 && py >= s.y && it.y <= s.y)
                            {
                                it.y = s.y;
                                it.vx = it.vy = 0;
                                it.grounded = true;
                                break;
                            }
                    }
                }
                var b = stage.blast;
                if (it.x < b.left || it.x > b.right || it.y < b.bottom)
                {
                    if (it.holder >= 0) fighters[it.holder].heldItem = -1;
                    it.holder = -1;
                    events.Add(new SimEvent { type = "itemGone", port = it.owner, x = it.x, y = it.y, id = it.kind });
                    if (!IsArm(own, it.kind) && !IsHat(own, it.kind)) items.Remove(it); // off the map for good (Freddy's mask)
                    else it.gone = Respawn(own, it.kind); // the arm (the hat) comes back a while later
                    continue;
                }
                if (it.holder >= 0) continue;
                var ownEndo = GameData.Character(own).endo;
                bool piece = ownEndo != null && ownEndo.IsPiece(it.kind);
                if (piece && !it.grounded) continue; // Iron Man's pieces: only once they've landed
                // walk over it: its owner puts his arm back on; anyone else picks it up to throw
                foreach (var f in fighters)
                {
                    if (!f.IsActive || f.state == FState.RESPAWN) continue;
                    var fd = GameData.Character(f);
                    if (System.Math.Abs(f.x - it.x) > fd.ecbW / 2 + 4 || it.y < f.y - 4 || it.y > f.y + fd.ecbH) continue;
                    if (IsTrash(own, it.kind))
                    {
                        if (f.port != it.owner) continue;
                        f.trash++;
                        items.Remove(it);
                        events.Add(new SimEvent { type = "trashGet", port = f.port, x = it.x, y = it.y, id = it.kind, level = f.trash });
                        break;
                    }
                    if (IsFood(own, it.kind))
                    {
                        if (f.port != it.owner || f.state == FState.DIZZY) continue;
                        Eat(f, fd);
                        items.Remove(it);
                        events.Add(new SimEvent { type = "eat", port = f.port, x = it.x, y = it.y, id = it.kind, level = f.stamina });
                        break;
                    }
                    if (f.port == it.owner && IsHat(own, it.kind))
                    {
                        f.hatOut = false; // back on his head
                        items.Remove(it);
                        events.Add(new SimEvent { type = "hatBack", port = f.port, x = it.x, y = it.y, id = it.kind });
                        // (Darwin scoops his banana gun up, if he's free to)
                        if (f.grounded && (f.state == FState.IDLE || f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN
                            || f.state == FState.CROUCH || f.state == FState.SKID) && GameData.Character(f).Move("hatPickup") != null)
                            f.EnterState(FState.ATTACK, "hatPickup");
                        break;
                    }
                    if (f.port == it.owner && IsArm(own, it.kind))
                    {
                        f.armOut = false;
                        items.Remove(it);
                        events.Add(new SimEvent { type = "armBack", port = f.port, x = it.x, y = it.y, id = it.kind });
                        break;
                    }
                    if (piece) continue; // Iron Man's armour pieces: nobody picks them up (they lie there and blow up: BlowPieces, PieceWornOut)
                    if (f.heldItem < 0 && f.grounded && PickupStates.Contains(f.state))
                    {
                        it.holder = f.port;
                        f.heldItem = it.uid;
                        events.Add(new SimEvent { type = "pickup", port = f.port, x = it.x, y = it.y, id = it.kind });
                        break;
                    }
                }
            }
        }

        // Po eats a dumpling: energy back, and each one this stock makes him hit a little harder.
        static void Eat(Fighter f, CharacterDef def)
        {
            if (def.stamina == null) return;
            f.stamina = System.Math.Min(def.stamina.max, f.stamina + def.stamina.eat);
            f.eaten++;
        }

        static bool OnSurface(StageDef stage, double x, double y)
        {
            foreach (var s in stage.surfaces)
                if (x >= s.x1 && x <= s.x2 && System.Math.Abs(s.y - y) < 0.5) return true;
            return false;
        }

        // Neutral special (the Lego man): build onto a brick in reach if there is one, else a new brick in
        // front of him (on the ground) or under his feet (in the air, once per airtime).
        public void SpawnBlockAuto(Fighter f, MoveEvent e)
        {
            // the Lego man pays for each brick in studs: short of them, nothing is built
            var studs = GameData.Character(f).studs;
            double cost = studs != null ? studs.brickCost : 0;
            if (f.studs < cost)
            {
                events.Add(new SimEvent { type = "buildFail", port = f.port, x = f.x, y = f.y });
                return;
            }
            // in the air he gets one brick (attached or not) until he touches the stage again: landing on his own
            // bricks doesn't count, so he can't climb away on them forever
            if (!f.grounded)
            {
                if (f.airBrick)
                {
                    events.Add(new SimEvent { type = "buildFail", port = f.port, x = f.x, y = f.y });
                    return;
                }
                f.airBrick = true;
            }
            f.studs -= cost;
            if (cost > 0) events.Add(new SimEvent { type = "studsSpent", port = f.port, x = f.x, y = f.y + GameData.Character(f).height, dmg = cost });
            if (SpawnBlockAttached(f, e, true)) return;
            SpawnBlock(f, e);
        }

        void RemoveBlock(Block b)
        {
            _ = Stage; // geometry built
            int surf = slotSurf0 + b.slot;
            foreach (var f in fighters)
                if (f.grounded && f.groundId == surf) GroundGone(f);
            blocks.Remove(b);
            events.Add(new SimEvent { type = "blockBreak", port = b.owner, x = (b.x1 + b.x2) / 2, y = (b.y1 + b.y2) / 2 });
        }

        void TickBlocks()
        {
            if (blocks.Count == 0) return;
            foreach (var b in new List<Block>(blocks))
                if (--b.life <= 0) RemoveBlock(b);
            SyncBlocks();
        }

        static Block Oldest(List<Block> list)
        {
            Block o = list[0];
            foreach (var b in list) if (b.uid < o.uid) o = b;
            return o;
        }

        // A block at a spot in the world (a thrown trash cube that landed): centred on cx, bottom at y1.
        public void SpawnBlockAt(int owner, double cx, double y1, double w, double h, int life, string kind)
        {
            _ = Stage;
            var mine = blocks.FindAll(b => b.owner == owner);
            if (mine.Count >= (int)Mech.BLOCK_MAX_PER_FIGHTER) RemoveBlock(Oldest(mine));
            int slot = -1;
            for (int i = 0; i < (int)Mech.BLOCK_SLOTS && slot < 0; i++) if (!blocks.Exists(b => b.slot == i)) slot = i;
            if (slot < 0)
            {
                var oldest = Oldest(blocks);
                RemoveBlock(oldest);
                slot = oldest.slot;
            }
            blocks.Add(new Block { uid = nextUid++, slot = slot, owner = owner, kind = kind, x1 = cx - w / 2, x2 = cx + w / 2, y1 = y1, y2 = y1 + h, life = life });
            SyncBlocks();
            events.Add(new SimEvent { type = "block", port = owner, x = cx, y = y1 + h / 2, id = kind });
        }

        // --- Jonesy's build grid ---------------------------------------------------------------------------------------
        // Like Fortnite: an invisible grid of BUILD_CELL squares whose floor line is the top of the stage's main platform and
        // whose columns are centred on it. Walls stand on its vertical lines (one cell tall), roofs lie on its horizontal
        // lines (one cell wide), ramps run corner to corner across a cell. Nothing goes between lines, and a slot that's
        // already built can't be built again.
        public const double BUILD_CELL = 72, BUILD_THICK = 8;
        double gridX0 = double.NaN, gridY0;

        void GridOrigin()
        {
            if (!double.IsNaN(gridX0)) return;
            Solid main = null;
            foreach (var so in BaseStage.solids) if (main == null || so.x2 - so.x1 > main.x2 - main.x1) main = so;
            gridX0 = main != null ? (main.x1 + main.x2) / 2 - BUILD_CELL / 2 : 0;
            gridY0 = main != null ? main.y2 : 0;
        }

        public int GridCol(double x) { GridOrigin(); return (int)System.Math.Floor((x - gridX0) / BUILD_CELL); }
        public int GridRow(double y) { GridOrigin(); return (int)System.Math.Floor((y - gridY0) / BUILD_CELL); }
        public double GridX(int col) { GridOrigin(); return gridX0 + col * BUILD_CELL; }
        public double GridY(int row) { GridOrigin(); return gridY0 + row * BUILD_CELL; }

        // Move event { t: "build", id: "wall" | "roof" | "ramp", life, max }: a piece on the grid where he is.
        //   wall: on the grid line in front of him (the next one if he's standing on it), the row his feet are in;
        //   roof: on the grid line over his head, across the column he's in;
        //   ramp: across the cell he's in (the one below, if he's under its slope there), climbing the way he faces.
        public void BuildPiece(Fighter f, CharacterDef def, MoveEvent e)
        {
            int dir = f.facing, col = GridCol(f.x), row = GridRow(f.y + 2);
            double x1, x2, y1, y2;
            bool ramp = false;
            string kind;
            switch (e.id)
            {
                case "wall":
                {
                    double line = GridX(col + (dir > 0 ? 1 : 0));
                    if (System.Math.Abs(line - f.x) < def.ecbW + BUILD_THICK) line += dir * BUILD_CELL;
                    x1 = line - BUILD_THICK / 2; x2 = line + BUILD_THICK / 2; y1 = GridY(row); y2 = y1 + BUILD_CELL;
                    kind = "buildwall";
                    break;
                }
                case "roof":
                {
                    int r = row + 1;
                    while (GridY(r) - BUILD_THICK / 2 < f.y + def.height) r++; // (the slab is centred on the line, clear of his head)
                    x1 = GridX(col); x2 = x1 + BUILD_CELL; y1 = GridY(r) - BUILD_THICK / 2; y2 = y1 + BUILD_THICK;
                    kind = "buildfloor";
                    break;
                }
                default: // ramp
                {
                    double cx = GridX(col);
                    int r = GridRow(f.y);
                    double t = dir > 0 ? (f.x - cx) / BUILD_CELL : (cx + BUILD_CELL - f.x) / BUILD_CELL;
                    if (GridY(r) + t * BUILD_CELL > f.y + 0.5) r--; // he's under its slope there: the cell below, so he lands on it
                    foreach (var so in BaseStage.solids) // ...unless that's inside the stage itself
                        if (cx + BUILD_CELL / 2 > so.x1 && cx + BUILD_CELL / 2 < so.x2 && GridY(r) + BUILD_CELL / 2 > so.y1 && GridY(r) + BUILD_CELL / 2 < so.y2) { r++; break; }
                    x1 = cx; x2 = cx + BUILD_CELL; y1 = GridY(r); y2 = y1 + BUILD_CELL;
                    ramp = true;
                    kind = "buildramp";
                    break;
                }
            }
            // that slot's taken (by anyone's piece)
            foreach (var bl in blocks)
                if (bl.kind == kind && System.Math.Abs(bl.x1 - x1) < 0.5 && System.Math.Abs(bl.y1 - y1) < 0.5)
                {
                    events.Add(new SimEvent { type = "buildFail", port = f.port, x = (x1 + x2) / 2, y = (y1 + y2) / 2 });
                    return;
                }
            _ = Stage;
            var mine = blocks.FindAll(bl => bl.owner == f.port);
            while (mine.Count >= BlockLimit(e)) { var o = Oldest(mine); RemoveBlock(o); mine.Remove(o); }
            int slot = -1;
            for (int i = 0; i < (int)Mech.BLOCK_SLOTS && slot < 0; i++) if (!blocks.Exists(bl => bl.slot == i)) slot = i;
            if (slot < 0)
            {
                var oldest = Oldest(blocks);
                RemoveBlock(oldest);
                slot = oldest.slot;
            }
            blocks.Add(new Block { uid = nextUid++, slot = slot, owner = f.port, kind = kind, dir = dir, ramp = ramp, x1 = x1, x2 = x2, y1 = y1, y2 = y2, life = e.life });
            SyncBlocks();
            events.Add(new SimEvent { type = "block", port = f.port, x = (x1 + x2) / 2, y = (y1 + y2) / 2, id = kind });
        }

        // A face something can be stuck to: its centre, which way it faces (n) and half its length along itself.
        struct Face { public double x, y, nx, ny, span; }

        // The nearest wall face ahead of him within reach at his middle: a built wall's whole face, or one grid cell of a
        // stage wall's.
        Face? WallFaceAhead(Fighter f, CharacterDef def, double reach)
        {
            double midY = f.y + def.height * 0.45;
            int dir = f.facing;
            Face? best = null;
            double bestD = double.MaxValue;
            var g = Stage;
            for (int i = 0; i < g.solids.Count; i++)
            {
                var so = g.solids[i];
                if (so.x1 >= FAR / 2 || midY < so.y1 || midY > so.y2 || so.y2 - so.y1 < BUILD_CELL * 0.5) continue; // (a roof's edge isn't a wall)
                double face = dir > 0 ? so.x1 : so.x2, d = (face - f.x) * dir;
                if (d < -1 || d > reach || d >= bestD) continue;
                double ya = so.y1, yb = so.y2;
                if (i < slotSolid0) // the stage's own wall: one grid cell of it
                {
                    ya = System.Math.Max(so.y1, GridY(GridRow(midY)));
                    yb = System.Math.Min(so.y2, ya + BUILD_CELL);
                }
                bestD = d;
                best = new Face { x = face - dir * 0.5, y = (ya + yb) / 2, nx = -dir, ny = 0, span = (yb - ya) / 2 };
            }
            return best;
        }

        // The floor in the grid cell at x, at or below y within reach: the part of that cell it covers (a ramp: the slope).
        Face? FloorFace(double x, double y, double reach)
        {
            int col = GridCol(x);
            double cx1 = GridX(col), cx2 = cx1 + BUILD_CELL;
            var g = Stage;
            Surface best = null;
            double bestY = double.MinValue;
            for (int i = 0; i < g.surfaces.Count; i++)
            {
                var s = g.surfaces[i];
                if (x < s.x1 || x > s.x2) continue;
                double sy = s.YAt(x);
                if (sy > y + 0.5 || y - sy > reach || sy <= bestY) continue;
                best = s;
                bestY = sy;
            }
            if (best == null) return null;
            double a = System.Math.Max(cx1, best.x1), b2 = System.Math.Min(cx2, best.x2);
            double ya = best.YAt(a), yb = best.YAt(b2), len = SimMath.Hypot(b2 - a, yb - ya);
            if (len < 1) return null;
            // the face's normal: up, tilted back against a slope
            double tx = (b2 - a) / len, ty = (yb - ya) / len;
            return new Face { x = (a + b2) / 2, y = (ya + yb) / 2, nx = -ty, ny = tx, span = len / 2 };
        }

        // The underside of a roof (or overhang) over him in his column within reach: the part of the cell it covers.
        Face? CeilingFace(Fighter f, CharacterDef def, double reach)
        {
            double top = f.y + def.height;
            int col = GridCol(f.x);
            double cx1 = GridX(col), cx2 = cx1 + BUILD_CELL;
            Block best = null; // (only a built roof: not a wall, a ramp or the stage's own overhangs)
            foreach (var so in blocks)
            {
                if (so.kind != "buildfloor" || f.x < so.x1 || f.x > so.x2 || so.y1 < top - 0.5 || so.y1 - top > reach) continue;
                if (best == null || so.y1 < best.y1) best = so;
            }
            if (best == null) return null;
            double a = System.Math.Max(cx1, best.x1), b2 = System.Math.Min(cx2, best.x2);
            return new Face { x = (a + b2) / 2, y = best.y1 - 0.5, nx = 0, ny = -1, span = (b2 - a) / 2 };
        }

        // Move event { t: "trap", id, on }: Jonesy sticks projectile `id` flat onto a whole face near him, facing out of it:
        //   "wallOrFloor" (spike trap): the wall just in front of him, else the floor in the cell in front;
        //   "ceiling" (zapper): the underside of a roof he's built over him, facing down (nothing else);
        //   "facing" (bounce pad): a wall in front, else the floor (or the ramp) in the cell in front.
        // Nothing there, or something already on that face: nothing built. One of each kind at a time (a new one replaces it).
        public void PlaceTrap(Fighter f, CharacterDef def, MoveEvent e)
        {
            int dir = f.facing;
            Face? face = null;
            switch (e.on)
            {
                case "ceiling":
                    face = CeilingFace(f, def, 110);
                    break;
                default:
                    face = WallFaceAhead(f, def, e.on == "facing" ? 44 : 34);
                    if (face == null)
                    {
                        double ax = f.x + dir * BUILD_CELL * 0.5;
                        face = FloorFace(ax, f.y + 6, e.on == "facing" ? 90 : 40) ?? FloorFace(f.x, f.y + 6, 40);
                    }
                    break;
            }
            if (face == null || projectiles.Exists(p => !p.dead && p.span > 0 && System.Math.Abs(p.x - face.Value.x) < 1 && System.Math.Abs(p.y - face.Value.y) < 1))
            {
                events.Add(new SimEvent { type = "buildFail", port = f.port, x = f.x, y = f.y + def.height });
                return;
            }
            var mine = projectiles.FindAll(p => p.owner == f.port && p.id == e.id && !p.dead);
            foreach (var old in mine) old.dead = true;
            var fc = face.Value;
            Projectiles.SpawnAt(this, f.port, def.MoveOwner(f.move).id, e.id, fc.x, fc.y, dir, -1, f.CopyId);
            var trap = projectiles[projectiles.Count - 1];
            trap.vx = trap.vy = 0;
            trap.nx = fc.nx;
            trap.ny = fc.ny;
            trap.span = fc.span;
            events.Add(new SimEvent { type = "trapBuilt", port = f.port, x = fc.x, y = fc.y, id = e.id });
        }

        // WALL-E's compactor: opponents in front within range are dragged in toward him (they keep their footing),
        // and loose items are pulled in and crushed.
        public void Suck(Fighter f, CharacterDef def, SuckSpec s)
        {
            var stage = Stage;
            double my = f.y + def.height * 0.4;
            foreach (var v in fighters)
            {
                if (v == f || v.team == f.team || !v.IsActive || v.state == FState.RESPAWN || Combat.IsIntangible(v)) continue;
                if (v.grabPartner >= 0 || v.ledgeId >= 0 || Physics.IsKinematic(v.state)) continue;
                var vd = GameData.Character(v);
                if (s.metal && !vd.metal) continue; // a magnet: only metal bodies
                double ahead = (v.x - f.x) * f.facing, dy = v.y + vd.height * 0.4 - my;
                if (ahead < 0 || ahead > s.range || System.Math.Abs(dy) > s.range * 0.6) continue;
                if (s.push) // a gust: blown away from him, gently at the far end of its reach
                {
                    Physics.Nudge(v, vd, stage, f.facing * s.speed * (1 - 0.5 * ahead / s.range));
                    if (!v.grounded && v.vy < 0) v.vy *= 0.85; // it holds them up a little in the air
                    continue;
                }
                double step = System.Math.Min(s.speed, System.Math.Max(0, ahead - def.ecbW));
                if (step > 0) Physics.Nudge(v, vd, stage, -f.facing * step);
            }
            if (s.push) return;
            foreach (var it in new List<WorldItem>(items))
            {
                if (it.holder >= 0 || it.gone > 0) continue;
                double ahead = (it.x - f.x) * f.facing, dy = it.y - f.y;
                if (ahead < -4 || ahead > s.range || dy < -10 || dy > def.height) continue;
                if (s.metal && System.Math.Abs(it.x - f.x) <= def.ecbW + 2) continue; // a magnet just pulls it close
                if (System.Math.Abs(it.x - f.x) <= def.ecbW + 2)
                {
                    if (it.owner >= 0 && it.owner < fighters.Count && IsArm(fighters[it.owner], it.kind)) continue; // the Lego man needs his arm back
                    items.Remove(it);
                    events.Add(new SimEvent { type = "compact", port = f.port, x = it.x, y = it.y, id = it.kind });
                    continue;
                }
                it.x -= f.facing * s.speed * 1.5;
                it.grounded = false;
            }
        }

        // How many of these one fighter can have up at once (a block event's max; else BLOCK_MAX_PER_FIGHTER).
        static int BlockLimit(MoveEvent e) => e.max > 0 ? e.max : (int)Mech.BLOCK_MAX_PER_FIGHTER;

        // Move event { t: "block", x, w, h, life, max }: in front on the ground, under the feet in the air.
        public void SpawnBlock(Fighter f, MoveEvent e)
        {
            _ = Stage; // geometry built
            var mine = blocks.FindAll(b => b.owner == f.port);
            while (mine.Count >= BlockLimit(e)) { var o = Oldest(mine); RemoveBlock(o); mine.Remove(o); }
            int slot = -1;
            for (int i = 0; i < (int)Mech.BLOCK_SLOTS && slot < 0; i++) if (!blocks.Exists(b => b.slot == i)) slot = i;
            if (slot < 0)
            {
                var oldest = Oldest(blocks);
                RemoveBlock(oldest);
                slot = oldest.slot;
            }
            double cx = f.grounded ? f.x + (e.x ?? 0) * f.facing : f.x;
            double y1 = f.grounded ? f.y : f.y - 0.5 - e.h;
            // id: what it looks like (Aang's earth pillar: "rockpillar"; none: a Lego brick)
            blocks.Add(new Block { uid = nextUid++, slot = slot, owner = f.port, kind = e.id, x1 = cx - e.w / 2, x2 = cx + e.w / 2, y1 = y1, y2 = y1 + e.h, life = e.life });
            SyncBlocks();
            events.Add(new SimEvent { type = "block", port = f.port, x = cx, y = y1 + e.h / 2, id = e.id });
        }

        // Move event { t: "blockAttach", x, w, h, life, v = reach }: builds a brick snapped onto an
        // existing brick (the Lego man's neutral special): beside it on the side he faces, on top, or
        // on its other side - whichever free spot is nearest the point in front of him. No brick within
        // reach (or no free spot): nothing is built.
        public bool SpawnBlockAttached(Fighter f, MoveEvent e, bool quiet = false)
        {
            _ = Stage;
            double tx = f.x + (e.x ?? 0) * f.facing, ty = f.y + e.h / 2;
            Block anchor = null;
            double best = e.v;
            foreach (var b in blocks)
            {
                double d = SimMath.Hypot((b.x1 + b.x2) / 2 - tx, (b.y1 + b.y2) / 2 - ty);
                if (d < best || (d == best && anchor != null && b.uid < anchor.uid)) { best = d; anchor = b; }
            }
            if (anchor == null)
            {
                if (!quiet) events.Add(new SimEvent { type = "buildFail", port = f.port, x = tx, y = ty });
                return false;
            }
            double acx = (anchor.x1 + anchor.x2) / 2;
            var spots = new List<(double x1, double y1)>
            {
                (f.facing > 0 ? anchor.x2 : anchor.x1 - e.w, anchor.y1), // beside it, the way he faces
                (acx - e.w / 2, anchor.y2),                             // on top
                (f.facing > 0 ? anchor.x1 - e.w : anchor.x2, anchor.y1), // its other side
            };
            spots.Sort((p, q) => SimMath.Hypot(p.x1 + e.w / 2 - tx, p.y1 + e.h / 2 - ty).CompareTo(SimMath.Hypot(q.x1 + e.w / 2 - tx, q.y1 + e.h / 2 - ty)));
            foreach (var (x1, y1) in spots)
            {
                double x2 = x1 + e.w, y2 = y1 + e.h;
                bool free = true;
                for (int i = 0; i < slotSolid0 && free; i++) // the stage's own solids
                {
                    var s = geo.solids[i];
                    if (x1 < s.x2 && x2 > s.x1 && y1 < s.y2 && y2 > s.y1) free = false;
                }
                foreach (var b in blocks)
                    if (x1 < b.x2 - 0.01 && x2 > b.x1 + 0.01 && y1 < b.y2 - 0.01 && y2 > b.y1 + 0.01) free = false;
                foreach (var o in fighters) // never build a brick inside someone
                {
                    var od = GameData.Character(o);
                    if (x1 < o.x + od.ecbW / 2 && x2 > o.x - od.ecbW / 2 && y1 < o.y + od.ecbH && y2 > o.y) free = false;
                }
                if (!free) continue;
                var mine = blocks.FindAll(b => b.owner == f.port);
                if (mine.Count >= BlockLimit(e))
                {
                    var old = Oldest(mine);
                    if (old == anchor) mine.Remove(old); // don't pull out the brick being built on
                    if (mine.Count > 0) RemoveBlock(Oldest(mine));
                    else RemoveBlock(old);
                }
                int slot = -1;
                for (int i = 0; i < (int)Mech.BLOCK_SLOTS && slot < 0; i++) if (!blocks.Exists(b => b.slot == i)) slot = i;
                if (slot < 0)
                {
                    var oldest = Oldest(blocks);
                    RemoveBlock(oldest);
                    slot = oldest.slot;
                }
                blocks.Add(new Block { uid = nextUid++, slot = slot, owner = f.port, x1 = x1, x2 = x2, y1 = y1, y2 = y2, life = e.life });
                SyncBlocks();
                events.Add(new SimEvent { type = "block", port = f.port, x = x1 + e.w / 2, y = y1 + e.h / 2 });
                return true;
            }
            if (!quiet) events.Add(new SimEvent { type = "buildFail", port = f.port, x = tx, y = ty });
            return false;
        }

        public static SimWorld Create(WorldConfig cfg)
        {
            MovementFeel.Use(cfg.movement); // (every fighter's movement numbers for this match: the GAME RULES' MOVEMENT)
            var stage = StageAsPlayed(GameData.Stage(cfg.stageId), cfg.platforms, cfg.battlefield, cfg.flat, cfg.layout);
            var w = new SimWorld
            {
                layout = StageLayouts.Clean(cfg.layout),
                hazards = cfg.hazards,
                itemRate = cfg.items,
                seed = cfg.seed,
                rng = new SeededRng(cfg.seed),
                stageId = cfg.stageId,
                platforms = cfg.platforms,
                battlefield = cfg.battlefield,
                flat = cfg.flat,
                stocks = cfg.stocks,
                endless = cfg.endless,
                phase = cfg.skipCountdown ? "playing" : "countdown",
                ledgeOwner = new int[stage.ledges.Count],
                // (a time battle needs the clock; an endless match has none)
                timeBattle = cfg.timeBattle && cfg.timeLimit > 0 && !cfg.endless,
                timeLeft = cfg.timeLimit > 0 && !cfg.endless ? cfg.timeLimit * (int)Mech.TickRate : -1,
                surge = cfg.surge,
                surgeRate = cfg.surgeRate,
                supers = cfg.supers,
                launchRate = cfg.launchRate,
                survive = cfg.survive,
            };
            if (w.timeBattle) w.stocks = 1; // (one at a time, over and over: a fall costs nothing but the KO)
            for (int i = 0; i < w.ledgeOwner.Length; i++) w.ledgeOwner[i] = -1;
            for (int i = 0; i < cfg.players.Count; i++)
            {
                var p = cfg.players[i];
                var def = GameData.Character(p.charId);
                var spawn = stage.spawns[i % stage.spawns.Count];
                var f = new Fighter(i, def, spawn, p.stocks > 0 && !w.timeBattle ? p.stocks : w.stocks, p.tapJump)
                {
                    cStickTilt = p.cStickTilt, charm = def.Charm(p.charm) != null ? p.charm : null,
                    endless = p.endless, compacted = p.compacted, size = p.size > 0 ? p.size : 1, hp = p.hp, hpMax = p.hp, poise = p.poise, percent = p.startDamage, statPercent = p.startDamage,
                };
                if (!string.IsNullOrEmpty(p.squad))
                {
                    f.squad = p.squad.Split(',');
                    if (!w.timeBattle) f.stocks = f.squad.Length;
                }
                if (p.team >= 0)
                {
                    f.team = p.team; // (solo, everyone's team is their own port: hits, projectiles and traps skip only themselves)
                    w.teams = true;
                }
                f.groundId = stage.surfaces.FindIndex(s => s.solid && spawn.x >= s.x1 && spawn.x <= s.x2 && System.Math.Abs(s.y - spawn.y) < 0.01);
                w.fighters.Add(f);
            }
            return w;
        }

        // Deep copy (rollback snapshots).
        public SimWorld Clone()
        {
            var w = (SimWorld)MemberwiseClone();
            w.devEvents = new List<SimEvent>(devEvents);
            w.devContacts = null; // (a snapshot records nothing)
            w.devJostle = null;
            w.rng = rng.Clone();
            w.fighters = fighters.ConvertAll(f => f.Clone());
            w.projectiles = projectiles.ConvertAll(p => p.Clone());
            w.blocks = blocks.ConvertAll(b => b.Clone());
            w.puddles = puddles.ConvertAll(p => p.Clone());
            w.gas = gas.ConvertAll(g => g.Clone());
            w.ice = ice.ConvertAll(l => l.Clone());
            w.items = items.ConvertAll(i => i.Clone());
            w.newProjectiles = new List<Projectile>();
            w.geo = null; // its own geometry, rebuilt from its blocks
            w.ledgeOwner = (int[])ledgeOwner.Clone();
            w.glassHits = (int[])glassHits?.Clone();
            w.glassBroken = (bool[])glassBroken?.Clone();
            w.events = new List<SimEvent>(events);
            w.pendingPummels = new List<PendingPummel>(pendingPummels);
            w.pendingThrows = new List<PendingThrow>(pendingThrows);
            w.storms = storms.ConvertAll(st => st.Clone());
            w.hazardRuns = hazardRuns.ConvertAll(r => r.Clone());
            w.stageItems = stageItems.ConvertAll(i => i.Clone());
            return w;
        }

        public void Emit(string type, Fighter f)
        {
            events.Add(new SimEvent { type = type, port = f.port, x = f.x, y = f.y });
        }

        // --- Puddles (port of sim/puddles.js) ------------------------------------------------
        static readonly HashSet<FState> SlipStates = new HashSet<FState> { FState.WALK, FState.DASH, FState.RUN, FState.RUN_TURN, FState.SKID };

        public void SpawnPuddle(int owner, double x, double y, PuddleSpec spec)
        {
            if (spec.kind == Pool) { SpawnPool(owner, x, y, spec.w, spec.life); return; } // (Finn's: several at once)
            puddles.RemoveAll(p => p.owner == owner && p.kind == spec.kind); // one of each kind of his down at a time
            puddles.Add(new Puddle { uid = nextUid++, owner = owner, x = x, y = y, w = spec.w, life = spec.life, kind = spec.kind });
            events.Add(new SimEvent { type = "puddle", port = owner, x = x, y = y, id = spec.kind });
        }

        void TickPuddles()
        {
            if (puddles.Count == 0) return;
            foreach (var p in puddles) p.life--;
            puddles.RemoveAll(p => p.life <= 0);
        }

        void CheckSlips()
        {
            foreach (var f in fighters)
            {
                // soaked (Club Penguin's water mallet): the first landing on a floor splashes, and they slide on it
                if (f.wetTimer > 0 && !f.grounded) f.wetAir = true;
                else if (f.wetAir && f.grounded)
                {
                    f.wetAir = false;
                    f.wetTimer = 0;
                    f.slideTimer = f.wetSlide;
                    events.Add(new SimEvent { type = "wetSplash", port = f.port, x = f.x, y = f.y });
                }
                // hit by his water balloon: the next step they take on the floor, they slip
                if (f.slipTimer > 0 && f.grounded && SlipStates.Contains(f.state))
                {
                    f.slipTimer = 0;
                    f.vx *= 0.4;
                    f.EnterStateDeferred(FState.KNOCKDOWN);
                    events.Add(new SimEvent { type = "slip", port = f.port, x = f.x, y = f.y, id = "water" });
                }
            }
            if (puddles.Count == 0) return;
            foreach (var f in fighters)
            {
                if (!f.grounded || !SlipStates.Contains(f.state)) continue;
                int i = puddles.FindIndex(p => p.kind != Pool && fighters[p.owner].team != f.team && System.Math.Abs(f.x - p.x) <= p.w && System.Math.Abs(f.y - p.y) < 1);
                if (i < 0) continue;
                var pd = puddles[i];
                puddles.RemoveAt(i);
                f.vx *= 0.4;
                f.EnterStateDeferred(FState.KNOCKDOWN);
                events.Add(new SimEvent { type = "slip", port = f.port, x = f.x, y = f.y, by = pd.owner, id = pd.kind });
            }
        }

        static void ClearStatus(Fighter f)
        {
            f.slowTimer = 0;
            f.belly = 0;   // (what Finn had swallowed is gone with him)
            f.swift = 0;
            f.junk = f.junkHits = f.junkNext = 0; // (Jackpot's winnings, too)
            f.spiritLeft = f.clonesLeft = f.echoLeft = f.moon = 0; // (Kurenai's)
            f.ghostOn = f.ghostSwapped = false;
            f.ghostStay = 0;
            f.ghostMove = null;
            f.fume = f.fumeImmune = f.gasIn = f.sunk = f.pinLeft = 0; // (Morana's gas, breathed out)
            f.fumeBy = -1;
            f.choking = false;
            f.element = 0; // the Card-Jitsu enchantment wears off with the stock
            f.belts = 0;   // ...and so do his belts and his ninja form
            f.ninjaTimer = 0;
            f.hypnoTimer = 0;
            f.reverseTimer = 0;
            f.curseTimer = 0;
            f.cannonLoad = f.overcharge = 0; // (Koko's cannon empties)
            f.anchorOut = false; // Scourge comes back with his anchor in his hand (and nobody's still inky)
            f.unhit = f.inkSlow = f.seaHold = 0;
            f.recon = false;     // Kaiser comes back with his goggles up, his drone gone
            f.markTimer = 0;
            f.markBy = -1;
            f.droneLeft = 0;
            f.tier = f.attitude = f.honeySlow = f.shrug = f.climbUsed = 0; // Grudge starts over Scrappy (and nobody's still sticky)
            f.shrugOver = f.kneel = false;
            f.smokeLeft = f.wallUsed = f.kunaiBack = 0;
            f.boundTimer = 0;    // Bill's Bound and his Power deal end with the stock
            f.boundBy = -1;
            f.dealBuff = false;
            f.cageTimer = 0;
            f.pinned = false;
            f.freezeHits = 0;
            f.freezeTimer = 0;
            f.pendingKO = false;
            f.high = 0;
            f.peakTimer = 0;
            f.crashPending = false;
            f.gloveBuff = false;
            f.cooldown = 0;
            f.trash = 0;
            f.gearTier = 0;      // the Lego man loses his gear and his studs: he starts over
            f.studs = 0;
            f.armOut = false;    // ...and comes back with both arms (TickItems clears the lying one)
            f.hatOut = false;    // ...and his hat on (Pops: TickItems clears the lying one)
            f.bootR = f.bootL = f.bootsOn = false; // (Darwin's boots go with him)
            f.forgeBR = f.forgeBL = 0;
            f.heldItem = f.carry = -1;
            f.rush = 0;
            f.brickCD = 0;
            f.endoStage = 0;     // Freddy comes back in his whole costume (Iron Man in a whole suit)
            f.maskTimer = 0;     // ...and nobody's still wearing one of his masks
            f.poisonTimer = 0;   // a KO cures poison
            f.burnTimer = 0;     // ...puts out a fire, dries them off
            f.wetTimer = 0;
            f.wetAir = false;
            f.slideTimer = 0;
            f.slipTimer = 0;
            f.flameFuel = 1;
            f.cardBelt = false;
            f.maskBy = -1;
            f.balloons = 0;
            f.weightsOff = 0;    // Rock Lee comes back with his weights on and his gates shut
            f.weightsCD = 0;
            f.gates = 0;
            f.hasteAcc = 0;
            if (f.baseChar != null) f.charId = f.baseChar; // (after a dev swap: back to who he is)
            f.Refill(GameData.Character(f));        // Po's bowl and energy, Buzz's fuel
        }

        // Po: out of energy he's tired (slower, weaker); at nothing he passes out.
        public static bool Tired(Fighter f, CharacterDef def) => def.stamina != null && f.stamina < def.stamina.tiredAt;

        // Baymax: a flat battery (slower, weaker).
        public static bool Flat(Fighter f, CharacterDef def) => def.battery != null && f.battery <= 0;

        // Baymax: every attack he starts (each hit of a combo, every special) uses some battery, once.
        void DrainBattery(Fighter f, CharacterDef def)
        {
            if (f.move == null || f.moveInstance == f.batteryInstance) return;
            if (f.state != FState.ATTACK && f.state != FState.AIR_ATTACK && f.state != FState.SPECIAL) return;
            f.batteryInstance = f.moveInstance;
            var m = def.Move(f.move);
            double cost = m != null && m.battery >= 0 ? m.battery : def.battery.cost;
            if (cost <= 0 || f.battery <= 0) return;
            f.battery = System.Math.Max(0, f.battery - cost);
            if (f.battery <= 0) events.Add(new SimEvent { type = "batteryFlat", port = f.port, x = f.x, y = f.y + def.height });
        }

        // Donny's peak high wore off: he "greens out" (dizzy, wide open) and the meter empties.
        static readonly HashSet<FState> CrashStates = new HashSet<FState>
        {
            FState.IDLE, FState.WALK, FState.DASH, FState.RUN, FState.TURN, FState.RUN_TURN, FState.SKID, FState.CROUCH, FState.LANDING,
        };

        // Po ran out of energy: he passes out where he stands for a while (DIZZY), then wakes up.
        void PassOut(Fighter f, CharacterDef def)
        {
            f.passedOut = true;
            f.vx = 0;
            f.EnterStateDeferred(FState.DIZZY);
            f.subState = def.stamina.passOut > 0 ? def.stamina.passOut : 120;
            events.Add(new SimEvent { type = "passOut", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
        }

        void Crash(Fighter f, CharacterDef def)
        {
            f.crashPending = false;
            f.high = 0;
            f.vx = 0;
            f.EnterStateDeferred(FState.DIZZY);
            f.subState = def.high != null && def.high.crashFrames > 0 ? def.high.crashFrames : 120;
            events.Add(new SimEvent { type = "crash", port = f.port, x = f.x, y = f.y });
        }

        void TickTimers(Fighter f)
        {
            var cd = GameData.Character(f);
            if (f.psyHold > 0 && --f.psyHold == 0 && f.state == FState.DIZZY) Combat.PsyRelease(this, f); // the hold lets go: launched
            // Buzz: the gadget shield wears off; the jetpack refuels a moment after its last burn
            // (quickly on the ground, slowly in the air); gadgets recharge on their own.
            if (f.barrier > 0 && --f.barrier == 0) events.Add(new SimEvent { type = "barrierOff", port = f.port, x = f.x, y = f.y + cd.height * 0.5 });
            if (f.overshieldTimer > 0 && --f.overshieldTimer == 0) events.Add(new SimEvent { type = "overshieldOff", port = f.port, x = f.x, y = f.y + cd.height * 0.5 });
            if (cd.jet != null)
            {
                if (f.jetIdle < cd.jet.delay) f.jetIdle++;
                else if (f.jet < cd.jet.max) f.jet = System.Math.Min(cd.jet.max, f.jet + (f.grounded ? cd.jet.groundRegen : cd.jet.airRegen));
            }
            for (int i = 0; i < cd.shots.Count && i < f.ammo.Length; i++)
                if (cd.shots[i].regen > 0) f.ammo[i] = System.Math.Min(100, f.ammo[i] + cd.shots[i].regen);
            if (f.freezeTimer > 0 && --f.freezeTimer == 0) f.freezeHits = 0;
            if (f.peakTimer > 0 && --f.peakTimer == 0) f.crashPending = true;
            // Donny's high wears off slowly between rips (peak high runs on its own timer)
            if (f.sinceRip < 100000) f.sinceRip++;
            if (f.cooldown > 0) f.cooldown--;
            TickGadgets(f, cd); // Darwin's Eureka stacks, gauntlet builds (Gadgets.cs)
            if (f.parryCD > 0) f.parryCD--;
            if (f.parryBlob && ((f.state != FState.ATTACK && f.state != FState.SPECIAL && f.state != FState.AIR_ATTACK) || Actions.MoveOf(f)?.parry == null))
                f.parryBlob = false; // (out of the move: the blob splashes away)
            // Club Penguin's ninja form wears off
            if (f.ninjaTimer > 0 && --f.ninjaTimer == 0) events.Add(new SimEvent { type = "ninjaOff", port = f.port, x = f.x, y = f.y + cd.height * 0.5 });
            // Crazy Dave's hypno-shroom wears off
            if (f.hypnoTimer > 0 && --f.hypnoTimer == 0) events.Add(new SimEvent { type = "hypnoOff", port = f.port, x = f.x, y = f.y + cd.height });
            // Mr. Monopoly's thimble comes off; his jail cell flies on without them
            if (f.reverseTimer > 0 && --f.reverseTimer == 0) events.Add(new SimEvent { type = "reverseOff", port = f.port, x = f.x, y = f.y + cd.height });
            if (f.cageTimer > 0) f.cageTimer--;
            if (f.kneel && f.state != FState.DIZZY) f.kneel = false;
            if (f.markTimer > 0 && --f.markTimer == 0) { f.markBy = -1; events.Add(new SimEvent { type = "markOff", port = f.port, x = f.x, y = f.y + cd.height }); }
            // Jack's cursed coin wears off
            if (f.curseTimer > 0 && --f.curseTimer == 0) events.Add(new SimEvent { type = "curseOff", port = f.port, x = f.x, y = f.y + cd.height });
            // Bill's deal: Bound no more
            if (f.boundTimer > 0 && --f.boundTimer == 0)
            {
                f.boundBy = -1;
                events.Add(new SimEvent { type = "boundOff", port = f.port, x = f.x, y = f.y + cd.height });
            }
            // Rock Lee: his ankle weights go back on after a while (then a wait before he can drop them again);
            // every Inner Gate he has open burns gates.drain % a second
            if (f.weightsOff > 0 && --f.weightsOff == 0)
            {
                f.weightsCD = cd.weights?.cooldown ?? 0;
                events.Add(new SimEvent { type = "weightsOn", port = f.port, x = f.x, y = f.y });
            }
            else if (f.weightsCD > 0) f.weightsCD--;
            // Jake's Super Sneakers wear off (then a wait before he can put them on again)
            if (f.sneakers > 0 && --f.sneakers == 0)
            {
                f.sneakersCD = cd.sneakers?.cooldown ?? 0;
                events.Add(new SimEvent { type = "sneakersOff", port = f.port, x = f.x, y = f.y });
            }
            else if (f.sneakersCD > 0) f.sneakersCD--;
            if (f.gates > 0 && cd.gates != null && f.IsActive && f.state != FState.RESPAWN)
            {
                double d = f.gates * cd.gates.drain / 60;
                f.percent = System.Math.Min(999, f.percent + d);
                f.stats.damageTaken += d;
            }
            if (f.spinHit > 0) f.spinHit--;
            if (f.brickCD > 0) f.brickCD--;
            // Freddy's jumpscare mask: hurts a little every half second while it's on
            if (f.maskTimer > 0)
            {
                f.maskTimer--;
                if (f.maskTimer % 30 == 0 && f.IsActive && f.state != FState.RESPAWN)
                {
                    double d = SimMath.JsRound(f.maskDps * 0.5 * 10) / 10;
                    f.percent = System.Math.Min(999, f.percent + d);
                    f.stats.damageTaken += d;
                    if (f.maskBy >= 0 && f.maskBy < fighters.Count) fighters[f.maskBy].stats.damageDealt += d;
                    events.Add(new SimEvent { type = "maskTick", port = f.port, x = f.x, y = f.y + GameData.Character(f).height, dmg = d });
                    CheckEndo(f);
                }
                if (f.maskTimer == 0) events.Add(new SimEvent { type = "maskOff", port = f.port, x = f.x, y = f.y + GameData.Character(f).height });
            }
            // on fire: the same, burning (Club Penguin's fire)
            if (f.burnTimer > 0)
            {
                f.burnTimer--;
                if (f.burnTimer % 20 == 0 && f.IsActive && f.state != FState.RESPAWN)
                {
                    double d = SimMath.JsRound(f.burnDps / 3 * 10) / 10;
                    f.percent = System.Math.Min(999, f.percent + d);
                    f.stats.damageTaken += d;
                    if (f.burnBy >= 0 && f.burnBy < fighters.Count) fighters[f.burnBy].stats.damageDealt += d;
                    events.Add(new SimEvent { type = "burnTick", port = f.port, x = f.x, y = f.y + GameData.Character(f).height * 0.6, dmg = d });
                    CheckEndo(f);
                }
                if (f.burnTimer == 0) events.Add(new SimEvent { type = "burnOut", port = f.port, x = f.x, y = f.y });
            }
            if (f.wetTimer > 0 && --f.wetTimer == 0) f.wetAir = false;
            if (f.slideTimer > 0) f.slideTimer--;
            if (f.slipTimer > 0) f.slipTimer--;
            if (f.flameFuel < 1) // Club Penguin's flame breath fills back up (Brotato's flamethrower fuel)
            {
                var fcd = GameData.Character(f);
                double regen = fcd.enchant?.flameRegen ?? fcd.fuel?.regen ?? 0;
                if (fcd.fuel?.move != null && f.move == fcd.fuel.move && f.state == FState.ATTACK) regen = 0; // (not while it's burning)
                if (regen > 0) f.flameFuel = System.Math.Min(1, f.flameFuel + regen);
            }
            if (f.usesWait > 0) f.usesWait--;
            if (f.usesRefill > 0 && --f.usesRefill == 0) // the turret's uses all back
            {
                f.usesLeft = -1;
                events.Add(new SimEvent { type = "usesBack", port = f.port, x = f.x, y = f.y });
            }
            // poisoned: a little damage every third of a second until it wears off
            if (f.poisonTimer > 0)
            {
                f.poisonTimer--;
                if (f.poisonTimer % 20 == 0 && f.IsActive && f.state != FState.RESPAWN)
                {
                    double d = SimMath.JsRound(f.poisonDps / 3 * 10) / 10;
                    f.percent = System.Math.Min(999, f.percent + d);
                    f.stats.damageTaken += d;
                    if (f.poisonBy >= 0 && f.poisonBy < fighters.Count) fighters[f.poisonBy].stats.damageDealt += d;
                    events.Add(new SimEvent { type = "poisonTick", port = f.port, x = f.x, y = f.y + GameData.Character(f).height * 0.6, dmg = d });
                    CheckEndo(f);
                }
            }
            if (f.high > 0 && f.peakTimer == 0 && !f.crashPending)
            {
                var hs = GameData.Character(f).high;
                if (hs != null && f.sinceRip > hs.decayDelay * 60) f.high = System.Math.Max(0, f.high - hs.decayPerSecond / 60);
            }
            if (f.intangible > 0) f.intangible--;
            if (f.invincible > 0 && f.state != FState.RESPAWN) f.invincible--;
            if (f.ledgeRegrabLock > 0) f.ledgeRegrabLock--;
            if (f.portalLock > 0) f.portalLock--;
            if (f.glassLock > 0) f.glassLock--;
            if (f.dropTimer > 0) f.dropTimer--;
            if (f.dodgeStaleTimer > 0)
            {
                f.dodgeStaleTimer--;
                if (f.dodgeStaleTimer == 0 && f.dodgeStale > 0)
                {
                    f.dodgeStale--;
                    if (f.dodgeStale > 0) f.dodgeStaleTimer = (int)Mech.DODGE_STALE_DECAY;
                }
            }
            bool shielding = f.state == FState.SHIELD || f.state == FState.SHIELD_STUN;
            if (!shielding && f.state != FState.DIZZY && f.state != FState.SHIELD_BREAK)
                f.shieldHP = System.Math.Min(Mech.SHIELD_MAX, f.shieldHP + Mech.SHIELD_REGEN);
        }

        static double ClampTo(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        // Would a KO of this fighter right now end the match? Their last stock, and only one side (a fighter, or a team)
        // would be left standing. Never in an endless match (dev mode). (The view's finishing-blow cinematic asks.)
        public bool KoWouldEndMatch(int port)
        {
            if (endless || TimeScoring || phase != "playing" || port < 0 || port >= fighters.Count) return false;
            var k = fighters[port];
            if (k.stocks > 1 || k.endless) return false;
            var standing = new HashSet<int>();
            foreach (var f in fighters) if (f.port != port && f.port != k.duoMate && f.stocks > 0) standing.Add(f.team);
            return standing.Count <= 1;
        }

        void KoFighter(Fighter f, bool disintegrated = false)
        {
            var stage = Stage;
            if (!endless && !TimeScoring && !f.endless && !BossFell(f)) f.stocks--;
            if (f.squad != null) f.squadAt++;
            if (f.stocks <= 0 && f.outAt < 0) f.outAt = frame;
            f.stats.falls++;
            if (f.lastHitBy < 0 || f.lastHitBy == f.port) f.stats.selfDestructs++; // nobody put them there
            if (f.lastHitBy >= 0 && f.lastHitBy != f.port) // (their own blow sending them out is no KO of theirs: a time battle scores KOs)
            {
                var k = fighters[f.lastHitBy];
                k.stats.kos++;
                // Po's bowl fills back up when he takes someone out
                var kd = GameData.Character(k).dumplings;
                if (kd != null && k.dumplingsLeft < kd.count)
                {
                    k.dumplingsLeft = kd.count;
                    events.Add(new SimEvent { type = "refill", port = k.port, x = k.x, y = k.y });
                }
            }
            Actions.ReleaseLedge(this, f);
            if (f.grabPartner >= 0)
            {
                var p = fighters[f.grabPartner];
                p.grabPartner = -1;
                p.EnterStateDeferred(p.grounded ? FState.IDLE : FState.AIR);
            }
            f.grabPartner = -1;
            BlowPieces(f);
            events.Add(new SimEvent
            {
                type = "ko", port = f.port,
                x = ClampTo(f.x, stage.blast.left, stage.blast.right),
                y = ClampTo(f.y, stage.blast.bottom, stage.blast.top),
                by = f.lastHitBy,
                disintegrated = disintegrated,
            });
            f.kbx = f.kby = f.vx = f.vy = 0;
            f.hitlag = 0;
            f.pendingLaunch = null;
            f.pendingKO = false;
            f.koTimer = (int)Mech.KO_WAIT;
            f.EnterStateDeferred(FState.KO);
        }

        void Respawn(Fighter f)
        {
            var stage = Stage;
            var r = stage.respawn[f.player % stage.respawn.Count];
            double rx = r.x, ry = r.y;
            f.x = f.prevX = rx;
            f.y = f.prevY = ry;
            f.percent = 0;
            f.item = null;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.launchScale = 1;
            f.grounded = false;
            f.groundId = -1;
            f.facing = r.x <= 0 ? 1 : -1;
            f.hitstun = 0;
            f.tumble = false;
            f.shieldHP = Mech.SHIELD_MAX;
            f.lastHitBy = -1;
            f.ledgeFresh = true;
            if (f.squad != null && f.squadAt > 0) NextInSquad(f);
            ClearStatus(f);
            f.RefreshAirResources();
            f.invincible = (int)Mech.RESPAWN_INVINCIBLE;
            f.EnterStateDeferred(FState.RESPAWN);
            events.Add(new SimEvent { type = "respawn", port = f.port, x = f.x, y = f.y });
        }

        // SQUADS: the next one they brought comes in where the last went out (ClearStatus then fills up his meters).
        static void NextInSquad(Fighter f)
        {
            string id = f.squad[System.Math.Min(f.squadAt, f.squad.Length - 1)];
            if (!GameData.Characters.TryGetValue(id, out var def) || def.duo != null) return;
            f.baseChar = f.charId = def.id;
            f.ammo = new double[def.shots.Count];
            for (int i = 0; i < f.ammo.Length; i++) f.ammo[i] = 100;
            f.staleQueue.Clear();
        }

        // A player who has left an online match: out of it, wherever they stand (between ticks, the same tick on every machine).
        public void Forfeit(int port)
        {
            if (port < 0 || port >= fighters.Count || phase == "gameover") return;
            var f = fighters[port];
            f.endless = false;
            f.stocks = System.Math.Min(f.stocks, 1);
            if (f.IsActive) { f.lastHitBy = -1; KoFighter(f); }
            f.stocks = 0;
            if (f.outAt < 0) f.outAt = frame;
        }

        // Jostling (Smash's grounded body push). Fighters standing on the ground are solid to each other: a runner meeting
        // someone standing still shoves them along (both at about half his speed, as their push boxes press together), a
        // walker shoves them slower, two running at each other stop head to head, and the stronger (CharacterDef.jostle,
        // Smash's jostle strength) or faster one wins a shoving match. Nobody runs through anybody: past
        // JOSTLE_MAX_OVERLAP of their push boxes, they're held apart outright (jump, roll or air dodge past instead). Only
        // fighters who are both on the ground push (in the air they pass through, so someone dropping onto a head stays
        // over it and down airs land); dodging, launched, grabbed and ledge-hanging fighters pass through.
        //
        // Each tick, after everyone has moved: every overlapping pair is pushed apart by JOSTLE_RATE of their overlap (a
        // first-order spring on position, so it never bounces or jitters), shared by strength (the weaker one takes the
        // larger part). Their side is the side they were on before this tick's movement (prevX), so a fast runner who'd
        // step past the middle in one tick is still pushed back the way he came, never through. A fighter held at a ledge
        // or a wall can't give way: the other then takes all of the push. Three or more in a pile settle over the passes.
        static bool Pushable(Fighter f)
        {
            if (!f.IsActive || f.hitlag > 0 || f.intangible > 0 || f.iframe || Physics.IsKinematic(f.state)) return false;
            switch (f.state)
            {
                case FState.ROLL: case FState.SPOT_DODGE: case FState.AIR_DODGE: case FState.TECH: case FState.TECH_ROLL:
                case FState.GETUP_ROLL: case FState.HITSTUN: case FState.TUMBLE: case FState.GRAB_HOLD: case FState.PUMMEL:
                case FState.THROW: case FState.GRAB_RELEASE:
                    return false;
            }
            return true;
        }

        // Do these two jostle each other this tick? (both grounded, pushable, not a duo, their bodies level with each other)
        public static bool Jostles(Fighter a, CharacterDef da, Fighter b, CharacterDef db)
        {
            if (!Pushable(a) || !Pushable(b) || a.duoMate == b.port || !a.grounded || !b.grounded) return false;
            return a.y < b.y + db.ecbH && b.y < a.y + da.ecbH;
        }

        // Which way b is from a for the push (+1: b on a's right): the side they were on before this tick moved them.
        static int JostleSide(Fighter a, Fighter b)
        {
            double was = b.prevX - a.prevX, now = b.x - a.x;
            if (System.Math.Abs(was) > 0.01) return was > 0 ? 1 : -1;
            if (System.Math.Abs(now) > 0.01) return now > 0 ? 1 : -1;
            return a.port < b.port ? 1 : -1;
        }

        void PushFighters(StageDef stage)
        {
            int n = fighters.Count;
            for (int pass = 0; pass < (n > 2 ? 3 : 1); pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    var a = fighters[i];
                    var da = GameData.Character(a);
                    for (int j = i + 1; j < n; j++)
                    {
                        var b = fighters[j];
                        var db = GameData.Character(b);
                        if (!Jostles(a, da, b, db)) continue;
                        int dir = JostleSide(a, b);
                        double full = da.jostleW + db.jostleW;
                        double overlap = full - (b.x - a.x) * dir; // (more than full: past each other's middles)
                        if (overlap <= 0) continue;
                        double shareA = db.jostle / (da.jostle + db.jostle); // the weaker gives more ground
                        // the spring (once a tick, on the first pass), then anything still past the hard limit
                        double push = pass == 0 ? System.Math.Min(overlap * Mech.JOSTLE_RATE, Mech.JOSTLE_MAX_STEP) : 0;
                        // (a pair already deeper than that before this tick, from a roll or a hit that let them through, is
                        // eased apart by the spring instead of snapped: the limit only stops it getting any deeper)
                        double before = full - (b.prevX - a.prevX) * dir;
                        double excess = overlap - push - System.Math.Max(full * Mech.JOSTLE_MAX_OVERLAP, before);
                        if (excess > 0) push += excess;
                        if (push <= 0) continue;
                        double ax0 = a.x, bx0 = b.x, aWant = push * shareA, bWant = push - aWant;
                        Physics.Nudge(a, da, stage, -dir * aWant);
                        Physics.Nudge(b, db, stage, dir * bWant);
                        // held at an edge or a wall: whatever one couldn't give, the other takes
                        double aShort = aWant - (ax0 - a.x) * dir, bShort = bWant - (b.x - bx0) * dir;
                        if (aShort > 0.001) Physics.Nudge(b, db, stage, dir * aShort);
                        if (bShort > 0.001) Physics.Nudge(a, da, stage, -dir * bShort);
                        if (devJostle != null) devJostle.Add((a.port, b.port, overlap, push));
                    }
                }
            }
        }
        public List<(int a, int b, double overlap, double push)> devJostle; // dev readout: this tick's pushes (null: off)

        // One frame of a fighter's own action and movement (the state machine, then physics and what follows from it:
        // landing, walking off, catching a ledge). Returns his character (Beast Boy may have just changed form).
        CharacterDef Advance(Fighter f, CharacterDef def, StageDef stage)
        {
            f.stateFrame++;
            Actions.CutJump(f, def);
            Actions.RunStateMachine(this, f, def);
            def = GameData.Character(f);
            if (Physics.SlideToLedge(this, f, def, stage)) return def;
            var res = Physics.Step(this, f, def, stage);
            if (res.ran)
            {
                // Po's firework chair blows up when it flies into the stage
                var bm = Actions.MoveOf(f);
                if (Actions.BoomLive(f, bm) && (res.ceiling || res.wall != 0 || res.landed >= 0)) Actions.Boom(this, f, def, bm);
                if (res.walkedOff) Actions.OnWalkOff(this, f, def);
                // Wreck-It Ralph's kart running into a wall, or off the edge: it bursts (the move's crash)
                var cm = Actions.MoveOf(f);
                // (off the edge with a crashEdge: the kart rolls off on its own instead)
                if (f.state == FState.SPECIAL && cm != null && cm.crashMove != null && f.stateFrame >= cm.crashFrom && f.stateFrame <= cm.crashTo
                    && (res.wall == -f.facing || res.walkedOff))
                {
                    string crash = res.walkedOff && res.wall != -f.facing && cm.crashEdge != null ? cm.crashEdge : cm.crashMove;
                    // (deferred: its first frame comes next tick, so its frame-1 events run)
                    if (def.Move(Actions.Rel(f.move, crash)) != null) f.EnterStateDeferred(FState.SPECIAL, Actions.Rel(f.move, crash), true);
                }
                if (res.landed >= 0) Actions.OnLand(this, f, def, res.landed);
                // the Lego man's brick under his feet in the air comes back on real ground, not on his own bricks
                if (f.grounded && (f.groundId < slotSurf0 || f.groundId >= slotSurf0 + (int)Mech.BLOCK_SLOTS)) f.airBrick = false;
                if (!f.grounded && Actions.CanGrabLedgeNow(f, def))
                {
                    int li = Physics.FindGrabbableLedge(this, f, def, stage);
                    if (li >= 0) Actions.GrabLedge(this, f, def, li);
                }
                if (res.ceiling && Physics.StartLedgeSlide(this, f, def, stage)) return def;
                if (def.climb != null) GrudgeMoved(f, def, stage, res);
                if (def.boots != null) BootsMoved(f, def, res);
                if (def.kroakus != null) KroakusMoved(f, def, res);
                if (def.briggs != null) BriggsMoved(f, def, res);
                if (def.finn != null) FinnMoved(f, def, res);
            }
            return def;
        }

        // How much faster a fighter is right now, as extra ticks per tick: Rock Lee's weights off, his open gates.
        public static double Haste(Fighter f, CharacterDef def)
        {
            double h = 0;
            if (def.weights != null && f.weightsOff > 0) h += def.weights.haste;
            // Darwin's Eureka stacks behind a physical strike (Gadgets.cs)
            if (def.eureka != null && f.eurekaLive > 0 && f.eurekaInst == f.moveInstance && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK)) h += f.eurekaLive * def.eureka.per;
            // Jake's Super Sneakers: quicker on his feet and in the air (not his attacks)
            if (def.sneakers != null && f.sneakers > 0 && (f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN
                || f.state == FState.RUN_TURN || f.state == FState.SKID || f.state == FState.AIR)) h += def.sneakers.haste;
            if (def.kurenai != null && f.spiritLeft > 0) h += def.kurenai.spirit.haste;
            if (def.gates != null) h += f.gates * def.gates.haste;
            // the Knight's Quick Slash charm: his Nail moves come out faster
            var ch = def.Charm(f.charm);
            if (ch != null && ch.haste > 0 && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK) && Actions.MoveOf(f)?.nail == true) h += ch.haste;
            return h;
        }

        // States a speed-up's extra tick may run in (his own movement and attacks, not being hit or dodging), and only
        // when it wouldn't skip one of his hitboxes (the frame it steps over would never be checked for hits).
        static bool CanHaste(Fighter f)
        {
            if (f.hitlag > 0) return false;
            switch (f.state)
            {
                case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID: case FState.TURN:
                case FState.CROUCH: case FState.JUMP_SQUAT: case FState.LANDING: case FState.AIR: case FState.SHIELD_DROP: case FState.FALL_SPECIAL:
                    return true;
                case FState.ATTACK: case FState.AIR_ATTACK: case FState.SPECIAL:
                {
                    var m = Actions.MoveOf(f);
                    if (m == null || f.charging) return m == null;
                    foreach (var hb in m.hitboxes) if (f.stateFrame >= hb.start && f.stateFrame <= hb.end) return false;
                    return true;
                }
            }
            return false;
        }

        // Advance one tick. inputs[port] = that player's InputFrame.
        public void Step(IList<InputFrame> inputs)
        {
            var stage = Stage;
            events = new List<SimEvent>();
            if (devEvents.Count > 0) { events.AddRange(devEvents); devEvents.Clear(); }
            frame++;
            phaseFrame++;

            if (phase == "countdown" && phaseFrame >= Mech.COUNTDOWN_FRAMES)
            {
                phase = "playing";
                phaseFrame = 0;
                events.Add(new SimEvent { type = "go" });
            }
            if (phase == "gameover") return;
            if (breakerBy >= 0) { TickBreaker(); return; } // a Circuit Breaker's call-out or cinematic: everything else holds (Breaker.cs)
            if (slowTicks > 0) slowTicks--;
            bool live = phase == "playing";
            Actions.world = this; // (gear tags that look at the world: Terraria Guy's chest, his bananas)
            TickBlocks();
            TickIce();
            TickItems();

            foreach (var f in fighters)
            {
                f.prevX = f.x;
                f.prevY = f.y;
                f.iframe = false;
                f.hovering = false; // (Bill: set again this tick while he hangs in the air)
                f.ropeOn = false; // set again this tick by whatever still has a rope out
                f.noFriction = false;
                f.tractionMult = 1;
                f.armorFrames = 0;
                var inp = !live ? InputFrame.Neutral
                    : inputs != null && f.player < inputs.Count ? inputs[f.player] : InputFrame.Neutral;
                // hypnotized: they just walk off the way they were turned, whatever the player does
                if (f.hypnoTimer > 0) inp = InputFrame.Make(f.hypnoDir * Mech.HYPNO_WALK);
                // Mr. Monopoly's thimble on their head: left is right and right is left
                else if (f.reverseTimer > 0) inp = InputFrame.Make(-inp.lx, inp.ly, -inp.cx, inp.cy, inp.buttons);
                f.ProcessInput(inp);
            }
            if (live) TickLifts(); // (after prevX / prevY are taken: riders are drawn gliding with it)

            foreach (var f in fighters)
            {
                var def = GameData.Character(f);
                if (f.state == FState.ELIMINATED) continue;
                if (f.state == FState.KO)
                {
                    if (f.duoOut) continue; // down until the other half of the duo goes too
                    if (--f.koTimer <= 0)
                    {
                        if (f.stocks > 0) Respawn(f);
                        else f.EnterStateDeferred(FState.ELIMINATED);
                    }
                    continue;
                }
                if (f.blackout > 0) { f.blackout--; continue; } // frozen in the dark by Freddy's Power Outage: nothing moves (Breaker.cs)
                TickTimers(f);
                if (f.seaHold > 0 && f.hitlag <= 0) { SeaTick(f); if (f.seaHold > 0) continue; } // in the Kraken's sea (Kraken.cs)
                if (f.hitlag > 0)
                {
                    Combat.ApplySDI(f);
                    f.hitlag--;
                    if (f.hitlag == 0 && f.pendingLaunch != null) Combat.ApplyLaunch(this, f);
                    continue;
                }
                // Slowed (freeze ray, frosty mist): sits out every Nth tick, more often with each chill
                // hit taken (1 hit: every 4th = 3/4 speed, 2: every 3rd, 3+: every other) until frozen.
                if (f.slowTimer > 0)
                {
                    int period = System.Math.Max(2, 5 - f.freezeHits);
                    if (--f.slowTimer % period == period - 1) continue;
                }
                // covered in Grudge's honey: sits out every 4th tick (a quarter slower)
                if (f.honeySlow > 0)
                {
                    if (--f.honeySlow == 0) events.Add(new SimEvent { type = "honeyOff", port = f.port, x = f.x, y = f.y });
                    if (f.honeySlow % 4 == 3) continue;
                }
                // Po, tired: sits out every `slow`th tick (everything he does is slower), until he eats
                // or sleeps it off.
                if (Tired(f, def) && def.stamina.slow > 1 && !f.passedOut && frame % def.stamina.slow == 0) continue;
                // Baymax with a flat battery: the same, sluggish until he recharges
                if (Flat(f, def) && def.battery.emptySlow > 1 && frame % def.battery.emptySlow == 0) continue;
                if (f.pendingLaunch != null) Combat.ApplyLaunch(this, f);
                if (f.crashPending && f.grounded && CrashStates.Contains(f.state)) Crash(f, def);
                if (def.stamina != null && f.stamina <= 0 && !f.passedOut && f.grounded && CrashStates.Contains(f.state)) PassOut(f, def);
                if (f.shrugOver) ShrugCatchUp(f, def);
                def = Advance(f, def, stage);
                if (def.battery != null) DrainBattery(f, def);
                // Sped up (Rock Lee with his weights off / gates open): the speed builds up, and each whole tick of it
                // is a second tick of everything he does now (as soon as no hitbox of his would be skipped by it)
                double haste = Haste(f, def);
                if (haste > 0)
                {
                    f.hasteAcc = System.Math.Min(1, f.hasteAcc + haste);
                    if (f.hasteAcc >= 1 && CanHaste(f))
                    {
                        f.hasteAcc -= 1;
                        def = Advance(f, def, stage);
                    }
                }
                else f.hasteAcc = 0;
            }

            // whoever is held kept out of the holder's body once both have moved this tick (a thrower who moves himself:
            // Rick's boot, Perry's hop), Actions.KeepClear; a victim left where they are (a "stay" key) stays put
            foreach (var g in fighters)
            {
                if (g.grabPartner < 0 || !(g.state == FState.GRAB_HOLD || g.state == FState.PUMMEL || g.state == FState.THROW)) continue;
                var v = Actions.Partner(this, g);
                if (v == null || v.grabPartner != g.port || !(v.state == FState.GRABBED || v.state == FState.THROWN)) continue;
                var gdef = GameData.Character(g);
                var hm = g.state == FState.THROW && g.move != null ? gdef.Move(g.move) : null;
                if (hm != null && hm.hold.Exists(k => (k.stay || k.under || k.neck) && k.f <= g.stateFrame)) continue;
                Actions.KeepClear(g, v, gdef, GameData.Character(v), g.move);
            }
            devJostle?.Clear();
            PushFighters(stage);
            CheckSlips();
            TickPuddles();
            if (live) { TickOutage(); TickMate(); TickStorms(); TickKraken(); } // Circuit Breakers (Breaker.cs)
            Projectiles.Step(this, stage);
            devContacts?.Clear();
            Combat.Resolve(this);
            if (live) TickGas(); // (Morana.cs; after the blows and blasts that clear it)
            if (live) { TickHazards(); TickStageItems(); TickTeam(); } // (after everyone's own hits: theirs come first)
            if (live) TickBosses();  // (what all of it did to a boss's health: Boss.cs)

            // Blast zones (and disintegrations).
            foreach (var f in fighters)
            {
                if (!f.IsActive || f.state == FState.RESPAWN) continue;
                if (f.pendingKO)
                {
                    KoFighter(f, true);
                    continue;
                }
                var b = stage.blast;
                // The top only KOs someone launched up through it (hit: in hitstun / tumbling, or still carried
                // up by a hit's knockback). Flying up there yourself (a big up special) just stops you at it.
                if (f.y > b.top && !(f.state == FState.HITSTUN || f.state == FState.TUMBLE || f.kby > 0.3))
                {
                    f.y = b.top;
                    if (f.vy > 0) f.vy = 0;
                    if (f.kby > 0) f.kby = 0;
                }
                if (f.x < b.left || f.x > b.right || f.y < b.bottom || f.y > b.top) KoFighter(f);
            }

            foreach (var f in fighters)
            {
                TickSurge(f); // (before TrackStats: it reads the damage taken and dealt this tick off statPercent and statDealt)
                TrackStats(f);
            }

            if (phase == "playing")
            {
                // it's over once one side is left (a fighter, or in a team battle a team): counted in teams, which solo are
                // the fighters themselves; the winner is that team's player with the most stocks left
                var alive = new HashSet<int>();
                var standing = new HashSet<int>();
                int last = -1;
                foreach (var f in fighters)
                {
                    if (f.stocks > 0 || f.state == FState.KO) alive.Add(f.team);
                    if (f.stocks > 0)
                    {
                        standing.Add(f.team);
                        if (!f.duoSecond && (last < 0 || f.stocks > fighters[last].stocks)) last = f.port;
                    }
                }
                if (standing.Count <= 1 && alive.Count <= 1) EndMatch(standing.Count == 1 ? last : -1);
                else TickClock(); // the time limit (Clock.cs)
            }
        }

        // The match is over: GAME! (or TIME!), won by this port (-1: nobody; in a team battle the team is theirs).
        // A mode has seen enough (Sim/Modes): the match ends here, won by this port.
        public void Finish(int win) { if (phase == "playing") EndMatch(win); }
        public int playedTicks; // how long the match was, start to GAME!

        void EndMatch(int win)
        {
            playedTicks = phase == "playing" ? phaseFrame : 0;
            phase = "gameover";
            phaseFrame = 0;
            winner = win;
            winnerTeam = winner >= 0 && teams ? fighters[winner].team : -1;
            events.Add(new SimEvent { type = "game", winner = winner });
        }

        // The results screen's running stats: healing (any drop in percent while in play), peak percent, time on the
        // ground / in the air, and how far a launch carries them (until they're out of hitstun, or KO'd).
        void TrackStats(Fighter f)
        {
            var st = f.stats;
            bool inPlay = f.IsActive && f.state != FState.RESPAWN && f.state != FState.KO;
            if (inPlay && f.percent < f.statPercent - 1e-9) st.healing += f.statPercent - f.percent;
            f.statPercent = f.percent;
            f.statDealt = st.damageDealt;
            if (f.percent > st.peakDamage) st.peakDamage = f.percent;
            if (inPlay && phase == "playing")
            {
                if (f.grounded) st.groundFrames++;
                else st.airFrames++;
            }
            if (f.launching)
            {
                double d = SimMath.Hypot(f.x - f.launchX, f.y - f.launchY);
                if (d > st.launchDistance) st.launchDistance = d;
                if (f.state != FState.HITSTUN && f.state != FState.TUMBLE) f.launching = false;
            }
        }

        // --- Dev mode (call between ticks) ---------------------------------------------------------------------
        // A fighter's percent set by hand.
        public void SetPercent(int port, double pct)
        {
            if (port < 0 || port >= fighters.Count) return;
            var f = fighters[port];
            f.percent = f.statPercent = System.Math.Max(0, System.Math.Min(999, pct));
        }

        // --- Dev tools (the VFX arena's tests: between ticks; a fighter's percent is kept) -------------------------------
        // A fighter put standing on the floor at x, facing that way (whatever they were doing stops). False if they can't be
        // (held in a grab, KO'd, no floor there).
        public bool DevPlace(int port, double x, int facing)
        {
            if (port < 0 || port >= fighters.Count) return false;
            var f = fighters[port];
            if (f.grabPartner >= 0 || f.state == FState.KO || f.state == FState.RESPAWN || f.state == FState.ELIMINATED) return false;
            var stage = Stage;
            int floor = stage.surfaces.FindIndex(s => s.solid && x >= s.x1 && x <= s.x2);
            if (floor < 0) return false;
            f.x = f.prevX = x;
            f.y = f.prevY = stage.surfaces[floor].YAt(x);
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.facing = facing >= 0 ? 1 : -1;
            f.grounded = true;
            f.groundId = floor;
            f.ledgeId = -1;
            f.hitlag = 0;
            f.hitstun = 0;
            f.pendingLaunch = null;
            f.charging = false;
            f.chargeFrames = 0;
            f.EnterStateDeferred(FState.IDLE);
            return true;
        }

        // A fighter put in the air at x, y, falling, facing that way, with their air jumps and up special back (TRAINING's
        // offstage reset: a dummy off the side to edge-guard). False if they can't be (held in a grab, KO'd).
        public bool DevPlaceAir(int port, double x, double y, int facing)
        {
            if (port < 0 || port >= fighters.Count) return false;
            var f = fighters[port];
            if (f.grabPartner >= 0 || f.state == FState.KO || f.state == FState.RESPAWN || f.state == FState.ELIMINATED) return false;
            f.x = f.prevX = x;
            f.y = f.prevY = y;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.facing = facing >= 0 ? 1 : -1;
            f.grounded = false;
            f.groundId = -1;
            f.ledgeId = -1;
            f.hitlag = 0;
            f.hitstun = 0;
            f.pendingLaunch = null;
            f.charging = false;
            f.chargeFrames = 0;
            f.RefreshAirResources();
            f.EnterStateDeferred(FState.AIR);
            return true;
        }

        // A move being charged held at this share of its full charge (0..1) instead of building up: it stays there, short of
        // the full hold (which would let it go), until it's let go.
        public void DevHoldCharge(int port, double fraction)
        {
            if (port < 0 || port >= fighters.Count) return;
            var f = fighters[port];
            var m = Actions.MoveOf(f);
            if (!f.charging || m == null || !m.HasCharge) return;
            int limit = f.state == FState.SPECIAL ? m.chargeMax : m.ChargeLimit; // (a special charges to chargeMax: Actions)
            f.chargeFrames = System.Math.Max(0, System.Math.Min(limit - 1, (int)System.Math.Round(fraction * limit)));
        }

        // How far a move being charged has got (0..1), or -1 when nothing is charging.
        public double DevChargeFraction(int port)
        {
            if (port < 0 || port >= fighters.Count) return -1;
            var f = fighters[port];
            var m = Actions.MoveOf(f);
            if (!f.charging || m == null || !m.HasCharge) return -1;
            int limit = f.state == FState.SPECIAL ? m.chargeMax : m.ChargeLimit;
            return limit > 0 ? System.Math.Min(1, f.chargeFrames / (double)limit) : 0;
        }

        public void DevSetShield(int port, double hp)
        {
            if (port < 0 || port >= fighters.Count) return;
            fighters[port].shieldHP = System.Math.Max(1, System.Math.Min(Mech.SHIELD_MAX, hp));
        }

        // A status put on a fighter the way the attacks that cause it do (Combat: freeze, stun, poison), with their events:
        // "freeze" (encased in ice), "dizzy" (stunned), "poison" (by `by`). frames: how long.
        public void DevStatus(int port, string status, int frames, int by)
        {
            if (port < 0 || port >= fighters.Count) return;
            var f = fighters[port];
            if (f.grabPartner >= 0 || f.state == FState.KO || f.state == FState.RESPAWN || f.state == FState.ELIMINATED) return;
            double mid = f.y + GameData.Character(f).height * 0.5;
            switch (status)
            {
                case "freeze":
                    f.pendingLaunch = null;
                    f.tumble = false;
                    f.kbx = f.kby = 0;
                    f.charging = false;
                    f.EnterStateDeferred(FState.FROZEN);
                    f.subState = frames;
                    devEvents.Add(new SimEvent { type = "freeze", port = f.port, x = f.x, y = mid });
                    break;
                case "dizzy":
                    f.pendingLaunch = null;
                    f.tumble = false;
                    f.kbx = f.kby = f.vx = 0;
                    f.charging = false;
                    f.EnterStateDeferred(FState.DIZZY);
                    f.subState = frames;
                    f.loveStun = false;
                    break;
                case "poison":
                    f.poisonTimer = frames;
                    f.poisonDps = 2;
                    f.poisonBy = by;
                    devEvents.Add(new SimEvent { type = "poisoned", port = f.port, attacker = by, x = f.x, y = f.y + GameData.Character(f).height * 0.6 });
                    break;
            }
        }

        // A fighter becomes another character where they stand (keeping their port, team, stocks, percent and stats).
        public void SwapFighter(int port, string charId)
        {
            if (port < 0 || port >= fighters.Count || !GameData.Characters.TryGetValue(charId, out var def)) return;
            var old = fighters[port];
            if (old.duoMate >= 0 || def.duo != null) return; // (a duo is two fighters: not swapped in or out)
            if (old.grabPartner >= 0 && old.grabPartner < fighters.Count)
            {
                var p = fighters[old.grabPartner];
                p.grabPartner = -1;
                p.EnterStateDeferred(p.grounded ? FState.IDLE : FState.AIR);
            }
            Actions.ReleaseLedge(this, old);
            projectiles.RemoveAll(q => q.owner == port);
            var f = new Fighter(port, def, new SpawnPoint { x = old.x, y = old.y, facing = old.facing }, old.stocks, old.tapJump)
            {
                team = old.team, cStickTilt = old.cStickTilt, percent = old.percent, statPercent = old.percent, stats = old.stats, statDealt = old.statDealt, surge = old.surge,
                grounded = old.grounded, groundId = old.groundId, input = old.input, prevInput = old.input,
            };
            if (!f.grounded) f.EnterStateDeferred(FState.AIR);
            fighters[port] = f;
            if (!old.IsActive) ResetToSpawn(f); // (swapped while knocked out: back on their spawn)
            events.Add(new SimEvent { type = "transform", port = port, x = f.x, y = f.y + def.height * 0.5, id = charId });
        }

        // Training helper: everyone back to spawn at 0% (call between ticks).
        public void ResetTraining()
        {
            ClearForReset();
            foreach (var f in fighters) if (f.state != FState.ELIMINATED) ResetToSpawn(f);
        }

        // Before everyone's put back on their spots (training's reset, Sudden Death): the shots, spills and ledge holds gone.
        void ClearForReset()
        {
            projectiles.Clear();
            puddles.Clear();
            gas.Clear();
            pendingPummels.Clear();
            pendingThrows.Clear();
            for (int i = 0; i < ledgeOwner.Length; i++) ledgeOwner[i] = -1;
            krakenBy = -1; // (Kraken.cs: the sea gone, and whoever was in it out)
            krakenLeft = krakenAge = slapAge = 0;
            foreach (var f in fighters) f.seaHold = 0;
        }

        // A fighter back on their spawn spot at 0%, standing, nothing on them (between ticks, after ClearForReset).
        void ResetToSpawn(Fighter f)
        {
            var stage = Stage;
            var sp = stage.spawns[f.player % stage.spawns.Count];
            double sx = sp.x - (f.duoSecond ? sp.facing * GameData.Character(f).duo.gap : 0);
            f.x = f.prevX = sx;
            f.y = f.prevY = sp.y;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.facing = sp.facing;
            f.grounded = true;
            f.groundId = stage.surfaces.FindIndex(s => s.solid && sx >= s.x1 && sx <= s.x2);
            f.duoOut = false;                          // (the duo both back, Red leading)
            f.duoLead = f.duoMate >= 0 && !f.duoSecond;
            f.assistMove = null;
            f.percent = f.statPercent = 0; // (not healing)
            f.hitlag = 0;
            f.hitstun = 0;
            f.pendingLaunch = null;
            f.grabPartner = -1;
            f.ledgeId = -1;
            f.shieldHP = Mech.SHIELD_MAX;
            f.staleQueue.Clear();
            ClearStatus(f);
            for (int k = 0; k < f.ammo.Length; k++) f.ammo[k] = 100;
            f.RefreshAirResources();
            f.EnterStateDeferred(FState.IDLE);
        }
    }
}
