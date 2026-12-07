# AudioGen

All SFX and the BGM in `Assets/Resources/Audio` are synthesized from scratch by
`build_audio.py` (numpy + scipy, ffmpeg for the OGG). No samples or third-party
audio are used, so there are no license requirements.

    pip install numpy scipy
    python build_audio.py ../../Assets/Resources/Audio
