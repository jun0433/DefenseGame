"""The goal castle: five standing damage stages, the ruin, the fragments it falls apart into, and dust / chips / flames.

Same inked look as ../DarkFantasy (its renderer draws everything here). Box -1..1 maps to one GATE_PX square, y points down."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from scipy.spatial import cKDTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'DarkFantasy'))
from df_engine import E, C, R, P, L, render, noise, hexc, to_img, INK      # noqa: E402

GATE_PX = 352              # 256 px = 1 unit, so the picture is 1.375 units square
PPU = 256
STANDING = 5               # stages 0..4 stand, stage 5 is the ruin
OUTLINE = 6

def crack(*pts, w=0.026):
    """A jagged ink crack that gets thinner toward its end."""
    out = []; n = len(pts) - 1
    for i in range(n):
        out.append((L(*pts[i], *pts[i + 1], w * (1 - 0.6 * i / n)), 'inkm', ['flat', 'noline']))
    return out

def cut(*pts): return (P(*pts), 'cut')

def bricks(x0, x1, y0, y1, seed, n):
    """A few loose brick marks, not a full grid."""
    rnd = np.random.RandomState(seed); out = []
    for _ in range(n):
        x = x0 + (x1 - x0 - 0.13) * rnd.rand(); y = y0 + round((y1 - y0) / 0.11 * rnd.rand()) * 0.11
        out.append((R(x, y, x + 0.13, y + 0.018), 'slate', ['flat', 'noline']))
        out.append((R(x + 0.06, y, x + 0.076, y + 0.055), 'slate', ['flat', 'noline']))
    return out

def rock(x, y, r, seed, mat='stone'):
    rnd = np.random.RandomState(seed); y = min(y, 0.955 - 0.83 * r)      # never touches the picture's lower edge
    return (P(*[(x + r * (0.75 + 0.4 * rnd.rand()) * math.cos(a), y + r * 0.72 * (0.75 + 0.4 * rnd.rand()) * math.sin(a))
                for a in np.linspace(0, 2 * math.pi, 7)[:-1] + 0.3]), mat)

def tower(side, s):
    """side -1 left / +1 right. The right tower breaks first, the left one later."""
    broken = max(0, s - 1) if side > 0 else max(0, s - 2)       # 0 whole, 1 roof gone, 2.. top gone
    x0, x1 = (0.40, 0.80) if side > 0 else (-0.80, -0.40)
    cx = (x0 + x1) / 2; out = []
    if broken == 0:
        roof = [(P((x0 - 0.06, -0.40), (cx, -0.86), (x1 + 0.06, -0.40)), 'red'),
                (P((cx, -0.86), (x1 + 0.06, -0.40), (cx + 0.05, -0.40)), 'wingD', ['flat', 'noline'])]
        if s >= 1 and side > 0: roof += [cut((cx + 0.02, -0.72), (cx + 0.09, -0.62), (cx + 0.03, -0.56), (cx + 0.12, -0.50), (x1 + 0.2, -0.56), (cx + 0.1, -0.9))]
        if s >= 2: roof += [cut((cx - 0.02, -0.70), (cx - 0.08, -0.60), (cx - 0.03, -0.55), (cx - 0.12, -0.50), (x0 - 0.2, -0.56), (cx - 0.12, -0.9))]
        out.append(roof)
    body = [(R(x0, -0.36, x1, 0.90), 'stone'), (R(x0 - 0.04, -0.42, x1 + 0.04, -0.28), 'stone'),
            (R(x0 - 0.04, -0.30, x1 + 0.04, -0.27), 'slate', ['flat', 'noline']),
            (R(cx - 0.045, -0.12, cx + 0.045, 0.10), 'inkm', ['flat']), *bricks(x0 + 0.03, x1, 0.16, 0.8, 5 + side, 5),
            (R(x0, 0.80, x1, 0.90), 'slate')]
    if broken == 1:
        body.append(cut((x0 - 0.2, -0.34), (x0 + 0.06, -0.30), (x0 + 0.14, -0.20), (cx, -0.26), (cx + 0.06, -0.12),
                        (x1 - 0.08, -0.18), (x1 + 0.2, -0.06), (x1 + 0.2, -0.6), (x0 - 0.2, -0.6)))
    if broken == 2:
        a, b = (x0, x1) if side > 0 else (x1, x0); d = 1 if side > 0 else -1       # leans down to the outside
        body.append(cut((a - 0.2 * d, -0.10), (a + 0.05 * d, -0.06), (a + 0.12 * d, 0.08), (a + 0.2 * d, 0.04), (a + 0.27 * d, 0.22),
                        (b - 0.05 * d, 0.20), (b + 0.2 * d, 0.36), (b + 0.2 * d, -0.6), (a - 0.2 * d, -0.6)))
    if broken >= 3:
        body.append(cut((x0 - 0.2, 0.12), (x0 + 0.08, 0.18), (x0 + 0.16, 0.34), (cx + 0.04, 0.30), (x1 - 0.08, 0.50), (x1 + 0.2, 0.56), (x1 + 0.2, -0.6), (x0 - 0.2, -0.6)))
    if side > 0:
        if s >= 1: body += crack((x0 + 0.02, 0.18), (x0 + 0.12, 0.28), (x0 + 0.09, 0.38), (x0 + 0.2, 0.5))
        if s >= 2: body += crack((x1, 0.36), (x1 - 0.1, 0.46), (x1 - 0.06, 0.56), (x1 - 0.18, 0.72), w=0.034)
    else:
        if s >= 1: body += crack((x1, -0.02), (x1 - 0.09, 0.06), (x1 - 0.05, 0.14), w=0.022)
        if s >= 2: body += crack((x0, 0.24), (x0 + 0.12, 0.34), (x0 + 0.08, 0.46), (x0 + 0.22, 0.60), w=0.034)
        if s >= 3: body += crack((x1, 0.3), (x1 - 0.12, 0.44), (x1 - 0.04, 0.6), (x1 - 0.16, 0.78), w=0.036)
    out.append(body)
    return out

def keep(s):
    """The keep behind the wall with the flag: the flag is torn, then the keep loses its top."""
    if s >= 4: return []
    flag = {0: [(P((0.02, -0.95), (0.30, -0.87), (0.02, -0.77)), 'gold')],
            1: [(P((0.02, -0.95), (0.30, -0.87), (0.02, -0.77)), 'gold')],
            2: [(P((0.02, -0.95), (0.22, -0.90), (0.13, -0.86), (0.19, -0.82), (0.02, -0.77)), 'gold')]}.get(s, [])
    body = [(R(-0.27, -0.56, 0.27, 0.30), 'stone')] + [(R(x, -0.66, x + 0.13, -0.5), 'stone') for x in (-0.31, -0.065, 0.18)] + \
           [(R(-0.045, -0.42, 0.045, -0.24), 'glowY' if s < 2 else 'inkm', ['flat'])]
    if s >= 2: body.append(cut((0.1, -0.8), (0.12, -0.52), (0.2, -0.46), (0.24, -0.38), (0.5, -0.34), (0.5, -0.8)))
    if s >= 3: body.append(cut((-0.5, -0.36), (-0.2, -0.42), (-0.1, -0.3), (0.02, -0.36), (0.1, -0.2), (0.5, -0.16), (0.5, -0.9), (-0.5, -0.9)))
    pole = [(R(-0.015, -0.95, 0.02, -0.56), 'wood')] if s < 3 else []
    return [pole + flag, body] if pole else [body]

def wall(s):
    merlons = [-0.44, -0.20, 0.06, 0.30]
    gone = {0: [], 1: [0.06], 2: [0.06, 0.30], 3: [0.06, 0.30, -0.44], 4: merlons}[s]
    w = [(R(-0.46, -0.04, 0.46, 0.90), 'stone')] + [(R(x, -0.17, x + 0.15, 0.02), 'stone') for x in merlons if x not in gone] + \
        [(R(-0.46, 0.06, 0.46, 0.09), 'slate', ['flat', 'noline'])]
    if s == 1: w.append((P((0.06, 0.0), (0.06, -0.08), (0.12, -0.05), (0.15, -0.1), (0.21, 0.0)), 'stone'))
    if s == 2: w.append(cut((0.04, -0.2), (0.08, 0.02), (0.18, 0.05), (0.24, 0.0), (0.34, 0.08), (0.6, 0.02), (0.6, -0.2)))
    if s >= 3: w.append(cut((0.0, -0.2), (0.06, 0.02), (0.14, 0.12), (0.22, 0.08), (0.30, 0.24), (0.38, 0.22), (0.6, 0.34), (0.6, -0.2)))
    if s >= 4: w.append(cut((-0.6, -0.2), (-0.6, 0.02), (-0.36, 0.08), (-0.28, 0.0), (-0.16, 0.14), (0.0, 0.08), (0.1, 0.2), (0.1, -0.3)))
    if s >= 1: w += crack((0.2, -0.02), (0.28, 0.1), (0.24, 0.2), (0.36, 0.34))
    if s >= 2: w += crack((-0.44, 0.1), (-0.36, 0.22), (-0.42, 0.34), (-0.34, 0.5), w=0.032)
    if s >= 3: w += crack((-0.2, 0.06), (-0.12, 0.14), (-0.16, 0.24), w=0.034)
    return w

def door(s):
    """Arched wooden door: whole, split, holed, one leaf hanging, last planks."""
    frame = [(E(0, 0.36, 0.33, 0.25), 'slate'), (R(-0.33, 0.36, 0.33, 0.90), 'slate')]
    dark = [(E(0, 0.37, 0.27, 0.2), 'inkm', ['flat']), (R(-0.27, 0.37, 0.27, 0.90), 'inkm', ['flat'])]
    wood = [(E(0, 0.37, 0.27, 0.2), 'wood'), (R(-0.27, 0.37, 0.27, 0.90), 'wood')]
    wood += [(R(x, 0.2, x + 0.012, 0.9), 'inkm', ['flat', 'noline']) for x in (-0.18, -0.095, 0.085, 0.17)]
    wood += [(R(-0.27, 0.45, 0.27, 0.50), 'iron', ['flat']), (R(-0.27, 0.70, 0.27, 0.75), 'iron', ['flat']),
             (R(-0.011, 0.17, 0.011, 0.90), 'inkm', ['flat', 'noline'])]
    if s < 3: wood += [(C(-0.055, 0.60, 0.028), 'gold', ['flat']), (C(0.055, 0.60, 0.028), 'gold', ['flat'])]
    if s == 1: wood += crack((0.24, 0.40), (0.14, 0.52), (0.18, 0.60), (0.08, 0.72), w=0.03)
    if s == 2:
        wood += crack((-0.25, 0.42), (-0.14, 0.54), (-0.18, 0.64), (-0.06, 0.80), w=0.03)
        wood.append(cut((0.07, 0.50), (0.12, 0.56), (0.20, 0.52), (0.19, 0.62), (0.25, 0.68), (0.15, 0.69), (0.10, 0.74), (0.09, 0.63)))
    if s == 3:
        wood.append(cut((0.02, 0.1), (0.05, 0.34), (0.10, 0.30), (0.11, 0.46), (0.17, 0.42), (0.19, 0.58), (0.25, 0.54), (0.4, 0.66), (0.4, 0.1)))
        wood.append(cut((-0.22, 0.54), (-0.14, 0.58), (-0.08, 0.53), (-0.10, 0.66), (-0.18, 0.68)))
    if s >= 4:
        wood.append(cut((-0.4, 0.1), (-0.4, 0.50), (-0.24, 0.40), (-0.21, 0.58), (-0.15, 0.52), (-0.12, 0.74), (-0.06, 0.68), (-0.02, 0.84),
                        (0.06, 0.78), (0.10, 0.86), (0.16, 0.72), (0.21, 0.80), (0.24, 0.62), (0.4, 0.70), (0.4, 0.1)))
    if s >= 3: frame.append(cut((0.12, 0.05), (0.14, 0.2), (0.22, 0.18), (0.24, 0.3), (0.4, 0.32), (0.4, 0.05)))
    return [frame, dark, wood]

def torches(s):
    out = []
    for x, on in ((-0.375, s < 4), (0.375, s < 2)):
        if s >= 3 and x > 0: continue
        if s >= 4: continue
        out += [(R(x - 0.028, 0.36, x + 0.028, 0.58), 'iron')]
        if on: out += [(P((x - 0.05, 0.36), (x - 0.03, 0.25), (x + 0.005, 0.17), (x + 0.05, 0.36)), 'amber'),
                       (P((x - 0.02, 0.36), (x, 0.27), (x + 0.02, 0.36)), 'glowY', ['flat', 'noline'])]
    return out

RUBBLE = [  # (stage it appears at, x, y, radius)
    (1, 0.52, 0.93, 0.06), (1, 0.64, 0.95, 0.04), (2, 0.72, 0.91, 0.09), (2, 0.40, 0.95, 0.05), (2, -0.46, 0.95, 0.05),
    (3, 0.56, 0.90, 0.11), (3, 0.24, 0.94, 0.06), (3, -0.60, 0.94, 0.07), (4, -0.72, 0.90, 0.10), (4, -0.44, 0.91, 0.10),
    (4, 0.38, 0.88, 0.11), (4, 0.02, 0.95, 0.06)]

def standing(s):
    layers = keep(s) + tower(-1, s) + tower(1, s) + [wall(s)] + door(s)
    t = torches(s)
    if t: layers.append(t)
    rub = [rock(x, y, r, i, 'stone' if i % 3 else 'slate') for i, (at, x, y, r) in enumerate(RUBBLE) if s >= at]
    if rub: layers.append(rub)
    return dict(layers=layers, shadow=(0, 0.90, 0.88, 0.09))

def ruin():
    """Stage 5: two stumps, a heap of stone, snapped door planks and the fallen flag."""
    stumps = [(R(-0.80, 0.30, -0.42, 0.90), 'stone'), (R(0.42, 0.40, 0.80, 0.90), 'stone'), *bricks(-0.78, -0.42, 0.55, 0.85, 3, 3),
              cut((-1, 0.60), (-0.74, 0.50), (-0.66, 0.38), (-0.58, 0.52), (-0.50, 0.50), (-0.44, 0.66), (-0.3, 0.70), (-0.3, 0.1), (-1, 0.1)),
              cut((1, 0.74), (0.74, 0.66), (0.66, 0.70), (0.58, 0.54), (0.50, 0.60), (0.3, 0.72), (0.3, 0.1), (1, 0.1)),
              *crack((-0.66, 0.42), (-0.6, 0.58), (-0.68, 0.7), (-0.6, 0.84), w=0.034)]
    heap = [(P((-0.62, 0.92), (-0.44, 0.74), (-0.2, 0.66), (0.02, 0.60), (0.26, 0.68), (0.46, 0.78), (0.64, 0.92)), 'slate')]
    planks = [(P((-0.30, 0.78), (-0.16, 0.36), (-0.10, 0.42), (-0.07, 0.34), (-0.04, 0.42), (-0.18, 0.82)), 'wood'),
              (P((0.10, 0.80), (0.30, 0.50), (0.34, 0.56), (0.39, 0.52), (0.22, 0.84)), 'wood'), (L(-0.25, 0.66, -0.11, 0.70, 0.04), 'iron', ['flat'])]
    flag = [(L(0.02, 0.78, 0.13, 0.30, 0.035), 'wood'), (P((0.13, 0.31), (0.34, 0.40), (0.25, 0.42), (0.28, 0.49), (0.09, 0.46)), 'gold')]
    rnd = np.random.RandomState(4)
    mid = [rock(x, y, r, 40 + i, 'stone' if i % 3 else 'slate') for i, (x, y, r) in enumerate(
        ((-0.34, 0.76, 0.12), (-0.08, 0.70, 0.13), (0.18, 0.74, 0.12), (0.42, 0.80, 0.12), (-0.52, 0.84, 0.10)))]
    front = [rock(x, y, r, 60 + i, 'stone' if i % 4 else 'slate') for i, (x, y, r) in enumerate(
        ((-0.70, 0.92, 0.09), (-0.42, 0.90, 0.13), (-0.16, 0.88, 0.14), (0.10, 0.89, 0.12), (0.32, 0.90, 0.13), (0.56, 0.91, 0.11), (0.74, 0.93, 0.07)))]
    roof = [(P((-0.56, 0.86), (-0.40, 0.62), (-0.30, 0.80), (-0.38, 0.78), (-0.42, 0.86)), 'red')]
    return dict(layers=[stumps, heap, planks, flag, mid, roof, front], shadow=(0, 0.90, 0.90, 0.09))

def gate(s):
    return render(ruin() if s >= STANDING else standing(s), GATE_PX, outline=OUTLINE, seed=7)

def fragments(img, n=11, seed=12):
    """Break the last standing stage into jagged chunks. Returns [(crop, centre x px, centre y px)], lowest chunk first."""
    a = np.asarray(img).copy(); H, W = a.shape[:2]
    solid = a[..., 3] > 200
    ys, xx = np.nonzero(solid); rnd = np.random.RandomState(seed)
    pts = np.stack([xx, ys], 1)[rnd.choice(len(xx), 400)].astype(np.float32)
    seeds = [pts[0]]                                     # farthest point sampling = evenly sized chunks
    while len(seeds) < n:
        d = np.min([np.hypot(*(pts - q).T) for q in seeds], 0); seeds.append(pts[int(d.argmax())])
    yy, xg = np.mgrid[0:H, 0:W].astype(np.float32)
    jx = (noise(H, W, 14, 1) - 0.5) * 26; jy = (noise(H, W, 14, 2) - 0.5) * 26
    idx = cKDTree(np.array(seeds)).query(np.dstack([xg + jx, yy + jy]).reshape(-1, 2))[1].reshape(H, W)
    out = []
    for k in range(n):
        m = (idx == k) & solid
        lab, cnt = ndi.label(m)                          # keep only the biggest connected part
        if cnt == 0: continue
        m = lab == 1 + int(np.argmax(ndi.sum(m, lab, range(1, cnt + 1))))
        if m.sum() < 500: continue
        edge = m & ~ndi.binary_erosion(m, iterations=3)  # ink the broken edge
        c = a.copy(); c[edge, :3] = INK; c[..., 3] = np.where(m, 255, 0)
        yk, xk = np.nonzero(m); x0, x1, y0, y1 = xk.min() - 1, xk.max() + 2, yk.min() - 1, yk.max() + 2
        x0, y0 = max(0, x0), max(0, y0)
        out.append((Image.fromarray(c[y0:y1, x0:x1]), (x0 + min(x1, W)) / 2, (y0 + min(y1, H)) / 2))
    return sorted(out, key=lambda f: -f[2])

# ================================================================ effects
def dust(S=96):
    """Cartoon dust ball in three hard tones, inked like everything else. Tinted at runtime (dust / dark smoke)."""
    blobs = [(0.34, 0.60, 0.22), (0.60, 0.64, 0.24), (0.46, 0.40, 0.24), (0.70, 0.44, 0.17), (0.26, 0.42, 0.15)]
    yy, xx = np.mgrid[0:S * 3, 0:S * 3] / (S * 3.0)
    m = np.zeros(xx.shape, bool); hi = m.copy(); lo = m.copy()
    for x, y, r in blobs:
        d = np.hypot(xx - x, yy - y); m |= d < r
    for x, y, r in blobs:
        hi |= np.hypot(xx - x + r * 0.25, yy - y + r * 0.3) < r * 0.55
    lo = m & ~ndi.shift(m.astype(np.uint8), (-S * 0.2, -S * 0.15), order=0).astype(bool)
    col = np.zeros(xx.shape + (3,), np.float32) + hexc('#b9ab94'); col[hi & m] = hexc('#ded2ba'); col[lo] = hexc('#8a7c69')
    edge = ndi.binary_dilation(m, iterations=6) & ~m; col[edge] = hexc('#3a322c')
    return to_img(col, (m | edge).astype(np.float32)).resize((S, S), Image.LANCZOS)

def chip(seed, S=40, wood=False):
    d = [[(P((-0.8, 0.1), (0.5, -0.5), (0.8, -0.2), (0.4, -0.1), (-0.6, 0.5)), 'wood')]] if wood else [[(P(*[(0.8 * q * math.cos(a), 0.8 * q * math.sin(a)) for a, q in zip(np.linspace(0, 2 * math.pi, 7)[:-1], 0.6 + 0.4 * np.random.RandomState(seed).rand(6))]), 'stone')]]
    return render(dict(layers=d), S, outline=3, seed=seed)

def flame(i, S=64):
    """Three hand-placed flame shapes, shown one after another."""
    lean = (-0.12, 0.10, 0.0)[i]; h = (0.0, -0.1, 0.12)[i]
    d = [[(P((-0.55, 0.85), (-0.62, 0.3), (-0.36, -0.1 + h), (-0.24, 0.12), (lean, -0.82 + h), (0.24, 0.0), (0.42, -0.26 - h), (0.6, 0.35), (0.5, 0.85)), 'amber', ['flat']),
          (P((-0.32, 0.85), (-0.34, 0.45), (lean, -0.12 + h), (0.3, 0.42), (0.28, 0.85)), 'glowY', ['flat', 'noline'])]]
    return render(dict(layers=d), S, outline=3, seed=3)

def goal_ground():
    """Plain cobbles under the castle: covers the old gate painted on the goal tile. Same stones as the road tiles."""
    T = 128; rnd = np.random.RandomState(7); pts = rnd.rand(26, 2) * T
    allp = np.concatenate([pts + [dx * T, dy * T] for dx in (-1, 0, 1) for dy in (-1, 0, 1)])
    yy, xx = np.mgrid[0:T, 0:T]
    d, idx = cKDTree(allp).query(np.dstack([xx, yy]).reshape(-1, 2), k=2)
    d1, d2 = d[:, 0].reshape(T, T), d[:, 1].reshape(T, T); ci = (idx[:, 0] % 26).reshape(T, T); cen = pts[ci]
    shade = 0.78 + 0.4 * np.random.RandomState(3).rand(26)
    st = hexc('#6a6058') * shade[ci][..., None] * (0.88 + 0.24 * noise(T, T, 3, 5, wrap=True))[..., None]
    dx = ((cen[..., 0] - xx + T / 2) % T) - T / 2; dy = ((cen[..., 1] - yy + T / 2) % T) - T / 2
    st *= (1 + 0.2 * np.clip((dx + dy) / 22, -1, 1))[..., None]
    gap = d2 - d1; st[gap < 4.5] = hexc('#1e1a17'); st[(gap >= 4.5) & (gap < 6.5)] *= 0.7
    return to_img(st, np.ones((T, T)))
