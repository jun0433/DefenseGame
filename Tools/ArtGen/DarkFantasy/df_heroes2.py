"""Animated defenders: heavy gunner, arcane mage, frost crossbowman, priest.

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

# ======================================================================= frost crossbowman (Tower03)
def xbow_body(lv, dy=0.0, lean=0.0, extra=0.0):
    legs = [(E(-0.18, 0.68, 0.13, 0.07), 'wood'), (E(0.16, 0.68, 0.13, 0.07), 'wood'),
            (R(-0.24, 0.4, -0.1, 0.66), 'cloth'), (R(0.06, 0.4, 0.2, 0.66), 'cloth')]
    cape = [(P((-0.3, -0.1), (-0.6 - extra, 0.6), (-0.2, 0.56)), 'blue')] if lv >= 3 else []
    torso = [(P((-0.32, -0.12), (0.3, -0.12), (0.36, 0.46), (-0.38, 0.46)), 'cloak'),
             (R(-0.38, 0.3, 0.36, 0.36), 'wood', ['flat']), (P((-0.3, -0.12), (0.28, -0.12), (0.2, 0.04), (-0.22, 0.04)), 'icedk')]
    if lv >= 2: torso.append((P((-0.34, -0.14), (0.32, -0.14), (0.26, -0.02), (-0.28, -0.02)), 'white'))
    if lv >= 3: torso.append((C(0.0, -0.06, 0.05), 'gold', ['flat']))
    head = [(P((-0.26, -0.18), (-0.24, -0.52), (0.02, -0.68), (0.26, -0.5), (0.28, -0.18)), 'cloak'),
            (C(0.04, -0.3, 0.15), 'skin'), (P((-0.1, -0.44), (0.2, -0.44), (0.22, -0.34), (-0.12, -0.34)), 'cloak', ['flat']),
            *eyes(0.0, -0.3, 'inkm', 0.1), (P((-0.08, -0.2), (0.18, -0.2), (0.14, -0.1), (-0.06, -0.1)), 'icedk', ['flat'])]
    return dict(layers=[pad(lv), legs, move(cape + torso, lean, dy), move(head, lean * 1.2, dy * 1.2)])

def xbow_weapon(lv, fire=False):
    arm = 'gold' if lv >= 3 else 'steel'
    bx = 0.4
    w = [(R(-0.24, -0.05, 0.5, 0.05), 'wood'), (P((-0.24, -0.05), (-0.1, -0.05), (-0.14, 0.18), (-0.3, 0.16)), 'wood'),
         (L(bx - 0.04, -0.36, bx + 0.06, 0.0, 0.06), arm), (L(bx + 0.06, 0.0, bx - 0.04, 0.36, 0.06), arm)]
    if fire:
        w += [(L(bx - 0.04, -0.34, bx + 0.02, 0.0, 0.02), 'bone', ['flat']), (L(bx + 0.02, 0.0, bx - 0.04, 0.34, 0.02), 'bone', ['flat'])]
    else:
        w += [(L(bx - 0.04, -0.34, 0.02, 0.0, 0.02), 'bone', ['flat']), (L(0.02, 0.0, bx - 0.04, 0.34, 0.02), 'bone', ['flat']),
              (L(0.02, 0.0, 0.6, 0.0, 0.035), 'wood', ['flat']), (P((0.58, -0.06), (0.74, 0.0), (0.58, 0.06)), 'ice')]
    if lv >= 2: w.append((R(0.1, -0.06, 0.16, 0.06), 'gold', ['flat']))
    hands = [(C(-0.04, 0.08, 0.08), 'skin'), (C(0.24, 0.06, 0.07), 'skin')]
    layers = [w, hands]
    if fire: layers.append([(star(6, 0.2, 0.07, 0.72, 0), 'ice'), (C(0.72, 0, 0.05), 'white', ['flat'])])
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
    #        aims at target, attack poses [(dy, lean, extra)] x3, weapon kick per attack frame, cosmetic attack interval (0 = only real attacks)
    'Tower01': dict(body=gunner_body, weapon=gunner_weapon, attach=(0.0, 0.2), grip=(0.0, 0.2), tip=(0.74, 0.12), aims=True,
                    poses=[(0.0, -0.03, 0), (0.0, -0.08, 0), (0.0, -0.04, 0)], kick=[-0.04, -0.12, -0.05], cosmetic=0.0),
    'Tower02': dict(body=mage_body, weapon=mage_weapon, attach=(0.12, 0.1), grip=(0.12, 0.1), tip=(0.84, 0.1), aims=True,
                    poses=[(0.0, -0.02, 0.06), (0.0, 0.02, 0.12), (0.0, 0.0, 0.06)], kick=[0.0, 0.04, 0.02], cosmetic=0.0),
    'Tower03': dict(body=xbow_body, weapon=xbow_weapon, attach=(0.02, 0.08), grip=(0.02, 0.08), tip=(0.74, 0.0), aims=True,
                    poses=[(0.0, -0.02, 0.03), (0.0, -0.05, 0.06), (0.0, -0.02, 0.03)], kick=[-0.02, -0.07, -0.03], cosmetic=1.4),
    'Tower04': dict(body=priest_body, weapon=priest_weapon, attach=(0.42, 0.1), grip=(0.0, 0.08), tip=(0.0, -0.62), aims=False,
                    poses=[(0.0, 0.0, 0.5), (-0.02, 0.0, 1.0), (-0.01, 0.0, 1.0)], kick=[0.0, 0.0, 0.0], cosmetic=3.0),
}
