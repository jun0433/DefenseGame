"""Build every title screen image and pack it for Unity.

    pip install pillow numpy scipy
    python fetch_fonts.py               # downloads the OFL fonts into fonts/ (not committed: *.ttf is LFS here)
    python build_title.py out           # PNGs into out/
    python build_title.py out --pack    # + data/*.b64 and data/manifest.json for the Unity menu

Unity: Tools > DefenseGame > Apply Title Screen (Gambler Defense)."""
import base64, json, os, sys
from PIL import Image
import background as bg
import heroes as hr
import logo

OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('--') else 'out'
PACK = '--pack' in sys.argv
ROOT = 'Assets/Textures/Title'
items = []

def save(img, rel, **extra):
    path = os.path.join(OUT, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    items.append(dict(path=f'{ROOT}/{rel}', file=rel, w=img.width, h=img.height, **extra))

save(logo.build('en'), 'Logo_EN.png')
save(logo.build('ko'), 'Logo_KO.png')
save(bg.sky(), 'BG_Sky.png')
save(bg.far_layer(), 'BG_Far.png')
mid = bg.mid_layer()
save(mid, 'BG_Mid.png')
save(bg.front_layer(), 'BG_Front.png')
save(bg.portal_swirl(), 'Portal.png')
save(bg.fog(), 'Fog.png', wrap='repeat')
save(bg.ember(), 'Ember.png')
save(bg.rays(), 'Rays.png')

heroes, _ = hr.build()
for name, d in heroes.items():
    frames = d['idle'] + d['attack']
    box = None
    for im in frames:
        b = im.getbbox(); box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    box = (box[0] - 4, box[1] - 4, box[2] + 4, box[3] + 2)
    foot_x = round((hr.BX + hr.PX / 2 - box[0]) / (box[2] - box[0]), 4)
    for k in ('idle', 'attack'):
        for i, im in enumerate(d[k]):
            save(im.crop(box), f'Hero/{name}_{k}{i}.png', footX=foot_x)

meta = dict(
    # where the void swirl sits in BG_Mid (pixels from the layer's top-left) and how big it is drawn
    portal=dict(x=mid.width / 2, y=mid.height - 150 - 255, size=360),
    pad=bg.PAD,
)
if PACK:
    data = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data'); os.makedirs(data, exist_ok=True)
    for it in items:
        name = it['file'].replace('/', '__') + '.b64'
        with open(os.path.join(OUT, it['file']), 'rb') as f, open(os.path.join(data, name), 'w') as o:
            o.write(base64.b64encode(f.read()).decode())
        it['data'] = name
    with open(os.path.join(data, 'manifest.json'), 'w') as f:
        json.dump(dict(items=items, **meta), f, indent=1)
print(len(items), 'images')
