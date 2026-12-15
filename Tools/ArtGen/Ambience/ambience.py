"""In-game ambience art: the animated spawn portal (same void swirl as the title screen gate),
swaying grass frames for the ground tiles and a drifting ground fog band.

Every image is drawn by code, in the inked dark fantasy look of ../DarkFantasy and ../TitleScreen
(hard stepped bands and ink outlines, no soft glows)."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'DarkFantasy'))
sys.path.insert(0, os.path.join(HERE, '..', 'TitleScreen'))
from df_engine import noise, hexc, to_img, INK          # noqa: E402
import background as title_bg                             # noqa: E402

T = 128                    # ground tile size (128 px = 1 unit)
PORTAL_PX = 256            # portal parts are drawn at 256 px per unit (crisper than the 128 px tile)
INK_RGBA = tuple(int(v) for v in INK) + (255,)

# ================================================================ spawn portal
def portal_swirl():
    """The title screen's gate swirl (Portal.png), drawn at the size of one tile."""
    return title_bg.portal_swirl(PORTAL_PX)

def portal_veil(S=PORTAL_PX):
    """A second, fainter arm layer that turns the other way, so the swirl looks deep instead of a flat spinning disc."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); c = S / 2
    r = np.hypot(xx - c, yy - c) / c; a = np.arctan2(yy - c, xx - c)
    arms = (np.sin(a * 2 - r * 6.0) > 0.55) & (r > 0.3) & (r < 0.86)
    col = np.zeros((S, S, 3), np.float32) + hexc('#c58cf0')
    return to_img(col, arms.astype(np.float32) * 0.55)

def portal_ring(S=PORTAL_PX):
    """Bright ring at the lip of the hole: three hard bands (pulses at runtime)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); c = S / 2
    r = np.hypot(xx - c, yy - c) / c; a = np.arctan2(yy - c, xx - c)
    wob = 0.025 * np.sin(a * 7)
    col = np.zeros((S, S, 3), np.float32)
    A = np.zeros((S, S), np.float32)
    for r0, r1, hx, al in ((0.70, 0.92, '#7a3aa8', 0.35), (0.76, 0.86, '#b06ae0', 0.7), (0.79, 0.83, '#f0d8ff', 1.0)):
        m = (r + wob > r0) & (r + wob < r1)
        col[m] = hexc(hx); A[m] = al
    return to_img(col, A)

def portal_core(S=PORTAL_PX):
    """Pitch black centre with two pairs of red eyes (each pair blinks on its own at runtime)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); c = S / 2
    r = np.hypot(xx - c, yy - c) / c
    col = np.zeros((S, S, 3), np.float32) + hexc('#050307')
    A = (r < 0.2).astype(np.float32)
    return to_img(col, A)

def portal_eyes(S=96):
    img = Image.new('RGBA', (S, S // 2), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for cx in (S * 0.3, S * 0.7):
        d.ellipse([cx - 11, S / 4 - 7, cx + 11, S / 4 + 7], fill=(255, 90, 58, 255), outline=INK_RGBA, width=2)
        d.ellipse([cx - 3, S / 4 - 5, cx + 3, S / 4 + 5], fill=(40, 6, 6, 255))
    return img

def portal_shard(seed, S=48):
    """A broken flagstone being sucked into the hole (like the debris on the old start tile)."""
    rnd = np.random.RandomState(seed); img = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    pts = []
    for k in range(5):
        a = k / 5 * 2 * math.pi + rnd.rand() * 0.6
        rr = S * (0.28 + 0.14 * rnd.rand())
        pts.append((S / 2 + rr * math.cos(a), S / 2 + rr * math.sin(a)))
    d.polygon(pts, fill=(98, 92, 88, 255), outline=INK_RGBA, width=4)
    d.line([pts[0], pts[2]], fill=(70, 64, 62, 255), width=3)
    d.line([pts[1], (S / 2, S / 2)], fill=(132, 124, 116, 255), width=2)
    return img

def portal_mote(S=24):
    """Purple spark that rises out of the portal (diamond like the title screen's ember)."""
    m = title_bg.poly_mask(S, S, [(S / 2, 1), (S - 5, S / 2), (S / 2, S - 1), (5, S / 2)])
    core = title_bg.poly_mask(S, S, [(S / 2, 7), (S - 9, S / 2), (S / 2, S - 7), (9, S / 2)])
    col = np.zeros((S, S, 3), np.float32) + hexc('#b06ae0'); col[core] = hexc('#f6e8ff')
    return to_img(col, m.astype(np.float32))

# ================================================================ ground tiles (Tile_01_Wall frames)
def ground(seed=1):
    n = noise(T, T, 40, seed, wrap=True) * 0.5 + noise(T, T, 12, seed + 1, wrap=True) * 0.3 + noise(T, T, 4, seed + 2, wrap=True) * 0.2
    return np.zeros((T, T, 3), np.float32) + hexc('#334029') * (0.78 + 0.45 * n)[..., None]

# the same tufts as ../DarkFantasy slot_ground(1) plus one small extra tuft
TUFTS = [(30, 40, 1.0), (96, 100, 1.0), (70, 64, 0.7)]
BLADES = ((-6, 10), (-2, 15), (3, 12), (7, 9))

def wall_frame(bend, seed=1):
    """bend: how far the blade tips lean to the right, in px for a 15 px blade (wind sway)."""
    img = to_img(ground(seed), np.ones((T, T))); d = ImageDraw.Draw(img)
    d.rounded_rectangle([5, 5, T - 6, T - 6], radius=12, outline=(24, 30, 20, 255), width=2)
    d.rounded_rectangle([7, 7, T - 8, T - 8], radius=10, outline=(70, 84, 52, 120), width=1)
    d.ellipse([86, 28, 100, 38], fill=(90, 86, 80, 255), outline=INK_RGBA, width=2)
    d.ellipse([22, 92, 30, 98], fill=(90, 86, 80, 255), outline=INK_RGBA, width=2)
    for x, y, s in TUFTS:
        for i, (dx, h) in enumerate(BLADES):
            h *= s; lean = bend * h / 15 * (1.0 + 0.15 * (i % 2))
            tip = (x + dx * s + lean, y - h + abs(lean) * 0.25)
            mid = (x + dx * 0.7 * s + lean * 0.35, y - h * 0.5)
            pts = [(x + dx * 0.4 * s, y), mid, tip]
            d.line(pts, fill=(30, 36, 24, 255), width=4, joint='curve')
            d.line(pts, fill=(78, 90, 56, 255), width=2, joint='curve')
    return img

WALL_BENDS = (-2.0, 0.0, 2.0, 4.0, 6.0)     # frame 1 is the old still tile; wind blows to the right

# ================================================================ ground fog
def floor_fog():
    """Same wisps as the title screen fog band (tileable), a little shorter. Alpha is set at runtime."""
    return title_bg.fog(1024, 192, seed=41)
