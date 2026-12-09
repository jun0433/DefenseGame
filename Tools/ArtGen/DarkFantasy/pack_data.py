"""Packs the PNGs from build_darkfantasy.py into data/*.b64 + data/manifest.json for the Unity menu."""
import sys, os, json, base64
out = sys.argv[1] if len(sys.argv) > 1 else 'out'
data = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data')
os.makedirs(data, exist_ok=True)
items = []
for m in json.load(open(os.path.join(out, 'manifest.json'))):
    name = m['path'].replace('Assets/Textures/', '').replace('/', '__') + '.b64'
    with open(os.path.join(out, m['path']), 'rb') as f, open(os.path.join(data, name), 'w') as g:
        g.write(base64.b64encode(f.read()).decode())
    items.append(dict(path=m['path'], data=name, ppu=m['ppu'] or 0, pivot=m['pivot'] or []))
json.dump(dict(items=items), open(os.path.join(data, 'manifest.json'), 'w'), indent=1)
import shutil
shutil.copy(os.path.join(out, 'heroes.json'), os.path.join(data, 'heroes.json'))
print(len(items), 'packed')
