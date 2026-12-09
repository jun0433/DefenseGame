# Dark Fantasy art (2026-12)

Every texture in `Assets/Textures` (towers Lv1-3, 9 enemies, 4 bosses, road/ground/start/goal tiles,
battlefield background, effects, HUD panels and icons) is drawn by code here. No outside images are used.

- `df_engine.py`: renderer. Shapes in a -1..1 box, thick ink outline, two hard shadow steps with hatching,
  warm rim light, light grain. No soft glows or gradients.
- `df_heroes.py`: the defenders (dwarf gunner, arcane mage, frost witch, banner knight), Lv1-3 shown by the pad under their feet.
- `df_units.py`: enemy and boss designs (3/4 front view, facing right). Its old tower buildings are no longer used.
- `build_darkfantasy.py`: builds everything plus `manifest.json` (pixels per unit and pivot per sprite).

Rebuild:

```
pip install pillow numpy scipy
python build_darkfantasy.py out
python pack_data.py out          # writes data/*.b64 + data/manifest.json
```

In Unity run **Tools > DefenseGame > Apply Dark Fantasy Art**, then commit the PNGs in `Assets/Textures`.
The PNGs are kept as base64 text in `data/` because the cloud editor cannot push Git LFS files.

Sizes: towers 256px, drawn 1.1 units tall with the pivot low so the base sits on the tile;
enemies 160-192px, bosses 256px. UI textures keep their old sizes so the 9-slice borders in the
`.meta` files still fit.

Code that goes with this art: towers no longer rotate; attacking characters flip left/right to face their target (`AttackTower`), enemies flip
left/right instead of rotating and bob while they walk (`Enemy.bobHeight`, `Enemy.bobSpeed`).
Font suggestion for the theme: Gowun Batang (OFL), not installed yet.
