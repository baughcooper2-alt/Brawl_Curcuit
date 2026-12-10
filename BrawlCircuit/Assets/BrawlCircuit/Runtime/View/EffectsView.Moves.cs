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

        static readonly Color PsyViolet = new Color(0.75f, 0.55f, 1f);

        float HeightOf(int port)
        {
            var f = FxFighter(port);
            var def = f != null ? GameData.Character(f.charId) : null;
            return def != null && def.height > 0 ? (float)def.height : 16;
        }

        // A loop kept at (x, y) (its pivot there) this tick; made the first tick it's wanted.
        void KeepLoop(string key, string sheet, float x, float y, float size, Color tint, bool flip = false, float z = -3.6f)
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
            }
            l.fx.go.transform.localPosition = new Vector3(x + l.off.x, y + l.off.y, z);
        }

        void UpdateMoveLoops(SimWorld w)
        {
            loopsWanted.Clear();
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f.charId);
                if (def == null) continue;
                float h = def.height > 0 ? (float)def.height : 16, x = (float)f.x, y = (float)f.y;
                // held still by a psychic hold (Neural Lock, the dome): the violet cage round them, its foot at theirs
                if (f.psyHold > 0) KeepLoop("grid:" + f.port, "psy-grid", x, y - h * 0.05f, h * 1.5f, Color.white, false, -3.9f);
                MoveDef m = null;
                bool inMove = (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK)
                    && f.move != null && def.moves.TryGetValue(f.move, out m);
                // Darwin's break: the calm dome over him while it's out
                if (inMove && f.charId == "darwin" && f.move == "burst" && f.stateFrame <= 34)
                    KeepLoop("dome:" + f.port, "psy-dome", x, y - 0.5f, h * 1.8f, Color.white, false, -3.4f);
                // a move's armour on (Koko's Hydraulic Haymaker): the metal sheen across him
                if (inMove && m.armorFrom.HasValue && m.armorTo.HasValue && f.stateFrame >= m.armorFrom.Value && f.stateFrame <= m.armorTo.Value)
                    KeepLoop("armor:" + f.port, "armor-shine", x, y + h * 0.5f, h * 1.1f, Color.white, f.facing < 0, -3.8f);
            }
            // Mind-Split's rings in flight: an orb on each
            foreach (var p in w.projectiles)
                if (p.id != null && p.id.StartsWith("psyRing") && !p.dead)
                {
                    float r = 2;
                    var cd = GameData.Character(p.charId);
                    if (cd != null && cd.projectiles.TryGetValue(p.id, out var pd) && pd.r > 0) r = (float)pd.r;
                    KeepLoop("orb:" + p.uid, "psy-orb", (float)p.x, (float)p.y, r * 6, Color.white);
                }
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
                case "meterBurst": // the 2-bar break
                {
                    float h = HeightOf(e.port);
                    Sheet("meter-burst", x, y + h * 0.5f, h * 2.4f, Color.white);
                    Flash(x, y + h * 0.5f, Color.white, h * 1.2f, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                }
                case "psyLock": // the cage itself is a loop (UpdateMoveLoops): a ring as it closes
                    Ring(x, y + HeightOf(e.port) * 0.5f, PsyViolet, 16, 18);
                    return true;
                case "bounce" when e.id != null && (e.id.StartsWith("trickShot") || e.id.StartsWith("pinball")):
                    Sheet("ricochet-spark", x, y, 12, Color.white, true, 0, e.dx < 0);
                    return true;
                case "explode" when e.id == "flashbang": return true; // (its pop is the canister's: below)
                case "explode" when e.id == "slugBlast": // the Mag-Dump's last round
                {
                    float s = e.r > 0 ? (float)e.r : 6;
                    Sheet("explosion-small", x, y, s * 4.5f, Color.white, false);
                    Flash(x, y, new Color(1f, 0.7f, 0.3f), s * 2, 10);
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

        // Koko's break: the canister clinks down at his feet, then the white pop (the sim's stun lands at once; the
        // canister is only up for a few frames before it)
        void Flashbang(int port, float x, float y)
        {
            float h = HeightOf(port);
            var fighter = FxFighter(port);
            float floorY = fighter != null ? (float)fighter.y : y;
            GameObject can = null;
            if (!canisterTried)
            {
                canisterTried = true;
                string path = Path.Combine(Application.streamingAssetsPath, "models", "props", "flashbang-canister.glb");
                if (File.Exists(path))
                {
                    canisterAsset = GlbLoader.Load(path, (tex, col) => Mats.Model(col, tex));
                    if (canisterAsset != null)
                        foreach (var r in canisterAsset.template.GetComponentsInChildren<Renderer>(true))
                            foreach (var mm in r.sharedMaterials)
                                if (mm != null) { BrawlCircuit.Render.Looks.Apply(mm, "painted"); mm.SetFloat("_Outline", 0); }
                }
            }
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
                shakeRequest = Mathf.Max(shakeRequest, 3);
            });
        }
    }
}
