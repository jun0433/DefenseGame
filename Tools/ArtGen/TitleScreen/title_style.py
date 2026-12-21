"""Shared helpers for the title screen art: turn a mask into dark fantasy 'inked metal' the same way
df_engine shades shapes (thick ink outline, two hard shadow steps with hatching, warm rim light, grain)."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as ndi

INK = np.array([14, 11, 16], np.float32)
RIM = np.array([255, 236, 190], np.float32)

def hexc(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32)

def grain(h, w, scale, seed):
    rnd = np.random.RandomState(seed)
    small = rnd.rand(max(2, int(h / scale)) + 1, max(2, int(w / scale)) + 1).astype(np.float32)
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255

def load_font(font_path, size, wght=None):
    font = ImageFont.truetype(font_path, size)
    if wght is not None: font.set_variation_by_axes([wght])     # variable fonts (e.g. Hahmlet)
    return font

def arc_text_mask(text, font_path, size, tracking=0, bend=0.0, wght=None, scales=None):
    """Letters set on an upward arch: each glyph is rotated to the curve and lifted (bend = lift of the
    middle over the ends, in px). scales: optional per-letter size factors (a little life in the rhythm)."""
    glyphs = []
    for i, ch in enumerate(text):
        k = scales[i] if scales else 1.0
        font = load_font(font_path, int(size * k), wght)
        S2 = int(size * 2.4)
        g = Image.new('L', (S2, S2), 0)
        adv = font.getlength(ch)
        # pen at the baseline: anchor 'ls' = left/baseline; glyph centre-bottom is the rotation pivot
        ImageDraw.Draw(g).text((S2 / 2 - adv / 2, S2 / 2), ch, font=font, fill=255, anchor='ls')
        glyphs.append((g, adv))
    total = sum(a for _, a in glyphs) + tracking * (len(text) - 1)
    gs = max(g.width for g, _ in glyphs)
    W, H = int(total + gs + 4), int(gs + bend * 2 + 4)
    out = np.zeros((H, W), bool)
    half = total / 2
    R = (half ** 2 + bend ** 2) / (2 * bend) if bend > 0 else None
    x = 0.0; base_y = H / 2 + bend
    for g, adv in glyphs:
        cx = x + adv / 2 - half
        ang = math.asin(max(-1, min(1, cx / R))) if R else 0.0
        lift = (R - math.sqrt(max(0, R * R - cx * cx))) if R else 0.0
        r = g.rotate(-math.degrees(ang), resample=Image.BICUBIC, center=(g.width / 2, g.height / 2))
        px = int(W / 2 + cx - g.width / 2); py = int(base_y + lift - bend - g.height / 2)
        a = np.asarray(r) > 127
        out[py:py + g.height, px:px + g.width] |= a
        x += adv + tracking
    return out

def text_mask(text, font_path, size, tracking=0, canvas=None, pos=(0, 0), wght=None):
    """Mask (bool array) of text, letters spaced by tracking px. Returns (mask, bbox)."""
    font = load_font(font_path, size, wght)
    widths = [font.getlength(ch) for ch in text]
    total = sum(widths) + tracking * (len(text) - 1)
    W, H = canvas if canvas else (int(total + size), int(size * 1.6))
    m = Image.new('L', (W, H), 0); d = ImageDraw.Draw(m)
    x = pos[0] if canvas else size / 2
    for ch, w in zip(text, widths):
        d.text((x, pos[1] if canvas else size * 0.2), ch, font=font, fill=255)
        x += w + tracking
    return np.asarray(m) > 127

def shade(mask, base, light, dark, seed=1, bands=(0.36, 0.66), hatch_step=7, bevel=None, rim_px=None, flat=False, smooth=False, band_curve=0.0):
    """Colour a mask: horizontal hard bands light/base/dark (metal), bevel shadow at bottom-right edges,
    hatching in the shadow, rim light on top-left edges, grain. Returns HxWx3 float."""
    H, W = mask.shape
    ys, xs = np.nonzero(mask)
    if len(ys) == 0: return np.zeros((H, W, 3), np.float32)
    y0, y1 = ys.min(), ys.max() + 1
    yy, xx = np.mgrid[0:H, 0:W]
    t = (yy - y0) / max(1, (y1 - y0))
    if band_curve:
        cxm = (xs.min() + xs.max()) / 2; hw = max(1, (xs.max() - xs.min()) / 2)
        t = t - band_curve * (1 - ((xx - cxm) / hw) ** 2).clip(0, 1)
    c = np.zeros((H, W, 3), np.float32) + hexc(base)
    if not flat:
        c[t < bands[0]] = hexc(light)
        c[t > bands[1]] = hexc(dark)
        ext = max(xs.max() - xs.min(), y1 - y0)
        off = bevel or max(2, int(ext * 0.05))
        ro = rim_px or max(1, off // 2)
        if smooth:
            # bevel by distance from the edge on edges that face down-right (no stair steps on diagonals)
            dist = ndi.distance_transform_edt(mask)
            gsm = ndi.gaussian_filter(mask.astype(np.float32), max(1.0, off * 0.6))
            gy, gx = np.gradient(gsm)
            face = gx + gy                      # < 0: edge faces down-right, > 0: up-left
            d1 = mask & (dist < off * 0.55) & (face < -0.004)
            d2 = mask & (dist < off * 1.1) & (face < -0.002) & ~d1
            rim = mask & (dist < ro) & (face > 0.004)
        else:
            s1 = np.roll(np.roll(mask, -off, 0), -off, 1)
            s2 = np.roll(np.roll(mask, -2 * off, 0), -2 * off, 1)
            d1 = mask & ~s1; d2 = mask & ~s2 & ~d1
            rim = mask & ~np.roll(np.roll(mask, ro, 0), ro, 1)
        c[d2] *= 0.74; c[d1] *= 0.5
        hatch = (((xx + yy) % hatch_step) < 2)
        dd = (d1 | d2) & hatch; c[dd] *= 0.68
        c[rim] = c[rim] * 0.4 + RIM * 0.6
    c *= (0.9 + 0.2 * grain(H, W, 2.6, seed))[..., None]
    return c

def outline_alpha(mask, width):
    d = ndi.distance_transform_edt(~mask)
    return np.clip(width + 0.5 - d, 0, 1)

def over(rgb, A, src, a):
    a = a[..., None] if a.ndim == 2 else a
    out_a = a[..., 0] + A * (1 - a[..., 0])
    rgb = (src * a + rgb * A[..., None] * (1 - a)) / np.maximum(out_a[..., None], 1e-6)
    return rgb, out_a

def to_img(rgb, A):
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(A * 255, 0, 255)]).astype(np.uint8), 'RGBA')

def poly_mask(W, H, pts):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).polygon([tuple(p) for p in pts], fill=255)
    return np.asarray(m) > 127

def ellipse_mask(W, H, cx, cy, rx, ry):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
    return np.asarray(m) > 127

def rounded_rect_pts(cx, cy, w, h, r, ang, n=6):
    pts = []
    for qx, qy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        ox, oy = cx + qx * (w / 2 - r), cy + qy * (h / 2 - r)
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((ox + r * math.cos(a), oy + r * math.sin(a)))
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    return [(cx + (x - cx) * ca - (y - cy) * sa, cy + (x - cx) * sa + (y - cy) * ca) for x, y in pts]
