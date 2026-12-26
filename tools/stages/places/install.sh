#!/bin/bash
# install.sh <work folder> <StreamingAssets folder> <place...>: puts built places into the game's files
S=$1; D=$2; shift 2
for p in "$@"; do
  cp $S/$p.glb $D/models/stages/$p.glb
  cp $S/${p}_sky.png $D/backdrops/${p}_backdrop.png
  cp $S/crowd/$p-{a,b,c}.png $D/backdrops/crowd/
done
echo '{"columns": 4, "rows": 4, "frames": 16, "fps": 12, "content": [0, 0, 1, 1], "perCell": 8}' > $D/backdrops/crowd/seated.json
PYTHONDONTWRITEBYTECODE=1 python stage.py $D/data/stages "$@"
