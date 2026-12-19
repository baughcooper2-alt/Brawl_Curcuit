// =============================================================================
// EffectsView.Fx60.cs - the owner's 60 fps flipbook pack (StreamingAssets/fx60: fx/ colour sheets, tint/ greyscale copies
// for the player-tinted ones, animation.json; its HANDOFF.md has the art notes), switched by Fx60On (OPTIONS > FX ART:
// NEW / OLD, so the old effects stay there for comparison).
//
//   * Aliases: the old pack's sheet names the game already plays (hit sparks, dust, landings, shield, respawn pad...)
//     load the new pack's art instead (Alias; "" leaves one out, its look now part of another).
//   * Loops with phases: a looping sheet ending "-loop" plays its "-start" once as it appears and its "-end" once as it
//     goes (KeepLoop, UpdateMoveLoops).
//   * Koko's and Darwin's own: flashes on their move frames (Cue: a frame, a sheet, where it goes, how big), loops held
//     over a stretch of a move, loops held on a state (Koko overcharged, Darwin's Eureka stacks, a gauntlet on, a rival
//     floated), sheets on their shots, and one-shots on sim events (Fx60Event).
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        // The new pack (true) or the old effects (false). GameLoop sets it from the saved option.
        public static bool Fx60On = true;

        // old sheet name -> the new pack's ("fx60:<group>/<effect>" colour, "fx60t:..." the greyscale copy for a player's
        // colour; "": not drawn, the new art covers it)
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            { "hit-spark-light", "fx60:shared/hit-light" }, { "hit-spark-medium", "fx60:shared/hit-medium" },
            { "hit-spark-heavy", "fx60:shared/hit-heavy" }, { "hit-ring", "" }, { "crit-flash", "fx60:shared/critical-flash" },
            { "spike-burst", "fx60:shared/spike-hit" }, { "launch-burst", "fx60:shared/smash-launch" },
            { "parry-flash", "fx60:shared/parry-flash" }, { "grab-flash", "fx60:shared/grab-catch" }, { "grab-release", "fx60:shared/throw-release" },
            { "landing-ring", "" }, { "land-crack", "fx60:shared/landing-hard" }, { "dust-puff-big", "fx60:shared/landing-hard" },
            { "dust-puff-small", "fx60:shared/landing-soft" }, { "skid-dust", "fx60:shared/skid-dust" }, { "pivot-scuff", "fx60:shared/dash-start-dust" },
            { "air-jump-ring", "fx60:shared/double-jump" }, { "jump-ring", "fx60:shared/jump-off" }, { "tech-flash", "fx60:shared/tech-ground" },
            { "wall-hit", "fx60:shared/wall-bounce" }, { "ledge-glint", "fx60t:shared/ledge-grab" },
            { "shield-break-shards", "fx60:shared/shield-break" }, { "shield-hit", "fx60t:shared/shield-hit" },
            { "shield-bubble", "fx60t:shared/shield-bubble-loop" }, { "respawn-pad", "fx60t:shared/respawn-platform-loop" },
            { "respawn-beam", "fx60t:shared/respawn-arrival" }, { "dizzy-stars", "fx60:shared/dizzy-stars" },
            { "final-ready-aura", "fx60t:shared/meter-ready-loop" }, { "charge-swirl", "fx60:shared/smash-charge-loop" },
            { "smash-charge-glint", "" },
        };

        // The name a sheet is loaded by: its new-pack alias while the pack's on (null: left out).
        static string Fx60Resolve(string name)
        {
            if (!Fx60On || name == null || name.StartsWith("fx60")) return name;
            if (!Alias.TryGetValue(name, out var to)) return name;
            return to.Length == 0 ? null : to;
        }

        // ---- cues: a flash on a move's frame, or a loop over a stretch of it ------------------------------------------------
        // frame -1: the move's first hitbox's start (to: its end). size: fighter heights across. at: "body", "feet", "head",
        // "above", "front", "far", "frontFeet", "under" or a bone ("gun.l", "hand.r"...). loop: held from frame to `to`.
        sealed class Cue
        {
            public string ch, move, sheet, at = "body";
            public int f, to;
            public float size = 1.2f;
            public bool loop, alpha;
        }

        static Cue C(string ch, string move, int f, string sheet, string at, float size, bool alpha = false) =>
            new Cue { ch = ch, move = move, f = f, sheet = sheet, at = at, size = size, alpha = alpha };
        static Cue L(string ch, string move, int f, int to, string sheet, string at, float size) =>
            new Cue { ch = ch, move = move, f = f, to = to, sheet = sheet, at = at, size = size, loop = true };

        const string K = "duddud", D = "darwin";
        static readonly Cue[] Cues =
        {
            // Koko (frame cues: monkey-fighter-animation-spec.md)
            C(K, "jab3", 9, "fx60:koko/muzzle-left", "gun.l", 0.7f), C(K, "jab3", 9, "fx60:koko/muzzle-right", "gun.r", 0.7f),
            C(K, "rapidJab", 3, "fx60:koko/muzzle-left", "gun.l", 0.45f), C(K, "rapidJab", 9, "fx60:koko/muzzle-right", "gun.r", 0.45f),
            C(K, "rapidJab", 29, "fx60:koko/plasma-impact", "far", 1.1f),
            C(K, "dashAttack", 4, "fx60:koko/slide-trail", "feet", 1.6f, true), C(K, "dashAttack", 10, "fx60:koko/haymaker-smear", "front", 1.3f),
            C(K, "dtilt", 8, "fx60:koko/tail-sweep", "frontFeet", 1.5f, true),
            L(K, "fsmash", 7, 22, "fx60:koko/plasma-muzzle-charge-loop", "gun.l", 0.6f), L(K, "fsmash", 7, 22, "fx60:koko/plasma-muzzle-charge-loop", "gun.r", 0.6f),
            L(K, "fsmash", 22, 29, "fx60:koko/beam-heat-haze", "front", 3.0f),
            C(K, "usmash", 20, "fx60:koko/v-energy-pillars", "feet", 2.4f),
            C(K, "dsmash", 11, "fx60:koko/down-smash-spin", "body", 1.8f), C(K, "dsmash", 17, "fx60:koko/down-smash-side-blasts", "body", 2.6f),
            C(K, "dsmash", 17, "fx60:koko/down-smash-floor-sparks", "feet", 2.2f, true),
            C(K, "nair", 11, "fx60:koko/neutral-air-spark-ring", "body", 1.9f),
            C(K, "dair", 13, "fx60:koko/down-air-recoil-smoke", "under", 1.3f, true),
            C(K, "uair", 11, "fx60:koko/up-air-three-bolts", "above", 1.4f),
            C(K, "nspecial", 24, "fx60:koko/muzzle-left", "gun.l", 0.6f), C(K, "nspecial", 28, "fx60:koko/muzzle-right", "gun.r", 0.6f),
            C(K, "nspecial", 32, "fx60:koko/muzzle-left", "gun.l", 0.6f), C(K, "nspecial", 36, "fx60:koko/muzzle-right", "gun.r", 0.6f),
            C(K, "nspecial", 24, "fx60:koko/volley-alternating", "front", 1.2f), C(K, "nspecial", 30, "fx60:koko/volley-casings", "body", 1f, true),
            L(K, "sspecial", 10, 17, "fx60:koko/servo-thrust", "front", 1.2f), C(K, "sspecial", 14, "fx60:koko/servo-clamp", "far", 1.0f),
            C(K, "sspecial", 19, "fx60:koko/servo-reel-back", "front", 1.2f),
            L(K, "uspecial", 11, 26, "fx60:koko/jetpack-jets-loop", "backpack", 1.3f), L(K, "uspecial", 11, 26, "fx60:koko/jetpack-rise-smoke", "under", 1.4f),
            C(K, "uspecial", 11, "fx60:koko/jetpack-scorch", "feet", 1.6f, true),
            C(K, "dspecial", 10, "fx60:koko/ammo-clip-glint", "hand.l", 0.5f, true), C(K, "dspecial", 32, "fx60:koko/ammo-clip-glint", "hand.r", 0.5f, true),
            C(K, "fthrow", 23, "fx60:koko/throw-forward-shot", "gun.r", 0.9f), C(K, "dthrow", 20, "fx60:koko/throw-floor-blast", "frontFeet", 1.6f, true),
            C(K, "uthrow", 33, "fx60:koko/throw-up-shots", "above", 1.4f),
            C(K, "super1", 20, "fx60:koko/barrage-cone", "front", 2.6f), C(K, "super1", 36, "fx60:koko/barrage-cone", "front", 2.6f),
            C(K, "super1", 24, "fx60:koko/barrage-casings", "body", 1.2f, true), C(K, "super1", 44, "fx60:koko/barrage-casings", "body", 1.2f, true),
            C(K, "super2", 12, "fx60:koko/pummel-lock", "front", 1.3f),
            C(K, "super2Combo", 24, "fx60:koko/pummel-combo", "front", 1.3f), C(K, "super2Combo", 31, "fx60:koko/pummel-combo", "front", 1.3f),
            C(K, "super2Combo", 41, "fx60:koko/pummel-combo", "front", 1.3f), C(K, "super2Combo", 60, "fx60:koko/pummel-close-shots", "front", 1.3f),
            C(K, "super2Combo", 68, "fx60:koko/pummel-close-shots", "front", 1.3f), C(K, "super2Combo", 92, "fx60:koko/pummel-finisher", "far", 2.2f),
            L(K, "breaker", 6, 40, "fx60:koko/overdrive-rise", "under", 1.8f), C(K, "breaker", 36, "fx60:koko/overdrive-servo-split", "body", 2.2f),
            C(K, "breaker", 139, "fx60:koko/overdrive-whiteout", "screen", 1f, true),
            L(K, "tauntSide", 24, 44, "fx60:koko/twirl-glint", "hand.r", 0.6f), C(K, "tauntUp", 26, "fx60:koko/spinning-blaster-blur", "above", 1.2f),
            C(K, "tauntUp", 48, "fx60:koko/spinning-blaster-blur", "above", 1.2f),
            // Darwin
            C(D, "getupAttackTrip", -1, "fx60:darwin/trip-getup-sweep", "body", 1.6f, true),
            C(D, "getupAttackDown", -1, "fx60:darwin/prone-getup-sweep", "body", 1.6f, true),
            C(D, "uspecial", -1, "fx60:darwin/rock-throw-dust", "feet", 1.6f, true),
            L(D, "nair", -1, -1, "fx60:darwin/neutral-air-forcefield-loop", "body", 1.7f),
            L(D, "sspecial", -1, -1, "fx60:darwin/gravity-gauntlet-field-loop", "far", 2.0f),
            C(D, "hatPickup", 1, "fx60:darwin/dropped-gun-glint", "hand.r", 0.6f),
        };

        // ---- one-shots on sim events -----------------------------------------------------------------------------------------
        // Before the general switch; adds to it, never replaces it.
        void Fx60Event(SimWorld w, SimEvent e)
        {
            if (!Fx60On) return;
            var f = FxFighter(e.port);
            float x = (float)e.x, y = (float)e.y;
            switch (e.type)
            {
                case "projectile":
                {
                    if (f == null || e.id == null) break;
                    float h = HeightOf(e.port);
                    bool back = f.facing < 0;
                    if (f.charId == K)
                    {
                        if (e.id == "shockwave") Sheet("fx60:koko/shockwave-tap", (float)f.x, (float)f.y, h * 2.4f, Color.white, false);
                        else if (e.id == "puff") Sheet("fx60:koko/up-tilt-energy-puffs", x, y, h * 1.1f, Color.white);
                        else if (e.id == "burstDown") Sheet("fx60:koko/down-air-cone", x, y - h * 0.2f, h * 1.3f, Color.white, true, 0, back);
                        else if (e.id.StartsWith("cone")) Sheet("fx60:koko/barrage-muzzle-strobe", x, y, h * 0.7f, Color.white, true, 0, back);
                        else if (e.id.StartsWith("ult") && f.stateFrame % 8 < 4) Sheet("fx60:koko/overdrive-barrage-rain", x + f.facing * h, y - h * 0.6f, h * 2.2f, Color.white, true, 0, back);
                        else if (e.id == "megaBeam") Sheet("fx60:koko/overdrive-megabeam-start", x, y, h * 5.5f, Color.white, true, -12 * f.facing, back);
                    }
                    else if (f.charId == D)
                    {
                        if (e.id == "bananaLaser") Sheet("fx60:darwin/banana-gun-flash", x, y, h * 0.8f, Color.white, true, 0, back);
                        else if (e.id == "portal") Sheet("fx60:darwin/portal-swirl-start", x, y, h * 2.6f, Color.white);
                        else if (e.id.StartsWith("discTwin")) Sheet("fx60:darwin/twin-disc-trails", x, y, h * 1.2f, Color.white, true, 0, back);
                        else if (e.id == "bananaGunThrown") Sheet("fx60:darwin/thrown-gun-blur", x, y, h * 0.9f, Color.white, true, 0, back);
                    }
                    break;
                }
                case "hit":
                {
                    string mv = e.move;
                    if (mv == null) break;
                    var at = CombatFeel.ContactPoint(w, e);
                    float h = HeightOf(e.port);
                    if (mv == "proj:twinBeam" || mv == "proj:megaBeam") Sheet("fx60:koko/plasma-impact", at.x, at.y, h * (mv == "proj:megaBeam" ? 2.4f : 1.3f), Color.white);
                    else if (mv == "proj:bananaLaser" || mv == "proj:discLaser") Sheet("fx60:darwin/banana-laser-impact", at.x, at.y, h * 1.1f, Color.white);
                    else if (mv.StartsWith("proj:rock")) Sheet("fx60:darwin/rock-impact", at.x, at.y, h * 1.4f, Color.white, false);
                    else if (mv == "proj:discShock" || mv == "proj:discTrap") Sheet("fx60:darwin/disc-shock", at.x, at.y, h * 1.4f, Color.white);
                    else if (mv.StartsWith("proj:discTwin")) Sheet("fx60:darwin/twin-disc-release", at.x, at.y, h * 1.2f, Color.white);
                    break;
                }
                case "trip":
                    if (f != null) Sheet("fx60:shared/trip-hit", (float)f.x, (float)f.y, HeightOf(e.port) * 1.4f, Color.white, false);
                    break;
                case "overcharge":
                    if (f != null)
                    {
                        float h = HeightOf(e.port);
                        Sheet("fx60:koko/overcharge-ready", (float)f.x, (float)f.y + h * 0.55f, h * 1.6f, Color.white, false);
                    }
                    break;
                case "eurekaSpend":
                    if (f != null) Sheet("fx60:darwin/eureka-spend", (float)f.x, (float)f.y + HeightOf(e.port) * 1.15f, HeightOf(e.port) * 1.1f, Color.white);
                    break;
                case "cortexHit":
                {
                    var head = bonePos?.Invoke(e.port, "head");
                    float h = HeightOf(e.port);
                    Vector2 p = head.HasValue ? (Vector2)head.Value : (f != null ? new Vector2((float)f.x, (float)f.y + h * 0.9f) : new Vector2(x, y));
                    Sheet("fx60:darwin/cortex-stun-flash", p.x, p.y, h * 1.1f, Color.white);
                    break;
                }
                case "gauntletOn":
                case "gauntletBreak":
                {
                    if (f == null) break;
                    float h = HeightOf(e.port);
                    var hand = bonePos?.Invoke(e.port, e.id == "left" ? "hand.l" : "hand.r");
                    Vector2 p = hand.HasValue ? (Vector2)hand.Value : new Vector2((float)f.x + f.facing * h * 0.3f, (float)f.y + h * 0.5f);
                    if (e.type == "gauntletOn") Sheet("fx60:darwin/gauntlet-on", p.x, p.y, h * 0.9f, Color.white);
                    else Sheet("fx60:darwin/gauntlet-fifth-shatter", p.x, p.y, h * 1.2f, Color.white, false);
                    break;
                }
                case "guard":
                    if (f != null) Sheet("fx60:darwin/forcefield-guard-ripple", (float)f.x, (float)f.y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 1.7f, Color.white);
                    break;
                case "breakerScene":
                {
                    var v = FxFighter(e.port);
                    var a = FxFighter(e.attacker);
                    if (v != null && a != null && a.charId == D)
                        Sheet("fx60:darwin/portal-caught", (float)v.x, (float)v.y + HeightOf(v.port) * 0.5f, HeightOf(v.port) * 1.8f, Color.white);
                    break;
                }
                case "itemRespawn":
                    Sheet(f != null && f.charId == D ? "fx60:darwin/banana-gun-respawn" : "fx60:shared/item-spawn", x, y, 12, Color.white);
                    break;
                case "pickup":
                    Sheet("fx60:shared/item-pickup", x, y, 12, Color.white);
                    break;
            }
        }

        // ---- loops and move cues, each tick (UpdateMoveLoops) ---------------------------------------------------------------
        readonly Dictionary<int, (string move, int frame)> cueLast = new Dictionary<int, (string, int)>();

        void Fx60Loops(SimWorld w)
        {
            if (!Fx60On) return;
            foreach (var f in w.fighters)
            {
                if (!f.IsActive) { cueLast.Remove(f.port); continue; }
                var def = GameData.Character(f.charId);
                if (def == null) continue;
                float h = def.height > 0 ? (float)def.height : 16, x = (float)f.x, y = (float)f.y;
                bool flip = f.facing < 0;
                // move cues
                bool inMove = (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.THROW)
                    && f.move != null && def.moves.TryGetValue(f.move, out _);
                cueLast.TryGetValue(f.port, out var last);
                bool fresh = !inMove || last.move != f.move || last.frame != f.stateFrame;
                if (inMove)
                {
                    var m = def.Move(f.move);
                    foreach (var c in Cues)
                    {
                        if (c.ch != f.charId || c.move != f.move) continue;
                        int from = c.f, to = c.to;
                        if (from < 0 || to < 0)
                        {
                            if (m == null || m.hitboxes.Count == 0) continue;
                            if (from < 0) from = m.hitboxes[0].start;
                            if (to < 0) to = m.hitboxes[0].end;
                        }
                        var p = CueAt(f, c.at, h);
                        if (c.loop)
                        {
                            if (f.stateFrame >= from && f.stateFrame <= to)
                                KeepLoop("cue:" + f.port + ":" + c.sheet + ":" + c.at, c.sheet, p.x, p.y, h * c.size, Color.white, flip, -3.62f);
                        }
                        else if (fresh && f.stateFrame == from)
                        {
                            if (c.at == "screen") ScreenSheet(c.sheet);
                            else Sheet(c.sheet, p.x, p.y, h * c.size, Color.white, !c.alpha, 0, flip, 1, -3.62f);
                        }
                    }
                }
                cueLast[f.port] = inMove ? (f.move, f.stateFrame) : (null, 0);
                // Koko overcharged: the glow round him and on both blasters
                if (f.charId == K && f.overcharge > 0)
                {
                    KeepLoop("oc:" + f.port, "fx60:koko/overcharge-body-loop", x, y + h * 0.5f, h * 1.5f, Color.white, flip, -3.4f);
                    foreach (var g in new[] { "gun.l", "gun.r" })
                    {
                        var gp = bonePos?.Invoke(f.port, g);
                        if (gp.HasValue) KeepLoop("ocg:" + f.port + g, "fx60:koko/overcharge-blaster-loop", gp.Value.x, gp.Value.y, h * 0.5f, Color.white, flip, -3.7f);
                    }
                }
                // Darwin: his Eureka stacks over his head, a gauntlet's glow on each hand that wears one, the build's sparks
                if (f.charId == D)
                {
                    if (f.eureka > 0)
                        KeepLoop("eu:" + f.port + ":" + f.eureka, f.eureka >= 3 ? "fx60:darwin/eureka-three" : f.eureka == 2 ? "fx60:darwin/eureka-two" : "fx60:darwin/eureka-one",
                            x, y + h * 1.18f, h * 0.9f, Color.white, false, -3.72f);
                    if (f.gauntletR > 0) GauntletGlow(f, "hand.r", h);
                    if (f.gauntletL > 0) GauntletGlow(f, "hand.l", h);
                    var bm = inMove ? def.Move(f.move) : null;
                    if (bm != null && bm.gauntlet != null && f.stateFrame >= bm.propFrom && f.stateFrame <= bm.propUntil && f.stateFrame % 16 == 0)
                    {
                        var hl = bonePos?.Invoke(f.port, "hand.l");
                        var hr = bonePos?.Invoke(f.port, "hand.r");
                        Vector2 mid = hl.HasValue && hr.HasValue ? (Vector2)((hl.Value + hr.Value) * 0.5f) : new Vector2(x + f.facing * h * 0.3f, y + h * 0.45f);
                        Sheet("fx60:darwin/gauntlet-build-sparks", mid.x, mid.y, h * 0.8f, Color.white);
                    }
                }
                // floated by Darwin: the twin discs' lift, or the gravity field's float
                if (f.psyHold > 0 && f.psyHoldBy >= 0 && FxFighter(f.psyHoldBy)?.charId == D)
                    KeepLoop("float:" + f.port, f.psyLiftLeft > 0 ? "fx60:darwin/twin-disc-lift-loop" : "fx60:darwin/gravity-rival-float-loop",
                        x, y + h * 0.5f, h * 1.4f, Color.white, false, -3.66f);
                // Arsenal Overdrive's lock-on: a reticle on every rival while the barrage is coming
                if (f.charId == K && inMove && f.move == "breaker" && f.stateFrame >= 36 && f.stateFrame <= 112)
                    foreach (var v in w.fighters)
                        if (v.port != f.port && v.IsActive && v.team != f.team)
                            KeepLoop("ret:" + v.port, "fx60:koko/overdrive-reticle", (float)v.x, (float)v.y + HeightOf(v.port) * 0.5f, HeightOf(v.port) * 1.3f, Color.white, false, -3.86f);
            }
            // shots dressed rather than drawn: Darwin's rocks and discs leave trails, his trap pulses once it's down, his
            // portal swirls
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.id == null || p.charId != D) continue;
                float px = (float)p.x, py = (float)p.y;
                if (p.id.StartsWith("rock")) KeepShot("rt:" + p.uid, "fx60:darwin/rock-trail", px, py, 9, new Vector2((float)p.vx, (float)p.vy), -3.45f);
                else if (p.id == "discTrap" && System.Math.Abs(p.vx) + System.Math.Abs(p.vy) < 0.05)
                    KeepLoop("trap:" + p.uid, "fx60:darwin/disc-trap-pulse-loop", px, py, 10, Color.white, false, -3.45f);
                else if (p.id.StartsWith("disc")) KeepShot("dt:" + p.uid, "fx60:darwin/disc-spin-trail", px, py, 10, new Vector2((float)p.vx, (float)p.vy), -3.45f);
                else if (p.id == "portal") KeepLoop("portal:" + p.uid, "fx60:darwin/portal-swirl-loop", px, py, 30, Color.white, false, -3.3f);
            }
        }

        void GauntletGlow(Fighter f, string hand, float h)
        {
            var hp = bonePos?.Invoke(f.port, hand);
            if (hp.HasValue) KeepLoop("gl:" + f.port + hand, "fx60:darwin/charged-punch-glow-loop", hp.Value.x, hp.Value.y, h * 0.55f, Color.white, false, -3.72f);
        }

        // Where a cue goes, in the view's units.
        Vector2 CueAt(Fighter f, string at, float h)
        {
            float x = (float)f.x, y = (float)f.y, s = f.facing < 0 ? -1 : 1;
            switch (at)
            {
                case "body": return new Vector2(x, y + h * 0.5f);
                case "feet": return new Vector2(x, y);
                case "head": return new Vector2(x, y + h * 0.95f);
                case "above": return new Vector2(x, y + h * 1.15f);
                case "under": return new Vector2(x, y - h * 0.1f);
                case "front": return new Vector2(x + s * h * 0.55f, y + h * 0.5f);
                case "far": return new Vector2(x + s * h * 0.85f, y + h * 0.5f);
                case "frontFeet": return new Vector2(x + s * h * 0.45f, y);
                case "screen": return new Vector2(x, y);
            }
            var b = bonePos?.Invoke(f.port, at);
            return b.HasValue ? (Vector2)b.Value : new Vector2(x, y + h * 0.5f);
        }

        // A sheet over the whole screen (the Overdrive's whiteout): on the KO layer, 1 unit = half the screen's height.
        void ScreenSheet(string sheet)
        {
            var view = PlaceKoLayer();
            float aspect = view.height > 0 ? view.width / view.height : 16f / 9f;
            KoSheet(sheet, Vector2.zero, aspect * 2.2f, 0, Color.white, 1);
        }

        // The shot sheets the new pack draws in place of ProjectilesView's (null: none; "-": drawn by nothing, a one-shot
        // at its spawn stands for it).
        static string Fx60ShotSheet(string charId, string id, bool overcharged)
        {
            if (!Fx60On || id == null) return null;
            if (charId == K)
            {
                if (id == "twinBeam") return "fx60:koko/twin-plasma-beam-loop";
                if (id == "megaBeam") return "fx60:koko/overdrive-megabeam-loop";
                if (id == "shockwave" || id == "puff" || id == "burstDown") return "-";
                if (id == "bolt" || id.StartsWith("boltUp") || id.StartsWith("cone") || id.StartsWith("ult") || id == "bullet" || id == "bulletDown")
                    return overcharged ? "fx60:koko/overcharged-bolt" : "fx60:koko/blaster-bolt";
            }
            if (charId == D && id == "bananaLaser") return "fx60:darwin/banana-laser-loop";
            return null;
        }

        static float Fx60ShotSize(string sheet) =>
            sheet.EndsWith("megabeam-loop") ? 90 : sheet.EndsWith("plasma-beam-loop") || sheet.EndsWith("laser-loop") ? 42 : 12;
    }
}
