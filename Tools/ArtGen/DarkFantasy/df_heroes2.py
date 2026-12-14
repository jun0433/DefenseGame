"""Animated defenders: heavy gunner, arcane mage, frost witch, priest.

Each hero = body frames (idle x4, attack x3, drawn without the weapon) + a weapon part
(normal / firing) that Unity rotates toward the target around the grip point.
All coordinates use the same -1..1 box as the tower sprite (y down)."""
from df_engine import E, C, R, P, L, mir, star

IDLE_DY = [0.0, 0.02, 0.04, 0.02]          # breathing: upper body sinks a little

def sh(shape, dx, dy):
    k = shape[0]
    if k == 'poly': return ('poly', [(x + dx, y + dy) for x, y in shape[1]])
    if k == 'ellipse': return ('ellipse', shape[1] + dx, shape[2] + dy, shape[3], shape[4])
    if k == 'rect': return ('rect', shape[1] + dx, shape[2] + dy, shape[3] + dx, shape[4] + dy)
    if k == 'line': return ('line', shape[1] + dx, shape[2] + dy, shape[3] + dx, shape[4] + dy, shape[5])
def move(items, dx, dy): return [(sh(it[0], dx, dy),) + tuple(it[1:]) for it in items]

def pad(lv):
    if lv == 1: return [(E(0, 0.78, 0.56, 0.14), 'wood'), (E(0, 0.74, 0.56, 0.14), 'wood')]
    out = [(E(0, 0.79, 0.6, 0.15), 'slate'), (R(-0.6, 0.73, 0.6, 0.79), 'slate'), (E(0, 0.73, 0.6, 0.15), 'stone')]
    if lv >= 3: out += [(E(0, 0.73, 0.6, 0.15), 'gold', ['flat']), (E(0, 0.73, 0.52, 0.11), 'stone', ['flat'])]
    return out

def eyes(x, y, mat='inkm', gap=0.11):
    return [(E(x, y, 0.028, 0.04), mat, ['flat']), (E(x + gap, y, 0.028, 0.04), mat, ['flat'])]

# ======================================================================= heavy gunner (Tower01)
def gunner_body(lv, dy=0.0, lean=0.0, extra=0.0):
    legs = [(E(-0.2, 0.68, 0.15, 0.07), 'iron'), (E(0.18, 0.68, 0.15, 0.07), 'iron'),
            (R(-0.28, 0.4, -0.1, 0.66), 'cloth'), (R(0.08, 0.4, 0.26, 0.66), 'cloth')]
    armor = 'furb' if lv == 1 else 'iron'
    torso = [(P((-0.42, -0.1), (0.38, -0.1), (0.42, 0.46), (-0.44, 0.46)), armor),
             (R(-0.44, 0.32, 0.42, 0.4), 'wood', ['flat']), (R(-0.06, 0.31, 0.06, 0.41), 'gold', ['flat'])]
    if lv >= 2:
        torso += [(L(-0.36, -0.06, 0.3, 0.4, 0.07), 'wood', ['flat'])] + [(C(-0.36 + i * 0.13, -0.06 + i * 0.09, 0.03), 'gold', ['flat']) for i in range(6)]
        torso += [(E(-0.4, -0.06, 0.18, 0.12), 'iron'), (E(0.36, -0.06, 0.18, 0.12), 'gold' if lv >= 3 else 'iron')]
    head = [(C(0.02, -0.3, 0.2), 'skin'), (P((-0.14, -0.2), (0.2, -0.2), (0.16, -0.06), (-0.1, -0.06)), 'beard'), *eyes(0.0, -0.31)]
    helm = 'gold' if lv >= 3 else 'iron'
    head += [(P((-0.24, -0.38), (-0.18, -0.58), (0.02, -0.64), (0.22, -0.58), (0.28, -0.38)), helm), (E(0.02, -0.38, 0.34, 0.07), helm)]
    if lv >= 3: head.append((P((0.0, -0.62), (-0.14, -0.9), (-0.34, -0.74), (-0.06, -0.6)), 'plume'))
    up = move(torso, lean, dy); hd = move(head, lean * 1.3, dy * 1.3)
    return dict(layers=[pad(lv), legs, up, hd])

def gunner_weapon(lv, fire=False):
    k = 1 + 0.08 * (lv - 1)
    g = [(P((-0.36, 0.02), (-0.12, -0.02), (-0.12, 0.2), (-0.32, 0.22)), 'wood'),
         (R(-0.16, -0.12 * k, 0.6, 0.12 * k), 'iron'), (R(0.56, -0.16 * k, 0.7, 0.16 * k), 'iron'),
         (E(0.7, 0, 0.04, 0.11 * k), 'inkm', ['flat'])]
    if lv >= 2: g += [(R(0.2, -0.13 * k, 0.26, 0.13 * k), 'gold', ['flat'])]
    if lv >= 3: g += [(R(0.44, -0.13 * k, 0.5, 0.13 * k), 'gold', ['flat']), (R(-0.04, -0.2 * k, 0.04, -0.12 * k), 'iron')]
    hands = [(C(-0.04, 0.12, 0.09), 'iron' if lv >= 2 else 'wood'), (C(0.34, 0.12, 0.08), 'iron' if lv >= 2 else 'wood')]
    layers = [g, hands]
    if fire: layers.append([(star(8, 0.24, 0.1, 0.84, 0), 'amber'), (star(8, 0.14, 0.06, 0.82, 0), 'glowY', ['flat'])])
    return dict(layers=[move(l, 0, 0.12) for l in layers])   # carried at chest height

# ======================================================================= arcane mage (Tower02)
def mage_body(lv, dy=0.0, lean=0.0, extra=0.0):
    f = extra
    robe = [(P((-0.3, -0.12), (0.26, -0.12), (0.42 + f, 0.68), (-0.46 - f, 0.68)), 'robeT'),
            (P((-0.06, -0.1), (0.06, -0.1), (0.1, 0.68), (-0.1, 0.68)), 'teal', ['flat'])]
    if lv >= 2: robe.append((R(-0.46 - f, 0.6, 0.42 + f, 0.66), 'gold', ['flat']))
    if lv >= 3: robe = [(P((-0.3, -0.1), (-0.64 - f * 1.5, 0.62), (-0.36, 0.6)), 'red')] + robe
    head = [(C(0.0, -0.3, 0.2), 'skin'), (P((-0.16, -0.22), (0.2, -0.22), (0.12, 0.12), (0.02, 0.2), (-0.1, 0.1)), 'hair'), *eyes(-0.02, -0.32)]
    tip = -1.0 if lv >= 2 else -0.94
    head += [(P((-0.36, -0.36), (0.34, -0.36), (0.06 - f, tip), (-0.06, -0.7)), 'robeT'), (E(0, -0.36, 0.38, 0.08), 'robeT')]
    if lv >= 2: head.append((R(-0.2, -0.5, 0.18, -0.44), 'gold', ['flat']))
    return dict(layers=[pad(lv), move(robe[:], lean * 0.3, 0), move(head, lean, dy)])

def mage_weapon(lv, fire=False):
    k = 0.85 + 0.1 * lv; cx, cy = 0.6, 0.1
    w = [(L(-0.3, 0.1, 0.48, 0.1, 0.07), 'wood'),
         (P((0.44, 0.1), (0.5, -0.04), (0.56, 0.1)), 'gold' if lv >= 2 else 'iron'), (P((0.44, 0.1), (0.5, 0.24), (0.56, 0.1)), 'gold' if lv >= 2 else 'iron')]
    gem = [(P((cx - 0.08 * k, cy), (cx + 0.08 * k, cy - 0.14 * k), (cx + 0.3 * k, cy), (cx + 0.08 * k, cy + 0.14 * k)), 'white' if fire else 'glowC'),
           (P((cx - 0.08 * k, cy), (cx + 0.08 * k, cy - 0.14 * k), (cx + 0.08 * k, cy)), 'teal', ['flat'])]
    hand = [(C(0.12, 0.12, 0.08), 'skin')]
    layers = [w, gem, hand]
    if fire: layers.insert(0, [(star(6, 0.3, 0.1, cx + 0.12, cy), 'teal'), (star(6, 0.2, 0.07, cx + 0.12, cy, a0=0.3), 'glowC', ['flat'])])
    return dict(layers=layers)

# ======================================================================= frost witch (Tower03)
# Reads apart from the arcane mage: wide crooked brim hat (not a narrow cone), long silver hair instead of a beard,
# deep indigo dress with a jagged icicle hem and a frost-fur collar, and an upright crooked staff with an ice
# cluster (the mage aims a horizontal teal staff). Area attack: she lifts the staff and slams it down while her
# free hand throws frost; FrostNova (Unity) spreads a ring of ice over the slow area at the slam.
def icicle_hem(x0, x1, y, n, depth, f=0.0):
    pts = [(x0, y - 0.06)]
    for i in range(n):
        xa = x0 + (x1 - x0) * i / n; xb = x0 + (x1 - x0) * (i + 0.5) / n
        pts += [(xa, y), (xb, y + depth * (1.0 if i % 2 == 0 else 0.6) + f * 0.04)]
    return pts + [(x1, y), (x1, y - 0.06)]

def witch_body(lv, dy=0.0, lean=0.0, extra=0.0):
    a = extra                                    # 0..1 casting: free hand thrown forward-up, dress flares
    f = 0.08 * a
    hem = icicle_hem(-0.48 - f, 0.44 + f, 0.62, 7, 0.1, a)
    dress = [(P((-0.26, -0.14), (0.24, -0.14), (0.44 + f, 0.62), *reversed(hem[1:-1]), (-0.48 - f, 0.62)), 'robeW'),
             (P((-0.07, -0.1), (0.07, -0.1), (0.12, 0.6), (-0.12, 0.6)), 'icedk', ['flat']),
             (P(*icicle_hem(-0.36 - f, 0.34 + f, 0.56, 6, 0.07, a)), 'frost', ['flat'])]
    if lv >= 2: dress.append((R(-0.3, 0.16, 0.3, 0.22), 'steel', ['flat']))
    if lv >= 3:
        dress = [(P((-0.24, -0.12), (-0.66 - f * 1.6, 0.66), (-0.4, 0.58), (-0.3, 0.68)), 'icedk')] + dress
        dress.append((star(4, 0.07, 0.025, 0.0, 0.19), 'ice'))
    collar = [(E(0.0, -0.12, 0.3, 0.1), 'frost')]
    if lv >= 2: collar = [(E(-0.24, -0.08, 0.16, 0.11), 'frost'), (E(0.22, -0.08, 0.16, 0.11), 'frost')] + collar
    hair = [(P((-0.2, -0.36), (0.22, -0.36), (0.26, 0.04), (0.14, 0.1), (0.1, -0.18), (-0.1, -0.18), (-0.14, 0.1), (-0.26, 0.04)), 'hairW')]
    face = [(E(0.0, -0.28, 0.16, 0.18), 'skinP'), *eyes(-0.06, -0.29, 'inkm', 0.12), (E(0.0, -0.18, 0.04, 0.015), 'plum', ['flat'])]
    bangs = [(P((-0.17, -0.42), (0.18, -0.42), (0.14, -0.32), (0.04, -0.36), (-0.06, -0.31), (-0.15, -0.34)), 'hairW', ['flat'])]
    hb = 'gold' if lv >= 3 else ('steel' if lv >= 2 else 'icedk')
    hat = [(E(0.0, -0.44, 0.5, 0.1), 'robeW'),
           # tip kept at -0.84 or lower: with the outline and the idle/cast bob it must stay inside the 256px canvas
           (P((-0.26, -0.46), (0.24, -0.46), (0.14, -0.64), (0.02, -0.76), (-0.18 - 0.6 * f, -0.84), (-0.36 - f, -0.79), (-0.12, -0.7)), 'robeW'),
           (P((-0.25, -0.5), (0.24, -0.5), (0.22, -0.56), (-0.23, -0.56)), hb, ['flat'])]
    if lv >= 2: hat.append((star(6, 0.07, 0.03, 0.12, -0.53), 'ice'))
    if lv >= 3: hat += [(P((x - 0.04, -0.56), (x, -0.68 - 0.04 * (i % 2)), (x + 0.04, -0.56)), 'ice') for i, x in enumerate((-0.16, -0.06, 0.04))]
    # free (left) hand: rests at the side, thrown forward-up with a frost orb while casting
    hx, hy = -0.36 - 0.12 * a, 0.12 - 0.5 * a
    arm = [(L(-0.22, -0.06, hx, hy, 0.12), 'robeW'), (C(hx, hy, 0.075), 'skinP')]
    head = hair + face + bangs + hat
    layers = [pad(lv), dress, move(arm, lean * 0.6, dy * 0.6), move(collar, lean * 0.6, dy * 0.6), move(head, lean, dy)]   # free arm behind collar and hair
    if a > 0.3:
        orb = [(star(6, 0.1 + 0.08 * a, 0.04, hx - 0.02, hy - 0.12, a0=0.2), 'ice'), (C(hx - 0.02, hy - 0.12, 0.035), 'white', ['flat'])]
        layers.append(orb)
    return dict(layers=layers)

def witch_weapon(lv, fire=False):
    wood = 'wood' if lv == 1 else 'iron'
    k = 0.9 + 0.1 * lv; cy = -0.66
    staff = [(L(0.0, 0.6, 0.02, -0.5, 0.065), wood),
             (P((0.02, -0.48), (0.16, -0.62), (0.14, -0.8), (0.0, -0.86), (-0.1, -0.78), (-0.04, -0.74), (0.06, -0.76), (0.08, -0.64), (-0.03, -0.52)), wood)]
    if lv >= 2: staff += [(R(-0.04, -0.42, 0.06, -0.36), 'steel', ['flat']), (R(-0.04, 0.3, 0.05, 0.35), 'steel', ['flat'])]
    if lv >= 3: staff += [(R(-0.045, -0.3, 0.065, -0.25), 'gold', ['flat'])]
    shard = lambda x, y, w, h, t: P((x - w, y), (x + t, y - h), (x + w, y), (x, y + h * 0.3))
    cryst = [(shard(0.03, cy + 0.04, 0.06 * k, 0.24 * k, 0.0), 'ice'),
             (shard(-0.09 * k, cy + 0.1, 0.05 * k, 0.15 * k, -0.1), 'ice'), (shard(0.15 * k, cy + 0.1, 0.05 * k, 0.15 * k, 0.1), 'ice')]
    layers = [staff, cryst, [(C(0.0, 0.08, 0.08), 'skinP')]]
    if fire:
        r = 0.26 + 0.02 * lv
        layers.insert(0, [(star(8, r, r * 0.3, 0.02, cy + 0.02), 'icedk'), (star(8, r * 0.7, r * 0.22, 0.02, cy + 0.02, a0=0.2), 'ice', ['flat'])] + [(star(6, 0.05, 0.02, 0.02 + 0.3 * dx, cy - 0.06 + 0.2 * dy_), 'white', ['flat']) for dx, dy_ in ((-1, 0.2), (1, -0.1), (0.6, 0.9), (-0.7, -0.8))])
        layers.insert(2, [(C(0.03, cy - 0.04, 0.06), 'white', ['flat'])])
    return dict(layers=layers)

# ======================================================================= priest (Tower04)
def priest_body(lv, dy=0.0, lean=0.0, extra=0.0):
    a = extra                                    # 0..1 arm raised (casting)
    robe = [(P((-0.3, -0.12), (0.28, -0.12), (0.44, 0.68), (-0.46, 0.68)), 'bone'),
            (P((-0.08, -0.1), (0.08, -0.1), (0.12, 0.68), (-0.12, 0.68)), 'red'),
            (star(4, 0.08, 0.03, 0.0, 0.2), 'gold', ['flat'])]
    if lv >= 2: robe.append((R(-0.46, 0.6, 0.44, 0.66), 'gold', ['flat']))
    if lv >= 3: robe = [(P((-0.3, -0.1), (-0.62, 0.62), (-0.34, 0.6)), 'gold')] + robe
    ax, ay = -0.32 - 0.22 * a, 0.1 - 0.62 * a
    arm = [(L(-0.26, -0.06, ax, ay, 0.13), 'bone'), (C(ax, ay, 0.08), 'skin')]
    head = [(C(0.0, -0.3, 0.19), 'skin'), *eyes(-0.02, -0.31)]
    head += [(P((-0.2, -0.4), (0.2, -0.4), (0.16, -0.7), (0.0, -0.82), (-0.16, -0.7)), 'bone'),
             (R(-0.02, -0.72, 0.02, -0.46), 'gold', ['flat']), (R(-0.09, -0.64, 0.09, -0.6), 'gold', ['flat'])]
    layers = [pad(lv), robe, move(head, lean, dy), arm]
    if a > 0.5:
        layers.insert(1, [(E(0.0, -0.9, 0.3, 0.08), 'gold')])
        layers.append([(star(4, 0.09, 0.03, ax - 0.12, ay - 0.14), 'glowY', ['flat']), (star(4, 0.07, 0.02, ax + 0.14, ay - 0.06), 'glowY', ['flat'])])
    return dict(layers=layers)

def priest_weapon(lv, fire=False):
    r = 0.14 + 0.02 * lv
    w = [(L(0.0, 0.62, 0.0, -0.52, 0.06), 'wood' if lv == 1 else 'gold'),
         (star(8, r * (1.5 if fire else 1.0), r * 0.55, 0.0, -0.62), 'glowY' if fire else 'gold'), (C(0.0, -0.62, r * 0.45), 'white' if fire else 'amber')]
    return dict(layers=[w, [(C(0.0, 0.08, 0.08), 'skin')]])

HEROES2 = {
    # tower: body fn, weapon fn, attach point on body, grip point in weapon drawing, muzzle/tip in weapon drawing,
    #        aims at target, attack poses [(dy, lean, extra)] x3, weapon kick (x) and optional lift (y, + down) per attack frame,
    #        cosmetic attack interval (0 = only real attacks), cosmeticNeedsTarget (only cast with an enemy in range),
    #        nova = ground ring sprite spread over the tower range on each attack (FrostNova component)
    'Tower01': dict(body=gunner_body, weapon=gunner_weapon, attach=(0.0, 0.2), grip=(0.0, 0.2), tip=(0.74, 0.12), aims=True,
                    poses=[(0.0, -0.03, 0), (0.0, -0.08, 0), (0.0, -0.04, 0)], kick=[-0.04, -0.12, -0.05], cosmetic=0.0),
    'Tower02': dict(body=mage_body, weapon=mage_weapon, attach=(0.12, 0.1), grip=(0.12, 0.1), tip=(0.84, 0.1), aims=True,
                    poses=[(0.0, -0.02, 0.06), (0.0, 0.02, 0.12), (0.0, 0.0, 0.06)], kick=[0.0, 0.04, 0.02], cosmetic=0.0),
    'Tower03': dict(body=witch_body, weapon=witch_weapon, attach=(0.42, 0.12), grip=(0.0, 0.08), tip=(0.02, -0.7), aims=False,
                    poses=[(0.0, 0.0, 0.45), (-0.03, 0.0, 1.0), (0.02, 0.0, 0.75)], kick=[0.0, 0.0, 0.0], lift=[-0.1, -0.16, 0.03],
                    cosmetic=1.6, cosmeticNeedsTarget=True, nova='Assets/Textures/Effect/FrostNova.png'),
    'Tower04': dict(body=priest_body, weapon=priest_weapon, attach=(0.42, 0.1), grip=(0.0, 0.08), tip=(0.0, -0.62), aims=False,
                    poses=[(0.0, 0.0, 0.5), (-0.02, 0.0, 1.0), (-0.01, 0.0, 1.0)], kick=[0.0, 0.0, 0.0], cosmetic=3.0),
}
