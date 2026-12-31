# Build Maverick, working out only the shapes that changed:   sh try.sh <work folder> <part,part|all|none> [draft]
# Leaves <work folder>/maverick.blend, bare.glb (as sculpted) and maverick.glb (with his face, ../kit/face.py, his flight feathers folded, rest.py). No clips: ../kit/animate.py bakes those.
cd "$(dirname "$0")" || exit 1
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
W="$1"; P="$2"
export PYTHONDONTWRITEBYTECODE=1 SCULPT_CACHE="${SCULPT_CACHE:-$W/fields}"
mkdir -p "$SCULPT_CACHE"
[ "$P" = all ] && P=jacket,collar,hand,chest,crest,badge,head,lower_beak,top_beak,legs,shorts,cuff,wrist_down,fan1,fan2,fan3,fan4,fan5,tail,tongue,throat,shirt
if [ "$P" != none ]; then
    echo "$P" | tr , '\n' | xargs -P 4 -I{} sh -c 'rm -f "$SCULPT_CACHE/{}.npz"; "$0" --python-use-system-env -b --python ../kit/fields.py -- {} 2>&1 | grep "field\|Error\|line "' "$B"
fi
D=; [ "$3" = draft ] && D=--draft
"$B" --python-use-system-env -b --python ../kit/build.py -- "$W/maverick.blend" $D 2>&1 | grep -i "total\|saved\|error\|line [0-9]\|overlap\|atlas"
[ "$3" = draft ] && exit 0
"$B" -b "$W/maverick.blend" --python-expr "import bpy; bpy.ops.export_scene.gltf(filepath='$W/bare.glb', export_format='GLB', export_animations=False, export_tangents=True, export_def_bones=False, export_yup=True, export_image_format='AUTO', export_influence_nb=4, export_rest_position_armature=True)" 2>&1 | grep -i "error\|finished"
python3 ../kit/face.py "$W/bare.glb" "$W/maverick.glb"
python3 rest.py "$W/maverick.glb"
