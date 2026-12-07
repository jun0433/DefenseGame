import sys, os, math, io, re
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT=sys.argv[2]; os.makedirs(OUT,exist_ok=True); SVG=open(sys.argv[1]).read()
def vk(i,size):
    import cairosvg
    r,c=divmod(i-1,23)
    svg=re.sub(r'viewBox="[^"]*"',f'viewBox="{c*64} {r*64} 64 64"',SVG,count=1)
    svg=re.sub(r'width="1472px" height="832px"',f'width="{size}px" height="{size}px"',svg,count=1)
    return Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode()))).convert('RGBA')
def radial(n):
    y,x=np.mgrid[0:n,0:n]+0.5; c=n/2
    return np.hypot(x-c,y-c)/c, np.arctan2(y-c,x-c)
def compose(layers,n):
    """layers: list of (alpha array 0..1, rgb) painted bottom->top"""
    out=np.zeros((n,n,4))
    for a,rgb in layers:
        a=np.clip(a,0,1)[...,None]; col=np.array(rgb,float)/255
        out[...,:3]=out[...,:3]*(1-a)+col*a*1.0 if False else (out[...,:3]*out[...,3:]*(1-a)+col*a)/np.maximum(out[...,3:]*(1-a)+a,1e-6)
        out[...,3:]=out[...,3:]*(1-a)+a
    return Image.fromarray((np.clip(out,0,1)*255).astype('uint8'),'RGBA')
def smooth(x,e0,e1):
    t=np.clip((x-e0)/(e1-e0),0,1); return t*t*(3-2*t)
# --- Buff: golden-green glow with 4-point sparkle
n=128; r,th=radial(n)
glow=(1-smooth(r,0,1))**2*0.55
star=np.maximum(np.exp(-((np.abs(np.cos(th)))**0.5*r*7)**2) ,np.exp(-((np.abs(np.sin(th)))**0.5*r*7)**2))*(1-smooth(r,0.2,0.95))
core=1-smooth(r,0.05,0.22)
compose([(glow,(255,200,60)),(star*0.95,(255,225,120)),(core,(255,255,230))],n).save(f'{OUT}/BuffEffect.png')
# --- Laser hit: spiky burst, lime halo, white core
spikes=(0.5+0.5*np.cos(th*8))**6
burst=np.clip(spikes*(1-smooth(r,0.15,0.95))*1.2,0,1)
halo=(1-smooth(r,0,0.75))**1.5*0.7
core=1-smooth(r,0.08,0.3)
compose([(halo,(40,200,255)),(burst,(150,240,255)),(core,(255,255,255))],n).save(f'{OUT}/LaserHitEffect.png')
# --- Slow: frost ring with ticks
n=256; r,th=radial(n)
ring=np.exp(-((r-0.86)/0.05)**2)
inner=smooth(r,0.35,0.86)*(1-smooth(r,0.86,0.9))*0.35
ticks=((0.5+0.5*np.cos(th*12))**30)*np.exp(-((r-0.74)/0.05)**2)
hl=np.exp(-((r-0.86)/0.015)**2)
compose([(inner,(120,200,255)),(ring,(70,160,240)),(ticks*0.9,(200,235,255)),(hl*0.9,(240,250,255))],n).save(f'{OUT}/SlowEffect.png')
# --- Laser beam (for LineRenderer): across-width profile, along-length constant
n=64; y=(np.mgrid[0:n,0:n][0]+0.5)/n; d=np.abs(y-0.5)*2
halo=(1-smooth(d,0.0,1.0))**1.5*0.85
core=1-smooth(d,0.12,0.38)
compose([(halo,(30,190,255)),(core,(235,250,255))],n).save(f'{OUT}/LaserBeam.png')
# --- Projectile: Kenney cannonball + faint warm glow
n=48; r,_=radial(n)
glow=compose([((1-smooth(r,0.3,1.0))*0.55,(255,190,80))],n)
ball=vk(276,256); ball=ball.crop(ball.getbbox()).resize((26,26),Image.LANCZOS)
glow.alpha_composite(ball,((n-26)//2,(n-26)//2)); glow.save(f'{OUT}/Projectile01.png')
# --- Attack range: soft fill + dashed rim with dark outline
n=512; r,th=radial(n)
fill=(1-smooth(r,0.97,0.985))*(0.10+0.10*smooth(r,0.5,0.97))
dash=(np.cos(th*48)>-0.2).astype(float)
rim=np.exp(-((r-0.975)/0.009)**2)
outline=np.exp(-((r-0.975)/0.016)**2)
compose([(fill,(255,255,255)),(outline*0.45,(30,40,45)),(rim*dash,(255,255,255))],n).save(f'{OUT}/TowerAttackRange.png')
print('ok')
