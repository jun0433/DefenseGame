"""Build the app icon, cursor, splash and web loading images and pack them for Unity.

    pip install pillow numpy scipy
    python build_app_icon.py out            # images into out/
    python build_app_icon.py out --pack     # + data/*.b64 and data/manifest.json for the Unity menu

Unity: Tools > DefenseGame > Apply App Icon, Cursor, Splash."""
import base64, json, os, sys
import app_art as art

OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith('--') else 'out'
APP = 'Assets/Textures/App/'
WEB = 'Assets/WebGLTemplates/GamblerDefense/'
background = art.splash_background()

# file -> (image, how Unity imports it, folder in the project; None = only for the person, not used by the menu)
images = {
    'Icon_Square.png': (art.icon_square(), 'icon', APP),            # phones, stores: opaque, no rounded corners
    'Icon_Desktop.png': (art.icon_framed(), 'icon', APP),           # default icon
    'Icon_Adaptive_BG.png': (art.icon_backdrop(), 'icon', APP),     # Android adaptive layers
    'Icon_Adaptive_FG.png': (art.icon_foreground(), 'icon', APP),
    'Icon_Adaptive_Mono.png': (art.icon_monochrome(), 'icon', APP),
    'Cursor.png': (art.cursor(32), 'cursor', APP),
    'Splash_Background.png': (background, 'sprite', APP),
    'thumbnail.png': (art.icon_square().resize((128, 128), art.Image.LANCZOS), 'web', WEB),
    'favicon.png': (art.favicon(), 'web', WEB + 'TemplateData/'),
    'cursor.png': (art.cursor(32), 'web', WEB + 'TemplateData/'),
    'background.webp': (background, 'web', WEB + 'TemplateData/'),
    'logo_en.webp': (art.web_logo('EN'), 'web', WEB + 'TemplateData/'),
    'logo_ko.webp': (art.web_logo('KO'), 'web', WEB + 'TemplateData/'),
    'Cursor_64.png': (art.cursor(64), None, None),
    'Splash_Full_EN.png': (art.splash_full('EN'), None, None),
    'Splash_Full_KO.png': (art.splash_full('KO'), None, None),
}

data = os.path.join(art.HERE, 'data')
items = []
for name, (img, kind, folder) in images.items():
    # the web copies get their own folder: Cursor.png and cursor.png are one file on Windows and Mac
    sub = 'web' if kind == 'web' else ''
    path = os.path.join(OUT, sub, name); os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path, **(dict(quality=88, method=6) if name.endswith('.webp') else {}))
    if kind:
        packed = (sub + '__' if sub else '') + name + '.b64'
        items.append(dict(path=folder + name, data=packed, kind=kind))
        if '--pack' in sys.argv:
            os.makedirs(data, exist_ok=True)
            with open(path, 'rb') as f, open(os.path.join(data, packed), 'w') as o:
                o.write(base64.b64encode(f.read()).decode())
if '--pack' in sys.argv:
    with open(os.path.join(data, 'manifest.json'), 'w') as f: json.dump(dict(items=items), f, indent=1)
print(len(images), 'images')
