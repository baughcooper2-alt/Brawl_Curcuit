# Render first with Blender: portraits_dk_render.py (jobs at its top); then run this from the folder that holds a/.
# Darwin's, Koko's and Echo's 3D portraits (2026-12-23), cut from renders of their game models (a/<id>_full|head|vs|victory|defeat.png)
from PIL import Image,ImageDraw
import os,numpy as np
X=dict(darwin=(.15,.85),koko=(.20,.93),echo=(0,1)); TOP=dict(koko=.375)   # the head shot's share across, and what's cut off its top (Koko's raised blasters)
K='C:/Brawl_Curcuit/BrawlCircuit/Assets/StreamingAssets/ui/kit/'; O='kit/'
def crop(im): return im.crop(im.getbbox())
def fit(im,w,h,m=.02,bottom=False):
    im=crop(im); k=min(w*(1-2*m)/im.width,h*(1-(m if bottom else 2*m))/im.height); im=im.resize((round(im.width*k),round(im.height*k)),Image.LANCZOS)
    o=Image.new('RGBA',(w,h)); o.alpha_composite(im,((w-im.width)//2,h-im.height if bottom else (h-im.height)//2)); return o
def ends(im,deg): # the bust's cut bottom, rounded
    a=np.array(im); h,w=a.shape[:2]; y,x=np.mgrid[0:h,0:w]; r=h*deg; e=np.minimum(x,w-1-x); a[(y>h-r)&(e<r)&((r-e)**2+(y-(h-r))**2>r*r),3]=0; return Image.fromarray(a)
for who,N,cut,chest in(('darwin','Darwin',.835,.72),('koko','Koko',.84,.70),('echo','Echo',.86,.72)):
    P=f'{O}bc/Portraits/{N}/'
    for d in(P,O+'characters',O+'portraits',O+'icons'): os.makedirs(d,exist_ok=True)
    L=lambda n:Image.open(f'a/{who}_{n}.png').convert('RGBA'); S=lambda im,p:im.save(O+p)
    full=crop(L('full')); hd=L('head'); hd=crop(hd.crop((0,0,hd.width,int(hd.height*cut)))); hd=crop(hd.crop((int(hd.width*X[who][0]),int(hd.height*TOP.get(who,0)),int(hd.width*X[who][1]),hd.height))); bust=ends(hd,.2)
    S(fit(full,1400,1400),f'characters/{who}-full.png'); S(fit(L('vs'),1920,1080,.02),f'characters/{who}-vs.png')
    for n in('victory','defeat'): S(fit(L(n),1200,1600,.04,True),f'characters/{who}-{n}.png')
    S(fit(bust,1254,1254,.01,True),f'portraits/{who}.png'); S(fit(bust,96,96,.01,True),f'icons/stock-{who}.png')
    base=fit(bust,128,128,.03); S(base,f'icons/stock-{who}-base.png')
    g=np.array(base.convert('L'),float)/255; al=np.array(base)[...,3:]; g=np.clip((g-.08)/.8,0,1)[...,None]
    for n,dk,lt in(('jade',(0,46,28),(150,255,170)),('cobalt',(6,28,92),(150,205,255)),('royal',(40,10,84),(222,170,255)),('arctic',(30,62,84),(236,250,255))):
        Image.fromarray(np.concatenate([(np.array(dk)*(1-g)+np.array(lt)*g).astype('uint8'),al],2),'RGBA').save(f'{O}icons/stock-{who}-{n}.png')
    fit(ends(full.crop((0,0,full.width,int(full.height*chest))),.1),768,768,.03).save(P+'chest_up.png'); fit(full,768,768,.05).save(P+'full_body.png'); fit(bust,512,512,.03).save(P+'head.png'); fit(bust,128,128,.03).save(P+'life_icon.png')
    old=Image.open(f'{K}bc/Portraits/Echo/silhouette.png').convert('RGBA'); sil=fit(full,512,512,.06); s=Image.new('RGBA',sil.size,old.getpixel((256,256))); s.putalpha(sil.getchannel('A')); s.save(P+'silhouette.png')
    kt=Image.open(K+'bc/Portraits/Echo/roster_tile.png').convert('RGBA'); hx=kt.getchannel('A').resize((768,664),Image.LANCZOS); bg=Image.new('RGBA',(768,664),(4,24,42,255)); q=crop(hd); q=q.resize((int(644*q.width/q.height),644),Image.LANCZOS); bg.alpha_composite(q.crop((max(0,(q.width-768)//2),0,min(q.width,(q.width+768)//2),644)),(max(0,(768-q.width)//2),20)); bg.putalpha(hx); bg.resize((384,332),Image.LANCZOS).save(P+'roster_tile.png')
import glob
fs=sorted(glob.glob(O+'**/*.png',recursive=True)); W=Image.new('RGB',(8*260,-(-len(fs)//8)*275),(60,66,90)); d=ImageDraw.Draw(W)
for i,f in enumerate(fs):
    im=Image.open(f).convert('RGBA'); s=im.size; im.thumbnail((250,250)); W.paste(im,(i%8*260,i//8*275+16),im); d.text((i%8*260,i//8*275),f[4:].replace('\\','/')+str(s),fill='yellow')
W.save('new.jpg'); print(len(fs))
