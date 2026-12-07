"""DefenseGame procedural audio generator.

Synthesizes every SFX and the looping BGM from scratch (no samples, no
third-party audio), so the output is free of licensing concerns.

Usage:  python build_audio.py <output_dir>
Writes WAV files (SFX) and an OGG file (BGM, via ffmpeg) into <output_dir>.
Requires numpy, scipy and ffmpeg on PATH.
"""
import os
import subprocess
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
rng = np.random.default_rng(7)


# ---------------------------------------------------------------- helpers
def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def env_adsr(n, a=0.005, d=0.1, s=0.0, r=0.05, total=None):
    """Simple ADSR (seconds). If s == 0 the sound is a pluck (A + D)."""
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    e = np.zeros(n)
    i = 0
    seg = np.linspace(0, 1, max(a_n, 1), endpoint=False)
    e[i:i + len(seg)] = seg[: n - i]
    i += len(seg)
    if i >= n:
        return e
    seg = np.linspace(1, s, max(d_n, 1), endpoint=False)
    e[i:i + len(seg)] = seg[: n - i]
    i += len(seg)
    if i >= n:
        return e
    sus_end = max(i, n - r_n)
    e[i:sus_end] = s
    if sus_end < n:
        e[sus_end:] = np.linspace(s, 0, n - sus_end)
    return e


def exp_env(n, tau):
    return np.exp(-np.arange(n) / (tau * SR))


def sweep_phase(f0, f1, n, curve="exp"):
    if curve == "exp":
        f = f0 * (f1 / f0) ** (np.arange(n) / max(n - 1, 1))
    else:
        f = np.linspace(f0, f1, n)
    return 2 * np.pi * np.cumsum(f) / SR


def noise(n):
    return rng.uniform(-1, 1, n)


def lp(x, fc, order=2):
    b, a = signal.butter(order, min(fc / (SR / 2), 0.99), "low")
    return signal.lfilter(b, a, x)


def hp(x, fc, order=2):
    b, a = signal.butter(order, fc / (SR / 2), "high")
    return signal.lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [lo / (SR / 2), min(hi / (SR / 2), 0.99)], "band")
    return signal.lfilter(b, a, x)


def saw(phase):
    return 2 * ((phase / (2 * np.pi)) % 1.0) - 1


def square(phase, duty=0.5):
    return np.where((phase / (2 * np.pi)) % 1.0 < duty, 1.0, -1.0)


def bell(freq, dur, tau=0.25, amp=1.0):
    """Inharmonic bell / chime partial stack."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for ratio, g, tk in ((1, 1, 1), (2.76, 0.45, 0.6), (5.4, 0.25, 0.35), (8.93, 0.12, 0.2)):
        out += g * np.sin(2 * np.pi * freq * ratio * t) * np.exp(-t / (tau * tk))
    return amp * out * env_adsr(n, a=0.002, d=0.001, s=1, r=0.01)


def place(buf, x, start_s):
    i = int(start_s * SR)
    end = min(len(buf), i + len(x))
    buf[i:end] += x[: end - i]
    return buf


def simple_reverb(x, dur=1.2, mix=0.25, decay=0.35, seed=3):
    r = np.random.default_rng(seed)
    n = int(dur * SR)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / (decay * SR))
    ir = lp(ir, 6000)
    ir /= np.sqrt(np.sum(ir ** 2))
    wet = signal.fftconvolve(x, ir)[: len(x)]
    return x * (1 - mix) + wet * mix


def finish(x, peak=0.89, fade=0.004):
    x = x - np.mean(x)
    n_f = int(fade * SR)
    x[-n_f:] *= np.linspace(1, 0, n_f)
    m = np.max(np.abs(x)) or 1
    return x / m * peak


def write_wav(path, x):
    data = np.clip(x, -1, 1)
    wavfile.write(path, SR, (data * 32767).astype(np.int16))


def midi(m):
    return 440.0 * 2 ** ((m - 69) / 12)


# ---------------------------------------------------------------- SFX
def sfx_cannon_shoot():
    d = 0.45
    n = int(d * SR)
    body = np.sin(sweep_phase(180, 45, n)) * exp_env(n, 0.09)
    sub = np.sin(sweep_phase(90, 38, n)) * exp_env(n, 0.14) * 0.6
    blast = lp(noise(n), 2200) * exp_env(n, 0.035) * 0.9
    click = hp(noise(n), 3000) * exp_env(n, 0.004) * 0.5
    x = body + sub + blast + click
    x = np.tanh(x * 1.6)
    return finish(simple_reverb(x, 0.6, 0.12, 0.12), 0.85)


def sfx_laser_start():
    d = 0.28
    n = int(d * SR)
    ph = sweep_phase(300, 1800, n)
    x = (0.6 * np.sin(ph) + 0.3 * saw(ph * 1.003)) * env_adsr(n, 0.005, 0.05, 0.7, 0.12)
    x += bp(noise(n), 3000, 9000) * exp_env(n, 0.05) * 0.3
    return finish(lp(x, 7000), 0.75)


def sfx_laser_loop():
    # 1.0 s, every frequency is an integer number of Hz -> seamless loop
    d = 1.0
    t = t_axis(d)
    lfo = 0.5 + 0.5 * np.sin(2 * np.pi * 6 * t)  # 6 Hz shimmer
    x = (
        0.55 * np.sin(2 * np.pi * 220 * t)
        + 0.30 * np.sin(2 * np.pi * 440 * t + 0.4 * np.sin(2 * np.pi * 3 * t))
        + 0.18 * np.sin(2 * np.pi * 662 * t) * lfo
        + 0.10 * np.sin(2 * np.pi * 1320 * t) * (1 - lfo)
        + 0.06 * np.sin(2 * np.pi * 2643 * t) * lfo
    )
    x *= 0.85 + 0.15 * np.sin(2 * np.pi * 12 * t)
    # periodic noise crackle (circular filtering keeps it seamless)
    nz = noise(len(t))
    spec = np.fft.rfft(nz)
    f = np.fft.rfftfreq(len(t), 1 / SR)
    spec *= ((f > 2500) & (f < 8000)).astype(float)
    crackle = np.fft.irfft(spec, len(t))
    crackle /= np.max(np.abs(crackle))
    x += 0.08 * crackle * lfo
    x = x - np.mean(x)
    return x / np.max(np.abs(x)) * 0.6


def sfx_slow_frost():
    d = 0.9
    n = int(d * SR)
    out = np.zeros(n)
    # icy whoosh
    wh = bp(noise(n), 2500, 9000) * env_adsr(n, 0.08, 0.15, 0.3, 0.5) * 0.35
    out += wh
    # crystal sparkles
    for i in range(9):
        f = midi(rng.choice([88, 91, 93, 95, 96, 98, 100]))
        st = 0.02 + i * 0.06 + rng.uniform(0, 0.03)
        place(out, bell(f, 0.5, tau=0.12, amp=0.25 + 0.15 * rng.random()), st)
    # low frozen "crunch"
    cr = lp(noise(n), 1200) * exp_env(n, 0.03) * 0.5
    out += cr
    return finish(simple_reverb(out, 1.0, 0.3, 0.3), 0.7)


def sfx_buff():
    d = 1.1
    n = int(d * SR)
    out = np.zeros(n)
    notes = [72, 76, 79, 84, 88]  # C major arpeggio upwards
    for i, m in enumerate(notes):
        place(out, bell(midi(m), 0.8, tau=0.3, amp=0.5), i * 0.07)
    # warm pad underneath
    t = t_axis(d)
    pad = sum(np.sin(2 * np.pi * midi(m) * t) for m in (60, 64, 67)) / 3
    out += pad * env_adsr(n, 0.08, 0.2, 0.4, 0.6) * 0.35
    for i in range(10):
        place(out, bell(midi(rng.choice([96, 100, 103, 108])), 0.3, tau=0.06, amp=0.12), 0.15 + rng.uniform(0, 0.6))
    return finish(simple_reverb(out, 1.4, 0.3, 0.4), 0.7)


def sfx_hit():
    d = 0.18
    n = int(d * SR)
    x = lp(noise(n), 3500) * exp_env(n, 0.025)
    x += np.sin(sweep_phase(320, 90, n)) * exp_env(n, 0.04) * 0.9
    x += hp(noise(n), 4000) * exp_env(n, 0.003) * 0.4
    return finish(np.tanh(x * 1.5), 0.7)


def sfx_enemy_die():
    d = 0.5
    n = int(d * SR)
    ph = sweep_phase(600, 80, n)
    x = (0.6 * square(ph, 0.35) + 0.4 * np.sin(ph)) * exp_env(n, 0.12)
    x = lp(x, 3000)
    x += lp(noise(n), 1800) * exp_env(n, 0.06) * 0.7
    pop = np.sin(sweep_phase(900, 300, n)) * exp_env(n, 0.015) * 0.6
    return finish(np.tanh((x + pop) * 1.3), 0.75)


def sfx_coin():
    d = 0.45
    n = int(d * SR)
    out = np.zeros(n)
    for st, m in ((0.0, 83), (0.07, 88)):
        nn = int(0.38 * SR)
        t = np.arange(nn) / SR
        tone = (square(2 * np.pi * midi(m) * t, 0.5) * 0.3 + np.sin(2 * np.pi * midi(m) * t)) * np.exp(-t / 0.09)
        place(out, lp(tone, 6000) * 0.6, st)
    return finish(out, 0.55)


def sfx_build():
    d = 0.6
    n = int(d * SR)
    out = np.zeros(n)
    thud = np.sin(sweep_phase(140, 55, n)) * exp_env(n, 0.08) + lp(noise(n), 900) * exp_env(n, 0.04) * 0.8
    out += thud
    # metallic clank partials
    for st in (0.06, 0.16):
        nn = int(0.4 * SR)
        t = np.arange(nn) / SR
        f0 = 520 if st < 0.1 else 690
        cl = sum(g * np.sin(2 * np.pi * f0 * r * t) for r, g in ((1, 1), (2.41, 0.6), (3.87, 0.4), (5.3, 0.25)))
        cl *= np.exp(-t / 0.07) * 0.35
        cl += hp(noise(nn), 2500) * np.exp(-t / 0.01) * 0.3
        place(out, cl, st)
    return finish(simple_reverb(np.tanh(out * 1.2), 0.7, 0.15, 0.15), 0.8)


def sfx_upgrade():
    d = 0.95
    n = int(d * SR)
    out = np.zeros(n)
    notes = [60, 64, 67, 72, 76, 79]
    for i, m in enumerate(notes):
        nn = int(0.35 * SR)
        t = np.arange(nn) / SR
        f = midi(m)
        tone = 0.5 * square(2 * np.pi * f * t, 0.25) + 0.5 * np.sin(2 * np.pi * f * t)
        tone = lp(tone, 5000) * np.exp(-t / 0.12) * 0.45
        place(out, tone, i * 0.065)
    sw = bp(noise(n), 1500, 7000) * env_adsr(n, 0.3, 0.05, 0.0, 0.3) * 0.15
    out += sw
    place(out, bell(midi(84), 0.6, 0.3, 0.4), 0.4)
    return finish(simple_reverb(out, 1.0, 0.25, 0.3), 0.75)


def sfx_wave_start():
    d = 2.0
    n = int(d * SR)
    out = np.zeros(n)
    t = t_axis(d)

    def brass(m, st, dur, amp):
        nn = int(dur * SR)
        tt = np.arange(nn) / SR
        f = midi(m)
        vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * tt) * np.clip(tt / 0.3, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * vib) / SR
        tone = saw(ph) + 0.6 * saw(ph * 1.005)
        cutoff_env = env_adsr(nn, 0.06, 0.2, 0.6, 0.25)
        filt = np.zeros(nn)
        # crude moving filter: blend two filtered copies
        filt = lp(tone, 900) * (1 - cutoff_env) + lp(tone, 3200) * cutoff_env
        place(out, filt * env_adsr(nn, 0.03, 0.1, 0.8, 0.3) * amp, st)

    # fanfare: short-short-long (D minor-ish heroic)
    brass(62, 0.00, 0.18, 0.25); brass(69, 0.00, 0.18, 0.2)
    brass(62, 0.20, 0.18, 0.25); brass(69, 0.20, 0.18, 0.2)
    for m in (62, 66, 69, 74):
        brass(m, 0.42, 1.3, 0.2)
    # war drum hits
    for st in (0.0, 0.2, 0.42):
        nn = int(0.6 * SR)
        drum = np.sin(sweep_phase(110, 50, nn)) * exp_env(nn, 0.15) + lp(noise(nn), 600) * exp_env(nn, 0.05) * 0.5
        place(out, drum * 0.8, st)
    cym = hp(noise(n), 5000) * np.exp(-np.maximum(t - 0.42, 0) / 0.5) * (t >= 0.42) * 0.15
    out += cym
    return finish(simple_reverb(out, 1.6, 0.25, 0.45), 0.8)


def sfx_base_damage():
    d = 0.8
    n = int(d * SR)
    t = t_axis(d)
    boom = np.sin(sweep_phase(120, 35, n)) * exp_env(n, 0.2)
    crunch = lp(noise(n), 1500) * exp_env(n, 0.08) * 0.8
    # dissonant alarm buzz (minor second)
    buzz = (saw(2 * np.pi * 233 * t) + saw(2 * np.pi * 247 * t)) * 0.18
    buzz = lp(buzz, 2000) * env_adsr(n, 0.01, 0.05, 0.6, 0.35) * (0.6 + 0.4 * square(2 * np.pi * 9 * t))
    x = np.tanh((boom + crunch + buzz) * 1.4)
    return finish(simple_reverb(x, 0.8, 0.18, 0.2), 0.85)


def sfx_sell():
    d = 0.7
    n = int(d * SR)
    out = np.zeros(n)
    c = sfx_coin()
    for i in range(4):
        place(out, c * (0.9 - i * 0.15), i * 0.08)
    return finish(out, 0.6)


def sfx_error():
    d = 0.32
    n = int(d * SR)
    out = np.zeros(n)
    for st in (0.0, 0.15):
        nn = int(0.13 * SR)
        tt = np.arange(nn) / SR
        tone = lp(square(2 * np.pi * 150 * tt) * 0.5 + saw(2 * np.pi * 151.5 * tt) * 0.5, 1400)
        place(out, tone * env_adsr(nn, 0.005, 0.02, 0.8, 0.03), st)
    return finish(out, 0.55)


# ---------------------------------------------------------------- BGM
def render_bgm():
    """~77 s seamless stereo loop, 100 BPM, D minor, strategic/adventurous."""
    bpm = 100
    beat = 60 / bpm
    bar = beat * 4
    bars = 32
    total = bars * bar
    tail = 3.0
    n = int((total + tail) * SR)
    L = np.zeros(n)
    R = np.zeros(n)

    def add(x, st, pan=0.0, gain=1.0):
        gl = np.sqrt(0.5 * (1 - pan)) * gain
        gr = np.sqrt(0.5 * (1 + pan)) * gain
        place(L, x * gl, st)
        place(R, x * gr, st)

    # Dm - Bb - F - C | Dm - Gm - Bb - A  (x2 per section)
    progA = [[50, 57, 62, 65], [46, 53, 58, 62], [41, 48, 57, 60], [48, 55, 60, 64]]
    progB = [[50, 57, 62, 65], [43, 50, 58, 62], [46, 53, 58, 62], [45, 52, 57, 61]]
    chords = (progA + progB) * 4  # 32 bars

    # --- pad (detuned saws, low passed, slow attack)
    for b, ch in enumerate(chords):
        st = b * bar
        nn = int((bar + 0.8) * SR)
        tt = np.arange(nn) / SR
        pad = np.zeros(nn)
        for m in ch[1:]:
            f = midi(m)
            for det in (-0.12, 0.0, 0.12):
                pad += saw(2 * np.pi * f * 2 ** (det / 12) * tt + rng.uniform(0, 6.28))
        pad = lp(pad / 9, 1100, 2) * env_adsr(nn, 0.5, 0.3, 0.8, 0.8)
        add(pad, st, -0.25, 0.22)
        add(pad, st + 0.012, 0.25, 0.22)

    # --- bass: root on 8ths with a little rhythm
    bass_pat = [1, 0, 1, 1, 0, 1, 1, 0]
    for b, ch in enumerate(chords):
        f = midi(ch[0] - 12)
        for i, hit in enumerate(bass_pat):
            if not hit:
                continue
            st = b * bar + i * beat / 2
            nn = int(beat / 2 * 0.95 * SR)
            tt = np.arange(nn) / SR
            tone = np.sin(2 * np.pi * f * tt) + 0.35 * lp(square(2 * np.pi * f * tt), 700)
            add(tone * env_adsr(nn, 0.004, 0.08, 0.6, 0.04), st, 0, 0.32)

    # --- arpeggio pluck (16ths), sections 2..4
    arp_order = [1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2, 1, 3, 2, 3]
    for b, ch in enumerate(chords):
        if b < 8:
            continue
        for i, idx in enumerate(arp_order):
            st = b * bar + i * beat / 4
            m = ch[idx] + 12
            nn = int(0.25 * SR)
            tt = np.arange(nn) / SR
            f = midi(m)
            pl = (square(2 * np.pi * f * tt, 0.3) * 0.4 + np.sin(2 * np.pi * f * tt)) * np.exp(-tt / 0.07)
            add(lp(pl, 3500), st, 0.35 if i % 2 else -0.35, 0.08)

    # --- lead melody in bars 16..31 (D minor pentatonic-ish motif)
    motif = [  # (beat offset, length beats, midi)
        (0, 1.5, 74), (1.5, 0.5, 72), (2, 1, 69), (3, 1, 72),
        (4, 1.5, 74), (5.5, 0.5, 77), (6, 2, 76),
        (8, 1.5, 77), (9.5, 0.5, 76), (10, 1, 74), (11, 1, 72),
        (12, 1, 69), (13, 1, 72), (14, 2, 73),
    ]
    for rep in range(4):
        base_bar = 16 + rep * 4
        if rep == 2:
            continue  # breathing room
        for off, ln, m in motif:
            st = base_bar * bar + off * beat
            dur = ln * beat
            nn = int((dur + 0.3) * SR)
            tt = np.arange(nn) / SR
            f = midi(m)
            vib = 1 + 0.005 * np.sin(2 * np.pi * 5 * tt) * np.clip((tt - 0.15) / 0.3, 0, 1)
            ph = 2 * np.pi * np.cumsum(f * vib) / SR
            tone = 0.6 * np.sin(ph) + 0.25 * np.sin(2 * ph) + 0.15 * saw(ph)
            tone = lp(tone, 2800) * env_adsr(nn, 0.03, 0.15, 0.7, 0.3)
            add(tone, st, 0.1, 0.17)

    # --- drums (soft, from bar 4)
    def kick():
        nn = int(0.4 * SR)
        return np.sin(sweep_phase(120, 45, nn)) * exp_env(nn, 0.1) + lp(noise(nn), 300) * exp_env(nn, 0.01) * 0.3

    def snare():
        nn = int(0.3 * SR)
        return bp(noise(nn), 1200, 7000) * exp_env(nn, 0.06) * 0.8 + np.sin(sweep_phase(220, 160, nn)) * exp_env(nn, 0.04) * 0.5

    def hat():
        nn = int(0.08 * SR)
        return hp(noise(nn), 7000) * exp_env(nn, 0.015)

    K, S, H = kick(), snare(), hat()
    for b in range(4, bars):
        for i in range(8):
            st = b * bar + i * beat / 2
            if i in (0, 3, 4) or (i == 7 and b % 4 == 3):
                add(K, st, 0, 0.45)
            if i in (2, 6):
                add(S, st, 0.05, 0.22)
            add(H, st, -0.3 if i % 2 else 0.3, 0.07 if i % 2 else 0.11)
        if b % 8 == 7:  # small tom fill
            for j, f in enumerate((180, 150, 120, 95)):
                nn = int(0.25 * SR)
                tom = np.sin(sweep_phase(f, f * 0.6, nn)) * exp_env(nn, 0.08)
                add(tom, b * bar + 3 * beat + j * beat / 4, -0.4 + j * 0.25, 0.3)

    # --- reverb + loop wrap
    Lw = simple_reverb(L, 2.0, 0.22, 0.6, seed=11)
    Rw = simple_reverb(R, 2.0, 0.22, 0.6, seed=12)
    N = int(total * SR)
    for ch in (Lw, Rw):
        ch[: n - N] += ch[N:]
    st = np.stack([Lw[:N], Rw[:N]], axis=1)
    st -= st.mean(axis=0)
    # gentle glue compression (soft clip) and normalise
    st = np.tanh(st / np.max(np.abs(st)) * 1.3)
    st = st / np.max(np.abs(st)) * 0.85
    return st


# ---------------------------------------------------------------- main
SFX = {
    "SFX_CannonShoot": sfx_cannon_shoot,
    "SFX_LaserStart": sfx_laser_start,
    "SFX_LaserLoop": sfx_laser_loop,
    "SFX_SlowFrost": sfx_slow_frost,
    "SFX_Buff": sfx_buff,
    "SFX_Hit": sfx_hit,
    "SFX_EnemyDie": sfx_enemy_die,
    "SFX_Coin": sfx_coin,
    "SFX_Build": sfx_build,
    "SFX_Upgrade": sfx_upgrade,
    "SFX_Sell": sfx_sell,
    "SFX_WaveStart": sfx_wave_start,
    "SFX_BaseDamage": sfx_base_damage,
    "SFX_Error": sfx_error,
}


def main(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for name, fn in SFX.items():
        write_wav(os.path.join(out_dir, name + ".wav"), fn())
        print("wrote", name)
    bgm = render_bgm()
    tmp = os.path.join(out_dir, "_bgm_tmp.wav")
    wavfile.write(tmp, SR, (np.clip(bgm, -1, 1) * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-c:a", "libvorbis", "-q:a", "5",
                    os.path.join(out_dir, "BGM_Main.ogg")], check=True)
    os.remove(tmp)
    print("wrote BGM_Main.ogg")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out")
