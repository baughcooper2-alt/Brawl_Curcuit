# Captain Octo (name WIP): three moveset drafts

Design only, 2026-12-21. Nothing here is in the game yet. Pick one draft; each is a full kit on its own.

| | Draft 1: DEAD WEIGHT | Draft 2: EIGHT HANDS | Draft 3: PIECES OF EIGHT |
|---|---|---|---|
| **In one line** | His anchor is his weight. Throw it and he becomes a different fighter until he gets it back. | Every tentacle leaves a sucker mark, and marks turn his hook into longer combos. | He knocks gold out of people, then pays his ghost crew to shell them with it. |
| **Archetype** | Heavy whiff-punisher with two forms | Hook-and-combo grappler | Trap setter with an economy |
| **Leans on** | Pirate and octopus equally | Octopus first | Pirate first |
| **The anchor** | The whole kit. Charged shot, slow reel on a miss | A fast hook that always snaps back | A tool: swinging, mooring, one smash |
| **Wins by** | One correct read | One touch, then a long string | Owning the ground for 20 seconds |
| **Loses to** | Being rushed while the anchor is out | Being kept away or juggled | Opponents who take his gold first |
| **Difficulty** | Medium | Hard | Medium to hard |

**Recommendation: Draft 1.** It is the only one that stops working if you take the anchor away, and it gives the roster
something neither Darwin nor Koko has: a fighter whose speed and weight change because of a choice he made.

## Where he fits beside Darwin and Koko

| | Darwin | Koko | Octo 1 | Octo 2 | Octo 3 |
|---|---|---|---|---|---|
| Weight | 128 | 88 | 118 home / 98 away | 96 | 106 |
| Run speed | 1.3 | 1.7 | 1.25 home / 1.65 away | 1.5 | 1.55 |
| Air speed | 1.05 | 1.15 | 1.0 home / 1.15 away | 1.2 | 1.1 |
| Height | 24 | 15.5 | 20 | 19 | 20 |
| Range | Mid, fists | Long, many light shots | Long, one huge shot | Mid, pulls you in | Long, delayed and placed |
| Damage style | Big single hits | Many small hits | Biggest single hits, slowest | Small hits in long strings | Low alone, high with setup |

## How to read the tables

- **f14** is the first active frame at 60 fps. **%** is base damage, before the game's 1.2x one-on-one bonus.
- **Reach** is in game units from his centre. For scale, Darwin's forward smash is f14, 19%, reach 20, and Koko's jab is f5, 2.5%.
- All numbers are first-pass targets to tune in the Move Lab.
- "Final Smash" is the Circuit Breaker (full meter, 3 bars). Super level 1 costs 1 bar and level 2 costs 2, as in SUPERS mode.
- **Assumption:** there is no Octo model in the repo, so I pictured a long captain's coat, two sleeved tentacles for arms, six
  more under the coat as legs, and the anchor and chain coming out of the right sleeve.

---

# Draft 1: DEAD WEIGHT

**Fantasy.** An old captain who hides a ship's anchor up his sleeve. With it, he is the heaviest hitter in the room. Without
it, he remembers he is an octopus: boneless, quick and hard to pin down.

**The core rule: Anchor Home / Anchor Away**

- **Home** (anchor in the sleeve): slow and heavy. Anchor moves have the longest melee reach and hardest single hits on the roster.
- **Away** (anchor lying on the stage at the end of its chain): 20 weight lighter and a third faster, but his anchor moves become
  short, weak tentacle versions.
- He goes Away by missing with the anchor or by planting it on purpose.
- He goes Home by reeling it in, pulling himself to it, or walking over it. If it falls offstage it returns by itself in 40
  frames. He always respawns Home.

**Why he belongs in the game.** Darwin is always slow, and Koko is always quick. Octo picks, and pays for it. Missing the
big shot isn't dead time: the player has to survive in a weaker body, and good players will sometimes throw it away on purpose
for the speed.

**Strengths:** longest melee reach, biggest punishes, chain control between him and the anchor, a planted anchor doubles as a recovery point.
**Weaknesses:** slow startup at Home, few KO moves while Away, the anchor's position tells the opponent where he wants to go.

### Movement

| Slot | Home | Away |
|---|---|---|
| Walk | Lopsided: the anchor sleeve hangs low and drags his shoulder down. | Upright, hands behind his back, inspecting the deck. |
| Jog | A trudge, chain clinking on every other step. | A bouncing shuffle on all six leg tentacles. |
| Sprint | Anchor slung over his shoulder, leaning into it. Speed 1.25, long skid. | Hat held on, coat flying, tentacles galloping. Speed 1.65, sharp stop. |
| Crawl | Flat on his belly, pushing the anchor ahead of him. | Flattens under his own coat until only the hat shows. Faster, lower. |

### Ground attacks

| Slot | Move (Home) | Numbers | While Away | Purpose |
|---|---|---|---|---|
| Jab 1 | **Cuff**: slaps with the loaded sleeve | f5, 2.5% | Same | Gets people off him |
| Jab 2 | **Backhand**: free tentacle returns | f6, 2.5% | Same | Links to jab 3 |
| Jab 3 | **Ring Punch**: the anchor's ring pops out of the cuff | f10, 6%, pushes away | Double slap, f7, 4% | Resets to his range |
| Rapid jab | None, on purpose. He isn't a flurry fighter at Home, and Koko already has one. | | | |
| Rapid jab finisher | None | | | |
| Dash attack | **Dragging Anchor**: drops it behind him and skids, sparks flying, then whips it forward | f12, 11% | Belly slide, f8, 7%, goes under high shots | Home catches landings; Away starts combos |
| Forward tilt | **Chain Flick**: cracks a length of chain with the anchor on the end | f12, 11% at the tip, 6% on the chain, reach 26 | Tentacle lash, f7, 7%, reach 17 | His spacing tool: tip or nothing |
| Up tilt | **Pendulum**: swings the anchor over his head | f10, 9% | Bare sleeve arc, f7, 6%, juggles | Anti-air |
| Down tilt | **Bilge Sweep**: leg tentacles sweep the floor | f7, 6%, trips | Same | Sets up the anchor shot |
| Forward smash | **Full Circle**: spins his whole body and the anchor swings all the way round | f22, 23% at the tip, 15% on the chain, reach 30, total 72 | **Empty Sleeve**: two-tentacle slam, f13, 13% | Hardest single hit in the kit |
| Up smash | **Weigh Anchor**: heaves it straight up out of the sleeve and catches it | f16, 18%, very tall | Tentacle fountain, f10, 12% | Covers platforms |
| Down smash | **Capstan**: turns like a ship's winch, anchor scraping both sides | f18 front, f26 back, 16% | Tentacle splits, both sides at once, f9, 11% | Punishes rolls |

### Air attacks

| Slot | Move (Home) | Numbers | While Away | Purpose |
|---|---|---|---|---|
| Neutral air | **Coat Spin**: coat and tentacles flare | f7, 8% | Same | Close-range escape |
| Forward air | **Overhand Fluke**: anchor comes down like an axe | f17, 15%, the tip spikes | Tentacle swat, f8, 8% | Read vs. safe poke |
| Back air | **Mule Kick**: three leg tentacles straight back | f9, 11% | Same | Reliable KO move in both forms |
| Up air | **Chain Whirl**: spins a short length of chain overhead | f11, 10% | Tentacle flick, f7, 7% | Juggle |
| Down air | **Drop Anchor**: the anchor falls out of his sleeve and takes him with it | f16, 14%, spikes. Fast fall he can't cancel; heavy landing lag | Six-tentacle stomp, f10, 8%, bounces off | Commitment vs. mix-up |

### Specials

| Slot | Home | Away |
|---|---|---|
| Neutral special | **Fire Anchor.** Tap or hold to charge up to 50 frames. f18, 14% uncharged and 24% full, range 40 to 70. **Hit:** big launch, and it rebounds straight home. **Shielded:** it drops at their feet. **Miss:** it lodges where it lands, he is stuck for 20 frames, and he is now Away. | **Reel In.** Hold to haul it back hand over hand, up to 75 frames from full range and less from nearer. He can let go at any time. The returning anchor hits for 6% from behind and knocks people toward him. |
| Side special | **Swing the Lead.** Whirls it overhead (hold to keep whirling while he walks slowly) and lobs it in an arc. f20, 12%. It always lodges, so this is how he plants it over shields or on a platform. | **Haul Away.** Pulls himself along the chain to the anchor, shoulder first. f10, 10%. Arrives Home. Fast, but the path is obvious. |
| Up special | **Grapnel.** Throws it up and forward. It catches ledges within 45 units and hits for 8% on the way. | **Long Chain.** Zips to the anchor from anywhere within 80 units, offstage included. If the anchor isn't in range, a weak tentacle hop. |
| Down special | **Moor.** Stabs the anchor into the floor. f12, 10%, small pop-up. Armour through hits of up to 12% on frames 6-30. Leaves it planted: Away by choice. | **Snap Taut.** Yanks the chain tight. f12, 5%. Trips everyone standing between him and the anchor. |

**The loop to learn:** plant the anchor behind them, trip them with Snap Taut, then Haul Away through them and arrive Home with a
smash ready.

### Grabs and throws

| Slot | Move | Numbers |
|---|---|---|
| Standing grab | A loop of chain drops round them and pulls tight. Away: tentacle grab, shorter and quicker. | f9, reach 22. Away f7, reach 17 |
| Dash grab | Slides in with the loop held low. | f11 |
| Pivot grab | Throws the loop back over his shoulder without looking. | f10, his longest grab |
| Pummel | Tightens the chain one link. | 1.3% |
| Forward throw | **Walk the Plank**: hangs them on the anchor and swings them off it. | 10%, KOs late near the edge |
| Back throw | **Overboard**: over the shoulder, chain and all. | 11%, strongest throw |
| Up throw | **Spinning Top**: winds them in chain and rips it away. | 8% |
| Down throw | **Tent Peg**: hammers them into the deck. | 6%, pops up into up tilt |

Away, the throws use bare tentacles, deal 2% less and leave him closer, so they combo better.

### Get-ups and ledge

| Slot | Move | Numbers |
|---|---|---|
| Get-up attack, face-up | Rolls onto his mantle and kicks out in a ring with all six legs. | 7%, both sides |
| Get-up attack, face-down | Shoves off the sleeve; the anchor swings low round him. | 7%, both sides |
| Get-up attack after tripping | One annoyed sweep at ankle height, hat askew. | 5% |
| Ledge attack | Hooks a fluke over the edge, then vaults up behind it. | 9%, the longest ledge attack of the three drafts |

### Meter

| Slot | Move |
|---|---|
| Super level 1 | **ALL HANDS HEAVE.** The anchor comes home in an instant from anywhere, dragging whoever it hits to his feet. 10%. Already Home: he fires it point-blank with armour, 12%. |
| Super level 2 | **KEELHAUL.** The chain catches one opponent, drags them face-first along the deck, over his head, and through it again. 24%. Works in either form and ends Home. |
| Final Smash | **THE BIG ONE.** He throws his anchor into the sky and the chain keeps running. A beat of silence. A battleship-sized anchor comes down on whoever he caught, and he strolls up the chain to look at the crater. About 42%. |

### Emotes

| Slot | Emote |
|---|---|
| Up | Anchor on his shoulder, one boot-tentacle on an imaginary prow, coat catching a wind nobody else feels. |
| Down | Sits on the anchor and pours out a boot full of seawater. A fish falls out. |
| Right | Pulls the anchor out of his sleeve like a magician's scarf, more and more chain, and shrugs. |
| Left | Polishes the anchor, checks his reflection, straightens his hat. |

**What it needs in the engine.** The move swap can use the existing `gearMoves` system with a new Home/Away tag. The hit-and-return
shot can build on `returnAt` with `rope`, and Grapnel can use `tether` as it is. New work: an anchor that lies on the stage and stays chained to him,
weight and speed that change with his form, and the reel, haul and chain-trip that read its position.

---

# Draft 2: EIGHT HANDS

**Fantasy.** The coat and hat are a disguise that isn't fooling anyone. Underneath is a real predator: patient, sticky, and
suddenly everywhere at once.

**The core rule: Suckers**

- Every clean tentacle hit leaves a sucker mark on the opponent, up to 3. Marks fade 5 seconds after the last one.
- The anchor hook and his grabs spend the marks. Each mark holds a hooked opponent 6 frames longer.
- No marks: a hook gives one quick hit. Three marks: it gives a full combo.
- An opponent can be hooked only once per combo. A second hook just knocks them away, so there are no infinites.

**Why he belongs in the game.** Darwin and Koko both want you at a certain distance. This Octo wants you attached to him. He has
the lowest single-hit damage of the three drafts and the best reward for getting started, so his matches swing on one catch.

**Strengths:** the best combos on the roster, a mid-range hook that forces respect, a slippery escape, the lowest crawl.
**Weaknesses:** weak KO power without marks, no armour, a floaty body that gets juggled, one slow projectile.

### Movement

| Slot | Move |
|---|---|
| Walk | Glides with no visible steps. The coat stays still and the tentacles do the work. |
| Jog | The coat starts to lift, and you see how many legs are under there. |
| Sprint | Drops the act: low, horizontal, pulling himself along hand over hand. Speed 1.5. |
| Crawl | Boneless: pours himself flat with only his eyes and hat above the floor. The lowest profile on the roster, about a third of his height. |

### Ground attacks

A **●** marks a move that leaves a sucker.

| Slot | Move | Numbers | Purpose |
|---|---|---|---|
| Jab 1 | **Tap** ● | f4, 2% | Fastest button in the kit |
| Jab 2 | **Tap Tap** ● | f5, 2% | Flows into rapid jab |
| Jab 3 | None: holding Attack goes from jab 2 straight to rapid jab. | | |
| Rapid jab | **All Hands**: a wall of tentacles | 0.8% a hit, leaves one ● in total | Pins shields |
| Rapid jab finisher | **Hands Off**: every tentacle shoves at once | 4% | Pushes away |
| Dash attack | **Cartwheel** ●: rolls through on alternating limbs | f8, 3 hits, 8% | Combo starter |
| Forward tilt | **Long Reach** ●: one tentacle at full stretch | f8, 7%, reach 19 | Safest way to land a mark |
| Up tilt | **Hat Stand**: headstand, legs snap shut above him | f7, 6% | Juggles |
| Down tilt | **Ankle Grab** ●: tugs a foot | f6, 5%, drags them slightly closer | Combo starter |
| Forward smash | **Four-Hand Clap** | f15, 15% | Main KO move |
| Up smash | **Yo-Yo**: flicks the anchor up and snaps it back down | f14, 14%. The return pulls airborne targets down to him, 4% | Catches jumps |
| Down smash | **Bloom**: opens out flat like a flower | f10, 12%, all round | Gets out of pressure |

### Air attacks

| Slot | Move | Numbers | Purpose |
|---|---|---|---|
| Neutral air | **Pinwheel** ● | f6, 4 hits, 8% | Carries them along with him |
| Forward air | **Gaff**: a short hook with the anchor that drags them down and in | f13, 9% | Pulls air combos to the ground |
| Back air | **Two-Tentacle Slap** ● | f8, 10% | Spacing and edge-guards |
| Up air | **Beak**: one nasty bite. Everyone forgets octopuses have a beak. | f7, 8% | KOs near the top |
| Down air | **Limpet** ●●: latches on with all legs, squeezes, springs off | f12, 3 hits, 9% | Two marks for a hard landing |

### Specials

| Slot | Move | Details |
|---|---|---|
| Neutral special | **Ink Shot** | Lobs a blob of ink. f16, 4%, slows them for 90 frames. If it lands, it leaves a puddle for 4 seconds that trips enemies. Octo slides across it faster. One puddle at a time. |
| Side special | **Hook, Line and Captain** | The anchor shoots out and snaps back at once. f13, 5%, reach 45. If they are caught, the flukes hook them and reel them in over 14 frames, then hold them for 20 frames plus 6 per mark. A miss costs him 48 frames in total, so it's punishable up close and fairly safe at range. |
| Up special | **Siphon Jet** | Blasts himself along in any direction on a jet of water that pushes people below him. Press special again to throw the hook at a ledge. |
| Down special | **Camouflage** | Takes on the colours of the stage and reappears up to 25 units left, right or in place. Untouchable on frames 4-18, 40 frames in total. He leaves an ink decoy; hitting it splashes the attacker and slows them. No damage of its own. |

**The loop to learn:** poke for marks with forward tilt, make them flinch with ink, then land the hook with three marks and take the
long combo.

### Grabs and throws

| Slot | Move | Numbers |
|---|---|---|
| Standing grab | Two tentacles wrap, suckers pop. | f7, reach 19 |
| Dash grab | Dives and wraps them like a hug. | f10 |
| Pivot grab | A leg does it while he looks the other way. | f8 |
| Pummel | Squeeze. | 1%, very fast. Every second one leaves a ● |
| Forward throw | **Pass It On**: handed from tentacle to tentacle, then flung. | 7% |
| Back throw | **Man Overboard**: hooked on the anchor and swung round behind. | 10%, his KO throw |
| Up throw | **Juggler**: tossed between six legs, kicked up. | 6%, combos into up air |
| Down throw | **Plunger**: stuck to the floor, then peeled off with a pop. | 5%, his main combo throw |

Marks add 1% to each throw.

### Get-ups and ledge

| Slot | Move | Numbers |
|---|---|---|
| Get-up attack, face-up | Every limb slaps the floor at once and he bounces upright. | 7%, both sides |
| Get-up attack, face-down | Spins flat like a saw blade, then rises out of it. | 7%, both sides |
| Get-up attack after tripping | Trips them back. Only fair. | 5% |
| Ledge attack | One tentacle feels along the edge, finds an ankle and yanks. | 8% |

### Meter

| Slot | Move |
|---|---|
| Super level 1 | **BLACK WATER.** Floods the floor around him with ink for 4 seconds. Enemies in it are slowed; he moves faster and his camouflage goes twice as far. |
| Super level 2 | **EIGHT HANDS.** A lunging catch, then a beating from every limb: one holds the hat, one waves to the crowd, six work. Ends with an anchor uppercut. 24%. |
| Final Smash | **THE DEEP.** Ink swallows the screen. Two enormous eyes open behind the stage. The captain was only ever the lure. A giant tentacle drags the caught opponent under and spits them back out. About 42%. |

### Emotes

| Slot | Emote |
|---|---|
| Up | Bows, and tips the hat with a tentacle from behind his own back. |
| Down | Turns the colour of the floor. The hat stays exactly where it was. |
| Right | Counts on his tentacles, reaches eight, looks for a ninth. |
| Left | Plays himself at rock-paper-scissors and loses. |

**What it needs in the engine.** Puddles, slows, reeled grabs, ledge tethers and steered movement already exist. New work: sucker
marks, a hook that grabs from range on the ground and in the air, the once-per-combo limit, and the camouflage decoy.

---

# Draft 3: PIECES OF EIGHT

**Fantasy.** A showman captain whose ship sank years ago. The crew is still loyal. They are also ghosts, and they only fire when paid.

**The core rule: Doubloons**

- Moves marked **◆** knock a gold doubloon out of the opponent. It lands 15 to 25 units away and lies there for 6 seconds.
- Octo walks over a doubloon to pocket it, up to 8.
- Opponents can walk over one too. That destroys it, so they always have a way to fight back.
- Down special spends them on cannon fire. He loses half his gold when he is KO'd.

**Why he belongs in the game.** Koko's projectiles are instant and endless. Octo's are late, placed and paid for. Gold on the
floor gives both players a reason to move, so he can't win by camping, and neither can the person facing him.

**Strengths:** explosive setups, control of the ground, big comebacks when rich, flexible recovery.
**Weaknesses:** poor damage when broke, everything important is slow or telegraphed, gold shows where he needs to walk.

### Movement

| Slot | Move |
|---|---|
| Walk | A swagger, cutlass resting on his shoulder, coins jingling. More gold, more jingle. |
| Jog | Holds his hat on with one tentacle. |
| Sprint | Full charge, cutlass pointed forward, coat flying. Speed 1.55. |
| Crawl | Creeps with a spyglass to his eye. |

### Ground attacks

| Slot | Move | Numbers | Purpose |
|---|---|---|---|
| Jab 1 | **Slash** | f5, 3% | |
| Jab 2 | **Return Slash** | f6, 3% | |
| Jab 3 | **Pommel** ◆: bonks them with the hilt | f9, 5% | Basic income |
| Rapid jab | None: he'd rather finish with the pommel and take the coin. | | |
| Rapid jab finisher | None | | |
| Dash attack | **Boarding Slide**: knee slide with the blade out | f9, 9% | Also scoops up coins in its path |
| Forward tilt | **Fencer's Thrust** | f8, 8%, reach 21 | Best poke |
| Up tilt | **Salute**: draws the blade up in an arc | f7, 7% | Anti-air |
| Down tilt | **Boot Hook** ◆: hooks an ankle | f7, 6%, trips | Coin plus time to collect it |
| Forward smash | **Captain's Lunge** ◆ | f16, 17%, reach 25 | KO move that also pays |
| Up smash | **Crow's Nest**: spins the cutlass overhead between two tentacles | f13, 14% | Anti-air |
| Down smash | **Drop Anchor**: the anchor crashes out of his sleeve | f17, 16%, both sides. The shock slides loose doubloons toward him | Panic button and coin magnet |

### Air attacks

| Slot | Move | Numbers | Purpose |
|---|---|---|---|
| Neutral air | **Coin Spin**: twirls, blade out | f7, 8% | General use |
| Forward air | **Cutlass Chop** | f12, 11% | Spacing |
| Back air | **Blind Shot**: fires a small pistol behind him without looking | f10, 12% at the muzzle | KO move |
| Up air | **Hat Toss**: throws his hat up and it lands back on his head | f8, 8% | Juggle |
| Down air | **Plunder** ◆: stomps on their head and bounces | f13, 9% | Lands behind them, on the gold |

### Specials

| Slot | Move | Details |
|---|---|---|
| Neutral special | **Flintlock** | One loud shot. f16, 9%, full stage range. Then it's empty: hold neutral special for 45 frames to reload. Its real job is lighting kegs from far away. |
| Side special | **Powder Keg** | Rolls a keg that comes to rest. Any hit from anyone sets it off for 14%. Octo takes half damage from his own. One at a time. Opponents can knock it back at him before it stops. |
| Up special | **Rigging Swing** | The anchor flies up and catches a ship that isn't there. He swings in an arc; attack lets go early with a slash, 8%. Catches ledges on the way. |
| Down special | **Broadside** | Tap: spend 2 doubloons for one cannonball on a spot 30 units ahead. Hold: spend them all, one ball per 2, marching forward. Each is 12%, lands 50 frames later and is marked by an X on the floor. With no gold, the ghosts throw one fish. It does 1%. |

**The loop to learn:** trip them with Boot Hook, take the coin, roll a keg to cut off their escape, call the Broadside on the
keg, and make them choose which one to be hit by.

### Grabs and throws

| Slot | Move | Numbers |
|---|---|---|
| Standing grab | Hooks a collar with a tentacle. | f7, reach 17 |
| Dash grab | Lunges with both sleeves. | f10 |
| Pivot grab | Catches them with the crook of the anchor. | f9 |
| Pummel | **Pickpocket**: goes through their pockets. | 1%. The third one pockets a doubloon directly |
| Forward throw | **Plank Kick**: marches them forward and boots them. | 8% |
| Back throw | **Moored**: ties the anchor to them and throws the anchor. | 10%, KO throw |
| Up throw | **Colours Up**: hoists them like a flag and salutes. | 7% |
| Down throw | **Shakedown** ◆◆: holds them upside down and shakes. | 4%, his best income |

### Get-ups and ledge

| Slot | Move | Numbers |
|---|---|---|
| Get-up attack, face-up | Slashes round him from flat on his back. | 7%, both sides |
| Get-up attack, face-down | Fires the pistol into the floor and rides the recoil up. | 7%, both sides |
| Get-up attack after tripping | Swats with his hat. | 5% |
| Ledge attack | Climbs up cutlass-in-beak, then slashes. | 9% |

### Meter

| Slot | Move |
|---|---|
| Super level 1 | **GRAPESHOT.** Pulls a small cannon out of the coat and fires a fan of shot. 12%, up to three ◆. |
| Super level 2 | **BOARDING PARTY.** Swings in on a rope with three ghost crewmates, and they all slash at once. 24%, and he pockets 4 doubloons. |
| Final Smash | **GHOST SHIP.** The whole ship rises through the stage, the opponent wakes up tied to the mast, and every cannon turns inward. 34%, plus 1% for each doubloon he holds, all spent. |

### Emotes

| Slot | Emote |
|---|---|
| Up | Raises the cutlass. Invisible ghosts cheer. |
| Down | Bites a doubloon to check that it's real, and chips his beak. |
| Right | Unrolls a map, turns it the right way up, points at the opponent. |
| Left | Raises a spyglass, looks straight at the camera and waves. |

**What it needs in the engine.** The one-shot pistol with a reload, rolling and resting explosives and delayed projectiles
exist. New work: doubloons that drop, get collected and get denied, spending them on Broadside, the anchor-swing recovery and a
gold counter by his portrait. Most of the art cost is here too: cutlass, pistol, keg, cannon, ghosts and ship.

---

# Choosing

| Choose | If you want | Watch out for |
|---|---|---|
| **1: Dead Weight** | The anchor to be the character, and a new idea for the roster | Ten attacks and all four specials need a second, Away version, so it has the most animation work |
| **2: Eight Hands** | The most octopus, and the flashiest play | Combo length needs careful tuning; easy to make unfair |
| **3: Pieces of Eight** | The most pirate, and the most personality | The anchor matters least, and it needs the most props and effects |

**A good mix, if you like parts of each:** build Draft 1 and add Draft 2's quick hook as its amplified neutral special in CLASSIC
meter mode. Spending a bar would trade the big hit for the fast catch and combo, which puts both of your anchor ideas in one fighter.
