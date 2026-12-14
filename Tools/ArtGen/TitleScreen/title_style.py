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

def text_mask(text, font_path, size, tracking=0, canvas=None, pos=(0, 0)):
    """Mask (bool array) of text, letters spaced by tracking px. Returns (mask, bbox)."""
    font = ImageFont.truetype(font_path, size)
    widths = [font.getlength(ch) for ch in text]
    total = sum(widths) + tracking * (len(text) - 1)
    W, H = canvas if canvas else (int(total + size), int(size * 1.6))
    m = Image.new('L', (W, H), 0); d = ImageDraw.Draw(m)
    x = pos[0] if canvas else size / 2
    for ch, w in zip(text, widths):
        d.text((x, pos[1] if canvas else size * 0.2), ch, font=font, fill=255)
        x += w + tracking
    return np.asarray(m) > 127

def shade(mask, base, light, dark, seed=1, bands=(0.36, 0.66), hatch_step=7, bevel=None, rim_px=None, flat=False):
    """Colour a mask: horizontal hard bands light/base/dark (metal), bevel shadow at bottom-right edges,
    hatching in the shadow, rim light on top-left edges, grain. Returns HxWx3 float."""
    H, W = mask.shape
    ys, xs = np.nonzero(mask)
    if len(ys) == 0: return np.zeros((H, W, 3), np.float32)
    y0, y1 = ys.min(), ys.max() + 1
    yy, xx = np.mgrid[0:H, 0:W]
    t = (yy - y0) / max(1, (y1 - y0))
    c = np.zeros((H, W, 3), np.float32) + hexc(base)
    if not flat:
        c[t < bands[0]] = hexc(light)
        c[t > bands[1]] = hexc(dark)
        ext = max(xs.max() - xs.min(), y1 - y0)
        off = bevel or max(2, int(ext * 0.05))
        s1 = np.roll(np.roll(mask, -off, 0), -off, 1)
        s2 = np.roll(np.roll(mask, -2 * off, 0), -2 * off, 1)
        d1 = mask & ~s1; d2 = mask & ~s2 & ~d1
        c[d2] *= 0.74; c[d1] *= 0.5
        hatch = (((xx + yy) % hatch_step) < 2)
        dd = (d1 | d2) & hatch; c[dd] *= 0.68
        ro = rim_px or max(1, off // 2)
        rim = mask & ~np.roll(np.roll(mask, ro, 0), ro, 1)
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
