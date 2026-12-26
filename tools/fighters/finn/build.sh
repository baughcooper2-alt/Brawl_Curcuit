# Build Finn's skin and look at it from the turnaround's sides:  sh build.sh <work folder>      (about two minutes)
cd "$(dirname "$0")" || exit 1
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; export PYTHONDONTWRITEBYTECODE=1 PYTHONIOENCODING=utf8
"$B" -b --python ../kit/build.py -- "$1/finn.blend" 2>&1 | grep -i "saved\|error\|line "
"$B" -b --python view6.py -- "$1/finn.blend" "$1/v6.png" 2>&1 | grep -i "error\|line "
