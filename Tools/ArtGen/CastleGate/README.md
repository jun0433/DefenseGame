# Breakable castle gate (goal tile)

The goal castle is drawn by code with the `../DarkFantasy` renderer.

- `castle_gate.py`: five standing stages (whole to nearly gone), the ruin, the fragments of the last stage, chips, dust, flames
  and the plain cobbles that cover the old gate painted on `Tile_03_Goal`.
- `build_castle_gate.py`: writes the PNGs and, with `--pack`, `data/*.b64` + `data/manifest.json`.

```
pip install pillow numpy scipy
python build_castle_gate.py out --pack
```

In Unity open MainScene, run **Tools > DefenseGame > Apply Breakable Castle Gate**, save the scene, and commit
`Assets/Textures/CastleGate` (PNG and .meta) with the scene.

At runtime `CastleGate` listens to `PlayerHP.OnHPChanged`. Max HP is split evenly over the stages, so with 20 HP and 5 stages
the picture changes every 4 damage. Add or remove entries in `stages` to change that. At 0 HP the castle collapses into the
ruin, and `UIGameFlow` waits for `CollapseDuration` before it shows the result window.
The PNGs are kept as base64 text because the cloud editor cannot push Git LFS files.
