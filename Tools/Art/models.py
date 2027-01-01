"""Oyundaki bütün 3D modelleri üretir ve FBX olarak yazar.

Kullanım: python Tools/Art/models.py [ad-filtresi]     (pip install bpy)
Çıktı:    Assets/Showdown/Resources/Models/*.fbx ve Tools/Art/models.json (denetim için ölçüler)
Kural:    Modellerin önü Blender'da -Y'ye bakar; Unity'de +Z olur.
"""
import json
import math
import random
import sys

import bpy

import kit
from characters import CHARACTERS
from kit import ball, blob, box, cyl, extrude, join, ring, suit_points, sweep


# ------------------------------------------------------------------ Masa ve tahta

def table():
    hx = hy = 25.0
    felt = extrude(kit.rounded_rect(hx, hy, 7), 0.4, (0, 0, -0.4), "felt_brown", r=0)
    rim = sweep([(-0.05, -0.3), (-0.05, 0.35), (0.12, 0.62), (0.5, 0.78), (1.0, 0.72), (1.35, 0.6), (1.6, 0.95), (2.1, 1.2), (2.8, 1.25),
                 (3.4, 1.05), (3.75, 0.6), (3.8, 0.0), (3.6, -0.8), (3.0, -1.6), (2.6, -3.5), (2.6, -6)], hx, hy, 7, "wood_dark")
    inlay = sweep([(1.02, 0.7), (1.1, 0.8), (1.3, 0.8), (1.38, 0.66)], hx, hy, 7, "brass")
    line = sweep([(-1.3, 0.0), (-1.3, 0.03), (-1.15, 0.03), (-1.15, 0.0)], hx, hy, 7, "brass")
    return join([felt, rim, inlay, line], "Table")


def board():
    """Karelerin oturduğu tabla: 30 x 30, ortası yeşil çuha."""
    base = extrude(kit.rounded_rect(15.45, 15.45, 0.6), 0.22, (0, 0, 0), "wood_dark", r=0.08)
    trim = sweep([(0, 0.2), (0, 0.3), (0.12, 0.34), (0.24, 0.3), (0.24, 0.1)], 15.35, 15.35, 0.5, "brass", seg=5)
    felt = box((20.7, 20.7, 0.06), (0, 0, 0.2), "felt_green", r=0)
    inner = sweep([(0, 0.2), (0, 0.32), (0.1, 0.36), (0.2, 0.32), (0.2, 0.2)], 10.2, 10.2, 0.1, "brass", seg=2)
    return join([base, trim, felt, inner], "Board")


def tile(w, d, name):
    """Yüzü Unity'de ayrı bir dörtgenle kaplanan kare gövdesi. x: yola dik, y: yol boyunca."""
    return join([box((w - 0.08, d - 0.08, 0.16), (0, 0, 0), "brass", r=0.05)], name)


# ------------------------------------------------------------------ Bina parçaları

def windows(x0, x1, z0, cols, rows, dx, dz, y, w=0.26, h=0.36, mat="window_lit", frame="plaster", side=False):
    out = []
    for r in range(rows):
        for c in range(cols):
            x = (x0 + x1) / 2 + (c - (cols - 1) / 2) * dx
            z = z0 + r * dz
            for grow, depth, m in ((0.05, 0.05, frame), (0, 0.075, mat)):
                size = (w + 2 * grow, depth, h + 2 * grow)
                out.append(box((size[1], size[0], size[2]), (y, x, z - grow), m, r=0) if side else box(size, (x, y, z - grow), m, r=0))
    return out


def gable(w, d, h, z, mat, over=0.14, loc=(0, 0)):
    """Beşik çatı; mahya y ekseni boyunca."""
    hw, t = w / 2 + over, 0.09
    pts = [(-hw, 0), (0, h), (hw, 0), (hw, -t), (0, h - t * 1.2), (-hw, -t)]
    roof = extrude(pts[::-1], d + 2 * over, (loc[0], loc[1] + d / 2 + over, z), mat, rot=(90, 0, 0), r=0.01)
    wall = extrude([(-w / 2, -0.02), (w / 2, -0.02), (0, h - 0.12)], d, (loc[0], loc[1] + d / 2, z), "plaster", rot=(90, 0, 0), r=0)
    return [roof, wall]


def door(x, y, z=0, w=0.42, h=0.72, mat="wood_light"):
    return [box((w + 0.14, 0.09, h + 0.08), (x, y, z), "plaster", r=0.01), box((w, 0.13, h), (x, y, z), mat, r=0.01), ball(0.03, (x + w * 0.32, y - 0.08, z + h * 0.5), "gold", seg=8)]


def tree(x, y, h=1.0, mat="leaf", z=0.0, seed=0):
    rnd = random.Random(seed)
    parts = [cyl(0.07 * h, 0.55 * h, (x, y, z), "wood_light", r2=0.045 * h, seg=8)]
    for i in range(5):
        a, r = i * 1.26 + rnd.random(), (0.0 if i == 0 else 0.2 * h)
        s = h * rnd.uniform(0.22, 0.32)
        parts.append(ball((s, s, s * 0.9), (x + r * math.cos(a), y + r * math.sin(a), z + h * (0.85 if i == 0 else 0.66)), mat, seg=10))
    return parts


def plot(mat):
    return [box((2.75, 3.3, 0.1), (0, 0, 0), mat, r=0.03)]


def gem_sign(suit, y=-1.5, x=-1.12):
    return [cyl(0.03, 0.55, (x, y, 0.1), "brass", seg=8), extrude(suit_points(suit, 0.17), 0.07, (x, y + 0.035, 0.8), f"gem_{suit}", rot=(90, 0, 0), r=0.015)]


# ------------------------------------------------------------------ Mahalleler (1-4. seviye)

def heart(level):
    p = plot("stone") + gem_sign("heart")
    floors = min(level, 3)
    h = 0.85 * floors
    w = 1.75 if level < 3 else 1.6
    cx = 0.1 if level < 3 else -0.35
    p += [box((w, 1.9, h), (cx, 0.35, 0.1), "brick", r=0.015), box((w + 0.12, 2.02, 0.1), (cx, 0.35, 0.1), "stone", r=0.02)]
    for f in range(1, floors):
        p.append(box((w + 0.06, 1.96, 0.07), (cx, 0.35, 0.1 + 0.85 * f - 0.03), "plaster", r=0.01))
    p += gable(w, 1.9, 0.75, 0.1 + h, "roof_dark", loc=(cx, 0.35))
    p += door(cx, -0.6, 0.1)
    p += windows(cx - w / 2, cx - 0.3, 0.42, 1, 1, 0.5, 0.85, -0.6) + windows(cx + 0.3, cx + w / 2, 0.42, 1, 1, 0.5, 0.85, -0.6)
    if floors > 1:
        p += windows(cx - w / 2, cx + w / 2, 0.1 + 0.85 + 0.3, 3, floors - 1, 0.5, 0.85, -0.6)
    p += windows(-0.35, 1.05, 0.42, 3, floors, 0.55, 0.85, cx - w / 2, side=True) + windows(-0.35, 1.05, 0.42, 3, floors, 0.55, 0.85, cx + w / 2, side=True)
    if level >= 2:
        p += [box((0.26, 0.26, 0.95), (cx + 0.5, 0.75, 0.1 + h), "brick", r=0.01), box((0.34, 0.34, 0.07), (cx + 0.5, 0.75, 1.05 + h), "stone", r=0.01)]
    if level >= 3:
        p += [box((1.0, 1.5, 1.3), (0.88, 0.5, 0.1), "brick", r=0.015)] + gable(1.0, 1.5, 0.45, 1.4, "roof_dark", loc=(0.88, 0.5), over=0.08)
        p += windows(0.4, 1.36, 0.5, 2, 1, 0.42, 1, -0.25)
    if level >= 4:
        p += [box((0.8, 0.8, 3.7), (0.95, 1.15, 0.1), "brick", r=0.015), box((0.95, 0.95, 0.12), (0.95, 1.15, 3.8), "stone", r=0.02),
              cyl(0.66, 1.0, (0.95, 1.15, 3.92), "roof_dark", r2=0.02, seg=4, rot=(0, 0, 45)), cyl(0.02, 0.5, (0.95, 1.15, 4.85), "gold", seg=8),
              extrude(suit_points("heart", 0.2), 0.08, (0.95, 1.19, 5.45), "gem_heart", rot=(90, 0, 0), r=0.015)]
        p += windows(0.6, 1.3, 2.2, 1, 2, 0.4, 0.8, 0.75, w=0.3, h=0.45)
    return join(p, f"Heart_{level}")


def club(level):
    p = plot("leaf") + gem_sign("club")

    def cabin(x, y, z, w, d, h, roof="roof_green"):
        q = [box((w, d, h), (x, y, z), "wood_light", r=0.02)]
        for sx in (-1, 1):
            for sy in (-1, 1):
                q.append(cyl(0.06, h + 0.06, (x + sx * w / 2, y + sy * d / 2, z), "wood_dark", seg=10))
        q += gable(w, d, h * 0.75, z + h, roof, loc=(x, y), over=0.16)
        return q + door(x, y - d / 2, z, 0.34, 0.6) + windows(x + 0.2, x + w / 2, z + 0.35, 1, 1, 0.4, 1, y - d / 2, w=0.22, h=0.26, frame="wood_dark")

    p += cabin(0.25, 0.35, 0.1, 1.4, 1.3, 0.85)
    p += tree(-0.95, 0.9, 1.7, seed=1, z=0.1) + tree(-0.8, -0.55, 0.9, "leaf_light", seed=2, z=0.1)
    if level >= 2:
        p += tree(1.05, 1.3, 2.1, "leaf", seed=3, z=0.1) + tree(1.05, -0.9, 0.8, "leaf_light", seed=4, z=0.1)
        p += [box((0.7, 0.8, 0.03), (0.25, -0.75, 0.1), "stone", r=0.01), ball((0.35, 0.25, 0.05), (-0.35, -1.2, 0.11), "window_blue", seg=16)]
    if level >= 3:
        # Ağaç ev: gövde, platform, kulübe
        p += [cyl(0.32, 2.3, (-0.45, 1.0, 0.1), "wood_dark", r2=0.22, seg=12), cyl(0.95, 0.12, (-0.45, 1.0, 2.2), "wood_light", seg=8)]
        p += cabin(-0.45, 1.0, 2.32, 0.95, 0.9, 0.65)
        p += [box((0.05, 0.05, 2.2), (-0.62 + i * 0.3, 0.02, 0.1), "wood_light", rot=(-3, 0, 0), r=0) for i in range(2)]
        p += [box((0.3, 0.04, 0.04), (-0.47, 0.03 + i * 0.012, 0.35 + i * 0.27), "wood_light", r=0) for i in range(7)]
    if level >= 4:
        p += [cyl(0.2, 1.5, (-0.45, 1.25, 3.0), "wood_dark", seg=10)]
        for i in range(9):
            a = i * 0.7
            p.append(ball(0.5 + 0.09 * (i % 3), (-0.45 + 0.68 * math.cos(a), 1.2 + 0.5 * math.sin(a), 4.05 + 0.28 * (i % 3)), "leaf" if i % 2 else "leaf_light", seg=12))
        p += [extrude(suit_points("club", 0.34), 0.12, (-0.45, 1.26, 5.3), "gem_club", rot=(90, 0, 0), r=0.02)]
        p += [ball(0.06, (-1.2 + 0.4 * i, 0.32, 2.62 - 0.05 * (2 - abs(i - 2))), "lamp", seg=8) for i in range(5)]
    return join(p, f"Club_{level}")


def spade(level):
    p = plot("iron") + gem_sign("spade")

    def tower(x, y, w, d, floors, spire=0.0):
        h = floors * 0.52
        q = [box((w, d, h), (x, y, 0.1), "tower", r=0.03), box((w + 0.1, d + 0.1, 0.12), (x, y, 0.1 + h), "steel", r=0.02), box((w * 0.55, d * 0.55, 0.28), (x, y, 0.2 + h), "tower", r=0.02)]
        cols = max(2, int(w / 0.33))
        q += windows(x - w / 2, x + w / 2, 0.3, cols, floors, w / cols, 0.52, y - d / 2, w=0.18, h=0.3, mat="window_blue", frame="iron")
        cols = max(2, int(d / 0.36))
        for sx in (-1, 1):
            q += windows(y - d / 2, y + d / 2, 0.3, cols, floors, d / cols, 0.52, x + sx * w / 2, w=0.18, h=0.3, mat="window_blue", frame="iron", side=True)
        if spire:
            q += [cyl(0.05, spire, (x, y, 0.4 + h), "steel", r2=0.01, seg=8), ball(0.05, (x, y, 0.4 + h + spire), "light_red", seg=8)]
        return q

    if level == 1:
        p += tower(0.15, 0.4, 1.5, 1.5, 4)
    elif level == 2:
        p += tower(0.15, 0.45, 1.4, 1.4, 7, 0.6)
    elif level == 3:
        p += tower(-0.4, 0.55, 1.15, 1.3, 8, 0.7) + tower(0.75, 0.25, 0.95, 1.1, 5)
    else:
        p += tower(0.05, 0.7, 1.15, 1.2, 11, 0.9) + tower(-0.85, 0.05, 0.8, 0.95, 7) + tower(0.92, 0.0, 0.8, 0.95, 6)
        p += [extrude(suit_points("spade", 0.36), 0.12, (0.05, 0.06, 5.35), "gem_spade", rot=(90, 0, 0), r=0.02)]
    return join(p, f"Spade_{level}")


def diamond(level):
    p = plot("sandstone") + gem_sign("diamond")

    def dome(x, y, z, r, mat="gold"):
        return [cyl(r * 0.92, 0.16, (x, y, z), "sandstone", seg=24), ball((r, r, r * 1.05), (x, y, z + 0.16 + r * 0.35), mat, seg=24), cyl(0.05, 0.45, (x, y, z + 0.1 + r * 1.35), mat, r2=0.005, seg=10)]

    w, d, h = 2.1, 1.7, 1.15 + 0.15 * level
    p += [box((w + 0.3, d + 0.5, 0.14), (0.05, 0.3, 0.1), "plaster", r=0.03), box((w + 0.12, d + 0.32, 0.12), (0.05, 0.3, 0.24), "plaster", r=0.03)]
    p += [box((w, d - 0.35, h), (0.05, 0.45, 0.36), "sandstone", r=0.02), box((w + 0.18, d + 0.12, 0.16), (0.05, 0.3, 0.36 + h), "plaster", r=0.03)]
    for i in range(5):
        x = 0.05 + (i - 2) * w / 4.4
        p += [cyl(0.075, h - 0.12, (x, -0.42, 0.42), "plaster", seg=14), box((0.22, 0.22, 0.07), (x, -0.42, 0.36), "plaster", r=0.01), box((0.22, 0.22, 0.07), (x, -0.42, 0.3 + h), "plaster", r=0.01)]
    p += door(0.05, -0.24, 0.36, 0.46, 0.85, "wood_dark")
    p += windows(-0.85, -0.3, 0.72, 1, 1, 0.5, 1, -0.22, h=0.5) + windows(0.4, 0.95, 0.72, 1, 1, 0.5, 1, -0.22, h=0.5)
    p += windows(-0.05, 0.95, 0.72, 2, 1, 0.55, 1, 1.1, h=0.5, side=True) + windows(-0.05, 0.95, 0.72, 2, 1, 0.55, 1, -1.0, h=0.5, side=True)
    top = 0.52 + h
    if level >= 2:
        p += dome(0.05, 0.45, top, 0.62)
    if level >= 3:
        for sx in (-1, 1):
            p += [cyl(0.32, 2.9, (0.05 + sx * 1.0, 1.0, 0.24), "sandstone", seg=20)] + [ring(0.33, 0.04, (0.05 + sx * 1.0, 1.0, z), "gold", seg=24) for z in (1.4, 2.4, 3.1)]
            p += dome(0.05 + sx * 1.0, 1.0, 3.12, 0.36)
    if level >= 4:
        p += [cyl(0.55, 1.5, (0.05, 0.75, top), "sandstone", seg=24), ring(0.56, 0.05, (0.05, 0.75, top + 1.45), "gold", seg=30)] + dome(0.05, 0.75, top + 1.5, 0.72)
        p += [ball(0.13, (0.05, 0.75, top + 2.95), "gem_diamond", seg=8), extrude(suit_points("diamond", 0.3), 0.12, (0.05, -0.55, top + 0.32), "gem_diamond", rot=(90, 0, 0), r=0.02)]
    return join(p, f"Diamond_{level}")


def sale_sign():
    """Sahipsiz arsa: çim parsel, kazıklar ve tabela."""
    p = plot("leaf") + [box((2.0, 2.4, 0.04), (0, 0.25, 0.1), "wood_light", r=0.01)]
    for x, y in ((-1, -0.95), (1, -0.95), (-1, 1.45), (1, 1.45)):
        p.append(cyl(0.05, 0.4, (x, y, 0.1), "wood_dark", seg=8))
    p += [box((0.09, 0.09, 1.15), (sx * 0.5, -1.15, 0.1), "wood_dark", r=0.01) for sx in (-1, 1)]
    p += [box((1.4, 0.1, 0.62), (0, -1.18, 0.62), "wood_dark", r=0.03), box((1.28, 0.06, 0.5), (0, -1.23, 0.68), "plaster", r=0.01)]
    return join(p, "SaleSign")


# ------------------------------------------------------------------ Özel kare maketleri

def pedestal(r=0.75, h=0.5):
    return [cyl(r, 0.14, (0, 0, 0), "wood_dark", r=0.03, seg=32), cyl(r * 0.78, h, (0, 0, 0.1), "wood_dark", r2=r * 0.66, seg=32), cyl(r * 0.82, 0.1, (0, 0, h + 0.06), "brass", r=0.03, seg=32)]


def suit_prop(suit):
    gem = extrude(suit_points(suit, 0.85), 0.42, (0, 0.21, 1.72), f"gem_{suit}", rot=(90, 0, 0), r=0.13, segments=4, smooth=60)
    return join(pedestal() + [gem, ring(0.42, 0.04, (0, 0, 0.68), "gold")], f"Prop_{suit.capitalize()}")


def start_prop():
    p = []
    for sx in (-1, 1):
        p += [box((0.7, 0.7, 0.3), (sx * 1.75, 0, 0), "stone", r=0.04), cyl(0.2, 2.7, (sx * 1.75, 0, 0.3), "plaster", seg=20), box((0.55, 0.55, 0.16), (sx * 1.75, 0, 3.0), "brass", r=0.03)]
    p += [box((4.3, 0.55, 0.4), (0, 0, 3.14), "wood_dark", r=0.05), box((4.4, 0.62, 0.09), (0, 0, 3.52), "brass", r=0.02), ring(0.72, 0.07, (0, 0, 4.35), "gold", rot=(90, 0, 0))]
    for i in range(4):
        for k, (length, mat) in enumerate(((0.68, "gold"), (0.4, "brass"))):
            a = i * 90 + k * 45
            pts = [(length * math.cos(math.radians(a)), length * math.sin(math.radians(a))), (0.13 * math.cos(math.radians(a + 45)), 0.13 * math.sin(math.radians(a + 45))), (0, 0), (0.13 * math.cos(math.radians(a - 45)), 0.13 * math.sin(math.radians(a - 45)))]
            p.append(extrude(pts, 0.1 - k * 0.03, (0, 0.05 - k * 0.015, 4.35), mat, rot=(90, 0, 0), r=0.01))
    return join(p, "Prop_Start")


def jail_prop():
    p = [box((3.0, 2.4, 0.25), (0, 0, 0), "stone", r=0.05), box((3.0, 2.4, 0.22), (0, 0, 2.5), "stone", r=0.05)]
    for i in range(11):
        for y in (-1.05, 1.05):
            p.append(cyl(0.05, 2.3, (-1.35 + 0.27 * i, y, 0.22), "iron", seg=10))
    for i in range(1, 8):
        for x in (-1.35, 1.35):
            p.append(cyl(0.05, 2.3, (x, -1.05 + 0.2625 * i, 0.22), "iron", seg=10))
    p += [box((2.8, 0.09, 0.09), (0, y, z), "iron", r=0.01) for y in (-1.05, 1.05) for z in (0.95, 1.75)]
    p += [box((0.3, 0.16, 0.36), (0.35, -1.12, 1.2), "brass", r=0.03), box((1.5, 0.6, 0.12), (-0.4, 0.65, 0.6), "wood_light", r=0.02), box((1.5, 0.5, 0.08), (-0.4, 0.65, 0.72), "cloth_white", r=0.03)]
    return join(p, "Prop_Jail")


def police_prop():
    p = [box((3.0, 2.2, 0.16), (0, 0, 0), "stone", r=0.03), box((2.5, 1.7, 1.7), (0, 0.15, 0.16), "plaster", r=0.03), box((2.54, 1.74, 0.34), (0, 0.15, 1.3), "swap_blue", r=0.01), box((2.75, 1.95, 0.16), (0, 0.15, 1.86), "iron", r=0.03)]
    p += door(0, -0.7, 0.16, 0.6, 1.0, "wood_dark") + windows(-1.2, -0.4, 0.55, 1, 1, 1, 1, -0.7, w=0.5, h=0.5) + windows(0.4, 1.2, 0.55, 1, 1, 1, 1, -0.7, w=0.5, h=0.5)
    p += [box((1.0, 0.36, 0.1), (0, 0.15, 2.02), "steel", r=0.02), box((0.42, 0.3, 0.22), (-0.26, 0.15, 2.12), "light_red", r=0.06), box((0.42, 0.3, 0.22), (0.26, 0.15, 2.12), "light_blue", r=0.06)]
    star = [(math.cos(math.radians(90 + 36 * i)) * (0.42 if i % 2 == 0 else 0.18), math.sin(math.radians(90 + 36 * i)) * (0.42 if i % 2 == 0 else 0.18)) for i in range(10)]
    p.append(extrude(star, 0.1, (0, -0.72, 1.72), "gold", rot=(90, 0, 0), r=0.015))
    return join(p, "Prop_Police")


def park_prop():
    p = [cyl(1.9, 0.12, (0, 0, 0), "leaf", seg=40, r=0.03), cyl(0.95, 0.2, (0, 0.1, 0.1), "stone", seg=8, r=0.03)]
    for i in range(8):
        a = math.radians(22.5 + 45 * i)
        p.append(cyl(0.05, 1.35, (0.8 * math.cos(a), 0.1 + 0.8 * math.sin(a), 0.3), "plaster", seg=10))
    p += [cyl(1.12, 0.1, (0, 0.1, 1.62), "plaster", seg=8, r=0.02), cyl(1.15, 0.8, (0, 0.1, 1.72), "roof_green", r2=0.05, seg=8), ball(0.11, (0, 0.1, 2.58), "gold", seg=12)]
    for i, (x, y, h) in enumerate(((-1.4, 0.7, 1.8), (1.35, 0.85, 2.2), (-1.35, -0.75, 1.1), (1.45, -0.6, 1.2))):
        p += tree(x, y, h, "leaf" if i % 2 else "leaf_light", 0.1, seed=20 + i)
    return join(p, "Prop_Park")


def draw_prop(n):
    """Kartların yüzü Unity'de eklenir; burada yalnızca pirinç sehpa var."""
    p = pedestal(0.85, 0.45)
    for i in range(n):
        x = (i - (n - 1) / 2) * 0.75
        p += [box((0.62, 0.3, 0.1), (x, 0, 0.62), "brass", r=0.03), box((0.5, 0.05, 0.22), (x, -0.1, 0.7), "brass", r=0.02), box((0.5, 0.05, 0.3), (x, 0.1, 0.7), "brass", r=0.02)]
    return join(p, f"Prop_Draw{n}")


def spy_prop():
    p = pedestal(0.8, 0.6) + [ring(0.62, 0.09, (0, 0, 1.5), "brass", rot=(90, 0, 0)), ball(0.58, (0, 0.05, 1.5), "eye_white", seg=32)]
    p += [ball((0.3, 0.1, 0.3), (0, -0.47, 1.5), "eye_gold", seg=24), ball((0.14, 0.06, 0.2), (0, -0.55, 1.5), "ink", seg=16)]
    p += [box((0.07, 0.07, 0.3), (0.86 * math.cos(math.radians(a)), 0, 1.5 + 0.86 * math.sin(math.radians(a))), "gold", rot=(0, 90 - a, 0), r=0.02) for a in range(20, 170, 25)]
    return join(p, "Prop_Spy")


def swap_prop():
    p = pedestal(0.8, 0.45)
    for k in (0, 180):
        p.append(ring(0.72, 0.1, (0, 0, 1.6), "swap_blue", rot=(90, -k - 25, 0), arc=130))
        a = math.radians(k + 25 + 130)
        tip = (0.72 * math.cos(a), 0, 1.6 + 0.72 * math.sin(a))
        p.append(cyl(0.24, 0.42, tip, "swap_blue", r2=0.0, rot=(0, -math.degrees(a), 0), seg=20))
    return join(p, "Prop_Swap")


# ------------------------------------------------------------------ Küçük parçalar

def chip(color):
    """Yarıçapı 1, kalınlığı 0.26 olan poker fişi."""
    p = [cyl(1, 0.26, (0, 0, 0), f"chip_{color}", r=0.05, seg=48), cyl(0.62, 0.3, (0, 0, -0.02), "ivory", seg=40), cyl(0.54, 0.32, (0, 0, -0.03), f"chip_{color}", seg=40)]
    for i in range(8):
        a = i * 45
        p.append(box((0.24, 0.3, 0.275), (0.87 * math.cos(math.radians(a)), 0.87 * math.sin(math.radians(a)), -0.0075), "ivory", rot=(0, 0, a), r=0.03))
    return join(p, f"Chip_{color.capitalize()}")


def coin():
    p = [cyl(0.5, 0.09, (0, 0, 0), "gold", r=0.02, seg=36), ring(0.45, 0.03, (0, 0, 0.09), "gold", seg=36), ring(0.45, 0.03, (0, 0, 0), "gold", seg=36)]
    p += [extrude(suit_points("spade", 0.26), 0.02, (0, 0, 0.085), "brass", r=0.004)]
    return join(p, "Coin")


def dice_body():
    """1 birimlik, merkezi orijinde zar gövdesi; noktalar Unity'de yerleştirilir ki yüzler kesin doğru olsun."""
    return join([box((1, 1, 1), (0, 0, -0.5), "ivory", r=0.13)], "Dice")


def deck_tray():
    p = [box((3.5, 2.6, 0.18), (0, 0, 0), "wood_dark", r=0.05)]
    for x in (-0.85, 0.85):
        for sx in (-1, 1):
            p.append(box((0.06, 2.24, 0.3), (x + sx * 0.76, 0, 0.16), "brass", r=0.02))
    return join(p, "DeckTray")


def lamp():
    """Masanın üstünde asılı duran yeşil camlı bilardo lambası."""
    p = [cyl(5.2, 2.2, (0, 0, 0), "gem_club", r2=1.6, seg=48), ring(5.2, 0.16, (0, 0, 0), "brass", seg=64), cyl(4.9, 0.05, (0, 0, 0.06), "lamp", seg=48), cyl(1.65, 0.5, (0, 0, 2.15), "brass", r=0.08, seg=32), cyl(0.12, 30, (0, 0, 2.6), "brass", seg=10)]
    return join(p, "Lamp")


# ------------------------------------------------------------------ Liste

MODELS = {"Table": table, "Board": board, "Tile_Edge": lambda: tile(4.5, 3.0, "Tile_Edge"), "Tile_Corner": lambda: tile(4.5, 4.5, "Tile_Corner"), "SaleSign": sale_sign,
          "Prop_Start": start_prop, "Prop_Jail": jail_prop, "Prop_Police": police_prop, "Prop_Park": park_prop, "Prop_Draw1": lambda: draw_prop(1), "Prop_Draw2": lambda: draw_prop(2), "Prop_Spy": spy_prop, "Prop_Swap": swap_prop,
          "Coin": coin, "Dice": dice_body, "DeckTray": deck_tray, "Lamp": lamp}
for _s in ("heart", "club", "spade", "diamond"):
    MODELS[f"Prop_{_s.capitalize()}"] = lambda s=_s: suit_prop(s)
    for _l in range(1, 5):
        MODELS[f"{_s.capitalize()}_{_l}"] = lambda s=_s, l=_l: globals()[s](l)
for _c in ("red", "green", "blue", "black"):
    MODELS[f"Chip_{_c.capitalize()}"] = lambda c=_c: chip(c)
for _n in CHARACTERS:
    MODELS[f"Pawn_{_n}"] = CHARACTERS[_n]


def main():
    want = sys.argv[1] if len(sys.argv) > 1 else ""
    manifest_path = kit.ROOT / "Tools/Art/models.json"
    manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else {}
    for name, build in MODELS.items():
        if want and want not in name:
            continue
        kit.reset()
        manifest[name] = kit.export(build(), name)
        print(f"@@ {name:14} {manifest[name]}")
    manifest_path.write_text(json.dumps(manifest, indent=1, sort_keys=True))


if __name__ == "__main__":
    main()
