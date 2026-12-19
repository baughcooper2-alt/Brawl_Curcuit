// =============================================================================
// Gadgets.cs - Darwin's kit pieces that need a tick of their own (opt-in by data: CharacterDef.eureka / gauntlets / hatItem).
//
//   * Eureka (EurekaSpec): his stacks (Combat.GainEureka) are spent the moment a physical strike starts (a ground or air
//     attack, not a taunt): that attack plays faster (Haste) and launches harder (Combat.EurekaLive) for all its hits.
//   * Gauntlets (GauntletSpec): down special builds one (the right, then the left: GauntletSpec.leftMove); both on, it does
//     nothing. A build can be called off with the shield button before it's done. The move's "gauntlet" event puts it on.
//   * The banana gun (CharacterDef.hatItem, a hat-like item): thrown with side special (its "proj" item), it's off his hands
//     until he walks back over it; broken or gone off the stage it drops back on the stage hatRespawn frames later
//     (SimWorld items). Picking it up plays his "hatPickup" move if he's free to.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickGadgets(Fighter f, CharacterDef def)
        {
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
            if (def.gauntlets != null && f.state == FState.SPECIAL && Actions.MoveOf(f) is MoveDef gm && gm.gauntlet != null
                && !f.gauntletDone && (f.input.buttons & ~f.prevInput.buttons & Btn.Shield) != 0)
            {
                events.Add(new SimEvent { type = "gauntletCancel", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = gm.gauntlet });
                Actions.ToIdleOrAir(f);
            }
        }

        // A move's "gauntlet" event: that hand's gauntlet goes on, good for GauntletSpec.hits punches.
        public void PutOnGauntlet(Fighter f, CharacterDef def, string hand)
        {
            if (def.gauntlets == null) return;
            if (hand == "left") f.gauntletL = def.gauntlets.hits; else f.gauntletR = def.gauntlets.hits;
            f.gauntletDone = true;
            events.Add(new SimEvent { type = "gauntletOn", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = hand ?? "right" });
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
            return null;
        }
    }
}
