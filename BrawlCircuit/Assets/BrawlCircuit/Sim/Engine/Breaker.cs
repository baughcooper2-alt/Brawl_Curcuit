// =============================================================================
// Breaker.cs - the fighters' own Circuit Breakers (CharacterDef.breaker; Surge.cs starts one), and the pieces they're built from.
//
//   * The call-out: a breaker opens with the match held still Mech.BREAKER_CALL_FRAMES while its name is called (breakerScene
//     "call"; GameUI.Breaker.cs), then its move (BreakerSpec.move, a SPECIAL) plays on.
//   * Cutscenes: a breaker that catches someone (a command grab into a throw move) slows the match ("slowmo" event: the rest of
//     it plays at Mech.SLOWMO_RATE for SLOWMO_SECONDS of real time, GameLoop), then cuts to its cutscene ("cutscene" event): the
//     match holds still BreakerSpec.sceneFrames while it plays (Runtime/View/BreakerScene.cs, data/breakers.json), its sceneHits
//     dealt along the way. The throw move's own throw, the frame after, launches them from where they were.
//   * Storms ("storm" event: StormSpec): projectiles raining for a while, the fighter free meanwhile (Donny's fireballs out of
//     his volcano, Aang's elements).
//   * Freddy's Power Outage ("outage" event: OutageSpec): every opponent frozen in the dark where they stand, out of reach of
//     anything, until he walks into them (a touch catches them into OutageSpec.find) or it runs out; once everyone's been
//     found it's over.
//   * Darwin's Checkmate ("checkmate" event: MateSpec): every rival frozen where they stand with the line they'll fly along;
//     he darts to them for his strikes, comes back and his finish ("mateLaunch") launches them all.
//   * Wind (ProjectileDef.push: Aang's gusts): blown along unhurt (Combat.Wind).
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    // A storm under way (SimWorld.storms): whose, how long it has left, whose projectiles it rains.
    public class Storm
    {
        public int owner, left, age;
        public string charId;
        public StormSpec spec;
        public Storm Clone() => (Storm)MemberwiseClone();
    }

    public partial class SimWorld
    {
        // A tick of a Circuit Breaker holding the match still (in place of the whole step: nothing else moves): the placeholder's
        // cinematic (at its end its blast lands on every rival still in play), a breaker's call-out, or a cutscene (its hits land
        // on the one it caught as it goes).
        void TickBreaker()
        {
            breakerFrame++;
            var a = fighters[breakerBy];
            if (breakerScene != null && breakerScene != "call" && breakerVictim >= 0)
            {
                var spec = GameData.Character(a).breaker;
                if (spec != null)
                    foreach (var h in spec.sceneHits)
                        if (h.f == breakerFrame)
                        {
                            SceneHit(a, fighters[breakerVictim], h.dmg);
                            foreach (var o in fighters) if (a.tideWith != 0 && o.port != breakerVictim && (a.tideWith & (1 << o.port)) != 0 && o.IsActive) SceneHit(a, o, h.dmg); // (all Finn's wave took)
                        }
            }
            if (breakerFrame < breakerFrames) return;
            string scene = breakerScene;
            breakerBy = -1;
            breakerScene = null;
            breakerVictim = -1;
            if (scene == null)
                foreach (var v in fighters)
                    if (v.team != a.team && v.player != a.player && v.IsActive) Combat.Blast(this, a, v);
            events.Add(new SimEvent { type = "breakerEnd", port = a.port, id = scene });
        }

        // A blow in a cutscene: its damage (as a pummel's: x the 1-on-1 multiplier), nothing else.
        void SceneHit(Fighter a, Fighter v, double dmg)
        {
            if (PlayerCount == 2) dmg *= Mech.ONE_V_ONE_DAMAGE_MULT;
            if (a.teamBoost > 0) dmg *= TeamPower;
            dmg = SimMath.JsRound(dmg * 10) / 10;
            v.percent = Math.Min(999, v.percent + dmg);
            v.stats.damageTaken += dmg;
            a.stats.damageDealt += dmg;
            events.Add(new SimEvent { type = "sceneHit", port = v.port, attacker = a.port, dmg = dmg, x = v.x, y = v.y });
        }

        // "slowmo": the match plays slowed for Mech.SLOWMO_SECONDS of real time (that many ticks at SLOWMO_RATE), or for the event's
        // own seconds (Jonesy's rocket launcher: the whole of it, from the crate breaking to the rocket landing).
        public void StartSlowmo(Fighter f, double seconds = 0)
        {
            slowTicks = Math.Max(1, (int)Math.Round((seconds > 0 ? seconds : Mech.SLOWMO_SECONDS) * Mech.TickRate * Mech.SLOWMO_RATE));
            events.Add(new SimEvent { type = "slowmo", port = f.port, x = f.x, y = f.y, level = slowTicks });
        }

        // "cutscene": f's breaker cutscene on v, who they're holding. The match holds still for it.
        public void StartScene(Fighter f, Fighter v)
        {
            var spec = GameData.Character(f).breaker;
            if (spec == null || spec.scene == null || v == null || breakerBy >= 0) return;
            breakerBy = f.port;
            breakerVictim = v.port;
            breakerScene = spec.scene;
            breakerFrames = Math.Max(1, spec.sceneFrames);
            breakerFrame = 0;
            slowTicks = 0;
            TideOver(f);
            events.Add(new SimEvent { type = "breakerScene", port = v.port, attacker = f.port, id = spec.scene, x = v.x, y = v.y });
        }

        // --- Storms -------------------------------------------------------------------------------------------------------
        public void StartStorm(Fighter f, string charId, StormSpec spec)
        {
            if (spec == null || spec.ids.Count == 0 || spec.frames <= 0) return;
            storms.Add(new Storm { owner = f.port, charId = charId, spec = spec, left = spec.frames });
            events.Add(new SimEvent { type = "storm", port = f.port, id = spec.from, x = f.x, y = f.y, level = spec.frames });
        }

        // A tick of every storm: it rains on until it runs out (or its fighter is KO'd).
        void TickStorms()
        {
            for (int i = storms.Count - 1; i >= 0; i--)
            {
                var st = storms[i];
                var f = fighters[st.owner];
                if (--st.left < 0 || !f.IsActive || f.state == FState.KO)
                {
                    storms.RemoveAt(i);
                    events.Add(new SimEvent { type = "stormEnd", port = st.owner, id = st.spec.from });
                    continue;
                }
                if (st.age++ % st.spec.every == 0) StormDrop(st, f);
            }
        }

        void StormDrop(Storm st, Fighter f)
        {
            var sp = st.spec;
            string id = sp.ids[Math.Min(sp.ids.Count - 1, (int)(rng.Next() * sp.ids.Count))];
            if (!GameData.Character(st.charId).projectiles.TryGetValue(id, out var pd)) return;
            int dir = rng.Next() < 0.5 ? -1 : 1;
            double speed = sp.speed > 0 ? sp.speed : pd.speed, x, y, vx, vy;
            switch (sp.from)
            {
                case "self":
                {
                    double ang = (sp.angle0 + (sp.angle1 - sp.angle0) * rng.Next()) * Math.PI / 180;
                    x = f.x + sp.x * dir;
                    y = f.y + sp.y;
                    vx = SimMath.Cos(ang) * speed * dir;
                    vy = SimMath.Sin(ang) * speed;
                    break;
                }
                case "floor":
                    if (!FloorSpot(sp, f, out x, out y)) return;
                    vx = 0;
                    vy = pd.vy;
                    break;
                default: // "sky": over the floors, from above the top of the screen
                {
                    FloorSpan(out double x1, out double x2);
                    x = x1 + (x2 - x1) * rng.Next();
                    y = Stage.camera.top + 10;
                    vx = speed * dir * (0.3 + 0.7 * rng.Next());
                    vy = pd.vy;
                    break;
                }
            }
            Projectiles.SpawnAt(this, f.port, st.charId, id, x, y, dir);
            var p = projectiles[projectiles.Count - 1];
            p.vx = vx;
            p.vy = vy;
        }

        // A point over the middle of the stage (Bill's final form): dx across from the floors' middle, up above the highest floor
        // there (the camera's middle with no floor under it).
        public (double x, double y) OverStage(double dx, double up)
        {
            FloorSpan(out double x1, out double x2);
            double x = (x1 + x2) / 2 + dx, top = double.MinValue;
            foreach (var s in Stage.surfaces)
                if (x >= s.x1 && x <= s.x2) top = Math.Max(top, s.YAt(x));
            if (top == double.MinValue) top = (Stage.camera.top + Stage.camera.bottom) / 2;
            return (x, top + up);
        }

        // The width of the stage's solid floors, end to end (200 if it has none).
        public double FloorWidth()
        {
            var (x1, x2, _) = SolidFloor();
            return x2 - x1;
        }

        // The ends of the stage's solid floors on screen and the top of the floor at their middle: floors within the camera's
        // bounds, cut off at its sides (a walk-off's floor runs on past them; the world's own boundary solids are far outside).
        public (double x1, double x2, double top) SolidFloor()
        {
            var cam = Stage.camera;
            double x1 = double.MaxValue, x2 = double.MinValue, top = double.MinValue;
            foreach (var s in Stage.surfaces)
            {
                if (!s.solid || s.y < cam.bottom || s.y > cam.top || s.x2 < cam.left || s.x1 > cam.right) continue;
                x1 = Math.Min(x1, Math.Max(s.x1, cam.left));
                x2 = Math.Max(x2, Math.Min(s.x2, cam.right));
            }
            if (x1 > x2) { x1 = cam.left + 60; x2 = cam.right - 60; }
            double mid = (x1 + x2) / 2;
            foreach (var s in Stage.surfaces)
                if (s.solid && s.y >= cam.bottom && s.y <= cam.top && mid >= s.x1 && mid <= s.x2) top = Math.Max(top, s.YAt(mid));
            if (top == double.MinValue) top = 0;
            return (x1, x2, top);
        }

        // How far the stage's floors reach (a little past them both ways), on screen (a floor that runs off forever: the camera's
        // bounds).
        void FloorSpan(out double x1, out double x2)
        {
            x1 = double.MaxValue;
            x2 = double.MinValue;
            foreach (var s in Stage.surfaces)
            {
                x1 = Math.Min(x1, s.x1);
                x2 = Math.Max(x2, s.x2);
            }
            if (x1 > x2) { x1 = -100; x2 = 100; }
            double pad = (x2 - x1) * 0.08;
            var cam = Stage.camera;
            x1 = Math.Max(x1 - pad, cam.left + 20);
            x2 = Math.Min(x2 + pad, cam.right - 20);
            if (x1 >= x2) { x1 = cam.left + 20; x2 = cam.right - 20; }
        }

        // Where a storm's rock comes up out of the floor: under one of the rivals `near` of the time, else anywhere on a floor.
        bool FloorSpot(StormSpec sp, Fighter f, out double x, out double y)
        {
            var st = Stage;
            x = y = 0;
            if (rng.Next() < sp.near)
            {
                var rivals = fighters.FindAll(v => v.team != f.team && v.player != f.player && v.IsActive && v.state != FState.KO && v.state != FState.RESPAWN);
                if (rivals.Count > 0)
                {
                    var v = rivals[Math.Min(rivals.Count - 1, (int)(rng.Next() * rivals.Count))];
                    double tx = v.x + (rng.Next() * 2 - 1) * 10;
                    int best = -1;
                    for (int i = 0; i < st.surfaces.Count; i++)
                    {
                        var s = st.surfaces[i];
                        if (tx < s.x1 || tx > s.x2 || s.YAt(tx) > v.y + 2) continue;
                        if (best < 0 || s.YAt(tx) > st.surfaces[best].YAt(tx)) best = i;
                    }
                    if (best >= 0) { x = tx; y = st.surfaces[best].YAt(tx); return true; }
                }
            }
            FloorSpan(out double fx1, out double fx2);
            var solids = st.surfaces.FindAll(s => s.solid && s.x2 > fx1 && s.x1 < fx2);
            if (solids.Count == 0) return false;
            var pick = solids[Math.Min(solids.Count - 1, (int)(rng.Next() * solids.Count))];
            double a = Math.Max(pick.x1, fx1), b = Math.Min(pick.x2, fx2);
            x = a + (b - a) * (0.05 + 0.9 * rng.Next());
            y = pick.YAt(x);
            return true;
        }

        // --- Darwin's Checkmate (BreakerSpec.mate: MateSpec) --------------------------------------------------------------------
        public void StartMate(Fighter f, CharacterDef def)
        {
            var m = def.breaker?.mate;
            if (m == null || mateBy >= 0) return;
            bool any = false;
            foreach (var v in fighters)
            {
                if (v.team == f.team || v.player == f.player || !v.IsActive || v.state == FState.KO || v.state == FState.RESPAWN) continue;
                if (v.grabPartner >= 0) continue;
                if (v.ledgeId >= 0) Actions.ReleaseLedge(this, v);
                int side = v.x > f.x ? 1 : v.x < f.x ? -1 : f.facing;
                v.mateLock = true;
                v.mateAngle = side > 0 ? m.angle : 180 - m.angle;
                v.matePct = v.percent;
                v.blackout = 100000;
                v.pendingLaunch = null;
                v.hitstun = 0;
                v.kbx = v.kby = v.vx = v.vy = 0;
                v.charging = false;
                any = true;
            }
            events.Add(new SimEvent { type = "checkmate", port = f.port, x = f.x, y = f.y });
            if (!any) return;
            mateBy = f.port;
            mateTimer = m.wait;
            mateStep = 0;
            mateAge = 0;
            mateX = f.x; mateY = f.y; mateGround = f.grounded; mateGroundId = f.groundId; mateFacing = f.facing;
            if (m.slowmo > 0) StartSlowmo(f, m.slowmo);
        }

        // A tick of it: he can't be touched; every so often the frozen rivals' lines glow again (view: "mateGrid"); on the
        // timer, a dart to the next of them and a strike; the darts done, back where he started and into the finish.
        void TickMate()
        {
            if (mateBy < 0) return;
            var f = fighters[mateBy];
            var def = GameData.Character(f);
            var m = def.breaker?.mate;
            if (m == null || !f.IsActive || f.state == FState.KO || f.state == FState.RESPAWN) { EndMate(); return; }
            f.intangible = Math.Max(f.intangible, 2);
            var caught = fighters.FindAll(v => v.mateLock && v.IsActive);
            if (caught.Count == 0) { EndMate(); return; }
            if (mateAge++ % 10 == 0)
                foreach (var v in caught)
                    events.Add(new SimEvent { type = "mateGrid", port = v.port, attacker = f.port, x = v.x, y = v.y + GameData.Character(v).height * 0.5, angle = v.mateAngle });
            if (--mateTimer > 0) return;
            if (mateStep < m.hits)
            {
                var v = caught[mateStep % caught.Count];
                int side = mateStep % 2 == 0 ? (v.x >= mateX ? 1 : -1) : (v.x >= mateX ? -1 : 1); // (each other strike from the far side)
                f.x = v.x - side * m.gap;
                f.y = v.y;
                f.vx = f.vy = 0;
                f.grounded = v.grounded;
                f.groundId = v.groundId;
                f.facing = side;
                if (m.strikes.Count > 0) f.EnterStateDeferred(FState.SPECIAL, m.strikes[mateStep % m.strikes.Count], true);
                SceneHit(f, v, m.dmg);
                events.Add(new SimEvent { type = "mateStrike", port = v.port, attacker = f.port, x = v.x, y = v.y + GameData.Character(v).height * 0.5 });
                mateStep++;
                mateTimer = m.every;
                return;
            }
            if (mateStep == m.hits)
            {
                f.x = mateX; f.y = mateY; f.vx = f.vy = 0;
                f.grounded = mateGround; f.groundId = mateGroundId; f.facing = mateFacing;
                if (m.finish != null && def.Move(m.finish) != null) f.EnterStateDeferred(FState.SPECIAL, m.finish, true);
                events.Add(new SimEvent { type = "mateReturn", port = f.port, x = f.x, y = f.y });
                mateStep++;
                mateTimer = 120; // (its "mateLaunch" ends it; this is in case the finish never gets there)
                return;
            }
            MateLaunch(f, def);
        }

        // The finish: every rival it froze launched along its line.
        public void MateLaunch(Fighter f, CharacterDef def)
        {
            var m = def.breaker?.mate;
            if (m == null || mateBy != f.port) return;
            foreach (var v in fighters)
            {
                if (!v.mateLock) continue;
                v.mateLock = false;
                v.blackout = 0;
                if (!v.IsActive) continue;
                Combat.MateLaunch(this, f, v, m.launchDmg, m.bkb, m.kbg, v.mateAngle, m.killAt > 0 && v.matePct >= m.killAt);
            }
            EndMate();
        }

        void EndMate()
        {
            if (mateBy < 0) return;
            int by = mateBy;
            mateBy = -1;
            foreach (var v in fighters) if (v.mateLock) { v.mateLock = false; v.blackout = 0; }
            events.Add(new SimEvent { type = "mateEnd", port = by });
        }

        // --- Freddy's Power Outage ----------------------------------------------------------------------------------------
        public void StartOutage(Fighter f, CharacterDef def)
        {
            var o = def.breaker?.outage;
            if (o == null || outageBy >= 0) return;
            outageBy = f.port;
            outageLeft = o.frames;
            foreach (var v in fighters)
                if (v.team != f.team && v.player != f.player && v.IsActive && v.state != FState.KO) v.blackout = o.frames;
            events.Add(new SimEvent { type = "outage", port = f.port, x = f.x, y = f.y, level = o.frames });
        }

        // A tick of it: he can't be hurt meanwhile, and walking into a frozen opponent catches them. Over (run out, or he's
        // gone): the lights come back on and everyone left frozen carries on.
        void TickOutage()
        {
            if (outageBy < 0) return;
            var f = fighters[outageBy];
            var def = GameData.Character(f);
            var o = def.breaker?.outage;
            if (o == null || --outageLeft <= 0 || !f.IsActive || f.state == FState.KO || f.state == FState.RESPAWN)
            {
                EndOutage();
                return;
            }
            f.intangible = Math.Max(f.intangible, 2);
            bool busy = f.hitlag > 0 || f.grabPartner >= 0 || f.state == FState.GRAB || f.state == FState.THROW || f.state == FState.GRABBED || f.state == FState.THROWN;
            // everyone found (and his jumpscare over): nobody left in the dark to find, the lights come back on
            if (!busy && !fighters.Exists(v => v.blackout > 0)) { EndOutage(); return; }
            if (busy) return;
            var mine = Combat.GetHurtboxes(f, def);
            foreach (var v in fighters)
            {
                if (v.blackout <= 0 || v.grabPartner >= 0) continue;
                var theirs = Combat.GetHurtboxes(v, GameData.Character(v));
                bool touch = false;
                foreach (var a in mine)
                {
                    foreach (var b in theirs) if (Combat.Touch(a, b)) { touch = true; break; }
                    if (touch) break;
                }
                if (!touch) continue;
                Find(f, def, v, o.find);
                break;
            }
        }

        // Found in the dark: caught into his `find` throw move (no throw move: they're just let loose).
        void Find(Fighter f, CharacterDef def, Fighter v, string move)
        {
            v.blackout = 0;
            if (move == null || def.Move(move) == null) return;
            if (v.ledgeId >= 0) Actions.ReleaseLedge(this, v);
            v.pendingLaunch = null;
            v.hitlag = v.hitstun = 0;
            v.tumble = false;
            v.kbx = v.kby = v.vx = v.vy = 0;
            v.charging = false;
            f.grabPartner = v.port;
            v.grabPartner = f.port;
            f.vx = 0;
            if (v.x != f.x) f.facing = v.x > f.x ? 1 : -1; // (turned to them: they're held in front of his face)
            Actions.EnterThrowMove(f, v, def, move, true);
            v.EnterStateDeferred(FState.THROWN);
            events.Add(new SimEvent { type = "found", port = v.port, attacker = f.port, x = v.x, y = v.y });
        }

        void EndOutage()
        {
            if (outageBy < 0) return;
            int by = outageBy;
            outageBy = -1;
            outageLeft = 0;
            foreach (var v in fighters) v.blackout = 0;
            events.Add(new SimEvent { type = "outageEnd", port = by });
        }
    }
}
