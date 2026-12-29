// =============================================================================
// EffectsView.Moves.cs - Darwin's and Koko's move effects from the move FX pack (ui/kit/fx: psy-grid, psy-dome,
// blink-out / blink-in, psy-shockwave, psy-orb / psy-orb-pop, flashbang-burst, explosion-small, ricochet-spark,
// double-barrel-blast, armor-shine, amplify-flare, meter-burst) and the flashbang canister prop (models/props).
//
//  * One-shots come from sim events (OnMoveEvent, before the general switch): a move's "fx" events (blinkOut,
//    blinkIn, psyShock, doubleBarrel), the Surge Meter's (amplify, meterBurst), a bullet's bounce, a blast.
//  * Loops follow the sim's state every tick (UpdateMoveLoops, from OnFighters), never events, so they come and go
//    exactly with what they show (and survive a rollback's resimulation): the psychic cage on anyone held
//    (Fighter.psyHold), Darwin's dome through his break, the armour's sheen while a move's armour is on, an orb on
//    each Mind-Split ring in flight.
//  * The armour sheen is a card over the fighter, not masked to his silhouette.
// Reads the sim; never changes it.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        // the sheet loops alive, by what they're on ("grid:<port>", "dome:<port>", "armor:<port>", "orb:<uid>")
        readonly Dictionary<string, (Fx fx, Vector2 off)> moveLoops = new Dictionary<string, (Fx, Vector2)>();
        readonly HashSet<string> loopsWanted = new HashSet<string>();
        static GlbAsset canisterAsset;
        static bool canisterTried;

        static readonly Color PsyViolet = new Color(0.78f, 0.36f, 1f); // his aura #7928CA, brightened to read over the stage

        float HeightOf(int port)
        {
            var f = FxFighter(port);
            var def = f != null ? GameData.Character(f) : null;
            return def != null && def.height > 0 ? (float)def.height : 16;
        }

        // A loop kept at (x, y) (its pivot there) this tick; made the first tick it's wanted.
        void KeepLoop(string key, string sheet, float x, float y, float size, Color tint, bool flip = false, float z = -3.6f, bool phases = true)
        {
            loopsWanted.Add(key);
            if (!moveLoops.TryGetValue(key, out var l) || l.fx == null || l.fx.go == null)
            {
                var d = LoadSheet(sheet);
                if (d == null) return;
                var fx = SheetFx(sheet, x, y, size, tint, true, 0, flip, 1, z, true);
                if (fx == null) return;
                l = (fx, PivotOffset(d, size * d.scale, 0, flip));
                moveLoops[key] = l;
                // a "-loop" with a "-start" and an "-end" (the new pack's): the start once now, the end once as it goes
                string real = Fx60Resolve(sheet);
                if (phases && real != null && real.EndsWith("-loop"))
                {
                    string stem = real.Substring(0, real.Length - 5);
                    if (LoadSheet(stem + "-start") != null) Sheet(stem + "-start", x, y, size, tint, true, 0, flip, 1, z + 0.001f);
                    if (LoadSheet(stem + "-end") != null) loopEnds[key] = (stem + "-end", size, tint, flip, z);
                }
            }
            l.fx.go.transform.localPosition = new Vector3(x + l.off.x, y + l.off.y, z);
            if (loopEnds.TryGetValue(key, out var le)) loopEndAt[key] = new Vector2(x, y);
        }

        // the loops that play an end as they go (KeepLoop), and where each was last kept
        readonly Dictionary<string, (string sheet, float size, Color tint, bool flip, float z)> loopEnds = new Dictionary<string, (string, float, Color, bool, float)>();
        readonly Dictionary<string, Vector2> loopEndAt = new Dictionary<string, Vector2>();

        // A looping sheet stretched from `from` to `to` this tick (a tether: its art runs left to right across the cell),
        // `thick` the cell's height in world units; made the first tick it's wanted, like KeepLoop's.
        void KeepTether(string key, string sheet, Vector2 from, Vector2 to, float thick, float z)
        {
            var mid = (from + to) * 0.5f;
            KeepLoop(key, sheet, mid.x, mid.y, 1, Color.white, false, z, false);
            if (!moveLoops.TryGetValue(key, out var l) || l.fx == null || l.fx.go == null) return;
            var d = to - from;
            var t = l.fx.go.transform;
            t.localPosition = new Vector3(mid.x, mid.y, z);
            t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            t.localScale = new Vector3(Mathf.Max(0.01f, d.magnitude), thick, 1);
        }

        // A shot's looping sheet (the pack's shots point right) kept on a projectile this tick: turned along its flight,
        // mirrored when it flies left so its art stays upright, and set back so its hot head (about 0.12 of the cell ahead
        // of the middle) is on the shot.
        void KeepShot(string key, string sheet, float x, float y, float size, Vector2 v, float z)
        {
            KeepLoop(key, sheet, x, y, size, Color.white, false, z, false);
            var d = LoadSheet(sheet);
            if (d == null || !moveLoops.TryGetValue(key, out var l) || l.fx == null || l.fx.go == null) return;
            bool left = v.x < 0;
            float ang = v.sqrMagnitude < 1e-8f ? 0 : Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg * (left ? -1 : 1);
            var t = l.fx.go.transform;
            float s = size * d.scale;
            t.localRotation = Quaternion.Euler(0, 0, ang);
            t.localScale = new Vector3(left ? -s : s, s * d.aspect, 1);
            var back = (v.sqrMagnitude < 1e-8f ? Vector2.right : v.normalized) * (s * 0.12f);
            t.localPosition = new Vector3(x - back.x, y - back.y, z);
        }

        // The shots drawn by a looping sheet of the pack instead of their model or bolt (ProjectilesView asks, and draws
        // nothing for them): Darwin's psychic wave, Koko's pistol rounds and his explosive slug.
        static string ShotSheet(string charId, string id, bool overcharged = false)
        {
            var nu = Fx60ShotSheet(charId, id, overcharged); // (the new pack's: EffectsView.Fx60.cs)
            if (nu != null) return nu;
            string sheet = null;
            if (DarwinPsyFx && charId == "darwin" && id == "psyWave") sheet = "psy-wave-shot";
            else if (charId == "duddud" && id == "slug") sheet = "slug-shell";
            else if (charId == "duddud" && id != null && IsKokoRound(id)) sheet = "bullet-tracer";
            return sheet != null && HasSheet(sheet) ? sheet : null;
        }

        public static bool DrawsShot(string charId, string id) => ShotSheet(charId, id) != null;

        // A dodge: the pack's person-sized hologram shimmer round them.
        void DodgeShimmer(int port, float x, float y)
        {
            float h = HeightOf(port);
            var who = FxFighter(port);
            if (Fx60On && who != null && (who.charId == "darwin" || who.charId == "duddud")) // the new pack's ghost trail, baked from their own silhouette
            {
                Sheet(who.charId == "darwin" ? "fx60:shared/dodge-afterimage-darwin" : "fx60:shared/dodge-afterimage-koko", x, y + h * 0.5f, h * 1.6f,
                    new Color(1, 1, 1, 0.85f), false, 0, who.facing < 0, 1, -3.66f);
                return;
            }
            Sheet("dodge-shimmer", x, y + h * 0.5f, h * 1.25f, new Color(1, 1, 1, 0.9f), true, 0, false, 1.2f, -3.66f);
        }

        // who's been shown their spot dodge / roll shimmer (until they leave it), and whose armour clang has played
        readonly HashSet<int> dodgeShown = new HashSet<int>(), armorShown = new HashSet<int>();

        int lastTrailFrame = -1;

        // The polished pack's loops and trails for one fighter this tick (EffectsView.Moves.cs's UpdateMoveLoops):
        //  * charging a smash: the swirl drawing in round them and a twinkle at the front (Darwin: his violet orb in his palm);
        //  * a full Surge Meter: the ready aura rising round them;
        //  * Darwin's Psychic Barrier (neutral air): the violet hex dome while it's out;
        //  * launched hard: puffs of smoke left behind them every few frames, fire once the launch is a fast one.
        void PolishedLoops(SimWorld w, Fighter f, CharacterDef def, MoveDef m, bool inMove, float h, float x, float y)
        {
            if (!f.IsActive) return;
            bool darwin = DarwinPsyFx && f.charId == "darwin";
            if (f.charging && (f.state == FState.ATTACK || f.state == FState.SPECIAL || f.state == FState.AIR_ATTACK))
            {
                var hand = darwin && !FighterView.DarwinNewMove(f.move) ? bonePos?.Invoke(f.port, "hand.r") : null;
                if (hand.HasValue) KeepLoop("sphere:" + f.port, "psy-sphere-charge", hand.Value.x, hand.Value.y, h * 0.6f, Color.white, false, -3.75f);
                else KeepLoop("swirl:" + f.port, "charge-swirl", x, y + h * 0.45f, h * 0.95f, new Color(1, 1, 1, 0.35f), false, -3.5f); // (small and faint: the rim light carries the charge, FighterView.Surge.cs)
                KeepLoop("glint:" + f.port, "smash-charge-glint", x + f.facing * h * 0.35f, y + h * 0.8f, h * 0.55f, Color.white, false, -3.77f);
            }
            if (f.surge >= 100 - 1e-6) KeepLoop("aura:" + f.port, "final-ready-aura", x, y, h * 1.7f, new Color(1, 1, 1, 0.75f), false, -3.3f);
            if (darwin && inMove && f.move == "nair" && m.hitboxes.Count > 0)
            {
                int from = int.MaxValue;
                foreach (var hb in m.hitboxes) { from = Mathf.Min(from, hb.start); }
                if (f.stateFrame >= from - 2 && f.stateFrame < 23)
                    KeepLoop("barrier:" + f.port, "psy-barrier", x, y - h * 0.15f, h * 2.1f, new Color(1, 1, 1, 0.45f), false, -3.45f); // (see-through: the pose inside reads)
            }
            if (!lowFx && w.frame != lastTrailFrame && (f.state == FState.TUMBLE || f.state == FState.HITSTUN) && (w.frame + f.port) % 3 == 0)
            {
                float vx = (float)f.vx, vy = (float)f.vy, speed = Mathf.Sqrt(vx * vx + vy * vy);
                if (speed > 2.2f)
                {
                    float ang = Mathf.Atan2(-vy, -vx) * Mathf.Rad2Deg; // the puff's tail points back along the path
                    bool fire = speed > 3.6f;
                    Sheet(fire ? "launch-fire-trail" : "launch-smoke-trail", x, y + h * 0.45f, h * (fire ? 0.9f : 0.75f),
                          fire ? Color.white : new Color(1, 1, 1, 0.75f), fire, ang, false, 1.3f, -3.4f);
                }
            }
        }

        // Darwin's levitation and power, from the art pack's grey sheets tinted his violet: the psychic field under his feet
        // while he floats over the floor (fading in as he settles, and left fading where it was when he leaves it), wisps
        // pouring off his feet as he moves, and the aura rising round him while he charges a smash or uses an amplified
        // special. (FighterView.Psychic.cs draws his motes and his palm's charge, and says where his feet are.)
        readonly Dictionary<int, (float a, Vector3 at, float wisp)> psyHover = new Dictionary<int, (float, Vector3, float)>();

        void DarwinLoops(Fighter f, bool inMove, float h, float x, float y)
        {
            if (!HasSheet("psy-hover")) return;
            var tint = Color.Lerp(Psy, PsyPale, 0.3f);
            var feet = new Vector3(x, y, 0);
            bool shown = FighterView.PsyFeet.TryGetValue(f.port, out var wf);
            if (shown && root != null)
            {
                var lf = root.InverseTransformPoint(wf);
                feet = new Vector3(lf.x, lf.y, 0);
            }
            bool floating = shown && f.IsActive && f.grounded && f.state != FState.KNOCKDOWN && f.state != FState.DOWN_WAIT
                            && f.state != FState.LEDGE_HANG && f.state != FState.LEDGE_CATCH && f.state != FState.RESPAWN;
            psyHover.TryGetValue(f.port, out var hv);
            if (floating) { hv.a = Mathf.Min(1, hv.a + 1 / 9f); hv.at = feet; }
            else hv.a = Mathf.Max(0, hv.a - 1 / 12f);
            if (hv.a > 0)
            {
                var (hp, hk) = Nearer(hv.at, 3.6f);
                KeepLoop("hover:" + f.port, "psy-hover", hp.x, hp.y, h * 0.9f * hk, tint, false, hp.z);
                if (moveLoops.TryGetValue("hover:" + f.port, out var hl) && hl.fx != null && hl.fx.mat != null)
                {
                    var c = tint;
                    c.a = hv.a * 0.95f;
                    hl.fx.mat.SetColor(ColorId, c);
                }
            }
            // wisps off his feet as he moves over the floor, more the faster he goes (each left where it formed: they trail him)
            float speed = Mathf.Abs((float)f.vx);
            if (floating && speed > 0.12f)
            {
                hv.wisp += (2 + 6 * Mathf.Min(1, speed / 1.3f)) / 60f;
                while (hv.wisp >= 1)
                {
                    hv.wisp -= 1;
                    var (wp, wk) = Nearer(feet + new Vector3(Random.Range(-0.08f, 0.08f) * h, 0, 0), 3.6f);
                    Sheet("psy-wisp", wp.x, wp.y, h * Random.Range(0.6f, 0.8f) * wk, tint, true, 0, Random.value < 0.5f,
                        Random.Range(0.9f, 1.15f), wp.z);
                }
            }
            else hv.wisp = 0;
            psyHover[f.port] = hv;
            // the aura: rising with a smash's charge, full through an amplified special
            bool amp = inMove && f.move != null && f.move.EndsWith("Amp");
            if ((f.charging || amp) && f.IsActive)
            {
                float charge = f.charging ? Mathf.Clamp01(f.chargeFrames / 60f) : 1;
                var (ap, ak) = Nearer(new Vector3(x, y - h * 0.02f, 0), 3.3f);
                KeepLoop("psyaura:" + f.port, "psy-aura", ap.x, ap.y, h * 1.05f * ak, tint, false, ap.z);
                if (moveLoops.TryGetValue("psyaura:" + f.port, out var al) && al.fx != null && al.fx.mat != null)
                {
                    var c = tint;
                    c.a = amp ? 0.9f : 0.5f + 0.45f * charge;
                    al.fx.mat.SetColor(ColorId, c);
                }
            }
        }

        // A spent shell flicked out of Koko's pistol, tumbling back over his shoulder and falling away (the art pack's
        // shell-casing: its eight frames are one spin). One a shot, at most one every few frames (a spread fires many at once).
        readonly Dictionary<int, int> casingFrame = new Dictionary<int, int>();

        void ShellCasing(int port, float x, float y, bool back, int frame)
        {
            var d = LoadSheet("shell-casing");
            if (d == null) return;
            if (casingFrame.TryGetValue(port, out var last) && frame >= last && frame - last < 3) return;
            casingFrame[port] = frame;
            var fx = SheetFx("shell-casing", x, y, 4, Color.white, false, 0, false, 1, -3.55f, true);
            if (fx == null) return;
            float dir = back ? 1 : -1; // out behind the shot
            var v = new Vector2(dir * Random.Range(0.18f, 0.35f), Random.Range(0.35f, 0.6f));
            float spin = Random.Range(0.35f, 0.6f) * (Random.value < 0.5f ? -1 : 1), f0 = Random.Range(0, d.frames);
            var p0 = fx.go.transform.localPosition;
            fx.life = Random.Range(38f, 50f);
            fx.update = (q, t) =>
            {
                float a = q.age;
                q.go.transform.localPosition = p0 + new Vector3(v.x * a, v.y * a - 0.018f * a * a, 0);
                q.mat.SetVector(FrameId, new Vector4(d.cols, d.rows, Mathf.Floor(Mathf.Repeat(f0 + a * spin, d.frames)), 0));
                var c = Color.white;
                c.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1, t));
                q.mat.SetColor(ColorId, c);
            };
        }

        void UpdateMoveLoops(SimWorld w)
        {
            loopsWanted.Clear();
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                if (def == null) continue;
                float h = def.height > 0 ? (float)def.height : 16, x = (float)f.x, y = (float)f.y;
                // held still by a psychic hold (Neural Lock, the dome): the violet cage round them, its foot at theirs
                if (f.psyHold > 0 && !HeldByJoker(f)) KeepLoop("grid:" + f.port, "psy-grid", x, y - h * 0.05f, h * 1.5f, Color.white, false, -3.9f);
                // ...and the mind link: firing signal running from the brain of whoever holds them to their middle
                var holder = f.psyHold > 0 && f.psyHoldBy >= 0 && f.psyHoldBy != f.port && !HeldByJoker(f) ? FxFighter(f.psyHoldBy) : null;
                if (holder != null)
                {
                    float hh = HeightOf(holder.port);
                    KeepTether("link:" + f.port, "mind-link", new Vector2((float)holder.x, (float)holder.y + hh * 0.92f),
                        new Vector2(x, y + h * 0.5f), h * 0.35f, -3.85f);
                }
                // dazed (a broken shield, a stun): the stars and sparks circling over their head (its art sits in the
                // sheet's top half, so the pivot goes a little below the head); love-stun hearts stay FighterView's
                if (((f.state == FState.DIZZY && !f.passedOut) || f.state == FState.SHIELD_BREAK) && !f.loveStun && !f.kneel)
                    KeepLoop("dizzy:" + f.port, "dizzy-stars", x, y + h * 0.84f, h * 0.9f, Color.white, false, -3.7f);
                // shielding: the pack's see-through hexagon bubble in their colour, as big as the sim's shield (shrinking as it
                // wears down), out in front of the body like FighterView's (which it replaces)
                if (f.state == FState.SHIELD || f.state == FState.SHIELD_STUN)
                {
                    float sr = (float)def.shieldR * (0.35f + 0.65f * Mathf.Clamp01((float)(f.shieldHP / Mech.SHIELD_MAX)));
                    var (sc, snk) = Nearer(new Vector3(x, y + (float)def.shieldY, 0), (float)def.shieldR);
                    KeepLoop("shield:" + f.port, "shield-bubble", sc.x, sc.y, 2 * sr * snk, PlayerTint(f.port, 0.25f), false, sc.z);
                    var sd = LoadSheet("shield-bubble");
                    if (sd != null && moveLoops.TryGetValue("shield:" + f.port, out var sl) && sl.fx != null && sl.fx.go != null)
                        sl.fx.go.transform.localScale = new Vector3(2 * sr * snk * sd.scale, 2 * sr * snk * sd.scale * sd.aspect, 1);
                }
                // waiting on the respawn pad: the pack's hovering hexagon pad in their colour (FighterView hides its plain one)
                if (f.state == FState.RESPAWN)
                    KeepLoop("pad:" + f.port, "respawn-pad", x, y - 1.2f, 17, PlayerTint(f.port, 0.45f), false, -3.3f);
                // frozen by Darwin's Checkmate: the pack's chessboard lock-on ring round them until his finish
                if (f.mateLock && f.IsActive)
                    KeepLoop("mate:" + f.port, "checkmate-target", x, y + h * 0.5f, h * 1.6f, Color.white, false, -3.86f);
                // a spot dodge or a roll: the shimmer once as it starts
                if (f.state == FState.SPOT_DODGE || f.state == FState.ROLL)
                {
                    if (dodgeShown.Add(f.port) && HasSheet("dodge-shimmer")) DodgeShimmer(f.port, x, y);
                }
                else dodgeShown.Remove(f.port);
                MoveDef m = null;
                bool inMove = (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK)
                    && f.move != null && def.moves.TryGetValue(f.move, out m);
                // Darwin's break: the calm dome over him while it's out
                if (DarwinPsyFx && inMove && f.charId == "darwin" && f.move == "burst" && f.stateFrame <= 34)
                    KeepLoop("dome:" + f.port, "psy-dome", x, y - 0.5f, h * 1.8f, Color.white, false, -3.4f);
                // a move's armour on (Koko's Hydraulic Haymaker): the metal sheen across him
                // (and the pack's clang once as it switches on; Cairn's is only his shell)
                if (inMove && def.cairn == null && def.kurenai == null && m.armorFrom.HasValue && m.armorTo.HasValue && f.stateFrame >= m.armorFrom.Value && f.stateFrame <= m.armorTo.Value)
                {
                    if (armorShown.Add(f.port)) Sheet("armor-up", x, y + h * 0.5f, h * 1.4f, Color.white, true, 0, false, 1.2f, -3.66f);
                    KeepLoop("armor:" + f.port, "armor-shine", x, y + h * 0.5f, h * 1.1f, Color.white, f.facing < 0, -3.8f);
                }
                else armorShown.Remove(f.port);
                if (DarwinPsyFx && f.charId == "darwin") DarwinLoops(f, inMove, h, x, y);
                PolishedLoops(w, f, def, m, inMove, h, x, y);
            }
            // Mind-Split's rings in flight: an orb on each
            foreach (var p in w.projectiles)
                if (p.id != null && p.id.StartsWith("psyRing") && !p.dead)
                {
                    float r = 2;
                    var cd = GameData.Character(p);
                    if (cd != null && cd.projectiles.TryGetValue(p.id, out var pd) && pd.r > 0) r = (float)pd.r;
                    KeepLoop("orb:" + p.uid, "psy-orb", (float)p.x, (float)p.y, r * 6, Color.white);
                }
            // the shots the pack draws (ShotSheet): Darwin's wave, Koko's rounds and slug, turned along their flight
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.id == null) continue;
                var sheet = ShotSheet(p.charId, p.id, p.big > 1);
                if (sheet == null || sheet == "-") continue;
                var v = new Vector2((float)p.vx, (float)p.vy);
                if (v.sqrMagnitude < 1e-8f) v = new Vector2(p.facing < 0 ? -1 : 1, 0);
                if (p.charId == "duddud" && KokoShot("kshot:" + p.uid, p.id, (float)p.x, (float)p.y, v, (float)p.big)) continue;
                float size = sheet.StartsWith("fx60") ? Fx60ShotSize(sheet) * (float)p.big : sheet == "psy-wave-shot" ? 30 : sheet == "slug-shell" ? 15 : 13;
                KeepShot("shot:" + p.uid, sheet, (float)p.x, (float)p.y, size, v, -3.5f);
            }
            Props3DLoops(w); // the 3D effect props' loops: barrier, orb, brain glow, gripping hand, Koko's rounds (EffectsView.Props3D.cs)
            EchoTrails(w); // Echo's rolls (EffectsView.Echo.cs)
            KitTrails(w); // Darwin's and Koko's cues and trails (EffectsView.DarwinKoko.cs)
            Fx60Loops(w); // the new pack's character loops and move cues (EffectsView.Fx60.cs)
            lastTrailFrame = w.frame;
            // whatever isn't wanted now ends at once
            List<string> gone = null;
            foreach (var kv in moveLoops)
                if (!loopsWanted.Contains(kv.Key)) (gone ??= new List<string>()).Add(kv.Key);
            if (gone != null)
                foreach (var k in gone)
                {
                    var fx = moveLoops[k].fx;
                    if (fx != null) fx.life = fx.age; // (Update removes it this frame)
                    moveLoops.Remove(k);
                    if (loopEnds.TryGetValue(k, out var le)) // (its end, where it was last)
                    {
                        if (loopEndAt.TryGetValue(k, out var at)) Sheet(le.sheet, at.x, at.y, le.size, le.tint, true, 0, le.flip, 1, le.z);
                        loopEnds.Remove(k);
                        loopEndAt.Remove(k);
                    }
                }
        }

        // The pack's one-shots; true if the event is fully handled here (the general switch skips it).
        bool OnMoveEvent(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y;
            switch (e.type)
            {
                case "blinkOut": // Astral Blink: gone in a streak...
                {
                    float s = e.r > 0 ? (float)e.r : 9;
                    Sheet("blink-out", x + (float)e.dx, y + (float)e.dy, s * 4, Color.white, true, 0, (FxFighter(e.port)?.facing ?? 1) < 0);
                    return true;
                }
                case "blinkIn": // ...and back with a shockwave where he comes out
                {
                    float s = e.r > 0 ? (float)e.r : 13;
                    Sheet("blink-in", x + (float)e.dx, y + (float)e.dy, s * 3, Color.white);
                    Ring(x + (float)e.dx, y + (float)e.dy, Psy, s * 1.4f, 14);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    return true;
                }
                case "psyShock": // Total Recall: out of his whole body
                {
                    float s = e.r > 0 ? (float)e.r : 12;
                    Sheet("psy-shockwave", x + (float)e.dx, y + (float)e.dy, s * 3.4f, Color.white);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                }
                case "doubleBarrel": // Hydraulic Haymaker: both barrels, pointing his way
                    Sheet("double-barrel-blast", x + (float)e.dx, y + (float)e.dy, HeightOf(e.port) * 1.5f, Color.white, true, 0, e.dx < 0);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                case "amplify": // a special amplified: the gold crown
                {
                    float h = HeightOf(e.port);
                    Sheet("amplify-flare", x, y + h * 0.75f, h * 1.3f, Color.white);
                    Flash(x, y + h * 0.5f, new Color(1f, 0.85f, 0.35f), h * 0.9f, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                }
                case "meterBurst": // the break out of a combo
                {
                    float h = HeightOf(e.port);
                    Sheet("meter-burst", x, y + h * 0.5f, h * 2.4f, Color.white);
                    Flash(x, y + h * 0.5f, Color.white, h * 1.2f, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                }
                case "psyLock": // the cage itself is a loop (UpdateMoveLoops): the pack's neural lines rushing in as it closes
                    if (HasSheet("lock-close")) Sheet("lock-close", x, y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 2f, Color.white, true, 0, false, 1.3f, -3.62f);
                    else Sheet("psy-ring", x, y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 2.2f, Color.white, true, 0, false, 1.2f, -3.62f);
                    return true;
                case "bounce" when e.id != null && (e.id.StartsWith("trickShot") || e.id.StartsWith("pinball")):
                    Sheet("ricochet-spark", x, y, 12, Color.white, true, 0, e.dx < 0);
                    return true;
                case "explode" when e.id == "flashbang": return true; // (its pop is the canister's: below)
                case "explode" when e.id == "slugBlast": // the Mag-Dump's last round
                {
                    float s = e.r > 0 ? (float)e.r : 6;
                    Sheet("explosion-small", x, y, s * 4.5f, Color.white, false);
                    Sheet("cartoon-boom", x, y, s * 5f, Color.white, true, 0, false, 1.1f, -3.62f);
                    Flash(x, y, new Color(1f, 0.7f, 0.3f), s * 2, 10);
                    PropSmoke(x, y, s * 3.2f);
                    PropRing(x, y - s * 0.5f, new Color(1f, 0.75f, 0.4f, 0.6f), s * 4, 16);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                }
                case "burst" when e.id == "psyPop": // a Mind-Split ring popping
                    Sheet("psy-orb-pop", x, y, 18, Color.white);
                    return true;
                case "projectile" when e.id == "flashbang":
                    Flashbang(e.port, x, y);
                    return true;
            }
            return false;
        }

        static GlbAsset psyFistAsset;
        static bool psyFistTried;

        static void PsyFistModel()
        {
            if (psyFistTried) return;
            psyFistTried = true;
            string path = Path.Combine(Application.streamingAssetsPath, "models", "props", "psy_fist.glb");
            if (File.Exists(path)) psyFistAsset = GlbLoader.Load(path, (tex, col) => Mats.Unlit(Color.white, true));
        }

        // Darwin's Mindbreaker Fist: the pack's giant see-through telekinetic fist (models/props/psy_fist.glb) driven out
        // from his punching hand to the burst, then held a moment and faded. Drawn in his violet, additive.
        void PsyFist(int port, float x, float y)
        {
            PsyFistModel();
            if (psyFistAsset == null || root == null) return;
            float h = HeightOf(port);
            float facing = (FxFighter(port)?.facing ?? 1) < 0 ? -1 : 1;
            var go = psyFistAsset.Instantiate(root);
            go.name = "Psychic fist";
            var mat = Mats.Unlit(new Color(0.71f, 0.36f, 1f, 0.6f), true); // #B65CFF
            var b = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
            float len = any && b.size.x > 1e-4f ? b.size.x : 1; // (its +X points from the wrist to the knuckles)
            float k = h * 0.75f / len;
            go.transform.localRotation = Quaternion.Euler(0, facing < 0 ? 180 : 0, 0);
            float fromX = x - facing * h * 0.55f, toX = x - facing * h * 0.2f; // the knuckles end at the burst
            var fx = new Fx { go = go, mat = mat, life = 22 };
            fx.update = (f, t) =>
            {
                float u = Mathf.Clamp01(f.age / 5f);                      // driven out over 5 frames
                float px = Mathf.Lerp(fromX, toX, 1 - (1 - u) * (1 - u));
                f.go.transform.localPosition = new Vector3(px, y, -3.5f);
                f.go.transform.localScale = Vector3.one * k * Mathf.Lerp(0.8f, 1.05f, u);
                var c = new Color(0.71f, 0.36f, 1f, 0.6f);
                c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, t)); // breaking up into the impact
                f.mat.SetColor("_Color", c);
            };
            fx.update(fx, 0);
            live.Add(fx);
        }

        static void CanisterModel()
        {
            if (canisterTried) return;
            canisterTried = true;
            string path = Path.Combine(Application.streamingAssetsPath, "models", "props", "flashbang-canister.glb");
            if (!File.Exists(path)) return;
            canisterAsset = GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
            if (canisterAsset == null) return;
            foreach (var r in canisterAsset.template.GetComponentsInChildren<Renderer>(true))
                foreach (var mm in r.sharedMaterials)
                    if (mm != null) { BrawlCircuit.Render.Looks.Apply(mm, "painted"); mm.SetFloat("_Outline", 0); }
        }

        // Koko's break: the canister clinks down at his feet, then the white pop (the sim's stun lands at once; the
        // canister is only up for a few frames before it)
        void Flashbang(int port, float x, float y)
        {
            float h = HeightOf(port);
            var fighter = FxFighter(port);
            float floorY = fighter != null ? (float)fighter.y : y;
            GameObject can = null;
            CanisterModel();
            if (canisterAsset != null && root != null)
            {
                can = canisterAsset.Instantiate(root);
                can.name = "Flashbang canister";
                // sized from its own bounds: about a seventh of his height
                var b = new Bounds();
                bool any = false;
                foreach (var r in can.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                float tall = any && b.size.y > 1e-4f ? b.size.y : 1;
                can.transform.localScale = Vector3.one * (h * 0.14f / tall);
                can.transform.localRotation = Quaternion.Euler(0, 30, 75);
                can.transform.localPosition = new Vector3(x, floorY, -1);
                foreach (var t in can.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
            }
            float popX = x, popY = floorY + h * 0.15f;
            Later(4, () =>
            {
                if (can != null) Object.Destroy(can);
                Sheet("flashbang-burst", popX, popY, h * 3.2f, Color.white);
                Flash(popX, popY, Color.white, h * 3, 14, 1);
                PropSmoke(popX, popY - h * 0.1f, h * 1.4f);
                shakeRequest = Mathf.Max(shakeRequest, 3);
            });
        }
    }
}
