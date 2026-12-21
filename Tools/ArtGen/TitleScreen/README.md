# Title screen: Gambler Defense (2026-12)

The title screen art is drawn by code in this folder, in the same inked dark fantasy look as `../DarkFantasy`.

- `logo.py`: the logo, English `GAMBLER / DEFENSE` and Korean `갬블러 / 디펜스` (gold inked letters on a gentle arch, crimson ribbon
  with the second word sized to fit between its stitches, two dice). `python logo.py` rebuilds only the logo into data/.
- `background.py`: parallax layers (sky with moon, far mountains, ruins with the stone arch, front ledge), the void swirl
  inside the arch, tileable fog, ember spark and the rays behind the logo.
- `heroes.py`: the four defenders from `../DarkFantasy/df_heroes2.py` (level 3), drawn bigger, without the tile pad,
  weapon in hand. Idle x4 + attack x3 frames.
- `build_title.py`: builds everything; with `--pack` it writes `data/*.b64` + `data/manifest.json`.

Rebuild:

```
pip install pillow numpy scipy
python fetch_fonts.py
python build_title.py out --pack
```

In Unity open MainScene and run **Tools > DefenseGame > Apply Title Screen (Gambler Defense)** (or **Apply Title Logo only** after a logo-only change), save the scene and commit the
PNGs in `Assets/Textures/Title`. The PNGs are kept as base64 text in `data/` because the cloud editor cannot push Git LFS files.
Runtime: `UITitleAnimator` (parallax, swirl, fog, embers, logo intro and float, menu fade-in, EN/KO logo swap) and
`UITitleHero` (idle loop + an attack every few seconds).

## Fonts (SIL Open Font License 1.1)

The logo letters are rendered into the PNG with these fonts. They are free to use, also commercially; the licenses are in `fonts/`.
The `.ttf` files are not committed (`fetch_fonts.py` downloads them from the Google Fonts repository).

- Cinzel Decorative (Natanael Gama): `fonts/OFL_CinzelDecorative.txt`
- Song Myung (The Song Myung Project Authors): `fonts/OFL_SongMyung.txt`
