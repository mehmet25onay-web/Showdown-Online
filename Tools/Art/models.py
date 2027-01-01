"""Oyundaki bütün 3D modelleri çizgi film tarzında üretir ve FBX olarak yazar.

Kullanım: python Tools/Art/models.py [ad-filtresi]     (pip install bpy)
Çıktı:    Assets/Showdown/Resources/Models/*.fbx ve Tools/Art/models.json (denetim için ölçüler)
Kural:    Modellerin önü Blender'da -Y'ye bakar; Unity'de +Z olur. Mürekkep kontur modelin içindedir.
"""
import json
import math
import random
import sys

import bpy
import bmesh
from mathutils import Vector

import kit
import toon
from characters import CHARACTERS
from kit import ball, box, cyl, extrude, ring, suit_points, sweep
from toon import lump

INK = toon.INK


# ------------------------------------------------------------------ Yardımcılar

def ink(objs, width):
    """Kontur kalınlığını elle verir; 0 konturu kaldırır."""
    for o in objs if isinstance(objs, list) else [objs]:
        o["ink"] = width
    return objs


def upright(obj):
    """Ahşap damarı dikey aksın (direk, gövde)."""
    obj["upright"] = 1
    return obj


def build(parts, name, width=0.036):
    """Her parçaya mürekkep kontur ekler ve hepsini tek modelde birleştirir."""
    for o in parts:
        # Pahlı şekillerde düz yüzün normali düz kalsın; yoksa iki ton arasında geçiş oluşur.
        if o.name.split(".")[0] in ("box", "block", "shape", "cyl", "dice"):
            o.modifiers.new("w", "WEIGHTED_NORMAL").weight = 100
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier="w")
    lines = [toon.outline(o, o.get("ink", width)) for o in parts if o.get("ink", width) > 0 and o.data.materials[0].name != INK]
    for o in parts + lines:
        col = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        col.data.foreach_set("color", [1.0] * (4 * len(o.data.vertices)))
    return kit.join(parts + lines, name)


def block(size, loc, mat, top=1.0, r=0.05, rot=(0, 0, 0), lean=(0, 0)):
    """Yukarı doğru genişleyen ya da daralan, köşesi yuvarlak küt kutu. loc: taban merkezi."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        up = v.co.z + 0.5
        k = 1 + (top - 1) * up
        v.co = Vector((v.co.x * size[0] * k + lean[0] * up, v.co.y * size[1] * k + lean[1] * up, up * size[2]))
    kit.bevel(bm, min(r, min(size) * 0.45), 2)
    kit.place(bm, loc, rot)
    return kit.finish(bm, "block", mat, 40)


def on_wall(points, depth, at, mat, yaw=0, sink=0.05, r=0.0):
    """Şekli duvara diker. yaw: 0 ön, 90 sağ, -90 sol, 180 arka. at: duvar yüzeyindeki nokta."""
    a = math.radians(yaw)
    loc = (at[0] - math.sin(a) * sink, at[1] + math.cos(a) * sink, at[2])
    return extrude(points, depth + sink, loc, mat, rot=(90, yaw, 0), r=r, segments=1)


def rect(w, h, z=0.0):
    return [(-w / 2, z), (w / 2, z), (w / 2, z + h), (-w / 2, z + h)]


def arch(w, h, z=0.0, n=8):
    """Üstü yuvarlak dikdörtgen; h toplam boy."""
    r = w / 2
    return [(-r, z), (r, z)] + [(r * math.cos(math.pi * i / n), z + h - r + r * math.sin(math.pi * i / n)) for i in range(n + 1)]


def shift(points, x, y):
    return [(px + x, py + y) for px, py in points]


def window(at, w=0.36, h=0.46, yaw=0, glass="window", frame="cream", shape=rect, bars=True):
    """Kalın pervazlı pencere; camda çizgi roman parıltısı. at: alt kenarın ortası."""
    g = 0.07
    out = []
    if frame:
        out.append(ink(on_wall(shape(w + 2 * g, h + 2 * g, -g), 0.08, at, frame, yaw, r=0.015), 0.028))
    lift = 0.1 if frame else 0.03
    out.append(ink(on_wall(shape(w, h), lift, at, glass, yaw), 0.018))
    if bars:
        out += [on_wall(rect(0.035, h), lift + 0.01, at, INK, yaw), on_wall(rect(w, 0.035, h * 0.5), lift + 0.01, at, INK, yaw)]
    s = min(w, h)
    out.append(ink(on_wall([(-w * 0.36, h * 0.62), (-w * 0.36 + s * 0.13, h * 0.62), (-w * 0.36 + s * 0.3, h * 0.86), (-w * 0.36 + s * 0.17, h * 0.86)], lift + 0.012, at, "shine", yaw), 0))
    return out


def round_window(at, r=0.2, yaw=0, glass="window", frame="cream"):
    circle = lambda k, n=16: [(k * math.cos(2 * math.pi * i / n), k * math.sin(2 * math.pi * i / n)) for i in range(n)]
    return [ink(on_wall(circle(r + 0.07), 0.08, at, frame, yaw, r=0.015), 0.028), ink(on_wall(circle(r), 0.1, at, glass, yaw), 0.018),
            on_wall(rect(0.035, 2 * r, -r), 0.11, at, INK, yaw), on_wall(rect(2 * r, 0.035, -0.017), 0.11, at, INK, yaw)]


def door(at, w=0.5, h=0.86, mat="plank", frame="cream", yaw=0):
    a = math.radians(yaw)
    knob = (at[0] + math.cos(a) * w * 0.28 + math.sin(a) * 0.14, at[1] + math.sin(a) * w * 0.28 - math.cos(a) * 0.14, at[2] + h * 0.42)
    return [ink(on_wall(arch(w + 0.18, h + 0.09), 0.08, at, frame, yaw, r=0.015), 0.03), ink(on_wall(arch(w, h), 0.12, at, mat, yaw), 0.022)] + \
           [on_wall(shift(rect(0.022, h * 0.72), x, 0.02), 0.125, at, INK, yaw) for x in (-w * 0.17, w * 0.17)] + [ink(ball(0.045, knob, "gold", seg=8), 0.016)]


def saddle(w, d, h, z, mat, at=(0, 0), over=0.2, thick=0.17, sag=1.3, peak=0.1, n=7):
    """Ortası bel vermiş kalın masal çatısı; mahya y boyunca, tepede öne taşar. Kiremitler yokuş aşağı dizilir."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    hw, size = w / 2 + over, kit.SPEC[mat].get("meters", 1)
    rows = []
    for i in range(-n, n + 1):
        s = i / n
        x, top = s * hw, h * (1 - abs(s)) ** sag + 0.05 * abs(s) ** 6
        y = d / 2 + over * 0.7 + peak * (1 - abs(s))
        rows.append([bm.verts.new((at[0] + x, at[1] + sy * y, z + top - t)) for t in (0, thick) for sy in (-1, 1)])
    for a, b in zip(rows, rows[1:]):
        for quad in ((a[0], b[0], b[1], a[1]), (a[2], a[3], b[3], b[2]), (a[0], a[2], b[2], b[0]), (a[1], b[1], b[3], a[3])):
            bm.faces.new(quad)
    bm.faces.new((rows[0][0], rows[0][1], rows[0][3], rows[0][2]))
    bm.faces.new((rows[-1][0], rows[-1][2], rows[-1][3], rows[-1][1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    slope = math.hypot(1, h / hw)
    for f in bm.faces:
        for loop in f.loops:
            c = loop.vert.co
            loop[uv].uv = (c.y / size, -abs(c.x - at[0]) * slope / size + (0 if f.normal.z > 0.1 else c.z / size))
    roof = kit.finish(bm, "saddle", mat, 50)
    roof["own_uv"] = 1
    wall = [(-w / 2, -0.05), (w / 2, -0.05)] + [(s * w / 2, max(-0.05, h * (1 - abs(s) * w / 2 / hw) ** sag - thick * 0.6)) for s in (k / 6 for k in range(6, -7, -1))]
    return [roof, extrude(wall, d, (at[0], at[1] + d / 2, z), "cream", rot=(90, 0, 0), r=0)]


def cone_roof(r, h, at, mat, seg=14):
    """Ucu sivri, eteği yayvan kule külahı."""
    return [cyl(r, h * 0.3, at, mat, r2=r * 0.62, seg=seg), cyl(r * 0.64, h * 0.7, (at[0], at[1], at[2] + h * 0.28), mat, r2=0.02, seg=seg), ink(ball(0.08, (at[0], at[1], at[2] + h), "gold", seg=10), 0.024)]


def tree(x, y, h=1.0, mat="leaf", z=0.0, seed=0):
    """Küt gövde üstünde üst üste binen bulut yapraklar."""
    rnd = random.Random(seed)
    parts = [upright(cyl(0.1 * h + 0.02, 0.5 * h, (x, y, z), "wood", r2=0.07 * h, seg=9))]
    for dx, dy, dz, s in ((0, 0, 0.78, 0.33), (0.2, -0.06, 0.58, 0.23), (-0.2, 0.03, 0.55, 0.24)):
        s *= rnd.uniform(0.92, 1.08) * h
        parts.append(lump((s, s * 0.9, s * 0.86), (x + dx * h, y + dy * h, z + dz * h), mat, p=2.3, detail=2))
    return parts


def bush(x, y, z, s, mat="leaf"):
    return [lump((s, s * 0.85, s * 0.8), (x, y, z + s * 0.45), mat, p=2.4, detail=2, floor=z), lump((s * 0.6, s * 0.6, s * 0.55), (x + s * 0.95, y - 0.02, z + s * 0.3), mat, p=2.4, detail=2, floor=z)]


def plot(mat):
    return [block((2.75, 3.3, 0.12), (0, 0, 0), mat, top=0.97, r=0.05)]


def suit_shapes(suit, size):
    """Deste işaretinin çokgenleri. Sap ayrı parçadır, böylece kontur girintide bozulmaz."""
    if suit not in ("heart", "spade"):
        return [suit_points(suit, size)]
    k, dy = (1, 0) if suit == "heart" else (-0.94, 0.12)
    body = [(0.89 * math.sin(t) ** 3 * abs(k), (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 18 * k + dy) for t in (2 * math.pi * i / 40 for i in range(40))]
    stem = [] if suit == "heart" else [[(-0.36, -0.95), (0.36, -0.95), (0.13, -0.2), (-0.13, -0.2)]]
    return [[(x * size, y * size) for x, y in p] for p in [body] + stem]


def sign_suit(suit, at, size, depth=0.14, rot=(90, 0, 0), width=0.036):
    """Kalın deste işareti ve üstünde beyaz parıltı."""
    shapes = [ink(extrude(p, depth * (1 - 0.15 * i), (at[0], at[1] + depth * (1 - 0.15 * i) / 2, at[2]), suit, rot=rot, r=size * 0.12 * (1 - 0.5 * i), segments=2), width) for i, p in enumerate(suit_shapes(suit, size))]
    spot = {"heart": (-0.42, 0.34), "club": (-0.1, 0.56), "spade": (-0.36, 0.02), "diamond": (-0.14, 0.28)}[suit]
    shine = [(spot[0] * size + 0.16 * size * math.cos(a) - 0.05 * size * math.sin(a), spot[1] * size + 0.1 * size * math.sin(a) + 0.06 * size * math.cos(a)) for a in (2 * math.pi * i / 12 for i in range(12))]
    return shapes + [ink(extrude(shine, 0.02, (at[0], at[1] - depth / 2 + 0.008, at[2]), "shine", rot=rot, r=0), 0)]


def gem_sign(suit, y=-1.42, x=-1.1):
    """Her arsanın köşesindeki deste işareti."""
    return [ink(upright(cyl(0.045, 0.62, (x, y, 0.1), "wood", seg=8)), 0.026)] + sign_suit(suit, (x, y - 0.02, 0.92), 0.27, 0.12, width=0.032)


def text(body, size, at, mat=INK, depth=0.03, yaw=0, roll=0.0, spacing=1.0):
    """Duvara asılan kalın yazı; at: orta nokta."""
    c = bpy.data.curves.new("t", "FONT")
    c.body, c.size, c.extrude, c.resolution_u = body, size, depth / 2, 2
    c.align_x, c.align_y, c.space_character = "CENTER", "CENTER", spacing
    c.font = bpy.data.fonts.load(str(kit.ROOT / "Assets/Showdown/Resources/Fonts/Grandstander-Black.ttf"), check_existing=True)
    o = bpy.data.objects.new("t", c)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    bm = bmesh.new()
    bm.from_mesh(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh())
    bpy.data.objects.remove(o)
    a = math.radians(yaw)
    kit.place(bm, (at[0] + math.sin(a) * depth / 2, at[1] - math.cos(a) * depth / 2, at[2]), (90, yaw, roll))
    return ink(kit.finish(bm, "text", mat, 30), 0)


# ------------------------------------------------------------------ Masa ve tahta

def table():
    hx = hy = 25.0
    cloth = ink(extrude(kit.rounded_rect(hx, hy, 7), 0.4, (0, 0, -0.4), "table", r=0), 0)
    rim = sweep([(-0.05, -0.3), (-0.05, 0.5), (0.25, 0.95), (0.8, 1.2), (1.9, 1.28), (2.9, 1.2), (3.5, 0.9), (3.75, 0.35), (3.7, -0.5), (3.2, -1.4), (2.7, -3.0), (2.6, -6)], hx, hy, 7, "wood")
    line = ink(sweep([(-1.35, 0.0), (-1.35, 0.035), (-1.1, 0.035), (-1.1, 0.0)], hx, hy, 7, "gold"), 0.05)
    studs = []
    path = kit.rounded_rect(hx + 1.85, hy + 1.85, 8.85)
    loop = [(Vector(a), Vector(b)) for a, b in zip(path, path[1:] + path[:1])]
    left = 0.0
    for a, b in loop:
        length = (b - a).length
        while left < length:
            p = a.lerp(b, left / length)
            studs.append(ink(ball((0.26, 0.26, 0.17), (p.x, p.y, 1.27), "gold", seg=12), 0.05))
            left += 3.05
        left -= length
    return build([cloth, rim, line] + studs, "Table", 0.09)


def board():
    """Karelerin oturduğu tabla: 30 x 30, ortası yeşil çuha."""
    base = extrude(kit.rounded_rect(15.5, 15.5, 0.7), 0.22, (0, 0, 0), "wood", r=0.08)
    trim = ink(sweep([(0, 0.15), (0, 0.33), (0.08, 0.4), (0.26, 0.4), (0.34, 0.33), (0.34, 0.1)], 15.28, 15.28, 0.45, "gold", seg=5), 0.045)
    cloth = ink(box((20.7, 20.7, 0.06), (0, 0, 0.2), "felt", r=0), 0)
    inner = ink(sweep([(0, 0.2), (0, 0.34), (0.06, 0.4), (0.2, 0.4), (0.26, 0.34), (0.26, 0.2)], 10.18, 10.18, 0.1, "gold", seg=2), 0.045)
    return build([base, trim, cloth, inner], "Board", 0.06)


def tile(w, d, name):
    """Yüzü Unity'de ayrı bir dörtgenle kaplanan kare gövdesi. x: yola dik, y: yol boyunca."""
    return build([box((w - 0.1, d - 0.1, 0.16), (0, 0, 0), "gold", r=0.05)], name, 0.045)


# ------------------------------------------------------------------ Mahalleler (1-4. seviye)

def chimney(x, y, z, h=0.85, mat="brick"):
    return [block((0.3, 0.3, h), (x, y, z), mat, top=1.1, r=0.03, rot=(0, 5, 0)), block((0.44, 0.44, 0.13), (x + 0.075, y, z + h - 0.03), "stone", r=0.03, rot=(0, 5, 0))]


def heart(level):
    """Tuğla evler: kır evinden kupa şatosuna."""
    p = plot("grass") + gem_sign("heart") + [ink(block((0.62, 0.8, 0.03), (0.1, -1.1, 0.11), "stone", r=0.01), 0.02)]
    floors = min(level, 3)
    fh, w, d = 0.92, 1.75 if level < 3 else 1.6, 1.8
    h, cx, cy, grow = fh * floors, 0.1 if level < 3 else -0.35, 0.35, 1 + 0.035 * floors
    front = lambda z: cy - d / 2 * (1 + (grow - 1) * (z - 0.1) / h)
    side = lambda z: w / 2 * (1 + (grow - 1) * (z - 0.1) / h)
    p += [block((w + 0.14, d + 0.14, 0.16), (cx, cy, 0.1), "stone", r=0.04), block((w, d, h), (cx, cy, 0.1), "brick", top=grow, r=0.06)]
    p += saddle(w * grow, d * grow, 0.95, 0.06 + h, "roof", at=(cx, cy))
    p += door((cx, front(0.5), 0.24), 0.52, 0.8, "heart")
    p += round_window((cx, cy - d * grow / 2 - 0.0, h + 0.36), 0.17) if level > 1 else []
    for f in range(1, floors):
        z = 0.1 + fh * f
        p.append(ink(block((w * (1 + (grow - 1) * f / floors) + 0.1, d * (1 + (grow - 1) * f / floors) + 0.1, 0.1), (cx, cy, z - 0.02), "cream", r=0.03), 0.028))
        for sx in (-0.42, 0.42):
            p += window((cx + sx, front(z + 0.4), z + 0.22), shape=arch, h=0.5)
    for f in range(floors):
        z = 0.34 + fh * f
        for sx in (-1, 1):
            if level >= 3 and sx > 0 and f == 0:
                continue
            p += window((cx + sx * side(z + 0.25), cy - 0.1, z), 0.42, 0.44, yaw=90 * sx)
    if level < 4:
        p += chimney(cx + w * 0.3, cy + 0.45, 0.45 + h)
    if level >= 2:
        p += bush(1.0, -0.95, 0.1, 0.24)
    if level >= 3:
        p += [block((1.05, 1.4, 1.35), (0.86, 0.5, 0.1), "brick", top=1.04, r=0.05)] + saddle(1.09, 1.46, 0.55, 1.4, "roof", at=(0.86, 0.5), over=0.14)
        p += window((0.9, -0.23, 0.5), 0.46, 0.5, shape=arch)
    if level >= 4:
        x, y = 0.9, 1.1
        p += [cyl(0.44, 3.9, (x, y, 0.1), "brick", r2=0.5, seg=14, r=0.03), ink(ring(0.5, 0.07, (x, y, 3.95), "cream", seg=18), 0.028)] + cone_roof(0.78, 1.25, (x, y, 3.98), "roof_red")
        p += window((x, y - 0.47, 2.75), 0.3, 0.55, shape=arch) + window((x, y - 0.46, 1.85), 0.3, 0.5, shape=arch) + sign_suit("heart", (x, y, 5.55), 0.4, 0.18)
    return build(p, f"Heart_{level}")


def logs(x, y, z, w, d, n, r=0.11):
    """Üst üste yatık tomruklardan kulübe duvarı; köşelerden uçları taşar."""
    out = [box((w, d, 2 * r * n), (x, y, z), "wood", r=0)]
    ink(out, 0)
    for k in range(n):
        for s in (-1, 1):
            out += [cyl(r, w + 0.34, (x - w / 2 - 0.17, y + s * d / 2, z + r * (2 * k + 1)), "plank", rot=(0, 90, 0), seg=9), cyl(r, d + 0.34, (x + s * w / 2, y + d / 2 + 0.17, z + r * (2 * k + 1) + 0.03), "plank", rot=(90, 0, 0), seg=9)]
    return out


def club(level):
    """Orman: tomruk kulübeden dev ağaç eve."""
    p = plot("grass") + gem_sign("club")

    def cabin(x, y, z, w, d, n, roof="roof_green"):
        h = 0.22 * n
        q = logs(x, y, z, w, d, n) + saddle(w + 0.1, d + 0.1, h * 0.85, z + h - 0.05, roof, at=(x, y), over=0.22)
        q += door((x - 0.12, y - d / 2 - 0.1, z + 0.02), 0.38, h * 0.86, "wood")
        return q + window((x + w * 0.3, y - d / 2 - 0.1, z + h * 0.36), 0.26, 0.28)

    p += cabin(0.3, 0.3, 0.12, 1.3, 1.2, 4)
    p += tree(-0.92, 0.95, 1.9, seed=1, z=0.1) + bush(-0.7, -0.6, 0.1, 0.26, "leaf_light")
    if level >= 2:
        p += tree(1.05, 1.35, 2.3, "leaf", seed=3, z=0.1) + bush(0.95, -0.85, 0.1, 0.28)
        p += [ink(lump((0.42, 0.28, 0.05), (-0.05, -1.22, 0.11), "window_blue", p=2, detail=2), 0.03)]
        p += [cyl(0.05, 0.22, (x, -1.0, 0.1), "cream", seg=8) for x in (0.52,)] + [lump((0.16, 0.16, 0.1), (0.52, -1.0, 0.36), "heart", p=2, detail=2, floor=0.3)]
    if level >= 3:
        # Ağaç ev: gövde, döşeme, kulübe, ip merdiven
        x, y = -0.42, 1.0
        p += [upright(cyl(0.44, 2.3, (x, y, 0.1), "wood", r2=0.27, seg=12)), block((2.0, 1.75, 0.16), (x, y, 2.25), "plank", r=0.04)] + cabin(x, y + 0.08, 2.41, 1.0, 0.85, 3)
        p += [ink(box((0.06, 0.06, 2.2), (x - 0.35 + i * 0.34, 0.08, 0.1), "plank", rot=(-3, 0, 0), r=0), 0.02) for i in range(2)]
        p += [ink(box((0.4, 0.08, 0.07), (x - 0.18, 0.08 + i * 0.016, 0.38 + i * 0.33), "plank", r=0), 0.02) for i in range(6)]
    if level >= 4:
        x, y = -0.42, 1.15
        p += [upright(cyl(0.24, 1.5, (x, y + 0.3, 3.0), "wood", seg=10))]
        for i, (dx, dy, dz, s) in enumerate(((0, 0.25, 4.75, 0.95), (0.85, 0.2, 4.3, 0.66), (-0.85, 0.2, 4.3, 0.68), (0.45, -0.3, 4.2, 0.55), (-0.45, -0.3, 4.18, 0.55))):
            p.append(lump((s, s * 0.85, s * 0.78), (x + dx, y + dy, dz), "leaf_light" if i > 2 else "leaf", p=2.3, detail=2))
        p += sign_suit("club", (x, y - 0.62, 4.9), 0.5, 0.2)
        p += [ink(ball(0.08, (x - 0.85 + 0.42 * i, 0.08, 2.18 - 0.05 * (2 - abs(i - 2))), "window", seg=8), 0.022) for i in range(5)]
    return build(p, f"Club_{level}")


def spade(level):
    """Gökdelenler: yukarı doğru şişen, hafif eğri kuleler."""
    p = plot("stone") + gem_sign("spade")
    rnd = random.Random(level)

    def tower(x, y, w, d, floors, mat="tower", spire=0.0, lean=0.0, ground=True):
        h, top = floors * 0.52 + 0.2, 1.14
        q = [block((w, d, h), (x, y, 0.1), mat, top=top, r=0.08, lean=(lean, 0))]
        cap = (x + lean, y, 0.1 + h)
        q += [block((w * top + 0.16, d * top + 0.16, 0.16), (cap[0], cap[1], cap[2] - 0.03), "steel", r=0.04), block((w * 0.6, d * 0.6, 0.3), (cap[0], cap[1], cap[2] + 0.12), mat, top=0.85, r=0.05)]
        for f in range(floors):
            z = 0.34 + 0.52 * f
            g = 1 + (top - 1) * (z + 0.05) / h
            sx = x + lean * (z + 0.05) / h
            cols = max(2, int(w / 0.42))
            for c in range(cols):
                if f == 0 and ground:
                    break
                q += window((sx + (c - (cols - 1) / 2) * w * g / (cols + 0.1), y - d / 2 * g, z), 0.25, 0.32, glass=rnd.choice(("window", "window", "window_blue", "window_dark")), frame=None, bars=False)
            cols = max(2, int(d / 0.5))
            for s in (-1, 1):
                for c in range(cols):
                    q += window((sx + s * w / 2 * g, y + (c - (cols - 1) / 2) * d * g / (cols + 0.1), z), 0.25, 0.32, yaw=90 * s, glass=rnd.choice(("window", "window_blue", "window_dark")), frame=None, bars=False)
        if ground:
            q += door((x, y - d / 2, 0.12), 0.5, 0.56, "window_blue", "steel")
            q += [ink(block((0.95, 0.34, 0.1), (x, y - d / 2 - 0.14, 0.78), "spade", r=0.03), 0.03)]
        if spire:
            q += [cyl(0.07, spire, (cap[0], cap[1], cap[2] + 0.38), "steel", r2=0.02, seg=8), ink(ball(0.1, (cap[0], cap[1], cap[2] + 0.38 + spire), "heart", seg=10), 0.028)]
        return q

    if level == 1:
        p += tower(0.15, 0.4, 1.45, 1.4, 4)
        p += [cyl(0.22, 0.34, (0.55, 0.75, 2.75), "plank", seg=12), cyl(0.27, 0.2, (0.55, 0.75, 3.09), "roof", r2=0.02, seg=12)]
    elif level == 2:
        p += tower(0.15, 0.45, 1.35, 1.35, 7, spire=0.6, lean=0.06)
    elif level == 3:
        p += tower(-0.42, 0.6, 1.1, 1.2, 8, spire=0.7, lean=-0.07) + tower(0.78, 0.25, 0.9, 1.05, 5, "tower_light", lean=0.05)
    else:
        p += tower(0.05, 0.85, 1.15, 1.1, 10, spire=0.8, ground=False) + tower(-0.82, 0.05, 0.78, 0.9, 7, "tower_light", lean=-0.06) + tower(0.88, 0.0, 0.78, 0.9, 5, "tower_light", lean=0.06)
        p += sign_suit("spade", (0.05, 0.12, 4.75), 0.55, 0.2)
    return build(p, f"Spade_{level}")


def diamond(level):
    """Kumtaşı saraylar, altın soğan kubbeler."""
    p = plot("sand") + gem_sign("diamond")

    def dome(x, y, z, r, mat="gold"):
        prof = [(1.55, 0.03), (1.2, 0.13), (0.95, 0.42), (0.68, 0.82), (0.35, 1.02), (0.08, 0.95), (-0.05, 0.8)]
        shape = toon.loft([(z + 0.16 + k * r, x, y, q * r, q * r) for k, q in prof], mat, top=0.02, bottom=0.01, seg=18, rows=10, p=2)
        return [cyl(r * 0.94, 0.2, (x, y, z), "cream", seg=18, r=0.03), shape, ink(ball(0.07, (x, y, z + 0.2 + r * 1.6), "diamond", seg=8), 0.024)]

    w, d, h = 2.05, 1.6, 1.1 + 0.15 * level
    p += [block((w + 0.35, d + 0.6, 0.16), (0.05, 0.3, 0.1), "cream", r=0.05), block((w + 0.15, d + 0.38, 0.14), (0.05, 0.3, 0.25), "cream", r=0.04)]
    p += [block((w, d - 0.35, h), (0.05, 0.45, 0.37), "sand", top=1.03, r=0.05), block((w + 0.28, d + 0.18, 0.2), (0.05, 0.3, 0.36 + h), "cream", r=0.05)]
    for x in (-0.82, -0.38, 0.48, 0.92):
        p += [cyl(0.1, h - 0.1, (x, -0.42, 0.42), "cream", r2=0.085, seg=12), ink(block((0.28, 0.28, 0.09), (x, -0.42, 0.37), "gold", r=0.02), 0.026), ink(block((0.28, 0.28, 0.1), (x, -0.42, 0.27 + h), "gold", r=0.02), 0.026)]
    p += door((0.05, -0.18, 0.37), 0.5, 0.9, "diamond", "gold")
    for s in (-1, 1):
        p += window((0.05 + s * (w / 2 + 0.01), 0.45, 0.72), 0.5, 0.6, yaw=90 * s, shape=arch, frame="gold", glass="window_blue")
    top = 0.54 + h
    if level == 1:
        p += dome(0.05, 0.45, top, 0.42)
    if level in (2, 3):
        p += dome(0.05, 0.45, top, 0.66)
    if level == 2:
        p += dome(-0.72, 0.1, top, 0.24, "diamond") + dome(0.82, 0.1, top, 0.24, "diamond")
    if level >= 3:
        for sx in (-1, 1):
            x = 0.05 + sx * 1.0
            p += [cyl(0.34, 2.9, (x, 1.05, 0.24), "sand", r2=0.38, seg=14)] + [ink(ring(0.37, 0.06, (x, 1.05, z), "gold", seg=18), 0.026) for z in (1.5, 3.1)]
            p += window((x, 1.05 - 0.37, 2.15), 0.26, 0.5, shape=arch, frame="cream") + dome(x, 1.05, 3.12, 0.44, "diamond")
    if level >= 4:
        p += [cyl(0.6, 1.5, (0.05, 0.75, top), "sand", r2=0.66, seg=18), ink(ring(0.67, 0.07, (0.05, 0.75, top + 1.48), "gold", seg=22), 0.03)] + dome(0.05, 0.75, top + 1.5, 0.82)
        p += window((0.05, 0.11, top + 0.5), 0.4, 0.7, shape=arch, frame="gold") + sign_suit("diamond", (0.05, -0.42, top + 0.3), 0.42, 0.18)
    return build(p, f"Diamond_{level}")


def sale_sign():
    """Sahipsiz arsa: çim parsel, kazıklar ve eğri tahta tabela."""
    p = plot("grass") + [ink(block((1.9, 2.1, 0.05), (0.05, 0.4, 0.1), "plank", r=0.02), 0.03)]
    for x, y in ((-1, -0.75), (1.1, -0.75), (-1, 1.5), (1.1, 1.5)):
        p += [upright(cyl(0.07, 0.42, (x, y, 0.1), "wood", r2=0.05, seg=8)), ink(ball(0.08, (x, y, 0.55), "heart", seg=8), 0.024)]
    p += [upright(block((0.13, 0.11, 1.25), (sx * 0.5, -1.12, 0.1), "wood", r=0.02, rot=(0, sx * 3, 0))) for sx in (-1, 1)]
    p += [block((1.72, 0.14, 0.66), (0, -1.2, 0.72), "plank", r=0.05, rot=(0, -3, 0)), text("SATILIK", 0.46, (0.0, -1.271, 1.02), depth=0.004, roll=3, spacing=1.1)]
    return build(p + bush(0.95, -1.25, 0.1, 0.16), "SaleSign")


# ------------------------------------------------------------------ Özel kare maketleri

def pedestal(r=0.75, h=0.5, mat="wood"):
    return [cyl(r, 0.2, (0, 0, 0), mat, r=0.05, seg=20), cyl(r * 0.72, h, (0, 0, 0.1), mat, r2=r * 0.62, seg=20), cyl(r * 0.86, 0.14, (0, 0, h + 0.04), "gold", r=0.04, seg=20)]


def suit_prop(suit):
    return build(pedestal() + sign_suit(suit, (0, 0, 1.68), 0.95, 0.46, width=0.045), f"Prop_{suit.capitalize()}", 0.04)


def start_prop():
    p = []
    for sx in (-1, 1):
        p += [block((0.85, 0.85, 0.36), (sx * 1.75, 0, 0), "stone", r=0.06), cyl(0.26, 2.7, (sx * 1.75, 0, 0.32), "cream", r2=0.23, seg=14), block((0.7, 0.7, 0.2), (sx * 1.75, 0, 2.96), "gold", r=0.05)]
        p += [ink(ring(0.27, 0.06, (sx * 1.75, 0, z), "heart", seg=16), 0.026) for z in (0.9, 1.7, 2.5)]
    p += [block((4.5, 0.6, 0.66), (0, 0, 3.12), "wood", r=0.08, top=1.03)]
    p += [text("BAŞLANGIÇ", 0.72, (0, -0.31, 3.45), "window", 0.05), text("BAŞLANGIÇ", 0.72, (0, 0.31, 3.45), "window", 0.05, yaw=180)]
    star = [(x * 0.82, y * 0.82) for x, y in toon.star(5, 0.5, 1)]
    return build(p + [extrude(star, 0.3, (0, 0.15, 4.42), "gold", rot=(90, 0, 0), r=0.08)], "Prop_Start", 0.045)


def jail_prop():
    p = [block((3.1, 2.5, 0.25), (0, 0, 0), "stone", r=0.07), block((3.15, 2.55, 0.34), (0, 0, 2.5), "stone", r=0.09, top=0.94)]
    for i in range(7):
        p += [cyl(0.075, 2.34, (-1.35 + 0.45 * i, y, 0.2), "iron", seg=9) for y in (-1.05, 1.05)]
    for i in range(1, 5):
        p += [cyl(0.075, 2.34, (x, -1.05 + 0.42 * i, 0.2), "iron", seg=9) for x in (-1.35, 1.35)]
    p += [block((2.86, 0.15, 0.15), (0, y, 2.1), "iron", r=0.03) for y in (-1.05, 1.05)]
    p += [block((0.42, 0.2, 0.42), (0.45, -1.2, 1.0), "gold", r=0.06), ring(0.14, 0.045, (0.45, -1.2, 1.44), "steel", rot=(90, 0, 0), seg=14), on_wall([(0.05 * math.cos(a), 0.05 * math.sin(a)) for a in (2 * math.pi * i / 10 for i in range(10))] , 0.02, (0.45, -1.3, 1.24), INK, sink=0), on_wall(rect(0.045, 0.14, -0.15), 0.02, (0.45, -1.3, 1.24), INK, sink=0)]
    p += [block((1.5, 0.6, 0.14), (-0.45, 0.65, 0.55), "plank", r=0.03), block((0.45, 0.5, 0.14), (-0.95, 0.65, 0.68), "cream", r=0.05)]
    return build(p, "Prop_Jail", 0.036)


def police_prop():
    p = [block((3.0, 2.2, 0.18), (0, 0, 0), "stone", r=0.05), block((2.4, 1.6, 1.75), (0, 0.15, 0.16), "cream", top=1.05, r=0.07), block((2.72, 1.9, 0.26), (0, 0.15, 1.86), "sky", r=0.07)]
    front = lambda z: 0.15 - 0.8 * (1 + 0.05 * (z - 0.16) / 1.75)
    p += door((0, front(0.5), 0.18), 0.62, 0.95, "sky", "steel") + window((-0.8, front(0.8), 0.6), 0.46, 0.5, glass="window_blue") + window((0.8, front(0.8), 0.6), 0.46, 0.5, glass="window_blue")
    p += [block((1.5, 0.2, 0.5), (0, -0.78, 1.5), "cobalt", r=0.05), text("POLİS", 0.48, (0, -0.88, 1.745), "shine", 0.03)]
    p += [block((1.15, 0.45, 0.13), (0, 0.15, 2.1), "steel", r=0.03), lump((0.26, 0.21, 0.24), (-0.3, 0.15, 2.28), "heart", detail=2, floor=2.2), lump((0.26, 0.21, 0.24), (0.3, 0.15, 2.28), "cobalt", detail=2, floor=2.2)]
    p += [window_ for s in (-1, 1) for window_ in window((s * 1.22, 0.15, 0.65), 0.5, 0.5, yaw=90 * s, glass="window_blue")]
    star = [(x * 0.3, y * 0.3) for x, y in toon.star(5, 0.5, 1)]
    return build(p + [on_wall(star, 0.1, (0, -0.62, 2.45), "gold", r=0.02), ink(cyl(0.04, 0.4, (0, -0.6, 2.05), "steel", seg=8), 0.024)], "Prop_Police")


def park_prop():
    p = [cyl(1.9, 0.14, (0, 0, 0), "grass", seg=28, r=0.05), cyl(1.0, 0.2, (0, 0.1, 0.1), "stone", seg=8, r=0.04)]
    for i in range(6):
        a = math.radians(30 + 60 * i)
        p.append(cyl(0.085, 1.35, (0.8 * math.cos(a), 0.1 + 0.8 * math.sin(a), 0.28), "cream", seg=9))
    p += [cyl(1.2, 0.14, (0, 0.1, 1.6), "cream", seg=12, r=0.03), cyl(1.28, 0.36, (0, 0.1, 1.74), "roof_red", r2=0.85, seg=12), cyl(0.87, 0.62, (0, 0.1, 2.08), "roof_red", r2=0.06, seg=12), ball(0.14, (0, 0.1, 2.76), "gold", seg=12)]
    for i, (x, y, h) in enumerate(((-1.4, 0.75, 2.0), (1.35, 0.85, 2.4), (1.5, -0.7, 1.35))):
        p += tree(x, y, h, "leaf" if i % 2 else "leaf_light", 0.1, seed=20 + i)
    p += bush(-1.3, -0.85, 0.12, 0.3) + [ink(lump((0.5, 0.3, 0.05), (0.1, -1.3, 0.14), "window_blue", p=2, detail=2), 0.03)]
    return build(p, "Prop_Park", 0.04)


def draw_prop(n):
    """Kartların yüzü Unity'de eklenir; burada yalnızca sehpa var."""
    p = pedestal(0.85, 0.45)
    for i in range(n):
        x = (i - (n - 1) / 2) * 0.75
        p += [block((0.66, 0.36, 0.14), (x, 0, 0.6), "gold", r=0.04), ink(block((0.54, 0.08, 0.24), (x, -0.11, 0.7), "gold", r=0.02), 0.026), ink(block((0.54, 0.08, 0.32), (x, 0.11, 0.7), "gold", r=0.02), 0.026)]
    return build(p, f"Prop_Draw{n}")


def spy_prop():
    """Kaideye oturmuş, göz kapağı yarı inik kocaman göz."""
    eye = ball(0.72, (0, 0, 1.5), "ivory", seg=24)
    face = toon.Surface(eye)
    front = face.frame(0, 1.44)
    iris = face.patch(toon.circle(), front, "diamond", size=0.34, ink=0.035, lift=0.01) + face.patch(toon.circle(), front, INK, size=0.16, ink=0, lift=0.02) + face.patch(toon.circle(), front, "shine", at=(-0.12, 0.13), size=0.065, ink=0, lift=0.03)
    veins = [v for pts in (([(-0.62, 0.0), (-0.5, 0.03), (-0.44, -0.03)]), ([(0.62, -0.1), (0.52, -0.06), (0.46, -0.12)]), ([(0.58, 0.1), (0.5, 0.07), (0.45, 0.1)])) for v in face.stroke(pts, front, 0.03, "heart", lift=0.01)]
    lid = bpy.data.objects.new("lid", None)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=14, radius=0.79)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0.2), plane_no=(0, 0.25, 1), clear_inner=True)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])
    kit.place(bm, (0, 0, 1.5))
    lid = kit.finish(bm, "lid", "roof", 50)
    lashes = [toon.horn([(0.8 * math.sin(a), -0.76 * math.cos(a) + 0.02, 1.83), (0.95 * math.sin(a), -0.93 * math.cos(a), 1.9), (1.05 * math.sin(a), -1.0 * math.cos(a), 2.06)], 0.05, INK, seg=6, rows=4) for a in (-0.75, -0.25, 0.25, 0.75)]
    return build(pedestal(0.8, 0.6) + [eye, lid] + iris + veins + lashes, "Prop_Spy", 0.042)


def swap_prop():
    """Birbirini kovalayan iki dolgun ok."""
    p = pedestal(0.8, 0.45)
    for k in (0, 180):
        pts = [(r * math.cos(math.radians(a)), r * math.sin(math.radians(a))) for r, span in ((0.92, range(15, 111, 8)), (0.5, range(111, 14, -8))) for a in span]
        # Ok başı: yayın ucunda, gidiş yönüne bakan üçgen
        a = math.radians(111)
        tip = [(1.16 * math.cos(a), 1.16 * math.sin(a)), (0.71 * math.cos(a) - 0.62 * math.sin(a), 0.71 * math.sin(a) + 0.62 * math.cos(a)), (0.26 * math.cos(a), 0.26 * math.sin(a))]
        shape = pts[:12] + [(0.92 * math.cos(a), 0.92 * math.sin(a))] + tip + pts[12:]
        c, s = math.cos(math.radians(k)), math.sin(math.radians(k))
        p.append(extrude([(x * c - y * s, x * s + y * c) for x, y in shape], 0.34, (0, 0.17, 1.72), "sky", rot=(90, 0, 0), r=0.06, smooth=40))
    return build(p, "Prop_Swap", 0.042)


def flag():
    """Arsa sahibinin bayrak direği; bayrağın yüzü ve rengi Unity'de eklenir."""
    return build([upright(cyl(0.06, 2.35, (0, 0, 0), "plank", seg=9)), ball(0.11, (0, 0, 2.4), "gold", seg=10)], "FlagPole", 0.03)


# ------------------------------------------------------------------ Küçük parçalar

CHIPS = {"red": "heart", "green": "club", "blue": "cobalt", "black": "black"}


def chip(color):
    """Yarıçapı 1, kalınlığı 0.26 olan poker fişi."""
    mat = CHIPS[color]
    p = [cyl(1, 0.26, (0, 0, 0), mat, r=0.06, seg=28), ink(cyl(0.66, 0.275, (0, 0, -0.0075), "ivory", seg=24), 0.03), ink(cyl(0.5, 0.29, (0, 0, -0.015), mat, seg=20), 0.025)]
    for i in range(6):
        a = i * 60
        p.append(ink(box((0.3, 0.36, 0.272), (0.87 * math.cos(math.radians(a)), 0.87 * math.sin(math.radians(a)), -0.006), "ivory", rot=(0, 0, a), r=0), 0.022))
    return build(p, f"Chip_{color.capitalize()}", 0.04)


def coin():
    p = [cyl(0.5, 0.12, (0, 0, 0), "gold", r=0.03, seg=22), ink(ring(0.4, 0.022, (0, 0, 0.12), INK, seg=22), 0), ink(extrude(suit_points("spade", 0.26), 0.02, (0, 0, 0.115), INK, r=0), 0)]
    return build(p, "Coin", 0.035)


def dice_body():
    """1 birimlik, merkezi orijinde zar gövdesi; noktalar Unity'de yerleştirilir ki yüzler kesin doğru olsun."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    kit.bevel(bm, 0.15, 4)
    return build([kit.finish(bm, "dice", "ivory", 60)], "Dice", 0.032)


def deck_tray():
    p = [block((3.5, 2.6, 0.18), (0, 0, 0), "wood", r=0.06)]
    p += [ink(block((0.1, 2.24, 0.34), (x + sx * 0.79, 0, 0.14), "gold", r=0.03), 0.03) for x in (-0.85, 0.85) for sx in (-1, 1)]
    return build(p, "DeckTray", 0.045)


def lamp():
    """Masanın üstünde asılı duran yeşil bilardo lambası."""
    p = [cyl(5.2, 2.2, (0, 0, 0), "club", r2=1.6, seg=32), ring(5.2, 0.24, (0, 0, 0), "gold", seg=40), cyl(4.9, 0.05, (0, 0, 0.06), "lamp", seg=32), cyl(1.65, 0.6, (0, 0, 2.15), "gold", r=0.1, seg=20), cyl(0.16, 30, (0, 0, 2.6), "iron", seg=8)]
    return build(p, "Lamp", 0.12)


# ------------------------------------------------------------------ Liste

MODELS = {"Table": table, "Board": board, "Tile_Edge": lambda: tile(4.5, 3.0, "Tile_Edge"), "Tile_Corner": lambda: tile(4.5, 4.5, "Tile_Corner"), "SaleSign": sale_sign, "FlagPole": flag,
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
