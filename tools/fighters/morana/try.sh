# Build Morana, working out only the shapes that changed:   sh try.sh <work folder> <part,part|all|none> [draft]
# Leaves <work folder>/morana.blend, bare.glb (as sculpted) and morana.glb (with her face, ../kit/face.py). No clips: ../kit/animate.py bakes those.
cd "$(dirname "$0")" || exit 1
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
W="$1"; P="$2"
export PYTHONDONTWRITEBYTECODE=1 SCULPT_CACHE="${SCULPT_CACHE:-$W/fields}"
mkdir -p "$SCULPT_CACHE"
[ "$P" = all ] && P=suit,ruff,head,boot,mask,glove,glove_long,fore,upper,cuff,labrum,maw,neck,joints,upper2,fore2,hand2,roots
if [ "$P" != none ]; then                      # (each is written over the one before it)
    echo "$P" | tr , '\n' | xargs -P 4 -I{} sh -c '"$0" --python-use-system-env -b --python ../kit/fields.py -- {} 2>&1 | grep "field\|Error\|line "' "$B"
fi
D=; [ "$3" = draft ] && D=--draft
"$B" --python-use-system-env -b --python ../kit/build.py -- "$W/morana.blend" $D 2>&1 | grep -i "total\|saved\|error\|line [0-9]\|overlap\|atlas"
[ "$3" = draft ] && exit 0
"$B" -b "$W/morana.blend" --python-expr "import bpy; bpy.ops.export_scene.gltf(filepath='$W/bare.glb', export_format='GLB', export_animations=False, export_tangents=True, export_def_bones=False, export_yup=True, export_image_format='AUTO', export_influence_nb=4, export_rest_position_armature=True)" 2>&1 | grep -i "error\|finished"
[ -f visage.py ] && python3 ../kit/face.py "$W/bare.glb" "$W/morana.glb"
