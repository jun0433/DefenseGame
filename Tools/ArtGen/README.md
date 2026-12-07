# ArtGen

`build_art.py` builds the tile, tower and enemy sprites in `Assets/Textures` from the
Kenney "Tower Defense (top-down)" pack (CC0, https://kenney.nl/assets/tower-defense-top-down).

1. Download the pack and slice `Tilesheet/towerDefense_tilesheet@2.png` into 128px tiles
   named `t001.png` … `t299.png` (row-major, 23 per row), or rename the `PNG/Retina` files the same way.
2. `pip install pillow numpy`
3. `KENNEY_TILES=<folder with t###.png> python build_art.py <path to the ORIGINAL placeholder Assets/Textures> <out folder>`
   (the road tiles read the old placeholder road PNGs to know which sides connect).
4. Copy the PNGs over the files in `Assets/Textures/*` (keep the `.meta` files so GUIDs stay the same).

Sprites face right (angle 0), because towers and enemies rotate with `Atan2`.
Pixels per unit: tiles/towers 128, Enemy_01-03 64, Enemy_04-05 48.
