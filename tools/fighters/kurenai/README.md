# Kurenai, the kitsune swordswoman

Built with the shared kit (`tools/fighters/kit`, see `tools/fighters/README.md`). What she should do is in `docs/kurenai-moveset.md` (the
owner's words from the Production HQ board) and how she moves in `docs/kurenai-motion.md`.

| File | What it holds |
|---|---|
| `anatomy.py`, `sculpt.py`, `paint.py`, `visage.py`, `rig.py` | her body, clothes, sword and sheath, face and bones |
| `gear.py`, `states.py`, `acts.py`, `clips.py` | the animation: standing and moving; every move, emote and victory; the list of them all |
| `moon.py` | the ultimate's courtyard: five props, five pictures and the scene `kurenai_moon` in `data/breakers.json` (`--paint` redraws the pictures) |
| `moves.py` | every move's numbers |
| `art.py`, `sounds.py` | portraits and icons rendered from the model; her sounds and voice, all made in code |

## Her tails and clothes

Seven tails, floating behind her in a loose fan. The clips give them their shape (`tail`, `fan` and `tbend` in `gear.py`); in the game
`FighterView.Cloth.cs` then lets them, the coat, the sash and the scarf trail behind her as she moves. Every loose part is a `cloth_` bone.

## Building

1. `sh build.sh <work folder>`: her body.
2. `kit/animate.py` bakes the clips and `kit/face.py` gives her her face. `kit/quickbake.py` replaces a few clips in a finished model.
3. Copy the result over `StreamingAssets/models/kurenai.glb`, then `python moves.py`, `python publish.py` and `python trophy.py <that model>`
   (with `PYTHONPATH=../kit`). She has her own trophy and clapping clips.
4. `art.py` (its header has the two commands), `tools/ui/broadcast_art.py`, then `python tools/fighters/palettes/palettes.py kurenai`, always
   after `publish.py`: her other colours.
5. `kit/verify.py`, `tools/anim/audit.py`, then the rule checks (`Tests/Editor/KurenaiKitChecks.cs`).

In the game: `Sim/Engine/Kurenai.cs` holds the rules of her specials and supers; `EffectsView.Kurenai.cs`, `ProjectilesView.Kurenai.cs` and
`FighterView.Kurenai.cs` draw them, and `FighterView.Tails.cs` her tails lighting as the sword charges. Her room in CUSTOMIZE is `kurenai` in `tools/stages/menu/rooms.py`.
