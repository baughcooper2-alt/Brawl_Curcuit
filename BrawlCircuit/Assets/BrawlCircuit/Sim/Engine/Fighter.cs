// =============================================================================
// Fighter.cs - fighter state (plain data) + per-tick input interpretation
// (port of src/sim/fighter.js and src/sim/states.js). Field names mirror the
// JS prototype so the two can be compared line by line.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public enum FState
    {
        IDLE, WALK, DASH, RUN, RUN_TURN, SKID, TURN, CROUCH, JUMP_SQUAT, LANDING,
        AIR, FALL_SPECIAL,
        ATTACK, AIR_ATTACK, SPECIAL, REBOUND,
        SHIELD, SHIELD_STUN, SHIELD_DROP, SHIELD_BREAK, DIZZY, SPOT_DODGE, ROLL, AIR_DODGE, PARRY,
        HITSTUN, TUMBLE, KNOCKDOWN, DOWN_WAIT, GETUP, GETUP_ROLL, TECH, TECH_ROLL,
        LEDGE_CATCH, LEDGE_HANG, LEDGE_GETUP, LEDGE_ROLL, LEDGE_JUMP, LEDGE_TRUMPED,
        GRAB, GRAB_HOLD, PUMMEL, THROW, GRABBED, THROWN, GRAB_RELEASE,
        RESPAWN, KO, ELIMINATED,
        FROZEN, // encased in ice (Rick's freeze ray); subState = frames left
        CHUTE,  // hanging from a parachute (Perry's up throw): lifted, then drifting down; mash to get free
        BURIED, // stuck in the floor to the waist (the Lego man's down throw); subState = frames left, mash to get free
    }

    public static class BI
    {
        public const int Attack = 0, Special = 1, Jump = 2, Shield = 3, Grab = 4, Taunt = 5, Amp = 6, Super = 7, GhostQuick = 8, GhostStrong = 9;
    }

    public class PendingLaunch
    {
        public double kb, angle, sdi;
        public bool noPush; // flinch only: no movement
        public PendingLaunch Clone() => (PendingLaunch)MemberwiseClone();
    }

    public class FighterStats
    {
        public double damageDealt, damageTaken;
        public int kos, falls;
        // The results screen's stat rows (tracked for everyone, every match):
        public int selfDestructs;       // falls nobody knocked them into (no one's hit since they last respawned)
        public double healing;          // percent healed (any way: a lollipop, a chug jug, a Chance card...)
        public double peakDamage;       // the highest percent they reached
        public double launchDistance;   // the furthest a single launch carried them (game units)
        public int groundFrames, airFrames; // time spent on the ground / in the air while in play
        public int attacks, attacksLanded;  // attacks used (each attack, aerial or special started) / ones that hit someone
        public int grabs, throws, ledgeGrabs, projectiles; // grabs that caught someone, throws done, ledges caught, projectiles fired
        public FighterStats Clone() => (FighterStats)MemberwiseClone();
    }

    public class Fighter
    {
        public const int NEVER = 999;

        public int port, team;
        public string charId;
        // Kinematics
        public double x, y, prevX, prevY, vx, vy, kbx, kby;
        public int facing = 1;
        public int caughtFacing = 1; // the way they faced when a command grab caught them (Mike Nolan's slam sends them on that way)
        public bool grounded = true;
        public int groundId;
        // Action state
        public FState state = FState.IDLE;
        public int stateFrame = 1;
        public string move;
        public string item; // held item (e.g. Sassy's joint), or null
        public int itemUses; // swings left with an item that changes attacks (Lego sword)
        public int moveInstance;
        public List<int> hitVictims = new List<int>();
        public int chargeFrames;
        public bool charging, shortHopAerial;
        public double counterDmg, gravityMult = 1, fallCapMult = 1, driftMult = 1, aimX, aimY;
        public int subState, landLag;
        public bool restart, iframe, noFriction;
        public double tractionMult = 1;
        public bool ignorePlatforms;
        public int helplessLanding;
        public int lastStaledInstance = -1;
        // Air resources
        public int jumpsUsed;
        public bool airdodgeUsed;
        public int airdodges; // air dodges taken this time in the air (airdodgeUsed once it reaches Mech.AIR_DODGES)
        public bool chased; // has had a chase's jump back since they last touched the ground (Combat.Chase)
        public List<string> usedAir = new List<string>();
        public bool fastFalling;
        // Damage
        public double percent;
        public int stocks = 3, hitlag, hitstun;
        public int ventT, ventFrom = -1; public double ventMid, ventKbx, ventVx; // OfficeVentTraversal: ticks into a vent ride, the vent they went in by, their height and speeds going in
        public int lairLavaTicks; public double lairLavaX; // LavaLairTrap: ticks sunk in the Lava Lair's lava, where it caught them
        public int paintedLavaBurnAt, paintedLavaJumpAt, paintedTrafficPass = -1, paintedTrafficPrev = -1; // PolusSugarHazards: next lava burn / jump, the last two karts (car passes) that hit
        public bool tumble;
        // The launch flying them: how many times faster than plain knockback it plays out (Combat.LaunchScale; 1 = none),
        // and how far they've bent it with the stick so far (degrees, Physics.BendLaunch).
        public double launchScale = 1, launchBend;
        public PendingLaunch pendingLaunch;
        public int lastHitBy = -1;
        public double shieldHP;
        public int intangible, invincible, armorFrames;
        public List<string> staleQueue = new List<string>();
        public int dodgeStale, dodgeStaleTimer;
        // Status effects
        public int slowTimer;            // slowed (freeze ray): sits out every third tick while > 0
        public int freezeHits, freezeTimer; // freeze-ray hits taken within the current window
        public bool pendingKO;           // disintegrated: KO'd at the end of this tick
        // Character meters
        public double[] ammo = new double[0]; // Rick's gun: charge per shot type (0-100)
        public int shot;                 // selected shot type (index into def.shots)
        public double high;              // Donny's high meter (0-100)
        public int peakTimer;            // frames of peak high left
        public int sinceRip;             // frames since Donny last ripped the bong (the high starts wearing off after a while)
        public bool crashPending;        // peak high ran out: crash at the next free moment
        public bool gloveBuff;           // Donny smoked his joint to the end: his next boxing-glove attack hits harder (move "buff")
        public int buffInstance = -1;    // ...the move instance that's spending it (all its hits get it)
        public bool tripped, downFaceDown; // how he went down: tripped (a trip hit), on his front (the get-up attack picked: Luxo Jr.'s)
        public bool downTrip;            // ...tripped, kept until he's up (the view's trip get-up; tripped itself is spent on the get-up attack)
        public int overcharge;           // Koko: overcharged shots left (OverchargeSpec)
        public int cannonLoad;           // ...and how far it is loaded towards the next one (OverchargeSpec.load)
        public int swapReadyAt;          // the frame his Swap Blast is ready again (ReconSpec.swapWait)
        public int gauntletInst = -1;    // Darwin: the attack that last wore a gauntlet down (one blow of it an attack, however often it hits)
        public double gauntletNow = 1;   // ...and what that attack is multiplied by
        public int landedAt = -9999;     // the frame (SimWorld.frame) this fighter last landed a hit on someone
        public int gauntletR, gauntletL; // Darwin's gauntlets: punches left on each (0: none on that hand; GauntletSpec)
        public int forgeR, forgeL;       // ...how far a build called off or knocked out of him had got (move frames), kept for the next try
        public int forgeBR, forgeBL;     // ...the same for his boots
        public bool bootR, bootL;        // Darwin's anti-gravity boots (BootsSpec): built, his until he's KO'd
        public bool bootsOn;             // ...turned on: he falls up
        public int bootsLeft;            // ...frames of it left since he last stood on the ground
        public double bootsWalk;         // ...how far he's walked on this wall or underside
        public int wardOn, wardAge, wardCool, wardFace = 1; // Darwin's banana shield (WardSpec): 0 none, 1 tumbling to the ground, 2 up
        public double wardX, wardY, wardVX, wardVY, wardHp;
        public List<int> wardHit = new List<int>(); // ...the attacks that have hit it (move instance * 8 + port)
        public bool gauntletDone;        // ...this build's gauntlet is on (past the point its shield cancel works)
        public int eureka;               // Darwin's Eureka stacks (EurekaSpec)
        public int eurekaLive, eurekaInst = -1; // ...stacks a physical strike is spending, and its move instance
        public int cooldown;             // frames before a move with a cooldown (Donny's four-wheeler) can be used again
        public int parryCD;              // frames before a parry (Aang's Water Parry) can catch again
        public int parryLive = -1;       // the parry activation whose window is catching (port * 100000 + moveInstance; -1 none)
        public bool parryBlob;           // Aang's water blob is out (ParrySpec.blob), at parryBlobX / Y (the view draws it there)
        public double parryBlobX, parryBlobY, parryBlobR; // ...and how big (a droplet, or spread into a shield)
        public int trash;                // WALL-E: pieces of trash he's picked up (his big cube needs TrashSpec.need)
        public int loopFrames;           // a held special's loop (WALL-E's spray): frames it has looped so far
        public int weightsOff;           // Rock Lee: frames left with his ankle weights off (faster, launched further)
        public int weightsCD;            // ...frames before he can drop them again once they're back on
        public int gates;                // Rock Lee: Inner Gates open (0-4): harder, faster hits, draining his health
        public int gateCharge;           // ...frames his gate move has been held toward the next gate (or toward closing them)
        public int element;              // Club Penguin: his mallet's Card-Jitsu enchantment (0 none, else 1 + its index in enchant.cycle)
        public int enchantNext;          // ...the index of the element his next card brings out
        public int belts;                // ...belts earned toward his black belt (enchanted hits landed)
        public bool cardBelt;            // ...this card's element has earned its belt already (a kept element earns one per card)
        public int wetSlide;             // soaked: how long the splash will make them slide
        public int ninjaTimer;           // ...frames left as a ninja (black belt earned)
        // Terraria Guy (Terraria.cs): his armour and tools (tiers 0 wood .. 4 gold; a broken one falls back to wood but keeps
        // its tier to be repaired), what's left of each upgraded tool, his materials, rocket fuel, workbench, crafting, chest weapon
        public int tgArmor, tgSword, tgPick, tgHatchet, tgSwordUses, tgPickUses, tgHatchetUses;
        public bool tgSwordBroken, tgPickBroken, tgHatchetBroken;
        public int tgDirt, tgWood, tgStone, tgCopper, tgIron, tgSilver, tgGold;
        public int tgFuel, tgMine, tgBuild, tgToolInst = -1, tgCraftSel = -1, tgCraftT, tgCraftMade, tgSwings;
        public double tgBenchX, tgBenchY; public int tgBenchHp, tgBenchWait, tgBenchHitInst = -1, tgBenchHitBy = -1;
        public string tgChest;           // his chest weapon (null: none)
        public int tgHealFrom = -1, tgHealGot; // ...a campfire healing him: which (its uid) and how much it has
        public int hypnoTimer;           // hypnotized (Crazy Dave's hypno-shroom): frames left walking away, out of their own control
        public int hypnoDir;             // ...the way they're walking
        public double hasteAcc;          // speed-ups (Lee's weights / gates): builds up; each whole one is an extra tick (SimWorld.Haste)
        public bool loveStun;            // dizzy from Naruto's Sexy Jutsu: hearts instead of stars (view)
        public int spinHit;              // frames left spinning head over heels from a hit (view)
        public bool dropped;             // this move's "drop" was used (Donny's grenade from the parachute: once a ride)
        public int loops;                // throw sequences: repeats left of the current looping throw move
        public string heldPose;          // while grabbed / thrown: the pose the grabber's move puts us in (view only)
        public double heldTilt, heldZ;   // while thrown: tipped over forward about our feet, degrees; nearer the camera (view only: HoldKey)
        public int iceLedge = -1;        // Frozone's slide: the ice ledge he's laying (uid), -1 = none
        public double iceTravel;
        public double studs;             // the Lego man's studs (earned by dealing damage; lost on a KO)
        public int gearTier;             // ...gear he's built: 1 sword, 2 hook + helmet, 3 hurting bricks, 4 blaster (lost on a KO)
        public bool armOut;              // ...his arm is thrown / lying somewhere (one-armed until he walks over it)
        public int carry = -1, rush;     // a stage item they carry (its uid), and ticks of turbo boots left (StageItems.cs)
        public int heldItem = -1;        // a world item this fighter carries (uid; an enemy holding the Lego arm), -1 = none
        public int brickCD;              // frames before the Lego man's bricks can hurt this fighter again
        public int tetherLedge = -1;     // grappling hook: the ledge it's hooked to (-1 = none)
        public double hookOut = -1;      // ...how far its hook has flown so far (TetherSpec.fly; -1: it's there)
        public double tetherX, tetherY;  // ...that ledge's corner (the view draws the rope to it)
        public int thrustFuel;           // Frozone's mist rise: frames of mist left this move
        public double thrustV;           // ...how fast it's lifting him (builds while held)
        public bool thrusting;           // ...blasting mist this frame (its hitbox is only out then)
        public bool cSmash;              // this smash came from the right stick (C-stick): it charges while the stick is held
        public bool hatOut;              // Perry's hat is flying (thrown like a boomerang): it's not on his head
        public bool ropeOn;              // a rope is out from this fighter this frame (grappling hook), to tetherX / tetherY
        public int pullTarget = -1;      // Perry's hook hit this fighter: he's being pulled to them
        public bool airBrick;            // the Lego man built a brick under himself in the air (again only after touching the stage)
        public int chuteMash;            // presses left to get free of a parachute (or out of the floor, buried)
        public double chuteRise;         // ...how high it lifts them         // ...path laid since the last icicle was set to drop
        public double swimLean;          // swimming: body tilt in radians, head toward +x when positive (boxes + view)
        public int endoStage;            // Freddy: how many costume parts have come off (1 = the face mask): hitting harder (until KO'd)
        public int beamed;               // caught in a tractor beam (the crewmate's up special): frames it still holds them (Physics)
        public double beamVy, beamX;     // ...how fast it lifts them, and its middle (they're drawn toward it)
        public bool reversible;          // a neutral / side special in its first frames: the stick pushed back turns it round (B-reverse)
        public bool jumpCut;             // a ground jump still rising: letting go of jump now cuts it short (no lower than a short hop)
        public int jumpTicks;            // ...frames since it left the ground (MovementFeel.ShortHopWindow)
        public double jumpFromY;         // ...where it took off
        public int jumpBurst;            // a full hop's burst off the ground (MovementFeel.JumpBurst): frames of it left
        public bool burstStarted;
        public double burstVy, burstStep; // ...its speed as last set (anything else setting vy ends it), what it loses a frame
        public int maskTimer, maskBy = -1; // wearing Freddy's jumpscare mask: frames left, whose (his lunge won't take them meanwhile)
        public double maskDps;           // ...damage it deals a second
        public int poisonTimer, poisonBy = -1; // poisoned (Rick's vial): frames left, by whom
        public double poisonDps;         // ...damage it deals a second
        public int burnTimer, burnBy = -1; // on fire (Club Penguin's fire mallet, his flame breath): frames left, by whom
        public double burnDps;           // ...damage it deals a second
        public int wetTimer;             // soaked (his water mallet): landing on a floor meanwhile splashes, and they slide (slideTimer)
        public bool wetAir;              // ...soaked and off the floor since (the next landing splashes)
        public int slideTimer;           // sliding on a splash: their traction is x slick meanwhile
        public double slick = 1;
        public int slipTimer;            // hit by his water balloon: the next step they take on the floor meanwhile, they slip
        public double flameFuel = 1;     // Club Penguin's flame breath: 1 full, down while he breathes it, back up when he doesn't
                                         // (Brotato's flamethrower: CharacterDef.fuel)
        public int usesLeft = -1;        // a move with a few uses (MoveDef.uses, Brotato's turret): how many are left (-1: all of them)
        public int usesRefill;           // ...frames until they're all back, once he's used the last
        public int usesWait;             // Brotato's turret broken: no new one until this runs out
        public int balloons;             // Freddy's balloons left (up special)
        public string copied;            // the crewmate: the last ability that hit him, "@<character>:<move>" (his side special replays it until the next hit)
        public string rootMove;          // the move this action began with: a combo's later hits, a throw's next part, a counter's strike,
                                         // a hook's pull and its projectiles all count as it (what the crewmate copies when it hits him)
        public int dumplingsLeft;        // Po: dumplings in his bowl (0: the bowl's next, -1: bowl thrown; refilled by a KO either way)
        public double stamina;           // Po: energy (specials use it up, eating dumplings gives it back)
        public int eaten;                // ...dumplings eaten this stock (each makes him hit harder)
        public bool passedOut;           // ...out cold (DIZZY) from running out of energy
        public double jet;               // Buzz: jetpack fuel
        public double jug;               // Jonesy: chug jug left (frames of drinking)
        public double battery;           // Baymax: battery left (attacks use it up, his neutral special recharges it)
        public int batteryInstance = -1; // ...the move instance last charged for (each attack pays once)
        public bool scanning;            // ...this recharge began on a flat battery: his medical scan, healing for as long as he holds it
        public double healRate;          // ...what this recharge heals him a frame (set as it starts: more the flatter his battery was)
        public int armorHits;            // hits his armour takes without flinching (Baymax's down special: the next one)
        public bool buildMode;           // Jonesy: in build mode (his build moves replace his combat ones)
        public int jetIdle;              // ...frames since he last burned any (it refuels after a moment)
        public int barrier;              // Buzz's gadget shield: frames left (hits are absorbed while it holds)
        public double barrierHP;         // ...damage it can still take
        public bool endless;             // story: a KO never costs them a stock (PlayerConfig.endless)
        public bool compacted;           // story: summarised (Compaction.cs): three specials forgotten, raw code when out
        public double size = 1;          // x their usual size (PlayerConfig.size)
        public double hp, hpMax, poise;  // hpMax > 0: a boss (PlayerConfig.hp)
        public string[] squad;           // SQUADS: who this player brings, in order (null: only the one)
        public int squadAt;              // ...how many of them are down
        public string baseChar;          // the character he is (charId can differ: a dev character swap)
        public int outAt = -1;           // the frame they lost their last stock (-1: still in): the results' placings
        public bool djumpBack;           // their last air jump went backward (the view flips them backward)
        public bool launching;           // results stats: a launch is carrying them (from launchX / launchY)
        public double launchX, launchY, statPercent; // ...where it started; their percent as of last tick (healing)
        public int ultAge, teamBoost; // ticks since their ultimate began (0: none lately), and left of a TEAM ULTIMATE's extra power (TeamSuper.cs)
        public int surgeHold;    // frames left in which what they hit doesn't fill the Surge Meter (just spent)
        public double statDealt; // the damage they'd dealt as of last tick (the Surge Meter)
        public int lastLandedInstance = int.MinValue; // ...the attack that last counted as landed (each attack counts once)
        public int tokenSel;             // Mr. Monopoly: the game token picked (index into def.tokens.kinds)
        public bool tokenHeld;           // ...holding it, ready to throw with the next neutral special
        public bool chanceReady = true;  // ...has hit someone since his last Chance card (he can draw another)
        public int chanceCard = -1;      // ...the card he drew this down special (index into def.chance.cards; -1 none)
        public double cashBuff;          // ...his next hit deals this many times the damage (0: none; a Chance card)
        public int reverseTimer;         // left and right swapped (Mr. Monopoly's thimble on their head): frames left
        public bool pinned;              // BURIED flat under Mr. Monopoly's iron instead of in the floor (view: lying down)
        public int houseInstance = -1;   // ...the side special whose row of houses is standing (a new one clears the old row)
        public int cageTimer;            // view: flying off in Mr. Monopoly's jail cell (his forward / back throw), frames left
        public double soul;              // the Knight: SOUL (Nail hits fill it; spells and Focus spend it)
        public int soulPaid = -1;        // ...the move instance whose spell cost was last paid (each pays once)
        public double focusLeft;         // ...SOUL still to drain into this Focus (lost if it's interrupted)
        public string charm;             // ...the charm he picked before the match (CharacterDef.charms; null: none)
        public int bullets;              // ...shots in his flintlock (one a stock)
        public int rifleRounds;          // Master Chief's assault rifle: rounds left in the magazine (CharacterDef.rifle)
        public int reloadHeld;           // ...frames his reload has been held so far
        public int curseTimer;           // cursed (Jack's Aztec gold coin): frames left, taking curseMult x damage
        public double curseMult = 1;
        public bool recon;               // Kaiser's Recon Mode: goggles down
        public int markTimer, markBy = -1; // Marked (ReconSpec): frames left, whose Mark
        public int droneLeft, droneAge, droneLevel; // Kaiser's Recon Drone while it's up...
        public double droneX, droneY;               // ...and where it is
        // Scourge (Engine/Scourge.cs)
        public bool anchorOut;           // Away: his anchor's out on its chain
        public int unhit;                // frames since anyone last hit him (RegenSpec)
        public int counteredBy = -1;     // whoever his parry last caught
        public int seaHold, seaMash;     // caught in the Kraken's sea (Kraken.cs): frames in it (0: not), presses made to get out
        public double seaHurt;
        public int inkSlow;              // covered in his ink: moving slower, frames left
        // Grudge (Engine/Grudge.cs)
        public int tier;                 // Scrappy 0, Riled 1, Unhinged 2 (as last announced)
        public int attitude;             // Bad Attitude: frames left at Unhinged
        public double honey;             // what's in her jar (HoneySpec.max: full)
        public int honeyEaten = -1;      // ...the move instance that has already licked its honey off
        public int honeySlow;            // covered in her honey: a quarter slower, frames left
        public int shrug;                // her armour (Shrug It Off): frames before it wears off
        public bool shrugOver;           // ...it has, and she's yet to feel it
        public int climbUsed;            // Claw Climb: frames of it used since she last stood on something
        public double climbDist;         // ...how far this climb has gone
        public bool kneel;               // stunned onto their knees (HitboxDef.kneel)
        // Master Kroakus (Engine/Kroakus.cs)
        public double aimLeft;           // how far his launch still has to go
        public int smokeLeft;            // frames left gone in the smoke (his air dodge)...
        public double smokeX, smokeY;    // ...and where he'll come out
        public int wallUsed;             // frames clung to walls since he last stood on something
        public int kunaiBack;            // the chain being hauled back in: frames left
        public bool inCart;              // Briggs is in his minecart (Engine/Briggs.cs)
        // Finn (Engine/Finn.cs)
        public double belly;             // the damage of what he's swallowed, waiting to be spat out (0: nothing)
        public int swift;                // frames of puddle speed left...
        public double swiftBy = 1, swiftAccel = 1; // ...how much faster, and how much sooner
        public bool surfing;             // on his wave
        public int tide, tideOut, tideDir, tideWith; // the wave of his ultimate: ticks it has run (0: none), ticks since it began to go down, its way, who it has met (a bit each)
        public double tideX, tideY, tideEdge; // ...where it is, the floor it runs over, and where that floor ends
        // Cairn (Engine/Cairn.cs)
        public double crystal;           // his bar (CrystalBar.full: full)
        public int crystalWait;          // ...frames before it grows again after a blow
        public int crystalInst = -1;     // ...the move instance that has already paid
        public double crystalShare;      // ...and how much of its cost he had (0..1)
        public int plating;              // Full Plating: frames left
        // Jackpot (Engine/Jackpot.cs)
        public int junk, junkHits;       // what the slot machine paid him (SimWorld.Umbrella, Lid, Bag; 0: nothing), and the blows left in it
        public int junkNext;             // ...won, not in his hands yet
        public int junkInst = -1;        // ...the attack that last wore it
        public int reels;                // the machine's nine pictures, two bits each (SimWorld.Picture)
        public int floatUsed;            // frames of Umbrella Float since he last stood on something
        public bool floating, wasFloating, lidOut;
        public double backAngle;         // his Circuit Breaker: which way his back points, degrees from straight up (+: right)
        // Kurenai (Engine/Kurenai.cs)
        public int spiritLeft;           // Spirit Fire: frames left
        public int stepsUsed;            // Phantom Step: dashes made since the first
        public int clonesLeft, cloneWait, cloneDir; // Three Foxes still to come, frames till the next, the way they go
        public double cloneX, cloneY;    // ...and from where
        public int echoLeft, echoBy = -1; // a cut of hers about to come again on this fighter: frames, whose
        public double echoDmg;
        public int moon;                 // the power in her sword (MoonSpec.full: all of it); her ghost lives on it, a point a frame
        public bool ghostOn;             // her ghost is out...
        public double ghostX, ghostY, ghostPX, ghostPY; // ...where, and where it was last tick
        public int ghostFace = 1, ghostFrame, ghostInst; // the way it looks; how far into its attack, and which one that is
        public string ghostMove;         // ...the attack (null: it follows her)
        public double ghostToX, ghostToY; // ...and where it does it
        public int ghostStay;            // ...and how long it still stands there
        public bool ghostSwapped;        // she has changed places with it since she last stood on something
        public List<int> ghostHit = new List<int>(); // who that attack has hit
        // Maverick (Engine/Maverick.cs)
        public int bombs, bombWait;      // in his rack; frames till the next one's in
        public double dropFrom;          // the highest he's been on this fall
        public bool gliding;             // wings spread this frame (set again each tick; hoverUsed: how much of it he's used)
        public double carpetX;           // Carpet Rollout: where he comes down again
        // Morana (Engine/Morana.cs)
        public int gas, resin;           // what's left in her tank (frames of spraying) and of her globs, this life
        public bool unmasked;            // her mask is gone for the rest of it
        public bool ownGas;              // she's in gas of her own, or about to be: her mask comes down (FighterView.Morana.cs)
        public int arm;                  // whose turn it is among her arms (pummels, claws)
        public int pinLeft;              // frames she still has them on their back
        public double fume;              // on a rival: how much of her gas they've breathed (0-100)...
        public int fumeBy = -1, fumeImmune, gasIn; // ...whose, frames they can't be exposed again, frames in it since it last hurt
        public bool choking;             // coughing it up (DIZZY)
        public int sunk;                 // going to their knees for this many frames of DIZZY, then flat (her super)
        public int barShot, barLeft;     // Dash Barrage: which lunge, frames left to aim it...
        public double barAngle, barX, barY, barLen; // ...where the bar points, where the leap or the lunge began, how far this lunge goes
        public double overshield;        // Master Chief: his shield gauge (CharacterDef.overshield; empty while his Overshield is up)
        public int overshieldTimer;      // ...frames his Overshield has left (0: none)
        public int reelLeft, reelTotal;  // a grab reeling its victim in (MoveDef.reel): frames left of it, out of
        public double reelDx;            // ...how far out from where he holds them they were caught
        public int sneakers;             // Jake: frames left in his Super Sneakers (CharacterDef.sneakers; 0: not on)
        public int sneakersCD;           // ...frames before he can put them on again once they're off
        public int paint;                // ...his spray can's colour (an index into CharacterDef.paint.colors)
        public double pogoFromY;         // ...the height his down air started from (his pogo bounce goes back up about that far)
        // Bill Cipher (Engine/Bill.cs)
        public int hoverUsed;            // frames he's hovered this jump (CharacterDef.hover; back to 0 on landing, a ledge, a hit)
        public bool hovering;            // ...hanging in the air this frame (set again each tick)
        public int dealNext;             // ...the offer his next contract makes (an index into CharacterDef.deal.offers)
        public int boundTimer;           // Bound by Bill's deal: frames left (his grab on them is possession, his eye beam bends to them)
        public int boundBy = -1;         // ...whose deal it was (port)
        public int possessedBy = -1;     // possessed: whose player is driving this body (Bill's port; -1: nobody)
        public int possessTimer;         // ...frames left of it (their presses take some off)
        public int possessHits;          // ...the punches he's made them throw at themselves
        public int possessButtons;       // ...their own buttons last tick (a new press shortens it)
        public double possessX1, possessX2; // ...the floor they can be walked along (never off its edges)
        public int possessing = -1;      // Bill: the body he's in (port; -1: his own)
        public double expressVx, expressVy; // Bill's Nightmare Express: the way he's flying (and how fast)
        public bool expressTurned;       // ...its one turn is used
        public bool dealBuff;            // the next hit's boost (cashBuff) came from Bill's Power deal, not a Chance card (view)
        // M&M's duo (CharacterDef.duo, Duo.cs)
        public int player;               // the player this fighter is (its own port; a duo's partner: its leader's)
        public int duoMate = -1;         // the other half of the duo (port); -1: not a duo
        public bool duoSecond;           // ...this is the partner the duo adds (Yellow), after all the players
        public bool duoLead;             // ...the one the player's input drives (Red; Yellow once Red's down)
        public bool duoOut;              // ...down until the other is KO'd too (that KO cost no stock)
        public string assistMove;        // the partner: its part of the leader's move, waiting for the leader's frame assistAt
        public int assistFor = -1, assistAt; // ...of the leader's move instance assistFor
        public int duoSeen = -1;         // ...the leader's latest move instance it has looked at
        public int duoGrab = -1;         // ...the leader's grab (its stats.grabs count) it has already pummelled once
        public int assisting = -1;       // ...the leader's move instance its current move is helping with
        // Ledge
        public int ledgeId = -1, ledgeRegrabLock;
        public int slideLedge = -1;      // the ledge an up special that bumped the deck's underside is being slid round to (Physics.StartLedgeSlide)
        public int portalLock;   // ticks before a door / vent (stage portals) can take them again
        public int glassLock;    // ticks before another slam into breakable glass counts (one slam, one hit)
        public bool ledgeFresh = true;
        // Grabs
        public int grabPartner = -1, grabTimer;
        public string grabMove;          // the move whose grab caught the one he holds (gearMoves tag "grip:<move>": Darwin's Gravity Slam throws)
        // Platforms
        public int dropSurface = -1, dropTimer;
        // Match
        public int koTimer;
        // The Surge Meter (Surge.cs; a player's own: an M&M's partner's is its leader's)
        public double surge;             // 0-100
        public int psyHold, psyHoldBy = -1; // held still by a `hold` hit (HitboxDef.hold): frames left, and by whom
        public double psyHoldKb, psyHoldAngle; // ...then launched this hard, this way
        public double psyLift; public int psyLiftLeft; // ...rising this much a frame, for this many frames more (HitboxDef.lift)
        public int surgeFull;            // frames the meter has been full (the CPU waits a moment before its Circuit Breaker)
        public double breakerPct;        // their percent when the latest Circuit Breaker began (a breaker throw's killAt reads it)
        public bool mateLock;            // caught in Darwin's Checkmate (frozen with blackout until his finish launches them)
        public double mateAngle, matePct; // ...the line they'll go along, and their percent when it caught them
        public int blackout;             // frozen in the dark by Freddy's Power Outage: frames left (nothing about them moves meanwhile)
        // Input
        public bool tapJump;
        public bool cStickTilt;          // the right stick does tilts on the ground (Smash's "Right Stick: Tilt Attack")
        public InputFrame input, prevInput;
        public int[] buf = { NEVER, NEVER, NEVER, NEVER, NEVER, NEVER, NEVER, NEVER, NEVER, NEVER };
        public int[] bufSmashX = new int[10], bufSmashY = new int[10];
        public int xSinceNeutral, ySinceNeutral, smashXAge = NEVER, smashXDir, smashYAge = NEVER, smashYDir, downCrossAge = NEVER,
            cAge = NEVER, cDirX, cDirY, shieldPressAge = NEVER;
        public bool techEligible = true;
        public FighterStats stats = new FighterStats();

        public Fighter(int port, CharacterDef def, SpawnPoint spawn, int stocks, bool tapJump)
        {
            this.port = port;
            player = port;
            team = port;
            charId = def.id;
            x = prevX = spawn.x;
            y = prevY = spawn.y;
            facing = spawn.facing != 0 ? spawn.facing : 1;
            this.stocks = stocks;
            this.tapJump = tapJump;
            shieldHP = Mech.SHIELD_MAX;
            ammo = new double[def.shots.Count];
            for (int i = 0; i < ammo.Length; i++) ammo[i] = 100;
            baseChar = def.id;
            Refill(def);
        }

        // A fresh stock's meters: Po's full bowl and energy, Buzz's full jetpack.
        public void Refill(CharacterDef def)
        {
            dumplingsLeft = def.dumplings?.count ?? 0;
            stamina = def.stamina?.max ?? 0;
            eaten = 0;
            passedOut = false;
            jet = def.jet?.max ?? 0;
            jug = def.jug?.max ?? 0;
            battery = def.battery?.max ?? 0;
            scanning = false;
            healRate = 0;
            armorHits = 0;
            buildMode = false;
            jetIdle = 0;
            barrier = 0;
            barrierHP = 0;
            tokenHeld = false;
            chanceReady = true;
            cashBuff = 0;
            soul = def.soul?.start ?? 0;
            bullets = def.pistol?.shots ?? 0;
            rifleRounds = def.rifle?.shots ?? 0;
            overshield = 0;
            overshieldTimer = 0;
            focusLeft = 0;
            sneakers = 0;
            sneakersCD = 0;
            paint = def.paint != null ? def.paint.colors.Count - 1 : 0; // (his first spray of a stock takes the first colour)
            hoverUsed = 0;
            dealNext = 0;
            honey = def.honey?.max ?? 0;
            crystal = def.cairn?.bar.start ?? 0;
            crystalWait = plating = 0;
            bombs = def.maverick?.bombs ?? 0;
            bombWait = def.maverick?.reload ?? 0;
            gas = def.morana?.tank ?? 0;
            resin = def.morana?.resin ?? 0;
            unmasked = ownGas = false;
            crystalInst = -1;
            junk = junkHits = junkNext = reels = floatUsed = 0;
            junkInst = -1;
            spiritLeft = stepsUsed = clonesLeft = echoLeft = moon = 0;
            ghostOn = false;
            ghostMove = null;
            echoBy = -1;
        }

        Fighter() { }

        // A move id as anyone can look it up: "@<character>:<move>" (one of this fighter's own gets his character).
        public string Qualified(string mv) => mv == null || mv.StartsWith("@") ? mv : "@" + charId + ":" + mv;
        // What a hit from this fighter's current action copies (the ability it began with).
        public string CopyId => Qualified(rootMove ?? move);

        public Fighter Clone()
        {
            var f = (Fighter)MemberwiseClone();
            f.hitVictims = new List<int>(hitVictims);
            f.ghostHit = new List<int>(ghostHit);
            f.wardHit = new List<int>(wardHit);
            f.usedAir = new List<string>(usedAir);
            f.staleQueue = new List<string>(staleQueue);
            f.pendingLaunch = pendingLaunch?.Clone();
            f.buf = (int[])buf.Clone();
            f.bufSmashX = (int[])bufSmashX.Clone();
            f.bufSmashY = (int[])bufSmashY.Clone();
            f.stats = stats.Clone();
            f.ammo = (double[])ammo.Clone();
            return f;
        }

        public bool IsActive => state != FState.KO && state != FState.ELIMINATED;

        // ---------------------------------------------------------------------------
        // Input interpretation (runs every tick, even in hitlag, so inputs buffer).
        // ---------------------------------------------------------------------------
        public void ProcessInput(InputFrame inp)
        {
            var prev = input;
            prevInput = prev;
            input = inp;
            // frozen in a parry: what they press meanwhile stays buffered until it's over (a run, a jump, an attack out of it)
            bool hold = state == FState.PARRY && hitlag > 0;

            double ax = Math.Abs(inp.lx), pax = Math.Abs(prev.lx);
            int sinceX = xSinceNeutral;
            if (SimMath.Sign(inp.lx) != SimMath.Sign(prev.lx) && pax >= Mech.STICK_FLICK_FROM) sinceX = 0;
            if (ax >= Mech.STICK_SMASH && (pax < Mech.STICK_SMASH || SimMath.Sign(inp.lx) != SimMath.Sign(prev.lx)) && sinceX <= Mech.SMASH_WINDOW)
            {
                smashXAge = 0;
                smashXDir = SimMath.Sign(inp.lx);
            }
            else if (smashXAge < NEVER && !hold) smashXAge++;
            xSinceNeutral = ax < Mech.STICK_FLICK_FROM ? 0 : Math.Min(sinceX + 1, NEVER);

            double ay = Math.Abs(inp.ly), pay = Math.Abs(prev.ly);
            int sinceY = ySinceNeutral;
            if (SimMath.Sign(inp.ly) != SimMath.Sign(prev.ly) && pay >= Mech.STICK_FLICK_FROM) sinceY = 0;
            if (ay >= Mech.STICK_SMASH && (pay < Mech.STICK_SMASH || SimMath.Sign(inp.ly) != SimMath.Sign(prev.ly)) && sinceY <= Mech.SMASH_WINDOW)
            {
                smashYAge = 0;
                smashYDir = SimMath.Sign(inp.ly);
            }
            else if (smashYAge < NEVER && !hold) smashYAge++;
            ySinceNeutral = ay < Mech.STICK_FLICK_FROM ? 0 : Math.Min(sinceY + 1, NEVER);

            if (inp.ly <= Mech.FASTFALL_Y && prev.ly > Mech.FASTFALL_Y) downCrossAge = 0;
            else if (downCrossAge < NEVER) downCrossAge++;

            bool cOn = Math.Abs(inp.cx) >= Mech.CSTICK_THRESHOLD || Math.Abs(inp.cy) >= Mech.CSTICK_THRESHOLD;
            bool pcOn = Math.Abs(prev.cx) >= Mech.CSTICK_THRESHOLD || Math.Abs(prev.cy) >= Mech.CSTICK_THRESHOLD;
            if (cOn && !pcOn)
            {
                cAge = 0;
                if (Math.Abs(inp.cx) >= Math.Abs(inp.cy)) { cDirX = SimMath.Sign(inp.cx); cDirY = 0; }
                else { cDirX = 0; cDirY = SimMath.Sign(inp.cy); }
            }
            else if (cAge < NEVER && !hold) cAge++;

            int pressed = inp.buttons & ~prev.buttons;
            for (int i = 0; i < Btn.List.Length; i++)
            {
                if ((pressed & Btn.List[i]) != 0)
                {
                    buf[i] = 0;
                    bufSmashX[i] = smashXAge <= Mech.SMASH_WINDOW ? smashXDir : 0;
                    bufSmashY[i] = smashYAge <= Mech.SMASH_WINDOW ? smashYDir : 0;
                }
                else if (buf[i] < NEVER && !hold) buf[i]++;
            }
            if ((tapJump || ghostOn) && inp.ly >= Mech.TAPJUMP_Y && prev.ly < Mech.TAPJUMP_Y && smashYAge == 0) buf[BI.Jump] = 0;

            if ((pressed & Btn.Shield) != 0)
            {
                techEligible = shieldPressAge >= Mech.TECH_LOCKOUT;
                shieldPressAge = 0;
            }
            else if (shieldPressAge < NEVER) shieldPressAge++;
        }

        public bool Buffered(int bi) => buf[bi] <= Mech.BUFFER_FRAMES;

        public bool Consume(int bi)
        {
            if (buf[bi] <= Mech.BUFFER_FRAMES)
            {
                buf[bi] = NEVER;
                return true;
            }
            return false;
        }

        public bool Held(int btn) => (input.buttons & btn) != 0;
        public bool JumpHeld() => Held(Btn.Jump) || ((tapJump || ghostOn) && input.ly >= Mech.TAPJUMP_Y);
        public bool CanTech() => techEligible && shieldPressAge <= Mech.TECH_WINDOW;

        // keepRoot: a follow-up that's part of the same ability (see rootMove); otherwise a move starts a new one.
        public void EnterState(FState s, string mv = null, bool keepRoot = false)
        {
            state = s;
            stateFrame = 1;
            move = mv;
            subState = 0;
            gauntletDone = false;
            swimLean = 0;
            ignorePlatforms = false;
            thrusting = false;
            tetherLedge = -1;
            hookOut = -1;
            cSmash = false;
            pullTarget = -1;
            charging = false;
            gravityMult = 1;
            fallCapMult = 1;
            driftMult = 1;
            armorFrames = 0;
            reversible = false;
            if (mv != null)
            {
                if (s == FState.ATTACK || s == FState.AIR_ATTACK || s == FState.SPECIAL) stats.attacks++;
                moveInstance++;
                hitVictims.Clear();
                chargeFrames = 0;
                if (!keepRoot || rootMove == null) rootMove = mv;
            }
            restart = true;
        }

        public void EnterStateDeferred(FState s, string mv = null, bool keepRoot = false)
        {
            EnterState(s, mv, keepRoot);
            stateFrame = 0;
            restart = false;
        }

        public void RefreshAirResources()
        {
            jumpsUsed = 0;
            airdodgeUsed = false;
            airdodges = 0;
            chased = false;
            usedAir.Clear();
            fastFalling = false;
            hoverUsed = 0;
        }

        // 'up' | 'down' | 'forward' | 'back' | 'neutral'
        public string StickDir(double lx, double ly)
        {
            double ax = Math.Abs(lx), ay = Math.Abs(ly);
            if (ay >= Mech.STICK_TILT && ay >= ax) return ly > 0 ? "up" : "down";
            if (ax >= Mech.STICK_TILT) return SimMath.Sign(lx) == facing ? "forward" : "back";
            return "neutral";
        }
    }
}
