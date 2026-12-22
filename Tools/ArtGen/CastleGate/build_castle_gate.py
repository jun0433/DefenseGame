"""Build the castle gate images and pack them for Unity.

    pip install pillow numpy scipy
    python build_castle_gate.py out            # PNGs into out/
    python build_castle_gate.py out --pack     # + data/*.b64 and data/manifest.json for the Unity menu

Unity: Tools > DefenseGame > Apply Breakable Castle Gate."""
import base64, json, os, sys
import castle_gate as cg

OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('--') else 'out'
PACK = '--pack' in sys.argv
ROOT = 'Assets/Textures/CastleGate'
items = []
os.makedirs(OUT, exist_ok=True)

def save(img, file, ppu=cg.PPU):
    img.save(os.path.join(OUT, file))
    items.append(dict(path=f'{ROOT}/{file}', file=file, data=file + '.b64', ppu=ppu))
    return f'{ROOT}/{file}'

stages = [cg.gate(s) for s in range(cg.STANDING + 1)]
man = dict(items=items)
man['ground'] = save(cg.goal_ground(), 'Gate_Ground.png', 128)
man['stages'] = [save(im, f'Gate_Stage{i}.png') for i, im in enumerate(stages[:-1])]
man['ruin'] = save(stages[-1], 'Gate_Ruin.png')
man['pieces'] = []
for i, (im, cx, cy) in enumerate(cg.fragments(stages[cg.STANDING - 1])):
    man['pieces'].append(dict(sprite=save(im, f'Gate_Piece{i:02d}.png'),
                              x=round((cx - cg.GATE_PX / 2) / cg.PPU, 4), y=round((cg.GATE_PX / 2 - cy) / cg.PPU, 4)))
man['chips'] = [save(cg.chip(i, wood=i == 2), f'Gate_Chip{i}.png') for i in range(3)]
man['dust'] = save(cg.dust(), 'Gate_Dust.png')
man['flames'] = [save(cg.flame(i), f'Gate_Flame{i}.png') for i in range(3)]
# the picture's lower edge sits just under the goal cell
man['bodyY'] = round(cg.GATE_PX / cg.PPU / 2 - 0.53, 4)

if PACK:
    data = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data'); os.makedirs(data, exist_ok=True)
    for old in os.listdir(data): os.remove(os.path.join(data, old))
    for it in items:
        with open(os.path.join(OUT, it['file']), 'rb') as f, open(os.path.join(data, it['data']), 'w') as o:
            o.write(base64.b64encode(f.read()).decode())
    with open(os.path.join(data, 'manifest.json'), 'w') as f:
        json.dump(man, f, indent=1)
print(len(items), 'images')
