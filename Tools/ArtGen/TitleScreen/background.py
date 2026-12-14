"""Title screen backdrop, split into parallax layers (1920x1080 reference):
sky (opaque, moon + stars), far mountains, mid ruins with the stone arch, front ledge the heroes stand on,
plus small animated parts: portal swirl, tileable fog, ember spark, jackpot rays behind the logo."""
import math
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from title_style import *

W, H = 1920, 1080
PAD = 96                          # parallax layers are wider than the screen by 2*PAD

def ridge(width, base, amp, seed, octaves=((0.004, 1.0), (0.013, 0.45), (0.05, 0.16)), jag=0.0):
    """Skyline: base - amp * (sum of sines, roughly -1..1) - jag * sharp peaks (0..1)."""
    rnd = np.random.RandomState(seed); x = np.arange(width, dtype=np.float64)
    y = np.zeros(width); tot = 0
    for f, a in octaves:
        y += a * np.sin(x * f * 2 * math.pi * 0.25 + rnd.rand() * 6.28); tot += a
    y /= tot
    if jag:
        period = 260 + 0 * x; ph = rnd.rand()
        saw = 1 - np.abs(((x / period + ph) % 1.0) - 0.5) * 2          # 0..1 triangle peaks
        y = y * amp + jag * saw ** 2
        return base - y
    return base - amp * y

def fill_below(width, height, top):
    yy = np.arange(height)[:, None]
    return yy >= top[None, :]

def inked(mask, base, light, dark, lw=4, seed=1, bands=(0.3, 0.7), rim_side=1, **kw):
    """Shade a silhouette with outline, return (rgb, A). rim_side 1 = light from the left (moon)."""
    Hh, Ww = mask.shape
    rgb = np.zeros((Hh, Ww, 3), np.float32); A = np.zeros((Hh, Ww), np.float32)
    rgb, A = over(rgb, A, np.zeros((Hh, Ww, 3)) + INK, outline_alpha(mask, lw))
    c = shade(mask, base, light, dark, seed=seed, bands=bands, **kw)
    return over(rgb, A, c, mask.astype(np.float32))

# ------------------------------------------------------------------ sky
def sky():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    t = yy / H
    cols = [hexc(c) for c in ('#120c1e', '#1c1230', '#2a1840', '#3e1d44', '#5a2440', '#7a3438')]
    # banded (posterised) dusk, edges broken by a hatch dither instead of a smooth gradient
    hatch = (((xx + yy) % 6) < 2).astype(np.float32)
    k = np.clip(t * 1.25, 0, 0.999) * (len(cols) - 1)
    band = np.floor(k + 0.12 * hatch * ((k % 1) > 0.75)).astype(int).clip(0, len(cols) - 1)
    rgb = np.stack(cols)[band]
    rgb *= (0.94 + 0.12 * grain(H, W, 3.0, 21))[..., None]
    # stars
    rnd = np.random.RandomState(4)
    for _ in range(140):
        x, y = rnd.randint(0, W), int(rnd.rand() ** 1.6 * H * 0.55)
        r = 1 if rnd.rand() < 0.8 else 2
        rgb[max(0, y - r):y + r, max(0, x - r):x + r] = hexc('#e8dcc0') * (0.6 + 0.4 * rnd.rand())
    # moon (upper left), inked
    cx, cy, R = 380, 250, 150
    m = ellipse_mask(W, H, cx, cy, R, R)
    halo = ellipse_mask(W, H, cx, cy, R * 1.5, R * 1.5) & ~m
    halo2 = ellipse_mask(W, H, cx, cy, R * 2.1, R * 2.1) & ~m & ~halo
    rgb[halo2] = rgb[halo2] * 0.85 + hexc('#6a4a6a') * 0.15
    rgb[halo] = rgb[halo] * 0.75 + hexc('#8a6a7a') * 0.25
    A = np.ones((H, W), np.float32)
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(m, 4) * 0.8)
    mc = shade(m, '#e9dcbc', '#f6ecd2', '#b8a88c', seed=5, bands=(0.0, 1.0), bevel=18)
    # craters
    for (dx, dy, r) in ((-40, -30, 28), (50, 20, 36), (-10, 60, 20), (30, -70, 16), (-70, 40, 14)):
        cm = ellipse_mask(W, H, cx + dx, cy + dy, r, r * 0.85) & m
        mc[cm] *= 0.82
        rim = cm & ~np.roll(np.roll(cm, -3, 0), -3, 1); mc[rim] *= 0.75
    rgb, A = over(rgb, A, mc, m.astype(np.float32))
    # thin cloud streaks crossing the moon (hard edged)
    cl = np.zeros((H, W), bool)
    for (y0, x0, x1, th) in ((300, 120, 760, 10), (322, 260, 980, 7), (200, 520, 1100, 6), (420, 1200, 1900, 9), (440, 1350, 1800, 5)):
        xs = np.arange(x0, x1); ys = y0 + 4 * np.sin(xs * 0.01)
        for x, y in zip(xs, ys):
            taper = min(1, (x - x0) / 80, (x1 - x) / 80)
            cl[int(y - th * taper / 2):int(y + th * taper / 2) + 1, x] = True
    rgb[cl] = rgb[cl] * 0.35 + hexc('#4a2a48') * 0.65
    return to_img(rgb, A).convert('RGB')

# ------------------------------------------------------------------ layers
def far_layer():
    Ww, Hh = W + 2 * PAD, 560
    top = ridge(Ww, 300, 140, 2, jag=60)
    m = fill_below(Ww, Hh, top)
    rgb, A = inked(m, '#2c2140', '#3e2e56', '#211830', lw=3, seed=7, bands=(0.12, 0.5), bevel=10)
    # distant tower on a peak (right)
    i = int(Ww * 0.72); base = int(top[i - 40:i + 40].max()) + 30
    tw = poly_mask(Ww, Hh, [(i - 26, base), (i - 20, base - 170), (i - 34, base - 180), (i, base - 250), (i + 34, base - 180), (i + 20, base - 170), (i + 26, base)])
    r2, a2 = inked(tw, '#251b36', '#342850', '#1a1226', lw=3, seed=8)
    rgb, A = over(rgb, A, r2, a2)
    win = ellipse_mask(Ww, Hh, i, base - 140, 5, 9)
    rgb, A = over(rgb, A, np.zeros((Hh, Ww, 3)) + hexc('#ffb54a'), win.astype(np.float32))
    return to_img(rgb, A)

def dead_tree(Ww, Hh, x, ybase, h, seed, flip=1):
    rnd = np.random.RandomState(seed); m = Image.new('L', (Ww, Hh), 0); d = ImageDraw.Draw(m)
    def branch(x0, y0, ang, length, w, depth):
        x1 = x0 + math.cos(ang) * length; y1 = y0 - math.sin(ang) * length
        d.line([(x0, y0), (x1, y1)], fill=255, width=max(2, int(w)))
        d.ellipse([x1 - w / 2, y1 - w / 2, x1 + w / 2, y1 + w / 2], fill=255)
        if depth > 0:
            for da in (-0.5 - rnd.rand() * 0.3, 0.35 + rnd.rand() * 0.3):
                branch(x1, y1, ang + da * flip, length * (0.6 + rnd.rand() * 0.15), w * 0.62, depth - 1)
    d.polygon([(x - h * 0.06, ybase), (x + h * 0.06, ybase), (x + h * 0.02, ybase - h * 0.4), (x - h * 0.02, ybase - h * 0.4)], fill=255)
    branch(x, ybase - h * 0.38, math.pi / 2 + 0.15 * flip, h * 0.32, h * 0.04, 4)
    return np.asarray(m) > 127

def mid_layer():
    Ww, Hh = W + 2 * PAD, 760
    top = ridge(Ww, 520, 60, 9, octaves=((0.003, 1.0), (0.02, 0.3)))
    m = fill_below(Ww, Hh, top)
    rgb, A = inked(m, '#2a1e30', '#3a2a40', '#1c1420', lw=4, seed=11, bands=(0.1, 0.45), bevel=8)
    # ruined walls left and right
    for (x0, x1, h, seed) in ((60, 520, 260, 1), (Ww - 560, Ww - 80, 230, 2)):
        rnd = np.random.RandomState(seed); pts = [(x0, Hh)]
        x = x0
        while x < x1:
            step = rnd.randint(30, 70); hh = h * (0.55 + 0.45 * rnd.rand()) * (1 - abs((x - (x0 + x1) / 2) / (x1 - x0)) * 0.7)
            pts += [(x, Hh - 240 - hh), (x + step, Hh - 240 - hh)]; x += step
        pts += [(x1, Hh)]
        wm = poly_mask(Ww, Hh, pts)
        r2, a2 = inked(wm, '#3a3240', '#4e4654', '#26202c', lw=4, seed=12 + seed, bands=(0.15, 0.6), bevel=6)
        # brick courses
        yy = np.arange(Hh)[:, None] + np.zeros((1, Ww))
        xx = np.arange(Ww)[None, :] + np.zeros((Hh, 1))
        course = (yy % 34 < 3) | (((xx + (yy // 34 % 2) * 30) % 60) < 3)
        r2[wm & course] *= 0.55
        rgb, A = over(rgb, A, r2, a2)
    # the stone arch in the middle where the void opens
    cx, base = Ww // 2, Hh - 150
    outer = poly_mask(Ww, Hh, [(cx - 250, base)] + [(cx + 250 * math.cos(math.pi - a), base - 330 - 230 * math.sin(a)) for a in np.linspace(0, math.pi, 40)] + [(cx + 250, base)])
    inner = poly_mask(Ww, Hh, [(cx - 170, base + 5)] + [(cx + 170 * math.cos(math.pi - a), base - 300 - 170 * math.sin(a)) for a in np.linspace(0, math.pi, 40)] + [(cx + 170, base + 5)])
    arch = outer & ~inner
    r2, a2 = inked(arch, '#4a4250', '#625a6a', '#2e2834', lw=5, seed=21, bands=(0.2, 0.62), bevel=10)
    # voussoir joints
    ang = np.degrees(np.arctan2(base - 300 - np.arange(Hh)[:, None], np.arange(Ww)[None, :] - cx))
    joints = arch & ((np.abs(ang) % 15) < 0.9) & (np.arange(Hh)[:, None] < base - 300)
    r2[joints] *= 0.45
    rgb, A = over(rgb, A, r2, a2)
    # void inside the arch (dark purple, the swirl sprite sits on top at runtime)
    rgb, A = over(rgb, A, np.zeros((Hh, Ww, 3)) + hexc('#14081e'), inner.astype(np.float32))
    # dead trees
    for (x, h, s, f) in ((300, 380, 3, 1), (Ww - 330, 340, 4, -1), (760, 220, 5, -1), (Ww - 780, 200, 6, 1)):
        tm = dead_tree(Ww, Hh, x, int(top[min(x, Ww - 1)]) + 30 if x not in (300, Ww - 330) else Hh - 200, h, s, f)
        r2, a2 = inked(tm, '#1e1620', '#2c2230', '#140e16', lw=3, seed=s, bands=(0.0, 1.0), bevel=3)
        rgb, A = over(rgb, A, r2, a2)
    return to_img(rgb, A)

def front_layer():
    Ww, Hh = W + 2 * PAD, 360
    top = ridge(Ww, 120, 26, 14, octaves=((0.004, 1.0), (0.03, 0.25)))
    # rise at both sides where the heroes stand
    x = np.arange(Ww); top -= 40 * np.clip(np.abs(x - Ww / 2) / (Ww / 2) * 1.6 - 0.35, 0, 1)
    m = fill_below(Ww, Hh, top)
    rgb, A = inked(m, '#2a2228', '#40343c', '#1a1418', lw=5, seed=15, bands=(0.1, 0.32), bevel=10)
    rnd0 = np.random.RandomState(17)
    for bx in list(rnd0.randint(0, Ww, 9)) + [120, Ww - 140]:
        bw = rnd0.randint(50, 120); bh = bw * (0.5 + 0.3 * rnd0.rand()); by = top[min(bx, Ww - 1)] + bh * 0.35
        pts = [(bx + bw * math.cos(a) * (0.85 + 0.15 * rnd0.rand()), by - bh * abs(math.sin(a)) * (0.8 + 0.2 * rnd0.rand()) * (1 if a < math.pi else 0.2)) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
        bm = poly_mask(Ww, Hh, pts)
        r2, a2 = inked(bm, '#4a3e46', '#62545e', '#2e2630', lw=4, seed=int(bx), bands=(0.2, 0.6), bevel=6)
        rgb, A = over(rgb, A, r2, a2)
    # rock cracks + grass on the lip
    rnd = np.random.RandomState(16); img = to_img(rgb, A); d = ImageDraw.Draw(img)
    for _ in range(26):
        x0 = rnd.randint(0, Ww); y0 = int(top[x0]) + rnd.randint(40, 200); L = rnd.randint(30, 90)
        pts = [(x0, y0)]
        for k in range(4): pts.append((pts[-1][0] + rnd.randint(-L // 3, L // 3), pts[-1][1] + L // 4))
        d.line(pts, fill=(14, 11, 16, 255), width=3)
    for x0 in range(10, Ww, 22):
        y0 = int(top[x0]) + 4
        if rnd.rand() < 0.3: continue
        for dx, h in ((-6, 12), (-2, 20), (3, 16), (7, 10)):
            h *= 0.7 + rnd.rand() * 0.8
            d.line([(x0 + dx * 0.4, y0), (x0 + dx, y0 - h)], fill=(14, 11, 16, 255), width=5)
            d.line([(x0 + dx * 0.4, y0), (x0 + dx, y0 - h)], fill=(78, 86, 56, 255), width=2)
    return img

def portal_swirl(S=512):
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); c = S / 2
    r = np.hypot(xx - c, yy - c) / c; a = np.arctan2(yy - c, xx - c)
    arms = (np.sin(a * 3 + r * 9.0) > 0.25) & (r < 0.95)
    disk = r < 0.95
    col = np.zeros((S, S, 3), np.float32)
    col[:] = hexc('#2a0e3e')
    col[arms] = hexc('#6a2a9a')
    col[arms & (r < 0.55)] = hexc('#a35ad8')
    col[r < 0.22] = hexc('#0a0410')
    ring = (r > 0.2) & (r < 0.26); col[ring] = hexc('#d39cff')
    A = disk.astype(np.float32) * np.clip((0.95 - r) / 0.12, 0, 1) ** 0.5
    return to_img(col, A)

def fog(Wf=1024, Hf=256, seed=30):
    """Tileable horizontal band of hard-edged fog wisps (alpha is applied at runtime)."""
    rnd = np.random.RandomState(seed); m = np.zeros((Hf, Wf), np.float32)
    xs = np.arange(Wf)
    for k in range(3):
        f1, f2 = rnd.randint(1, 4), rnd.randint(4, 9)
        top = Hf * (0.35 + 0.15 * k) + 22 * np.sin(xs / Wf * 2 * math.pi * f1 + rnd.rand() * 6) + 10 * np.sin(xs / Wf * 2 * math.pi * f2 + rnd.rand() * 6)
        band = (np.arange(Hf)[:, None] > top[None, :]).astype(np.float32)
        m = np.maximum(m, band * (0.35 + 0.25 * k))
    fade = np.clip((Hf - np.arange(Hf)) / (Hf * 0.25), 0, 1)[:, None]
    col = np.zeros((Hf, Wf, 3), np.float32) + hexc('#b8a0c8')
    return to_img(col, m * fade)

def ember(S=32):
    m = poly_mask(S, S, [(S / 2, 1), (S - 6, S / 2), (S / 2, S - 1), (6, S / 2)])
    core = poly_mask(S, S, [(S / 2, 8), (S - 11, S / 2), (S / 2, S - 8), (11, S / 2)])
    col = np.zeros((S, S, 3), np.float32) + hexc('#ff8a3a'); col[core] = hexc('#fff0b0')
    return to_img(col, m.astype(np.float32))

def rays(S=1024, n=16):
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); c = S / 2
    r = np.hypot(xx - c, yy - c) / c; a = np.arctan2(yy - c, xx - c)
    wedge = (np.cos(a * n) > 0.55) & (r < 1.0)
    A = wedge.astype(np.float32) * np.clip(1 - r, 0, 1) ** 0.8
    col = np.zeros((S, S, 3), np.float32) + hexc('#ffd77a')
    return to_img(col, A)
