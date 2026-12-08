# 보스 이미지 생성 (Kenney Tower Defense CC0 타일시트 조합). 사용: python build_boss.py <출력 폴더>
# 타일시트 경로는 아래 im= 줄에서 지정. 결과 PNG는 base64로 Tools/ArtGen/boss/ 에 저장되고, Unity 메뉴 Tools > DefenseGame > Import Boss Sprites 가 Assets/Textures/Enemy 로 풀어줌.
import sys
from PIL import Image, ImageFilter, ImageEnhance
import numpy as np
im=Image.open(sys.argv[2] if len(sys.argv)>2 else 'towerDefense_tilesheet@2.png').convert('RGBA')
OUT=sys.argv[1]
def t(r,c): return im.crop((c*128,r*128,c*128+128,r*128+128))
def crop(x): return x.crop(x.getbbox())
def rot(x,deg): return x.rotate(deg,resample=Image.BICUBIC,expand=True)
def sc(x,f): return x.resize((max(1,round(x.width*f)),max(1,round(x.height*f))),Image.LANCZOS)
def tint(x,rgb,amt):
    a=np.asarray(x).astype(float); g=a[...,:3].mean(-1,keepdims=True)
    col=np.array(rgb,float)*(g/255.0)*1.25
    a[...,:3]=a[...,:3]*(1-amt)+np.clip(col,0,255)*amt
    return Image.fromarray(a.astype('uint8'),'RGBA')
def paste(c,x,cx,cy): c.alpha_composite(x,(round(cx-x.width/2),round(cy-x.height/2)))
def glow(c,rgb,r=110,alpha=120):
    g=Image.new('RGBA',c.size,(0,0,0,0)); 
    from PIL import ImageDraw
    d=ImageDraw.Draw(g); W=c.width
    d.ellipse((W/2-r,W/2-r,W/2+r,W/2+r),fill=rgb+(alpha,))
    g=g.filter(ImageFilter.GaussianBlur(26)); out=Image.new('RGBA',c.size,(0,0,0,0)); out.alpha_composite(g); out.alpha_composite(c); return out
def finish(c,rgb,name):
    # shadow
    a=c.getchannel('A').point(lambda v:v*90//255); sh=Image.new('RGBA',c.size,(0,0,0,0)); sh.putalpha(a); sh=sh.filter(ImageFilter.GaussianBlur(5))
    base=Image.new('RGBA',c.size,(0,0,0,0)); base.alpha_composite(sh,(6,6)); base.alpha_composite(c)
    base=glow(base,rgb)
    base=base.resize((128,128),Image.LANCZOS)
    base.save(f'{OUT}/{name}.png'); return base
W=256
# B1 Juggernaut: heavy twin-body tank, dark red, big red turret
c=Image.new('RGBA',(W,W),(0,0,0,0))
body=tint(crop(t(11,15)),(200,80,60),0.6); body=sc(body,1.6)
from PIL import ImageDraw
for dy in (-1,1):
    track=Image.new('RGBA',(int(body.width*1.04),26),(50,52,58,255)); d=ImageDraw.Draw(track)
    for x in range(4,track.width,12): d.rectangle((x,3,x+5,22),fill=(85,88,96,255))
    paste(c,track,128,128+dy*(body.height/2+4))
paste(c,body,128,128)
tur=crop(rot(t(10,20),-90)); tur=sc(tur,1.3); paste(c,tur,150,128)
b1=finish(c,(255,80,60),'Boss_01_Brute')
# B2 Summoner: carrier plane (grey, violet) with 2 small drones on wings
c=Image.new('RGBA',(W,W),(0,0,0,0))
pl=tint(crop(t(11,18)),(150,100,230),0.6); pl=sc(pl,2.0); paste(c,pl,128,128)
for dy in (-62,62):
    dr=crop(t(11,17)); dr=sc(tint(dr,(170,120,255),0.5),0.75); paste(c,dr,96,128+dy)
b2=finish(c,(170,90,255),'Boss_02_Summoner')
# B3 Hive Queen: green hive disc with 3 soldier pods + green turret core
c=Image.new('RGBA',(W,W),(0,0,0,0))
disc=crop(t(5,18)); disc=sc(tint(disc,(120,220,90),0.35),1.5); paste(c,disc,128,128)
import math
for k in range(5):
    a=math.radians(k*72); s=crop(t(10,15)); s=sc(s,1.5)
    s=rot(s,-math.degrees(a)); paste(c,s,128+math.cos(a)*62,128-math.sin(a)*62)
core=crop(rot(t(10,19),-90)); core=sc(core,1.0); paste(c,core,140,128)
b3=finish(c,(90,255,120),'Boss_03_HiveQueen')
# B4 Overlord: octagon fortress, gold accents, red cannon, rocket pods, exhaust
c=Image.new('RGBA',(W,W),(0,0,0,0))
ex=crop(rot(t(12,21),90)); ex=sc(ex,1.4)
for dy in (-40,40): paste(c,ex,40,128+dy)
base=crop(t(7,20)); base=sc(tint(base,(230,190,80),0.45),1.75); paste(c,base,128,128)
for dy in (-58,58):
    pod=crop(rot(t(8,21),-90)); pod=sc(pod,0.9); paste(c,pod,120,128+dy)
tur=crop(rot(t(10,20),-90)); tur=sc(tur,1.25); paste(c,tur,150,128)
b4=finish(c,(255,210,70),'Boss_04_Overlord')
prev=Image.new('RGBA',(4*140,150),(46,160,80,255))
for i,b in enumerate([b1,b2,b3,b4]): prev.alpha_composite(b,(i*140+6,10))
prev.save(f'{OUT}/preview.png')
