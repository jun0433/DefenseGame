"""Dark fantasy sprite renderer.

Every sprite is a list of layers; a layer is a list of (shape, material[, flags]).
Shapes live in a -1..1 box (y points down). The renderer draws a thick ink outline
around each layer, fills each shape with its material colour, then adds hard-edged
two-step shading (bottom-right), diagonal hatching in the shadow, a warm rim light
(top-left) and a little surface grain. No soft glows or gradients.
"""
import math, random
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

INK = (14, 11, 16)
MAT = {
    'grass': '#3b4a34', 'dirt': '#5e5246', 'stone': '#77726c', 'slate': '#4e4a4a', 'iron': '#3d424b',
    'wood': '#5f412d', 'red': '#9a2b25', 'teal': '#2f8f7f', 'blue': '#3a66a2', 'gold': '#c99a3a',
    'purple': '#5a3a6a', 'plum': '#3e2438', 'amber': '#c46a28', 'moss': '#56662f', 'bone': '#d8ccb0',
    'ghost': '#aab6bc', 'cloak': '#2c2838', 'fur': '#4c4a52', 'furb': '#6a4a36', 'snout': '#a8766a',
    'slime': '#4f8a52', 'slimeP': '#6a3f86', 'skin_g': '#6f7f3c', 'skin_o': '#8f6c50', 'demon': '#8c2c2a',
    'wingD': '#3a1c24', 'robe': '#3e2a52', 'cloth': '#4c3528', 'steel': '#9aa2ac', 'ice': '#a8d8f0',
    'icedk': '#4f7fae', 'glowY': '#ffcf6a', 'glowC': '#8ff5e0', 'glowP': '#d39cff', 'glowG': '#a6ff7a',
    'eye': '#ff5a3a', 'skin': '#c99a78', 'beard': '#b5652f', 'robeT': '#244a58', 'hair': '#d8e4ea', 'plume': '#b0302a', 'robeW': '#2a2e5c', 'frost': '#d6e6f0', 'hairW': '#c8cfe6', 'skinP': '#dcbcaa', 'eyeY': '#ffd24a', 'inkm': '#0e0b10', 'white': '#f4efe4', 'shadow': '#000000',
}
GLOW = {'glowY', 'glowC', 'glowP', 'glowG', 'eye', 'eyeY', 'ice', 'white'}
RIM = np.array([232, 214, 176], np.float32)

def hexc(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32)

# ---------- shape helpers ----------
def E(cx, cy, rx, ry=None): return ('ellipse', cx, cy, rx, rx if ry is None else ry)
def C(cx, cy, r): return ('ellipse', cx, cy, r, r)
def R(x0, y0, x1, y1): return ('rect', x0, y0, x1, y1)
def P(*pts): return ('poly', list(pts))
def L(x0, y0, x1, y1, w): return ('line', x0, y0, x1, y1, w)
def mir(shape):
    k = shape[0]
    if k == 'poly': return ('poly', [(-x, y) for x, y in shape[1]])
    if k == 'ellipse': return ('ellipse', -shape[1], shape[2], shape[3], shape[4])
    if k == 'rect': return ('rect', -shape[3], shape[2], -shape[1], shape[4])
    if k == 'line': return ('line', -shape[1], shape[2], -shape[3], shape[4], shape[5])
def star(n, r1, r2, cx=0, cy=0, a0=-math.pi / 2):
    return ('poly', [(cx + (r1 if i % 2 == 0 else r2) * math.cos(a0 + i * math.pi / n),
                      cy + (r1 if i % 2 == 0 else r2) * math.sin(a0 + i * math.pi / n)) for i in range(2 * n)])
def octa(r, cx=0, cy=0):
    return ('poly', [(cx + r * math.cos(math.pi / 8 + i * math.pi / 4), cy + r * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)])

def shape_poly(sh, wobble=0.0, seed=0):
    rnd = random.Random(seed); k = sh[0]
    if k == 'ellipse':
        _, cx, cy, rx, ry = sh; n = max(16, int(80 * max(rx, ry)))
        return [(cx + rx * math.cos(2 * math.pi * i / n) * (1 + wobble * (rnd.random() - .5) * 2),
                 cy + ry * math.sin(2 * math.pi * i / n) * (1 + wobble * (rnd.random() - .5) * 2)) for i in range(n)]
    if k == 'rect':
        _, x0, y0, x1, y1 = sh; pts = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    elif k == 'poly':
        pts = list(sh[1])
    elif k == 'line':
        _, x0, y0, x1, y1, w = sh; dx, dy = x1 - x0, y1 - y0; Ln = math.hypot(dx, dy) or 1
        nx, ny = -dy / Ln * w / 2, dx / Ln * w / 2
        pts = [(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)]
    return [(x + wobble * .5 * (rnd.random() - .5), y + wobble * .5 * (rnd.random() - .5)) for x, y in pts]

def noise(h, w, scale, seed, wrap=False):
    r = np.random.RandomState(seed)
    gh, gw = max(2, int(round(h / scale))), max(2, int(round(w / scale)))
    a = r.rand(gh, gw).astype(np.float32)
    if wrap:
        big = np.tile(a, (3, 3))
        im = Image.fromarray((big * 255).astype(np.uint8)).resize((w * 3, h * 3), Image.BICUBIC)
        return np.asarray(im, np.float32)[h:2 * h, w:2 * w] / 255.0
    im = Image.fromarray((a * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255.0

def over(rgb, A, src, a):
    a = np.clip(a, 0, 1); sa = a[..., None]
    return src * sa + rgb * (1 - sa), a + A * (1 - a)

def to_img(rgb, A):
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(A, 0, 1) * 255]).astype(np.uint8), 'RGBA')

# ---------- renderer ----------
def render(spr, W, H=None, ss=3, seed=1, outline=None):
    """spr: dict(layers=[...], shadow=(cx,cy,rx,ry) optional). Box -1..1 maps to W x H pixels."""
    H = H or W; Bw, Bh = W * ss, H * ss
    rgb = np.zeros((Bh, Bw, 3), np.float32); A = np.zeros((Bh, Bw), np.float32)
    lw = (outline if outline is not None else max(2.0, min(W, H) / 44.0)) * ss
    yy, xx = np.mgrid[0:Bh, 0:Bw]
    hatch = (((xx + yy) % int(4.5 * ss)) < 1.3 * ss).astype(np.float32)
    grain = noise(Bh, Bw, 2.2 * ss, seed + 3)
    def to_px(p): return ((p[0] + 1) / 2 * Bw, (p[1] + 1) / 2 * Bh)
    if spr.get('shadow'):
        cx, cy, rx, ry = spr['shadow']
        m = Image.new('L', (Bw, Bh), 0)
        ImageDraw.Draw(m).ellipse([to_px((cx - rx, cy - ry)), to_px((cx + rx, cy + ry))], fill=255)
        rgb, A = over(rgb, A, np.zeros((Bh, Bw, 3)), np.asarray(m, np.float32) / 255 * 0.45)
    for li, layer in enumerate(spr['layers']):
        masks = []
        for si, item in enumerate(layer):
            sh, mat = item[0], item[1]; fl = set(item[2]) if len(item) > 2 else set()
            m = Image.new('L', (Bw, Bh), 0)
            ImageDraw.Draw(m).polygon([to_px(p) for p in shape_poly(sh, 0.01, seed * 97 + li * 13 + si)], fill=255)
            masks.append((np.asarray(m) > 127, mat, fl))
        cuts = [m for m, mat, fl in masks if mat == 'cut']      # 'cut' shapes bite a piece out of their layer
        if cuts:
            bite = np.logical_or.reduce(cuts)
            masks = [(m & ~bite, mat, fl) for m, mat, fl in masks if mat != 'cut']
        sil = np.zeros((Bh, Bw), bool)
        for m, mat, fl in masks:
            if 'noline' not in fl: sil |= m
        if sil.any():
            d = ndi.distance_transform_edt(~sil)
            ol = np.clip(lw + 0.5 - d, 0, 1)
            rgb, A = over(rgb, A, np.zeros((Bh, Bw, 3)) + np.array(INK, np.float32), ol)
        for m, mat, fl in masks:
            if not m.any(): continue
            col = hexc(MAT[mat]); c = np.broadcast_to(col, (Bh, Bw, 3)).copy()
            if 'flat' not in fl and mat not in GLOW:
                ext = max(m.any(0).sum(), m.any(1).sum())
                off = max(2, int(ext * 0.09))
                s1 = np.roll(np.roll(m, -off, 0), -off, 1); s2 = np.roll(np.roll(m, -2 * off, 0), -2 * off, 1)
                d1 = m & ~s1; d2 = m & ~s2 & ~d1
                c[d2] *= 0.74; c[d1] *= 0.52
                dd = d1 | d2; c[dd] *= (1 - 0.32 * hatch[dd])[:, None]
                ro = max(1, off // 2)
                rim = m & ~np.roll(np.roll(m, ro, 0), ro, 1)
                c[rim] = c[rim] * 0.45 + RIM * 0.55
                c *= (0.9 + 0.2 * grain)[..., None]
            elif mat in GLOW and 'flat' not in fl:
                d_in = ndi.distance_transform_edt(m)
                core = d_in > max(2, d_in.max() * 0.45)
                c[core] = c[core] * 0.4 + 255 * 0.6
            rgb, A = over(rgb, A, c, m.astype(np.float32))
    img = to_img(rgb, A)
    return img.resize((W, H), Image.LANCZOS)
