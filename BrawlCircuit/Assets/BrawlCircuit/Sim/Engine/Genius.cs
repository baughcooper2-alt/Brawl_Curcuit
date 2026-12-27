// =============================================================================
// Genius.cs - Darwin's supers, done with his brain (docs/darwin-koko-moveset-2026-12-27.md), and Koko's Swap Blast.
//
//   * BRAINSTORM (super1): its "brainstorm" event sends a storm cloud (projectile "stormCloud") out of his head to over the nearest
//     rival. It follows them, stops StormWarn frames before each strike, and strikes StormStrikes times: "stormBolt", the last one
//     "stormBoltEnd". Its life running out ends it; he can be hit, and it goes on without him.
//   * MIND SLAM (super2): "mindMark" puts a ring (projectile "mindMark") on every rival within reach, where they are then. It shuts on that
//     spot (its burst "mindGrip", a hold): whoever is still in it is carried through the air to in front of him, and "mindSlam" throws
//     them down there into "mindQuake". Knocked out of it, he lets go of them (Combat.PsyRelease).
//   * Koko's Swap Blast (ReconSpec.swapMove): down special within swapWindow frames of landing a hit cuts his attack short into it.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const int StormFirst = 46, StormEvery = 34, StormWarn = 12, StormStrikes = 3;
        public const double StormUp = 34, StormSpeed = 1.05, MindReach = 78, MindFront = 17, MindUp = 27;

        // The nearest rival who can be gone after (null: nobody).
        Fighter NearestRival(int port, int team, double x, double y)
        {
            Fighter near = null;
            double best = double.MaxValue;
            foreach (var v in fighters)
            {
                if (v.port == port || v.team == team || !v.IsActive || v.state == FState.RESPAWN) continue;
                double d = SimMath.Hypot(v.x - x, v.y - y);
                if (d < best) { best = d; near = v; }
            }
            return near;
        }

        public void Brainstorm(Fighter f, CharacterDef def, double x, double y)
        {
            Projectiles.SpawnAt(this, f.port, def.id, "stormCloud", f.x + x * f.facing, f.y + y, f.facing);
            projectiles[projectiles.Count - 1].target = NearestRival(f.port, f.team, f.x, f.y)?.port ?? -1;
            events.Add(new SimEvent { type = "brainstorm", port = f.port, x = f.x, y = f.y + def.height });
        }

        // Every storm cloud of his, a frame on. (Its strikes join the projectiles at the end of the frame.)
        void TickStorms(Fighter f, CharacterDef def)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                if (p.dead || p.owner != f.port || p.id != "stormCloud") continue;
                var v = p.target >= 0 && p.target < fighters.Count ? fighters[p.target] : null;
                if (v == null || !v.IsActive || v.state == FState.RESPAWN) { v = NearestRival(f.port, f.team, p.x, p.y); p.target = v?.port ?? -1; }
                int to = p.age < StormFirst ? StormFirst - p.age : (StormEvery - (p.age - StormFirst) % StormEvery) % StormEvery; // frames to the next strike
                int n = p.age < StormFirst ? 0 : (p.age - StormFirst) / StormEvery; // which one this is, on the frame it strikes
                p.vx = p.vy = 0;
                if (n >= StormStrikes) continue;
                if (to > StormWarn && v != null)
                {
                    double dx = v.x - p.x, dy = v.y + StormUp - p.y, fast = p.age < StormFirst ? 2.6 : StormSpeed;
                    p.vx = System.Math.Max(-fast, System.Math.Min(fast, dx * 0.2));
                    p.vy = System.Math.Max(-fast, System.Math.Min(fast, dy * 0.2));
                }
                else if (to == StormWarn) events.Add(new SimEvent { type = "stormWarn", port = f.port, x = p.x, y = p.y });
                else if (to == 0)
                {
                    Projectiles.SpawnAt(this, f.port, def.id, n == StormStrikes - 1 ? "stormBoltEnd" : "stormBolt", p.x, p.y - 4, f.facing);
                    events.Add(new SimEvent { type = "stormStrike", port = f.port, x = p.x, y = p.y, level = n + 1 });
                }
            }
        }

        // The rings of Mind Slam: one on every rival in reach, where they stand now.
        public void MindMark(Fighter f, CharacterDef def)
        {
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.team == f.team || !v.IsActive || v.state == FState.RESPAWN) continue;
                double y = v.y + GameData.Character(v).height * 0.5;
                if (SimMath.Hypot(v.x - f.x, y - f.y - def.height * 0.5) <= MindReach) Projectiles.SpawnAt(this, f.port, def.id, "mindMark", v.x, y, f.facing);
            }
            events.Add(new SimEvent { type = "mindMark", port = f.port, x = f.x, y = f.y + def.height });
        }

        // Held by his Mind Slam: carried through the air to over the floor in front of him, wherever they were.
        void TickMind(Fighter f, CharacterDef def)
        {
            if (def.supers == null || f.state != FState.SPECIAL || f.move != "super2") return;
            var (l, r) = FloorEnds();
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.psyHold <= 0 || v.psyHoldBy != f.port || v.state != FState.DIZZY) continue;
                double tx = System.Math.Max(l + 6, System.Math.Min(r - 6, f.x + MindFront * f.facing)), ty = f.y + MindUp - GameData.Character(v).height * 0.5;
                v.x += (tx - v.x) * 0.11;
                v.y += (ty - v.y) * 0.11;
                v.grounded = false;
                v.groundId = -1;
            }
        }

        (double, double) FloorEnds()
        {
            var s = Stage.solids[0];
            return (System.Math.Min(s.x1, s.x2), System.Math.Max(s.x1, s.x2));
        }

        // "mindSlam": down they go, all of them, and the floor bursts where they land.
        public void MindSlam(Fighter f, CharacterDef def)
        {
            bool any = false;
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.psyHold <= 0 || v.psyHoldBy != f.port || v.state != FState.DIZZY) continue;
                any = true;
                v.psyHold = 0;
                v.psyLiftLeft = 0;
                v.y = f.y + 0.5;
            }
            var (l, r) = FloorEnds();
            double x = System.Math.Max(l + 6, System.Math.Min(r - 6, f.x + MindFront * f.facing));
            Projectiles.SpawnAt(this, f.port, def.id, any ? "mindQuake" : "mindThud", x, f.y + 3, f.facing);
            events.Add(new SimEvent { type = "mindSlam", port = f.port, x = x, y = f.y, level = any ? 1 : 0 });
        }

        // Koko: down special just after landing a hit, whatever he's in the middle of, is the Swap Blast (once every swapWait frames).
        public bool SwapReady(Fighter f, CharacterDef def) =>
            def.recon?.swapMove != null && def.Move(def.recon.swapMove) != null && frame >= f.swapReadyAt && frame - f.landedAt <= def.recon.swapWindow;

        public bool SwapCancel(Fighter f, CharacterDef def, bool down)
        {
            if (!down || !SwapReady(f, def) || f.move == null || f.move.StartsWith("super") || f.move.StartsWith("swapBlast") || f.move.StartsWith("breaker")) return false;
            if (!f.Consume(BI.Special)) return false;
            StartSwapBlast(f, def);
            return true;
        }

        public string SwapMove(Fighter f, CharacterDef def, string plain)
        {
            if (plain != "dspecial" && plain != "dspecialH" || !SwapReady(f, def)) return plain;
            f.swapReadyAt = frame + def.recon.swapWait;
            return Actions.Gear(f, def.recon.swapMove);
        }

        void StartSwapBlast(Fighter f, CharacterDef def)
        {
            f.swapReadyAt = frame + def.recon.swapWait;
            f.charging = false;
            f.vx *= 0.4;
            f.EnterState(FState.SPECIAL, Actions.Gear(f, def.recon.swapMove));
        }

        // A shot from Koko's hands landed: the cannon loads. Full, the next shot from the arms is overcharged (Projectiles.Spawn).
        public void LoadCannon(Fighter f, CharacterDef def, string shot)
        {
            var oc = def.overcharge;
            if (oc == null || oc.load <= 0 || f.overcharge > 0 || shot == null || !oc.loads.TryGetValue(shot, out int n)) return;
            f.cannonLoad = System.Math.Min(oc.load, f.cannonLoad + n);
            if (f.cannonLoad < oc.load) return;
            f.cannonLoad = 0;
            Overcharge(f, def);
        }
    }
}
