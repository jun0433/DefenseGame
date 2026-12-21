"""Game logo: 'GAMBLER DEFENSE' (and the Korean '갬블러 디펜스') in the dark fantasy look.
Gold inked letters, crimson ribbon, two tumbling dice. Fonts are SIL OFL (see fonts/README.md)."""
import math, os
import numpy as np
from PIL import Image
from title_style import *
from scipy import ndimage as ndi

FONT_DIR = os.environ.get('TITLE_FONT_DIR', os.path.join(os.path.dirname(__file__), 'fonts'))
def F(name): return os.path.join(FONT_DIR, name)

GOLD = dict(base='#d6a23e', light='#ffe08a', dark='#8a5320')
SS = 2

def die(W, H, cx, cy, s, ang, top_pips, front_pips, seed):
    """3/4 view die: front face + top face + side face, returns list of (mask, colours) layers."""
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    def rot(x, y): return (cx + x * ca - y * sa, cy + x * sa + y * ca)
    h = s / 2; d = s * 0.34
    front = [rot(-h, -h + d * 0.4), rot(h, -h + d * 0.4), rot(h, h), rot(-h, h)]
    top = [rot(-h, -h + d * 0.4), rot(-h + d, -h - d * 0.35), rot(h + d, -h - d * 0.35), rot(h, -h + d * 0.4)]
    side = [rot(h, -h + d * 0.4), rot(h + d, -h - d * 0.35), rot(h + d, h - d * 0.75), rot(h, h)]
    body = poly_mask(W, H, front) | poly_mask(W, H, top) | poly_mask(W, H, side)
    parts = [(poly_mask(W, H, front), ('#a8302a', '#d04a3a', '#6e1c1a')),
             (poly_mask(W, H, top), ('#d04a3a', '#e8705a', '#a8302a')),
             (poly_mask(W, H, side), ('#5e1716', '#6e1c1a', '#3e0e10'))]
    pips = []
    r = s * 0.075
    for px, py in front_pips:
        x, y = rot(px * (h - 0.1 * d) * 0.55, d * 0.2 + py * (h - 0.2 * d) * 0.55)
        pips.append(ellipse_mask(W, H, x, y, r, r))
    for px, py in top_pips:
        # top face coordinates: u along width, v into depth
        u, v = 0.5 + px * 0.28, 0.5 + py * 0.28
        bx, by = -h + d * v + (s) * u, (-h + d * 0.4) - (d * 0.75) * v
        x, y = rot(bx, by)
        pips.append(ellipse_mask(W, H, x, y, r * 0.9, r * 0.55))
    return body, parts, pips

def ribbon(W, H, cx, cy, w, h):
    tail = h * 0.75; fold = h * 0.35
    main = [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2 + 6, cy + h / 2), (cx - w / 2 - 6, cy + h / 2)]
    lt = [(cx - w / 2 - tail * 1.6, cy - h / 2 + fold), (cx - w / 2 + 10, cy - h / 2 + fold), (cx - w / 2 + 10, cy + h / 2 + fold),
          (cx - w / 2 - tail * 1.6, cy + h / 2 + fold), (cx - w / 2 - tail * 0.9, cy + fold)]
    rt = [(cx + w / 2 + tail * 1.6, cy - h / 2 + fold), (cx + w / 2 - 10, cy - h / 2 + fold), (cx + w / 2 - 10, cy + h / 2 + fold),
          (cx + w / 2 + tail * 1.6, cy + h / 2 + fold), (cx + w / 2 + tail * 0.9, cy + fold)]
    return poly_mask(W, H, lt), poly_mask(W, H, rt), poly_mask(W, H, main)

def build(lang='en', out_w=1400, out_h=600):
    W, H = out_w * SS, out_h * SS
    rgb = np.zeros((H, W, 3), np.float32); A = np.zeros((H, W), np.float32)
    lw = 9 * SS
    def layer(mask, cols, seed=1, flat=False, width=lw, shadow=True, **kw):
        nonlocal rgb, A
        if shadow:   # hard drop shadow down-right
            sm = np.roll(np.roll(mask, 7 * SS, 0), 5 * SS, 1)
            rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(sm, width) * 0.55)
        rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(mask, width))
        base, light, dark = cols
        rgb, A = over(rgb, A, shade(mask, base, light, dark, seed=seed, flat=flat, **kw), mask.astype(np.float32))

    # ---- ribbon behind the second word
    rcy = int(H * 0.73)
    lt, rt, main = ribbon(W, H, W / 2, rcy, W * 0.56, H * 0.2)
    for m in (lt, rt):
        layer(m, ('#5a1418', '#7a2024', '#3a0c10'), seed=3, bands=(0.2, 0.8))
    layer(main, ('#8e2228', '#b23a3a', '#5a1418'), seed=4, bands=(0.25, 0.75), bevel=5 * SS)
    # stitched border on the ribbon
    ys, xs = np.nonzero(main)
    sy0, sy1 = ys.min() + 16 * SS, ys.max() - 16 * SS
    stitch = np.zeros((H, W), bool)
    xx = np.arange(W)
    dash = ((xx // (14 * SS)) % 2 == 0)
    for sy in (sy0, sy1):
        row = main[sy] & np.roll(main[sy], 30 * SS) & np.roll(main[sy], -30 * SS) & dash
        stitch[sy - SS:sy + SS + 1] |= row[None, :]
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + hexc('#e0b060'), stitch.astype(np.float32) * 0.85)

    # ---- dice
    for (cx, cy, s, ang, tp, fp, sd) in ((W * 0.115, H * 0.66, 200 * SS, -16, [(0, 0)], [(-1, -1), (1, -1), (0, 0), (-1, 1), (1, 1)], 11),
                                         (W * 0.875, H * 0.62, 185 * SS, 14, [(-1, -1), (0, 0), (1, 1)], [(-1, -1), (1, 1)], 12)):
        body, parts, pips = die(W, H, cx, cy, s, ang, tp, fp, sd)
        rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(np.roll(np.roll(body, 7 * SS, 0), 5 * SS, 1), lw) * 0.55)
        rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(body, lw))
        for m, (b, l, d) in parts:
            rgb, A = over(rgb, A, shade(m, b, l, d, seed=sd, bands=(0.0, 1.0), bevel=4 * SS), m.astype(np.float32))
            rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, (outline_alpha(m, 2.5 * SS) * (~m)).astype(np.float32) * 0.0)
        # ink seams between faces
        for m, _ in parts:
            edge = m & ~ndi.binary_erosion(m, iterations=2 * SS)
            rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, (edge & body).astype(np.float32))
        for pm in pips:
            rgb, A = over(rgb, A, shade(pm, '#efe4c8', '#fff6e0', '#b8a888', flat=True, seed=sd), pm.astype(np.float32))
            edge = pm & ~ndi.binary_erosion(pm, iterations=SS * 2)
            rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, edge.astype(np.float32))

    # ---- words
    if lang == 'en':
        big = arc_text_mask('GAMBLER', F('CinzelDecorative-Black.ttf'), 250 * SS, tracking=4 * SS, bend=34 * SS,
                            scales=[1.08, 0.96, 0.96, 0.96, 0.96, 0.96, 1.04])
        small = text_mask('DEFENSE', F('CinzelDecorative-Bold.ttf'), 120 * SS, tracking=30 * SS)
    else:
        # Song Myung: brush-like serif strokes (softer than a block gothic), set on a gentle arch
        big = arc_text_mask('갬블러', F('SongMyung-Regular.ttf'), 260 * SS, tracking=10 * SS, bend=26 * SS,
                            scales=[1.06, 0.97, 1.0])
        small = text_mask('디펜스', F('SongMyung-Regular.ttf'), 130 * SS, tracking=40 * SS)
    def place(m, cy, maxw, maxh=None):
        ys, xs = np.nonzero(m); m = m[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        k = min(1.0, maxw / m.shape[1], (maxh / m.shape[0]) if maxh else 1.0)
        if k < 1.0:
            m = np.asarray(Image.fromarray(m.astype(np.uint8) * 255).resize((int(m.shape[1] * k), int(m.shape[0] * k)), Image.LANCZOS)) > 127
        out = np.zeros((H, W), bool); h, w = m.shape
        x0, y0 = (W - w) // 2, int(cy - h / 2)
        out[y0:y0 + h, x0:x0 + w] = m
        return out
    bigm = place(big, H * 0.36, W * 0.74)
    smallm = place(small, (sy0 + sy1) / 2, W * 0.4, maxh=(sy1 - sy0) - 22 * SS)
    layer(smallm, (GOLD['base'], GOLD['light'], GOLD['dark']), seed=6, width=6 * SS, bevel=4 * SS, shadow=False, smooth=True)
    # thick double outline for the main word: ink, then dark bronze, then ink
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(np.roll(np.roll(bigm, 10 * SS, 0), 7 * SS, 1), 15 * SS) * 0.6)
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(bigm, 15 * SS))
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + hexc('#5a3418'), outline_alpha(bigm, 9 * SS))
    rgb, A = over(rgb, A, np.zeros((H, W, 3)) + INK, outline_alpha(bigm, 4 * SS))
    rgb, A = over(rgb, A, shade(bigm, GOLD['base'], GOLD['light'], GOLD['dark'], seed=7, bands=(0.3, 0.6), bevel=9 * SS, rim_px=3 * SS, smooth=True, band_curve=0.09), bigm.astype(np.float32))
    img = to_img(rgb, A).resize((out_w, out_h), Image.LANCZOS)
    bb = img.getbbox(); return img.crop((max(0, bb[0] - 6), max(0, bb[1] - 6), min(out_w, bb[2] + 6), min(out_h, bb[3] + 6)))

if __name__ == '__main__':
    # rebuild only the logo: refresh data/Logo_*.png.b64 and their sizes in data/manifest.json
    import base64, io, json
    data = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data')
    man_path = os.path.join(data, 'manifest.json')
    man = json.load(open(man_path))
    for lang in ('en', 'ko'):
        img = build(lang); buf = io.BytesIO(); img.save(buf, 'PNG')
        name = f'Logo_{lang.upper()}.png'
        with open(os.path.join(data, name + '.b64'), 'w') as f: f.write(base64.b64encode(buf.getvalue()).decode())
        for it in man['items']:
            if it['file'] == name: it['w'], it['h'] = img.width, img.height
        print(name, img.size)
    with open(man_path, 'w') as f: json.dump(man, f, indent=1)
