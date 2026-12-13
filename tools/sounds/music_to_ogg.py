# WAV to OGG Vorbis (160 kbps) with Blender's own audio library (no ffmpeg needed):
#   blender -b --python music_to_ogg.py -- <in.wav> <out.ogg> [<in2.wav> <out2.ogg> ...]
import aud, sys
a = sys.argv[sys.argv.index("--") + 1:]
for i in range(0, len(a), 2):
    s = aud.Sound(a[i])
    s.write(a[i + 1], rate=44100, channels=aud.CHANNELS_STEREO, format=aud.FORMAT_FLOAT32, container=aud.CONTAINER_OGG, codec=aud.CODEC_VORBIS, bitrate=160000)
    print("OGG", a[i + 1])
