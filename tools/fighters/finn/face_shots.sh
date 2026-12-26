# His face close up, from in front, three-quarter and the side:  sh face_shots.sh <work folder> <clip> <out.jpg>
cd "$(dirname "$0")" || exit 1
W=$1; mkdir -p "$W/look"
"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python ../kit/look.py -- "$W/finn.glb" "$W/look" a,$2,0,0,5,0,.52,.80,700 b,$2,0,40,8,0,.50,.95,700 c,$2,0,90,5,0,.5,1.3,700 2>&1 | grep -i "error\|line "
python - "$W/look" "$3" <<'P'
import sys
from PIL import Image
o=Image.new('RGB',(2100,700))
for i,x in enumerate('abc'): o.paste(Image.open(f'{sys.argv[1]}/{x}.png').convert('RGB'),(i*700,0))
o.save(sys.argv[2],quality=90)
P
