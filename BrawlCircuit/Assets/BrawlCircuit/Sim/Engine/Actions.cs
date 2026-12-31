// =============================================================================
// Actions.cs - the fighter action-state machine (port of src/sim/actions.js).
// One handler per state; entering a state from a handler runs that state's
// frame 1 in the same tick (see RunStateMachine), so an attack pressed on
// tick T is on frame 1 on tick T.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public static partial class Actions
    {
        public static SimWorld world; // the world stepping now (SimWorld.Step): for gear tags that look at it
        const double RUN_HOLD = 0.62;

        public static MoveDef MoveOf(Fighter f) => f.move == null ? null : GameData.Character(f).Move(f.move);

        // The animal (or other model) a move has him turned into right now (Beast Boy's), with its clip, size and so on: only
        // while he's doing the move and inside the window's frames. Anything else (landed, hit out of it, KO'd, respawned) and
        // he's himself again, at his own size, with his own boxes.
        public static MorphWin MorphAt(Fighter f)
        {
            if (f.state != FState.SPECIAL && f.state != FState.ATTACK && f.state != FState.AIR_ATTACK && f.state != FState.THROW) return null;
            var m = MoveOf(f);
            if (m == null || m.morphs == null) return null;
            foreach (var w in m.morphs)
                if (f.stateFrame >= w.from && f.stateFrame <= w.to) return w;
            return null;
        }

        // The move a finished move carries on into: its thenFull when it was fully charged, else its then (null: none).
        static string Then(Fighter f, CharacterDef def, MoveDef m)
        {
            if (m.thenFull != null && m.HasCharge && f.chargeFrames >= m.ChargeLimit && def.Move(Rel(f.move, m.thenFull)) != null)
                return Rel(f.move, m.thenFull);
            return m.then != null && def.Move(Rel(f.move, m.then)) != null ? Rel(f.move, m.then) : null;
        }

        // A move a move leads on to (a combo's next hit, a throw's next part, a counter's strike), named the way
        // `from` is: another fighter's move done by the crewmate ("@perry:sspecial") leads on to more of Perry's.
        public static string Rel(string from, string id)
        {
            if (id == null || from == null || id.StartsWith("@") || !from.StartsWith("@")) return id;
            return from.Substring(0, from.IndexOf(':') + 1) + id;
        }

        internal static bool InWindow(int frame, int[] w) => w != null && frame >= w[0] && frame <= w[1];
        static double Lx(Fighter f) => f.input.lx;
        static double Ly(Fighter f) => f.input.ly;
        static int SmashX(Fighter f, int maxAge = 1) => f.smashXAge <= maxAge ? f.smashXDir : 0;
        static int SmashY(Fighter f, int maxAge = 1) => f.smashYAge <= maxAge ? f.smashYDir : 0;

        // Stick pushed past the smash line this frame, at any speed (shield rolls and
        // spot dodges don't need a fast flick, so they come out reliably on any pad).
        static int PressX(Fighter f) =>
            Math.Abs(f.input.lx) >= Mech.STICK_SMASH && Math.Abs(f.prevInput.lx) < Mech.STICK_SMASH ? SimMath.Sign(f.input.lx) : 0;
        static int PressY(Fighter f) =>
            Math.Abs(f.input.ly) >= Mech.STICK_SMASH && Math.Abs(f.prevInput.ly) < Mech.STICK_SMASH ? SimMath.Sign(f.input.ly) : 0;

        static bool OnPlatform(SimWorld w, Fighter f) => f.grounded && f.groundId >= 0 && !w.Stage.surfaces[f.groundId].solid;
        static int DodgeStaleFrames(Fighter f) => (int)(f.dodgeStale * Mech.DODGE_STALE_ADD);

        static void AddDodgeStale(Fighter f)
        {
            f.dodgeStale = (int)Math.Min(Mech.DODGE_STALE_MAX, f.dodgeStale + 1);
            f.dodgeStaleTimer = (int)Mech.DODGE_STALE_DECAY;
        }

        // Master Chief's shield gauge (CharacterDef.overshield): v more ("overshieldFill", its level: the HUD and the view's shimmer);
        // full, it turns into his Overshield ("overshieldOn": the four-beep recharge chime) and starts again from empty once that's
        // worn off. It doesn't fill while the Overshield is up.
        public static void AddOvershield(SimWorld w, Fighter f, CharacterDef def, double v)
        {
            var os = def.overshield;
            if (os == null || v <= 0 || f.overshieldTimer > 0) return;
            f.overshield = Math.Min(os.max, f.overshield + v);
            if (f.overshield >= os.max)
            {
                f.overshield = 0;
                f.overshieldTimer = os.frames;
                w.events.Add(new SimEvent { type = "overshieldOn", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            }
            else w.events.Add(new SimEvent { type = "overshieldFill", port = f.port, x = f.x, y = f.y + def.height * 0.5, level = f.overshield / os.max });
        }

        // The opponent nearest him (not his team, still in play), or null.
        public static Fighter Nearest(SimWorld w, Fighter f)
        {
            Fighter best = null;
            double bd = double.MaxValue;
            foreach (var o in w.fighters)
            {
                if (o == f || o.team == f.team || !o.IsActive || o.state == FState.RESPAWN) continue;
                double d = SimMath.Hypot(o.x - f.x, o.y - f.y);
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        // Jack's duck-step behind someone: he comes out `gap` past the nearest opponent's far side (not off the floor he's on),
        // facing them.
        static void StepBehind(SimWorld w, Fighter f, CharacterDef def, double gap)
        {
            var o = Nearest(w, f);
            if (o == null || SimMath.Hypot(o.x - f.x, o.y - f.y) > 120) return;
            int side = o.x >= f.x ? 1 : -1;
            double nx = o.x + side * Math.Max(gap, 1);
            if (f.grounded && f.groundId >= 0 && f.groundId < w.Stage.surfaces.Count)
            {
                var s = w.Stage.surfaces[f.groundId];
                nx = Math.Max(s.x1 + 2, Math.Min(s.x2 - 2, nx));
            }
            w.events.Add(new SimEvent { type = "stepBehind", port = f.port, x = f.x, y = f.y, dx = nx - f.x });
            f.x = f.prevX = nx;
            f.vx = 0;
            f.facing = o.x >= f.x ? 1 : -1;
        }

        public static void ToIdleOrAir(Fighter f)
        {
            if (f.grounded) f.EnterState(FState.IDLE);
            else f.EnterState(FState.AIR);
        }

        static void StartJumpSquat(Fighter f, bool shortHopMacro)
        {
            f.EnterState(FState.JUMP_SQUAT);
            f.subState = shortHopMacro ? 1 : 0;
        }

        static void DropThroughPlatform(SimWorld w, Fighter f)
        {
            f.dropSurface = f.groundId;
            f.dropTimer = (int)Mech.PLATFORM_DROP_FRAMES;
            f.grounded = false;
            f.groundId = -1;
            f.vy = -0.5;
            f.jumpsUsed = Math.Max(f.jumpsUsed, 1);
            f.EnterState(FState.AIR);
            w.Emit("drop", f);
        }

        // Held items change attacks: def.itemMoves[item][move] (the Lego man's sword); each
        // swing uses it up and the last one breaks it (port of withItem in actions.js).
        static string WithItem(Fighter f, string id)
        {
            if (f.item == null) return id;
            var def = GameData.Character(f);
            if (!def.itemMoves.TryGetValue(f.item, out var map) || !map.TryGetValue(id, out var alt)) return id;
            if (--f.itemUses <= 0) f.item = null;
            return alt;
        }

        static void StartGroundAttack(Fighter f, string id, bool keepRoot = false)
        {
            // (a low attack that is a counter, Kurenai's: only a special can catch a blow)
            if (id == "dtilt" && GameData.Character(f).Move(id)?.counter != null) { f.EnterState(FState.SPECIAL, id, keepRoot); return; }
            Strike(f, id, keepRoot);
        }
        static void Strike(Fighter f, string id, bool keepRoot) => f.EnterState(FState.ATTACK, Souled(f, WithItem(f, Cooled(f, Gear(f, Reloaded(f, id))))) ?? id, keepRoot);

        // Master Chief's rifle jab with an empty magazine: the reload instead (CharacterDef.rifle)
        static string Reloaded(Fighter f, string id)
        {
            var r = GameData.Character(f).rifle;
            return r != null && id == r.move && f.rifleRounds <= 0 && r.empty != null ? r.empty : id;
        }

        // A spell (the Knight's: a move with a SOUL cost) short of SOUL: its stand-in (soulElse) instead; null when there's
        // none (the move can't come out). A crewmate copying it has no SOUL to pay with, so it's free for him.
        static string Souled(Fighter f, string id)
        {
            var def = GameData.Character(f);
            var m = id != null ? def.Move(id) : null;
            // short of it, its stand-in, and that one's stand-in if it costs too much as well (Cuphead's Super -> EX -> a dud)
            while (m != null && m.soulCost > 0 && def.soul != null && f.soul < m.soulCost - 1e-9)
            {
                if (m.soulElse == null || def.Move(Rel(id, m.soulElse)) == null) return null;
                id = Rel(id, m.soulElse);
                m = def.Move(id);
            }
            return id;
        }

        // ...and it's paid for on its soulAt frame (once per move instance).
        static void PaySoul(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            if (m.soulCost <= 0 || def.soul == null || f.stateFrame != m.soulAt || f.soulPaid == f.moveInstance) return;
            f.soulPaid = f.moveInstance;
            f.soul = Math.Max(0, f.soul - m.soulCost);
            w.events.Add(new SimEvent { type = def.soul.hud == "cards" ? "cardSpend" : "soulSpend", port = f.port, x = f.x, y = f.y + def.height * 0.5, level = f.soul, dmg = m.soulCost });
        }

        // A move with a cooldown (Donny's four-wheeler): using it starts the cooldown, and until that runs out its
        // stand-in (cooldownElse) comes out instead.
        static string Cooled(Fighter f, string id)
        {
            var m = id != null ? GameData.Character(f).Move(id) : null;
            if (m == null || m.cooldown <= 0) return id;
            if (f.cooldown > 0 && m.cooldownElse != null) return Rel(id, m.cooldownElse);
            f.cooldown = m.cooldown;
            return id;
        }

        // Off the vehicle (Donny's four-wheeler): he hops up off it and it carries on alone as a projectile.
        static void JumpOff(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            var j = m.jumpOff;
            f.Consume(BI.Jump);
            if (j.proj != null) Projectiles.Spawn(w, f, def.MoveOwner(f.move), j.proj, j.x, j.y);
            f.grounded = false;
            f.groundId = -1;
            f.vy = j.vy;
            f.vx *= 0.3;
            f.jumpsUsed = Math.Max(f.jumpsUsed, 1);
            f.fastFalling = false;
            w.Emit("jump", f);
            f.EnterState(FState.AIR);
        }

        // The Lego man's gear changes his moves: a sword swing instead of a punch, the grappling hook for
        // his up special, the blaster for his down special, slower one-armed jabs while his arm is off.
        static bool GearTag(Fighter f, string tag)
        {
            switch (tag)
            {
                case "sword": return f.gearTier >= 1;
                case "grapple": return f.gearTier >= 2;
                case "bricks": return f.gearTier >= 3;
                case "build": return f.buildMode; // Jonesy in build mode
                case "blaster": return f.gearTier >= 4;
                case "onearm": return f.armOut;
                case "ninja": return f.ninjaTimer > 0; // Club Penguin with his black belt
                case "air": return !f.grounded;
                case "dry": return f.bombs <= 0; // Maverick with nothing left in his rack
                case "empty": return f.gas <= 0; // Morana with nothing left in her tank
                case "away": return f.anchorOut; // Scourge without his anchor
                case "recon": return f.recon; // Kaiser with his goggles down
                case "gauntlet:1": return f.gauntletR > 0 != f.gauntletL > 0; // Darwin with one gauntlet on
                case "gauntlet:2": return f.gauntletR > 0 && f.gauntletL > 0; // ...with both
            }
            if (tag.StartsWith("junk:")) // Jackpot with the umbrella (1), the bin lid (2) or the rubbish bag (3) in his hands; 0: it's worn out
            {
                int what = tag[5] - '0';
                return what == 0 ? f.junkHits <= 0 : f.junk == what && f.junkHits > 0 && (world == null || world.Armed(f, what));
            }
            if (tag.StartsWith("arm:")) return f.arm % 3 == tag[4] - '0'; // Morana's next arm
            if (tag.StartsWith("grip:")) return f.grabPartner >= 0 && f.grabMove == tag.Substring(5); // held by that move's grab (Darwin's Gravity Slam)
            if (tag.StartsWith("chest:")) return f.tgChest == tag.Substring(6); // Terraria Guy's chest weapon
            if (tag.StartsWith("out:")) // at least n of his shots of that id out (Terraria Guy's bananas: "out:tgBanana:3"; his glove: "out:tgGlove")
            {
                var sp = tag.Split(':');
                int need = sp.Length > 2 ? int.Parse(sp[2]) : 1, have = 0;
                if (world != null) foreach (var p in world.projectiles) if (!p.dead && p.owner == f.port && p.id.StartsWith(sp[1])) have++;
                return have >= need;
            }
            if (tag.StartsWith("element:")) // Club Penguin's mallet with that Card-Jitsu element on it
            {
                var en = GameData.Character(f).enchant;
                return en != null && f.element > 0 && f.element <= en.cycle.Count && en.cycle[f.element - 1] == tag.Substring(8);
            }
            if (tag.StartsWith("charm:")) return f.charm != null && f.charm == tag.Substring(6); // the Knight's charm (Sharp Shadow)
            if (tag.StartsWith("endo:")) // a costume piece come off (Iron Man's armour: "endo:gauntlets" once his gauntlets have broken)
            {
                var en = GameData.Character(f).endo;
                int i = en != null ? en.parts.IndexOf(tag.Substring(5)) : -1;
                return i >= 0 && f.endoStage > i;
            }
            return false;
        }

        public static string Gear(Fighter f, string id)
        {
            if (id == null) return id;
            var def = GameData.Character(f);
            if (!def.gearMoves.TryGetValue(id, out var list)) return id;
            foreach (var (tags, mv) in list)
            {
                bool all = true;
                foreach (var t in tags) if (!GearTag(f, t)) { all = false; break; }
                if (all && def.Move(mv) != null) return mv;
            }
            return id;
        }

        static string ChooseSmash(Fighter f, int dx, int dy)
        {
            if (dy > 0) return "usmash";
            if (dy < 0) return "dsmash";
            if (dx != 0) f.facing = dx;
            return "fsmash";
        }

        static string ChooseTilt(Fighter f)
        {
            string d = f.StickDir(Lx(f), Ly(f));
            if (d == "up") return "utilt";
            if (d == "down") return "dtilt";
            if (d == "forward") return "ftilt";
            if (d == "back")
            {
                if (HasBackTilt(f)) return "btilt"; // a back tilt of his own (Beast Boy's horse kick): he stays facing the way he was
                f.facing = -f.facing;
                return "ftilt";
            }
            return "jab1";
        }

        static bool HasBackTilt(Fighter f) => GameData.Character(f).Move(Gear(f, "btilt")) != null;

        // A tilt for a right-stick flick (dx, dy: -1 / 0 / 1); back turns him around first.
        static string ChooseTiltDir(Fighter f, int dx, int dy)
        {
            if (dy > 0) return "utilt";
            if (dy < 0) return "dtilt";
            if (dx != 0 && dx == -f.facing && HasBackTilt(f)) return "btilt";
            if (dx != 0) f.facing = dx;
            return "ftilt";
        }

        static string ChooseAerial(Fighter f, double x, double y)
        {
            string d = f.StickDir(x, y);
            if (d == "up") return "uair";
            if (d == "down") return "dair";
            if (d == "forward") return "fair";
            if (d == "back") return "bair";
            return "nair";
        }

        static bool DoSpecial(SimWorld w, Fighter f, CharacterDef def)
        {
            double x = Lx(f), y = Ly(f);
            string id = "nspecial";
            if (y >= Mech.STICK_TILT && Math.Abs(y) >= Math.Abs(x)) id = "uspecial";
            else if (y <= -Mech.STICK_TILT && Math.Abs(y) >= Math.Abs(x)) id = "dspecial";
            else if (Math.Abs(x) >= Mech.STICK_TILT) id = "sspecial";
            bool side = id == "sspecial", up = id == "uspecial", reversible = side || id == "nspecial";
            // the Knight's Focus: special with the shield held, on the ground (not up: that's still his up special out of shield)
            if (def.focus != null && f.grounded && f.Held(Btn.Shield) && y < Mech.STICK_TILT && def.Move(def.focus) != null) id = def.focus;
            id = Gear(f, id);
            id = SimWorld.GauntletMove(f, def, id); // Darwin: the right gauntlet's build, the left's, his boots', then the boots themselves
            id = SimWorld.WardMove(f, def, id); // ...his banana shield, or a shrug while he hasn't got one
            id = SimWorld.OverchargeMove(w, f, def, id); // Koko: mid-combo, the shockwave tap instead of the reload
            id = w.SwapMove(f, def, id); // ...now the Swap Blast
            if (id == null) return false;
            var m = def.Move(id);
            if (m == null) return false;
            // in the air it's another move (Ralph shoves his kart off instead of running behind it)
            if (!f.grounded && m.airMove != null && def.Move(Rel(id, m.airMove)) != null) { id = Rel(id, m.airMove); m = def.Move(id); }
            if (m.lockItem != null && w.ItemLoose(f.port, m.lockItem)) return false; // his kart's still out there
            // The crewmate's copy: the last ability that hit him, done his way (nothing kept: nothing happens). A
            // kept throw needs someone to throw: his copy grab catches them first, then it's that throw.
            bool copy = m.mimic;
            if (copy)
            {
                var cm = def.Move(f.copied);
                if (cm == null) return false;
                id = cm.kind == "throw" ? m.mimicGrab : f.copied;
                m = def.Move(id);
                if (m == null) return false;
            }
            // The Lego man: crafting does nothing until he has the studs for his next piece of gear,
            // and he can't throw his arm while it's already off.
            if (m.craft > 0 && (def.studs == null || f.gearTier >= def.studs.tiers.Length || f.studs < def.studs.tiers[f.gearTier])) return false;
            // and each brick costs him studs: short of them, his brick special does nothing
            if (def.studs != null && f.studs < def.studs.brickCost && m.events.Exists(e => e.t == "blockAuto")) return false;
            if (m.hideBone != null && f.armOut) return false;
            if (m.hatThrow && f.hatOut && def.kroakus != null) return w.RecallBlade(f, def);
            if (m.hatThrow && f.hatOut) return false; // (Pops: his hat's off his head)
            if (m.oneOut != null)
            {
                var out1 = w.projectiles.FindAll(p => p.owner == f.port && p.id == m.oneOut && !p.dead);
                if (out1.Count >= m.maxOut) // the hat's still out (or both snowballs): nothing, but the press shows where it is
                {
                    foreach (var p in out1) w.events.Add(new SimEvent { type = "oneOutPing", port = f.port, x = p.x, y = p.y, id = p.id });
                    return false;
                }
            }
            if (m.groundOnly && !f.grounded) return false;
            if (m.needsBattery && SimWorld.Flat(f, def)) return false; // Baymax's armour needs some battery left
            if (m.weights && (f.weightsOff > 0 || f.weightsCD > 0)) return false; // Lee's weights are already off (or just went back on)
            if (def.sneakers != null && (f.sneakers > 0 || f.sneakersCD > 0) && m.events.Exists(e => e.t == "sneakers")) return false; // Jake's are on (or cooling down)
            // Freddy's box: while it's out, the special presses its button instead (it opens right away)
            if (m.detonate != null)
            {
                var placed = w.projectiles.Find(p => p.owner == f.port && !p.dead && (p.id == m.detonate || p.id == m.detonate2));
                if (placed != null)
                {
                    Projectiles.Detonate(w, placed);
                    string dm = Rel(id, m.detonateMove);
                    if (dm != null && def.Move(dm) != null) f.EnterState(FState.SPECIAL, dm);
                    return true;
                }
            }
            // A special can cycle through moves by the held item (Sassy's joint: inhale ->
            // blow smoke -> throw), or hand off to a follow-up while an item is held.
            if (m.swaps != null && f.item != null && m.swaps.TryGetValue(f.item, out var swapped) && def.Move(Rel(id, swapped)) != null)
            {
                id = Rel(id, swapped);
                m = def.Move(id);
            }
            else if (m.swapIfItem != null && f.item == m.swapIfItem && def.Move(Rel(id, m.swapTo)) != null)
            {
                id = Rel(id, m.swapTo);
                m = def.Move(id);
            }
            // Mr. Monopoly holding a token: the special throws it instead of picking another
            if (m.tokenCycle >= 0 && def.tokens != null && f.tokenHeld && def.tokens.deploy != null && def.Move(Rel(id, def.tokens.deploy)) != null)
            {
                id = Rel(id, def.tokens.deploy);
                m = def.Move(id);
            }
            // his Chance cards: one only once he's hit someone since the last (otherwise an empty-handed shrug)
            if (m.chance && def.chance != null && def.chance.cards.Count > 0)
            {
                if (!f.chanceReady)
                {
                    if (def.chance.empty == null || def.Move(Rel(id, def.chance.empty)) == null) return false;
                    id = Rel(id, def.chance.empty);
                    m = def.Move(id);
                    f.chanceCard = -1;
                }
                else
                {
                    f.chanceReady = false;
                    double total = 0;
                    foreach (var cd in def.chance.cards) total += cd.weight;
                    double roll = w.rng.Next() * total;
                    int pick = def.chance.cards.Count - 1;
                    for (int i = 0; i < def.chance.cards.Count; i++)
                    {
                        roll -= def.chance.cards[i].weight;
                        if (roll < 0) { pick = i; break; }
                    }
                    f.chanceCard = pick;
                }
            }
            // a special with a cooldown (the Knight's Shade Cloak): its stand-in (the plain dash) until it's ready again
            int cooldown = 0;
            if (m.cooldown > 0)
            {
                if (f.cooldown > 0)
                {
                    if (m.cooldownElse == null || def.Move(Rel(id, m.cooldownElse)) == null) return false;
                    id = Rel(id, m.cooldownElse);
                    m = def.Move(id);
                }
                else cooldown = m.cooldown;
            }
            // a spell short of SOUL (the Knight's): its stand-in, or nothing
            if (m.soulCost > 0)
            {
                string sid = Souled(f, id);
                if (sid == null) return false;
                if (sid != id) { id = sid; m = def.Move(id); }
            }
            if (!f.grounded && m.oncePerAir && f.usedAir.Contains(id)) return false;
            // a move with a few uses (Brotato's turret): none left until they come back, and only one of its kind out at a time
            if (m.uses != null)
            {
                if (f.usesLeft < 0) f.usesLeft = m.uses.max;
                if (f.usesLeft <= 0 || f.usesWait > 0) return false; // (or his last one was just broken: Fighter.usesWait)
                if (m.uses.one != null && w.projectiles.Exists(p => !p.dead && p.owner == f.port && p.id == m.uses.one)) return false;
                if (--f.usesLeft == 0) f.usesRefill = m.uses.refill;
            }
            if (cooldown > 0) f.cooldown = cooldown;
            if (m.drinkFrom >= 0 && def.jug != null && f.jug <= 0) return false; // Jonesy's chug jug is empty until he loses a stock
            // Po's bowl: a dumpling a throw; empty, the bowl goes too, then nothing until a KO refills it.
            if (def.dumplings != null && id == def.dumplings.move)
            {
                if (f.dumplingsLeft < 0) return false;
                if (f.dumplingsLeft == 0 && def.Move(def.dumplings.bowl) != null) { id = def.dumplings.bowl; m = def.Move(id); }
                f.dumplingsLeft--;
            }
            // Buzz's jetpack: rocket moves burn fuel; without enough they fizzle (jetOut) or don't come out.
            if (m.jetCost > 0 && def.jet != null)
            {
                if (f.jet < m.jetCost)
                {
                    if (m.jetOut == null || def.Move(Rel(id, m.jetOut)) == null) return false;
                    id = Rel(id, m.jetOut);
                    m = def.Move(id);
                }
                else
                {
                    f.jet -= m.jetCost;
                    f.jetIdle = 0;
                }
            }
            // a side special always goes the way the stick points (from facing the other way too)
            if ((m.turn || copy || side) && Math.Abs(x) > 0.3 && SimMath.Sign(x) != f.facing) f.facing = SimMath.Sign(x);
            if (!f.grounded && m.oncePerAir) f.usedAir.Add(id);
            // Po: every special takes some of his energy
            if (def.stamina != null) f.stamina = Math.Max(0, f.stamina - (m.stamina >= 0 ? m.stamina : def.stamina.cost));
            // Jack's flintlock: one shot a stock; out of them it just clicks (the empty move: reload it by holding that)
            if (def.pistol != null && id == def.pistol.move)
            {
                if (f.bullets > 0) f.bullets--;
                else if (def.pistol.empty != null && def.Move(def.pistol.empty) != null) id = def.pistol.empty;
                else return false;
            }
            f.EnterState(FState.SPECIAL, id);
            f.reversible = reversible;
            // an up special stops a fall dead: whatever it does next starts from no downward speed
            if (up && !f.grounded && f.vy < 0)
            {
                f.vy = 0;
                f.fastFalling = false;
            }
            return true;
        }

        // A tractor beam (MoveDef.beam): opponents whose bodies are in its column are caught, out of their own control and
        // rising with him (Physics), for as long as it shines on them (refreshed every frame; a couple of frames after, they fall).
        // A move that travels the way its morph's clip does (the gorilla's roll: Donkey Kong's dash attack): each frame he's
        // moved forward as far as the clip's root went over that 60th of a second (its curve, scaled to dist), so the body
        // keeps pace with the clip and planted feet stay planted. Off an edge it carries on through the air the same way.
        // Bill edge-on (MoveDef.shotProof): other people's projectiles pass through him.
        public static bool ShotProof(Fighter f)
        {
            if (f.state != FState.SPECIAL && f.state != FState.ATTACK && f.state != FState.AIR_ATTACK) return false;
            var m = MoveOf(f);
            return m?.shotProof != null && InWindow(f.stateFrame, m.shotProof);
        }

        public static double TravelAt(MoveDef m, double frame)
        {
            var t = m.travel;
            if (t == null || t.curve.Length == 0) return 0;
            double s;
            if (t.morph < 0) s = frame; // the move's own clip, played from its first frame (Jack's dash attack: Roy's)
            else
            {
                if (m.morphs == null || t.morph >= m.morphs.Count) return 0;
                var win = m.morphs[t.morph];
                s = win.at * 60 + (frame - win.from) * win.speed;
            }
            if (s <= 0) return 0;
            int i = (int)Math.Floor(s);
            if (i >= t.curve.Length - 1) return t.curve[t.curve.Length - 1] * t.dist;
            return (t.curve[i] + (t.curve[i + 1] - t.curve[i]) * (s - i)) * t.dist;
        }

        static void Travel(Fighter f, MoveDef m)
        {
            if (m.travel == null) return;
            f.vx = (TravelAt(m, f.stateFrame) - TravelAt(m, f.stateFrame - 1)) * f.facing;
        }

        static void Tractor(SimWorld w, Fighter f, MoveDef m)
        {
            var b = m.beam;
            if (b == null || f.stateFrame < b.from || f.stateFrame > b.to) return;
            foreach (var v in w.fighters)
            {
                if (v == f || !v.IsActive || v.team == f.team || Combat.IsIntangible(v)) continue;
                switch (v.state)
                {
                    case FState.GRAB: case FState.GRAB_HOLD: case FState.PUMMEL: case FState.THROW: case FState.GRABBED: case FState.THROWN:
                    case FState.LEDGE_CATCH: case FState.LEDGE_HANG: case FState.LEDGE_GETUP: case FState.LEDGE_ROLL: case FState.LEDGE_JUMP:
                    case FState.FROZEN: case FState.CHUTE: case FState.BURIED:
                        continue;
                }
                var vd = GameData.Character(v);
                if (Math.Abs(v.x - f.x) > b.w + vd.ecbW * 0.5 || v.y + vd.height < f.y - 6 || v.y > f.y + b.h) continue;
                if (v.beamed <= 0) w.events.Add(new SimEvent { type = "beamed", port = v.port, attacker = f.port, x = v.x, y = v.y + vd.height * 0.5 });
                v.beamed = 2;
                v.beamVy = b.vy;
                v.beamX = f.x;
                if (v.state != FState.HITSTUN)
                {
                    v.EnterStateDeferred(FState.HITSTUN);
                    v.tumble = false;
                }
                v.hitstun = Math.Max(v.hitstun, 4);
                v.charging = false;
                if (v.grounded) { v.grounded = false; v.groundId = -1; }
            }
        }

        // B-reverse: a neutral or side special turns round if the stick is pushed back the other way in its first
        // REVERSE_FRAMES frames, as long as nothing has come out of it yet (no hitbox, no shot); in the air his drift turns too.
        const int REVERSE_FRAMES = 4;
        static void Reverse(Fighter f, MoveDef m)
        {
            if (!f.reversible) return;
            if (f.stateFrame > REVERSE_FRAMES) { f.reversible = false; return; }
            double x = Lx(f);
            if (Math.Abs(x) < Mech.STICK_TILT || SimMath.Sign(x) == f.facing) return;
            foreach (var hb in m.hitboxes) if (hb.start <= f.stateFrame) { f.reversible = false; return; }
            foreach (var e in m.events) if (e.t == "proj" && e.f < f.stateFrame) { f.reversible = false; return; } // (a shot already out)
            f.facing = SimMath.Sign(x);
            if (!f.grounded) f.vx = -f.vx;
            f.reversible = false;
        }

        // ctx: idle | walk | dash | run | crouch | skid | turn
        static bool TryGroundActions(SimWorld w, Fighter f, CharacterDef def, string ctx)
        {
            if (w.CarryActions(f) || w.TakeStageItem(f)) return true; // (StageItems.cs)
            if (f.heldItem >= 0 && f.Consume(BI.Attack)) { w.ThrowItem(f); return true; } // carrying the Lego arm: throw it
            bool running = ctx == "dash" || ctx == "run";
            bool attacksOnly = ctx == "dodge"; // end of a spot dodge: ground attacks and specials only
            // the d-pad's taunts: up / side / down, if he has that one (nothing happens if he doesn't)
            int tp = f.input.buttons & ~f.prevInput.buttons;
            if (!attacksOnly && (tp & (Btn.Taunt | Btn.TauntSide | Btn.TauntDown | Btn.TauntLeft)) != 0)
            {
                // (d-pad left: the left taunt, else the side one)
                string t = (tp & Btn.Taunt) != 0 ? "tauntUp" : (tp & Btn.TauntSide) != 0 ? "tauntSide"
                         : (tp & Btn.TauntLeft) != 0 ? (def.Move("tauntLeft") != null ? "tauntLeft" : "tauntSide") : "tauntDown";
                if (def.Move(t) != null) { f.EnterState(FState.ATTACK, t); return true; }
            }
            bool both = f.buf[BI.Attack] <= 1 && f.buf[BI.Special] <= 1 && f.buf[BI.Attack] == f.buf[BI.Special];
            if (both)
            {
                f.Consume(BI.Attack);
                f.Consume(BI.Special);
                int dx = Math.Abs(Lx(f)) >= Mech.STICK_TILT ? SimMath.Sign(Lx(f)) : 0;
                int dy = Math.Abs(Ly(f)) >= Mech.STICK_TILT && Math.Abs(Ly(f)) >= Math.Abs(Lx(f)) ? SimMath.Sign(Ly(f)) : 0;
                StartGroundAttack(f, ChooseSmash(f, dx, dy));
                return true;
            }
            if (f.Consume(BI.Special))
            {
                if (DoSpecial(w, f, def)) return true;
            }
            if (f.cAge <= Mech.BUFFER_FRAMES)
            {
                f.cAge = Fighter.NEVER;
                // set to tilts (like Smash's "Right Stick: Tilt Attack"): a flick does that way's tilt, uncharged
                // (running, it's the dash attack, as a tilt input there would be)
                if (f.cStickTilt)
                {
                    StartGroundAttack(f, running ? "dashAttack" : ChooseTiltDir(f, f.cDirX, f.cDirY));
                    return true;
                }
                StartGroundAttack(f, ChooseSmash(f, f.cDirX, f.cDirY));
                f.cSmash = true; // hold the stick to charge it
                return true;
            }
            bool shieldAttack = f.Held(Btn.Shield) && f.Buffered(BI.Attack);
            if (!attacksOnly && !def.noGrab && (f.Consume(BI.Grab) || (shieldAttack && f.Consume(BI.Attack))))
            {
                string id = "grab";
                if (running) id = "dashGrab";
                if (ctx == "turn") id = "pivotGrab";
                f.EnterState(FState.GRAB, Gear(f, id));
                return true;
            }
            if (!attacksOnly && f.Buffered(BI.Jump))
            {
                bool macro = f.buf[BI.Attack] <= 1 && Math.Abs(f.buf[BI.Attack] - f.buf[BI.Jump]) <= 1;
                f.Consume(BI.Jump);
                StartJumpSquat(f, macro);
                return true;
            }
            if (f.Consume(BI.Attack))
            {
                int sx = f.bufSmashX[BI.Attack];
                int sy = f.bufSmashY[BI.Attack];
                if (sy != 0 && !(running && sy < 0)) StartGroundAttack(f, ChooseSmash(f, 0, sy));
                else if (running) StartGroundAttack(f, "dashAttack");
                else if (sx != 0) StartGroundAttack(f, ChooseSmash(f, sx, 0));
                else if (ctx == "crouch") StartGroundAttack(f, "dtilt");
                else StartGroundAttack(f, ChooseTilt(f));
                return true;
            }
            if (!attacksOnly && f.Held(Btn.Shield))
            {
                int sx = SmashX(f, 2);
                int sy = SmashY(f, 2);
                if (sy < 0 && OnPlatform(w, f))
                {
                    DropThroughPlatform(w, f);
                    return true;
                }
                if (sx != 0)
                {
                    StartRoll(f, sx);
                    return true;
                }
                if (sy < 0)
                {
                    StartSpotDodge(f);
                    return true;
                }
                f.EnterState(FState.SHIELD);
                return true;
            }
            return false;
        }

        static void StartRoll(Fighter f, int dir)
        {
            f.EnterState(FState.ROLL);
            f.subState = dir;
            AddDodgeStale(f);
        }

        static void StartSpotDodge(Fighter f)
        {
            f.EnterState(FState.SPOT_DODGE);
            AddDodgeStale(f);
        }

        static bool TryAirActions(SimWorld w, Fighter f, CharacterDef def, bool allowDodge = true, bool allowAttack = true, bool allowJump = true)
        {
            if (allowAttack && (w.CarryActions(f) || w.TakeStageItem(f))) return true;
            if (allowAttack && f.heldItem >= 0 && f.Consume(BI.Attack)) { w.ThrowItem(f); return true; } // carrying the Lego arm: throw it
            if (allowAttack && f.Consume(BI.Special))
            {
                if (DoSpecial(w, f, def)) return true;
            }
            if (allowAttack && f.cAge <= Mech.BUFFER_FRAMES)
            {
                f.cAge = Fighter.NEVER;
                f.EnterState(FState.AIR_ATTACK, WithItem(f, Cooled(f, Gear(f, ChooseAerial(f, f.cDirX, f.cDirY))))); // (Big Lez's Coke: Norton on cooldown)
                return true;
            }
            if (allowAttack && (f.Consume(BI.Attack) || f.Consume(BI.Grab)))
            {
                string aerial = ChooseAerial(f, Lx(f), Ly(f));
                // The down press that picked a down air isn't also a fast fall: otherwise the
                // fighter drops so fast the stomp lands before it comes out. A fresh flick
                // during the move still fast-falls (CheckFastFall).
                if (aerial == "dair" && f.downCrossAge <= Mech.BUFFER_FRAMES)
                {
                    f.fastFalling = false;
                    f.vy = Math.Max(f.vy, -def.maxFall);
                    f.downCrossAge = Fighter.NEVER;
                }
                f.EnterState(FState.AIR_ATTACK, WithItem(f, Cooled(f, Gear(f, aerial))));
                return true;
            }
            if (allowJump && f.Buffered(BI.Jump) && f.jumpsUsed < 1 + def.doubleJumps)
            {
                f.Consume(BI.Jump);
                DoubleJump(w, f, def);
                return true;
            }
            if (allowDodge && !f.airdodgeUsed && f.Consume(BI.Shield))
            {
                f.EnterState(FState.AIR_DODGE);
                return true;
            }
            return false;
        }

        // Aang's earth spikes: the pair for this event, e.x either side of him, each only where there's floor under it: the
        // same floor he's standing on (not off its end over the drop, not up on a platform or another floor), and never
        // in the air (the move's own frames do nothing there). All the spikes of one activation share a hit group: a
        // fighter is hit by one of them at most.
        static void Spikes(SimWorld w, Fighter f, CharacterDef def, MoveEvent e)
        {
            if (!f.grounded) return;
            var stage = w.Stage;
            Surface on = null;
            foreach (var su in stage.surfaces)
                if (f.x >= su.x1 - 0.5 && f.x <= su.x2 + 0.5 && Math.Abs(su.YAt(f.x) - f.y) < 1.5) { on = su; break; }
            if (on == null) return;
            var owner = def.MoveOwner(f.move);
            var pd = owner.projectiles.TryGetValue(e.id, out var d) ? d : null;
            if (pd == null) return;
            double half = (e.w > 0 ? e.w : pd.r) * 0.5;
            foreach (int side in new[] { 1, -1 })
            {
                double x = f.x + side * (e.x ?? 20);
                if (x - half < on.x1 || x + half > on.x2) continue; // off the end of his floor: nothing there to rise out of
                double y = on.YAt(x);
                int before = w.projectiles.Count, group = f.port * 100000 + f.moveInstance + 1;
                Projectiles.SpawnAt(w, f.port, owner.id, e.id, x, y + (e.y ?? pd.r), side);
                for (int i = before; i < w.projectiles.Count; i++)
                {
                    var sp = w.projectiles[i];
                    sp.group = group;
                    foreach (var q in w.projectiles) // (whoever an earlier spike of this burst hit, this one doesn't)
                        if (q.group == group && q != sp) foreach (var hp in q.hitPorts) if (!sp.hitPorts.Contains(hp)) sp.hitPorts.Add(hp);
                }
                w.events.Add(new SimEvent { type = "spikeRise", port = f.port, x = x, y = y, r = e.v, id = e.id });
            }
        }

        // Aang's Water Parry (MoveDef.parry): while its window is open, opponents' flying projectiles and thrown items that
        // come within reach of his middle are caught in the water ring (Projectiles.Step carries them round him and lets
        // them go); with a blob (Aang's), only ones that touch the blob of water he sweeps round him, so it's timed.
        // An activation that starts while it's still cooling down catches nothing (the water just splashes).
        static bool Parry(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            var pr = m.parry;
            int key = f.port * 100000 + f.moveInstance;
            if (f.stateFrame == pr.from)
            {
                bool live = f.parryCD <= 0;
                if (live) f.parryCD = pr.cooldown;
                f.parryLive = live ? key : -1;
                w.events.Add(new SimEvent { type = live ? "parryOn" : "parryFizzle", port = f.port, x = f.x, y = f.y + def.height * 0.5, r = pr.r });
            }
            int held = 0;
            foreach (var p in w.projectiles) if (!p.dead && p.heldBy == f.port) held++;
            // the water blob: along its path round him until it has something in it (then Projectiles.Held swirls it round)
            if (pr.blobF != null && held == 0)
            {
                bool was = f.parryBlob;
                f.parryBlob = pr.BlobAt(f.stateFrame, out double bx, out double by, out double br);
                if (f.parryBlob) { f.parryBlobX = f.x + bx * f.facing; f.parryBlobY = f.y + by; f.parryBlobR = br; }
                if (f.parryBlob && !was) w.events.Add(new SimEvent { type = "waterBlob", port = f.port, x = f.parryBlobX, y = f.parryBlobY, r = pr.blobR });
            }
            // nothing caught by the end of the window: the water splashes out of his hands and the move's cut short
            if (pr.miss != null && f.stateFrame == pr.to + 1 && held == 0 && def.Move(pr.miss) != null)
            {
                w.events.Add(new SimEvent { type = "parryMiss", port = f.port, x = f.parryBlob ? f.parryBlobX : f.x, y = f.parryBlob ? f.parryBlobY : f.y + def.height * 0.5 });
                f.parryBlob = false;
                f.parryLive = -1;
                f.EnterState(f.state, pr.miss);
                return true;
            }
            if (f.parryLive != key || f.stateFrame < pr.from || f.stateFrame > pr.to) return false;
            double cx = f.x, cy = f.y + def.height * 0.5;
            if (pr.blobF != null) { if (!f.parryBlob) return false; cx = f.parryBlobX; cy = f.parryBlobY; } // (only what touches the blob)
            double reach = pr.blobF != null ? f.parryBlobR : pr.r;
            foreach (var p in w.projectiles)
            {
                if (held >= pr.max) break;
                if (p.dead || p.heldBy >= 0 || p.heldKey == key || p.owner == f.port || p.owner < 0) continue; // (no stage hazards)
                if (p.owner >= 0 && p.owner < w.fighters.Count && w.fighters[p.owner].team == f.team) continue; // (a teammate's)
                var pd = GameData.Character(p).projectiles[p.id];
                if (!pd.Reflectable) continue;
                if (SimMath.Hypot(p.x - cx, p.y - cy) > reach + pd.r) continue;
                p.heldBy = f.port;
                p.heldAge = 0;
                p.heldKey = key;
                p.thrower = p.owner;
                p.inVx = p.vx;
                p.inVy = p.vy;
                p.heldAngle = SimMath.Atan2(p.y - (f.y + def.height * 0.5), p.x - f.x);
                p.vx = p.vy = 0;
                held++;
                w.events.Add(new SimEvent { type = "parryCatch", port = f.port, x = p.x, y = p.y, id = p.id });
            }
            return false;
        }

        static void DoubleJump(SimWorld w, Fighter f, CharacterDef def)
        {
            bool wasGroundJump = f.jumpsUsed == 0;
            f.jumpsUsed++;
            f.vy = (wasGroundJump ? def.fullHop : def.doubleJump) * JumpMult(f, def);
            f.vx = Lx(f) * def.airSpeed;
            f.djumpBack = !wasGroundJump && f.vx * f.facing < -0.15; // jumping back the way they came: they flip backward
            f.kby = Math.Max(f.kby, 0) * 0.5;
            f.fastFalling = false;
            f.shortHopAerial = false;
            f.EnterState(FState.AIR);
            w.Emit("djump", f);
        }

        // Jumps are higher in Jake's Super Sneakers.
        static double JumpMult(Fighter f, CharacterDef def) => def.sneakers != null && f.sneakers > 0 ? def.sneakers.jump : 1;

        // Jake's spray can moves on to its next colour.
        static void NextPaint(SimWorld w, Fighter f, CharacterDef def)
        {
            if (def.paint == null || def.paint.colors.Count == 0) return;
            f.paint = (f.paint + 1) % def.paint.colors.Count;
            w.events.Add(new SimEvent { type = "paint", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = f.paint });
        }

        static void CheckFastFall(Fighter f)
        {
            if (!f.fastFalling && f.downCrossAge == 0 && f.vy <= Mech.FASTFALL_MIN_VY && f.kby <= 0.0001) f.fastFalling = true;
        }

        static void RunMoveEvents(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            if (m.parry != null && Parry(w, f, def, m)) return; // (missed: the move's cut short)
            if (m.reflect != null) Reflect(w, f, def, m.reflect);        // Luxo Jr.'s Reflector Flash (Luxo.cs)
            if (m.aimFrom >= 0 && f.stateFrame >= m.aimFrom && f.stateFrame <= m.aimTo && f.stateFrame % 3 == 0) AimGlow(w, f, def, m);
            // a counter move's first frame: the counter's flash shows the moment it's pressed (the counter itself opens on
            // its window's frames and strikes back if a blow lands in them: Combat.TriggerCounter)
            if (m.counter != null && f.stateFrame == 1) w.events.Add(new SimEvent { type = "counterReady", port = f.port, x = f.x, y = f.y });
            foreach (var e in m.events)
            {
                if (e.f != f.stateFrame) continue;
                if (e.ifNoTether && f.tetherLedge >= 0) continue; // the move's grappling hook caught a ledge instead (Buzz's gadget hook, Tony's booster)
                if (e.chargeMin > 0 || e.chargeUnder > 0) // only on part of a charge (Cuphead's down smash: one tail of fire or two)
                {
                    double cf = m.ChargeFraction(f.chargeFrames);
                    if (cf < e.chargeMin || (e.chargeUnder > 0 && cf >= e.chargeUnder)) continue;
                }
                switch (e.t)
                {
                    case "vel":
                    {
                        // charge: a charged move goes faster the longer it was held (Big Lez's shoulder check)
                        double k = e.charge != 0 ? 1 + e.charge * (m.EffCharge(f.chargeFrames) / 60.0) : 1;
                        if (e.x.HasValue) f.vx = e.x.Value * f.facing * k;
                        if (e.y.HasValue) { f.vy = e.y.Value * k; f.fastFalling = false; } // (a set speed up or down: not a fast fall any more)
                        break;
                    }
                    case "hopOver":
                    {
                        // a jump that clears the held victim: rises to their height + v (Perry's down throw)
                        var held = Partner(w, f);
                        double top = (held != null ? GameData.Character(held).height : def.height) + e.v;
                        f.vy = Math.Sqrt(2 * def.gravity * f.gravityMult * top);
                        break;
                    }
                    case "crystal": w.SpendCrystal(f, def, m); break; // Cairn pays for this move now (Cairn.cs)
                    case "boost": w.Boost(f, m, e); break;            // ...up, as high as that buys
                    case "plating": w.PlateUp(f, def); break;
                    case "bomb": w.DropBomb(f, def, e); break;        // Maverick lets one go (Maverick.cs)
                    case "resin": w.ThrowResin(f, def, e); break;     // Morana's glob (Morana.cs)
                    case "poison": w.Inject(f, e); break;             // ...what the needle leaves in whoever she holds
                    case "sink": w.Sink(f, e); break;                 // ...and letting them go down
                    case "nuke": w.Nuke(f, def, e.id); break;         // ...and the big one, for whoever stands near
                    case "dice": w.RollDice(f, def, e); break;       // Jackpot's (Jackpot.cs)
                    case "deal": w.DealCard(f, def, e); break;
                    case "junk": w.TakeJunk(f, def); break;
                    case "phantom": w.Phantom(f, e); break;           // Kurenai's (Kurenai.cs)
                    case "phantomDash": w.PhantomDash(f, def); break;
                    case "foxStep": w.FoxStep(f, def, e.x ?? 0); break;
                    case "clones": w.SendClones(f, def); break;
                    case "spirit": w.LightSpirit(f, def); break;
                    case "moon": w.MoonShot(f, def, e); break;
                    case "ward": w.TossWard(f, def, e); break;
                    case "ghost": w.CallGhost(f, def); break;
                    case "puddle": // Finn's water on the floor, v to each side of x ahead, for dur frames
                        w.FinnPuddle(f, def, e.x ?? 0, e.v, e.dur);
                        break;
                    case "velMul":
                        if (e.x.HasValue) f.vx *= e.x.Value;
                        if (e.y.HasValue) f.vy *= e.y.Value;
                        break;
                    case "gravity":
                        f.gravityMult = e.v;
                        break;
                    case "fallCap":
                        f.fallCapMult = e.v;
                        if (f.vy < -def.maxFall * e.v) f.vy = -def.maxFall * e.v;
                        break;
                    case "barrier": // Buzz's gadget shield: absorbs hits (up to v damage) for dur frames
                        f.barrier = e.dur;
                        f.barrierHP = e.v;
                        w.events.Add(new SimEvent { type = "barrierOn", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                        break;
                    case "aimProj": // an aimed shot: the projectile along the stick (AimReflect.cs)
                        AimProj(w, f, def, e);
                        break;
                    case "proj":
                    {
                        if (e.ifAhead > 0 && !OpponentAhead(w, f, e.ifAhead)) break; // nobody there to shoot at
                        double ox = e.x ?? 0, oy = e.y ?? 0;
                        if (e.rx != 0) ox += (w.rng.Next() * 2 - 1) * e.rx; // random spot (shadow clones)
                        if (e.ry != 0) oy += (w.rng.Next() * 2 - 1) * e.ry;
                        // one of several at random (the crewmate's down air); another fighter's move fires its own projectile
                        string pid = e.ids != null && e.ids.Count > 0 ? e.ids[Math.Min(e.ids.Count - 1, (int)(w.rng.Next() * e.ids.Count))] : e.id;
                        var owner = def.MoveOwner(f.move);
                        // WALL-E with enough trash picked up: the big cube instead, using the trash up
                        if (e.big != null && def.trash != null && f.trash >= def.trash.need) { pid = e.big; f.trash -= def.trash.need; }
                        if (def.rifle != null && f.move == def.rifle.move) // a round out of the rifle's magazine (none left: nothing)
                        {
                            if (f.rifleRounds <= 0) break;
                            f.rifleRounds--;
                        }
                        Projectiles.Spawn(w, f, owner, pid, ox, oy, e.flip);
                        if (e.onHeld && f.grabPartner >= 0 && w.projectiles.Count > 0) w.projectiles[w.projectiles.Count - 1].target = f.grabPartner;
                        break;
                    }
                    case "reloadRifle": // a fresh magazine in Master Chief's rifle
                        if (def.rifle != null) f.rifleRounds = def.rifle.shots;
                        w.events.Add(new SimEvent { type = "rifleReload", port = f.port, x = f.x, y = f.y + def.height * 0.6 }); // (its sound: the move's own)
                        break;
                    case "turnAround": // he turns round to face the other way (Beast Boy's horse riding off the other way with them)
                        f.facing = -f.facing;
                        break;
                    case "block": // build a block (Lego brick) in front / underfoot
                        w.SpawnBlock(f, e);
                        break;
                    case "spike": // a pair of projectile e.id out of the floor x either side of him (Aang's earth spikes), only on his own floor
                        Spikes(w, f, def, e);
                        break;
                    case "blockAttach": // build a brick onto an existing one
                        w.SpawnBlockAttached(f, e);
                        break;
                    case "buildMode": // Jonesy into (v 1) or out of (v 0) build mode: his build moves replace his combat ones
                        f.buildMode = e.v > 0;
                        w.events.Add(new SimEvent { type = f.buildMode ? "buildOn" : "buildOff", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                        break;
                    case "build": // a piece on the build grid where he is (Jonesy's wall, roof, ramp: e.id)
                        w.BuildPiece(f, def, e);
                        break;
                    case "trap": // projectile e.id stuck to a surface near him (Jonesy's traps and bounce pads; e.on says which)
                        w.PlaceTrap(f, def, e);
                        break;
                    case "blockAuto": // onto a brick in reach, else a new one (the Lego man's neutral special)
                        w.SpawnBlockAuto(f, e);
                        break;
                    case "loseArm": // the Lego man's arm leaves him (thrown): one-armed until he picks it up
                        if (def.studs != null) f.armOut = true; // (the crewmate's copy throws a hand that just comes back)
                        break;
                    case "fx": // a visual effect at the fighter (e.g. a portal opening); no gameplay effect. onHeld: at whoever he's
                        // holding instead (x, y from them; Jonesy's rocket landing on them)
                    {
                        double fdx = (e.x ?? 0) * f.facing, fdy = e.y ?? 0;
                        var held = e.onHeld ? Partner(w, f) : null;
                        if (held != null) { fdx += held.x - f.x; fdy += held.y - f.y; }
                        w.events.Add(new SimEvent { type = e.id, port = f.port, x = f.x, y = f.y, dx = fdx, dy = fdy, r = e.v });
                        break;
                    }
                    case "letGo": // Ralph lets go of his kart: it rolls on by itself as projectile e.id (v 1: only if it hit nobody), then e.to
                    {
                        if (e.v > 0 && f.hitVictims.Count > 0) break;
                        Projectiles.Spawn(w, f, def, e.id, e.x ?? 0, e.y ?? 0);
                        string next = Rel(f.move, e.to);
                        if (next != null && def.Move(next) != null)
                        {
                            f.EnterState(FState.SPECIAL, next, true);
                            return;
                        }
                        break;
                    }
                    case "weightsOff": // Rock Lee drops his ankle weights: faster for a while (CharacterDef.weights)
                        if (def.weights == null) break;
                        f.weightsOff = def.weights.frames;
                        w.events.Add(new SimEvent { type = "weightsOff", port = f.port, x = f.x, y = f.y });
                        break;
                    case "enchant": // Club Penguin's Card-Jitsu card: the mallet takes the next element (fire, water, snow, round again)
                        if (def.enchant == null || def.enchant.cycle.Count == 0) break;
                        f.element = 1 + f.enchantNext % def.enchant.cycle.Count;
                        f.enchantNext = (f.enchantNext + 1) % def.enchant.cycle.Count;
                        f.cardBelt = false; // (a new card: its first enchanted hit earns a belt)
                        w.events.Add(new SimEvent { type = "cjEnchant", port = f.port, x = f.x, y = f.y + def.height, level = f.element, id = def.enchant.cycle[f.element - 1] });
                        break;
                    case "itemAway": w.ThrowStageItem(f); break; // (StageItems.cs)
                    case "trash": // WALL-E: a bit of junk tossed out next to him
                        w.SpawnTrash(f, e.x ?? 0);
                        break;
                    case "accel": // pushed along (WALL-E's extinguisher recoil): vx += x (forward), no faster than v
                    {
                        double max = e.v > 0 ? e.v : 99;
                        f.vx = Math.Max(-max, Math.Min(max, f.vx + (e.x ?? 0) * f.facing));
                        break;
                    }
                    case "detonate": // set off his own projectile e.id now (Donny's mine): it hits as hard as the move was charged
                    {
                        var placed = w.projectiles.FindLast(p => p.owner == f.port && p.id == e.id && !p.dead);
                        if (placed == null) break;
                        placed.power = 1 + m.chargeDmg * (m.EffCharge(f.chargeFrames) / 60.0);
                        Projectiles.Detonate(w, placed);
                        break;
                    }
                    case "gloveBuff": // Donny smoked his joint down to his fingers: his next glove attack hits harder
                        f.gloveBuff = true;
                        w.events.Add(new SimEvent { type = "gloveBuff", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                        break;
                    case "faceVel": // turn to face the way we're moving (after a steered teleport)
                        if (Math.Abs(f.vx) > 0.3) f.facing = SimMath.Sign(f.vx);
                        break;
                    case "high": // Donny rips the bong: fills the high meter; full = peak high for a while
                        if (def.high == null || f.peakTimer > 0 || f.crashPending) break;
                        f.high = Math.Min(100, f.high + e.v);
                        f.sinceRip = 0;
                        w.events.Add(new SimEvent { type = "high", port = f.port, x = f.x, y = f.y, level = f.high });
                        if (f.high >= 100)
                        {
                            f.peakTimer = def.high.peakFrames;
                            w.Emit("peak", f);
                        }
                        break;
                    case "selfDmg": // hurts himself (Freddy's shock)
                        f.percent = Math.Min(999, f.percent + e.v);
                        f.stats.damageTaken += e.v;
                        w.CheckEndo(f);
                        break;
                    case "armorUp": // Baymax's armour: the next v hits (1) are taken without a flinch (Combat.ApplyDamage)
                        f.armorHits = Math.Max(f.armorHits, e.v > 0 ? (int)e.v : 1);
                        w.events.Add(new SimEvent { type = "armorUp", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                        break;
                    case "lift": // a push upward (Baymax's foot jets): rising at least v, never slowed down by it
                        f.vy = Math.Max(f.vy, e.v);
                        f.fastFalling = false;
                        break;
                    case "overcharge": // Koko's reload: his next shots overcharged
                        w.Overcharge(f, def);
                        break;
                    case "brainstorm": // Darwin's super 1 (Genius.cs)
                        w.Brainstorm(f, def, e.x ?? 0, e.y ?? 0);
                        break;
                    case "mindMark": // ...and his super 2
                        w.MindMark(f, def);
                        break;
                    case "mindSlam":
                        w.MindSlam(f, def);
                        break;
                    case "gauntlet": // Darwin's gauntlet goes on (the move's own hand: MoveDef.gauntlet)
                        w.PutOnGauntlet(f, def, Actions.MoveOf(f)?.gauntlet);
                        break;
                    case "sneakers": // Jake laces up his Super Sneakers: quicker on his feet, higher jumps, harder kicks for a while
                        if (def.sneakers == null) break;
                        f.sneakers = def.sneakers.frames;
                        w.events.Add(new SimEvent { type = "sneakersOn", port = f.port, x = f.x, y = f.y });
                        break;
                    case "paint": // Jake's spray can: the next colour
                        NextPaint(w, f, def);
                        break;
                    case "markY": // remember the height he's at (Jake's down air: how high his pogo bounce goes)
                        f.pogoFromY = f.y;
                        break;
                    case "pogo": // Jake's pogo stick off someone: back up about as high as he came down from (at least v)
                    {
                        double rise = Math.Max(e.v, f.pogoFromY - f.y);
                        f.vy = Math.Sqrt(2 * def.gravity * rise);
                        f.fastFalling = false;
                        break;
                    }
                    case "overshield": // Master Chief checks his shields (his down taunt): his gauge fills by v
                        AddOvershield(w, f, def, e.v);
                        break;
                    case "stickVel": // off along the stick at speed v (straight up if it's let go), turned the way it points
                                     // (Darwin's levitation burst)
                    {
                        double sx = Lx(f), sy = Ly(f), len = SimMath.Hypot(sx, sy);
                        if (len < Mech.STICK_TILT) { sx = 0; sy = 1; len = 1; }
                        f.vx = sx / len * e.v;
                        f.vy = sy / len * e.v;
                        if (Math.Abs(sx) >= Mech.STICK_TILT) f.facing = SimMath.Sign(sx);
                        break;
                    }
                    case "stepBehind": // Jack's duck-step: round behind the nearest opponent, v past them, turned to face them
                        StepBehind(w, f, def, e.v);
                        break;
                    case "faceNearest": // turn to face the nearest opponent (Jack's compass points him at them)
                        {
                            var o = Nearest(w, f);
                            if (o != null && o.x != f.x) f.facing = o.x > f.x ? 1 : -1;
                            w.events.Add(new SimEvent { type = "compass", port = f.port, x = f.x, y = f.y + def.height * 0.6, attacker = o?.port ?? -1 });
                        }
                        break;
                    case "heal": // heal some damage (Pops' lollipop)
                        f.percent = Math.Max(0, f.percent - e.v);
                        w.Emit("heal", f);
                        break;
                    case "token": // Mr. Monopoly throws the token he's holding (its projectile: tokens.proj + its kind)
                    {
                        var tk = def.tokens;
                        if (tk == null || tk.kinds.Count == 0) break;
                        string kind = tk.kinds[((f.tokenSel % tk.kinds.Count) + tk.kinds.Count) % tk.kinds.Count];
                        Projectiles.Spawn(w, f, def.MoveOwner(f.move), tk.proj + kind, e.x ?? 0, e.y ?? 0);
                        f.tokenHeld = false;
                        f.tokenSel = 0; // (back to the top hat: the next pick starts from it)
                        break;
                    }
                    case "house": // Mr. Monopoly's houses: the first, then (while the special's held) one more each time, max e.max; then the hotel
                        PlaceHouse(w, f, def, e);
                        break;
                    case "kick": // ...kicked: every house (and hotel) of his still standing slides off forward, hitting
                        foreach (var p in w.projectiles)
                        {
                            if (p.owner != f.port || p.dead || p.armed) continue;
                            if (!GameData.Character(p).projectiles.TryGetValue(p.id, out var pd) || !pd.kickable) continue;
                            p.armed = true;
                            p.facing = f.facing;
                            p.vx = e.speed * f.facing;
                            p.life = Math.Min(p.life, e.life > 0 ? e.life : 150);
                            p.hitPorts.Clear();
                            w.events.Add(new SimEvent { type = "houseKick", port = f.port, x = p.x, y = p.y, id = p.id });
                        }
                        break;
                    case "chance": // the Chance card he drew: what it says happens
                        DrawChance(w, f, def, e);
                        break;
                    case "sfx": // a sound (StreamingAssets/sounds/<id>.wav); no gameplay effect
                        w.events.Add(new SimEvent { type = "sfx", id = e.id, port = f.port, x = f.x, y = f.y });
                        break;
                    // Circuit Breakers (Engine/Breaker.cs): slow motion, the cutscene on whoever he holds, a storm, Freddy's
                    // blackout, and frames he can't be touched
                    case "slowmo":
                        w.StartSlowmo(f, e.v);
                        break;
                    case "cutscene":
                        w.StartScene(f, Partner(w, f));
                        break;
                    case "storm":
                        w.StartStorm(f, def.MoveOwner(f.move)?.id ?? def.id, e.storm);
                        break;
                    case "kraken": w.StartKraken(f, def); break; // Scourge's: what comes up out of the sea (Kraken.cs)
                    case "outage":
                        w.StartOutage(f, def);
                        break;
                    case "checkmate": // Darwin's Checkmate: the pulse that freezes every rival (Breaker.cs)
                        w.StartMate(f, def);
                        break;
                    case "mateLaunch": // ...and the finish that launches them all
                        w.MateLaunch(f, def);
                        break;
                    case "anchorReel": w.CallAnchor(f, SimWorld.Reel); break; // Scourge's anchor on its way home (Scourge.cs)
                    case "anchorYank": w.CallAnchor(f, SimWorld.Yank); break;
                    case "anchorHeave": w.CallAnchor(f, SimWorld.Heave); break;
                    case "ink": w.Ink(f, (int)e.v); break;
                    case "recon": // Kaiser's goggles down, or back up
                        w.ToggleRecon(f, def);
                        break;
                    case "honey": // Grudge's neutral special: the lick (Grudge.cs)
                        w.EatHoney(f, def);
                        break;
                    case "shrug": // ...Shrug It Off: her armour's up
                        w.ShrugUp(f, def);
                        break;
                    case "attitude": // ...Bad Attitude: Unhinged for v frames
                        f.attitude = (int)e.v;
                        w.events.Add(new SimEvent { type = "attitudeOn", port = f.port, x = f.x, y = f.y + def.height * 0.5, level = e.v });
                        break;
                    case "drone": // Kaiser's Recon Drone up out of his hand, level v
                        w.LaunchDrone(f, def, (int)e.v, e.x ?? 0, e.y ?? 0);
                        break;
                    case "intangible":
                        f.intangible = Math.Max(f.intangible, (int)e.v);
                        break;
                    case "zipTo": // Mike Nolan's pummel: in a flash to (x, y) from the one he holds, turned to face them (id "caught": the
                        // way they faced when he caught them instead; "around": anywhere round them, x out)
                    {
                        var p = Partner(w, f);
                        if (p == null) break;
                        double fromX = f.x, fromY = f.y, ox = e.x ?? 0, oy = e.y ?? 0;
                        if (e.id == "around") // (somewhere round them, x out: above, below, either side)
                        {
                            double ang = w.rng.Next() * 2 * Math.PI, vh = GameData.Character(p).height;
                            ox = SimMath.Cos(ang) * (e.x ?? 34);
                            oy = vh * 0.5 + SimMath.Sin(ang) * (e.x ?? 34) * 0.9 - def.height * 0.5;
                        }
                        f.x = f.prevX = p.x + ox;
                        f.y = f.prevY = p.y + oy;
                        f.vx = f.vy = 0;
                        if (e.id == "caught") f.facing = p.caughtFacing;
                        else if (Math.Abs(p.x - f.x) > 1) f.facing = p.x > f.x ? 1 : -1;
                        w.events.Add(new SimEvent { type = "zip", port = f.port, x = f.x, y = f.y, dx = fromX - f.x, dy = fromY - f.y });
                        break;
                    }
                    case "spanVel": // the M&M's roll: along the way he faces, x of the stage's floor's width in v frames
                        f.vx = f.facing * (e.x ?? 0) * w.FloorWidth() / Math.Max(1, e.v);
                        break;
                    case "toPoint": // glide to over the stage's middle (x off it, y above its floor there) in v frames (Bill's final
                        // form taking the middle of the sky); the move stops him there (a velMul 0)
                    {
                        var (tx, ty) = w.OverStage((e.x ?? 0) * f.facing, e.y ?? 0); // (x: the way he faces)
                        if (e.id == "floor") ty = w.SolidFloor().top + (e.y ?? 0); // (over the ground itself, whatever platforms are above it)
                        double n = Math.Max(1, e.v);
                        f.vx = (tx - f.x) / n;
                        f.vy = (ty - f.y) / n;
                        break;
                    }
                    case "voice": // a line in the fighter's own voice (StreamingAssets/sounds/lines/<id>.wav: VoiceLines); no gameplay
                        // effect. Only his own moves speak: a copied one (the crewmate's) keeps its sounds but not its owner's voice
                        if (def.MoveOwner(f.move) == def) w.events.Add(new SimEvent { type = "voice", id = e.id, port = f.port, x = f.x, y = f.y });
                        break;
                    case "item": // pick up / let go of a held item (e.id, or none)
                        f.item = string.IsNullOrEmpty(e.id) ? null : e.id;
                        f.itemUses = f.item != null && def.itemUses.TryGetValue(f.item, out int uses) ? uses : 0;
                        break;
                    case "aim":
                    {
                        double ax = Lx(f), ay = Ly(f);
                        double mag = SimMath.Hypot(ax, ay);
                        if (mag < Mech.STICK_DEADZONE)
                        {
                            ax = 0;
                            ay = 1;
                        }
                        else
                        {
                            ax /= mag;
                            ay /= mag;
                        }
                        if (f.grounded && ay < 0.2) ay = Math.Max(ay, 0.2);
                        double n = SimMath.Hypot(ax, ay);
                        ax /= n;
                        ay /= n;
                        f.aimX = ax;
                        f.aimY = ay;
                        if (Math.Abs(ax) > 0.1) f.facing = SimMath.Sign(ax);
                        f.vx = ax * e.speed;
                        f.vy = ay * e.speed;
                        f.gravityMult = 0;
                        w.events.Add(new SimEvent { type = "aim", port = f.port, x = f.x, y = f.y, dx = ax, dy = ay });
                        break;
                    }
                }
            }
        }

        // Mr. Monopoly's houses (his side special): the first one plops down in front of him; each later "house" event (while
        // the special is still held) puts another down in front of the last, up to e.max; one more and the hotel comes down on
        // top of them, crushing them. Starting a new row clears any left standing from before.
        static void PlaceHouse(SimWorld w, Fighter f, CharacterDef def, MoveEvent e)
        {
            string house = e.id, hotel = e.big;
            int max = e.max > 0 ? e.max : 4;
            double gap = e.v > 0 ? e.v : 14, x0 = e.x ?? 20, y0 = e.y ?? 0;
            var own = def.MoveOwner(f.move);
            var mine = w.projectiles.FindAll(p => p.owner == f.port && !p.dead && !p.armed && (p.id == house || p.id == hotel));
            if (f.houseInstance != f.moveInstance) // a fresh row
            {
                f.houseInstance = f.moveInstance;
                foreach (var p in mine) p.dead = true;
                mine.Clear();
            }
            if (mine.Exists(p => p.id == hotel)) return;
            int n = mine.Count;
            if (n > 0 && !f.Held(Btn.Special)) return;
            if (n < max)
            {
                Projectiles.Spawn(w, f, own, house, x0 + n * gap, y0);
                w.events.Add(new SimEvent { type = "houseDrop", port = f.port, x = f.x + (x0 + n * gap) * f.facing, y = f.y, level = n + 1 });
                return;
            }
            foreach (var p in mine)
            {
                p.dead = true;
                w.events.Add(new SimEvent { type = "houseCrush", port = f.port, x = p.x, y = p.y });
            }
            Projectiles.Spawn(w, f, own, hotel, x0 + gap, y0);
            w.events.Add(new SimEvent { type = "hotelDrop", port = f.port, x = f.x + (x0 + gap) * f.facing, y = f.y });
        }

        // Mr. Monopoly's Chance card (drawn when the special started: Fighter.chanceCard) does what it says.
        static void DrawChance(SimWorld w, Fighter f, CharacterDef def, MoveEvent e)
        {
            if (def.chance == null || f.chanceCard < 0 || f.chanceCard >= def.chance.cards.Count) return;
            var c = def.chance.cards[f.chanceCard];
            w.events.Add(new SimEvent { type = "chanceCard", port = f.port, x = f.x, y = f.y + def.height + 6, id = c.id, shot = f.chanceCard });
            switch (c.effect)
            {
                case "heal": // Advance to GO: collect $200
                    f.percent = Math.Max(0, f.percent - c.v);
                    w.Emit("heal", f);
                    break;
                case "cash": // Bank error in your favour: the next hit pays more
                    f.cashBuff = c.v;
                    break;
                case "armor": // Get out of jail free: the next hits don't move him
                    f.armorHits = Math.Max(f.armorHits, (int)Math.Max(1, c.v));
                    w.events.Add(new SimEvent { type = "armorUp", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                    break;
                case "proj": // Take a trip on the Reading Railroad: a train comes through
                    Projectiles.Spawn(w, f, def.MoveOwner(f.move), c.proj, e.x ?? 0, e.y ?? 0);
                    break;
                case "fine": // Speeding fine: it costs him
                    f.percent = Math.Min(999, f.percent + c.v);
                    f.stats.damageTaken += c.v;
                    break;
                case "jail": // Go directly to jail: locked up where he stands for a moment
                    f.cageTimer = c.frames;
                    f.vx = 0;
                    f.EnterStateDeferred(FState.DIZZY);
                    f.subState = c.frames;
                    break;
            }
        }

        // =========================================================================
        // Grounded movement
        // =========================================================================
        const int Braking = 1; // (IDLE's subState: still stopping out of a dash or run, CharacterDef.brake)
        static void Brake(Fighter f)
        {
            f.EnterState(FState.IDLE);
            f.subState = Braking;
        }

        public static int RunTurnFrames(CharacterDef def) => def.runTurnFrames > 0 ? def.runTurnFrames : (int)Mech.RUN_TURN_FRAMES;

        static void IDLE(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryGroundActions(w, f, def, "idle")) return;
            if (f.subState == Braking) // let go of a dash or run: they dig in and stop, rather than gliding on
            {
                if (Math.Abs(f.vx) < 0.05) f.subState = 0;
                else f.tractionMult = def.brake;
            }
            double x = Lx(f);
            int sx = SmashX(f, 1);
            if (OnPlatform(w, f) && SmashY(f, 1) < 0 && Ly(f) <= Mech.PLATFORM_DROP_Y) { DropThroughPlatform(w, f); return; }
            if (Ly(f) <= Mech.CROUCH_Y && Math.Abs(Ly(f)) >= Math.Abs(x)) { f.EnterState(FState.CROUCH); return; }
            if (sx != 0)
            {
                if (TurnBeforeDash(f, sx)) return;
                f.facing = sx;
                f.EnterState(FState.DASH);
                return;
            }
            if (Math.Abs(x) >= Mech.STICK_WALK_MIN)
            {
                if (SimMath.Sign(x) != f.facing)
                {
                    f.facing = SimMath.Sign(x);
                    f.EnterState(FState.TURN);
                }
                else f.EnterState(FState.WALK);
            }
        }

        static void WALK(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryGroundActions(w, f, def, "walk")) return;
            double x = Lx(f);
            if (OnPlatform(w, f) && SmashY(f, 1) < 0 && Ly(f) <= Mech.PLATFORM_DROP_Y) { DropThroughPlatform(w, f); return; }
            if (Ly(f) <= Mech.CROUCH_Y && Math.Abs(Ly(f)) > Math.Abs(x)) { f.EnterState(FState.CROUCH); return; }
            int sx = SmashX(f, 1);
            if (sx != 0)
            {
                if (TurnBeforeDash(f, sx)) return;
                f.facing = sx;
                f.EnterState(FState.DASH);
                return;
            }
            if (Math.Abs(x) < Mech.STICK_WALK_MIN) { f.EnterState(FState.IDLE); return; }
            if (SimMath.Sign(x) != f.facing)
            {
                f.facing = SimMath.Sign(x);
                f.EnterState(FState.TURN);
                return;
            }
            f.vx = SimMath.Approach(f.vx, SimMath.Sign(x) * WalkFraction(Math.Abs(x)) * def.walkSpeed * StageItems.Speed(f) * (f.recon ? def.recon.walk : 1) * SimWorld.Pace(f, def, m => m.walk), def.walkAccel * SimWorld.SwiftAccel(f));
            f.noFriction = true;
        }

        // Walking speed (a fraction of walkSpeed) for how far the stick is tilted: a slow creep just past the deadzone
        // (WALK_CREEP), easing up to WALK_CURVE_TO at that tilt (the keyboard's walk key), then in step with the tilt.
        // Slight tilts give finer slow walks; from WALK_CURVE_TO up it's the same as before.
        public static double WalkFraction(double tilt)
        {
            double a = Mech.STICK_WALK_MIN, b = Mech.WALK_CURVE_TO;
            if (b <= a || tilt >= b) return Math.Min(1, tilt);
            double u = Math.Max(0, (tilt - a) / (b - a)), span = b - a;
            double u2 = u * u, u3 = u2 * u;
            // cubic Hermite: from (a, WALK_CREEP), half the slope of the line, to (b, b) with the line's slope (1)
            return (2 * u3 - 3 * u2 + 1) * Mech.WALK_CREEP + (u3 - 2 * u2 + u) * span * 0.5
                + (-2 * u3 + 3 * u2) * b + (u3 - u2) * span;
        }

        // A dash flick away from where they face, from standing / walking / turning, with the MOVEMENT preset's turnDashDelay
        // on: turned round on the spot first (TURN, marked TurnDashPending), the dash only if the stick is still held that way
        // when the delay is up (TURN above). A quick tap back just turns them round, as Smash Ultimate's delayed turnaround
        // dash allows (MovementFeel). False: dash at once, as before.
        const int TurnDashPending = 1;
        static bool TurnBeforeDash(Fighter f, int sx)
        {
            if (MovementFeel.TurnDashDelay <= 0 || sx != -f.facing) return false;
            f.facing = sx;
            f.EnterState(FState.TURN);
            f.subState = TurnDashPending;
            return true;
        }

        static void TURN(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryGroundActions(w, f, def, "turn")) return;
            int sx = SmashX(f, 1);
            if (f.subState == TurnDashPending)
            {
                // a flick back turned them round (TurnBeforeDash): still held that way TurnDashDelay frames on, it's a dash;
                // let go before then, they've only turned round. (The flick that started it is still "this frame's" for a
                // tick: not a second one.)
                if (sx == f.facing) sx = 0;
                if (sx == 0 && f.stateFrame > MovementFeel.TurnDashDelay)
                {
                    f.subState = 0;
                    if (Math.Abs(Lx(f)) >= RUN_HOLD && SimMath.Sign(Lx(f)) == f.facing)
                    {
                        f.EnterState(FState.DASH);
                        return;
                    }
                }
            }
            if (sx != 0)
            {
                if (TurnBeforeDash(f, sx)) return;
                f.facing = sx;
                f.EnterState(FState.DASH);
                return;
            }
            if (f.stateFrame >= Mech.TURN_FRAMES)
            {
                if (Math.Abs(Lx(f)) >= Mech.STICK_WALK_MIN && SimMath.Sign(Lx(f)) == f.facing) f.EnterState(FState.WALK);
                else f.EnterState(FState.IDLE);
            }
        }

        static void DASH(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame == 1) w.Emit("dash", f);
            if (TryGroundActions(w, f, def, "dash")) return;
            int sx = SmashX(f, 1);
            if (sx == -f.facing && f.stateFrame >= Mech.DASH_TURN_MIN_FRAME)
            {
                f.facing = sx;
                f.EnterState(FState.DASH);
                return;
            }
            if (OnPlatform(w, f) && SmashY(f, 1) < 0 && Ly(f) <= Mech.PLATFORM_DROP_Y) { DropThroughPlatform(w, f); return; }
            f.vx = f.facing * def.initialDash * StageItems.Speed(f) * (f.recon ? def.recon.dash : 1) * SimWorld.Pace(f, def, m => m.dash);
            if (f.stateFrame < def.dashRise) f.vx *= 0.5 + 0.5 * f.stateFrame / def.dashRise; // (a heavy body pushes off into it)
            f.noFriction = true;
            if (f.stateFrame >= def.dashFrames)
            {
                if (Math.Abs(Lx(f)) >= RUN_HOLD && SimMath.Sign(Lx(f)) == f.facing) f.EnterState(FState.RUN);
                else Brake(f);
            }
        }

        static void RUN(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryGroundActions(w, f, def, "run")) return;
            double x = Lx(f);
            if (OnPlatform(w, f) && SmashY(f, 1) < 0 && Ly(f) <= Mech.PLATFORM_DROP_Y) { DropThroughPlatform(w, f); return; }
            if (Ly(f) <= Mech.CROUCH_Y && Math.Abs(Ly(f)) > Math.Abs(x)) { f.EnterState(FState.CROUCH); return; }
            if (Math.Abs(x) >= RUN_HOLD && SimMath.Sign(x) == -f.facing) { f.EnterState(FState.RUN_TURN); return; }
            if (Math.Abs(x) < RUN_HOLD) { f.EnterState(FState.SKID); return; }
            f.vx = SimMath.Approach(f.vx, f.facing * def.runSpeed * StageItems.Speed(f) * (f.recon ? def.recon.run : 1) * SimWorld.Pace(f, def, m => m.run), def.runAccel * SimWorld.SwiftAccel(f));
            f.noFriction = true;
        }

        static void RUN_TURN(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame == 1) f.facing = -f.facing;
            if (f.Buffered(BI.Jump))
            {
                f.Consume(BI.Jump);
                StartJumpSquat(f, f.buf[BI.Attack] <= 1);
                return;
            }
            if (f.Consume(BI.Special) && DoSpecial(w, f, def)) return;
            f.vx = SimMath.Approach(f.vx, f.facing * def.runSpeed * StageItems.Speed(f) * (f.recon ? def.recon.run : 1) * SimWorld.Pace(f, def, m => m.run), def.traction * 1.5);
            f.noFriction = true;
            if (f.stateFrame >= RunTurnFrames(def))
            {
                if (Math.Abs(Lx(f)) >= RUN_HOLD && SimMath.Sign(Lx(f)) == f.facing) f.EnterState(FState.RUN);
                else f.EnterState(FState.SKID);
            }
        }

        static void SKID(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryGroundActions(w, f, def, "skid")) return;
            f.tractionMult = def.brake;
            double x = Lx(f);
            if (Math.Abs(x) >= RUN_HOLD && SimMath.Sign(x) == -f.facing && f.stateFrame > 2) { f.EnterState(FState.RUN_TURN); return; }
            if (f.stateFrame >= Mech.SKID_FRAMES) Brake(f);
        }

        static void CROUCH(SimWorld w, Fighter f, CharacterDef def)
        {
            if (OnPlatform(w, f) && SmashY(f, 1) < 0 && Ly(f) <= Mech.PLATFORM_DROP_Y) { DropThroughPlatform(w, f); return; }
            if (TryGroundActions(w, f, def, "crouch")) return;
            if (Ly(f) > Mech.CROUCH_Y) { f.EnterState(FState.IDLE); return; }
            // a crawler (Darwin): crouched, the stick to the side crawls him along that way (traction then takes its share off,
            // leaving crawlSpeed); he stops at the edge like anyone crouching
            if (def.crawlSpeed > 0 && (def.anchor == null || f.anchorOut) && Math.Abs(Lx(f)) >= Mech.STICK_TILT)
            {
                int s = SimMath.Sign(Lx(f));
                f.facing = s;
                f.vx = s * (def.crawlSpeed * (f.recon ? def.recon.crawl : 1) * SimWorld.Pace(f, def, m => m.crawl) + def.traction);
            }
        }

        static void JUMP_SQUAT(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.Buffered(BI.Special) && Ly(f) >= Mech.STICK_TILT)
            {
                f.Consume(BI.Special);
                if (DoSpecial(w, f, def)) return;
            }
            if (f.subState != 1 && f.Buffered(BI.Attack) && Ly(f) >= Mech.STICK_TILT)
            {
                f.Consume(BI.Attack);
                StartGroundAttack(f, "usmash");
                return;
            }
            if (f.stateFrame > Mech.JUMP_SQUAT)
            {
                bool full = f.subState != 1 && f.JumpHeld();
                GroundJump(w, f, def, full);
            }
        }

        static void GroundJump(SimWorld w, Fighter f, CharacterDef def, bool full)
        {
            f.grounded = false;
            f.groundId = -1;
            f.vy = (full ? def.fullHop : def.shortHop) * JumpMult(f, def);
            f.jumpBurst = 0;
            if (full)
            {
                int burst = MovementFeel.JumpBurst(f.vy, def.gravity, out double v0, out double step);
                if (burst > 0)
                {
                    f.vy = f.burstVy = v0;
                    f.burstStep = step;
                    f.burstStarted = false;
                    f.jumpBurst = burst + 1; // (Physics.ApplyGravity: the one after the last is plain gravity's)
                }
            }
            double vx = f.vx * def.jumpMomentum + Lx(f) * def.jumpHSpeed;
            double cap = Math.Max(def.airSpeed * SimWorld.Pace(f, def, m => m.air), def.runSpeed * SimWorld.Pace(f, def, m => m.run) * def.jumpMomentum);
            f.vx = SimMath.Clamp(vx, -cap, cap);
            f.jumpsUsed = 1;
            f.fastFalling = false;
            f.shortHopAerial = !full;
            f.jumpCut = full; // let go of jump on the way up: a lower jump (see CutJump)
            f.jumpTicks = 0;
            f.jumpFromY = f.y;
            w.Emit(full ? "jump" : "shorthop", f);
            f.EnterState(FState.AIR);
        }

        // Jump height by how long jump is held: a full hop that's let go of on the way up is cut short - its
        // upward speed halved, but never below what still reaches a short hop's height - so a quick tap is a
        // short hop and holding it to the top is a full jump.
        // With a MOVEMENT preset's short-hop window (MovementFeel.ShortHopWindow, Smash's rule): let go within that many
        // frames of leaving the ground it becomes a short hop (topping out at a short hop's height); held past them it's
        // a full hop to the top, whatever the button does after.
        public static void CutJump(Fighter f, CharacterDef def)
        {
            if (!f.jumpCut) return;
            if (f.grounded || f.vy <= 0 || (f.state != FState.AIR && f.state != FState.AIR_ATTACK)) { f.jumpCut = false; return; }
            int window = MovementFeel.ShortHopWindow;
            f.jumpTicks++;
            if (f.JumpHeld())
            {
                if (window > 0 && f.jumpTicks > window) f.jumpCut = false; // held through the window: a full hop
                return;
            }
            f.jumpCut = false;
            double g = def.gravity, shortTop = def.shortHop * def.shortHop / (2 * g), risen = f.y - f.jumpFromY;
            double keep = Math.Sqrt(2 * g * Math.Max(0, shortTop - risen));
            if (f.jumpBurst > 0) keep = Math.Max(keep, def.shortHop * 0.45); // (cut out of its burst: it still eases over the top)
            f.jumpBurst = 0;
            if (window > 0) { f.vy = Math.Min(f.vy, keep); f.shortHopAerial = true; }
            else f.vy = Math.Min(f.vy, Math.Max(keep, f.vy * 0.5));
        }

        static void LANDING(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame > f.landLag) f.EnterState(FState.IDLE);
        }

        // =========================================================================
        // Air
        // =========================================================================
        static void AIR(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryAirActions(w, f, def)) return;
            CheckFastFall(f);
            w.UmbrellaFloat(f, def); // (Jackpot's)
        }

        static void FALL_SPECIAL(SimWorld w, Fighter f, CharacterDef def)
        {
            f.driftMult = 0.85;
            CheckFastFall(f);
        }

        static void AIR_DODGE(SimWorld w, Fighter f, CharacterDef def)
        {
            if (w.SmokeDodge(f, def)) return; // Master Kroakus's: gone in the smoke, out of it where the stick took it
            var neutral = Mech.AIRDODGE_NEUTRAL;
            var dir = Mech.AIRDODGE_DIR;
            if (f.stateFrame == 1)
            {
                f.airdodges++;
                f.airdodgeUsed = f.airdodges >= Math.Max(1, (int)Mech.AIR_DODGES);
                f.fastFalling = false;
                double x = Lx(f), y = Ly(f);
                double mag = SimMath.Hypot(x, y);
                if (mag < Mech.STICK_DEADZONE + 0.1)
                {
                    f.subState = 0;
                    f.vx *= 0.5;
                    f.vy = Math.Max(f.vy * 0.3, -0.5);
                }
                else
                {
                    f.subState = 1;
                    x /= mag;
                    y /= mag;
                    f.aimX = x;
                    f.aimY = y;
                    f.vx = x * dir.speed * def.dodgeSpeed;
                    f.vy = y * dir.speed * def.dodgeSpeed;
                    f.kbx = 0;
                    f.kby = 0;
                }
                AddDodgeStale(f);
                w.Emit("airdodge", f);
            }
            var d = f.subState == 1 ? dir : neutral;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            f.driftMult = 0;
            if (f.subState == 1)
            {
                if (f.stateFrame <= dir.gravityOff)
                {
                    f.gravityMult = 0;
                    if (f.stateFrame > 4)
                    {
                        f.vx *= dir.decay;
                        f.vy *= dir.decay;
                    }
                }
                else f.gravityMult = 1;
            }
            else
            {
                f.gravityMult = 0.3;
                f.driftMult = 0.3;
            }
            // (MOVEMENT presets with AIRDODGE_CANCEL, MultiVersus-style: once the dodge's invincibility is over, a jump or an
            // aerial cuts its tail short instead of waiting it out)
            if (Mech.AIRDODGE_CANCEL > 0 && f.stateFrame >= Mech.AIRDODGE_CANCEL && f.stateFrame > d.intB
                && TryAirActions(w, f, def, false, true, true)) return;
            if (f.stateFrame >= d.total + DodgeStaleFrames(f)) f.EnterState(FState.AIR);
        }

        // =========================================================================
        // Attacks
        // =========================================================================
        // Holding the C-stick doesn't charge (like Ultimate): C-stick smashes come out straight away.
        // Charging continues while Attack / Special is held, or, for a smash started with the right
        // stick (C-stick), while that stick is still pushed.
        static bool ChargeHeld(Fighter f) => f.Held(Btn.Attack) || f.Held(Btn.Special)
            || (f.cSmash && (Math.Abs(f.input.cx) >= Mech.CSTICK_THRESHOLD || Math.Abs(f.input.cy) >= Mech.CSTICK_THRESHOLD));

        // Grabs and jabs reach a little further than their boxes: over the startup (up to the first box) the fighter steps
        // into them, `k` times his height, eased out and kept on the floor he's on (never off an edge). The boxes go with
        // him, so the hand that lands is where the model's hand is.
        static void Reach(SimWorld w, Fighter f, CharacterDef def, MoveDef m, double k)
        {
            if (k <= 0 || !f.grounded || m.hitboxes.Count == 0) return;
            if (m.holdTo > 0 && f.loopFrames > 0) return; // (a rapid jab going round again)
            int start = int.MaxValue;
            foreach (var hb in m.hitboxes) start = Math.Min(start, hb.start);
            if (f.stateFrame < 1 || f.stateFrame > start) return;
            double Ease(double t) => 1 - (1 - t) * (1 - t);
            double step = (Ease(f.stateFrame / (double)start) - Ease((f.stateFrame - 1) / (double)start)) * k * def.height;
            Physics.Nudge(f, def, w.Stage, step * f.facing);
        }

        static void ATTACK(SimWorld w, Fighter f, CharacterDef def)
        {
            var m = MoveOf(f);
            if (m == null) { ToIdleOrAir(f); return; }
            if (w.SwapCancel(f, def, Ly(f) <= -Mech.STICK_TILT)) return; // Koko's Swap Blast
            if (f.move.StartsWith("jab")) Reach(w, f, def, m, Mech.JAB_REACH);
            // A dash attack that's hit someone (or their shield) stops dead: it launches them instead of sliding through them.
            w.BriggsGround(f, def); // (the sinkhole he digs for his down smash)
            bool dashStopped = MoveDef.Plain(f.move) == "dashAttack" && f.hitVictims.Count > 0;
            if (dashStopped) f.vx = 0;
            else Travel(f, m);
            PaySoul(w, f, def, m);
            if (m.slide && !dashStopped) f.tractionMult = m.traction ?? 0.5;
            if (m.intangible != null && InWindow(f.stateFrame, m.intangible)) f.iframe = true;
            if (m.HasCharge)
            {
                if (f.stateFrame == m.chargeFrame && !f.charging && f.chargeFrames == 0)
                {
                    if (ChargeHeld(f)) f.charging = true;
                }
                if (f.charging)
                {
                    if (ChargeHeld(f) && f.chargeFrames < m.ChargeLimit) // (a smash holds twice as long)
                    {
                        f.chargeFrames++;
                        f.stateFrame = m.chargeFrame;
                        return;
                    }
                    f.charging = false;
                }
            }
            // Attack still held through the end of the combo window: the rapid jab (Koko's, out of his jab 2)
            if (m.nextHold != null && m.window != null && f.stateFrame == m.window[1] && f.Held(Btn.Attack) && !f.Buffered(BI.Attack) && def.Move(Rel(f.move, m.nextHold)) != null)
            {
                StartGroundAttack(f, Rel(f.move, m.nextHold), true);
                return;
            }
            if (m.next != null && InWindow(f.stateFrame, m.window) && f.Buffered(BI.Attack))
            {
                string d = f.StickDir(Lx(f), Ly(f));
                if (d == "neutral" || f.buf[BI.Attack] == 0)
                {
                    f.Consume(BI.Attack);
                    StartGroundAttack(f, Rel(f.move, m.next), true);
                    return;
                }
            }
            // steered a little (WALL-E's cart ride): the stick nudges it, on top of its own speed
            if (m.steerFrom >= 0 && f.stateFrame >= m.steerFrom && f.stateFrame <= m.steerTo)
                f.vx = SimMath.Approach(f.vx, Lx(f) * m.steerSpeed + m.steerBase * f.facing, m.steerAccel);
            // riding (Donny's four-wheeler): Jump hops off; so does stopping (at a ledge) or riding long enough
            if (m.jumpOff != null && f.stateFrame >= m.jumpOff.from
                && (f.Buffered(BI.Jump) || f.stateFrame >= m.jumpOff.auto || Math.Abs(f.vx) < 0.5))
            {
                JumpOff(w, f, def, m);
                return;
            }
            if (m.jumpFrom > 0 && f.stateFrame >= m.jumpFrom && f.Buffered(BI.Jump) && (f.grounded || f.jumpsUsed < 1 + def.doubleJumps)) // out of his dive with a jump (Maverick's Runway)
            {
                f.Consume(BI.Jump);
                if (f.grounded) f.EnterState(FState.JUMP_SQUAT);
                else DoubleJump(w, f, def);
                return;
            }
            RunMoveEvents(w, f, def, m);
            // a rapid jab (Lee's flurry of kicks): while Attack is held it keeps going round its loop, up to holdMax,
            // then carries on into its finisher
            if (m.holdTo > 0)
            {
                if (f.stateFrame == 1) f.loopFrames = 0;
                bool dry = def.rifle != null && f.move == def.rifle.move && f.rifleRounds <= 0; // (the magazine's empty: the burst stops)
                dry |= def.fuel != null && f.move == def.fuel.move && f.flameFuel <= def.fuel.min + 1e-9; // (Brotato's flamethrower out of fuel)
                if (f.stateFrame >= m.holdTo && f.Held(Btn.Attack) && f.loopFrames < m.holdMax && !dry)
                {
                    f.loopFrames += m.holdTo - m.holdFrom;
                    f.stateFrame = m.holdFrom;
                    f.hitVictims.Clear(); // its hits land again each time round
                }
            }
            if (f.stateFrame >= m.total)
            {
                // a move that carries on into another (Donny's up smash: the jet, then the parachute); fully charged, into
                // its thenFull (Cartman's tantrum)
                string next = Then(f, def, m);
                if (next != null) f.EnterState(FState.SPECIAL, next, true);
                else if (!f.grounded) f.EnterState(FState.AIR);
                else if (def.rifle != null && f.move == def.rifle.move && f.rifleRounds <= 0 && def.rifle.empty != null)
                    f.EnterState(FState.ATTACK, def.rifle.empty); // the magazine ran dry: straight into the reload
                else if (m.crouch && Ly(f) <= Mech.CROUCH_Y) f.EnterState(FState.CROUCH);
                else f.EnterState(FState.IDLE);
            }
        }

        static void AIR_ATTACK(SimWorld w, Fighter f, CharacterDef def)
        {
            var m = MoveOf(f);
            if (m == null) { ToIdleOrAir(f); return; }
            if (w.SwapCancel(f, def, Ly(f) <= -Mech.STICK_TILT)) return; // Koko's Swap Blast
            if (w.KroakusAir(f, def)) return; // the chain he throws straight down
            RunMoveEvents(w, f, def, m);
            IcePath(w, f, m); // an aerial can lay ice too (Frozone's flying kick)
            if (m.airDrift != null) f.driftMult = m.airDrift.Value;
            if (InWindow(f.stateFrame, m.hover))
            {
                f.vx = f.vy = 0;
                f.gravityMult = 0;
                f.fastFalling = false;
                return;
            }
            if (m.hover != null && f.stateFrame == m.hover[1] + 1) f.gravityMult = 1;
            CheckFastFall(f);
            if (f.stateFrame >= m.total) f.EnterState(FState.AIR);
        }

        // Ice slide (Frozone): glide forward, the stick guiding up / down, laying ice underfoot.
        // He skims over platforms (his own ice included) instead of landing on them mid-slide.
        static void IcePath(SimWorld w, Fighter f, MoveDef m)
        {
            if (m.icePath != null && f.stateFrame >= m.icePath.from && f.stateFrame <= m.icePath.to)
            {
                var ip = m.icePath;
                if (f.stateFrame == ip.from) { f.iceLedge = -1; f.iceTravel = 0; }
                f.ignorePlatforms = true;
                f.vx = f.facing * ip.speed;
                double sy = Math.Abs(Ly(f)) >= Mech.STICK_DEADZONE ? Ly(f) : 0;
                f.vy = SimMath.Approach(f.vy, sy * ip.climb, ip.accel);
                w.LayIce(f, ip);
            }
            else if (m.icePath != null && f.stateFrame == m.icePath.to + 1)
            {
                f.ignorePlatforms = false;
                f.iceLedge = -1;
            }
        }

        static void SPECIAL(SimWorld w, Fighter f, CharacterDef def)
        {
            var m = MoveOf(f);
            if (m == null) { ToIdleOrAir(f); return; }
            if (w.SwapCancel(f, def, Ly(f) <= -Mech.STICK_TILT)) return;
            // the Knight's neutral special, still held on this frame: the Dream Nail instead
            if (m.holdIntoFrame >= 0 && f.stateFrame == m.holdIntoFrame && f.Held(Btn.Special) && def.Move(Rel(f.move, m.holdIntoMove)) != null)
            {
                f.EnterState(FState.SPECIAL, Rel(f.move, m.holdIntoMove), true);
                return;
            }
            // Jake's hoverboard: the special pressed again, he jumps off it into a kick
            if (m.pressIntoFrom >= 0 && f.stateFrame >= m.pressIntoFrom && f.stateFrame <= m.pressIntoTo && def.Move(Rel(f.move, m.pressIntoMove)) != null
                && f.Consume(BI.Special))
            {
                f.EnterState(FState.SPECIAL, Rel(f.move, m.pressIntoMove), true);
                return;
            }
            Reverse(f, m);
            Tractor(w, f, m);
            Travel(f, m);
            PaySoul(w, f, def, m);
            f.driftMult = m.airDrift ?? 1;
            if (m.slide) f.tractionMult = m.traction ?? 0.5; // e.g. riding something along the ground
            // Baymax's rocket fist: he holds his pose steering it while it's out; the special again calls it back
            if (m.waitProj != null && f.stateFrame > m.waitFrame)
            {
                var fist = w.projectiles.Find(p => p.owner == f.port && p.id == m.waitProj && !p.dead);
                if (fist != null)
                {
                    if (!fist.returning && f.Consume(BI.Special))
                    {
                        fist.returning = true;
                        w.events.Add(new SimEvent { type = "recall", port = f.port, x = fist.x, y = fist.y, id = fist.id });
                    }
                    f.stateFrame = m.waitFrame;
                    return;
                }
            }
            // Freddy's balloons: all three to start with; popped one by one by hits, and with none left he drops.
            if (m.balloonCount > 0)
            {
                if (f.stateFrame == 1) f.balloons = m.balloonCount;
                else if (f.balloons <= 0)
                {
                    f.gravityMult = 1;
                    if (f.grounded) ToIdleOrAir(f);
                    else
                    {
                        f.helplessLanding = m.landingLag ?? 20;
                        f.EnterState(FState.FALL_SPECIAL);
                    }
                    return;
                }
            }
            // Crafting (the Lego man): keep holding to build his next gear; let go early and it's called off.
            if (m.craft > 0)
            {
                if (f.stateFrame < m.craft && !f.Held(Btn.Special))
                {
                    w.events.Add(new SimEvent { type = "craftCancel", port = f.port, x = f.x, y = f.y });
                    ToIdleOrAir(f);
                    return;
                }
                if (f.stateFrame == m.craft && def.studs != null && f.gearTier < def.studs.tiers.Length)
                {
                    f.gearTier++;
                    w.events.Add(new SimEvent { type = "craft", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = f.gearTier });
                }
            }
            // Rock Lee's Inner Gates: held, the move stays on gateHold and a gate opens every openFrames; with all of
            // them already open, holding it for closeFrames shuts them. Let go (or all open) and it winds down.
            if (m.gateHold >= 0 && def.gates != null && f.stateFrame >= m.gateHold && f.subState != 2)
            {
                var g = def.gates;
                if (f.subState == 0)
                {
                    f.subState = f.gates >= g.max ? 3 : 1; // 1: opening, 3: closing
                    f.gateCharge = 0;
                }
                if (!f.Held(Btn.Special)) f.subState = 2;
                else
                {
                    f.gateCharge++;
                    if (f.subState == 1 && f.gateCharge >= g.openFrames)
                    {
                        f.gates++;
                        f.gateCharge = 0;
                        w.events.Add(new SimEvent { type = "gateOpen", port = f.port, x = f.x, y = f.y, level = f.gates });
                        if (f.gates >= g.max) f.subState = 2;
                    }
                    else if (f.subState == 3 && f.gateCharge >= g.closeFrames)
                    {
                        f.gates = 0;
                        f.subState = 2;
                        w.events.Add(new SimEvent { type = "gatesClose", port = f.port, x = f.x, y = f.y });
                    }
                    if (f.subState != 2)
                    {
                        f.stateFrame = m.gateHold;
                        return;
                    }
                }
            }
            // Pulled by his hook to the fighter it hit (Perry): flies at them feet first, stopping close.
            if (m.pullSpeed > 0 && f.pullTarget >= 0 && f.pullTarget < w.fighters.Count)
            {
                var t = w.fighters[f.pullTarget];
                var td = GameData.Character(t);
                double tx = t.x, ty = t.y + td.height * 0.45, fy = f.y + def.height * 0.4;
                double dx = tx - f.x, dy = ty - fy, d = SimMath.Hypot(dx, dy);
                f.gravityMult = 0;
                if (dx != 0) f.facing = dx > 0 ? 1 : -1;
                if (d > m.pullStop && t.IsActive)
                {
                    f.ropeOn = true;
                    f.tetherX = tx;
                    f.tetherY = ty;
                    f.vx = dx / d * m.pullSpeed;
                    f.vy = dy / d * m.pullSpeed;
                }
                else
                {
                    f.vx *= 0.5;
                    f.vy *= 0.5;
                }
            }
            // Grappling hook: hooks the nearest ledge in range (not far below him) and reels him up to it.
            if (m.tether != null)
            {
                var t = m.tether;
                if (f.stateFrame == t.from && (!t.air || !f.grounded))
                {
                    int best = -1;
                    double bd = t.range;
                    for (int i = 0; i < w.Stage.ledges.Count; i++)
                    {
                        var L = w.Stage.ledges[i];
                        HangPosition(def, L, out double hx, out double hy);
                        double d = SimMath.Hypot(hx - f.x, hy - f.y);
                        if (d < bd && hy > f.y - 40) { bd = d; best = i; }
                    }
                    f.tetherLedge = best;
                    if (best >= 0)
                    {
                        f.tetherX = w.Stage.ledges[best].x;
                        f.tetherY = w.Stage.ledges[best].y;
                        if (t.fly > 0) f.hookOut = 0; // (it flies out first: below)
                        else w.events.Add(new SimEvent { type = "hook", port = f.port, x = f.tetherX, y = f.tetherY });
                    }
                }
                // the hook flying out to the ledge: the rope's end runs from his hand to it, and it bites when it gets there
                if (f.tetherLedge >= 0 && f.hookOut >= 0 && f.stateFrame >= t.from)
                {
                    var L = w.Stage.ledges[f.tetherLedge];
                    double hx0 = f.x + f.facing * def.height * 0.2, hy0 = f.y + def.height * 0.6;
                    double dist = SimMath.Hypot(L.x - hx0, L.y - hy0);
                    if (f.stateFrame > t.from) f.hookOut += t.fly;
                    if (f.hookOut >= dist)
                    {
                        f.hookOut = -1;
                        f.tetherX = L.x;
                        f.tetherY = L.y;
                        w.events.Add(new SimEvent { type = "hook", port = f.port, x = f.tetherX, y = f.tetherY });
                    }
                    else
                    {
                        double k = dist > 0 ? f.hookOut / dist : 1;
                        f.tetherX = hx0 + (L.x - hx0) * k;
                        f.tetherY = hy0 + (L.y - hy0) * k;
                    }
                }
                else if (f.tetherLedge >= 0 && f.stateFrame > t.from && f.ledgeId < 0)
                {
                    HangPosition(def, w.Stage.ledges[f.tetherLedge], out double hx, out double hy);
                    double dx = hx - f.x, dy = hy - f.y, d = SimMath.Hypot(dx, dy);
                    if (d <= t.speed)
                    {
                        GrabLedge(w, f, def, f.tetherLedge);
                        return;
                    }
                    f.gravityMult = 0;
                    f.vx = dx / d * t.speed;
                    f.vy = dy / d * t.speed;
                }
                if (f.tetherLedge >= 0) f.ropeOn = true; // the view draws the rope to tetherX / tetherY
            }
            // Chargeable special: keep holding B at the charge frame (e.g. Donny's glove punch).
            // Checked before armor / intangibility so those windows don't cover the charge.
            if (m.HasCharge)
            {
                if (f.stateFrame == m.chargeFrame && !f.charging && f.chargeFrames == 0 && f.Held(Btn.Special)) f.charging = true;
                if (f.charging)
                {
                    if (f.Held(Btn.Special) && f.chargeFrames < m.chargeMax)
                    {
                        f.chargeFrames++;
                        f.stateFrame = m.chargeFrame;
                        return;
                    }
                    f.charging = false;
                }
            }
            if (m.wheelFrame >= 0 && WeaponWheel(w, f, def, m)) return;
            // Mr. Monopoly picking a token: each pick starts again from the top hat; held, he waits here holding one up, a new
            // one every tokens.every frames; let go (a tap too), he keeps the one showing until the next press throws it
            if (m.tokenCycle >= 0 && def.tokens != null && f.stateFrame == 1) f.tokenSel = 0;
            if (m.tokenCycle >= 0 && def.tokens != null && def.tokens.kinds.Count > 0 && f.stateFrame >= m.tokenCycle && f.subState >= 0)
            {
                if (f.Held(Btn.Special) && f.subState < 1200)
                {
                    f.subState++;
                    if (f.subState % Math.Max(1, def.tokens.every) == 0)
                    {
                        f.tokenSel = (f.tokenSel + 1) % def.tokens.kinds.Count;
                        w.events.Add(new SimEvent { type = "tokenPick", port = f.port, x = f.x, y = f.y + def.height * 0.6, shot = f.tokenSel, id = def.tokens.kinds[f.tokenSel] });
                    }
                    f.stateFrame = m.tokenCycle;
                    return;
                }
                f.subState = -1;
                f.tokenHeld = true;
                w.events.Add(new SimEvent { type = "tokenReady", port = f.port, x = f.x, y = f.y + def.height * 0.6, shot = f.tokenSel, id = def.tokens.kinds[f.tokenSel] });
            }
            // Po's firework chair: if it hasn't hit anything by now, it goes off anyway
            if (m.boom != null && f.stateFrame == m.boom.to) { Boom(w, f, def, m); return; }
            if (m.intangible != null && InWindow(f.stateFrame, m.intangible)) f.iframe = true;
            if (m.armorFrom.HasValue && f.stateFrame >= m.armorFrom.Value && f.stateFrame <= m.armorTo.Value) f.armorFrames = 1;
            // a copied combo (the crewmate replaying someone's jab string): Attack or Special carries it on
            if (m.next != null && InWindow(f.stateFrame, m.window) && (f.Buffered(BI.Attack) || f.Buffered(BI.Special)))
            {
                f.Consume(BI.Attack);
                f.Consume(BI.Special);
                f.EnterState(FState.SPECIAL, Rel(f.move, m.next), true);
                return;
            }
            if (w.KroakusSpecial(f, def, m)) return; // his aimed launch, chain, wall cling and Powers (Kroakus.cs)
            if (w.BriggsSpecial(f, def, m)) return; // his boulder, minecart and burrow (Briggs.cs)
            if (w.FinnSpecial(f, def, m)) return; // his inhaling, his wave and his whirlpool (Finn.cs)
            if (w.ScourgeSpecial(f, def, m)) return; // Scourge reeling it in, or hauling himself to it (Scourge.cs)
            if (w.JackpotSpecial(f, def, m)) return; // his slot machine and his Powers (Jackpot.cs)
            if (w.KurenaiSpecial(f, def, m)) return; // her Phantom Step pressed again (Kurenai.cs)
            if (w.CairnSpecial(f, def, m)) return; // his Geode, and his Circuit Breaker's turret (Cairn.cs)
            if (w.MaverickSpecial(f, def, m)) return; // his swoop, his gust and Carpet Rollout (Maverick.cs)
            if (w.MoranaSpecial(f, def, m)) return; // her fume and her Final Smash (Morana.cs)
            if (w.BootsSpecial(f, def, m)) return; // Darwin's anti-gravity boots (Darwin.cs)
            if (w.GrudgeSpecial(f, def, m)) return; // Grudge's jar, lunge, climbing and Dash Barrage (Grudge.cs)
            RunMoveEvents(w, f, def, m);
            w.StopAtEdge(f, def); // (Kurenai's dashes)
            if (MoveOf(f) != m) return; // an event moved him on to his next move (Ralph letting go of his kart): it runs now
            // Jonesy's chug jug: every frame of the drink window heals him and empties the jug a little; empty, he stops
            if (m.drinkFrom >= 0 && def.jug != null && f.stateFrame >= m.drinkFrom && f.stateFrame <= m.drinkTo)
            {
                if (f.jug > 0)
                {
                    f.jug = Math.Max(0, f.jug - 1);
                    f.percent = Math.Max(0, f.percent - def.jug.heal);
                    if (f.stateFrame % 10 == 0) w.events.Add(new SimEvent { type = "heal", port = f.port, x = f.x, y = f.y + def.height * 0.7 });
                }
                else if (m.holdTo > 0 && f.stateFrame < m.holdTo) f.stateFrame = m.holdTo;
            }
            // the Knight's Focus: one spell's worth of SOUL drains into him from..to, and at `to` it heals him. Short of it, he
            // gives up (winds down from `to`). Knocked out of it, what had drained in so far is lost.
            if (m.focusFrom >= 0 && def.soul != null)
            {
                if (f.stateFrame == m.focusFrom)
                {
                    if (f.soul < def.soul.cost - 1e-9)
                    {
                        f.focusLeft = 0;
                        f.stateFrame = m.focusTo + 1;
                        w.events.Add(new SimEvent { type = "focusEmpty", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
                    }
                    else f.focusLeft = def.soul.cost;
                }
                else if (f.stateFrame > m.focusFrom && f.stateFrame <= m.focusTo && f.focusLeft > 0)
                {
                    double d = Math.Min(f.focusLeft, def.soul.cost / Math.Max(1, m.focusTo - m.focusFrom));
                    f.soul = Math.Max(0, f.soul - d);
                    f.focusLeft -= d;
                    if (f.stateFrame == m.focusTo)
                    {
                        f.focusLeft = 0;
                        f.percent = Math.Max(0, f.percent - m.focusHeal);
                        w.events.Add(new SimEvent { type = "focusHeal", port = f.port, x = f.x, y = f.y + def.height * 0.5, dmg = m.focusHeal, level = f.soul });
                    }
                }
            }
            // Jonesy's glider: any new button press drops him into a free fall
            if (m.pressCancel >= 0 && f.stateFrame >= m.pressCancel
                && (f.Buffered(BI.Attack) || f.Buffered(BI.Special) || f.Buffered(BI.Jump) || f.Buffered(BI.Shield) || f.Buffered(BI.Grab)))
            {
                f.Consume(BI.Attack); f.Consume(BI.Special); f.Consume(BI.Jump); f.Consume(BI.Shield); f.Consume(BI.Grab);
                f.gravityMult = 1;
                f.fallCapMult = 1;
                w.events.Add(new SimEvent { type = "gliderOff", port = f.port, x = f.x, y = f.y + def.height });
                f.EnterState(FState.AIR);
                return;
            }
            // Baymax's recharge: battery back every frame of it, healing him as it charges: the flatter his battery when he
            // started it, the more (healHigh a second from healHighFrom of it up, healLow from flat). Begun on a flat battery
            // it's a medical scan: it keeps healing for as long as he holds it, full battery or not.
            if (m.rechargeFrom >= 0 && def.battery != null)
            {
                if (f.stateFrame == 1)
                {
                    f.scanning = f.battery <= 0;
                    double full = Math.Max(1e-6, m.rechargeHealHighFrom * def.battery.max);
                    double perSecond = m.rechargeHealLow > 0 || m.rechargeHealHigh > 0
                        ? m.rechargeHealLow + (m.rechargeHealHigh - m.rechargeHealLow) * Math.Min(1, f.battery / full)
                        : (f.scanning ? m.rechargeHeal * 60 : 0);
                    f.healRate = perSecond / 60;
                    if (f.scanning) w.events.Add(new SimEvent { type = "scanStart", port = f.port, x = f.x, y = f.y + def.height }); // (his medical scan: view only)
                }
                if (f.stateFrame >= m.rechargeFrom && f.stateFrame <= m.rechargeTo)
                {
                    bool wasFull = f.battery >= def.battery.max;
                    f.battery = Math.Min(def.battery.max, f.battery + m.rechargeRate);
                    if (!wasFull && f.battery >= def.battery.max) w.events.Add(new SimEvent { type = "batteryFull", port = f.port, x = f.x, y = f.y + def.height });
                    // (healing only while it charges: once full it stops, unless it's a scan)
                    if (f.healRate > 0 && f.percent > 0 && (f.scanning || !wasFull))
                    {
                        f.percent = Math.Max(0, f.percent - f.healRate);
                        if (f.stateFrame % 10 == 0) w.events.Add(new SimEvent { type = "heal", port = f.port, x = f.x, y = f.y + def.height * 0.7 });
                    }
                }
            }
            // Jack's reload: held on the ground through the reload window long enough, his flintlock's loaded again ("reload")
            // and the move winds down; let go (or off the ground) and it's lost
            if (m.reloadFrom >= 0 && def.pistol != null)
            {
                if (f.stateFrame == 1) f.reloadHeld = 0;
                if (f.stateFrame >= m.reloadFrom && f.stateFrame <= m.reloadTo && f.Held(Btn.Special) && f.grounded && f.reloadHeld >= 0)
                {
                    if (++f.reloadHeld >= def.pistol.reload)
                    {
                        f.reloadHeld = -1;
                        f.bullets = def.pistol.shots;
                        f.stateFrame = m.reloadTo + 1;
                        w.events.Add(new SimEvent { type = "reload", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
                    }
                }
                else if (f.stateFrame >= m.reloadFrom && f.stateFrame <= m.reloadTo && f.reloadHeld >= 0)
                {
                    // not held (a tap: just the click), or let go: it winds down from the end of the window
                    if (f.reloadHeld > 0) w.events.Add(new SimEvent { type = "reloadCancel", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
                    f.reloadHeld = -1;
                    f.stateFrame = m.reloadTo + 1;
                }
            }
            // A held special (WALL-E's extinguisher): while the button's held it keeps going round its loop, up to holdMax
            // (Baymax's recharge stops once he's full, unless it's a scan: that heals for as long as he holds it)
            if (m.holdTo > 0)
            {
                if (f.stateFrame == 1) f.loopFrames = 0;
                bool charged = m.rechargeFrom >= 0 && def.battery != null && !f.scanning && f.battery >= def.battery.max;
                bool focusing = m.focusFrom < 0 || def.soul == null || f.soul >= def.soul.cost - 1e-9; // Focus goes round again only with the SOUL for it
                if (f.stateFrame >= m.holdTo && f.Held(Btn.Special) && f.loopFrames < m.holdMax && (m.reloadFrom < 0 || f.reloadHeld >= 0) && (m.drinkFrom < 0 || def.jug == null || f.jug > 0) && !charged && focusing)
                {
                    f.loopFrames += m.holdTo - m.holdFrom;
                    f.stateFrame = m.holdFrom;
                    f.hitVictims.Clear(); // its hits land again each time round
                    if (m.focusFrom >= 0 && def.soul != null) f.focusLeft = def.soul.cost; // another Focus: the next spell's worth drains in
                }
            }
            // Jake's spray can held down: its colour moves on now and then
            if (m.paintCycle && def.paint != null)
            {
                int ran = f.loopFrames + f.stateFrame;
                if (ran > 1 && (ran - 1) % Math.Max(1, def.paint.every) == 0) NextPaint(w, f, def);
            }
            // ...blowing other people's projectiles along in front of him
            if (m.blowFrom >= 0 && f.stateFrame >= m.blowFrom && f.stateFrame <= m.blowTo)
            {
                double bx = f.x + m.blowX * f.facing, by = f.y + m.blowY;
                foreach (var p in w.projectiles)
                    if (p.owner != f.port && SimMath.Hypot(p.x - bx, p.y - by) <= m.blowR) p.vx += m.blowPush * f.facing;
            }
            // Donny's parachute: an up smash (Attack with the stick up, or the right stick up) drops his grenade, once a ride
            if (m.dropProj != null)
            {
                if (f.stateFrame == 1) f.dropped = false;
                bool upSmash = (f.Buffered(BI.Attack) && Ly(f) >= Mech.STICK_TILT) || (f.cAge <= Mech.BUFFER_FRAMES && f.cDirY > 0);
                if (upSmash && !f.dropped)
                {
                    f.Consume(BI.Attack);
                    f.cAge = Fighter.NEVER;
                    f.dropped = true;
                    Projectiles.Spawn(w, f, def.MoveOwner(f.move), m.dropProj, m.dropX, m.dropY);
                }
            }
            // steerBase: drift forward with the stick neutral (Rick's portal sneak goes a little way on its own)
            // steerFace (Baymax's flight): the stick picks the way (neutral: on the way he faces), and he turns to face it
            if (m.steerFrom >= 0 && f.stateFrame >= m.steerFrom && f.stateFrame <= m.steerTo)
            {
                if (m.steerFace)
                {
                    double sx = Math.Abs(Lx(f)) >= Mech.STICK_DEADZONE ? Lx(f) : f.facing;
                    f.vx = SimMath.Approach(f.vx, sx * m.steerSpeed, m.steerAccel);
                    if (Math.Abs(f.vx) > 0.3 && SimMath.Sign(f.vx) != f.facing) f.facing = SimMath.Sign(f.vx);
                }
                else f.vx = SimMath.Approach(f.vx, Lx(f) * m.steerSpeed + m.steerBase * f.facing, m.steerAccel);
            }
            // Swim: head toward the stick in any direction (straight up with it neutral).
            if (m.swimFrom >= 0 && f.stateFrame >= m.swimFrom && f.stateFrame <= m.swimTo)
            {
                double sx = Lx(f), sy = Ly(f), mag = SimMath.Hypot(sx, sy);
                if (mag < Mech.STICK_DEADZONE) { sx = m.swimLevel ? f.facing * 0.6 : 0; sy = m.swimLevel ? 0 : 1; } // (a plane keeps on ahead)
                else { sx /= mag; sy /= mag; }
                if (Math.Abs(sx) > 0.3) f.facing = SimMath.Sign(sx);
                f.vx = SimMath.Approach(f.vx, sx * m.swimSpeed, m.swimAccel);
                f.vy = SimMath.Approach(f.vy, sy * m.swimSpeed, m.swimAccel);
                // the body leans head-first along the way he's actually moving
                // (a plane: its nose along it, level when it flies straight ahead)
                if (SimMath.Hypot(f.vx, f.vy) > 0.3) f.swimLean = TurnToward(f.swimLean, SimMath.Atan2(f.vx, f.vy) - (m.swimLevel ? f.facing * Math.PI / 2 : 0), SWIM_TURN);
            }
            else if (m.swimFrom >= 0 && f.stateFrame > m.swimTo) f.swimLean = TurnToward(f.swimLean, 0, SWIM_TURN);
            IcePath(w, f, m);
            // Held rise (Frozone's mist): holding the special burns mist and lifts him, faster the longer
            // it's held; let go and he falls (the speed bleeds off), press again to carry on, until the
            // mist runs out. Tap, hold, tap... however the player likes.
            // WALL-E's compactor: pulls opponents and items in
            if (m.suck != null && f.stateFrame >= m.suck.from && f.stateFrame <= m.suck.to) w.Suck(f, def, m.suck);
            if (m.thrust != null && f.stateFrame >= m.thrust.from && f.stateFrame <= m.thrust.to)
            {
                var t = m.thrust;
                if (f.stateFrame == t.from) { f.thrustFuel = t.fuel; f.thrustV = t.v0; }
                f.thrusting = (t.auto || (t.holdUp ? Ly(f) >= Mech.STICK_TILT : f.Held(Btn.Special))) && f.thrustFuel > 0;
                if (f.thrusting)
                {
                    f.thrustFuel--;
                    f.gravityMult = 0;
                    // each popped balloon takes its share of the lift away
                    double lift = m.balloonCount > 0 ? (double)f.balloons / m.balloonCount : 1;
                    f.vy = SimMath.Approach(f.vy, f.thrustV * lift, 0.5); // catches a fall quickly, then lifts
                    f.thrustV = Math.Min(t.vmax, f.thrustV + t.accel);
                    if (t.fx != null && f.thrustFuel % Math.Max(1, t.every) == 0)
                        w.events.Add(new SimEvent { type = t.fx, port = f.port, x = f.x, y = f.y, dx = 0, dy = -4 });
                }
                else
                {
                    // let go: he falls (the speed bleeds off); under balloons he settles into a slow drift down
                    if (m.balloonCount > 0 && f.balloons > 0)
                    {
                        f.gravityMult = 0;
                        f.vy = SimMath.Approach(f.vy, -0.9, 0.35);
                    }
                    else f.gravityMult = 1;
                    f.thrustV = Math.Max(t.v0, f.thrustV - t.accel * 3);
                    if (f.thrustFuel <= 0) f.stateFrame = t.to; // out of mist: wind down from here
                }
            }
            else if (m.thrust != null) f.thrusting = false;
            if (f.stateFrame >= m.total)
            {
                string next = Then(f, def, m);
                if (next != null) f.EnterState(FState.SPECIAL, next, true);
                else if (m.helpless && !f.grounded)
                {
                    f.helplessLanding = m.landingLag ?? 20;
                    f.EnterState(FState.FALL_SPECIAL);
                }
                else ToIdleOrAir(f);
            }
        }

        const double SWIM_TURN = 10 * Math.PI / 180; // most the swim lean turns per frame

        // Angle a moved toward b (radians) by at most step, the short way round.
        static double TurnToward(double a, double b, double step)
        {
            double d = b - a;
            while (d > Math.PI) d -= 2 * Math.PI;
            while (d < -Math.PI) d += 2 * Math.PI;
            double r = a + Math.Max(-step, Math.Min(step, d));
            while (r > Math.PI) r -= 2 * Math.PI;
            while (r <= -Math.PI) r += 2 * Math.PI;
            return r;
        }

        // Weapon wheel (Rick's gun, like Shulk's Monado Arts): tap B to fire the selected
        // shot type. Keep B held to open the wheel: the stick picks a shot type (up /
        // left / right / down) and releasing B closes it without firing. Each shot uses
        // some of its type's charge; with too little left it just clicks.
        // Returns true when it handled this frame.
        static bool WeaponWheel(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            if (f.subState == 1)
            {
                PickShot(w, f, def);
                if (f.Held(Btn.Special))
                {
                    f.stateFrame = m.wheelFrame; // hold here while the wheel is open
                    return true;
                }
                w.events.Add(new SimEvent { type = "wheelClose", port = f.port, x = f.x, y = f.y, shot = f.shot });
                ToIdleOrAir(f);
                return true;
            }
            if (f.stateFrame < m.wheelFrame) return false;
            if (f.Held(Btn.Special))
            {
                // still held: the wheel opens a few frames later (wheelHold), so a slightly long tap
                // still fires instead of opening it
                if (f.stateFrame < m.wheelFrame + m.wheelHold) return true;
                f.subState = 1;
                f.stateFrame = m.wheelFrame;
                w.events.Add(new SimEvent { type = "wheelOpen", port = f.port, x = f.x, y = f.y, shot = f.shot });
                return true;
            }
            var s = def.shots[f.shot];
            if (f.ammo[f.shot] < s.cost)
            {
                w.events.Add(new SimEvent { type = "shotEmpty", port = f.port, x = f.x, y = f.y, shot = f.shot });
                f.EnterState(FState.SPECIAL, Rel(f.move, m.wheelEmpty));
                return true;
            }
            f.ammo[f.shot] = Math.Max(0, f.ammo[f.shot] - s.cost);
            f.EnterState(FState.SPECIAL, Rel(f.move, s.move));
            return true;
        }

        static void PickShot(SimWorld w, Fighter f, CharacterDef def)
        {
            double x = Lx(f), y = Ly(f);
            if (SimMath.Hypot(x, y) < 0.5) return;
            string dir = Math.Abs(y) >= Math.Abs(x) ? (y > 0 ? "up" : "down") : x > 0 ? "right" : "left";
            int i = def.shots.FindIndex(s => s.dir == dir);
            if (i < 0 || i == f.shot) return;
            f.shot = i;
            w.events.Add(new SimEvent { type = "shotPick", port = f.port, x = f.x, y = f.y, shot = i });
        }

        // Po's firework chair goes off (it touched someone or the stage, or its fuse ran out): the
        // explosion appears where he is, he pops up a little and drops helpless.
        public static void Boom(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            double by = f.y + def.height * 0.35;
            var own = def.MoveOwner(f.move); // whose chair it is (the crewmate's copy blows up Po's)
            if (m.boom.proj != null && own.projectiles.TryGetValue(m.boom.proj, out var pd))
            {
                Projectiles.SpawnAt(w, f.port, own.id, m.boom.proj, f.x, by, f.facing, root: f.CopyId);
                w.events.Add(new SimEvent { type = "explode", port = f.port, x = f.x, y = by, r = pd.explode > 0 ? pd.explode : pd.r });
            }
            f.vx *= 0.5;
            f.vy = Math.Max(f.vy, 1.5);
            f.gravityMult = 1;
            if (f.grounded)
            {
                f.landLag = m.landingLag ?? 20;
                f.EnterStateDeferred(FState.LANDING);
            }
            else
            {
                f.helplessLanding = m.landingLag ?? 20;
                f.EnterStateDeferred(FState.FALL_SPECIAL);
            }
        }

        // Is this move's blast armed right now (Po's chair in flight)?
        public static bool BoomLive(Fighter f, MoveDef m) =>
            f.state == FState.SPECIAL && m != null && m.boom != null && f.stateFrame >= m.boom.from && f.stateFrame < m.boom.to;

        // Frozen solid (freeze ray): can't act; mashing buttons or wiggling the stick
        // breaks out sooner. Falls if frozen in the air.
        static void FROZEN(SimWorld w, Fighter f, CharacterDef def)
        {
            f.driftMult = 0;
            if (f.grounded) f.vx = SimMath.Approach(f.vx, 0, def.traction);
            if (Array.IndexOf(f.buf, 0) >= 0 || f.smashXAge == 0 || f.smashYAge == 0) f.subState -= 3;
            if (f.stateFrame >= f.subState)
            {
                w.Emit("thaw", f);
                ToIdleOrAir(f);
            }
        }

        // Hanging from a parachute (Perry's up throw): it lifts them quickly (chuteRise over 30 frames, easing out),
        // then they drift down slowly, steering left / right. Every button press or stick flick takes one
        // off chuteMash; at 0 (or after 6 s) they're free (falling, with their jumps). Landing ends it.
        static void CHUTE(SimWorld w, Fighter f, CharacterDef def)
        {
            const int rise = 30;
            f.gravityMult = 0;
            f.driftMult = 0;
            if (f.stateFrame <= rise)
            {
                // fast at first, easing to a stop at the top: exactly chuteRise up over the rise
                f.vx = 0;
                f.vy = 2 * f.chuteRise / rise * (1 - (f.stateFrame - 0.5) / rise);
            }
            else
            {
                f.vy = SimMath.Approach(f.vy, -0.7, 0.2);
                f.vx = SimMath.Approach(f.vx, Lx(f) * 1.4, 0.15);
            }
            if (Array.IndexOf(f.buf, 0) >= 0 || f.smashXAge == 0 || f.smashYAge == 0) f.chuteMash--;
            if (f.chuteMash <= 0 || f.stateFrame >= 360)
            {
                for (int i = 0; i < f.buf.Length; i++) f.buf[i] = Fighter.NEVER; // the escaping presses don't also act
                f.gravityMult = 1;
                f.jumpsUsed = System.Math.Min(f.jumpsUsed, 1);
                f.EnterState(FState.AIR);
                w.events.Add(new SimEvent { type = "chuteOff", port = f.port, x = f.x, y = f.y + def.height });
            }
        }

        // Buried up to the waist (the Lego man's down throw): stuck where they stand until the time runs out or
        // they mash free (more presses at a higher percent); a hit knocks them out (ApplyDamage), and so does
        // the floor going away.
        static void BURIED(SimWorld w, Fighter f, CharacterDef def)
        {
            f.vx = f.vy = 0;
            f.driftMult = 0;
            if (Array.IndexOf(f.buf, 0) >= 0 || f.smashXAge == 0 || f.smashYAge == 0) f.chuteMash--;
            bool free = f.chuteMash <= 0 || --f.subState <= 0;
            if (!f.grounded || free)
            {
                for (int i = 0; i < f.buf.Length; i++) f.buf[i] = Fighter.NEVER; // the escaping presses don't also act
                f.pinned = false;
                if (f.grounded)
                {
                    // popped out with a little hop
                    f.grounded = false;
                    f.groundId = -1;
                    f.vy = 2.6;
                }
                f.EnterState(FState.AIR);
                w.events.Add(new SimEvent { type = "unbury", port = f.port, x = f.x, y = f.y });
            }
        }

        static void REBOUND(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame >= f.subState) ToIdleOrAir(f);
        }

        // =========================================================================
        // Shield & dodges
        // =========================================================================
        static void SHIELD(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame == 1) w.Emit("shieldOn", f);
            if (f.Buffered(BI.Jump))
            {
                f.Consume(BI.Jump);
                StartJumpSquat(f, false);
                return;
            }
            // up special out of shield; the Knight's Focus (special, not up, with the shield held)
            if (f.Buffered(BI.Special) && (Ly(f) >= Mech.STICK_TILT || def.focus != null))
            {
                f.Consume(BI.Special);
                if (DoSpecial(w, f, def)) return;
            }
            // (just out of shieldstun it's held a few frames more first: subState, the frame it can be let go / grabbed out of)
            bool locked = f.stateFrame < f.subState;
            if (!def.noGrab && !locked && (f.Consume(BI.Grab) || f.Consume(BI.Attack)))
            {
                f.EnterState(FState.GRAB, Gear(f, "grab"));
                return;
            }
            int sx = SmashX(f, 1), sy = SmashY(f, 1);
            if (sx == 0) sx = PressX(f);
            if (sy == 0) sy = PressY(f);
            if (sy < 0 && OnPlatform(w, f)) { DropThroughPlatform(w, f); return; }
            if (sx != 0) { StartRoll(f, sx); return; }
            if (sy < 0) { StartSpotDodge(f); return; }
            f.shieldHP -= Mech.SHIELD_DEPLETE;
            if (f.shieldHP <= 0) { ShieldBreak(w, f); return; }
            if (!f.Held(Btn.Shield) && f.stateFrame >= Mech.SHIELD_MIN_HOLD && !locked)
            {
                f.EnterState(FState.SHIELD_DROP); // letting go opens the parry window (the view only shows a parry that catches a blow)
            }
        }

        public static void ShieldBreak(SimWorld w, Fighter f)
        {
            f.shieldHP = 0;
            f.grounded = false;
            f.groundId = -1;
            // (times MOVEMENT_PACE squared: under the slower gravity it stays up as long as ever, so the 5 s stun keeps its dizzy part)
            f.vy = Mech.SHIELD_BREAK_VY * Mech.MOVEMENT_PACE * Mech.MOVEMENT_PACE;
            f.vx = 0;
            f.EnterStateDeferred(FState.SHIELD_BREAK);
            w.Emit("shieldBreak", f);
        }

        // Out of shieldstun the shield stays up SHIELD_STUN_LOCK frames more, let go or not, before it can be dropped or
        // grabbed out of (a jump or an up special out of shield come out at once); then a let-go shield drops (and can parry).
        static void SHIELD_STUN(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame > f.subState)
            {
                f.EnterState(FState.SHIELD);
                f.stateFrame = (int)Mech.SHIELD_MIN_HOLD; // (no tap hold again, no going-up flash)
                f.subState = f.stateFrame + (int)Mech.SHIELD_STUN_LOCK;
            }
        }

        // Letting go of the shield: SHIELD_DROP_FRAMES frames, the first PARRY_WINDOW of them a perfect shield (Combat.IsParrying),
        // the rest open. A jump cancels it at any point.
        static void SHIELD_DROP(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.Buffered(BI.Jump))
            {
                f.Consume(BI.Jump);
                StartJumpSquat(f, false);
                return;
            }
            if (f.stateFrame > Mech.SHIELD_DROP_FRAMES) f.EnterState(FState.IDLE);
        }

        // A parry's freeze is its hitlag (Combat.ApplyParry); they can act on the frame it ends, with whatever they buffered
        // during it (Fighter.ProcessInput holds the buffer while it lasts).
        static void PARRY(SimWorld w, Fighter f, CharacterDef def)
        {
            ToIdleOrAir(f);
        }

        static void SHIELD_BREAK(SimWorld w, Fighter f, CharacterDef def) => f.driftMult = 0;

        static void DIZZY(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame >= f.subState)
            {
                if (f.sunk > 0 && f.grounded) { f.EnterState(FState.GETUP); return; } // (flat on the floor since Morana let go)
                if (f.choking) { ToIdleOrAir(f); return; }
                f.shieldHP = Mech.SHIELD_MAX;
                if (f.passedOut) // Po wakes up from passing out with some energy back
                {
                    f.passedOut = false;
                    if (def.stamina != null) f.stamina = Math.Max(f.stamina, def.stamina.wake);
                    w.Emit("wake", f);
                }
                f.EnterState(FState.IDLE);
            }
        }

        static void SPOT_DODGE(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = Mech.SPOTDODGE;
            int total = d.total + DodgeStaleFrames(f);
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            f.vx = 0;
            // Ultimate: ground attacks and specials can come out a few frames early.
            if (f.stateFrame >= total - d.cancel && TryGroundActions(w, f, def, "dodge")) return;
            if (f.stateFrame >= total)
            {
                if (f.Held(Btn.Shield)) f.EnterState(FState.SHIELD);
                else f.EnterState(FState.IDLE);
            }
        }

        static void RollMotion(Fighter f, int total, double distance, int dir, int startFrame = 3)
        {
            int moveFrames = Math.Max(1, total - startFrame - 6);
            if (f.stateFrame >= startFrame && f.stateFrame < startFrame + moveFrames) f.vx = (dir * distance) / moveFrames;
            else f.vx = 0;
            f.noFriction = true;
        }

        static void ROLL(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = f.subState == f.facing ? Mech.ROLL : Mech.ROLL_BACK; // forward rolls are quicker
            int total = d.total + DodgeStaleFrames(f);
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            RollMotion(f, total, d.distance * def.dodgeScale, f.subState, 4);
            // (MOVEMENT presets with ROLL_JUMP_CANCEL: a jump out of the roll's back half, keeping some of its speed: the
            // "dodge jump" that keeps movement flowing)
            if (Mech.ROLL_JUMP_CANCEL > 0 && f.stateFrame >= Mech.ROLL_JUMP_CANCEL && f.stateFrame > d.intB && f.Buffered(BI.Jump))
            {
                f.Consume(BI.Jump);
                f.facing = -f.subState;
                StartJumpSquat(f, false);
                return;
            }
            if (f.stateFrame >= total)
            {
                f.facing = -f.subState;
                if (f.Held(Btn.Shield)) f.EnterState(FState.SHIELD);
                else f.EnterState(FState.IDLE);
            }
        }

        // =========================================================================
        // Damage, tumble, knockdown, tech
        // =========================================================================
        static void HITSTUN(SimWorld w, Fighter f, CharacterDef def)
        {
            f.hitstun--;
            if (!f.grounded && f.tumble)
            {
                // (a sped-up launch is measured at its plain speed: the cancel opens at the same point of the arc)
                double speed = SimMath.Hypot(f.kbx, f.kby) / f.launchScale;
                if (speed < Mech.HITSTUN_CANCEL_SPEED)
                {
                    if (f.hitstun <= Mech.HITSTUN_AIRDODGE_CANCEL && !f.airdodgeUsed && f.Buffered(BI.Shield))
                    {
                        f.Consume(BI.Shield);
                        f.EnterState(FState.AIR_DODGE);
                        return;
                    }
                    if (f.hitstun <= Mech.HITSTUN_AERIAL_CANCEL && (f.Buffered(BI.Attack) || f.Buffered(BI.Special)))
                    {
                        if (TryAirActions(w, f, def, false, true, false)) return;
                    }
                }
            }
            if (f.hitstun <= 0)
            {
                if (f.grounded) f.EnterState(FState.IDLE);
                else if (f.tumble) f.EnterState(FState.TUMBLE);
                else f.EnterState(FState.AIR);
            }
        }

        static void TUMBLE(SimWorld w, Fighter f, CharacterDef def)
        {
            if (TryAirActions(w, f, def)) return;
            CheckFastFall(f);
        }

        static void KNOCKDOWN(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame == 1) { f.downFaceDown = f.vx * f.facing > 0.05; f.downTrip = f.tripped; } // (sliding the way he faces: down on his front)
            f.vx = SimMath.Approach(f.vx, 0, def.traction);
            if (f.stateFrame >= Mech.KNOCKDOWN_BOUNCE) f.EnterState(FState.DOWN_WAIT);
        }

        static void DOWN_WAIT(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.Consume(BI.Attack) || f.Consume(BI.Special)) { StartGroundAttack(f, GetupAttack(f, def)); return; }
            double x = Lx(f);
            if (Math.Abs(x) >= Mech.STICK_TILT)
            {
                f.EnterState(FState.GETUP_ROLL);
                f.subState = SimMath.Sign(x);
                f.tripped = false;
                return;
            }
            if (Ly(f) >= Mech.STICK_TILT || f.Consume(BI.Jump) || f.Consume(BI.Shield) || f.stateFrame >= Mech.KNOCKDOWN_WAIT_MAX)
            {
                f.EnterState(FState.GETUP);
                f.tripped = false;
            }
        }

        static void GETUP(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = Mech.GETUP;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            if (f.stateFrame >= d.total) f.EnterState(FState.IDLE);
        }

        static void GETUP_ROLL(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = Mech.GETUP_ROLL;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            RollMotion(f, d.total, d.distance * def.dodgeScale, f.subState, 2);
            if (f.stateFrame >= d.total)
            {
                f.facing = -f.subState;
                f.EnterState(FState.IDLE);
            }
        }

        static void TECH(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = Mech.TECH_INPLACE;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            f.vx = 0;
            if (f.stateFrame >= d.total) f.EnterState(FState.IDLE);
        }

        static void TECH_ROLL(SimWorld w, Fighter f, CharacterDef def)
        {
            var d = Mech.TECH_ROLL;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            RollMotion(f, d.total, d.distance * def.dodgeScale, f.subState, 2);
            if (f.stateFrame >= d.total) f.EnterState(FState.IDLE);
        }

        // =========================================================================
        // Ledge
        // =========================================================================
        static void HangPosition(CharacterDef def, Ledge L, out double x, out double y)
        {
            x = L.x + L.side * def.ledgeHangX;
            y = L.y - def.ledgeHangY;
        }

        public static void GrabLedge(SimWorld w, Fighter f, CharacterDef def, int ledgeIndex)
        {
            var L = w.Stage.ledges[ledgeIndex];
            int owner = w.ledgeOwner[ledgeIndex];
            if (owner >= 0 && owner != f.port)
            {
                var o = w.fighters[owner];
                ReleaseLedge(w, o);
                o.x = L.x + L.side * (GameData.Character(o).ledgeHangX + 2);
                o.vx = L.side * 0.9;
                o.vy = 1.2;
                o.grounded = false;
                o.ledgeRegrabLock = (int)(Mech.LEDGE_TRUMP_FRAMES + 20);
                o.intangible = 0;
                o.EnterStateDeferred(FState.LEDGE_TRUMPED);
                w.Emit("trump", o);
            }
            w.ledgeOwner[ledgeIndex] = f.port;
            f.ledgeId = ledgeIndex;
            f.stats.ledgeGrabs++;
            HangPosition(def, L, out f.x, out f.y);
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.facing = -L.side;
            f.grounded = false;
            f.groundId = -1;
            f.fastFalling = false;
            f.tumble = false;
            f.jumpsUsed = 1;
            f.airdodgeUsed = false;
            f.airdodges = 0;
            f.usedAir.Clear();
            f.hoverUsed = 0;
            if (f.ledgeFresh)
            {
                f.intangible = (int)Mech.LEDGE_INTANGIBLE_FIRST;
                f.ledgeFresh = false;
            }
            f.EnterStateDeferred(FState.LEDGE_CATCH);
            w.Emit("ledge", f);
        }

        public static void ReleaseLedge(SimWorld w, Fighter f)
        {
            if (f.ledgeId >= 0 && w.ledgeOwner[f.ledgeId] == f.port) w.ledgeOwner[f.ledgeId] = -1;
            f.ledgeId = -1;
        }

        static void LedgeDrop(SimWorld w, Fighter f, CharacterDef def)
        {
            var L = w.Stage.ledges[f.ledgeId];
            ReleaseLedge(w, f);
            f.x = L.x + L.side * (def.ledgeHangX + 1);
            f.vx = 0;
            f.vy = 0;
            f.ledgeRegrabLock = (int)Mech.LEDGE_REGRAB_LOCK;
            f.EnterState(FState.AIR);
        }

        static void LEDGE_CATCH(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame >= Mech.LEDGE_CATCH_FRAMES) f.EnterState(FState.LEDGE_HANG);
        }

        static void LEDGE_HANG(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.ledgeId < 0) { f.EnterState(FState.AIR); return; }
            double hangTotal = f.stateFrame + Mech.LEDGE_CATCH_FRAMES;
            if (hangTotal > Mech.LEDGE_HANG_MAX) { LedgeDrop(w, f, def); return; }
            if (f.Consume(BI.Jump)) { f.EnterState(FState.LEDGE_JUMP); return; }
            if (f.Consume(BI.Attack) || f.Consume(BI.Special)) { f.EnterState(FState.LEDGE_GETUP, "ledgeAttack"); return; }
            if (f.Consume(BI.Shield) || f.Consume(BI.Grab)) { f.EnterState(FState.LEDGE_ROLL); return; }
            double x = Lx(f), y = Ly(f);
            if (Math.Abs(x) < Mech.STICK_TILT && Math.Abs(y) < Mech.STICK_TILT) f.subState = 1;
            if (f.subState != 1) return;
            bool toward = SimMath.Sign(x) == f.facing && Math.Abs(x) >= Mech.STICK_TILT;
            bool away = SimMath.Sign(x) == -f.facing && Math.Abs(x) >= Mech.STICK_TILT;
            if (y <= -Mech.STICK_TILT || away) { LedgeDrop(w, f, def); return; }
            if (toward || y >= Mech.STICK_TILT) f.EnterState(FState.LEDGE_GETUP);
        }

        static void Climb(SimWorld w, Fighter f, CharacterDef def, Ledge L, int riseFrames, double inward)
        {
            HangPosition(def, L, out double hx, out double hy);
            double topX = L.x - L.side * (def.ecbW + 1);
            if (f.stateFrame <= riseFrames)
            {
                double t = (double)f.stateFrame / riseFrames;
                f.x = hx + (topX - hx) * t;
                f.y = hy + (L.y - hy) * Math.Min(1, t * 1.3);
            }
            else
            {
                if (!f.grounded)
                {
                    f.grounded = true;
                    f.groundId = w.Stage.surfaces.FindIndex(s => s.solid && s.solidIndex == L.solidIndex);
                    f.y = L.y;
                    ReleaseLedge(w, f);
                }
                f.x += inward * -L.side;
                f.y = L.y;
            }
        }

        static Ledge LedgeForClimb(SimWorld w, Fighter f) => w.Stage.ledges[f.ledgeId >= 0 ? f.ledgeId : f.subState];

        static void LEDGE_GETUP(SimWorld w, Fighter f, CharacterDef def)
        {
            var L = LedgeForClimb(w, f);
            if (f.stateFrame == 1) f.subState = f.ledgeId;
            var m = MoveOf(f);
            var d = m != null ? Mech.LEDGE_ATTACK : Mech.LEDGE_GETUP;
            int total = m != null ? m.total : d.total;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            Climb(w, f, def, L, d.rise, m != null ? 0.2 : 0.35);
            if (f.stateFrame >= total)
            {
                if (!f.grounded) Climb(w, f, def, L, 0, 0);
                f.EnterState(FState.IDLE);
            }
        }

        static void LEDGE_ROLL(SimWorld w, Fighter f, CharacterDef def)
        {
            var L = LedgeForClimb(w, f);
            if (f.stateFrame == 1) f.subState = f.ledgeId;
            var d = Mech.LEDGE_ROLL;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            int rollFrames = d.total - d.rise - 6;
            double speed = f.stateFrame > d.rise && f.stateFrame <= d.rise + rollFrames ? d.distance * def.dodgeScale / rollFrames : 0;
            Climb(w, f, def, L, d.rise, speed);
            if (f.stateFrame >= d.total)
            {
                if (!f.grounded) Climb(w, f, def, L, 0, 0);
                f.EnterState(FState.IDLE);
            }
        }

        static void LEDGE_JUMP(SimWorld w, Fighter f, CharacterDef def)
        {
            var L = LedgeForClimb(w, f);
            if (f.stateFrame == 1) f.subState = f.ledgeId;
            var d = Mech.LEDGE_JUMP;
            if (d.InWindow(f.stateFrame)) f.iframe = true;
            HangPosition(def, L, out double hx, out double hy);
            double t = Math.Min(1, (double)f.stateFrame / d.total);
            f.x = hx + (L.x - L.side * 2 - hx) * t;
            f.y = hy + (L.y + 3 - hy) * t;
            if (f.stateFrame >= d.total)
            {
                ReleaseLedge(w, f);
                f.vy = def.fullHop * 0.95;
                f.vx = Lx(f) * def.airSpeed;
                f.jumpsUsed = 1;
                f.ledgeRegrabLock = 10;
                w.Emit("jump", f);
                f.EnterState(FState.AIR);
            }
        }

        static void LEDGE_TRUMPED(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame >= Mech.LEDGE_TRUMP_FRAMES) f.EnterState(FState.AIR);
        }

        // =========================================================================
        // Grabs & throws
        // =========================================================================
        public static Fighter Partner(SimWorld w, Fighter f) => f.grabPartner >= 0 ? w.fighters[f.grabPartner] : null;

        // Is an opponent of f's in front of him, within `range` (and not far above or below him)?
        static bool OpponentAhead(SimWorld w, Fighter f, double range)
        {
            double h = GameData.Character(f).height;
            foreach (var o in w.fighters)
            {
                if (o == f || !o.IsActive || o.team == f.team || o.state == FState.RESPAWN) continue;
                double dx = (o.x - f.x) * f.facing;
                if (dx > 0 && dx <= range && Math.Abs(o.y - f.y) < h) return true;
            }
            return false;
        }

        public static void HoldVictim(SimWorld w, Fighter f, Fighter v)
        {
            var vdef = GameData.Character(v);
            var def = GameData.Character(f);
            // held somewhere of his own (Crazy Dave's chomper has them in its mouth, Sassy in his hands), else just in front of him
            v.x = f.x + f.facing * HoldDistance(def, vdef);
            v.y = f.y + (def.holdAt != null ? def.holdAt.y + def.holdAt.vh * vdef.height : 0);
            // reeled in from where the grab caught them (eased in over MoveDef.reel frames: the Grappleshot, Sassy's pull)
            if (f.reelLeft > 0)
            {
                double k = f.reelLeft / (double)System.Math.Max(1, f.reelTotal);
                v.x += f.facing * f.reelDx * k * k;
                f.reelLeft--;
            }
            v.facing = -f.facing;
            v.vx = v.vy = v.kbx = v.kby = 0;
            v.heldPose = null;
            v.heldTilt = v.heldZ = 0;
            KeepClear(f, v, def, vdef, null);
        }

        // A held victim never goes through the one holding them (their bodies overlapping in a hold, a pummel, a throw's
        // path swinging them through his body): kept outside an ellipse round him, as wide as both bodies (their hurtboxes)
        // and as high as his shoulders, pushed out from his feet. A path running through him at floor height is carried
        // round the ellipse instead, over his head, so it never jumps from one side to the other. Breaker cutscene holds
        // (a victim hidden in a bag, carried off) are theirs to place.
        public static double BodyHalfWidth(CharacterDef d)
        {
            double hw = 0;
            foreach (var b in d.hurtboxes) hw = Math.Max(hw, Math.Max(Math.Abs(b.x1), Math.Abs(b.x2)) + b.r);
            return hw > 0 ? hw : d.ecbW * 0.5;
        }

        public static void KeepClear(Fighter f, Fighter v, CharacterDef def, CharacterDef vdef, string move)
        {
            if (def == null || vdef == null) return;
            if (move != null && move.StartsWith("breaker")) return;
            if (SimWorld.Crated(def, move)) return; // (into the crate on his back)
            double rx = Mech.GRAB_CLEAR_WIDTH * (BodyHalfWidth(def) + BodyHalfWidth(vdef));
            double ry = def.height * Mech.GRAB_CLEAR_HEIGHT;
            if (rx <= 0 || ry <= 0) return;
            double dx = (v.x - f.x) * f.facing, dy = v.y - f.y;
            if (dy + vdef.height <= 0 || dy >= ry) return; // under his feet or over his head: clear of him already
            double nx = dx / rx, ny = Math.Max(dy / ry, 0.02);
            double n = Math.Sqrt(nx * nx + ny * ny);
            if (n >= 1) return;
            v.x = f.x + f.facing * nx / n * rx;
            v.y = f.y + Math.Max(dy, ny / n * ry);
        }

        // How far in front of him a grabbed victim is held: where his own hold is (CharacterDef.holdAt), else just clear of him.
        public static double HoldDistance(CharacterDef def, CharacterDef vdef) => def.holdAt != null ? def.holdAt.x : def.ecbW + vdef.ecbW + 1.5;

        static void GRAB(SimWorld w, Fighter f, CharacterDef def)
        {
            var m = MoveOf(f);
            if (f.stateFrame == 1 && m != null && m.turn) f.facing = -f.facing;
            if (m != null && m.slide) f.tractionMult = 0.4;
            if (m != null) Reach(w, f, def, m, Mech.GRAB_REACH);
            // WALL-E's magnet hands: metal opponents (and loose items) get pulled in before the grab closes
            if (m != null && m.suck != null && f.stateFrame >= m.suck.from && f.stateFrame <= m.suck.to) w.Suck(f, def, m.suck);
            if (m != null) RunMoveEvents(w, f, def, m); // e.g. Aang's Air Pull gust
            if (m == null || f.stateFrame >= m.total) f.EnterState(FState.IDLE);
        }

        public static void ReleaseGrab(SimWorld w, Fighter f, Fighter v, bool push = true)
        {
            f.grabPartner = -1;
            if (v != null) v.grabPartner = -1;
            if (!push) return;
            f.EnterStateDeferred(FState.GRAB_RELEASE);
            f.vx = -f.facing * Mech.GRAB_RELEASE_PUSH * 0.6;
            if (v != null)
            {
                v.EnterStateDeferred(FState.GRAB_RELEASE);
                v.vx = f.facing * Mech.GRAB_RELEASE_PUSH;
                v.grounded = f.grounded;
                v.groundId = f.groundId;
            }
            w.Emit("grabRelease", f);
        }

        static void GRAB_HOLD(SimWorld w, Fighter f, CharacterDef def)
        {
            var v = Partner(w, f);
            if (v == null || v.state != FState.GRABBED)
            {
                f.grabPartner = -1;
                f.EnterState(FState.IDLE);
                return;
            }
            // the gorilla hoists whoever he grabs straight over his head (they stay grabbed: mashing still frees them)
            if (def.grabCarry != null && def.Move(def.grabCarry)?.carry != null)
            {
                EnterThrowMove(f, v, def, def.grabCarry);
                return;
            }
            HoldVictim(w, f, v);
            if (f.reelLeft > 0) return; // still reeling them in: no pummel or throw yet (and the hold doesn't run down)
            f.grabTimer--;
            if (f.grabTimer <= 0) { ReleaseGrab(w, f, v); return; }
            if (f.stateFrame < Mech.GRAB_ACTIONABLE) return;
            if (f.Consume(BI.Attack) || f.Consume(BI.Grab)) { f.EnterState(FState.PUMMEL, Gear(f, "pummel")); f.arm++; return; }
            double x = Lx(f), y = Ly(f);
            if (f.cAge <= Mech.BUFFER_FRAMES)
            {
                x = f.cDirX;
                y = f.cDirY;
                f.cAge = Fighter.NEVER;
            }
            string d = f.StickDir(x, y);
            if (d == "neutral") return;
            string id = d == "forward" ? "fthrow" : d == "back" ? "bthrow" : d == "up" ? "uthrow" : "dthrow";
            EnterThrowMove(f, v, def, Gear(f, id));
            if (MoveOf(f)?.carry != null) return; // (into Briggs's crate: still grabbed, so mashing gets them out)
            v.EnterStateDeferred(FState.THROWN);
        }

        static void PUMMEL(SimWorld w, Fighter f, CharacterDef def)
        {
            var v = Partner(w, f);
            var m = MoveOf(f);
            if (v == null) { f.EnterState(FState.IDLE); return; }
            HoldVictim(w, f, v);
            if (m.pummelFrame >= 0 && f.stateFrame == m.pummelFrame)
                w.pendingPummels.Add(new PendingPummel { attacker = f.port, victim = v.port, dmg = m.pummelDmg });
            if (f.stateFrame >= m.total)
            {
                int timer = f.grabTimer;
                f.EnterState(FState.GRAB_HOLD);
                f.stateFrame = (int)Mech.GRAB_ACTIONABLE;
                f.grabTimer = timer;
            }
            else f.grabTimer--;
        }

        static void THROW(SimWorld w, Fighter f, CharacterDef def)
        {
            var v = Partner(w, f);
            var m = MoveOf(f);
            if (m != null && m.carry != null) { Carry(w, f, def, m, v); return; }
            if (w.Pinned(f, def, v)) return; // Morana on top of them (Morana.cs)
            RunMoveEvents(w, f, def, m); // e.g. Buzz's jetpack blast on his up throw
            int release = m.throwData != null ? m.throwData.frame : int.MaxValue;
            if (v != null && f.stateFrame < release)
            {
                if (m.hold.Count > 0) HoldAt(f, v, m.hold, f.stateFrame);
                else HoldVictim(w, f, v);
            }
            if (v != null) v.heldPose = m.victimPose;
            // Throw sequences: hits on the held victim, mashing for more, then the next part.
            if (v != null)
            {
                foreach (var h in m.hits)
                    if (h.f == f.stateFrame) w.pendingPummels.Add(new PendingPummel { attacker = f.port, victim = v.port, dmg = h.dmg });
                if (m.mash && m.loopMax > 0 && f.buf[BI.Attack] == 0) f.loops = Math.Min(m.loopMax, f.loops + 1);
            }
            if (v != null && f.stateFrame == release)
            {
                w.pendingThrows.Add(new PendingThrow { attacker = f.port, victim = v.port, move = f.move, assisted = false });
                if (f.tideWith != 0) w.TideThrow(f, v.port);
            }
            if (f.stateFrame >= m.total)
            {
                if (v != null && m.throwData == null)
                {
                    if (m.loopMax > 0 && f.loops > 1)
                    {
                        f.loops--;
                        f.EnterState(FState.THROW, f.move, true);
                        return;
                    }
                    string then = Rel(f.move, m.then);
                    if (then != null && def.Move(then) != null)
                    {
                        EnterThrowMove(f, v, def, then, false, true);
                        return;
                    }
                    ReleaseGrab(w, f, v);
                    return;
                }
                f.grabPartner = -1;
                ToIdleOrAir(f); // a throw can end in the air (Perry's down throw: falling after the kick-off)
            }
        }

        // Carrying the grabbed opponent overhead (the gorilla): walk and hop with them, then throw. A flick of
        // the stick back or up (or the right stick any way) throws that way, before he turns to walk it; Attack /
        // Grab / Special throws forward, or overhead with the stick up. Held long enough, he throws them forward anyway; they
        // can still mash free (the grab timer) or be knocked out of his hands.
        static void Carry(SimWorld w, Fighter f, CharacterDef def, MoveDef m, Fighter v)
        {
            var c = m.carry;
            if (v == null || v.state != FState.GRABBED || v.grabPartner != f.port)
            {
                f.grabPartner = -1;
                ToIdleOrAir(f);
                return;
            }
            if (m.hold.Count > 0) HoldAt(f, v, m.hold, f.stateFrame);
            else HoldVictim(w, f, v);
            v.heldPose = m.victimPose;
            if (f.stateFrame <= 1 && def.briggs != null) f.grabTimer = SimWorld.CargoTime(def.briggs.cargo, v.percent); // (in his crate)
            f.grabTimer--;
            if (f.grabTimer <= 0)
            {
                if (def.briggs != null) w.CargoEscape(f, v);
                else ReleaseGrab(w, f, v);
                return;
            }
            if (f.stateFrame >= c.from)
            {
                string dir = null;
                if (f.cAge <= Mech.BUFFER_FRAMES)
                {
                    dir = f.cDirY > 0 ? "up" : f.cDirY < 0 && c.down != null ? "down" : f.cDirX == -f.facing ? "back" : "forward";
                    f.cAge = Fighter.NEVER;
                }
                else if (SmashY(f, 1) > 0) dir = "up";
                else if (c.down != null && SmashY(f, 1) < 0) dir = "down";
                else if (SmashX(f, 1) == -f.facing) dir = "back"; // (a push forward just walks on)
                else if (f.Consume(BI.Attack) || f.Consume(BI.Grab) || f.Consume(BI.Special)) dir = Ly(f) >= Mech.STICK_TILT ? "up" : c.down != null && Ly(f) <= -Mech.STICK_TILT ? "down" : "forward";
                else if (f.stateFrame >= c.max) dir = "forward";
                if (dir == "down" && !f.grounded) dir = null; // (there's nothing under him to go into)
                string id = dir == "up" ? c.up : dir == "down" ? c.down : dir == "back" ? c.back : dir == "forward" ? c.forward : null;
                if (id != null && def.Move(Rel(f.move, id)) != null)
                {
                    f.vx *= 0.3;
                    EnterThrowMove(f, v, def, Rel(f.move, id), false, true);
                    v.EnterStateDeferred(FState.THROWN);
                    return;
                }
            }
            // walking: the stick turns him and he lumbers along with them; Jump hops (from the ground)
            double x = Lx(f);
            bool walking = Math.Abs(x) >= Mech.STICK_WALK_MIN;
            if (walking && SimMath.Sign(x) != f.facing) f.facing = SimMath.Sign(x);
            f.vx = SimMath.Approach(f.vx, walking ? x * c.speed : 0, c.accel);
            f.noFriction = true;
            if (c.jump > 0 && f.grounded && f.Consume(BI.Jump))
            {
                f.grounded = false;
                f.groundId = -1;
                f.vy = c.jump;
                w.Emit("jump", f);
            }
        }

        // Starts a throw move on a held victim (or a counter grab: deferred, from outside the
        // state machine). A looping move sets how many times it repeats.
        public static void EnterThrowMove(Fighter f, Fighter v, CharacterDef def, string id, bool deferred = false, bool keepRoot = false)
        {
            var nm = def.Move(id);
            if (deferred) f.EnterStateDeferred(FState.THROW, id, keepRoot);
            else f.EnterState(FState.THROW, id, keepRoot);
            if (nm != null && nm.loopMax > 0)
            {
                int extra = nm.loopPerPercent > 0 ? (int)Math.Floor(v.percent / nm.loopPerPercent) : 0;
                f.loops = Math.Min(nm.loopMax, nm.loopBase + extra);
            }
        }

        // The held victim follows a path (x forward, y up from the thrower's feet), eased between keys.
        // Where someone's feet are with their throat at (x, y) of the holder's, tipped over by `tilt`: how far up their body it is, and how thick they lie, as shares of their height. (ChestOut: how far their chest is ahead of their feet, as a share of half their width.)
        const double ThroatUp = 0.67, LyingThick = 0.12, ChestOut = 0.3;
        static void ByTheNeck(double x, double y, double tilt, double vh, int faces, out double fx, out double fy)
        {
            double a = tilt * Math.PI / 180, s = SimMath.Sin(a), c = SimMath.Cos(a);
            fx = x - faces * s * ThroatUp * vh;
            fy = Math.Max(0, y - (c * ThroatUp + s * LyingThick) * vh);
        }

        static void HoldAt(Fighter f, Fighter v, List<HoldKey> keys, int frame)
        {
            // past a "stay" key they're left where they are (still held: no falling, no drifting)
            HoldKey at = null;
            foreach (var k in keys) if (k.f <= frame) at = k;
            if (at != null && at.stay)
            {
                v.vx = v.vy = v.kbx = v.kby = 0;
                return;
            }
            var a = keys[0];
            var b = keys[keys.Count - 1];
            for (int i = 0; i < keys.Count - 1; i++)
                if (frame >= keys[i].f && frame <= keys[i + 1].f) { a = keys[i]; b = keys[i + 1]; break; }
            double t = b.f > a.f ? SimMath.Clamp((double)(frame - a.f) / (b.f - a.f), 0, 1) : 1;
            if (frame < keys[0].f) t = 0;
            double vh = GameData.Character(v).height, ay = a.y + a.vh * vh, by = b.y + b.vh * vh;
            double was = v.x;
            double ax = a.x, bx = b.x, tilt = a.tilt + (b.tilt - a.tilt) * t;
            bool turned = t < 1 ? a.turned : b.turned;
            if (a.neck && b.neck)
            {
                ByTheNeck(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, tilt, vh, turned ? 1 : -1, out ax, out ay);
                ax -= (turned ? 1 : -1) * ChestOut * BodyHalfWidth(GameData.Character(v)) * ((a.chest ? 1 - t : 0) + (b.chest ? t : 0));
                bx = ax;
                by = ay;
            }
            else if (b.neck) ByTheNeck(b.x, b.y, b.tilt, vh, b.turned ? 1 : -1, out bx, out by); // (taken up off the floor)
            v.x = f.x + f.facing * (ax + (bx - ax) * t);
            v.y = f.y + ay + (by - ay) * t;
            v.facing = turned ? f.facing : -f.facing;
            v.heldTilt = tilt;
            v.heldZ = a.z + (b.z - a.z) * t;
            v.vx = v.vy = v.kbx = v.kby = 0;
            if (at != null && at.under) v.x = SimMath.Approach(was, v.x, 1.8); // (from wherever his body had kept them)
            else if (!b.neck) KeepClear(f, v, GameData.Character(f), GameData.Character(v), f.move);
        }

        static void GRABBED(SimWorld w, Fighter f, CharacterDef def)
        {
            var g = Partner(w, f);
            if (g == null) { ToIdleOrAir(f); return; }
            bool newButton = Array.IndexOf(f.buf, 0) >= 0;
            if (newButton || f.smashXAge == 0 || f.smashYAge == 0) g.grabTimer -= (int)Mech.GRAB_MASH_REDUCE;
        }

        static void THROWN(SimWorld w, Fighter f, CharacterDef def)
        {
            var g = Partner(w, f);
            if (g == null && f.stateFrame > 2) ToIdleOrAir(f);
        }

        static void GRAB_RELEASE(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.stateFrame >= Mech.GRAB_RELEASE_FRAMES) ToIdleOrAir(f);
        }

        // =========================================================================
        // Match states
        // =========================================================================
        static void RESPAWN(SimWorld w, Fighter f, CharacterDef def)
        {
            f.invincible = (int)Mech.RESPAWN_INVINCIBLE;
            bool anyBuf = false;
            foreach (int a in f.buf) if (a <= 1) anyBuf = true;
            bool anyInput = f.stateFrame > Mech.RESPAWN_MIN_WAIT && (Math.Abs(Lx(f)) > 0.5 || Math.Abs(Ly(f)) > 0.5 || anyBuf);
            if (anyInput || f.stateFrame >= Mech.RESPAWN_MAX_WAIT)
            {
                f.vy = 0;
                f.grounded = false;
                f.RefreshAirResources();
                f.jumpsUsed = 1;
                f.EnterState(FState.AIR);
                w.Emit("respawnLeave", f);
            }
        }

        static void Dispatch(SimWorld w, Fighter f, CharacterDef def)
        {
            switch (f.state)
            {
                case FState.IDLE: IDLE(w, f, def); break;
                case FState.WALK: WALK(w, f, def); break;
                case FState.DASH: DASH(w, f, def); break;
                case FState.RUN: RUN(w, f, def); break;
                case FState.RUN_TURN: RUN_TURN(w, f, def); break;
                case FState.SKID: SKID(w, f, def); break;
                case FState.TURN: TURN(w, f, def); break;
                case FState.CROUCH: CROUCH(w, f, def); break;
                case FState.JUMP_SQUAT: JUMP_SQUAT(w, f, def); break;
                case FState.LANDING: LANDING(w, f, def); break;
                case FState.AIR: AIR(w, f, def); break;
                case FState.FALL_SPECIAL: FALL_SPECIAL(w, f, def); break;
                case FState.ATTACK: ATTACK(w, f, def); break;
                case FState.AIR_ATTACK: AIR_ATTACK(w, f, def); break;
                case FState.SPECIAL: SPECIAL(w, f, def); break;
                case FState.REBOUND: REBOUND(w, f, def); break;
                case FState.SHIELD: SHIELD(w, f, def); break;
                case FState.SHIELD_STUN: SHIELD_STUN(w, f, def); break;
                case FState.SHIELD_DROP: SHIELD_DROP(w, f, def); break;
                case FState.SHIELD_BREAK: SHIELD_BREAK(w, f, def); break;
                case FState.DIZZY: DIZZY(w, f, def); break;
                case FState.SPOT_DODGE: SPOT_DODGE(w, f, def); break;
                case FState.ROLL: ROLL(w, f, def); break;
                case FState.AIR_DODGE: AIR_DODGE(w, f, def); break;
                case FState.PARRY: PARRY(w, f, def); break;
                case FState.HITSTUN: HITSTUN(w, f, def); break;
                case FState.TUMBLE: TUMBLE(w, f, def); break;
                case FState.KNOCKDOWN: KNOCKDOWN(w, f, def); break;
                case FState.DOWN_WAIT: DOWN_WAIT(w, f, def); break;
                case FState.GETUP: GETUP(w, f, def); break;
                case FState.GETUP_ROLL: GETUP_ROLL(w, f, def); break;
                case FState.TECH: TECH(w, f, def); break;
                case FState.FROZEN: FROZEN(w, f, def); break;
                case FState.CHUTE: CHUTE(w, f, def); break;
                case FState.BURIED: BURIED(w, f, def); break;
                case FState.TECH_ROLL: TECH_ROLL(w, f, def); break;
                case FState.LEDGE_CATCH: LEDGE_CATCH(w, f, def); break;
                case FState.LEDGE_HANG: LEDGE_HANG(w, f, def); break;
                case FState.LEDGE_GETUP: LEDGE_GETUP(w, f, def); break;
                case FState.LEDGE_ROLL: LEDGE_ROLL(w, f, def); break;
                case FState.LEDGE_JUMP: LEDGE_JUMP(w, f, def); break;
                case FState.LEDGE_TRUMPED: LEDGE_TRUMPED(w, f, def); break;
                case FState.GRAB: GRAB(w, f, def); break;
                case FState.GRAB_HOLD: GRAB_HOLD(w, f, def); break;
                case FState.PUMMEL: PUMMEL(w, f, def); break;
                case FState.THROW: THROW(w, f, def); break;
                case FState.GRABBED: GRABBED(w, f, def); break;
                case FState.THROWN: THROWN(w, f, def); break;
                case FState.GRAB_RELEASE: GRAB_RELEASE(w, f, def); break;
                case FState.RESPAWN: RESPAWN(w, f, def); break;
                case FState.KO:
                case FState.ELIMINATED:
                    break;
            }
        }

        public static void RunStateMachine(SimWorld w, Fighter f, CharacterDef def)
        {
            Meter.Use(w, f, def); // both bumpers: the Surge Meter's bars (Meter.cs)
            for (int i = 0; i < 4; i++)
            {
                f.restart = false;
                Dispatch(w, f, def);
                if (!f.restart) break;
            }
            f.restart = false;
        }

        // =========================================================================
        // Physics callbacks
        // =========================================================================
        public static void OnLand(SimWorld w, Fighter f, CharacterDef def, int surfaceIndex)
        {
            var m = MoveOf(f);
            var state = f.state;
            double landVy = f.vy + f.kby;
            bool wasTumble = (state == FState.HITSTUN && f.tumble) || state == FState.TUMBLE;
            f.grounded = true;
            f.groundId = surfaceIndex;
            f.vy = 0;

            if (wasTumble)
            {
                if (f.CanTech())
                {
                    f.kbx = f.kby = 0;
                    f.vx = 0;
                    f.shieldPressAge = Fighter.NEVER;
                    f.RefreshAirResources();
                    f.ledgeFresh = true;
                    double x = Lx(f);
                    if (Math.Abs(x) >= Mech.STICK_TILT)
                    {
                        f.EnterStateDeferred(FState.TECH_ROLL);
                        f.subState = SimMath.Sign(x);
                    }
                    else f.EnterStateDeferred(FState.TECH);
                    w.Emit("tech", f);
                    return;
                }
                Slam(w, f, -landVy); // falling flat on the floor (a hard one bounces them back up off it)
                if (state == FState.HITSTUN && -landVy > Mech.GROUND_BOUNCE_SPEED)
                {
                    f.grounded = false;
                    f.groundId = -1;
                    f.kby = Math.Abs(f.kby) * Mech.GROUND_BOUNCE_MULT;
                    f.vy = 0;
                    f.y += 0.1;
                    w.Emit("bounce", f);
                    return;
                }
                f.kbx *= 0.3;
                f.kby = 0;
                f.hitstun = 0;
                f.RefreshAirResources();
                f.ledgeFresh = true;
                f.EnterStateDeferred(FState.KNOCKDOWN);
                w.Emit("knockdown", f);
                return;
            }

            f.kby = 0;
            f.RefreshAirResources();
            f.ledgeFresh = true;
            f.shortHopAerial = false;

            switch (state)
            {
                case FState.HITSTUN:
                    return;
                case FState.FROZEN: // an ice block lands and stays frozen
                    return;
                case FState.DIZZY: // stunned in the air (Naruto's Sexy Jutsu): still stunned on landing
                    return;
                case FState.THROW: // landing mid-throw (Perry jumps up with them for his down throw) keeps throwing
                    f.vy = 0;
                    return;
                case FState.AIR_ATTACK when m != null && m.landBounce > 0: // WALL-E's divebomb: bounces back up off the floor
                    f.grounded = false;
                    f.groundId = -1;
                    f.vy = m.landBounce;
                    f.y += 0.1;
                    f.EnterStateDeferred(FState.AIR);
                    w.Emit("bounce", f);
                    return;
                case FState.AIR_ATTACK:
                {
                    // an aerial that ends in a landing hit (the Lego man's seated slam): its landMove, on the ground
                    if (m != null && m.landMove != null && def.Move(Rel(f.move, m.landMove)) != null)
                    {
                        f.EnterStateDeferred(FState.ATTACK, Rel(f.move, m.landMove), true);
                        w.Emit("quake", f);
                        return;
                    }
                    var ac = m?.autoCancel;
                    bool cancelled = ac != null && (f.stateFrame < ac[0] || f.stateFrame >= ac[1]);
                    f.landLag = cancelled || m == null ? (int)Mech.LANDING_LAG_NORMAL : (m.landingLag ?? 0);
                    f.EnterStateDeferred(FState.LANDING);
                    w.events.Add(new SimEvent { type = "land", port = f.port, x = f.x, y = f.y, heavy = !cancelled });
                    return;
                }
                case FState.AIR_DODGE:
                {
                    var d = f.subState == 1 ? Mech.AIRDODGE_DIR : Mech.AIRDODGE_NEUTRAL;
                    f.landLag = d.landing;
                    f.vy = 0;
                    f.EnterStateDeferred(FState.LANDING);
                    w.Emit("land", f);
                    return;
                }
                case FState.FALL_SPECIAL:
                    f.landLag = f.helplessLanding != 0 ? f.helplessLanding : 20;
                    f.EnterStateDeferred(FState.LANDING);
                    w.events.Add(new SimEvent { type = "land", port = f.port, x = f.x, y = f.y, heavy = true });
                    return;
                case FState.SPECIAL when m != null && m.landKeep: // Jake's hoverboard comes down and rides on along the floor
                    return;
                case FState.SPECIAL:
                    if (m != null && m.landMove != null)
                    {
                        f.EnterStateDeferred(FState.SPECIAL, Rel(f.move, m.landMove), true);
                        w.Emit("quake", f);
                        return;
                    }
                    f.landLag = m != null && m.landingLag.HasValue ? m.landingLag.Value : 8;
                    f.EnterStateDeferred(FState.LANDING);
                    w.Emit("land", f);
                    return;
                case FState.SHIELD_BREAK:
                {
                    Slam(w, f, -landVy); // flat on the floor after the flip up
                    // dizzy for the rest of the stun, counted from the moment it shattered (the pop up into the air is part of it)
                    int stun = (int)Math.Max(Mech.SHIELD_BREAK_STUN_MIN, Mech.SHIELD_BREAK_STUN_BASE - Math.Floor(f.percent));
                    int aloft = f.stateFrame;
                    f.EnterStateDeferred(FState.DIZZY);
                    f.subState = Math.Max(1, stun - aloft); // (after EnterState, which clears it)
                    return;
                }
                default:
                    f.landLag = (int)Mech.LANDING_LAG_NORMAL;
                    f.EnterStateDeferred(FState.LANDING);
                    w.Emit("land", f);
                    return;
            }
        }

        // Falling flat on the floor: a tumble landing (a missed tech, or bouncing off it), a broken shield's landing, a down
        // throw's slam (Combat): floorSlam. The view bursts out of the floor at their feet (EffectsView.FloorSlam), bigger the harder it
        // was: kb, how fast they came down; dir, the way they were sliding (0: hardly).
        public static void Slam(SimWorld w, Fighter f, double speed, int dir = 0)
        {
            double vx = f.vx + f.kbx;
            if (dir == 0 && Math.Abs(vx) > 0.4) dir = SimMath.Sign(vx);
            w.events.Add(new SimEvent { type = "floorSlam", port = f.port, x = f.x, y = f.y, kb = speed, dir = dir });
        }

        public static void OnWalkOff(SimWorld w, Fighter f, CharacterDef def)
        {
            if (f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN || f.state == FState.RUN_TURN)
            {
                f.jumpsUsed = Math.Max(f.jumpsUsed, 1);
                f.vy = 0;
                f.EnterStateDeferred(FState.AIR);
            }
        }

        public static bool CanGrabLedgeNow(Fighter f, CharacterDef def)
        {
            double vy = f.vy + f.kby;
            switch (f.state)
            {
                case FState.AIR:
                case FState.TUMBLE:
                    return vy <= 0;
                case FState.AIR_DODGE:
                    return vy <= 0.5;
                case FState.FALL_SPECIAL:
                    return true;
                case FState.SPECIAL:
                {
                    var m = MoveOf(f);
                    if (def.climb != null && f.move == def.climb.wall) return f.vy > 0; // (Grudge climbing up a wall to it)
                    if (m != null && m.ledgeGrabFrom.HasValue) return f.stateFrame >= m.ledgeGrabFrom.Value;
                    return vy <= 0 && m != null && m.kind == "special" && f.stateFrame > 10;
                }
                default:
                    return false;
            }
        }
    }
}
