# App icon, cursor, splash and web loading screen

- `app_art.py`: the icon (a red die that is also a castle keep, in front of the void portal), the golden cursor, and the
  splash, composed from the images `../TitleScreen` already packs.
- `build_app_icon.py`: writes the images and, with `--pack`, `data/*.b64` + `data/manifest.json`.

```
pip install pillow numpy scipy
python build_app_icon.py out --pack
```

In Unity run **Tools > DefenseGame > Apply App Icon, Cursor, Splash**, then commit `Assets/Textures/App`,
`Assets/WebGLTemplates` and `ProjectSettings/ProjectSettings.asset`.

The menu sets the default icon, the phone icons (when those build modules are installed), the default cursor, the splash
screen and the WebGL template `GamblerDefense`. The template's `index.html` keeps the aspect ratio of
Player Settings > Default Canvas Width/Height and scales the game to the browser window.
The images are kept as base64 text because the cloud editor cannot push Git LFS files.
