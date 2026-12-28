# Build Cairn, working out only the shapes that changed:   sh try.sh <work folder> <part,part|all|none> [draft]
cd "$(dirname "$0")" || exit 1
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
W="$1"; P="$2"
export PYTHONDONTWRITEBYTECODE=1 SCULPT_CACHE="${SCULPT_CACHE:-$W/fields}"
mkdir -p "$SCULPT_CACHE"
[ "$P" = all ] && P=head,arms,shell,legs,plastron,shorts,nails,bridge,tail,brace
if [ "$P" != none ]; then
    echo "$P" | tr , '\n' | xargs -P 4 -I{} sh -c 'rm -f "$SCULPT_CACHE/{}.npz"; "$0" --python-use-system-env -b --python fields.py -- {} 2>&1 | grep "field\|Error\|line "' "$B"
fi
D=; [ "$3" = draft ] && D=--draft
"$B" --python-use-system-env -b --python ../kit/build.py -- "$W/cairn.blend" $D 2>&1 | grep -i "total\|saved\|error\|line [0-9]\|overlap\|atlas"
