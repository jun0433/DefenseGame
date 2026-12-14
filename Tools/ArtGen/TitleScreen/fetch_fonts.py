"""Download the SIL Open Font License fonts the logo uses (Google Fonts repo on GitHub) into fonts/."""
import os, urllib.request
BASE = 'https://raw.githubusercontent.com/google/fonts/main/ofl/'
FILES = ['cinzeldecorative/CinzelDecorative-Black.ttf', 'cinzeldecorative/CinzelDecorative-Bold.ttf',
         'blackhansans/BlackHanSans-Regular.ttf']
d = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fonts'); os.makedirs(d, exist_ok=True)
for f in FILES:
    dst = os.path.join(d, os.path.basename(f))
    if not os.path.exists(dst):
        urllib.request.urlretrieve(BASE + f, dst); print('downloaded', dst)
