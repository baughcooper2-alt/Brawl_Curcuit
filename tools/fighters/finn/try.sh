# Bake clips and give him his face:  sh try.sh <work folder> [clip,clip]
cd "$(dirname "$0")" || exit 1
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; export PYTHONDONTWRITEBYTECODE=1 PYTHONIOENCODING=utf8
"$B" -b --python ../kit/animate.py -- "$1/finn.blend" "$1/bare.glb" $2 2>&1 | grep -i "error\|line \|done\]\|overreach_mm.*[1-9][0-9]\.[0-9]"
python ../kit/face.py "$1/bare.glb" "$1/finn.glb"
