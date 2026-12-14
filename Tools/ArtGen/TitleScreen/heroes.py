"""The four defenders for the title screen: the same designs as the in-game towers (df_heroes2, level 3),
drawn bigger, without the level pad, with the weapon already in their hands.
Frames: idle 0-3 (breathing) and attack 0-2 (the in-game attack poses, weapon firing on frame 1)."""
import os, sys
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'DarkFantasy'))
import df_heroes2
from df_engine import render
from df_heroes2 import HEROES2, IDLE_DY

df_heroes2.pad = lambda lv: []             # no tile pad on the title screen
PX = 400                                   # body box size in pixels
CW, CH = int(PX * 1.5), int(PX * 1.12)     # canvas: room for the gun barrel / staff
BX, BY = int(PX * 0.12), int(PX * 0.06)    # where the body box sits in the canvas
AIM = {'Tower01': 9, 'Tower02': 14}        # aiming heroes hold the weapon a little up (degrees)

def frame(h, name, body_args, kick=0.0, lift=0.0, fire=False, lv=3):
    body = render(h['body'](lv, *body_args), PX)
    wpn = render(h['weapon'](lv, fire), PX)
    gx, gy = h['grip']; ax, ay = h['attach']
    gpx = ((gx + 1) / 2 * PX, (gy + 1) / 2 * PX)
    if name in AIM:
        wpn = wpn.rotate(AIM[name], resample=Image.BICUBIC, center=gpx)
    dy = body_args[0] if body_args else 0.0
    img = Image.new('RGBA', (CW, CH))
    img.alpha_composite(body, (BX, BY))
    ox = BX + round((ax - gx + kick) / 2 * PX); oy = BY + round((ay - gy + dy + lift) / 2 * PX)
    layer = Image.new('RGBA', (CW, CH)); layer.paste(wpn, (ox, oy)); img.alpha_composite(layer)
    return img

def build():
    """Returns {name: {'idle': [img]*4, 'attack': [img]*3}} and the foot position (fraction of canvas, from bottom-left)."""
    out = {}
    for name, h in HEROES2.items():
        idle = [frame(h, name, (dy, 0.0, 0.0)) for dy in IDLE_DY]
        lifts = h.get('lift', [0.0] * 3)
        atk = [frame(h, name, p, kick=h['kick'][i], lift=lifts[i], fire=(i == 1)) for i, p in enumerate(h['poses'])]
        out[name] = dict(idle=idle, attack=atk)
    foot = ((BX + PX / 2) / CW, 1 - (BY + (0.72 + 1) / 2 * PX) / CH)
    return out, foot

if __name__ == '__main__':
    heroes, foot = build(); print('foot', foot)
    os.makedirs('/tmp/title/heroes', exist_ok=True)
    for n, d in heroes.items():
        for k, fr in d.items():
            for i, im in enumerate(fr): im.save(f'/tmp/title/heroes/{n}_{k}{i}.png')
