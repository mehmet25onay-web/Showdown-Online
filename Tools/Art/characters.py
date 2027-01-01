"""Altı oyuncu karakteri: kalın konturlu, iri elli, kısa bacaklı çizgi film maymunları.

Her karakter Body, Head, ArmL/R, LegL/R parçalarından oluşur; PawnBody bunları eklem
noktalarından oynatır. Önden bakınca +X sağdadır (karakterin solu = "L").
"""
import math

import kit
import toon
from mathutils import Matrix
from toon import Surface, circle, dense, flower, horn, loft, lump, merge, outline, solid, solids, star

SIDES = (("L", 1), ("R", -1))
REACH = 0.12   # bileğin omuzdan ne kadar dışarıda durduğu
SCALE = 0.92   # aynı karede yan yana sığsınlar


def hand(sx, x, z, skin, size=1.0):
    """Dev el: yumru avuç, üç küt parmak ve başparmak. Parmaklar önden de arkadan da görünsün diye çapraz dizilir."""
    s = size
    out = solid(lump((0.165 * s, 0.17 * s, 0.13 * s), (sx * x, -0.04, z + 0.02), skin, p=2.6), 0.028)
    for k, (dx, dy, long) in enumerate(((-0.115, 0.08, 0.115), (0.0, -0.005, 0.135), (0.115, -0.09, 0.115))):
        out += solid(lump((0.074 * s, 0.088 * s, long * s), (sx * (x + dx * s), -0.05 + dy * s, z - 0.13 * s), skin, rot=(6, sx * (-10 + 10 * k), 0), p=2.5, detail=2), 0.026)
    out += solid(lump((0.066 * s, 0.07 * s, 0.11 * s), (sx * (x - 0.1 * s), -0.2 * s, z - 0.03 * s), skin, rot=(40, sx * 24, 0), p=2.5, detail=2), 0.026)
    return out


def foot(sx, x, skin, size=1.0, toes=3):
    s = size
    out = solid(lump((0.185 * s, 0.24 * s, 0.13 * s), (sx * x, -0.05, 0.1 * s), skin, p=2.6, floor=0.0), 0.028)
    for k in range(toes):
        dx = (k - (toes - 1) / 2) * 0.145 * s
        out += solid(lump((0.074 * s, 0.11 * s, 0.085 * s), (sx * x + dx, -0.27 * s - 0.035 * (1 - abs(k - 1)), 0.075 * s), skin, p=2.5, detail=2, floor=0.0), 0.024)
    return out


def boot(sx, x, mat, sole):
    out = solid(lump((0.2, 0.3, 0.15), (sx * x, -0.1, 0.13), mat, p=2.8, floor=0.05), 0.028)
    return out + solid(lump((0.215, 0.32, 0.06), (sx * x, -0.1, 0.035), sole, p=4, floor=0.0), 0.02)


def eyes(z, y, gap, mood, brow, size=1.0, white="toon_white", raised=0.1):
    """mood: derece; artı kızgın, eksi yumuşak kaş."""
    out = []
    for _, sx in SIDES:
        out += solid(lump((0.082 * size, 0.04, 0.095 * size), (sx * gap, y, z), white, p=2.3), 0.02)
        out.append(lump((0.03 * size, 0.014, 0.046 * size), (sx * (gap - 0.018), y - 0.04, z - 0.008), toon.INK, p=2.2, detail=2))
        if brow:
            out += solid(lump((0.135 * size, 0.06, 0.046 * size), (sx * (gap + 0.01), y - 0.035, z + raised * size), brow, rot=(0, -sx * mood, -sx * 8), p=2.8), 0.02)
    return out


def teeth(surf, frame, tips, ink=0.012):
    out = []
    for x, y, w, h in tips:
        out += surf.patch(dense([(-w, 0), (w, 0), (w * 0.15, h)], 3), frame, "toon_bone", at=(x, y), ink=ink, lift=0.014, rows=2)
    return out


def assemble(body, head, arms, legs, shoulder, hip, neck):
    parts = [("Body", body, (0, 0, hip[1])), ("Head", head, (0, 0, neck))]
    parts += [(f"Arm{n}", arms[i], (SIDES[i][1] * shoulder[0], 0, shoulder[1])) for i, (n, _) in enumerate(SIDES)]
    parts += [(f"Leg{n}", legs[i], (SIDES[i][1] * hip[0], 0, hip[1])) for i, (n, _) in enumerate(SIDES)]
    everything = [o for _, objs, _ in parts for o in objs]
    toon.bake_shadow(everything)
    for o in everything:
        o.data.transform(Matrix.Scale(SCALE, 4))
    return [kit.join(objs, name, [c * SCALE for c in origin], uv=False) for name, objs, origin in parts]


def arm(sx, sleeve, fur, skin, x0=0.5, top=1.06, hand_size=1.0, cuff=None, wide=1.0, zig=(9, 0.1, 0.03)):
    """Omuzdan bileğe genişleyen kol; kürk ya da kumaş altında el."""
    w = wide
    rows = [(top, sx * x0, 0, 0.13 * w, 0.15 * w), (0.9, sx * (x0 + 0.06), 0, 0.16 * w, 0.18 * w), (0.66, sx * (x0 + 0.1), -0.01, 0.175 * w, 0.2 * w), (0.46, sx * (x0 + REACH), -0.02, 0.185 * w, 0.21 * w)]
    out = []
    if sleeve != fur:
        out += solid(loft(rows, fur, 0.1, zig=zig, seg=36, rows=10, seed=3 + sx), 0.03)
        half = [(z, x, y, a + 0.022, b + 0.022) for z, x, y, a, b in rows[:2]] + [(0.72, sx * (x0 + 0.09), -0.005, 0.195 * w, 0.222 * w)]
        out += solid(loft(half, sleeve, 0.11, bottom=0.03, seg=36, rows=8), 0.03)
    else:
        out += solid(loft(rows, fur, 0.1, zig=zig, seg=36, rows=10, seed=3 + sx), 0.03)
    return out + hand(sx, x0 + REACH, 0.35, skin, hand_size)


def leg(sx, mat, x=0.26, top=0.5, zig=(9, 0.07, 0.03), low=0.2, wide=1.0):
    return solid(loft([(top, sx * x, 0.02, 0.2 * wide, 0.22 * wide), (low, sx * x, 0.02, 0.215 * wide, 0.23 * wide)], mat, 0.08, bottom=0.02, zig=zig, seg=36, rows=5, seed=5 + sx), 0.03)


# ------------------------------------------------------------------ Karakterler

def tuggo():
    """Aksi beyaz: tek kütle kürk, turkuaz yamalı yelek."""
    fur, skin = "toon_fur_white", "toon_skin_blue"
    vest = loft([(1.12, 0, 0, 0.44, 0.36), (0.95, 0, 0, 0.55, 0.43), (0.7, 0, 0, 0.6, 0.47), (0.52, 0, 0, 0.61, 0.48)], "toon_teal", 0.08, bottom=0.03, seg=56)
    skirt = loft([(0.72, 0, 0, 0.5, 0.38), (0.42, 0, 0, 0.52, 0.4)], fur, 0.05, zig=(15, 0.12, 0.05), seg=60, rows=6, seed=8)
    s = Surface(vest)
    body = solid(vest, 0.034) + solid(skirt, 0.03)
    f, b = s.frame(0, 0.8), s.frame(180, 0.8)
    body += s.patch(dense([(-0.115, 0.3), (0.115, 0.3), (0.075, 0), (0.1, -0.3), (-0.1, -0.3), (-0.075, 0)], 6), f, fur, ink=0.018)
    square = dense([(-1, -0.9), (0.9, -1), (1, 0.95), (-0.95, 1)], 5)
    for fr, mat, at, size, roll in ((f, "toon_orange", (0.33, -0.08), 0.1, 14), (f, "toon_yellow", (-0.32, 0.1), 0.085, -18), (b, "toon_orange", (-0.2, 0.06), 0.15, 12), (b, "toon_yellow", (0.24, -0.14), 0.11, -16)):
        body += s.patch(square, fr, mat, at=at, size=size, roll=roll, ink=0.014)
        for k in range(4):  # kaba dikişler
            a = math.radians(roll + 45 + 90 * k)
            for q in (-0.4, 0.4):
                cx, cy = at[0] + size * (math.cos(a + 0.785) - q * math.sin(a + 0.785)), at[1] + size * (math.sin(a + 0.785) + q * math.cos(a + 0.785))
                dx, dy = 0.03 * math.cos(a + 0.785), 0.03 * math.sin(a + 0.785)
                body += s.stroke([(cx - dx, cy - dy), (cx + dx, cy + dy)], fr, 0.013, lift=0.016, steps=4)

    dome = loft([(1.86, 0, 0.02, 0.32, 0.3), (1.66, 0, 0, 0.45, 0.4), (1.36, 0, 0, 0.53, 0.44), (1.12, 0, 0, 0.57, 0.46)], fur, 0.16, zig=(13, 0.15, 0.05), seg=65, seed=2)
    plate = lump((0.35, 0.13, 0.27), (0, -0.4, 1.5), skin, rot=(-6, 0, 0), p=3.4)
    muzzle = lump((0.28, 0.14, 0.15), (0, -0.5, 1.38), skin, p=2.8)
    head = solid(dome, 0.036) + solid(plate, 0.026) + solid(muzzle, 0.02)
    m = Surface(muzzle, plate)
    f = m.frame(0, 1.38)
    head += m.stroke([(-0.17, -0.07), (-0.08, -0.025), (0.08, -0.025), (0.17, -0.07)], f, 0.03) + m.stroke([(-0.05, 0.085), (-0.03, 0.06)], f, 0.028) + m.stroke([(0.05, 0.085), (0.03, 0.06)], f, 0.028)
    head += teeth(m, f, ((-0.1, -0.03, 0.026, 0.05), (0.1, -0.03, 0.026, 0.05)))
    head += eyes(1.59, -0.52, 0.14, 14, fur)
    for x, tip, r in ((-0.2, (-0.44, -0.12, 2.06), 0.1), (0.0, (-0.1, -0.3, 2.2), 0.12), (0.18, (0.38, -0.14, 2.1), 0.1)):
        head += solid(horn([(x, 0.0, 1.84), (x * 1.3, -0.05, 2.0), tip], r, fur, flat=0.7), 0.028)
    d = Surface(dome)
    for a, z in ((150, 1.55), (205, 1.35), (180, 1.72), (235, 1.6), (120, 1.35)):
        fr = d.frame(a, z)
        head += d.stroke([(-0.04, 0.05), (0, -0.05), (0.03, 0.03)], fr, 0.018)
    arms = [arm(sx, fur, fur, skin, x0=0.56, wide=1.0, hand_size=1.06) for _, sx in SIDES]
    legs = [leg(sx, fur) + foot(sx, 0.27, skin) for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.5, 1.06), (0.26, 0.48), 1.16)


def rocker():
    """Öfkeli kaya: geriye savrulan dikenli saç, çivili deri yelek, sırtında şimşek."""
    fur, skin = "toon_fur_brown", "toon_skin"
    chest = loft([(1.12, 0, 0, 0.44, 0.36), (0.92, 0, 0, 0.58, 0.44), (0.68, 0, 0, 0.57, 0.44), (0.5, 0, 0, 0.54, 0.42)], "toon_black", 0.08, bottom=0.03, seg=56, p=2.9)
    belt = loft([(0.56, 0, 0, 0.555, 0.435), (0.47, 0, 0, 0.55, 0.43)], "toon_brown", 0.01, bottom=0.01, seg=56, rows=3, p=2.9)
    hips = loft([(0.5, 0, 0, 0.5, 0.39), (0.4, 0, 0, 0.47, 0.37)], "toon_denim", 0.03, bottom=0.05, seg=48, rows=4, p=2.9)
    s = Surface(chest)
    f, b = s.frame(0, 0.82), s.frame(180, 0.84)
    body = solid(chest, 0.036) + solid(belt, 0.02) + solid(hips, 0.03)
    body += solid(lump((0.085, 0.03, 0.065), (0, -0.45, 0.515), "toon_gold", p=4), 0.018)
    body += s.patch(dense([(-0.17, 0.3), (0.17, 0.3), (0.05, -0.26), (-0.05, -0.26)], 6), f, fur, ink=0.018)
    for sx in (1, -1):
        body += s.patch(dense([(0.1, 0.3), (0.27, 0.27), (0.31, 0.1), (0.2, 0.12), (0.06, -0.14)], 4), (f[0], f[1], f[2] * sx, f[3]), "toon_black", ink=0.016, lift=0.016)
        for z in (0.08, -0.04, -0.16):
            body += solid(horn([(sx * 0.33, -0.36, 0.82 + z), (sx * 0.36, -0.47, 0.82 + z)], 0.032, "toon_steel", seg=8, rows=3), 0.012)
    bolt = [(0.05, 0.3), (-0.17, -0.03), (-0.03, -0.03), (-0.09, -0.3), (0.17, 0.07), (0.03, 0.07), (0.15, 0.3)]
    body += s.patch(dense(bolt, 4), b, "toon_gold", size=0.95, ink=0.024, lift=0.01)
    for a in range(-4, 5):  # zincir
        x = a * 0.058
        body += solid(kit.ring(0.04, 0.016, (x, -0.455 - 0.015 * (1 - abs(a) / 4), 0.8 + 0.012 * a * a), "toon_steel", rot=(90, 55 * (a % 2), 0), seg=12), 0.01)

    skull = merge([lump((0.43, 0.4, 0.36), (0, 0, 1.52), fur, p=2.8), lump((0.4, 0.34, 0.22), (0, -0.08, 1.28), fur, p=2.8)], fur, 0.03, 2600)
    plate = lump((0.33, 0.13, 0.2), (0, -0.35, 1.56), skin, p=3.2)
    jaw = lump((0.32, 0.19, 0.17), (0, -0.43, 1.33), skin, p=3.2)
    head = solid(skull, 0.036) + solid(plate, 0.026) + solid(jaw, 0.026)
    m = Surface(jaw, plate)
    f = m.frame(0, 1.33)
    head += m.patch(dense([(-0.235, 0.03), (-0.1, 0.075), (0.1, 0.06), (0.245, 0.09), (0.25, -0.05), (0.1, -0.085), (-0.1, -0.075), (-0.22, -0.06)], 4), f, "toon_bone", ink=0.02)
    head += m.stroke([(-0.235, -0.02), (0, 0.0), (0.25, 0.015)], f, 0.014, lift=0.014)
    for x in (-0.14, -0.05, 0.05, 0.14):
        head += m.stroke([(x, 0.07), (x + 0.008, -0.07)], f, 0.011, lift=0.014)
    head += teeth(m, f, ((-0.19, -0.04, 0.036, 0.13), (0.2, -0.05, 0.036, 0.15)))
    head += m.stroke([(-0.06, 0.155), (-0.03, 0.125)], f, 0.034) + m.stroke([(0.06, 0.155), (0.03, 0.125)], f, 0.034)
    head += eyes(1.585, -0.47, 0.14, 24, fur)
    for i in range(7):  # sakal
        t = (i - 3) / 3
        head += solid(horn([(t * 0.3, -0.36 + 0.14 * t * t, 1.22), (t * 0.34, -0.47 + 0.16 * t * t, 1.13), (t * 0.3, -0.5 + 0.2 * t * t, 1.0 + 0.07 * abs(t))], 0.1, fur, flat=0.75), 0.026)
    for x, lean, high, r in ((0, 0, 2.2, 0.17), (-0.19, -0.1, 2.08, 0.14), (0.19, 0.1, 2.08, 0.14), (-0.33, -0.2, 1.88, 0.12), (0.33, 0.2, 1.88, 0.12)):
        head += solid(horn([(x * 0.9, -0.3, 1.74), (x, -0.16, high - 0.1), (x + lean * 0.5, 0.18, high), (x + lean, 0.52, high - 0.08)], r, fur, flat=0.75, rows=11), 0.03)
    for x, z, r in ((0, 1.62, 0.15), (-0.22, 1.5, 0.13), (0.22, 1.5, 0.13), (-0.12, 1.3, 0.13), (0.12, 1.3, 0.13), (-0.34, 1.34, 0.11), (0.34, 1.34, 0.11)):
        head += solid(horn([(x, 0.24, z + 0.1), (x * 1.1, 0.42, z + 0.02), (x * 1.25, 0.58, z - 0.16)], r, fur, flat=0.7), 0.026)
    arms = []
    for _, sx in SIDES:
        a = arm(sx, fur, fur, skin, x0=0.56, wide=1.05, hand_size=1.06)
        pad = lump((0.2, 0.22, 0.14), (sx * 0.57, 0, 1.06), "toon_black", p=2.8)
        a += solid(pad, 0.03)
        for dy in (-0.1, 0.06):
            a += solid(horn([(sx * 0.62, dy, 1.14), (sx * 0.72, dy, 1.3)], 0.045, "toon_steel", seg=8, rows=4), 0.014)
        cuff = loft([(0.56, sx * 0.665, -0.015, 0.205, 0.225), (0.47, sx * 0.675, -0.02, 0.21, 0.23)], "toon_black", 0.015, bottom=0.015, seg=36, rows=3)
        a += solid(cuff, 0.022)
        for k in range(8):
            t = 2 * math.pi * k / 8
            p0 = (sx * 0.67 + 0.205 * math.cos(t), -0.02 + 0.225 * math.sin(t), 0.515)
            a += solid(horn([p0, (p0[0] + 0.075 * math.cos(t), p0[1] + 0.075 * math.sin(t), 0.515)], 0.03, "toon_steel", seg=7, rows=3), 0.011)
        arms.append(a)
    legs = [leg(sx, "toon_denim", zig=None, low=0.22) + boot(sx, 0.27, "toon_black", "toon_brown") for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.52, 1.06), (0.26, 0.48), 1.14)


def lapels(s, frame, mat):
    out = []
    for sx in (1, -1):
        out += s.patch(dense([(0.1, 0.3), (0.28, 0.27), (0.33, 0.08), (0.22, 0.1), (0.05, -0.2)], 4), (frame[0], frame[1], frame[2] * sx, frame[3]), mat, ink=0.016, lift=0.016)
    return out


def hawaii():
    """Koca göbekli neşe: parti şapkası, çiçekli gömlek, sırtında dev hibiskus."""
    skin, hair = "toon_skin_orange", "toon_fur_tan"
    shirt = loft([(1.1, 0, 0, 0.46, 0.38), (0.92, 0, -0.01, 0.6, 0.5), (0.68, 0, -0.03, 0.68, 0.57), (0.48, 0, -0.01, 0.65, 0.53)], "toon_teal", 0.08, bottom=0.03, seg=56)
    shorts = loft([(0.54, 0, 0, 0.56, 0.45), (0.38, 0, 0, 0.52, 0.42)], "toon_yellow", 0.03, bottom=0.05, seg=48, rows=4)
    s = Surface(shirt)
    f, b = s.frame(0, 0.78), s.frame(180, 0.8)
    body = solid(shirt, 0.036) + solid(shorts, 0.03)
    body += s.patch(dense([(-0.13, 0.33), (0.13, 0.33), (0.02, 0.02), (-0.02, 0.02)], 5), f, skin, ink=0.018)
    body += s.stroke([(0, 0.02), (0.008, -0.15), (0, -0.31)], f, 0.02)
    for z in (-0.06, -0.19):
        body += s.patch(circle(12), f, "toon_white", at=(0.035, z), size=0.021, ink=0.01, rows=2)
    for sx in (1, -1):
        body += s.patch(dense([(0.1, 0.34), (0.26, 0.3), (0.23, 0.13), (0.045, 0.06)], 4), (f[0], f[1], f[2] * sx, f[3]), "toon_teal", ink=0.016, lift=0.016)

    def bloom(frame, at, size, mat, roll):
        for k in range(2):
            a = math.radians(roll + 100 + 150 * k)
            leaf = [(1.35 + 0.62 * math.cos(q), 0.3 * math.sin(q)) for q in (2 * math.pi * i / 16 for i in range(16))]
            body.extend(s.patch(leaf, frame, "toon_green", at=at, size=size, roll=math.degrees(a), ink=0.012, rows=2))
        body.extend(s.patch(flower(), frame, mat, at=at, size=size, roll=roll, ink=0.014, lift=0.012))
        body.extend(s.patch(circle(12), frame, "toon_yellow" if mat != "toon_yellow" else "toon_red", at=at, size=size * 0.27, ink=0.01, lift=0.018, rows=1))
    bloom(b, (0, 0.0), 0.2, "toon_pink", 12)
    for angle, z, size, mat, roll in ((152, 0.62, 0.095, "toon_yellow", 30), (207, 0.95, 0.09, "toon_red", 0), (212, 0.62, 0.1, "toon_red", 50), (146, 0.97, 0.085, "toon_red", 20),
                                      (32, 0.7, 0.115, "toon_pink", 0), (-30, 0.88, 0.1, "toon_yellow", 40), (-36, 0.6, 0.1, "toon_red", 10), (86, 0.66, 0.1, "toon_yellow", 15), (-86, 0.68, 0.1, "toon_pink", 15)):
        bloom(s.frame(angle, z), (0, 0), size, mat, roll)

    skull = loft([(1.72, 0, 0, 0.36, 0.34), (1.52, 0, 0, 0.45, 0.41), (1.3, 0, -0.02, 0.53, 0.47), (1.16, 0, -0.02, 0.5, 0.43)], skin, 0.16, bottom=0.08, seg=56)
    cheeks = lump((0.4, 0.2, 0.19), (0, -0.4, 1.33), skin, p=2.5)
    wig = loft([(1.76, 0, 0.02, 0.37, 0.36), (1.62, 0, 0.05, 0.45, 0.39), (1.5, 0, 0.12, 0.47, 0.36), (1.36, 0, 0.16, 0.44, 0.33)], hair, 0.15, zig=(11, 0.14, 0.04), seg=55, seed=4)
    head = solid(skull, 0.036) + solid(cheeks, 0.022) + solid(wig, 0.03)
    for x, r in ((-0.24, 0.09), (-0.08, 0.1), (0.1, 0.1), (0.25, 0.09)):  # perçem
        head += solid(horn([(x * 0.7, -0.24, 1.83), (x, -0.4, 1.78), (x * 1.15 + 0.03, -0.43, 1.65)], r, hair, flat=0.6), 0.024)
    for _, sx in SIDES:
        head += solid(lump((0.06, 0.09, 0.11), (sx * 0.49, -0.04, 1.47), skin), 0.024)
    m = Surface(cheeks, skull)
    f = m.frame(0, 1.33)
    head += m.patch(dense([(-0.21, 0.04), (-0.1, -0.0), (0.1, -0.0), (0.21, 0.04), (0.13, -0.09), (0, -0.125), (-0.13, -0.09)], 4), f, "toon_bone", ink=0.02)
    for x in (-0.3, 0.3):
        head += m.stroke([(x * 0.86, 0.075), (x * 0.78, 0.045), (x * 0.68, 0.04)], f, 0.024)
        head += m.patch(circle(18), f, "toon_pink", at=(x * 0.98, 0.0), size=0.042, ink=0, rows=2)
    head += m.stroke([(-0.045, 0.14), (-0.028, 0.115)], f, 0.03) + m.stroke([(0.045, 0.14), (0.028, 0.115)], f, 0.03)
    head += eyes(1.56, -0.43, 0.13, -6, hair, raised=0.145)
    cone = horn([(0.06, 0.0, 1.86), (0.1, 0.01, 2.08), (0.16, 0.02, 2.34)], 0.2, "toon_yellow", r1=0.012, seg=28, rows=8)
    head += solid(cone, 0.028) + solid(lump(0.062, (0.165, 0.02, 2.35), "toon_pink", detail=2), 0.022)
    c = Surface(cone)
    for a in range(0, 360, 60):
        head += c.patch(circle(14), c.frame(a + 10, 1.96, axis=(0.08, 0.0)), "toon_pink", size=0.038, ink=0.01, rows=2)
        head += c.patch(circle(14), c.frame(a + 40, 2.1, axis=(0.1, 0.01)), "toon_sky", size=0.028, ink=0.01, rows=2)
    arms = [arm(sx, "toon_teal", skin, skin, x0=0.58, zig=None, hand_size=1.08, wide=1.02) for _, sx in SIDES]
    legs = [leg(sx, "toon_yellow", zig=None, low=0.3) + solid(loft([(0.32, sx * 0.26, 0.02, 0.15, 0.17), (0.12, sx * 0.26, 0.02, 0.16, 0.18)], skin, 0.03, bottom=0.03, seg=28, rows=3), 0.026) + foot(sx, 0.27, skin) for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.55, 1.06), (0.26, 0.48), 1.12)


def dede():
    """Kumarbaz dede: arkaya taranmış yele, göbeğe inen sakal, lacivert takım, elinde kartlar."""
    fur, skin = "toon_grey", "toon_skin_grey"
    coat = loft([(1.12, 0, 0, 0.45, 0.36), (0.92, 0, 0, 0.56, 0.43), (0.66, 0, 0, 0.59, 0.46), (0.42, 0, 0, 0.62, 0.48)], "toon_navy", 0.08, bottom=0.03, seg=56, p=2.8)
    s = Surface(coat)
    f, b = s.frame(0, 0.8), s.frame(180, 0.74)
    body = solid(coat, 0.036)
    body += s.patch(dense([(-0.15, 0.3), (0.15, 0.3), (0.03, -0.1), (-0.03, -0.1)], 6), f, "toon_white", ink=0.016)
    body += lapels(s, f, "toon_navy") + s.stroke([(0, -0.1), (0.012, -0.25), (0, -0.38)], f, 0.022)
    for z in (-0.18, -0.29):
        body += s.patch(circle(14), f, "toon_gold", at=(0.05, z), size=0.026, ink=0.011, rows=2)
    body += s.patch(dense(kit.suit_points("spade", 0.17), 2), b, "toon_gold", at=(0, -0.01), ink=0.02, rows=5)
    body += s.stroke([(0, -0.2), (0.01, -0.3)], b, 0.02)
    hips = loft([(0.5, 0, 0, 0.5, 0.38), (0.36, 0, 0, 0.46, 0.36)], "toon_navy", 0.03, bottom=0.05, seg=40, rows=3)
    body += solid(hips, 0.03)

    skull = merge([lump((0.43, 0.39, 0.37), (0, 0, 1.54), fur, p=2.7), lump((0.45, 0.33, 0.25), (0, 0.02, 1.3), fur, p=2.7)], fur, 0.03, 2200)
    plate = lump((0.33, 0.13, 0.24), (0, -0.36, 1.55), skin, p=3.2)
    nose = lump((0.16, 0.13, 0.1), (0, -0.48, 1.45), skin, p=2.6)
    head = solid(skull, 0.036) + solid(plate, 0.026) + solid(nose, 0.02)
    n = Surface(nose)
    f = n.frame(0, 1.45)
    head += n.stroke([(-0.06, 0.03), (-0.035, 0.0)], f, 0.03) + n.stroke([(0.06, 0.03), (0.035, 0.0)], f, 0.03)
    head += eyes(1.6, -0.48, 0.14, 18, fur, 1.0)
    beard = loft([(1.36, 0, -0.24, 0.34, 0.2), (1.2, 0, -0.33, 0.4, 0.2), (1.02, 0, -0.38, 0.33, 0.17), (0.88, 0, -0.41, 0.22, 0.12)], fur, 0.06, zig=(9, 0.16, 0.0), seg=45, seed=12)
    head += solid(beard, 0.032)
    k = Surface(beard)
    f = k.frame(0, 1.1, axis=(0, -0.3))
    for x, z in ((-0.15, 0.05), (0.03, -0.02), (0.17, 0.06), (-0.06, -0.12), (0.1, -0.14)):
        head += k.stroke([(x, z + 0.06), (x * 0.92, z), (x * 0.8, z - 0.07)], f, 0.018)
    for _, sx in SIDES:
        head += solid(horn([(sx * 0.02, -0.53, 1.37), (sx * 0.17, -0.56, 1.34), (sx * 0.31, -0.5, 1.27), (sx * 0.4, -0.45, 1.3)], 0.085, fur, flat=0.8, p=2.2), 0.026)
    for x, z1, r in ((0, 1.98, 0.17), (-0.2, 1.93, 0.15), (0.2, 1.93, 0.15), (-0.36, 1.78, 0.13), (0.36, 1.78, 0.13)):
        head += solid(horn([(x * 0.85, -0.33, 1.78), (x, -0.16, z1), (x * 1.1, 0.16, z1 - 0.01), (x * 1.2, 0.42, z1 - 0.2)], r, fur, flat=0.7, rows=11), 0.028)
    for x, z, r in ((0, 1.62, 0.16), (-0.24, 1.55, 0.14), (0.24, 1.55, 0.14), (-0.13, 1.3, 0.15), (0.13, 1.3, 0.15), (-0.38, 1.34, 0.13), (0.38, 1.34, 0.13)):
        head += solid(horn([(x, 0.22, z + 0.12), (x * 1.08, 0.42, z), (x * 1.12, 0.46, z - 0.16), (x * 1.16, 0.55, z - 0.3)], r, fur, flat=0.65), 0.026)
    arms = []
    for _, sx in SIDES:
        a = solid(loft([(1.06, sx * 0.54, 0, 0.15, 0.16), (0.9, sx * 0.6, 0, 0.17, 0.19), (0.66, sx * 0.64, -0.01, 0.18, 0.2), (0.5, sx * 0.66, -0.02, 0.185, 0.2)], "toon_navy", 0.1, bottom=0.02, seg=36, rows=10), 0.03)
        a += solid(loft([(0.5, sx * 0.665, -0.02, 0.16, 0.175), (0.43, sx * 0.67, -0.02, 0.16, 0.175)], "toon_white", 0.01, bottom=0.01, seg=32, rows=2), 0.022)
        a += hand(sx, 0.67, 0.34, skin, 1.08)
        if sx > 0:
            for i, (suit, mat) in enumerate((("spade", toon.INK), ("heart", "toon_red"), ("diamond", "toon_red"))):
                card = kit.box((0.2, 0.016, 0.3), (0.66 + 0.085 * (i - 1), -0.27 - 0.02 * i, 0.3 - 0.018 * abs(i - 1)), "toon_white", rot=(-14, 15 * (i - 1), 0), r=0.006)
                a += solid(card, 0.014)
                c = Surface(card)
                a += c.patch(kit.suit_points(suit, 0.055), c.frame(0, 0.5 - 0.02 * abs(i - 1), axis=(0.66 + 0.145 * (i - 1), 0)), mat, ink=0, rows=3)
        arms.append(a)
    legs = [leg(sx, "toon_navy", zig=None, low=0.2) + boot(sx, 0.27, "toon_black", "toon_black") for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.54, 1.06), (0.26, 0.46), 1.16)


def pilot():
    """Pilot: deri başlık, dev gözlük, postlu ceket, sırtında pusula."""
    fur, skin = "toon_fur_dark", "toon_skin"
    coat = loft([(1.1, 0, 0, 0.44, 0.36), (0.9, 0, 0, 0.57, 0.45), (0.68, 0, 0, 0.6, 0.47), (0.5, 0, 0, 0.55, 0.43)], "toon_leather", 0.08, bottom=0.04, seg=56)
    hem = loft([(0.52, 0, 0, 0.57, 0.45), (0.44, 0, 0, 0.56, 0.44)], "toon_cream", 0.03, bottom=0.03, seg=56, rows=3)
    hips = loft([(0.48, 0, 0, 0.47, 0.37), (0.36, 0, 0, 0.45, 0.35)], "toon_olive", 0.03, bottom=0.05, seg=40, rows=3)
    s = Surface(coat)
    f, b = s.frame(0, 0.8), s.frame(180, 0.8)
    body = solid(coat, 0.036) + solid(hem, 0.03) + solid(hips, 0.03)
    body += s.stroke([(0.02, 0.2), (0.03, -0.05), (0.02, -0.27)], f, 0.024)
    for sx in (1, -1):
        body += s.patch(dense([(-0.1, 0.06), (0.1, 0.06), (0.1, 0.0), (0, -0.045), (-0.1, 0.0)], 4), f, "toon_leather", at=(sx * 0.29 + 0.02, 0.02), ink=0.015)
    body += s.patch(star(5), f, "toon_gold", at=(-0.27, 0.16), size=0.06, ink=0.012)
    body += s.patch(circle(40), b, "toon_cream", size=0.235, ink=0.024) + s.patch(star(4, 0.3, 5), b, "toon_orange", size=0.15, roll=45, ink=0.012, lift=0.013) + s.patch(star(4, 0.26, 6), b, "toon_red", size=0.225, ink=0.014, lift=0.019)
    body += s.patch(circle(14), b, "toon_gold", size=0.034, ink=0.012, lift=0.025, rows=1)
    for i in range(11):  # post yaka
        a = 2 * math.pi * i / 11
        body += solid(lump((0.14, 0.13, 0.105), (0.4 * math.sin(a), -0.34 * math.cos(a), 1.09), "toon_cream", p=2.2, detail=2), 0.026)

    skull = lump((0.42, 0.4, 0.4), (0, 0.02, 1.5), fur, p=2.5)
    plate = lump((0.3, 0.14, 0.25), (0, -0.34, 1.5), skin, p=2.8)
    jaw = lump((0.3, 0.2, 0.155), (0, -0.42, 1.31), skin, p=2.7)
    cap = lump((0.475, 0.46, 0.44), (0, 0.05, 1.58), "toon_leather", p=2.6, detail=4)
    for v in cap.data.vertices:  # yüzü açık bırak: başlığın önü alnın üstünde biter, yanları kulağa iner
        y, z = v.co.y, v.co.z
        low = 1.7 if y < -0.1 else 1.7 - (y + 0.1) * 1.9
        v.co.z = max(z, max(1.24, low))
    head = solid(skull, 0.03) + solid(plate, 0.026) + solid(jaw, 0.026) + solid(cap, 0.034)
    m = Surface(jaw, plate)
    f = m.frame(0, 1.31)
    head += m.stroke([(-0.17, -0.005), (-0.06, -0.045), (0.08, -0.03), (0.2, 0.055)], f, 0.03) + m.stroke([(0.175, 0.075), (0.215, 0.055), (0.225, 0.02)], f, 0.022)
    head += teeth(m, f, ((0.11, -0.03, 0.028, -0.055),))
    head += m.stroke([(-0.05, 0.12), (-0.03, 0.095)], f, 0.03) + m.stroke([(0.05, 0.12), (0.03, 0.095)], f, 0.03)
    head += eyes(1.55, -0.46, 0.125, 6, fur)
    c = Surface(cap)
    band = loft([(1.79, 0, 0.045, 0.475, 0.455), (1.7, 0, 0.045, 0.495, 0.475)], "toon_brown", 0.01, bottom=0.01, seg=48, rows=2)
    head += solid(band, 0.02)
    for _, sx in SIDES:
        x = sx * 0.19
        rim = kit.cyl(0.185, 0.16, (x, -0.33, 1.79), "toon_brown", rot=(68, 0, sx * 10), seg=28, r=0.025)
        glass = kit.ball((0.145, 0.145, 0.05), (x + sx * 0.026, -0.478, 1.85), "toon_glass", rot=(68, 0, sx * 10), seg=24)
        head += solid(rim, 0.028) + solid(glass, 0.018)
        g = Surface(glass)
        fr = g.frame(0, 1.85, axis=(x + sx * 0.026, 0), pitch=20)
        head += g.patch(dense([(-0.1, 0.02), (-0.03, 0.09), (0.0, 0.07), (-0.08, -0.02)], 3), fr, "toon_white", ink=0, rows=2)
        head += solid(lump((0.075, 0.16, 0.19), (sx * 0.45, -0.02, 1.4), "toon_leather", p=2.8), 0.028)
        head += solid(kit.cyl(0.1, 0.06, (sx * 0.49, 0.0, 1.43), "toon_gold", rot=(0, sx * 90, 0), seg=20, r=0.015), 0.018)
    for pts in ([(0, 0.3), (0.012, 0.1), (0, -0.16)],):
        head += c.stroke(pts, c.frame(180, 1.55), 0.022)
    head += solid(kit.box((0.16, 0.05, 0.1), (0, 0.5, 1.69), "toon_gold", r=0.012), 0.018)
    arms = [arm(sx, "toon_leather", fur, skin, x0=0.55, hand_size=1.06) for _, sx in SIDES]
    for (_, sx), a in zip(SIDES, arms):
        a += solid(loft([(0.75, sx * 0.64, -0.005, 0.205, 0.235), (0.67, sx * 0.65, -0.01, 0.21, 0.24)], "toon_cream", 0.02, bottom=0.02, seg=32, rows=2), 0.024)
    legs = [leg(sx, "toon_olive", zig=None, low=0.22) + boot(sx, 0.27, "toon_brown", "toon_black") for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.52, 1.04), (0.26, 0.46), 1.14)


def gear(teeth=8, inner=0.76):
    pts = []
    for i in range(teeth):
        for q, r in ((0.0, inner), (0.14, 1), (0.36, 1), (0.5, inner), (0.75, inner)):
            a = 2 * math.pi * (i + q) / teeth
            pts.append((r * math.cos(a), r * math.sin(a)))
    return pts


def profesor():
    """Mucit orangutan: geniş yanaklar, yuvarlak gözlük, tüvit ceket, sırtında dişliler."""
    fur, skin = "toon_fur_orange", "toon_skin_dark"
    coat = loft([(1.1, 0, 0, 0.43, 0.36), (0.9, 0, 0, 0.55, 0.43), (0.66, 0, 0, 0.58, 0.46), (0.46, 0, 0, 0.58, 0.46)], "toon_olive", 0.08, bottom=0.03, seg=56)
    s = Surface(coat)
    f, b = s.frame(0, 0.8), s.frame(180, 0.78)
    body = solid(coat, 0.036)
    body += s.patch(dense([(-0.15, 0.3), (0.15, 0.3), (0.03, -0.1), (-0.03, -0.1)], 6), f, "toon_cream", ink=0.016)
    for z in (0.17, 0.08):
        body += s.stroke([(-0.09 + z * -0.1, z), (0, z - 0.015), (0.09 + z * 0.1, z)], f, 0.014)
    body += lapels(s, f, "toon_olive") + s.stroke([(0, -0.1), (0.012, -0.22), (0, -0.34)], f, 0.022)
    body += s.patch(circle(14), f, "toon_brown", at=(0.05, -0.18), size=0.03, ink=0.011, rows=2)
    for at, size, mat, roll in (((-0.1, 0.05), 0.2, "toon_gold", 0), ((0.17, -0.13), 0.125, "toon_orange", 10)):
        body += s.patch(dense(gear(), 2), b, mat, at=at, size=size, roll=roll, ink=0.02, lift=0.01 if size > 0.15 else 0.016)
        body += s.patch(circle(20), b, "toon_brown", at=at, size=size * 0.34, ink=0.014, lift=0.022, rows=2)
    for sx, z in ((1, 0.22), (-1, -0.2), (1, 0.14), (-1, -0.28)):  # tüvit dokusu
        body += s.stroke([(sx * 0.3, z), (sx * 0.35, z + 0.05)], b, 0.014, steps=5) + s.stroke([(sx * 0.34, z - 0.14), (sx * 0.39, z - 0.09)], f, 0.014, steps=5)
    body += s.patch(dense(gear(7), 2), f, "toon_gold", at=(0.32, 0.14), size=0.085, ink=0.014, lift=0.024) + s.patch(circle(14), f, "toon_brown", at=(0.32, 0.14), size=0.03, ink=0.01, lift=0.034, rows=2)
    neck = loft([(1.16, 0, -0.03, 0.33, 0.3), (1.06, 0, -0.03, 0.36, 0.33)], "toon_cream", 0.02, bottom=0.03, seg=40, rows=3)
    hips = loft([(0.48, 0, 0, 0.48, 0.37), (0.36, 0, 0, 0.45, 0.35)], "toon_brown", 0.03, bottom=0.05, seg=40, rows=3)
    body += solid(neck, 0.028) + solid(hips, 0.03)

    dome = loft([(1.82, 0, 0.04, 0.33, 0.32), (1.62, 0, 0.02, 0.45, 0.39), (1.38, 0, 0.02, 0.5, 0.41), (1.24, 0, 0.02, 0.47, 0.38)], fur, 0.15, zig=(11, 0.15, 0.05), seg=55, seed=6)
    flange = merge([lump((0.47, 0.11, 0.3), (0, -0.36, 1.5), skin, p=2.4), lump((0.3, 0.13, 0.22), (0, -0.38, 1.62), skin, p=2.6)], skin, 0.024, 2000)
    jaw = lump((0.3, 0.2, 0.165), (0, -0.47, 1.35), skin, p=2.6)
    head = solid(dome, 0.036) + solid(flange, 0.028) + solid(jaw, 0.024)
    m = Surface(jaw, flange)
    f = m.frame(0, 1.35)
    head += m.stroke([(-0.2, 0.01), (-0.1, -0.03), (0.1, -0.03), (0.2, 0.01)], f, 0.03) + m.stroke([(-0.045, 0.115), (-0.028, 0.09)], f, 0.03) + m.stroke([(0.045, 0.115), (0.028, 0.09)], f, 0.03)
    for sx in (1, -1):
        head += m.stroke([(sx * 0.35, 0.2), (sx * 0.395, 0.13), (sx * 0.36, 0.05)], f, 0.018)
    head += eyes(1.6, -0.49, 0.15, -8, None, 0.95)
    for _, sx in SIDES:
        head += solid(kit.ring(0.125, 0.02, (sx * 0.15, -0.56, 1.6), "toon_gold", rot=(90, 0, 0), seg=28), 0.016)
        head += solid(lump((0.15, 0.07, 0.055), (sx * 0.17, -0.5, 1.765), fur, rot=(0, sx * 12, -sx * 8), p=2.6), 0.022)
    head += solid(kit.box((0.07, 0.025, 0.025), (0, -0.565, 1.6), "toon_gold", r=0.005), 0.012)
    for i in range(7):
        t = (i - 3) / 3
        head += solid(horn([(t * 0.33, -0.38 + 0.12 * t * t, 1.25), (t * 0.38, -0.47 + 0.15 * t * t, 1.13), (t * 0.33, -0.49 + 0.18 * t * t, 0.98 + 0.1 * abs(t))], 0.1, fur, flat=0.75), 0.026)
    for x, tip, r in ((-0.24, (-0.5, 0.0, 2.0), 0.11), (-0.09, (-0.2, -0.05, 2.18), 0.12), (0.09, (0.16, -0.08, 2.2), 0.12), (0.24, (0.48, 0.0, 2.02), 0.11)):
        head += solid(horn([(x, 0.0, 1.8), (x * 1.25, -0.03, 1.98), tip], r, fur, flat=0.7), 0.028)
    d = Surface(dome)
    for a, z in ((150, 1.55), (200, 1.4), (182, 1.72), (228, 1.6)):
        head += d.stroke([(-0.04, 0.06), (0, -0.05), (0.03, 0.03)], d.frame(a, z), 0.018)
    arms = [arm(sx, "toon_olive", fur, skin, x0=0.54, hand_size=1.06, zig=(9, 0.14, 0.04)) for _, sx in SIDES]
    for (_, sx), a in zip(SIDES, arms):
        e = Surface(a[2])
        a += e.patch(circle(20), e.frame(180, 0.86, axis=(sx * 0.62, 0)), "toon_brown", size=0.085, ink=0.014, rows=3)
    legs = [leg(sx, "toon_brown", zig=None, low=0.24) + foot(sx, 0.27, skin) for _, sx in SIDES]
    return assemble(body, head, arms, legs, (0.52, 1.04), (0.26, 0.46), 1.16)


CHARACTERS = {"Rocker": rocker, "Hawaii": hawaii, "Dede": dede, "Tuggo": tuggo, "Pilot": pilot, "Profesor": profesor}
