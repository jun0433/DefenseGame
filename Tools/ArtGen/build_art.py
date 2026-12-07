import sys, colorsys
from PIL import Image, ImageFilter, ImageChops, ImageDraw
import numpy as np
import os
K=os.path.join(os.environ.get('KENNEY_TILES','kenney_tiles'),'t%03d.png')
SRC=sys.argv[1]; OUT=sys.argv[2]
import os; os.makedirs(OUT,exist_ok=True)
def k(i): return Image.open(K%i).convert('RGBA')
S=128
def hue(im, deg, sat=1.0, val=1.0):
    a=np.asarray(im).astype(float)/255
    rgb=a[...,:3]; out=a.copy()
    import numpy as _n
    r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]
    mx=rgb.max(-1); mn=rgb.min(-1); d=mx-mn
    h=_n.zeros_like(mx)
    m=d>1e-6
    rm=m&(mx==r); gm=m&(mx==g)&~rm; bm=m&~rm&~gm
    h[rm]=((g-b)[rm]/d[rm])%6; h[gm]=((b-r)[gm]/d[gm])+2; h[bm]=((r-g)[bm]/d[bm])+4
    h=h/6; s=_n.where(mx>0,d/_n.maximum(mx,1e-6),0); v=mx
    h=(h+deg/360)%1; s=_n.clip(s*sat,0,1); v=_n.clip(v*val,0,1)
    i=_n.floor(h*6).astype(int)%6; f=h*6-_n.floor(h*6)
    p=v*(1-s); q=v*(1-f*s); t=v*(1-(1-f)*s)
    R=_n.choose(i,[v,q,p,p,t,v]); G=_n.choose(i,[t,v,v,q,p,p]); B=_n.choose(i,[p,p,t,v,v,q])
    out[...,0],out[...,1],out[...,2]=R,G,B
    return Image.fromarray((out*255).astype('uint8'),'RGBA')
def crop(im):
    return im.crop(im.getbbox())
def fit(im,size):
    im=crop(im); w,h=im.size; sc=size/max(w,h)
    return im.resize((max(1,round(w*sc)),max(1,round(h*sc))),Image.LANCZOS)
def center(canvas,im,cx=S/2,cy=S/2):
    canvas.alpha_composite(im,(round(cx-im.width/2),round(cy-im.height/2)))
def scaled(i_or_im,f):
    im=k(i_or_im) if isinstance(i_or_im,int) else i_or_im
    return im.resize((round(S*f),round(S*f)),Image.LANCZOS)
def shadow(im,off=4,alpha=70,blur=3):
    a=im.getchannel('A').point(lambda v:v*alpha//255)
    sh=Image.new('RGBA',im.size,(0,0,0,0)); sh.putalpha(a)
    sh=sh.filter(ImageFilter.GaussianBlur(blur))
    out=Image.new('RGBA',im.size,(0,0,0,0)); out.alpha_composite(sh,(off,off) if off>=0 else (0,0)); return out

# ---------------- tiles ----------------
grass=k(158); sand=k(161)
def tile_from_mask(name):
    src=Image.open(f'{SRC}/Tile/{name}.png').convert('L'); w,h=src.size
    # 3x3 region grid of the placeholder (black stripe ~29/121 of the cell)
    fx=[15/121,0.5,106/121]
    M=30; edges=[0,M,S-M,S]
    m=Image.new('L',(S,S),0); d=ImageDraw.Draw(m)
    for j,fy in enumerate(fx):
        for i,fxx in enumerate(fx):
            if src.getpixel((int(fxx*w),int(fy*h)))>128:
                d.rectangle((edges[i],edges[j],edges[i+1]-1,edges[j+1]-1),fill=255)
    # soften inner corners a little; keep cell edges crisp so tiles connect
    big=m.resize((S*4,S*4),Image.NEAREST).filter(ImageFilter.GaussianBlur(6))
    big=big.point(lambda v:255 if v>128 else 0).resize((S,S),Image.LANCZOS)
    big=ImageChops.lighter(big,ImageChops.multiply(m,m.filter(ImageFilter.MinFilter(9))))
    rim=big.filter(ImageFilter.MaxFilter(5))
    t=grass.copy()
    edge=Image.new('RGBA',(S,S),(222,203,160,255)); edge.putalpha(rim)
    t.alpha_composite(edge)
    s2=sand.copy(); s2.putalpha(big); t.alpha_composite(s2)
    return t
for i in range(15):
    n=f'Tile_Road_{i:02d}'; tile_from_mask(n).save(f'{OUT}/{n}.png')
# base: plain grass ; wall (buildable): grass with square slot
grass.save(f'{OUT}/Tile_00_Base.png')
w=grass.copy(); ov=Image.new('RGBA',(S*4,S*4),(0,0,0,0)); d=ImageDraw.Draw(ov)
d.rounded_rectangle((40,40,S*4-41,S*4-41),radius=56,fill=(255,255,255,28),outline=(20,120,50,90),width=12)
w.alpha_composite(ov.resize((S,S),Image.LANCZOS))
w.save(f'{OUT}/Tile_01_Wall.png')
# start/goal: road (full) + marker
def marker(base, color_deg, icon):
    t=base.copy()
    ring=k(19)  # target-ish square outline icon on transparent
    ring=hue(ring,0,1,1)
    center(t,ring)
    return t
st=Image.new('RGBA',(S,S),(0,0,0,0))
pad=fit(k(181),100); pad=hue(pad,-200,2.5,1.0)   # reddish pad
center(st,shadow(pad,3)); center(st,pad)
arrow=fit(k(23),40); center(st,arrow)
st.save(f'{OUT}/Tile_02_Start.png')
gl=Image.new('RGBA',(S,S),(0,0,0,0))
pad=fit(k(181),100); pad=hue(pad,0,2.5,1.0)
center(gl,shadow(pad,3)); center(gl,pad)
flag=fit(k(19),56); center(gl,flag)
gl.save(f'{OUT}/Tile_03_Goal.png')

# ---------------- towers ----------------
BASES={1:182,2:181,3:183}
def pips(c,n,col=(255,205,40,255)):
    d=ImageDraw.Draw(c)
    r=7; xs=[S/2]*n
    ys={1:[S/2],2:[S/2-11,S/2+11],3:[S/2-20,S/2,S/2+20]}[n]
    for y in ys:
        x=16
        d.ellipse((x-r-2,y-r-2,x+r+2,y+r+2),fill=(60,60,60,255))
        d.ellipse((x-r,y-r,x+r,y+r),fill=col)
def tower(level, turret, base_tint=None, turret_scale=1.0, extra=None):
    c=Image.new('RGBA',(S,S),(0,0,0,0))
    b=k(BASES[level]).resize((112,112),Image.LANCZOS)
    if base_tint is not None: b=hue(b,*base_tint)
    center(c,shadow(b,4)); center(c,b)
    if extra: extra(c)
    if turret is not None:
        tu=turret.rotate(-90,resample=Image.BICUBIC,expand=False)
        if turret_scale!=1.0: tu=tu.resize((round(S*turret_scale),)*2,Image.LANCZOS)
        center(c,shadow(tu,3,90,2)); center(c,tu)
    pips(c,level)
    return c
# Cannon: gray turrets, growing
tower(1,k(228)).save(f'{OUT}/Tower01_Lv01.png')
tower(2,k(204)).save(f'{OUT}/Tower01_Lv02.png')
tower(3,k(205)).save(f'{OUT}/Tower01_Lv03.png')
# Laser: green turret family
tower(1,k(250),turret_scale=0.9).save(f'{OUT}/Tower02_Lv01.png')
tower(2,k(250)).save(f'{OUT}/Tower02_Lv02.png')
tower(3,hue(k(251),120,1.0,1.0)).save(f'{OUT}/Tower02_Lv03.png')
# Slow: icy blue crystal
def ice(im): return hue(im,75,0.9,1.05)
def slow(level):
    def ex(c):
        if level>=2:
            disc=fit(ice(k(134)),{2:84,3:96}[level]); center(c,disc)
    star=fit(ice(k(135)),{1:64,2:70,3:84}[level])
    t=tower(level,None,extra=ex)
    pips_l=level
    center(t,shadow(star,3,90,2)); center(t,star)
    return t
for L in (1,2,3): slow(L).save(f'{OUT}/Tower03_Lv0{L}.png')
# Buff: green aura
def buff(level):
    def ex(c):
        disc=fit(k(134),{1:64,2:80,3:96}[level]); center(c,disc)
    t=tower(level,None,extra=ex)
    if level>=2:
        leaf=fit(k(133),{2:44,3:56}[level]); center(t,leaf)
    if level==3:
        coin=fit(k(273),22); center(t,coin)
    return t
for L in (1,2,3): buff(L).save(f'{OUT}/Tower04_Lv0{L}.png')

# ---------------- enemies ----------------
def enemy(parts,size,ES=64):
    # enemies are drawn at (near) native Kenney resolution on a 64px canvas -> no upscaling blur
    body=Image.new('RGBA',(S,S),(0,0,0,0))
    for p in parts: body.alpha_composite(k(p))
    body=crop(body); w,h=body.size; sc=min(1.0,size/max(w,h))
    body=body.resize((max(1,round(w*sc)),max(1,round(h*sc))),Image.LANCZOS)
    c=Image.new('RGBA',(ES,ES),(0,0,0,0))
    sh=shadow(body,0,80,1.5)
    c.alpha_composite(sh,(round(ES/2-body.width/2)+2,round(ES/2-body.height/2)+2))
    c.alpha_composite(body,(round(ES/2-body.width/2),round(ES/2-body.height/2)))
    return c
enemy([246],60).save(f'{OUT}/Enemy_01.png')
enemy([248],60).save(f'{OUT}/Enemy_02.png')
enemy([247],60).save(f'{OUT}/Enemy_03.png')
enemy([272],62).save(f'{OUT}/Enemy_04.png')
enemy([270,293],62).save(f'{OUT}/Enemy_05.png')
print('ok')
