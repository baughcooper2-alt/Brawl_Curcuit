// =============================================================================
// ImpactPlan.cs - which sounds a landed hit plays, how loud and at what pitch.
// Every impact is built on the game's signature hit (sounds/combat/hit_*: the
// "circuit SMACK", see tools/sounds/make_combat_sounds.py), layered up by
// strength:
//
//   tap     a light jab: the short, bright version alone
//   smack   medium: the signature + a touch of bass
//   whack   heavy: the deep version + bass thump + crunch
//   kraack  smash: the explosive version + thump + crunch + a sub boom that
//           grows with the smash's charge (and drops the pitch: deeper)
//   crit    a sweetspot / full-charge finisher / a hit that will KO: the
//           critical stinger replaces the core, with the heavy layers
//   meteor  sent down at someone in the air: the downward impact
//
// Bare-handed / bare-footed strikes (CombatAudio.StrikeOf: a punch or a kick,
// no weapon or prop in hand) use the punch / kick hit instead of the
// signature core (sounds/combat/hit_punch, hit_kick), the heavy layers still
// under it for heavy ones, the critical / meteor ones on top.
//
// then the attack's own layer (its character / move profile: a laser zap, a
// rocky crunch, a metal clank...), a clank if the one hit has a metal body,
// and a little whoosh on aerials. Pitch drops a little as power rises, rises a
// little with each hit of a combo; volume grows with power but within a fixed
// range (strength is told by the layers, not by loudness).
// Plain C#: the same plan is tested outside Unity.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Feel;

namespace BrawlCircuit.Audio
{
    public struct SoundLayer
    {
        public string category;
        public float volume, pitch;
        public int priority; // the core of a hit 3, its bass / crunch 2, flavour 1 (lower ones are cut first when voices run out)
        public float delay;  // seconds after the core (a few ms apart: their peaks don't pile up, and it lands as one punchy hit)

        public override string ToString() => $"{category}@{volume:0.00}/{pitch:0.00}";
    }

    public static class ImpactPlan
    {
        static void Add(List<SoundLayer> to, string cat, double vol, double pitch, int prio)
        {
            if (vol > 0.01) to.Add(new SoundLayer { category = cat, volume = (float)vol, pitch = (float)pitch, priority = prio, delay = Delay(cat) });
        }

        // The core lands first; its crunch a hair later, the bass, the flavour layers and the boom a few ms after.
        public static float Delay(string cat) =>
            cat.StartsWith("hit_crack") ? 0.0015f : cat.StartsWith("hit_thump") ? 0.006f : cat.StartsWith("hit_boom") ? 0.012f
            : cat.StartsWith("mat_") || cat.StartsWith("swing_") ? 0.008f : 0;

        // How hot each kind of sound file is (tools/sounds/make_combat_sounds.py PEAKS): to estimate a stack's peak.
        static double Peak(string cat) =>
            cat.StartsWith("hit_tap") ? 0.8 : cat.StartsWith("hit_thump") ? 0.7 : cat.StartsWith("hit_crack") ? 0.5 : cat.StartsWith("hit_boom") ? 0.6
            : cat.StartsWith("hit_") ? 0.9 : cat.StartsWith("swing_") ? 0.4 : cat.StartsWith("shield_") ? 0.75 : 0.55;

        // Stacks are kept within a budget: the core keeps its level, the layers under it give way so the whole never
        // gets much past full scale (strength comes across in what's layered, not in raw loudness).
        public static double Budget = 1.22;

        static void Fit(List<SoundLayer> to)
        {
            double core = 0, rest = 0;
            foreach (var l in to) if (l.priority >= 3) core += l.volume * Peak(l.category); else rest += l.volume * Peak(l.category);
            if (rest <= 0 || core + rest <= Budget) return;
            float k = (float)Math.Max(0.35, (Budget - core) / rest);
            for (int i = 0; i < to.Count; i++)
                if (to[i].priority < 3) { var l = to[i]; l.volume *= k; to[i] = l; }
        }

        // victims: how many this attack hit in the same tick (one sound for all of them, a little fuller).
        // combo: how many hits on this fighter came just before it (CombatAudio counts them).
        // strike: "punch" / "kick" for a bare-handed / bare-footed hit (their own hit sound is the core), else null.
        public static void Build(AttackInfo a, string victimBody, int combo, int victims, AudioTuning t, List<SoundLayer> to, string strike = null)
        {
            to.Clear();
            double p = a.power, fx = a.fx?.Volume ?? 1;
            double vol = fx * t.impacts * Math.Min(1.25, 1 + 0.12 * Math.Max(0, victims - 1));
            double pitch = (1.03 - 0.07 * p) * (a.fx?.Pitch ?? 1) * (1 - t.chargePitchDrop * a.charge)
                           * (1 + Math.Min(t.comboPitchMax, t.comboPitchStep * combo));
            if (a.kind == AttackKind.Projectile) { pitch *= 1.05; vol *= 0.92; }

            if (a.kind == AttackKind.Pummel)
            {
                Add(to, strike != null ? "hit_punch" : "hit_tap", 0.42 * vol, 1.16 * pitch, 2);
                return;
            }

            int tier = a.tier;
            string core = tier == 0 ? "hit_tap" : tier == 1 ? "hit_smack" : tier == 2 ? "hit_whack" : "hit_kraack";
            double coreVol = tier == 0 ? 0.58 + 0.25 * p : tier == 1 ? 0.72 + 0.15 * p : tier == 2 ? 0.85 : 0.88;
            if (strike != null)
            {
                // a punch / a kick: its own hit, a touch deeper the harder it is; a critical or meteor one rings on top
                Add(to, "hit_" + strike, (0.62 + 0.3 * p) * vol, pitch * (1.04 - 0.1 * p), 3);
                if (a.crit) { Add(to, "hit_crit", 0.5 * vol, pitch, 2); tier = Math.Max(tier, 2); }
                else if (a.meteor) Add(to, "hit_meteor", 0.45 * vol, pitch, 2);
            }
            else
            {
                if (a.crit) { core = "hit_crit"; coreVol = 0.88; tier = Math.Max(tier, 2); }
                else if (a.meteor && tier >= 2) { core = "hit_meteor"; coreVol = 0.88; }
                Add(to, core, coreVol * vol, pitch, 3);
                if (a.meteor && !a.crit && tier < 2) Add(to, "hit_meteor", 0.4 * vol, pitch, 2);
            }
            if (strike != null && tier < 2) tier = 0; // a light / medium punch or kick: its own hit says it all

            // the heavy layers
            switch (tier)
            {
                case 1:
                    Add(to, "hit_thump", (0.15 + 0.2 * p) * vol, pitch, 2);
                    break;
                case 2:
                    Add(to, "hit_thump", (0.4 + 0.15 * p) * vol, pitch, 2);
                    Add(to, "hit_crack", (0.28 + 0.15 * p) * vol, pitch, 2);
                    break;
                case 3:
                    Add(to, "hit_thump", (0.48 + 0.1 * p) * vol, pitch, 2);
                    Add(to, "hit_crack", (0.38 + 0.12 * p) * vol, pitch, 2);
                    Add(to, "hit_boom", (0.18 + 0.12 * p + 0.35 * a.charge) * vol, pitch, 2);
                    break;
            }
            if (a.crit && tier < 3) Add(to, "hit_boom", 0.3 * vol, pitch, 2);

            // its own flavour: the attack's layer, the victim's body, an aerial's whoosh
            if (a.fx?.Layer != null) Add(to, a.fx.Layer, (0.26 + 0.3 * p) * a.fx.LayerVolume * t.layers * vol, pitch, 1);
            if (a.fx?.Layer2 != null) Add(to, a.fx.Layer2, (0.2 + 0.25 * p) * a.fx.Layer2Volume * t.layers * vol, pitch, 1);
            if (victimBody != null && a.fx?.Layer != "mat_" + victimBody && a.fx?.Layer2 != "mat_" + victimBody)
                Add(to, "mat_" + victimBody, (0.2 + 0.2 * p) * t.layers * vol, pitch, 1);
            if (a.kind == AttackKind.Aerial) Add(to, "swing_light", 0.22 * vol, 1.15 * pitch, 1);
            Fit(to);
        }

        // A hit on a shield: the shield guard sound (sounds/combat/shield_guard), deeper for heavier hits, with a bass
        // thump under the heaviest, plus a whisper of the attack's layer.
        public static void Shield(double dmg, HitFxEntry fx, AudioTuning t, List<SoundLayer> to)
        {
            to.Clear();
            double k = Math.Max(0, Math.Min(1, (dmg - 2) / 16));
            double vol = t.shields * (fx?.Volume ?? 1);
            Add(to, "shield_guard", (0.6 + 0.3 * k) * vol, 1.04 - 0.14 * k, 3);
            if (k > 0.6) Add(to, "hit_thump", 0.25 * vol, 1.1, 1);
            if (fx?.Layer != null) Add(to, fx.Layer, 0.16 * fx.LayerVolume * t.layers * vol, 1.1, 1);
            Fit(to);
        }
    }
}
