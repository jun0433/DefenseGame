# In-game ambience: spawn portal, swaying grass, ground fog (2026-12)

Drawn by code in the same inked dark fantasy look as `../DarkFantasy` and `../TitleScreen`.

- **Spawn portal** (on the start tile `Tile_02_Start`): the title screen gate's void swirl (`background.portal_swirl`) laid flat
  on the ground (y scaled 0.89 like the old start tile), turning at the same speed as on the title screen (-40 deg/s) and
  breathing. On top: a fainter arm layer turning the other way (`Portal_Veil`), a pulsing lip ring, three flagstone shards
  sucked in, purple motes rising out, and red eyes that sometimes open in the dark. Every time an enemy spawns
  (`EnemySpawner` calls `SpawnPortal.NotifySpawn`) the swirl swells and the ring flashes.
- **Grass tiles** (`Tile_Wall` prefab): 5 frames of the ground tile with the grass tufts leaning (`Ground_Wall_0..4`, frame 1 is the
  old still tile plus one small extra tuft). `TileSway` picks the frame from a wind wave that rolls across the map.
- **Ground fog**: two bands of the title screen's fog wisps drifting slowly over the map (`FloorFog`).

Rebuild:

```
pip install pillow numpy scipy
python build_ambience.py out --pack     # PNGs into out/, data/*.b64 + data/manifest.json
```

In Unity open MainScene and run **Tools > DefenseGame > Apply Animated Floor & Spawn Portal**, save the scene and commit the PNGs
in `Assets/Textures/Ambience` and the changed `Assets/04Prefabs/Tile_Wall.prefab`. Running it again replaces the old `Ambience` object.
All speeds, sizes and alphas are on the `SpawnPortal`, `TileSway` and `FloorFog` components in the Inspector.
