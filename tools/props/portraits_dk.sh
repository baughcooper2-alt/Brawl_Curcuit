# sh portraits_dk.sh <work folder> [darwin] [koko] [echo]: renders each one's five pictures into <work>/a (then: cd <work>; python portraits_dk.py -> kit/)
T="$(cd "$(dirname "$0")" && pwd)"; M="$T/../../BrawlCircuit/Assets/StreamingAssets/models"; B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; W="$1"; shift; mkdir -p "$W/a"
r() { "$B" -b --python "$T/portraits_dk_render.py" -- "$M/$1.glb" "$W/a" "$2" $3 2>&1 | grep -i "error\|trace"; }
for f in "$@"; do case $f in
darwin) r darwin "darwin_full,Darwin_Idle,0,-28,3,0,.52,3.9,1600,1600;darwin_head,Darwin_Walk,0,-26,2,0,.74,2.3,1600,1600;darwin_vs,Darwin_Tilt_F,8,-50,3,0,.52,4.2,1900,1900;darwin_victory,Darwin_Emote_Eureka,34,-20,3,0,.58,4.2,1600,1600;darwin_defeat,Darwin_Dizzy,10,-20,3,0,.5,3.9,1600,1600" 0,.004,.785,.142,.147,.122,.72;;
koko) r duddud "koko_full,Koko_Idle,0,-28,3,0,.66,4.7,1600,1600;koko_head,Koko_Emote_Proud,40,-24,2,0,.90,2.6,1600,1600;koko_vs,Koko_Jab_1,6,-50,3,0,.66,4.7,1900,1900;koko_victory,Koko_Emote_Proud,40,-20,3,0,.66,4.7,1600,1600;koko_defeat,Koko_Dizzy,10,-20,3,0,.62,4.7,1600,1600";;
echo) r echo "echo_full,Echo_Stance,0,-28,3,0,.88,6.6,1600,1600;echo_head,Echo_Stance,0,-26,2,0,1.44,3.5,1600,1600;echo_vs,Echo_Tilt_F,8,-50,3,0,.88,6.8,1900,1900;echo_victory,Echo_Emote_Flex,50%,-20,3,0,.95,7.0,1600,1600;echo_defeat,Echo_Dizzy,10,-20,3,0,.85,6.6,1600,1600";;
esac; done
