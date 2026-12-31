// =============================================================================
// Gadgets.cs - kit pieces that need a tick of their own (opt-in by data: CharacterDef.eureka / gauntlets / hatItem).
//
//   * Eureka (EurekaSpec): his stacks (Combat.GainEureka) are spent the moment a physical strike starts (a ground or air
//     attack, not a taunt): that attack plays faster (Haste) and launches harder (Combat.EurekaLive) for all its hits.
//   * Gauntlets (GauntletSpec): down special builds one (the right, then the left: GauntletSpec.leftMove). A build can be called off with the shield button before it's done; what was done is kept (Fighter.forgeR / forgeL)
//     and the next try goes on from there. The move's "gauntlet" event puts it on. After both, his boots (Darwin.cs).
//   * The banana gun (CharacterDef.hatItem, a hat-like item): thrown with side special (its "proj" item), it's off his hands
//     until he walks back over it; broken or gone off the stage it drops back on the stage hatRespawn frames later
//     (SimWorld items). Picking it up plays his "hatPickup" move if he's free to.
//   * Kaiser (ReconSpec, DroneSpec): Recon Mode, the Marks his laser and drone put on people, and the drone itself.
//   * Grudge's (tiers, honey, armour, climbing, Dash Barrage) is in Grudge.cs.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickGadgets(Fighter f, CharacterDef def)
        {
            if (f.droneLeft > 0) TickDrone(f, def);
            TickGrudge(f, def);
            TickKroakus(f, def);
            TickBriggs(f, def);
            TickFinn(f, def);
            if (def.supers != null) { TickStorms(f, def); TickMind(f, def); }
            TickScourge(f, def);
            TickCairn(f, def);
            TickMaverick(f, def);
            TickJackpot(f, def);
            TickKurenai(f, def);
            TickMorana(f, def);
            TickDarwin(f, def);
            if (def.eureka != null && f.eureka > 0 && (f.state == FState.ATTACK || f.state == FState.AIR_ATTACK) && f.eurekaInst != f.moveInstance)
            {
                var m = Actions.MoveOf(f);
                if (m != null && (m.kind == "ground" || m.kind == "air") && f.move != null && !f.move.StartsWith("taunt"))
                {
                    f.eurekaLive = f.eureka;
                    f.eurekaInst = f.moveInstance;
                    f.eureka = 0;
                    events.Add(new SimEvent { type = "eurekaSpend", port = f.port, x = f.x, y = f.y + def.height, level = f.eurekaLive });
                }
            }
            if (f.eurekaLive > 0 && f.eurekaInst != f.moveInstance) f.eurekaLive = 0; // (that strike is over)
            if (def.gauntlets != null && f.state == FState.SPECIAL && !f.gauntletDone && Actions.MoveOf(f) is MoveDef fm && fm.gauntlet != null)
            {
                // picks up where the last try got to, whatever stopped it
                ref int forge = ref f.forgeR;
                if (fm.gauntlet == "left") forge = ref f.forgeL;
                else if (fm.gauntlet == "bootRight") forge = ref f.forgeBR;
                else if (fm.gauntlet == "bootLeft") forge = ref f.forgeBL;
                int on = fm.events.Find(v => v.t == "gauntlet")?.f ?? fm.total;
                int kept = System.Math.Min(forge, on - 4);
                if (kept > f.stateFrame) f.stateFrame = kept;
                else forge = f.stateFrame;
            }
            if (def.gauntlets != null && f.state == FState.SPECIAL && Actions.MoveOf(f) is MoveDef gm && gm.gauntlet != null
                && !f.gauntletDone && (f.input.buttons & ~f.prevInput.buttons & Btn.Shield) != 0)
            {
                events.Add(new SimEvent { type = "gauntletCancel", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = gm.gauntlet });
                Actions.ToIdleOrAir(f);
            }
        }

        // --- Kaiser: Recon Mode, Marks and the Recon Drone (CharacterDef.recon / drone) --------------------------------------
        // "recon": his goggles flip down (or back up). Koko: the blasters into his own hands (or back to the backpack's).
        public void ToggleRecon(Fighter f, CharacterDef def)
        {
            if (def.recon == null) return;
            f.recon = !f.recon;
            bool hands = def.recon.pose == "hands";
            events.Add(new SimEvent { type = hands ? (f.recon ? "stanceHands" : "stanceArms") : f.recon ? "reconOn" : "reconOff", port = f.port, x = f.x, y = f.y + def.height * 0.85 });
        }

        // v is Marked for `frames` (never cut short by a shorter Mark).
        public void Mark(int by, Fighter v, int frames)
        {
            if (frames <= 0) return;
            if (v.markTimer <= 0) events.Add(new SimEvent { type = "marked", port = v.port, attacker = by, x = v.x, y = v.y + GameData.Character(v).height * 0.5 });
            v.markTimer = System.Math.Max(v.markTimer, frames);
            v.markBy = by;
        }

        // The spec of the Mark on v: what the hits they take are multiplied by (null: not Marked).
        public ReconSpec MarkOn(Fighter v) =>
            v.markTimer > 0 && v.markBy >= 0 && v.markBy < fighters.Count ? GameData.Character(fighters[v.markBy]).recon : null;

        // "drone": the quadcopter leaves his hand (a second one takes the first one's place).
        public void LaunchDrone(Fighter f, CharacterDef def, int level, double x, double y)
        {
            if (def.drone == null) return;
            f.droneLevel = level;
            f.droneLeft = level >= 2 ? def.drone.frames2 : def.drone.frames1;
            f.droneAge = 0;
            f.droneX = f.x + x * f.facing;
            f.droneY = f.y + y;
            events.Add(new SimEvent { type = "droneOn", port = f.port, x = f.droneX, y = f.droneY, level = level });
        }

        void TickDrone(Fighter f, CharacterDef def)
        {
            var d = def.drone;
            if (d == null) { f.droneLeft = 0; return; }
            f.droneAge++;
            f.droneLeft--;
            Fighter near = null;
            double best = double.MaxValue;
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.team == f.team || !v.IsActive || v.state == FState.RESPAWN) continue;
                Mark(f.port, v, 6); // (renewed every tick while it's up, whatever mode he's in)
                double dist = SimMath.Hypot(v.x - f.droneX, v.y - f.droneY);
                if (dist < best) { best = dist; near = v; }
            }
            // a slow patrol back and forth over the middle of the stage
            var (tx, ty) = OverStage(0, d.up);
            tx += SimMath.Cos(f.droneAge * 0.018) * FloorWidth() * 0.22;
            f.droneX += (tx - f.droneX) * 0.05;
            f.droneY += (ty - f.droneY) * 0.05;
            if (f.droneLevel >= 2 && d.shot != null && f.droneAge % d.every == 0 && near != null)
            {
                Projectiles.SpawnAt(this, f.port, f.charId, d.shot, f.droneX, f.droneY, near.x >= f.droneX ? 1 : -1);
                var p = projectiles[projectiles.Count - 1];
                double vy = near.y + GameData.Character(near).height * 0.5 - f.droneY, vx = near.x - f.droneX;
                double len = System.Math.Max(1e-6, SimMath.Hypot(vx, vy)), speed = System.Math.Abs(p.vx);
                p.vx = vx / len * speed;
                p.vy = vy / len * speed;
                p.target = near.port;
                events.Add(new SimEvent { type = "droneShot", port = f.port, x = f.droneX, y = f.droneY, dx = p.vx, dy = p.vy });
            }
            if (f.droneLeft <= 0) events.Add(new SimEvent { type = "droneOff", port = f.port, x = f.droneX, y = f.droneY });
        }

        // A move's "gauntlet" event: that hand's gauntlet goes on, good for GauntletSpec.hits punches.
        public void PutOnGauntlet(Fighter f, CharacterDef def, string hand)
        {
            if (def.gauntlets == null) return;
            if (hand == "bootRight") { f.bootR = true; f.forgeBR = 0; }
            else if (hand == "bootLeft") { f.bootL = true; f.forgeBL = 0; }
            else if (hand == "left") { f.gauntletL = def.gauntlets.hits; f.forgeL = 0; }
            else { f.gauntletR = def.gauntlets.hits; f.forgeR = 0; }
            f.gauntletDone = true;
            events.Add(new SimEvent { type = "gauntletOn", port = f.port, x = f.x, y = f.y + def.height * (hand != null && hand.StartsWith("boot") ? 0.1 : 0.5), id = hand ?? "right" });
        }

        // Down special for a fighter with gauntlets: the right hand's build, then the left's, then nothing.
        // Koko's down special used mid-combo (within OverchargeSpec.window of landing a hit): the shockwave tap instead of the reload.
        public static string OverchargeMove(SimWorld w, Fighter f, CharacterDef def, string id)
        {
            var oc = def.overcharge;
            if (oc == null || id != "dspecial" || oc.tapMove == null || def.Move(oc.tapMove) == null) return id;
            return w.frame - f.landedAt <= oc.window ? oc.tapMove : id;
        }

        // "overcharge": Koko's reload done, his next shots overcharged.
        public void Overcharge(Fighter f, CharacterDef def)
        {
            if (def.overcharge == null) return;
            f.overcharge = def.overcharge.shots;
            events.Add(new SimEvent { type = "overcharge", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = f.overcharge });
        }

        public static string GauntletMove(Fighter f, CharacterDef def, string id)
        {
            if (def.gauntlets == null || id != "dspecial") return id;
            if (f.gauntletR <= 0) return id;
            if (f.gauntletL <= 0 && def.gauntlets.leftMove != null && def.Move(def.gauntlets.leftMove) != null) return def.gauntlets.leftMove;
            return BootsMove(f, def);
        }
    }
}
