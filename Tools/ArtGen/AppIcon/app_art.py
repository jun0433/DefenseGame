"""App build art: icon (a red die that is also a castle keep, in front of the void portal), mouse cursor, splash.
Same inked look as the title screen: uses ../TitleScreen/title_style.py and its packed images."""
import base64, io, math, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TITLE = os.path.join(HERE, '..', 'TitleScreen')
sys.path.insert(0, TITLE)
from title_style import *

GOLD = ('#d6a23e', '#ffe08a', '#8a5320')
RED_L = ('#b8332c', '#d8503e', '#8a2420')      # face turned to the light
RED_R = ('#6e1c1c', '#7e2422', '#4a1214')      # face in shadow
RED_T = ('#e8705a', '#f08a70', '#c8503e')      # upward faces

def paint(rgb, A, mask, cols=None, ink=0, **kw):
    """Ink outline of `ink` px around the mask, then the shaded mask itself (cols None: outline only).
    Works in place on the mask's bounding box, which is much faster than whole-canvas passes."""
    ys, xs = np.nonzero(mask)
    if len(ys) == 0: return
    p = int(ink) + 3
    box = (slice(max(0, ys.min() - p), ys.max() + p + 1), slice(max(0, xs.min() - p), xs.max() + p + 1))
    m = mask[box]; r, a = rgb[box], A[box]
    if ink: r, a = over(r, a, np.zeros(m.shape + (3,), np.float32) + INK, outline_alpha(m, ink))
    if cols: r, a = over(r, a, shade(m, *cols, **kw), m.astype(np.float32))
    rgb[box], A[box] = r, a

def title_image(name):
    """An image the title screen already uses, straight from its packed data."""
    with open(os.path.join(TITLE, 'data', name + '.b64')) as f:
        return Image.open(io.BytesIO(base64.b64decode(f.read()))).convert('RGBA')

# ------------------------------------------------------------------ die keep
def die_keep(S, width, cx=0.5, cy=0.5, tilt=-7):
    """The die keep on a transparent S x S canvas; `width` is its width as a share of S, centred on (cx, cy)."""
    SS = 2; W = S * SS
    yaw, pitch = math.radians(34), math.radians(23)
    def raw(p):
        x, y, z = p                                   # x right, y towards the viewer, z up; the die is centred on 0
        rx, ry = x * math.cos(yaw) - y * math.sin(yaw), x * math.sin(yaw) + y * math.cos(yaw)
        sx, sy = rx, ry * math.sin(pitch) - z * math.cos(pitch)
        a = math.radians(tilt)
        return sx * math.cos(a) - sy * math.sin(a), sx * math.sin(a) + sy * math.cos(a)

    H = 0.5; LIP = 0.56; Z1 = 0.5; Z2 = 0.6; Z3 = 0.84; T = 0.2     # half size, trim, heights, merlon thickness
    corners = [raw((x, y, z)) for x in (-H, H) for y in (-H, H) for z in (-H,)] + \
              [raw((x, y, z)) for x in (-LIP, LIP) for y in (-LIP, LIP) for z in (Z1, Z3)]
    x0, x1 = min(p[0] for p in corners), max(p[0] for p in corners)
    y0, y1 = min(p[1] for p in corners), max(p[1] for p in corners)
    k = width * W / (x1 - x0)
    def P(p):
        x, y = raw(p); return (cx * W + (x - (x0 + x1) / 2) * k, cy * W + (y - (y0 + y1) / 2) * k)

    # (points, colours, seed, ink width) from back to front
    faces = []
    def box(ax, bx, ay, by, az, bz, left=RED_L, right=RED_R, top=RED_T, seed=1):
        # visible sides: y = by (left on screen), x = bx (right on screen), z = bz
        faces.append(([(ax, ay, bz), (bx, ay, bz), (bx, by, bz), (ax, by, bz)], top, seed))
        faces.append(([(ax, by, bz), (bx, by, bz), (bx, by, az), (ax, by, az)], left, seed + 1))
        faces.append(([(bx, by, bz), (bx, ay, bz), (bx, ay, az), (bx, by, az)], right, seed + 2))
    box(-H, H, -H, H, -H, Z1, seed=3)
    box(-LIP, LIP, -LIP, LIP, Z1, Z2, left=GOLD, right=('#8a5320', '#a8702c', '#5a3418'), top=('#3a1416', '#4a1a1c', '#2a0c10'), seed=9)
    m = 0.3                                                          # merlon length; one on each corner, one between
    spots = [-LIP, -m / 2, LIP - m]
    merlons = [(a, a + m, -LIP, -LIP + T) for a in spots] + [(-LIP, -LIP + T, -m / 2, m / 2)] + \
              [(LIP - T, LIP, -m / 2, m / 2)] + [(a, a + m, LIP - T, LIP) for a in spots]
    merlons.sort(key=lambda b: (b[0] + b[1]) * math.sin(yaw) + (b[2] + b[3]) * math.cos(yaw))
    for i, (ax, bx, ay, by) in enumerate(merlons):
        box(ax, bx, ay, by, Z2, Z3, seed=20 + i * 3)

    rgb = np.zeros((W, W, 3), np.float32); A = np.zeros((W, W), np.float32)
    masks = [(poly_mask(W, W, [P(p) for p in pts]), cols, seed) for pts, cols, seed in faces]
    whole = np.zeros((W, W), bool)
    for mk, _, _ in masks: whole |= mk
    paint(rgb, A, whole, ink=k * 0.045)
    seam = k * 0.011
    for mk, cols, seed in masks:
        paint(rgb, A, mk, cols, ink=seam, seed=seed, bands=(0.12, 0.8), bevel=int(k * 0.022), hatch_step=int(k * 0.014) + 3)

    # pips: circles lying on the two side faces (5 on the lit side, 3 on the dark one), drawn as sockets
    def pip(u, v, side, r=0.105):
        pts = []
        for a in np.linspace(0, 2 * math.pi, 40):
            du, dv = u + r * math.cos(a), v + r * math.sin(a)
            pts.append(P((du, H, dv)) if side == 'L' else P((H, du, dv)))
        return poly_mask(W, W, pts)
    d = 0.27; zc = -0.03
    pips = [('L', u, v + zc) for u, v in ((-d, d), (d, d), (0, 0), (-d, -d), (d, -d))] + \
           [('R', u, v + zc) for u, v in ((-d, d), (0, 0), (d, -d))]
    for i, (side, u, v) in enumerate(pips):
        mk = pip(u, v, side)
        cols = ('#efe4c8', '#fff6e0', '#b8a888') if side == 'L' else ('#b8a888', '#cbbd9e', '#8a7c66')
        paint(rgb, A, mk, cols, ink=k * 0.016, seed=40 + i, bands=(0.0, 0.72), bevel=int(k * 0.016))
    return to_img(rgb, A).resize((S, S), Image.LANCZOS)

# ------------------------------------------------------------------ icon
def icon_backdrop(S=1024, swirl=1.25):
    """Full-bleed void swirl. No important detail near the edges, launchers cut them off."""
    SS = 2; W = S * SS
    yy, xx = np.mgrid[0:W, 0:W].astype(np.float32); c = W / 2
    r = np.hypot(xx - c, yy - c) / (c * swirl); a = np.arctan2(yy - c, xx - c)
    wave = np.sin(a * 3 + r * 8.0)
    arms = wave > 0.2
    col = np.zeros((W, W, 3), np.float32) + hexc('#2a0e3e')
    col[arms] = hexc('#6a2a9a')
    col[arms & (r < 0.72)] = hexc('#8a42c0')
    col[arms & (r < 0.5)] = hexc('#b46ce6')
    col[~arms & (r < 0.5)] = hexc('#3c1658')
    col[(wave > 0.2) & (wave < 0.2 + 0.16)] *= 0.72                  # inked lee side of every arm
    hatch = ((xx + yy) % 18) < 5
    col[(r > 0.86) & hatch] *= 0.75
    col[r > 1.02] *= 0.8
    col *= (0.92 + 0.16 * grain(W, W, 5.0, 3))[..., None]
    return to_img(col, np.ones((W, W), np.float32)).resize((S, S), Image.LANCZOS)

def with_shadow(fg, dx=0.012, dy=0.022, alpha=0.55):
    S = fg.width; sh = Image.new('RGBA', fg.size, (14, 11, 16, 0))
    sh.paste((14, 11, 16, 255), (int(S * dx), int(S * dy)), fg.getchannel('A').point(lambda v: int(v * alpha)))
    sh.alpha_composite(fg); return sh

def icon_square(S=1024):
    im = icon_backdrop(S); im.alpha_composite(with_shadow(die_keep(S, 0.76, cy=0.5))); return im.convert('RGB')

def icon_framed(S=1024):
    """Desktop icon: rounded gold frame on transparent corners."""
    SS = 2; W = S * SS
    def rr(inset, rad): return poly_mask(W, W, rounded_rect_pts(W / 2, W / 2, W - 2 * inset * SS, W - 2 * inset * SS, rad * SS, 0, n=16))
    outer, gold, inner_ink, inner = rr(8, 190), rr(20, 180), rr(62, 142), rr(74, 132)
    rgb = np.zeros((W, W, 3), np.float32) + INK; A = outer.astype(np.float32)
    ring = gold & ~inner_ink
    rgb, A = over(rgb, A, shade(gold, *GOLD, seed=5, bands=(0.3, 0.68), bevel=9 * SS, rim_px=5 * SS, smooth=True, hatch_step=12), ring.astype(np.float32))
    frame = to_img(rgb, A)
    bg = np.asarray(icon_backdrop(S).resize((W, W), Image.LANCZOS)).copy(); bg[..., 3] = inner * 255
    frame.alpha_composite(Image.fromarray(bg, 'RGBA'))
    frame = frame.resize((S, S), Image.LANCZOS)
    frame.alpha_composite(with_shadow(die_keep(S, 0.72)))
    return frame

def icon_foreground(S=1024):
    """Android adaptive foreground: everything inside the 66/108 safe circle."""
    return with_shadow(die_keep(S, 0.46))

def icon_monochrome(S=1024):
    """Android 13 themed icon: white silhouette, the drawing survives as cut-out lines."""
    a = np.asarray(die_keep(S, 0.46)).astype(np.float32)
    lum = a[..., :3].max(-1)
    out = np.zeros((S, S, 4), np.uint8) + 255
    out[..., 3] = np.clip((lum - 45) / 25, 0, 1) * a[..., 3]
    return Image.fromarray(out, 'RGBA')

def favicon(S=64):
    """Browser tab icon: only the die, as large as possible."""
    im = die_keep(256, 0.9); return im.resize((S, S), Image.LANCZOS)

# ------------------------------------------------------------------ cursor
def cursor(S=32):
    """Golden blade pointer, red gem on the grip. Drawn on a 32 unit grid; the tip is the hotspot at (1, 1)."""
    k = 32; W = 32 * k
    pts = lambda *ps: poly_mask(W, W, [(x * k, y * k) for x, y in ps])
    # symmetric about the diagonal
    lit = pts((1.6, 1.6), (21.0, 7.6), (11.4, 11.4))
    dark = pts((1.6, 1.6), (11.4, 11.4), (7.6, 21.0))
    grip = pts((11.0, 13.2), (13.2, 11.0), (23.2, 21.0), (21.0, 23.2))
    gem = pts((23.8, 19.2), (28.4, 23.8), (23.8, 28.4), (19.2, 23.8))
    whole = lit | dark | grip | gem
    rgb = np.zeros((W, W, 3), np.float32); A = np.zeros((W, W), np.float32)
    ink = np.zeros((W, W, 3), np.float32) + INK
    rgb, A = over(rgb, A, ink, outline_alpha(whole, 1.5 * k))
    def put(m, cols, seed, **kw):
        nonlocal rgb, A
        rgb, A = over(rgb, A, shade(m, *cols, seed=seed, hatch_step=40, **kw), m.astype(np.float32))
    put(grip, ('#8a5320', '#a8702c', '#5a3418'), 1, flat=True)
    rgb, A = over(rgb, A, ink, outline_alpha(gem, 1.0 * k))
    put(gem, ('#d8403a', '#ff7a60', '#8a2420'), 2, bands=(0.4, 0.7), bevel=int(0.7 * k))
    rgb, A = over(rgb, A, ink, outline_alpha(lit | dark, 0.9 * k))
    put(lit, ('#ffe596', '#fff4c4', '#ffd870'), 3, flat=True)
    put(dark, ('#d6962e', '#d6962e', '#d6962e'), 4, flat=True)
    return to_img(rgb, A).resize((S, S), Image.BOX if S == 32 else Image.LANCZOS)

# ------------------------------------------------------------------ splash
HEROES = (('Tower01', -770, 0.4512), ('Tower02', -500, 0.4564), ('Tower03', 500, 0.5), ('Tower04', 770, 0.5077))

def splash_background():
    """The title scene without logo and buttons, 1920x1080 (positions as in TitleScreenBuilder.cs)."""
    W, H = 1920, 1080
    im = title_image('BG_Sky.png')
    def put(layer, x, bottom):
        """Centre x and distance from the bottom edge, both in screen pixels."""
        full = Image.new('RGBA', (W, H)); full.paste(layer, (round(x - layer.width / 2), round(H - bottom - layer.height)))
        im.alpha_composite(full)
    def fog(bottom, alpha):
        f = title_image('Fog.png'); band = Image.new('RGBA', (W, f.height))
        for x in range(0, W, f.width): band.paste(f, (x, 0))
        band.putalpha(band.getchannel('A').point(lambda v: int(v * alpha)))
        put(band, W / 2, bottom)
    mid = title_image('BG_Mid.png')
    put(title_image('BG_Far.png'), W / 2, 260)
    fog(330, 0.22)
    portal = title_image('Portal.png').resize((360, 360), Image.LANCZOS)
    mid.alpha_composite(portal, (mid.width // 2 - 180, mid.height - 405 - 180))
    put(mid, W / 2, 40)
    fog(120, 0.33)
    put(title_image('BG_Front.png'), W / 2, 0)
    rnd = np.random.RandomState(8); spark = title_image('Ember.png')
    for _ in range(26):
        e = spark.resize((rnd.randint(12, 26),) * 2, Image.LANCZOS)
        put(e, rnd.randint(20, W - 20), rnd.randint(60, 800))
    for name, dx, foot in HEROES:
        h = title_image(f'Hero__{name}_idle0.png')
        if dx > 0: h = h.transpose(Image.FLIP_LEFT_RIGHT); foot = 1 - foot
        put(h, W / 2 + dx + (0.5 - foot) * h.width, 215)
    return im.convert('RGB')

def splash_full(lang='EN'):
    """Background + rays + logo in one picture (store page, launch image, thumbnails)."""
    im = splash_background().convert('RGBA')
    rays = title_image('Rays.png').resize((1330, 1330), Image.LANCZOS)
    rays.putalpha(rays.getchannel('A').point(lambda v: int(v * 0.3)))
    a = np.asarray(rays.getchannel('A')).astype(np.float32)            # fade out above the arch
    a *= np.clip((665 + 215 - np.arange(1330)) / 120, 0, 1)[:, None]
    rays.putalpha(Image.fromarray(a.astype(np.uint8)))
    logo = title_image(f'Logo_{lang}.png'); w = 1180
    logo = logo.resize((w, round(w * logo.height / logo.width)), Image.LANCZOS)
    cy = 265
    im.alpha_composite(rays.crop((0, 665 - cy, 1330, 1330)), (960 - 665, 0))
    im.alpha_composite(logo, (960 - w // 2, cy - logo.height // 2))
    return im.convert('RGB')

def web_logo(lang, w=1000):
    logo = title_image(f'Logo_{lang}.png'); return logo.resize((w, round(w * logo.height / logo.width)), Image.LANCZOS)
