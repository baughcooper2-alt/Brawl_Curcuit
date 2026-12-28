// =============================================================================
// Jackpot.cs - Jackpot's kit (opt-in by data: CharacterDef.jackpot, JackpotSpec).
//
//   * The dice (neutral special): two of them, thrown, rolling to a stop. In motion they only sting. Stopped, what they add up to is
//     the attack: 2-5 both explode; 6-8 both pop and a card out of each drifts after an opponent; 9-12 they slide together into one
//     big die that hits everyone round it.
//   * The deck (side special): the next card off a pack of 52 and two jokers. The higher the card, the harder it hits; a joker holds
//     whoever it hits (HitboxDef.hold) while its clown has them, then throws them.
//   * The slot machine (down special): three columns of three pictures. Three of a kind along a row or a diagonal is that thing in his
//     hands: umbrella (1), bin lid (2) or rubbish bag (3). Each has its own ground and air attacks (gearMoves tagged "junk:n", ids
//     ending J1, J2, J3) and is good for `hits` attacks that land; then it's gone. While the lid's out of his hands he's back to his own moves.
//   * Umbrella Float: with the umbrella, jump held on the way down opens it over him. So many frames of it before he has to land.
//   * 52 Pickup (first Power): the whole pack round him, then every card of it at whoever's near.
//   * High Roller (second Power): the wheel under him drags everyone near onto it.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const int Umbrella = 1, Lid = 2, Bag = 3;
        public static readonly string[] JunkName = { null, "umbrella", "lid", "bag" };

        // One of the attacks he only has with something out of the slot machine in his hands?
        public static bool JunkMove(string id) => id != null && id.Length > 2 && id[id.Length - 2] == 'J' && id[id.Length - 1] >= '1' && id[id.Length - 1] <= '3';

        // Is it in his hands to swing (the lid may be out there on its way round)?
        public bool Armed(Fighter f, int what) => f.junk == what && f.junkHits > 0 && !(what == Lid && LidOut(f));

        public bool LidOut(Fighter f)
        {
            foreach (var p in projectiles) if (!p.dead && p.owner == f.port && p.id.StartsWith("lid")) return true;
            return false;
        }

        void TickJackpot(Fighter f, CharacterDef def)
        {
            var s = def.jackpot;
            if (s == null) return;
            if (f.junk > 0 && f.junkHits <= 0 && !JunkMove(f.move) && !LidOut(f)) // (the blow that wore it out is finished first)
            {
                events.Add(new SimEvent { type = "junkGone", port = f.port, x = f.x, y = f.y + def.height * 0.55, dir = f.facing, id = JunkName[f.junk] });
                f.junk = 0;
            }
            if (f.grounded || f.state == FState.LEDGE_HANG) f.floatUsed = 0;
            f.floating = false;
            if (f.wasFloating && f.state != FState.AIR) // (an attack, a hit, the floor: it shuts, and he falls as he always does)
            {
                f.wasFloating = false;
                f.fallCapMult = f.driftMult = 1;
                events.Add(new SimEvent { type = "brollyDown", port = f.port, x = f.x, y = f.y + def.height, dir = f.facing });
            }
            f.lidOut = f.junk == Lid && LidOut(f);
            RollingDice(f, s.dice);
        }

        // In the air with nothing else going on (Actions.AIR): the umbrella up?
        public void UmbrellaFloat(Fighter f, CharacterDef def)
        {
            var s = def.jackpot?.brolly;
            if (s == null) return;
            bool up = Armed(f, Umbrella) && f.JumpHeld() && f.vy <= 0 && f.stateFrame > 3 && f.floatUsed < s.frames;
            if (up)
            {
                if (!f.wasFloating) events.Add(new SimEvent { type = "brollyUp", port = f.port, x = f.x, y = f.y + def.height, dir = f.facing });
                f.floatUsed++;
                f.fastFalling = false;
                f.fallCapMult = s.fall;
                f.driftMult = s.drift;
            }
            else if (f.wasFloating)
            {
                f.fallCapMult = 1;
                f.driftMult = 1;
                events.Add(new SimEvent { type = "brollyDown", port = f.port, x = f.x, y = f.y + def.height, dir = f.facing });
            }
            f.floating = f.wasFloating = up;
        }

        // An attack of his has landed (Combat.ApplyDamage): one off what he's holding, once an attack.
        public void JunkBlow(Fighter a, CharacterDef adef, string key, int instance)
        {
            if (adef.jackpot == null || a.junk == 0 || a.junkHits <= 0 || a.junkInst == instance || key == null) return;
            bool shot = key.StartsWith("proj:") && adef.jackpot.junkShots.Contains(key.Substring(5));
            if (!shot && !JunkMove(key)) return;
            a.junkInst = instance;
            a.junkHits--;
            events.Add(new SimEvent { type = "junkWorn", port = a.port, x = a.x, y = a.y + adef.height * 0.55, dir = a.facing, id = JunkName[a.junk], level = a.junkHits });
        }

        // --- the dice -----------------------------------------------------------------------------------------------------------------
        // A move's "dice" event: both leave his hand, already decided.
        public void RollDice(Fighter f, CharacterDef def, MoveEvent e)
        {
            var s = def.jackpot.dice;
            int a = 1 + Math.Min(5, (int)(rng.Next() * 6)), b = 1 + Math.Min(5, (int)(rng.Next() * 6));
            for (int i = 0; i < 2; i++)
            {
                Projectiles.Spawn(this, f, def, s.shot, e.x ?? 0, (e.y ?? 0) + i * 2);
                var p = projectiles[projectiles.Count - 1];
                p.shot = i == 0 ? a : b;
                p.offer = a + b;
                if (i == 1) { p.vx *= s.apart; p.vy *= 1.25; }
            }
        }

        void RollingDice(Fighter f, DiceSpec s)
        {
            Projectile one = null, two = null;
            foreach (var p in projectiles)
                if (!p.dead && p.owner == f.port && p.id == s.shot && p.charId == f.charId && p.age >= s.roll) { if (one == null) one = p; else two = p; }
            if (one == null) return;
            int sum = one.offer, t = one.age - s.roll;
            if (t == 0) events.Add(new SimEvent { type = "diceLand", port = f.port, x = one.x, y = one.y, dx = two != null ? two.x - one.x : 0, level = sum, shot = one.shot, hits = two != null ? two.shot : 0 });
            if (sum <= 5)
            {
                if (t < s.fizz) return;
                foreach (var p in new[] { one, two }) if (p != null) Pop(p, s.boom, 0);
            }
            else if (sum <= 8)
            {
                if (t < s.pop) return;
                foreach (var p in new[] { one, two })
                {
                    if (p == null) continue;
                    events.Add(new SimEvent { type = "dicePop", port = f.port, x = p.x, y = p.y });
                    Pop(p, s.card, 5);
                    var c = projectiles[projectiles.Count - 1];
                    c.vx *= p == one ? 1 : 0.8;
                    c.shot = (int)(rng.Next() * 52);
                }
            }
            else
            {
                double mid = two != null ? (one.x + two.x) / 2 : one.x;
                foreach (var p in new[] { one, two }) if (p != null) { p.vx = 0; p.x += (mid - p.x) / Math.Max(1, s.fuse - t); }
                if (t < s.fuse) return;
                if (two != null) { two.dead = true; one.x = mid; }
                Pop(one, s.big, 0);
                projectiles[projectiles.Count - 1].shot = 1 + sum - 7;
            }
        }

        // A die gives way to projectile `id`, thrown at whoever's nearest.
        void Pop(Projectile p, string id, double up)
        {
            p.dead = true;
            var o = fighters[p.owner];
            Fighter near = null;
            foreach (var v in fighters) if (v.IsActive && v.team != o.team && (near == null || Math.Abs(v.x - p.x) < Math.Abs(near.x - p.x))) near = v;
            Projectiles.SpawnAt(this, p.owner, p.charId, id, p.x, p.y + up, near == null ? p.facing : near.x >= p.x ? 1 : -1, -1, p.root);
        }

        // --- the deck -----------------------------------------------------------------------------------------------------------------
        // A move's "deal" event: 0..51 (13 to a suit, the ace the highest), 52 and 53 the jokers.
        public void DealCard(Fighter f, CharacterDef def, MoveEvent e)
        {
            var s = def.jackpot.deck;
            int card = Math.Min(53, (int)(rng.Next() * 54));
            bool joker = card >= 52;
            Projectiles.Spawn(this, f, def, joker ? s.joker : s.card, e.x ?? 0, e.y ?? 0);
            var p = projectiles[projectiles.Count - 1];
            p.shot = card;
            if (!joker) p.power *= s.low + (s.high - s.low) * (card % 13) / 12.0;
            events.Add(new SimEvent { type = "cardDealt", port = f.port, x = p.x, y = p.y, shot = card, dir = f.facing });
        }

        // --- the slot machine -----------------------------------------------------------------------------------------------------------
        static readonly int[][] Lines = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 4, 8 }, new[] { 6, 4, 2 } }; // (across, then corner to corner)
        // The picture at place i of the machine's nine (three to a row, the top row first): Umbrella, Lid or Bag.
        public static int Picture(Fighter f, int i) => f.reels >> i * 2 & 3;
        // Which line of the five pays (-1: none).
        public static int PayLine(Fighter f)
        {
            for (int l = 0; l < Lines.Length; l++)
                if (Picture(f, Lines[l][0]) != 0 && Picture(f, Lines[l][0]) == Picture(f, Lines[l][1]) && Picture(f, Lines[l][1]) == Picture(f, Lines[l][2])) return l;
            return -1;
        }

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool JackpotSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.jackpot;
            if (s == null) return false;
            if (f.move == s.slot.move)
            {
                f.vx *= 0.8;
                if (f.stateFrame == s.slot.pull)
                {
                    f.reels = 0;
                    for (int i = 0; i < 9; i++) f.reels |= 1 + Math.Min(2, (int)(rng.Next() * 3)) << i * 2;
                    events.Add(new SimEvent { type = "slotSpin", port = f.port, x = f.x, y = f.y, dir = f.facing });
                }
                if (f.stateFrame < s.slot.stop) return false;
                int line = PayLine(f);
                if (line >= 0) f.junkNext = Picture(f, Lines[line][0]);
                events.Add(new SimEvent { type = line >= 0 ? "slotPays" : "slotLoses", port = f.port, x = f.x, y = f.y, dir = f.facing, level = line, id = line >= 0 ? JunkName[f.junkNext] : null });
                f.EnterState(FState.SPECIAL, line >= 0 ? s.slot.win : s.slot.lose, true);
                return true;
            }
            if (f.move == s.barrage.move) Barrage(f, def, s.barrage);
            if (f.move == s.wheel.move) DragIn(f, s.wheel);
            return false;
        }

        // "junk": what the machine paid is in his hands.
        public void TakeJunk(Fighter f, CharacterDef def)
        {
            if (def.jackpot == null || f.junkNext <= 0) return;
            f.junk = f.junkNext;
            f.junkHits = def.jackpot.slot.hits;
            f.junkInst = -1;
            f.junkNext = 0;
            events.Add(new SimEvent { type = "junkOn", port = f.port, x = f.x, y = f.y + def.height * 0.6, dir = f.facing, id = JunkName[f.junk] });
        }

        // --- his Powers ---------------------------------------------------------------------------------------------------------------
        // One card a frame off the ring round him; the last few throw whoever they hit.
        void Barrage(Fighter f, CharacterDef def, DeckBarrage s)
        {
            int n = f.stateFrame - s.from;
            if (n < 0 || n >= s.count || f.hitlag > 0) return;
            double a = n * 137.5 * Math.PI / 180, x = f.x + SimMath.Cos(a) * s.ring, y = f.y + def.height * 0.6 + SimMath.Sin(a) * s.ring * 0.8;
            Fighter near = null;
            double best = double.MaxValue;
            foreach (var v in fighters)
            {
                if (!v.IsActive || v.team == f.team || v.state == FState.RESPAWN) continue;
                double d = SimMath.Hypot(v.x - f.x, v.y - f.y);
                if (d < best) { best = d; near = v; }
            }
            double tx = f.facing, ty = 0;
            if (near != null) { tx = near.x - x; ty = near.y + GameData.Character(near).height * 0.5 - y; }
            double to = SimMath.Atan2(ty, tx) + (rng.Next() * 2 - 1) * s.spread * Math.PI / 180;
            Projectiles.SpawnAt(this, f.port, f.charId, n >= s.count - s.last ? s.end : s.shot, x, y, tx >= 0 ? 1 : -1, -1, f.CopyId);
            var p = projectiles[projectiles.Count - 1];
            double v0 = Math.Abs(p.vx);
            p.vx = SimMath.Cos(to) * v0;
            p.vy = SimMath.Sin(to) * v0;
            p.shot = n;
        }

        void DragIn(Fighter f, WheelSpec s)
        {
            if (f.stateFrame < s.from || f.stateFrame > s.to || f.hitlag > 0) return;
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.team == f.team || !v.IsActive || Combat.IsIntangible(v)) continue;
                double dx = f.x - v.x, d = Math.Abs(dx), dy = v.y - f.y;
                if (d > s.reach || dy > s.high || dy < -12 || d < 5) continue;
                Physics.Nudge(v, GameData.Character(v), Stage, Math.Sign(dx) * Math.Min(s.pull * (1 - 0.5 * d / s.reach), d - 5));
            }
        }
    }
}
