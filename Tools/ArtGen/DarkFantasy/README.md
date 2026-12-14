# Dark Fantasy art (2026-12)

Every texture in `Assets/Textures` (towers Lv1-3, 9 enemies, 4 bosses, road/ground/start/goal tiles,
battlefield background, effects, HUD panels and icons) is drawn by code here. No outside images are used.

- `df_engine.py`: renderer. Shapes in a -1..1 box, thick ink outline, two hard shadow steps with hatching,
  warm rim light, light grain. No soft glows or gradients.
- `df_heroes2.py`: the animated defenders (heavy gunner, arcane mage, frost witch, priest). Each has body frames
  (idle x4, attack x3) and a separate weapon (normal / firing) that `HeroAnimator` rotates toward the target.
  Level 1-3 is shown by the pad under their feet and their gear. Writes `heroes.json` (attach/grip/tip points).
- `df_units.py`: enemy and boss designs (3/4 front view, facing right). Its old tower buildings are no longer used.
- `build_darkfantasy.py`: builds everything plus `manifest.json` (pixels per unit and pivot per sprite).

Rebuild:

```
pip install pillow numpy scipy
python build_darkfantasy.py out
python pack_data.py out          # writes data/*.b64 + data/manifest.json
```

In Unity run **Tools > DefenseGame > Apply Dark Fantasy Art**, then commit the PNGs in `Assets/Textures`.
To refresh only the frost witch (Tower_03) without resetting hand-tuned values on the other heroes, run
**Tools > DefenseGame > Apply Frost Witch (Tower 03 only)**.

The frost witch casts an area attack: she lifts her staff and slams it (`lift` = per-frame weapon y offset, saved as
`attackDy`), and `FrostNova` spreads `Assets/Textures/Effect/FrostNova.png` out to the slow range on each cast. She only
casts while an enemy is in range (`cosmeticNeedsTarget`).
The PNGs are kept as base64 text in `data/` because the cloud editor cannot push Git LFS files.

Sizes: towers 256px, drawn 1.1 units tall with the pivot low so the base sits on the tile;
enemies 160-192px, bosses 256px. UI textures keep their old sizes so the 9-slice borders in the
`.meta` files still fit.

Code that goes with this art: `HeroAnimator` + `HeroSpriteSet` animate the tower characters (the menu adds them to Tower_01-04), enemies flip
left/right instead of rotating and bob while they walk (`Enemy.bobHeight`, `Enemy.bobSpeed`).
Font suggestion for the theme: Gowun Batang (OFL), not installed yet.
