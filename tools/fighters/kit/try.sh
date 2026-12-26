# Build a draft and look at it:  sh kit/try.sh <fighter folder> <old.glb> <work folder> <draft|full> [look.py's shots ...]
cd "$(dirname "$0")/../$1" || exit 1
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"
export PYTHONDONTWRITEBYTECODE=1 PYTHONIOENCODING=utf8
D=; [ "$4" = draft ] && D=--draft
O="$3/$1.glb"; OLD="$2"; W="$3"; shift 4
rm -f "$O"
"$B" -b --python ../kit/rebody.py -- "$OLD" "$O" $D 2>&1 | grep -i "rebody\|error\|line\|warn" | grep -v "_[lr] " 
[ -f "$O" ] && "$B" -b --python ../kit/look.py -- "$O" "$W" "$@" 2>&1 | grep -i "error\|line " 
