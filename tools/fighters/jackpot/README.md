# Jackpot, the raccoon with the slot machine

Built with the shared kit (`tools/fighters/kit`, see `tools/fighters/README.md`). What he should do is in `docs/jackpot-moveset.md` (the owner's
words) and how he moves in `docs/jackpot-motion.md`.

| File | What it holds |
|---|---|
| `anatomy.py`, `sculpt.py`, `gadgets.py`, `paint.py`, `visage.py`, `rig.py` | his body, clothes, face and bones, and the things he carries |
| `gear.py`, `states.py`, `acts.py`, `clips.py` | the animation: standing and moving; every move, item move, emote and victory; the list of them all |
| `props.py`, `casino.py` | the cards, dice, chips and slot machine; the ultimate's furniture and cutscene (scene `jackpot_casino` in `data/breakers.json`) |
| `moves.py` | every move's numbers. `<move>J1`, `J2`, `J3` are the umbrella, the lid and the bag |
| `art.py`, `sounds.py` | portraits and icons rendered from the model; placeholder sounds and voice, all made in code |

## Building

1. `sh build.sh <work folder>`: his body.
2. `kit/animate.py` bakes the clips and `kit/face.py` gives him his face. `kit/quickbake.py` replaces a few clips in a finished model.
3. Copy the result over `StreamingAssets/models/jackpot.glb`, then `python moves.py`, `python publish.py` and `python trophy.py` (with
   `PYTHONPATH=../kit`). He has his own trophy and clapping clips, so `tools/anim/podium.py` is not for him.
4. `python tools/fighters/palettes/palettes.py`, always after `publish.py`: his other colours.
5. `kit/verify.py`, `tools/anim/audit.py`, then the rule checks (`Tests/Editor/JackpotKitChecks.cs` covers his dice, cards, slot machine and items).
   The audit counts many one-frame turns of the cards, chips and items: they are thrown and spun on purpose.

In the game: `Sim/Engine/Jackpot.cs` holds the rules of his specials; `EffectsView.Jackpot.cs`, `ProjectilesView.Jackpot.cs` and
`FighterView.Jackpot.cs` draw them. His room in CUSTOMIZE is `jackpot` in `tools/stages/menu/rooms.py`.
