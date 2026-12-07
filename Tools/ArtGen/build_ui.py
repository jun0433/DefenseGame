import sys, re, io, os
import cairosvg
from PIL import Image, ImageDraw, ImageFilter
SVG=open(sys.argv[1]).read(); OUT=sys.argv[2]; os.makedirs(OUT,exist_ok=True)
SS=4
def vk(i,size):
    r,c=divmod(i-1,23)
    svg=re.sub(r'viewBox="[^"]*"',f'viewBox="{c*64} {r*64} 64 64"',SVG,count=1)
    svg=re.sub(r'width="1472px" height="832px"',f'width="{size}px" height="{size}px"',svg,count=1)
    return Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode()))).convert('RGBA')
def fitc(im,size):
    im=im.crop(im.getbbox()); w,h=im.size; s=size/max(w,h)
    return im.resize((round(w*s),round(h*s)),Image.LANCZOS)
def canvas(w,h): return Image.new('RGBA',(w,h),(0,0,0,0))
def place(c,im,dy=0):
    c.alpha_composite(im,((c.width-im.width)//2,(c.height-im.height)//2+dy))
def shadow_of(im,off,alpha=60,blur=0):
    a=im.getchannel('A').point(lambda v:v*alpha//255); s=Image.new('RGBA',im.size,(0,0,0,0)); s.putalpha(a)
    if blur: s=s.filter(ImageFilter.GaussianBlur(blur))
    o=canvas(*im.size); o.alpha_composite(s,(0,off)); return o
def finish(big,w,h):  # supersampled -> final
    return big.resize((w,h),Image.LANCZOS)
# palette (from Kenney TD stone/turret colours)
OUTL=(58,70,76,255); STONE=(143,164,166,255); STONE_L=(176,196,198,255); DARK=(47,57,64,235); DARK2=(38,46,52,235)
def panel(w,h,fill,r=20,bw=6,ow=3):
    W,H=w*SS,h*SS; c=canvas(W,H); d=ImageDraw.Draw(c)
    d.rounded_rectangle((0,0,W-1,H-1-3*SS),radius=r*SS,fill=(0,0,0,70))         # drop shadow
    d.rounded_rectangle((0,3*SS,W-1,H-1),radius=r*SS,fill=(0,0,0,70))
    d.rounded_rectangle((0,0,W-1,H-1-3*SS),radius=r*SS,fill=OUTL)
    d.rounded_rectangle((ow*SS,ow*SS,W-1-ow*SS,H-1-3*SS-ow*SS),radius=(r-ow)*SS,fill=STONE)
    d.rounded_rectangle((ow*SS,ow*SS,W-1-ow*SS,(ow+3)*SS+ (r)*SS),radius=(r-ow)*SS,fill=STONE_L)  # top highlight
    d.rounded_rectangle((ow*SS,(ow+3)*SS,W-1-ow*SS,H-1-3*SS-ow*SS),radius=(r-ow)*SS,fill=STONE)
    i=(ow+bw)*SS
    d.rounded_rectangle((i,i,W-1-i,H-1-3*SS-i),radius=max(2,(r-ow-bw))*SS,fill=fill)
    return finish(c,w,h)
panel(320,112,DARK).save(f'{OUT}/UI_Frame_Empty.png')
panel(320,112,STONE_L).save(f'{OUT}/UI_Frame_Full.png')
panel(181,180,DARK2,r=22).save(f'{OUT}/UI_TowerBorder.png')
# icons
def icon(im,w,h,size):
    c=canvas(w,h); im=fitc(im,size); place(c,shadow_of(im,6,55),0); place(c,im); return c
icon(vk(273,600),148,156,128).save(f'{OUT}/UI_Gold.png')
icon(vk(246,600).rotate(90,resample=Image.BICUBIC,expand=True),148,156,136).save(f'{OUT}/UI_Enemy.png')
# heart (Kenney flat style)
def heart(size=600):
    c=canvas(size,size); d=ImageDraw.Draw(c)
    def shape(d,inset,col):
        s=size; r=s*0.27-inset
        d.ellipse((s*0.08+inset,s*0.12+inset,s*0.08+inset+2*r,s*0.12+inset+2*r),fill=col)
        d.ellipse((s*0.92-inset-2*r,s*0.12+inset,s*0.92-inset,s*0.12+inset+2*r),fill=col)
        d.polygon([(s*0.095+inset*1.2,s*0.47),(s*0.905-inset*1.2,s*0.47),(s*0.5,s*0.92-inset*1.6)],fill=col)
    shape(d,0,(170,52,46,255)); shape(d,size*0.045,(231,76,60,255))
    hl=canvas(size,size); dh=ImageDraw.Draw(hl); dh.ellipse((size*0.2,size*0.22,size*0.36,size*0.38),fill=(255,255,255,110))
    c.alpha_composite(hl); return c
icon(heart(),148,155,132).save(f'{OUT}/UI_PlayerHP.png')
# wave flag
def flag(size=600):
    c=canvas(size,size); d=ImageDraw.Draw(c); s=size
    d.rounded_rectangle((s*0.16,s*0.06,s*0.26,s*0.96),radius=s*0.04,fill=OUTL)
    d.rounded_rectangle((s*0.185,s*0.085,s*0.235,s*0.935),radius=s*0.02,fill=STONE_L)
    o=[(s*0.24,s*0.1),(s*0.9,s*0.1),(s*0.74,s*0.31),(s*0.9,s*0.52),(s*0.24,s*0.52)]
    d.polygon(o,fill=(170,52,46,255))
    k=s*0.04; i=[(s*0.24,s*0.1+k),(s*0.9-k*2.2,s*0.1+k),(s*0.74-k,s*0.31),(s*0.9-k*2.2,s*0.52-k),(s*0.24,s*0.52-k)]
    d.polygon(i,fill=(231,76,60,255))
    d.ellipse((s*0.13,s*0.02,s*0.29,s*0.14),fill=(241,196,15,255),outline=(196,150,10,255),width=int(s*0.02))
    return c
icon(flag(),150,155,136).save(f'{OUT}/UI_Wave.png')
# start wave: Kenney glyph style (white, gray outline) play triangle
def play(size=600):
    c=canvas(size,size); d=ImageDraw.Draw(c); s=size
    d.polygon([(s*0.18,s*0.08),(s*0.92,s*0.5),(s*0.18,s*0.92)],fill=(160,160,160,255))
    d.polygon([(s*0.24,s*0.19),(s*0.8,s*0.5),(s*0.24,s*0.81)],fill=(255,255,255,255))
    d.polygon([(s*0.24,s*0.62),(s*0.8,s*0.5),(s*0.24,s*0.81)],fill=(222,222,222,255))
    return c.filter(ImageFilter.SMOOTH)
icon(play(),192,192,150).save(f'{OUT}/UI_StartWave.png')
print('ok')
