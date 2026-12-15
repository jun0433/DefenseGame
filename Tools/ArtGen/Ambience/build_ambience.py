"""Build the in-game ambience images and pack them for Unity.

    pip install pillow numpy scipy
    python build_ambience.py out            # PNGs into out/
    python build_ambience.py out --pack     # + data/*.b64 and data/manifest.json for the Unity menu

Unity: Tools > DefenseGame > Apply Animated Floor & Spawn Portal."""
import base64, json, os, sys
import ambience as amb

OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('--') else 'out'
PACK = '--pack' in sys.argv
ROOT = 'Assets/Textures/Ambience'
items = []

def save(img, rel, ppu, wrap='clamp'):
    path = os.path.join(OUT, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    items.append(dict(path=f'{ROOT}/{rel}', file=rel, ppu=ppu, wrap=wrap, w=img.width, h=img.height))

P = amb.PORTAL_PX
save(amb.portal_swirl(), 'Portal_Swirl.png', P)
save(amb.portal_veil(), 'Portal_Veil.png', P)
save(amb.portal_ring(), 'Portal_Ring.png', P)
save(amb.portal_core(), 'Portal_Core.png', P)
save(amb.portal_eyes(), 'Portal_Eyes.png', P)
for i in range(3):
    save(amb.portal_shard(11 + i), f'Portal_Shard{i}.png', P)
save(amb.portal_mote(), 'Portal_Mote.png', P)
for i, b in enumerate(amb.WALL_BENDS):
    save(amb.wall_frame(b), f'Ground_Wall_{i}.png', amb.T)
save(amb.floor_fog(), 'Floor_Fog.png', 128, wrap='repeat')

if PACK:
    data = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data'); os.makedirs(data, exist_ok=True)
    for it in items:
        name = it['file'] + '.b64'
        with open(os.path.join(OUT, it['file']), 'rb') as f, open(os.path.join(data, name), 'w') as o:
            o.write(base64.b64encode(f.read()).decode())
        it['data'] = name
    with open(os.path.join(data, 'manifest.json'), 'w') as f:
        json.dump(dict(items=items, wallFrames=[f'{ROOT}/Ground_Wall_{i}.png' for i in range(len(amb.WALL_BENDS))],
                       wallStillFrame=1), f, indent=1)
print(len(items), 'images')
