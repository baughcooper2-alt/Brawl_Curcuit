# Build Kurenai's body and look at it:  sh build.sh <work folder> [--draft] [views]
cd "$(dirname "$0")" || exit 1
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; export PYTHONDONTWRITEBYTECODE=1 PYTHONIOENCODING=utf8
"$B" -b --python ../kit/build.py -- "$1/kurenai.blend" $2 2>&1 | grep -i "saved\|error\|line \|total\|overlap\|atlas"
"$B" -b --python ../kit/view.py -- "$1/kurenai.blend" "$1/v.png" "${3:-qfsb}" 900 2>&1 | grep -i "error\|line "
