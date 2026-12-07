"""HUD/background sprite generator for DefenseGame UI layout.
Usage: python build_hud.py <kenney_tilesheet@2.png> <project_root>
Writes PNG + .meta into Assets/Textures/UI/HUD and Assets/Textures/Background.
Props come from Kenney Tower Defense (CC0)."""
import sys, os, random, hashlib
from PIL import Image, ImageDraw, ImageFilter
SHEET, ROOT = sys.argv[1], sys.argv[2]
TEMPLATE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'meta_template.meta')
sheet = Image.open(SHEET).convert('RGBA')
SS = 4  # supersample

def guid(name):  # stable GUID per asset name
    return hashlib.md5(('DefenseGameHUD/' + name).encode()).hexdigest()

def write(img, rel, border=(0, 0, 0, 0), maxsize=2048, ppu=100):
    path = os.path.join(ROOT, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    t = open(TEMPLATE).read()
    t = t.replace('guid: cd32ae4b49a3ab0449818be5152354a6', 'guid: ' + guid(rel))
    t = t.replace('spriteBorder: {x: 24, y: 27, z: 24, w: 24}', 'spriteBorder: {x: %d, y: %d, z: %d, w: %d}' % border)
    t = t.replace('maxTextureSize: 2048', 'maxTextureSize: %d' % maxsize)
    t = t.replace('spritePixelsToUnits: 100', 'spritePixelsToUnits: %d' % ppu)
    t = t.replace('spriteID: 5e97eb03825dee720800000000000000', 'spriteID: ' + guid(rel + '#sprite')[:16] + '0800000000000000')
    open(path + '.meta', 'w').write(t)
    print('wrote', rel, img.size)

def rr(w, h, r, fill, outline=None, ow=0, lip=None, lipcol=None, hl=None):
    """rounded rect supersampled. lip: bottom darker strip height. hl: top highlight color."""
    W, H, R = w * SS, h * SS, r * SS
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    if outline: d.rounded_rectangle((0, 0, W - 1, H - 1), R, fill=outline)
    o = ow * SS
    if lip:
        d.rounded_rectangle((o, o, W - 1 - o, H - 1 - o), max(1, R - o), fill=lipcol)
        d.rounded_rectangle((o, o, W - 1 - o, H - 1 - o - lip * SS), max(1, R - o), fill=fill)
    else:
        d.rounded_rectangle((o, o, W - 1 - o, H - 1 - o), max(1, R - o), fill=fill)
    if hl:
        hh = (H - 2 * o - (lip or 0) * SS) * 0.42
        d.rounded_rectangle((o + 3 * SS, o + 3 * SS, W - 1 - o - 3 * SS, o + hh), max(1, R - o - 3 * SS), fill=hl)
    return im.resize((w, h), Image.LANCZOS)

U = 'Assets/Textures/UI/HUD/'
# card: mid-dark slate with light rim (9-slice)
write(rr(96, 96, 20, (66, 78, 88, 255), outline=(112, 130, 142, 255), ow=3, lip=5, lipcol=(40, 48, 56, 255)), U + 'UI_Card.png', (26, 26, 26, 30))
# bar background + white fill (tint in Unity)
write(rr(64, 28, 14, (26, 30, 36, 255), outline=(12, 14, 18, 255), ow=2), U + 'UI_BarBg.png', (14, 14, 14, 14))
write(rr(56, 22, 11, (255, 255, 255, 255), hl=(255, 255, 255, 255)), U + 'UI_BarFill.png', (11, 11, 11, 11))
# buttons
write(rr(96, 96, 24, (46, 150, 70, 255), outline=(22, 70, 34, 255), ow=5, lip=8, lipcol=(30, 110, 50, 255), hl=(84, 190, 104, 255)), U + 'UI_Button_Green.png', (30, 30, 30, 34))
write(rr(96, 96, 24, (200, 70, 60, 255), outline=(90, 30, 26, 255), ow=5, lip=8, lipcol=(150, 48, 40, 255), hl=(232, 110, 96, 255)), U + 'UI_Button_Red.png', (30, 30, 30, 34))
# highlight ring (used for affordable pulse / selection)
im = rr(96, 96, 22, (0, 0, 0, 0), outline=(255, 214, 70, 255), ow=0)
m = rr(96, 96, 22, (255, 214, 70, 255)); hole = rr(84, 84, 16, (255, 255, 255, 255))
a = m.split()[3].copy(); a.paste(Image.new('L', (84, 84), 0), (6, 6), hole.split()[3]); m.putalpha(a)
write(m, U + 'UI_Ring.png', (28, 28, 28, 28))
# star (level)

# ---------------- background ----------------
def k(i):
    return sheet.crop(((i % 23) * 128, (i // 23) * 128, (i % 23) * 128 + 128, (i // 23) * 128 + 128))
def trim(im): return im.crop(im.getbbox())
PPU = 100
BW, BH = 2800, 1240           # 28 x 12.4 units, covers up to ~21:9 at ortho 5.4
CX, CY = BW // 2, BH // 2       # image center == world (0.5, 0)
mx0, mx1 = CX - 550, CX + 550   # map world x -5..6
my0, my1 = CY - 500, CY + 500   # map world y -5..5
bg = Image.new('RGBA', (BW, BH), (36, 140, 70, 255)); d = ImageDraw.Draw(bg)
for gx in range(0, BW, 100):
    for gy in range(0, BH, 100):
        if ((gx - CX) // 100 + (gy - CY) // 100) % 2: d.rectangle((gx, gy, gx + 99, gy + 99), fill=(40, 148, 75, 255))
# soft vignette towards edges
vig = Image.new('L', (BW, BH), 0); dv = ImageDraw.Draw(vig)
dv.rectangle((mx0 - 380, my0 - 120, mx1 + 380, my1 + 120), fill=255)
vig = vig.filter(ImageFilter.GaussianBlur(160))
dark = Image.new('RGBA', (BW, BH), (10, 40, 22, 255)); dark.putalpha(vig.point(lambda v: int((255 - v) * 0.55)))
bg.alpha_composite(dark)
random.seed(20261207)
props = [(133, 120, 170), (130, 110, 160), (131, 50, 80), (132, 50, 80), (134, 50, 80), (135, 40, 70), (136, 50, 90), (137, 40, 70)]
weights = [5, 4, 4, 3, 3, 2, 2, 2]
placed = []
def ok(x, y, r):
    if mx0 - 40 - r < x < mx1 + 40 + r and my0 - 40 - r < y < my1 + 40 + r: return False
    return all((x - px) ** 2 + (y - py) ** 2 > (r + pr) ** 2 * 0.55 for px, py, pr in placed)
tries = 0
while len(placed) < 150 and tries < 20000:
    tries += 1
    idx, lo, hi = random.choices(props, weights)[0]
    s = random.randint(lo, hi); x = random.randint(-40, BW + 40); y = random.randint(-40, BH + 40)
    if not ok(x, y, s // 2): continue
    placed.append((x, y, s // 2))
    pr = trim(k(idx)); sc = s / max(pr.size); pr = pr.resize((max(1, int(pr.width * sc)), max(1, int(pr.height * sc))), Image.LANCZOS)
    if random.random() < 0.5 and idx not in (133,): pr = pr.transpose(Image.FLIP_LEFT_RIGHT)
    sh = Image.new('RGBA', pr.size, (0, 0, 0, 0)); sh.putalpha(pr.split()[3].point(lambda a: int(a * 0.35)))
    bg.alpha_composite(sh, (x - pr.width // 2 + 7, y - pr.height // 2 + 9)); bg.alpha_composite(pr, (x - pr.width // 2, y - pr.height // 2))
# frame with drop shadow
sh = Image.new('RGBA', (BW, BH), (0, 0, 0, 0)); ds = ImageDraw.Draw(sh)
ds.rounded_rectangle((mx0 - 18, my0 - 18 + 14, mx1 + 18, my1 + 18 + 14), 28, fill=(0, 0, 0, 150))
bg.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14)))
d = ImageDraw.Draw(bg)
d.rounded_rectangle((mx0 - 18, my0 - 18, mx1 + 18, my1 + 18), 28, fill=(120, 90, 60, 255), outline=(70, 52, 36, 255), width=5)
d.rounded_rectangle((mx0 - 9, my0 - 9, mx1 + 9, my1 + 9), 18, fill=(160, 122, 80, 255))
# wood grain lines
for i in range(0, mx1 - mx0, 46):
    d.line((mx0 + i, my0 - 15, mx0 + i + 18, my0 - 15), fill=(140, 104, 68, 255), width=2)
    d.line((mx0 + i + 10, my1 + 14, mx0 + i + 28, my1 + 14), fill=(140, 104, 68, 255), width=2)
d.rectangle((mx0, my0, mx1, my1), fill=(36, 140, 70, 255))
for cx, cy in ((mx0 - 9, my0 - 9), (mx1 + 9, my0 - 9), (mx0 - 9, my1 + 9), (mx1 + 9, my1 + 9)):
    st = trim(k(136)); st = st.resize((58, int(58 * st.height / st.width)), Image.LANCZOS)
    bg.alpha_composite(st, (cx - st.width // 2, cy - st.height // 2))
write(bg, 'Assets/Textures/Background/BG_Battlefield.png', maxsize=4096, ppu=PPU)
