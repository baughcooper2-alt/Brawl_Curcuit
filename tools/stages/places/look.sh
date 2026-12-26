#!/bin/bash
# look.sh <work folder> <place> [shots...]: pictures of a built place, in its own light
S=$1; P=$2; shift 2
declare -A K=([canopy]="1,.93,.76,3.2 .62,.80,.84,.75 .74,.88,.78,500,1400,.5" [nightshift]="1,.62,.86,1.7 .42,.36,.80,.8 .42,.20,.56,500,1500,.6"
 [redrock]="1,.78,.52,3.4 .86,.60,.62,.6 .92,.58,.42,500,1500,.5" [moonreed]="1,.93,.74,2.1 .44,.60,.84,.8 .52,.70,.76,500,1500,.55"
 [aurora]="1,.86,.70,1.9 .46,.68,.94,.9 .36,.56,.74,500,1500,.55" [tidebreak]="1,.80,.56,2.8 .50,.64,.74,.8 .46,.58,.62,500,1500,.5")
[ $# = 0 ] && set -- 200,30,0,7 380,45,0,7 260,40,-120,7 260,40,120,7
"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python look.py -- $S/$P.glb $S/${P}_ $S/${P}_sky.png $S/crowd $P ${K[$P]} "$@" 2>&1 | grep -iE "error"
python -c "
from PIL import Image
n=$#
for a in range(0,n,2):
  W=Image.new('RGB',(1600,900*min(2,n-a)))
  for j in range(min(2,n-a)): W.paste(Image.open(f'$S/${P}_{a+j}.jpg'),(0,900*j))
  W.save(f'$S/v{a}.jpg')"
