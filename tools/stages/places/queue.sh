#!/bin/bash
# queue.sh <work folder> place...: full-detail builds, one after another
S=$1; shift
export PYTHONDONTWRITEBYTECODE=1
for p in "$@"; do
  "/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python build.py -- $p $S/$p.new.glb $S all > $S/$p.log 2>&1
  [ -f $S/$p.new.glb ] && mv -f $S/$p.new.glb $S/$p.glb
  echo $p; grep -E "wrote|Error|people" $S/$p.log
done
