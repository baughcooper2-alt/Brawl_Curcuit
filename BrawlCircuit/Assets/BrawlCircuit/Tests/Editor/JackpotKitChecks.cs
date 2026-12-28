// =============================================================================
// JackpotKitChecks.cs - Jackpot's kit (data/characters/jackpot.json; Sim/Engine/Jackpot.cs; the owner's list is
// docs/jackpot-moveset.md): every listed move there with a clip of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class JackpotKitChecks
    {
        static readonly string[] Attacks = { "jab1", "jab2", "jab3", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair" };
        static readonly string[] Others =
        {
            "dairLand", "nspecial", "sspecial", "uspecial", "dspecial", "slotWin", "slotLose", "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow",
            "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack", "super1", "super2", "breaker", "breakerThrow", "spearLand", "lidLand", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, int seed = 1, string foe = "darwin")
        {
            var cfg = new WorldConfig { stageId = "finalline", seed = (uint)seed, stocks = 3, skipCountdown = true, surge = false, supers = false };
            cfg.players.Add(new PlayerConfig { charId = "jackpot" });
            cfg.players.Add(new PlayerConfig { charId = foe });
            var w = SimWorld.Create(cfg);
            Run(w, 90);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = a.prevX = 0; a.facing = 1;
            b.x = b.prevX = gap; b.facing = -1;
            a.invincible = b.invincible = 0;
            return w;
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Action each = null)
        {
            var inp = new InputFrame[2];
            for (int k = 0; k < n; k++)
            {
                inp[0] = p0(k);
                inp[1] = InputFrame.Neutral;
                w.Step(inp);
                each?.Invoke();
            }
        }

        static void Run(SimWorld w, int n, Action each = null) => Drive(w, n, k => InputFrame.Neutral, each);

        static void Lift(Fighter f, double x, double y)
        {
            f.x = f.prevX = x; f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        static void Give(Fighter f, int what, int hits = 5) { f.junk = what; f.junkHits = hits; f.junkInst = -1; }

        public static string EveryMove()
        {
            var c = GameData.Character("jackpot");
            var anims = new HashSet<string>();
            var ids = new List<string>(Others);
            foreach (var a in Attacks) { ids.Add(a); for (int j = 1; j <= 3; j++) ids.Add(a + "J" + j); }
            foreach (var id in ids)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            return null;
        }

        // Rolled to a stop, then what they add up to: 2-5 two blasts, 6-8 two loose cards, 9-12 one big die. All eleven come up.
        public static string Dice()
        {
            var sums = new HashSet<int>();
            for (int seed = 1; seed <= 90; seed++)
            {
                var w = World(200, seed);
                int sum = 0, booms = 0, cards = 0, big = 0, early = 0;
                var seen = new HashSet<int>();
                Drive(w, 180, k => I(0, 0, k == 0 ? Btn.Special : 0), () =>
                {
                    foreach (var e in w.events) if (e.type == "diceLand") { sum = (int)e.level; if (e.shot + e.hits != sum) sum = -99; }
                    foreach (var p in w.projectiles)
                    {
                        if (!seen.Add(p.uid)) continue;
                        if (p.id != "die" && sum == 0) early++;
                        if (p.id == "diceBoom") booms++;
                        if (p.id == "looseCard") cards++;
                        if (p.id == "bigDie") big++;
                    }
                });
                if (sum < 2 || sum > 12) return $"seed {seed}: the dice landed on {sum}";
                if (early > 0) return $"seed {seed}: they went off before they stopped";
                string want = sum <= 5 ? "2/0/0" : sum <= 8 ? "0/2/0" : "0/0/1", got = $"{booms}/{cards}/{big}";
                if (want != got) return $"a {sum} gives {got} (blasts/cards/big dice), not {want}";
                sums.Add(sum);
            }
            return sums.Count >= 9 ? null : "only " + sums.Count + " different totals in 90 rolls";
        }

        // Rolling dice only sting: a hit off a moving one is light, and it goes on rolling.
        public static string DiceSting()
        {
            var w = World(34);
            double worst = 0;
            bool landed = false;
            Drive(w, 60, k => I(0, 0, k == 0 ? Btn.Special : 0), () => { foreach (var e in w.events) { if (e.type == "diceLand") landed = true; if (e.type == "hit" && e.port == 1 && !landed) worst = Math.Max(worst, e.dmg); } });
            return worst <= 0 ? "a rolling die doesn't touch them" : worst > 4 ? $"a rolling die does {worst:0.0}" : null;
        }

        // The higher the card the harder it hits; a joker holds them, then throws them.
        public static string Deck()
        {
            double low = 0, high = 0;
            bool held = false, thrown = false;
            for (int seed = 1; seed <= 240 && !(held && low > 0 && high > 0); seed++)
            {
                var w = World(30, seed);
                int card = -1;
                double dealt = 0;
                Drive(w, 30, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0), () =>
                {
                    foreach (var e in w.events) { if (e.type == "cardDealt") card = e.shot; if (e.type == "hit" && e.port == 1) dealt += e.dmg; }
                });
                if (card < 0 || card > 53) return "dealt card " + card;
                if (card >= 52)
                {
                    var b = w.fighters[1];
                    double x = b.x;
                    held = b.state != FState.IDLE && Math.Abs(b.x - 30) < 14;
                    Run(w, 90, () => thrown |= Math.Abs(b.x - x) > 12);
                    if (!held || !thrown) return $"the joker doesn't hold them, then throw them ({held}, {thrown})";
                    continue;
                }
                if (dealt <= 0) return $"card {card} misses someone in front of him";
                if (card % 13 <= 1) low = dealt;
                if (card % 13 >= 11) high = dealt;
            }
            return !held ? "no joker in 240 cards" : high > low * 1.3 ? null : $"an ace does {high:0.0}, a two {low:0.0}";
        }

        // Three in a line pays exactly that thing; nothing in a line pays nothing; it pays a fair part of the time; he can act after.
        public static string Slots()
        {
            int paid = 0, n = 200;
            var won = new HashSet<int>();
            for (int seed = 1; seed <= n; seed++)
            {
                var w = World(300, seed);
                var a = w.fighters[0];
                int line = -2;
                Drive(w, 130, k => I(0, k < 2 ? -1 : 0, k == 0 ? Btn.Special : 0), () => { foreach (var e in w.events) if (e.type == "slotPays" || e.type == "slotLoses") line = (int)e.level; });
                if (line == -2) return "the reels never stop";
                if (line != SimWorld.PayLine(a)) return "it paid on another line than the pictures show";
                if ((line >= 0) != (a.junk > 0)) return $"line {line}, but he's holding {a.junk}";
                if (line >= 0) { paid++; won.Add(a.junk); if (a.junkHits != 5) return $"it's good for {a.junkHits} hits, not 5"; }
                if (a.state != FState.IDLE) return "he's still at the machine two seconds later";
            }
            return won.Count < 3 ? "one of the three never comes up" : paid < n * 0.3 || paid > n * 0.6 ? $"it pays {paid} times in {n}" : null;
        }

        // With each thing in his hands every attack is that thing's; five blows that land and it's gone, and his own moves are back.
        public static string Junk()
        {
            for (int j = 1; j <= 3; j++)
            {
                var w = World(14);
                var a = w.fighters[0];
                Give(a, j);
                Drive(w, 1, k => I(0, 0, Btn.Attack));
                if (a.move != "jab1J" + j) return $"holding {SimWorld.JunkName[j]} his jab is {a.move}";
                w = World(14);
                a = w.fighters[0];
                Give(a, j);
                Lift(a, 0, 30);
                Drive(w, 2, k => I(0, 0, k == 0 ? Btn.Attack : 0));
                if (a.move != "nairJ" + j) return $"holding {SimWorld.JunkName[j]} his neutral air is {a.move}";

                w = World(14);
                a = w.fighters[0];
                Give(a, j);
                int worn = 0, gone = 0;
                for (int i = 0; i < 14 && a.junk > 0; i++)
                {
                    var b = w.fighters[1];
                    b.x = b.prevX = a.x + 14 * a.facing; b.y = b.prevY = a.y; b.vx = b.vy = 0; b.percent = 0; b.invincible = 0; b.hitstun = 0;
                    b.EnterState(FState.IDLE); b.grounded = true; b.groundId = a.groundId;
                    a.EnterState(FState.IDLE);
                    Drive(w, 90, k => I(k < 3 ? 0.6 * a.facing : 0, 0, k == 0 ? Btn.Attack : 0), () => { foreach (var e in w.events) { if (e.type == "junkWorn") worn++; if (e.type == "junkGone") gone++; } });
                }
                if (worn != 5 || gone != 1 || a.junk != 0) return $"{SimWorld.JunkName[j]}: {worn} hits wore it, gone {gone} time(s)";
                a.EnterState(FState.IDLE);
                Drive(w, 1, k => I(0, 0, Btn.Attack));
                if (a.move != "jab1") return "with it gone his jab is " + a.move;
            }
            return null;
        }

        // Jump held on the way down with the umbrella: slower; not without it; and an attack ends it at his own fall speed.
        public static string Umbrella()
        {
            double Fall(int junk, bool hold, bool swing)
            {
                var w = World(300);
                var a = w.fighters[0];
                Give(a, junk);
                Lift(a, 0, 260);
                double y = 0;
                a.jumpsUsed = 9;
                Drive(w, 100, k => { if (k == 60) y = a.y; return I(0, 0, (hold && k > 2 ? Btn.Jump : 0) | (swing && k == 40 ? Btn.Attack : 0)); });
                return y - a.y;
            }
            double plain = Fall(0, false, false), open = Fall(1, true, false), none = Fall(0, true, false), swung = Fall(1, true, true);
            if (open > plain * 0.5) return $"it falls {open:0} with the umbrella up, {plain:0} without";
            if (Math.Abs(none - plain) > 2) return "he floats without the umbrella";
            return swung < open + 5 ? $"swinging it doesn't end the float ({swung:0} / {open:0})" : null;
        }

        // The whole pack, once each, at them wherever they stand near; the wheel drags them in and throws them.
        public static string Powers()
        {
            var w = World(46);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, "super1", true);
            int cards = 0, hits = 0;
            var seen = new HashSet<int>();
            Run(w, 150, () => { foreach (var p in w.projectiles) if ((p.id == "deckCard" || p.id == "deckLast") && seen.Add(p.uid)) cards++; foreach (var e in w.events) if (e.type == "hit" && e.port == 1) hits++; });
            if (cards != 52) return $"52 Pickup threw {cards} cards";
            if (hits < 12) return $"only {hits} of them hit someone two steps away";
            w = World(40);
            a = w.fighters[0];
            a.EnterState(FState.SPECIAL, "super2", true);
            double near = 99;
            Drive(w, 84, k => I(), () => near = Math.Min(near, Math.Abs(w.fighters[1].x - a.x)));
            if (near > 14) return $"the wheel only gets them to {near:0}";
            double before = w.fighters[1].percent;
            Run(w, 60);
            return w.fighters[1].percent > before && before > 0 ? null : "the wheel doesn't finish on them";
        }

        // One, two, three: started close or at arm's length, all three land, with his own hands and with each thing.
        public static string Jabs()
        {
            for (int j = 0; j <= 3; j++)
                foreach (double gap in new[] { 11.0, 15.0 })
                {
                    var w = World(gap);
                    Give(w.fighters[0], j);
                    var hit = new HashSet<string>();
                    Drive(w, 110, k => I(0, 0, k < 70 && k % 4 < 2 ? Btn.Attack : 0), () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move != null) hit.Add(e.move); });
                    string end = j > 0 ? "J" + j : "";
                    foreach (var m in new[] { "jab1", "jab2", "jab3" }) if (!hit.Contains(m + end)) return $"{m}{end} misses from {gap} ({string.Join(", ", hit)})";
                }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("Jackpot: every listed move, a clip each", EveryMove);
            yield return ("Jackpot: the dice do what they add up to", Dice);
            yield return ("Jackpot: rolling dice only sting", DiceSting);
            yield return ("Jackpot: high cards hit harder, jokers hold", Deck);
            yield return ("Jackpot: the slot machine pays what it shows", Slots);
            yield return ("Jackpot: umbrella, lid and bag swap his moves and wear out", Junk);
            yield return ("Jackpot: all three jabs land, whatever he holds", Jabs);
            yield return ("Jackpot: umbrella float", Umbrella);
            yield return ("Jackpot: 52 Pickup and High Roller", Powers);
        }
    }
}
