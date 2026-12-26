# Six-sided pictures of chosen moments:  sh shots.sh <work folder> <out.jpg> clip:share ...      (two at a time)
cd "$(dirname "$0")" || exit 1
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; W=$1; O=$2; shift 2; i=0; L=""
for c in "$@"; do i=$((i+1)); ("$B" -b --python view6.py -- "$W/finn.glb" "$W/_s$i.png" "$c" 2>&1 | grep -i "error\|line ") & L="$L $W/_s$i.png"; [ $((i%2)) = 0 ] && wait; done; wait
python - "$O" $L <<'P'
import sys
from PIL import Image
im=[Image.open(f).convert('RGB').resize((1080,720)) for f in sys.argv[2:]]
o=Image.new('RGB',(2160 if len(im)>1 else 1080,720*((len(im)+1)//2)))
for i,x in enumerate(im): o.paste(x,(i%2*1080,i//2*720))
o.save(sys.argv[1],quality=88)
P
