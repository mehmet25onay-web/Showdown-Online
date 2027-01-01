"""Masanın çevresindeki poker kulübünü çizgi film tarzında 360 derece panorama olarak çizer.

Kullanım: python Tools/Art/room.py [genişlik] [örnek] [dilim toplam]   (dilim: 0..toplam-1, paralel çizim için)
          python Tools/Art/room.py birles toplam
Çıktı:    Assets/Showdown/Art/Environment/room.png
Ölçek:    1 metre = 24 birim; masa yüzeyi z = 0, zemin z = -18.
"""
import math
import random
import sys

import bpy
from mathutils import Matrix, Vector

import kit
import toon
from kit import ball, box, cyl
from toon import lump

FLOOR, HX, HY, TOP = -18, 150, 120, 82
OUT = kit.ART / "Environment/room.png"
rnd = random.Random(11)

# Oda, öndeki masayla yarışmasın diye daha koyu ve az doygun tonlarda.
COLORS = {
    "r_wall": ("#5d8f86", "#47736f"), "r_wood": ("#7d4a3c", "#5a3336"), "r_panel": ("#8f5845", "#693d3b"), "r_floor": ("#8a5742", "#65403c"), "r_rug": ("#a4434f", "#7c3147"), "r_rug2": ("#d99a54", "#ab6f4a"),
    "r_gold": ("#e0a847", "#a86c3c"), "r_night": ("#2c3570", "#2c3570"), "r_moon": ("#fff3c4", "#fff3c4"), "r_city": ("#1c2150", "#1c2150"), "r_city2": ("#3d478c", "#3d478c"), "r_lit": ("#ffcf6b", "#ffcf6b"),
    "r_curtain": ("#b8404c", "#7f2c47"), "r_leather": ("#a4453f", "#6f2d3c"), "r_ceiling": ("#6b4a48", "#54393f"), "r_lamp": ("#fff0b8", "#fff0b8"), "r_shade": ("#3a2830", "#3a2830"),
    "r_bottle1": ("#d98a3a", "#a35f36"), "r_bottle2": ("#57a05e", "#3b7452"), "r_bottle3": ("#c34a4a", "#8b3247"), "r_bottle4": ("#8db6c9", "#6488a6"), "r_label": ("#f3e2bd", "#cbb096"),
    "r_book1": ("#b5484a", "#833449"), "r_book2": ("#4c8a66", "#35624f"), "r_book3": ("#4d6bab", "#374a80"), "r_book4": ("#dba04f", "#a56f43"), "r_book5": ("#80609f", "#5b4377"),
    "r_sky": ("#8cc4dc", "#8cc4dc"), "r_sun": ("#ffd76a", "#ffd76a"), "r_hill": ("#6fae64", "#6fae64"), "r_hill2": ("#4b8a63", "#4b8a63"), "r_ape": ("#8a5a40", "#8a5a40"), "r_face": ("#e0aa78", "#e0aa78"), "r_red": ("#c9484b", "#c9484b"), "r_green": ("#4f9a5e", "#35704f")}


def put(side, objs, width=0.55):
    """Parçaları konturuyla birlikte verilen duvara yerleştirir. side: 0 kuzey, 1 doğu, 2 güney, 3 batı."""
    root = bpy.data.objects.new("g", None)
    bpy.context.scene.collection.objects.link(root)
    for o in [o for o in objs if o.get("ink", width) > 0]:
        objs.append(toon.outline(o, o.get("ink", width)))
    for o in objs:
        col = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        col.data.foreach_set("color", [1.0] * (4 * len(o.data.vertices)))
        kit.box_uv(o)
        o.parent = root
    root.rotation_euler.z = math.radians(-90 * side) if side < 4 else side


def flat(o, width=0.0):
    o["ink"] = width
    return o


def wall(side):
    length, dist = (HX, HY) if side % 2 == 0 else (HY, HX)
    o = [flat(box((2 * length, 2, TOP - FLOOR), (0, dist + 1, FLOOR), "r_wall", r=0)), flat(box((2 * length, 3, 34), (0, dist, FLOOR), "r_wood", r=0)), box((2 * length, 4.5, 2.6), (0, dist - 0.6, FLOOR + 34), "r_gold", r=0.5), box((2 * length, 6, 5), (0, dist, TOP - 5), "r_wood", r=0.6), box((2 * length, 5, 4), (0, dist, FLOOR), "r_wood", r=0.5)]
    n = 9 if side % 2 == 0 else 7
    for i in range(n):
        x = (i - (n - 1) / 2) * (2 * length / n)
        o += [box((2 * length / n - 7, 1.6, 23), (x, dist - 1.8, FLOOR + 7), "r_panel", r=0.6), flat(box((2 * length / n - 15, 1.0, 15), (x, dist - 2.6, FLOOR + 11), "r_wood", r=0.4), 0.35)]
    # Duvar kâğıdı: seyrek deste işaretleri
    for i in range(int(length / 9)):
        for j in range(3):
            x = -length + 9 + i * 18 + 9 * (j % 2)
            o.append(flat(kit.extrude(kit.suit_points(("heart", "club", "spade", "diamond")[(i + j) % 4], 2.3), 0.2, (x, dist - 0.1, FLOOR + 46 + j * 15), "r_wall2", rot=(90, 0, 0), r=0)))
    put(side, o)


def back_bar():
    y, o = HY - 5, [box((156, 3, 62), (0, HY - 1.5, FLOOR + 33), "r_wood", r=0.3)]
    for lvl in range(4):
        z = FLOOR + 34 + lvl * 14
        o += [box((152, 9, 1.4), (0, y - 1, z), "r_gold", r=0.3)]
        x = -71
        while x < 71:
            r, h = rnd.uniform(1.3, 2.1), rnd.uniform(5, 7.6)
            m = rnd.choice(["r_bottle1", "r_bottle2", "r_bottle3", "r_bottle4", "r_bottle1"])
            if rnd.random() < 0.9:
                o += [flat(cyl(r, h, (x, y - 2, z + 1.4), m, seg=10, r=0.3), 0.35), flat(cyl(r * 0.42, h * 0.5, (x, y - 2, z + 1.2 + h), m, seg=8), 0.35), flat(cyl(r * 1.03, h * 0.36, (x, y - 2, z + 1.6 + h * 0.25), "r_label", seg=10), 0.2)]
            x += 2 * r + rnd.uniform(0.6, 1.6)
    o += [box((165, 16, 26), (0, y - 34, FLOOR), "r_wood", r=0.6), box((172, 21, 3), (0, y - 34, FLOOR + 26), "r_panel", r=0.8)]
    o += [box((20, 1, 17), (x, y - 42.4, FLOOR + 5), "r_panel", r=0.6) for x in range(-69, 70, 23)]
    for x in range(-66, 67, 33):
        o += [cyl(6, 2.6, (x, y - 56, FLOOR + 15), "r_leather", seg=18, r=0.8), cyl(0.9, 15, (x, y - 56, FLOOR), "r_gold", seg=8), cyl(4.6, 1, (x, y - 56, FLOOR), "r_gold", seg=16)]
    put(0, o)


def windows_night():
    o = []
    for i in range(3):
        x = (i - 1) * 68
        o += [flat(box((44, 1, 62), (x, HX - 1.5, FLOOR + 26), "r_night", r=0))]
        for _ in range(16):
            o.append(flat(kit.extrude([(0.7 * math.cos(a) * (1 if k % 2 else 0.4), 0.7 * math.sin(a) * (1 if k % 2 else 0.4)) for k, a in enumerate(math.pi * q / 4 for q in range(8))], 0.1, (x + rnd.uniform(-20, 20), HX - 2.1, FLOOR + rnd.uniform(56, 86)), "r_moon", rot=(90, 0, 0), r=0)))
        for k in range(7):
            w, h, cx = rnd.uniform(5, 8.5), rnd.uniform(12, 34), x - 20 + k * 6.6
            near = k % 2
            o.append(flat(box((w, 0.3, h), (cx, HX - 2.3 - near * 0.4, FLOOR + 27), "r_city" if near else "r_city2", r=0)))
            for a in range(int(h / 4.4)):
                for b in range(2):
                    if rnd.random() < 0.55:
                        o.append(flat(box((1.3, 0.3, 1.9), (cx - w * 0.2 + b * w * 0.4, HX - 2.6 - near * 0.4, FLOOR + 29 + a * 4.2), "r_lit", r=0)))
        o += [box((50, 4, 3.4), (x, HX - 3, FLOOR + 23), "r_gold", r=0.6), box((50, 3, 3.4), (x, HX - 3, FLOOR + 88), "r_gold", r=0.6)] + [box((2.8, 3, 64), (x + dx, HX - 3, FLOOR + 25), "r_wood", r=0.4) for dx in (-23.5, 0, 23.5)] + [flat(box((46, 2, 1.6), (x, HX - 3, FLOOR + 26 + 31), "r_wood", r=0.3), 0.35)]
        for sx in (-1, 1):
            o += [cyl(2.9, 74, (x + sx * (26 + 4.2 * k), HX - 7 - (k % 2) * 1.5, FLOOR + 16), "r_curtain", r2=2.3, seg=10) for k in range(3)]
        o.append(box((66, 7, 7), (x, HX - 7, FLOOR + 88), "r_curtain", r=1.5))
    moon = kit.ball((7, 0.5, 7), (4, HX - 2.0, FLOOR + 72), "r_moon", seg=24)
    put(1, o + [flat(moon)])


def bookcase():
    o = [box((150, 10, 90), (0, HX - 4, FLOOR), "r_wood", r=0.6)]
    for lvl in range(6):
        z = FLOOR + 6 + lvl * 13.4
        o.append(flat(box((146, 0.6, 12.4), (0, HX - 9.2, z), "r_shade", r=0)))
        x = -71
        while x < 69:
            w, h = rnd.uniform(2.2, 4.4), rnd.uniform(7.5, 11)
            if rnd.random() < 0.9:
                m = rnd.choice(["r_book1", "r_book2", "r_book3", "r_book4", "r_book5"])
                o += [flat(box((w, 5, h), (x + w / 2, HX - 11, z), m, r=0.25), 0.35), flat(box((w * 0.98, 0.3, 0.9), (x + w / 2, HX - 13.6, z + h * 0.72), "r_label", r=0))]
            x += w + 0.25
        o.append(box((149, 9, 1.6), (0, HX - 11, z - 1.6), "r_panel", r=0.3))
    put(3, o)


def paintings():
    """Üç tablo: gün batımı, koltuktaki kurucu goril, kupa ası."""
    o = []
    y = HY - 5.1
    disc = lambda r, x, z, m, k=0, sy=1.0: flat(kit.extrude([(r * math.cos(2 * math.pi * i / 28), r * sy * math.sin(2 * math.pi * i / 28)) for i in range(28)], 0.1, (x, y - 0.25 - k * 0.15, z), m, rot=(90, 0, 0), r=0), 0.3)
    for i, (w, h, m) in enumerate(((44, 34, "r_sky"), (40, 46, "r_green"), (44, 34, "r_label"))):
        x = (i - 1) * 78
        o += [box((w + 9, 3, h + 9), (x, HY - 3, FLOOR + 40 - 4.5), "r_gold", r=1.3), flat(box((w, 4, h), (x, HY - 3.1, FLOOR + 40), m, r=0), 0.4)]
        o += [cyl(1.3, 22, (x - 11, HY - 9, FLOOR + 40 + h + 9), "r_gold", rot=(0, 90, 0), seg=10), flat(box((20, 1.2, 0.8), (x, HY - 9, FLOOR + 40 + h + 7.2), "r_lamp", r=0), 0.3)]
    o += [disc(7, -78, FLOOR + 62, "r_sun")]
    hill = lambda cx, w, h, m, k: flat(kit.extrude([(-w / 2, 0), (w / 2, 0)] + [(w / 2 * math.cos(math.pi * i / 16), h * math.sin(math.pi * i / 16)) for i in range(17)], 0.1, (cx, y - 0.25 - k * 0.15, FLOOR + 40.2), m, rot=(90, 0, 0), r=0), 0.3)
    o += [hill(-88, 23, 14, "r_hill2", 1), hill(-69, 25, 18, "r_hill2", 1), hill(-78, 43, 9, "r_hill", 2)]
    z = FLOOR + 62
    o += [disc(11, 0, z - 14, "r_red", 1, 0.95), disc(10.5, 0, z + 2, "r_ape", 2, 1.05), disc(3, -10, z + 3, "r_ape", 1), disc(3, 10, z + 3, "r_ape", 1), disc(6.6, 0, z - 2.4, "r_face", 3, 0.82), disc(1.5, -3.2, z + 4, "r_moon", 4), disc(1.5, 3.2, z + 4, "r_moon", 4), disc(0.7, -3, z + 3.6, "r_shade", 5), disc(0.7, 3, z + 3.6, "r_shade", 5),
          flat(box((7, 0.2, 0.9), (0, y - 0.9, z - 4.6), "r_shade", r=0)), flat(box((15, 0.2, 2), (0, y - 0.9, z + 9.5), "r_shade", r=0)), flat(box((9, 0.2, 9), (0, y - 0.8, z + 11), "r_shade", r=0))]
    o += [flat(kit.extrude(kit.suit_points("heart", 13), 0.2, (78, y - 0.3, FLOOR + 58), "r_red", rot=(90, 0, 0), r=0), 0.5)]
    put(2, o)


def chairs():
    for i in range(6):
        a = math.radians(30 + 60 * i)
        o = [lump((15, 13, 5), (0, 50, FLOOR + 14), "r_leather", p=4), lump((16, 5, 17), (0, 63, FLOOR + 26), "r_leather", p=3.2, rot=(-8, 0, 0))]
        for sx in (-1, 1):
            o += [lump((4, 13, 7), (sx * 14, 51, FLOOR + 18), "r_leather", p=3)] + [cyl(1.5, 10, (sx * 11, 50 + dy, FLOOR), "r_gold", r2=1, seg=10) for dy in (-8, 11)]
        o += [flat(ball(0.9, (x, 57.2 + abs(x) * 0.03, FLOOR + z), "r_gold", seg=8), 0.3) for x, z in ((-7, 33), (0, 33), (7, 33), (-3.5, 27), (3.5, 27))]
        for b in o:
            b.data.transform(Matrix.Translation((0, 26, FLOOR * 0.24)) @ Matrix.Scale(0.76, 4))
        put(a if a >= 4 else a + 2 * math.pi, o, 0.45)


def main(width, samples, part, total):
    kit.reset()
    kit.SPEC.update({k: {"color": c, "shade": s, "world": True} for k, (c, s) in COLORS.items()})
    kit.SPEC["r_wall2"] = {"color": "#64978c", "shade": "#4c7a74", "world": True}
    for k, meters in (("r_wood", 60), ("r_floor", 70), ("r_panel", 60)):
        kit.SPEC[k].update(tex="wood", meters=meters)
    put(0, [flat(box((2 * HX, 2 * HY, 1), (0, 0, FLOOR - 1), "r_floor", r=0)), box((236, 186, 0.5), (0, 0, FLOOR), "r_rug2", r=0.2), box((222, 172, 0.7), (0, 0, FLOOR), "r_rug", r=0.2), flat(box((2 * HX, 2 * HY, 1), (0, 0, TOP), "r_ceiling", r=0))])
    put(0, [box((6, 2 * HY, 7), (i * 60, 0, TOP - 7), "r_wood", r=0.6) for i in range(-2, 3)] + [box((2 * HX, 6, 7), (0, i * 48, TOP - 7), "r_wood", r=0.6) for i in range(-2, 3)])
    for side in range(4):
        wall(side)
    back_bar(), windows_night(), bookcase(), paintings(), chairs()
    lamps = []
    for x, y in ((-95, 70), (95, 70), (-95, -70), (95, -70), (0, 78), (0, -84)):
        lamps += [cyl(8, 6, (x, y, 46), "r_green", r2=2.5, seg=20), flat(cyl(7.2, 0.5, (x, y, 45.9), "r_lamp", seg=20)), cyl(0.5, 34, (x, y, 52), "r_gold", seg=8)]
    put(0, lamps)

    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples, s.cycles.use_denoising, s.cycles.max_bounces, s.cycles.transparent_max_bounces = samples, False, 0, 32
    s.render.threads_mode, s.render.threads = "FIXED", 1 if total > 1 else 4
    s.render.resolution_x, s.render.resolution_y = width, width // 2
    s.view_settings.view_transform = "Standard"
    if total > 1:
        s.render.use_border = s.render.use_crop_to_border = True
        s.render.border_min_x, s.render.border_max_x = part / total, (part + 1) / total
    cam = bpy.data.cameras.new("pano")
    cam.type, cam.panorama_type, cam.clip_end = "PANO", "EQUIRECTANGULAR", 3000
    obj = bpy.data.objects.new("pano", cam)
    obj.location, obj.rotation_euler = (0, 0, 6), (math.radians(90), 0, 0)
    s.collection.objects.link(obj)
    s.camera = obj
    bpy.context.view_layer.update()
    # Işık yukarıdan ve hafif yandan; gölge düşürmez, yalnızca iki tonu ayırır.
    kit.aim_toon(obj, Vector((0.35, 0.45, 0.9)))
    for lamp in [o for o in s.objects if o.type == "LIGHT"]:
        lamp.data.use_shadow = False
    s.render.filepath = str(OUT.with_name(f"room_{part}.png")) if total > 1 else str(OUT)
    bpy.ops.render.render(write_still=True)
    if total == 1:
        shrink()


def shrink():
    """Düz boyalı resim 256 renge sığar; dosya yaklaşık beşte birine iner."""
    from PIL import Image
    Image.open(OUT).convert("RGB").quantize(256, dither=Image.Dither.NONE).save(OUT, optimize=True)


def merge(total):
    from PIL import Image
    parts = [OUT.with_name(f"room_{k}.png") for k in range(total)]
    images = [Image.open(p).convert("RGB") for p in parts]
    out = Image.new("RGB", (sum(i.width for i in images), images[0].height))
    x = 0
    for i in images:
        out.paste(i, (x, 0))
        x += i.width
    out.save(OUT)
    shrink()
    for p in parts:
        p.unlink()
    print(out.size)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "birles":
        merge(int(a[1]))
    else:
        main(int(a[0]) if a else 8192, int(a[1]) if len(a) > 1 else 16, int(a[2]) if len(a) > 2 else 0, int(a[3]) if len(a) > 3 else 1)
