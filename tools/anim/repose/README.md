# Repose plans: moves and hits that are easier to read (2026-12-30)

`tools/anim/repose.py` changes poses inside clips that already exist: it adds turns and places on top of the old motion at chosen frames, so the
timing of a move stays the same. Each file here is the plan for one fighter. The words a plan can use are explained at the top of `repose.py`.

| File | What it holds |
|---|---|
| `<fighter>.py` | that fighter's plan: `PLAN` (clip: poses) and, for some, `CLEAR` (tails or wings lifted out of the floor by `../floor.py`) |
| `reacts.py` | the shared getting-hit set: front, back, above, below, air, stagger, launch, breaking a grab, falling face down, dizzy |
| `echo_build.py <in> <out> <wings> <ears>` | makes Echo's wings bigger and his ears smaller. Used: 1.45 and .66 |

## Building again

Every plan starts from the models as they were **before** this work (commit 20a4d8b). Running one on a finished model would add the poses twice.

1. Take the old model out of git: `git show 20a4d8b:BrawlCircuit/Assets/StreamingAssets/models/<rig>.glb > old.glb`.
2. For Echo only: `echo_build.py old.glb wings.glb 1.45 .66`, then use `wings.glb`.
3. Run `repose.py` with the plan on it (its header has the command) and put the result in the game.
4. Check with `tools/anim/audit.py` and `tools/anim/floor.py`, and look at pictures of the first frame that hits, with the hit areas drawn.

The game sizes a fighter by its highest point. Echo's ears were his highest point, so with smaller ears his `fit` in `models.json` is 0.8803;
that keeps his body exactly as big as it was.
