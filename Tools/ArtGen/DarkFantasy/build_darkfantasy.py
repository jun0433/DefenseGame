"""Builds every dark-fantasy texture for DefenseGame from code (no external images).

    pip install pillow numpy scipy
    python build_darkfantasy.py <out folder>

Writes PNGs under <out>/Assets/Textures/... (same names as the game uses) plus
<out>/preview/*.png, and <out>/manifest.json (path, pixels-per-unit, pivot) used by the
Unity menu Tools > DefenseGame > Apply Dark Fantasy Art.
"""
import sys, os, json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from df_engine import render, hexc, noise, over, to_img, INK, MAT, E, C, R, P, L, star, mir
from df_units import ENEMIES, BOSSES
from df_heroes2 import HEROES2, IDLE_DY

OUT = sys.argv[1] if len(sys.argv) > 1 else 'out'
MANIFEST = []
def save(img, rel, ppu=None, pivot=None):
    path = os.path.join(OUT, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path, optimize=True)
    MANIFEST.append(dict(path=rel, ppu=ppu, pivot=pivot))
    return img

def c(name): return tuple(int(v) for v in hexc(MAT[name]))

# =================================================================== units
# Towers (defender characters): renderer child is scaled 0.8. The box is drawn 1.1 world units tall and the
# pivot sits low so the tower base stands on the tile centre.
TOWER_PX, TOWER_WORLD, TOWER_LIFT = 256, 1.1, 0.15
tower_ppu = TOWER_PX / (TOWER_WORLD / 0.8)
tower_pivot = [0.5, 0.5 - TOWER_LIFT / TOWER_WORLD]
S_LOCAL = TOWER_WORLD / 0.8 / 2            # box unit -> renderer-local unit
LIFT_LOCAL = TOWER_LIFT / 0.8
HERO_META = []
for name, h in HEROES2.items():
    entry = dict(tower=name, aims=h['aims'], cosmeticInterval=h['cosmetic'], cosmeticNeedsTarget=h.get('cosmeticNeedsTarget', False),
                 nova=h.get('nova', ''), levels=[])
    gx, gy = h['grip']; ax, ay = h['attach']
    wpivot = [round((gx + 1) / 2, 4), round(1 - (gy + 1) / 2, 4)]
    for lv in (1, 2, 3):
        folder = f'Assets/Textures/Hero/{name}'
        idle = [render(h['body'](lv, dy), TOWER_PX) for dy in IDLE_DY]
        atk = [render(h['body'](lv, *p), TOWER_PX) for p in h['poses']]
        wpn = render(h['weapon'](lv, False), TOWER_PX); wfire = render(h['weapon'](lv, True), TOWER_PX)
        LV = dict(idle=[], attack=[])
        for i, im in enumerate(idle):
            p_ = f'{folder}/Lv{lv}_idle{i}.png'; save(im, p_, round(tower_ppu, 2), tower_pivot); LV['idle'].append(p_)
        for i, im in enumerate(atk):
            p_ = f'{folder}/Lv{lv}_attack{i}.png'; save(im, p_, round(tower_ppu, 2), tower_pivot); LV['attack'].append(p_)
        LV['weapon'] = f'{folder}/Lv{lv}_weapon.png'; save(wpn, LV['weapon'], round(tower_ppu, 2), wpivot)
        LV['weaponFire'] = f'{folder}/Lv{lv}_weapon_fire.png'; save(wfire, LV['weaponFire'], round(tower_ppu, 2), wpivot)
        LV['attach'] = dict(x=round(ax * S_LOCAL, 4), y=round(-ay * S_LOCAL + LIFT_LOCAL, 4))
        LV['tip'] = dict(x=round((h['tip'][0] - gx) * S_LOCAL, 4), y=round(-(h['tip'][1] - gy) * S_LOCAL, 4))
        LV['idleDy'] = [round(v * S_LOCAL, 4) for v in IDLE_DY]
        LV['attackDx'] = [round(v * S_LOCAL, 4) for v in h['kick']]
        LV['attackDy'] = [round(v * S_LOCAL, 4) for v in h.get('lift', [0.0] * len(h['kick']))]
        entry['levels'].append(LV)
        # shop / upgrade icon: first idle frame with the weapon in its hands
        icon = idle[0].copy()
        icon.alpha_composite(wpn, (round((ax - gx) / 2 * TOWER_PX), round((ay - gy) / 2 * TOWER_PX)))
        save(icon, f'Assets/Textures/Tower/{name}_Lv0{lv}.png', round(tower_ppu, 2), tower_pivot)
    HERO_META.append(entry)
# Enemies/bosses: renderer child is scaled 0.5.
for name, (d, px, size) in {**ENEMIES, **BOSSES}.items():
    save(render(d, px), f'Assets/Textures/Enemy/{name}.png', round(px / (size / 0.5), 2), [0.5, 0.42])

# =================================================================== tiles
T = 128
def periodic_voronoi(n, seed, size=T):
    rnd = np.random.RandomState(seed); pts = rnd.rand(n, 2) * size
    allp = np.concatenate([pts + [dx * size, dy * size] for dx in (-1, 0, 1) for dy in (-1, 0, 1)])
    yy, xx = np.mgrid[0:size, 0:size]
    d, idx = cKDTree(allp).query(np.dstack([xx, yy]).reshape(-1, 2), k=2)
    return (d[:, 0].reshape(size, size), d[:, 1].reshape(size, size), (idx[:, 0] % n).reshape(size, size), pts[idx[:, 0] % n].reshape(size, size, 2))

def ground(seed=1):
    n = noise(T, T, 40, seed, wrap=True) * 0.5 + noise(T, T, 12, seed + 1, wrap=True) * 0.3 + noise(T, T, 4, seed + 2, wrap=True) * 0.2
    rgb = np.zeros((T, T, 3), np.float32) + hexc('#334029') * (0.78 + 0.45 * n)[..., None]
    return rgb

def tufts(img, spots, col=(78, 90, 56, 255), dark=(30, 36, 24, 255)):
    d = ImageDraw.Draw(img)
    for x, y in spots:
        for dx, h in ((-6, 10), (-2, 15), (3, 12), (7, 9)):
            d.line([(x + dx * 0.4, y), (x + dx, y - h)], fill=dark, width=4)
            d.line([(x + dx * 0.4, y), (x + dx, y - h)], fill=col, width=2)

def cobble():
    d1, d2, ci, cen = periodic_voronoi(26, 7)
    rnd = np.random.RandomState(3); shade = 0.78 + 0.4 * rnd.rand(26)
    st = hexc('#6a6058') * shade[ci][..., None] * (0.88 + 0.24 * noise(T, T, 3, 5, wrap=True))[..., None]
    yy, xx = np.mgrid[0:T, 0:T]
    dx = ((cen[..., 0] - xx + T / 2) % T) - T / 2; dy = ((cen[..., 1] - yy + T / 2) % T) - T / 2
    bev = np.clip((dx + dy) / 22, -1, 1); st *= (1 + 0.2 * bev)[..., None]
    gap = (d2 - d1)
    st[gap < 4.5] = hexc('#1e1a17'); st[(gap >= 4.5) & (gap < 6.5)] *= 0.7
    return st

def road_tile(conn):
    g = ground(11); st = cobble()
    m = np.zeros((T, T), bool); i = 16
    m[i:T - i, i:T - i] = True
    if 'N' in conn: m[0:T - i, i:T - i] = True
    if 'S' in conn: m[i:T, i:T - i] = True
    if 'W' in conn: m[i:T - i, 0:T - i] = True
    if 'E' in conn: m[i:T - i, i:T] = True
    mi = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5))
    m2 = np.asarray(mi) > 127
    # keep straight edges at connected tile borders
    if 'N' in conn: m2[0:8, i:T - i] = m[0:8, i:T - i]
    if 'S' in conn: m2[T - 8:, i:T - i] = m[T - 8:, i:T - i]
    if 'W' in conn: m2[i:T - i, 0:8] = m[i:T - i, 0:8]
    if 'E' in conn: m2[i:T - i, T - 8:] = m[i:T - i, T - 8:]
    rgb = g.copy(); rgb[m2] = st[m2]
    edge = ndi.binary_dilation(m2, iterations=4) & ~m2
    for side, sl in (('N', (slice(0, 1), slice(None))), ('S', (slice(T - 1, T), slice(None))), ('W', (slice(None), slice(0, 1))), ('E', (slice(None), slice(T - 1, T)))):
        pass
    rgb[edge] = hexc('#141210')
    sh = ndi.binary_dilation(m2, iterations=7) & ~ndi.binary_dilation(m2, iterations=4)
    rgb[sh] *= 0.72
    img = to_img(rgb, np.ones((T, T)))
    spots = [(p[0], p[1]) for p in ((10, 12), (118, 10), (12, 118), (116, 120)) if not m2[min(T - 1, p[1]), min(T - 1, p[0])] and not ndi.binary_dilation(m2, iterations=10)[p[1], p[0]]]
    tufts(img, spots)
    return img

def slot_ground(seed=1, deco=True):
    rgb = ground(seed)
    img = to_img(rgb, np.ones((T, T))); d = ImageDraw.Draw(img)
    d.rounded_rectangle([5, 5, T - 6, T - 6], radius=12, outline=(24, 30, 20, 255), width=2)
    d.rounded_rectangle([7, 7, T - 8, T - 8], radius=10, outline=(70, 84, 52, 120), width=1)
    if deco:
        tufts(img, [(30, 40), (96, 100)])
        d.ellipse([86, 28, 100, 38], fill=(90, 86, 80, 255), outline=INK + (255,), width=2)
        d.ellipse([22, 92, 30, 98], fill=(90, 86, 80, 255), outline=INK + (255,), width=2)
    return img

def full_cobble():
    rgb = cobble(); return to_img(rgb, np.ones((T, T)))

ROADS = ['WE', 'NS', 'SE', 'SW', 'NW', 'NE', 'NWE', 'NSE', 'SWE', 'NSW', 'NSWE', 'N', 'E', 'S', 'W']
for i, conn in enumerate(ROADS):
    save(road_tile(conn), f'Assets/Textures/Tile/Tile_Road_{i:02d}.png')
save(slot_ground(1), 'Assets/Textures/Tile/Tile_01_Wall.png')
save(slot_ground(2, False), 'Assets/Textures/Tile/Tile_00_Base.png')

def black_hole():
    """Start tile: a swirling black hole the monsters crawl out of (hard stepped bands, no blur)."""
    ss = 3; S = T * ss
    base = full_cobble().resize((S, S), Image.NEAREST)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dx, dy = (xx - S / 2) / (S / 2), (yy - S / 2) / (S / 2) * 1.12   # a little flattened (3/4 view)
    r = np.hypot(dx, dy); th = np.arctan2(dy, dx)
    arm = np.sin(3 * th + 7.0 * np.log(r + 0.05))                      # three spiral arms
    rim = 0.92 + 0.05 * np.sin(9 * th)
    rgb = np.asarray(base, np.float32)[..., :3].copy()
    # scorched, cracked ground around the hole
    scorch = (r < rim + 0.12) & (r >= rim)
    rgb[scorch] *= 0.45
    inside = r < rim
    col = np.zeros((S, S, 3), np.float32)
    col[:] = hexc('#3a1f4a')
    col[arm > 0.35] = hexc('#5d2f78')
    col[arm > 0.75] = hexc('#8a4bb0')
    col[r < 0.62] = np.where((arm[r < 0.62] > 0.2)[:, None], hexc('#2a1236'), hexc('#160a1e'))
    ring = (r > 0.3) & (r < 0.38)
    col[ring] = hexc('#d39cff'); col[(r > 0.33) & (r < 0.35)] = hexc('#f6e8ff')
    col[r < 0.3] = hexc('#050307')
    rgb[inside] = col[inside]
    edge = (r >= rim) & (r < rim + 0.05)
    rgb[edge] = np.array(INK, np.float32)
    img = to_img(rgb, np.ones((S, S))); d = ImageDraw.Draw(img)
    rnd = random.Random(5)
    for i in range(7):                               # cracks
        a = i * 2 * math.pi / 7 + rnd.random() * 0.4; r0 = 0.97 * S / 2; pts = [(S / 2 + r0 * math.cos(a), S / 2 + r0 * math.sin(a) / 1.12)]
        for k in range(3):
            a += (rnd.random() - 0.5) * 0.5; r0 += S * 0.05
            pts.append((S / 2 + r0 * math.cos(a), S / 2 + r0 * math.sin(a) / 1.12))
        d.line(pts, fill=INK + (255,), width=3 * ss)
    for (a, rr, sz) in ((0.6, 0.7, 0.05), (2.4, 0.55, 0.04), (4.1, 0.78, 0.045), (5.3, 0.5, 0.035)):   # debris sucked in
        x, y = S / 2 + rr * S / 2 * math.cos(a), S / 2 + rr * S / 2 * math.sin(a) / 1.12; q = sz * S
        d.polygon([(x - q, y), (x, y - q * 0.8), (x + q, y - q * 0.2), (x + q * 0.4, y + q * 0.7)], fill=(98, 92, 88, 255), outline=INK + (255,), width=ss * 2)
    for (a, rr) in ((3.6, 0.47), (0.3, 0.5)):        # something is looking out of the dark
        x, y = S / 2 + rr * S / 2 * math.cos(a), S / 2 + rr * S / 2 * math.sin(a) / 1.12
        for ex in (-0.035, 0.035):
            d.ellipse([x + ex * S - 0.018 * S, y - 0.012 * S, x + ex * S + 0.018 * S, y + 0.012 * S], fill=(255, 90, 58, 255))
    return img.resize((T, T), Image.LANCZOS)
gate = dict(layers=[
    [(R(-0.86, -0.5, 0.86, 0.8), 'stone'), (R(-0.86, -0.5, 0.86, -0.38), 'slate', ['flat']),
     (R(-0.86, 0.1, 0.86, 0.14), 'slate', ['flat']), (R(-0.86, 0.46, 0.86, 0.5), 'slate', ['flat'])],
    [(R(-0.42, -0.06, 0.42, 0.8), 'wood'), (E(0, -0.06, 0.42, 0.34), 'wood'),
     (R(-0.42, 0.2, 0.42, 0.26), 'iron', ['flat']), (R(-0.42, 0.52, 0.42, 0.58), 'iron', ['flat']), (R(-0.02, -0.38, 0.02, 0.8), 'inkm', ['flat'])],
    [(R(x, -0.82, x + 0.26, -0.48), 'stone') for x in (-0.86, -0.42, 0.16, 0.6)] +
    [(R(-0.74, -0.2, -0.6, 0.2), 'iron'), (P((-0.76, -0.2), (-0.67, -0.52), (-0.58, -0.2)), 'amber'),
     (R(0.6, -0.2, 0.74, 0.2), 'iron'), (P((0.58, -0.2), (0.67, -0.52), (0.76, -0.2)), 'amber')]])
save(black_hole(), 'Assets/Textures/Tile/Tile_02_Start.png')
for rel, spr in (('Assets/Textures/Tile/Tile_03_Goal.png', gate),):
    base = full_cobble(); base.alpha_composite(render(spr, T, outline=3)); save(base, rel)

# =================================================================== background (28 x 12.4 units at 100 ppu)
BW, BH = 2800, 1240; CX, CY = BW // 2, BH // 2
mx0, mx1, my0, my1 = CX - 550, CX + 550, CY - 500, CY + 500
n = noise(BH, BW, 160, 21) * 0.5 + noise(BH, BW, 40, 22) * 0.3 + noise(BH, BW, 8, 23) * 0.2
rgb = np.zeros((BH, BW, 3), np.float32) + hexc('#232a1f') * (0.7 + 0.6 * n)[..., None]
yy, xx = np.mgrid[0:BH, 0:BW]
vig = np.clip(1.25 - np.hypot((xx - CX) / BW, (yy - CY) / BH) * 1.4, 0.35, 1)
rgb *= vig[..., None]
bg = to_img(rgb, np.ones((BH, BW)))
TREE = dict(layers=[[(R(-0.08, 0.2, 0.08, 0.95), 'wood'), (P((0.0, 0.4), (0.5, -0.1), (0.56, -0.04), (0.06, 0.5)), 'wood'),
                     (P((0.0, 0.3), (-0.5, -0.3), (-0.56, -0.24), (-0.04, 0.42)), 'wood')],
                    [(P((-0.7, 0.3), (-0.6, -0.4), (-0.2, -0.86), (0.3, -0.8), (0.7, -0.3), (0.66, 0.3), (0.2, 0.46), (-0.3, 0.46)), 'grass')]])
DEAD = dict(layers=[[(R(-0.07, -0.2, 0.07, 0.95), 'wood'), (P((0.0, 0.2), (0.6, -0.5), (0.66, -0.44), (0.06, 0.32)), 'wood'),
                     (P((0.0, 0.0), (-0.5, -0.7), (-0.56, -0.64), (-0.04, 0.1)), 'wood'), (P((-0.02, -0.2), (0.1, -0.9), (0.16, -0.88), (0.06, -0.2)), 'wood')]])
ROCK = dict(layers=[[(P((-0.8, 0.6), (-0.6, -0.2), (-0.1, -0.6), (0.5, -0.4), (0.8, 0.2), (0.6, 0.6)), 'stone')]])
GRAVE = dict(layers=[[(P((-0.5, 0.8), (-0.5, -0.4), (-0.3, -0.8), (0.3, -0.8), (0.5, -0.4), (0.5, 0.8)), 'slate'),
                      (R(-0.06, -0.56, 0.06, 0.1), 'inkm', ['flat']), (R(-0.28, -0.36, 0.28, -0.26), 'inkm', ['flat'])]])
SKULL = dict(layers=[[(E(0, -0.1, 0.7, 0.62), 'bone'), (R(-0.36, 0.3, 0.36, 0.76), 'bone'),
                      (E(-0.28, -0.08, 0.18, 0.2), 'inkm', ['flat']), (E(0.28, -0.08, 0.18, 0.2), 'inkm', ['flat'])]])
props = [(TREE, 150, 230, 6), (DEAD, 120, 200, 3), (ROCK, 50, 90, 4), (GRAVE, 50, 76, 2), (SKULL, 26, 36, 1)]
cache = {}
random.seed(20261209); placed = []
def free(x, y, r):
    if mx0 - 60 - r < x < mx1 + 60 + r and my0 - 60 - r < y < my1 + 60 + r: return False
    return all((x - px) ** 2 + (y - py) ** 2 > (r + pr) ** 2 * 0.5 for px, py, pr in placed)
items = []
tries = 0
while len(items) < 120 and tries < 30000:
    tries += 1
    spr, lo, hi, w = random.choices(props, [p[3] for p in props])[0]
    s = random.randint(lo, hi); x = random.randint(-40, BW + 40); y = random.randint(-40, BH + 40)
    if not free(x, y, s // 2): continue
    placed.append((x, y, s // 2)); items.append((y, x, s, spr))
for y, x, s, spr in sorted(items, key=lambda t: t[0]):
    key = (id(spr), s)
    if key not in cache: cache[key] = render(spr, s, ss=2, outline=max(2, s / 50))
    im = cache[key]
    if random.random() < 0.5: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    shd = Image.new('RGBA', im.size, (0, 0, 0, 0)); shd.putalpha(im.split()[3].point(lambda a: int(a * 0.4)))
    bg.alpha_composite(shd, (x - s // 2 + 8, y - s // 2 + 10)); bg.alpha_composite(im, (x - s // 2, y - s // 2))
d = ImageDraw.Draw(bg)
d.rectangle((mx0 - 30, my0 - 30 + 14, mx1 + 30, my1 + 30 + 14), fill=(0, 0, 0, 160))
d.rectangle((mx0 - 30, my0 - 30, mx1 + 30, my1 + 30), fill=INK + (255,))
d.rectangle((mx0 - 25, my0 - 25, mx1 + 25, my1 + 25), fill=(66, 62, 60, 255))
for i in range(mx0 - 25, mx1 + 25, 50):     # stone blocks on the frame
    d.line((i, my0 - 25, i, my0 - 1), fill=INK + (255,), width=3); d.line((i + 25, my1 + 1, i + 25, my1 + 25), fill=INK + (255,), width=3)
for j in range(my0 - 25, my1 + 25, 50):
    d.line((mx0 - 25, j, mx0 - 1, j), fill=INK + (255,), width=3); d.line((mx1 + 1, j + 25, mx1 + 25, j + 25), fill=INK + (255,), width=3)
d.line((mx0 - 25, my0 - 25, mx1 + 25, my0 - 25), fill=(150, 140, 120, 255), width=3)
d.line((mx0 - 25, my0 - 25, mx0 - 25, my1 + 25), fill=(150, 140, 120, 255), width=3)
d.rectangle((mx0, my0, mx1, my1), fill=(20, 18, 16, 255))
for (x, y) in ((mx0 - 12, my0 - 12), (mx1 + 12, my0 - 12), (mx0 - 12, my1 + 12), (mx1 + 12, my1 + 12)):
    d.rectangle((x - 22, y - 22, x + 22, y + 22), fill=INK + (255,)); d.rectangle((x - 17, y - 17, x + 17, y + 17), fill=(201, 154, 58, 255))
    d.rectangle((x - 8, y - 8, x + 8, y + 8), fill=(120, 86, 32, 255))
save(bg, 'Assets/Textures/Background/BG_Battlefield.png')

# =================================================================== effects
def stepped_beam(w, h):
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    bands = [(0.5, (36, 110, 108, 255)), (0.36, (58, 170, 152, 255)), (0.2, (143, 245, 224, 255)), (0.08, (240, 255, 250, 255))]
    for f, col in bands:
        d.rectangle((0, h / 2 - f * h, w, h / 2 + f * h), fill=col)
    return img
save(stepped_beam(64, 64), 'Assets/Textures/LaserBeam.png')
save(render(dict(layers=[[(C(0, 0, 0.62), 'iron'), (C(-0.22, -0.22, 0.16), 'steel', ['flat'])]]), 48, outline=3), 'Assets/Textures/Projectile01.png')
save(render(dict(layers=[[(star(4, 0.95, 0.22), 'teal')], [(star(4, 0.62, 0.16, a0=-math.pi / 4), 'glowC')], [(C(0, 0, 0.18), 'white', ['flat'])]]), 128, outline=3), 'Assets/Textures/LaserHitEffect.png')
save(render(dict(layers=[[(star(4, 0.95, 0.25), 'amber')], [(star(4, 0.6, 0.16), 'glowY')], [(C(0, 0, 0.14), 'white', ['flat'])]]), 128, outline=3), 'Assets/Textures/BuffEffect.png')
# slow: ring of frost runes
img = Image.new('RGBA', (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
d.ellipse((14, 14, 242, 242), outline=INK + (255,), width=9); d.ellipse((16, 16, 240, 240), outline=(168, 216, 240, 255), width=4)
for i in range(12):
    a = i * math.pi / 6; x, y = 128 + 112 * math.cos(a), 128 + 112 * math.sin(a)
    for k in range(3):
        t = k * math.pi / 3
        p0 = (x - 11 * math.cos(t), y - 11 * math.sin(t)); p1 = (x + 11 * math.cos(t), y + 11 * math.sin(t))
        d.line([p0, p1], fill=INK + (255,), width=7); d.line([p0, p1], fill=(220, 244, 255, 255), width=3)
save(img, 'Assets/Textures/SlowEffect.png')
# frost witch nova: a ring of ice spikes over a pale frost band (FrostNova grows it to the slow range and fades it)
def frost_nova(px=512):
    shards, tips = [], []
    for i in range(20):
        a = i * math.pi / 10 + (0.08 if i % 2 else 0); r0 = 0.78; r1 = 0.98 if i % 2 == 0 else 0.9; w = 0.045
        ca, sa = math.cos(a), math.sin(a); tx, ty = -sa, ca
        shards.append((P((r0 * ca - w * tx, r0 * sa - w * ty), (r1 * ca, r1 * sa), (r0 * ca + w * tx, r0 * sa + w * ty), ((r0 - 0.03) * ca, (r0 - 0.03) * sa)), 'icedk'))
        tips.append((P(((r0 + 0.02) * ca - w * 0.45 * tx, (r0 + 0.02) * sa - w * 0.45 * ty), ((r1 - 0.04) * ca, (r1 - 0.04) * sa), ((r0 + 0.02) * ca + w * 0.45 * tx, (r0 + 0.02) * sa + w * 0.45 * ty)), 'ice', ['flat']))
        b = a + math.pi / 20; rm = 0.62
        shards.append((P((rm * math.cos(b - 0.05), rm * math.sin(b - 0.05)), (0.74 * math.cos(b), 0.74 * math.sin(b)), (rm * math.cos(b + 0.05), rm * math.sin(b + 0.05))), 'ice'))
    spikes = render(dict(layers=[shards, tips]), px, outline=3)
    band = Image.new('RGBA', (px, px), (0, 0, 0, 0)); d = ImageDraw.Draw(band); h = px / 2
    d.ellipse((h - 0.86 * h, h - 0.86 * h, h + 0.86 * h, h + 0.86 * h), fill=(168, 216, 240, 120))
    d.ellipse((h - 0.7 * h, h - 0.7 * h, h + 0.7 * h, h + 0.7 * h), fill=(214, 236, 248, 46))
    d.ellipse((h - 0.86 * h, h - 0.86 * h, h + 0.86 * h, h + 0.86 * h), outline=INK + (200,), width=max(2, px // 128))
    band.alpha_composite(spikes)
    return band
save(frost_nova(), 'Assets/Textures/Effect/FrostNova.png', 512, [0.5, 0.5])
# attack range: light fill + dashed rim with rune ticks (white so the scene colour tints it)
img = Image.new('RGBA', (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
d.ellipse((6, 6, 506, 506), fill=(255, 255, 255, 40))
for i in range(48):
    a0 = i * 360 / 48
    d.arc((6, 6, 506, 506), a0, a0 + 4.5, fill=(255, 255, 255, 230), width=7)
for i in range(8):
    a = i * math.pi / 4; x, y = 256 + 238 * math.cos(a), 256 + 238 * math.sin(a)
    d.polygon([(x, y - 10), (x + 7, y), (x, y + 10), (x - 7, y)], fill=(255, 255, 255, 255))
save(img, 'Assets/Textures/TowerAttackRange.png')
img = Image.new('RGBA', (47, 29), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
d.polygon([(2, 2), (30, 14), (2, 26), (10, 14)], fill=INK + (255,)); d.polygon([(6, 6), (25, 14), (6, 22), (12, 14)], fill=(216, 204, 176, 255))
d.polygon([(18, 2), (45, 14), (18, 26), (26, 14)], fill=INK + (255,)); d.polygon([(22, 6), (40, 14), (22, 22), (28, 14)], fill=(216, 204, 176, 255))
save(img, 'Assets/Textures/Path.png')

# =================================================================== UI (sizes and 9-slice borders unchanged)
def plate(w, h, fill, rim, border, cut=10, rivets=True, inner=None, seed=1, lip=0):
    """Iron-framed plate with clipped corners. border = frame thickness in px."""
    ss = 3; W, H = w * ss, h * ss; bw = border * ss; k = cut * ss
    def octo(x0, y0, x1, y1, kk): return [(x0 + kk, y0), (x1 - kk, y0), (x1, y0 + kk), (x1, y1 - kk), (x1 - kk, y1), (x0 + kk, y1), (x0, y1 - kk), (x0, y0 + kk)]
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.polygon(octo(0, 0, W - 1, H - 1, k), fill=INK + (255,))
    d.polygon(octo(2 * ss, 2 * ss, W - 1 - 2 * ss, H - 1 - 2 * ss - lip * ss, k), fill=rim)
    d.line([(2 * ss + k, 2 * ss + ss), (W - 2 * ss - k, 2 * ss + ss)], fill=tuple(min(255, int(v * 1.5)) for v in rim[:3]) + (255,), width=2 * ss)
    d.polygon(octo(bw, bw, W - 1 - bw, H - 1 - bw - lip * ss, max(2, k - bw // 2)), fill=INK + (255,))
    d.polygon(octo(bw + 2 * ss, bw + 2 * ss, W - 1 - bw - 2 * ss, H - 1 - bw - 2 * ss - lip * ss, max(2, k - bw // 2)), fill=inner or fill)
    if rivets:
        for x, y in ((bw // 2 + ss, bw // 2 + ss), (W - bw // 2 - ss, bw // 2 + ss), (bw // 2 + ss, H - bw // 2 - ss - lip * ss), (W - bw // 2 - ss, H - bw // 2 - ss - lip * ss)):
            r = max(2, bw // 4); d.ellipse((x - r, y - r, x + r, y + r), fill=(201, 154, 58, 255), outline=INK + (255,), width=ss)
    return img.resize((w, h), Image.LANCZOS)

IRON = (74, 78, 88, 255); GOLDC = (201, 154, 58, 255)
save(plate(96, 96, (38, 34, 36, 255), IRON, 14, cut=12), 'Assets/Textures/UI/HUD/UI_Card.png')
save(plate(96, 96, (52, 110, 62, 255), GOLDC, 12, cut=12, lip=5), 'Assets/Textures/UI/HUD/UI_Button_Green.png')
save(plate(96, 96, (140, 40, 34, 255), IRON, 12, cut=12, lip=5), 'Assets/Textures/UI/HUD/UI_Button_Red.png')
ring = plate(96, 96, (0, 0, 0, 0), GOLDC, 12, cut=12, inner=(0, 0, 0, 0))
save(ring, 'Assets/Textures/UI/HUD/UI_Ring.png')
img = Image.new('RGBA', (64, 28), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
d.rounded_rectangle((0, 0, 63, 27), 6, fill=INK + (255,)); d.rounded_rectangle((3, 3, 60, 24), 4, fill=(30, 26, 28, 255)); d.line((5, 5, 58, 5), fill=(10, 8, 10, 255), width=2)
save(img, 'Assets/Textures/UI/HUD/UI_BarBg.png')
img = Image.new('RGBA', (56, 22), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
d.rounded_rectangle((0, 0, 55, 21), 5, fill=(255, 255, 255, 255)); d.rectangle((3, 13, 52, 18), fill=(200, 200, 200, 255)); d.line((4, 4, 51, 4), fill=(255, 255, 255, 255), width=2)
save(img, 'Assets/Textures/UI/HUD/UI_BarFill.png')
save(plate(320, 112, (34, 30, 32, 255), IRON, 18, cut=14), 'Assets/Textures/UI/UI_Frame_Empty.png')
save(plate(320, 112, (96, 90, 84, 255), GOLDC, 18, cut=14), 'Assets/Textures/UI/UI_Frame_Full.png')
save(plate(181, 180, (30, 26, 28, 255), IRON, 16, cut=18), 'Assets/Textures/UI/UI_TowerBorder.png')
ICON = lambda spr, w, h: render(spr, w, h, outline=5)
HEART = dict(layers=[[(P((0, 0.86), (-0.9, -0.02), (-0.86, -0.56), (-0.44, -0.82), (0, -0.48), (0.44, -0.82), (0.86, -0.56), (0.9, -0.02)), 'red'),
                      ]])
COIN = dict(layers=[[(C(0, 0, 0.88), 'gold')], [(C(0, 0, 0.62), 'amber', ['flat']), (C(0, 0, 0.56), 'gold'), (star(5, 0.36, 0.15), 'amber', ['flat'])]])
FLAG = dict(layers=[[(R(-0.72, -0.9, -0.56, 0.92), 'wood'), (C(-0.64, -0.9, 0.11), 'gold')],
                    [(P((-0.56, -0.82), (0.82, -0.82), (0.82, 0.18), (0.13, -0.06), (-0.56, 0.18)), 'red'), (star(5, 0.22, 0.09, 0.13, -0.36), 'gold', ['flat'])]])
SKULLI = dict(layers=[[(E(0, -0.14, 0.82, 0.74), 'bone'), (R(-0.44, 0.34, 0.44, 0.86), 'bone'),
                       (E(-0.32, -0.1, 0.22, 0.24), 'inkm', ['flat']), (E(0.32, -0.1, 0.22, 0.24), 'inkm', ['flat']),
                       (C(-0.32, -0.08, 0.07), 'eye', ['flat']), (C(0.32, -0.08, 0.07), 'eye', ['flat']),
                       (P((0, 0.12), (-0.1, 0.3), (0.1, 0.3)), 'inkm', ['flat']),
                       (R(-0.18, 0.5, -0.14, 0.86), 'inkm', ['flat']), (R(0.14, 0.5, 0.18, 0.86), 'inkm', ['flat'])]])
SWORDS = dict(layers=[[(P((-0.78, -0.86), (-0.62, -0.9), (0.62, 0.46), (0.5, 0.58)), 'steel'), (mir(P((-0.78, -0.86), (-0.62, -0.9), (0.62, 0.46), (0.5, 0.58))), 'steel')],
                      [(L(0.36, 0.66, 0.68, 0.34, 0.12), 'gold'), (L(-0.36, 0.66, -0.68, 0.34, 0.12), 'gold'),
                       (L(0.62, 0.62, 0.84, 0.84, 0.1), 'wood'), (L(-0.62, 0.62, -0.84, 0.84, 0.1), 'wood')]])
save(ICON(HEART, 148, 155), 'Assets/Textures/UI/UI_PlayerHP.png')
save(ICON(COIN, 148, 156), 'Assets/Textures/UI/UI_Gold.png')
save(ICON(FLAG, 150, 155), 'Assets/Textures/UI/UI_Wave.png')
save(ICON(SKULLI, 148, 156), 'Assets/Textures/UI/UI_Enemy.png')
save(ICON(SWORDS, 192, 192), 'Assets/Textures/UI/UI_StartWave.png')

with open(os.path.join(OUT, 'heroes.json'), 'w') as f:
    json.dump(dict(heroes=HERO_META), f, indent=1)
with open(os.path.join(OUT, 'manifest.json'), 'w') as f:
    json.dump(MANIFEST, f, indent=1)
print(len(MANIFEST), 'textures written to', OUT)
