"""Masanın çevresindeki poker kulübünü 360 derece panorama olarak render eder.

Kullanım: python Tools/Art/room.py [genişlik] [örnek]
Çıktı:    Assets/Showdown/Art/Environment/room.hdr
Ölçek:    1 metre = 24 birim; masa yüzeyi z = 0, zemin z = -18.
"""
import math
import random
import sys

import bpy
import numpy as np

import kit
import preview
from kit import ball, box, cyl, ring

FLOOR, HX, HY, TOP = -18, 150, 120, 82
rnd = random.Random(11)


def frame_wall(side):
    """Bir duvar: lambri, çerçeveler. side: 0 kuzey, 1 doğu, 2 güney, 3 batı."""
    length = HX if side % 2 == 0 else HY
    dist = HY if side % 2 == 0 else HX
    yaw = -90 * side
    objs = [box((2 * length, 2, TOP - FLOOR), (0, dist + 1, FLOOR), "wall_paint", r=0), box((2 * length, 3, 34), (0, dist, FLOOR), "wood_dark", r=0.2), box((2 * length, 4.5, 2), (0, dist - 0.6, FLOOR + 34), "wood_dark", r=0.5), box((2 * length, 6, 5), (0, dist, TOP - 5), "wood_dark", r=0.6)]
    n = 9 if side % 2 == 0 else 7
    for i in range(n):
        x = (i - (n - 1) / 2) * (2 * length / n)
        objs += [box((2 * length / n - 6, 1.2, 22), (x, dist - 1.8, FLOOR + 6), "wood_dark", r=0.5), box((2 * length / n - 11, 1.2, 17), (x, dist - 2.6, FLOOR + 8.5), "wood_dark", r=0.5)]
    root = bpy.data.objects.new("wall", None)
    bpy.context.scene.collection.objects.link(root)
    for o in objs:
        kit.box_uv(o)
        o.parent = root
    root.rotation_euler.z = math.radians(yaw)
    return root


def at_wall(side, objs):
    root = bpy.data.objects.new("g", None)
    bpy.context.scene.collection.objects.link(root)
    for o in objs:
        kit.box_uv(o)
        o.parent = root
    root.rotation_euler.z = math.radians(-90 * side)


def back_bar():
    y, o = HY - 5, []
    for lvl in range(4):
        z = FLOOR + 34 + lvl * 13
        o += [box((150, 8, 1), (0, y - 1, z), "wood_dark", r=0.2), box((148, 0.6, 0.5), (0, y + 2.6, z + 11.6), "bar_glow", r=0)]
        for i in range(46):
            r, h = rnd.uniform(0.9, 1.5), rnd.uniform(5, 8.5)
            x = -71 + i * 3.15 + rnd.uniform(-0.5, 0.5)
            m = rnd.choice(["glass_amber", "glass_green", "glass_clear", "glass_red", "glass_amber"])
            o += [cyl(r, h, (x, y - 1.5, z + 1), m, seg=12), cyl(r * 0.35, h * 0.4, (x, y - 1.5, z + 1 + h), m, seg=8)]
    o += [box((156, 3, 58), (0, y + 3.5, FLOOR + 33), "wood_dark", r=0.3), box((165, 16, 26), (0, y - 34, FLOOR), "wood_dark", r=0.6), box((170, 20, 2), (0, y - 34, FLOOR + 26), "bar_top", r=0.5), ring(1, 0.01, (0, 0, -300), "brass")]
    o += [cyl(0.6, 160, (-80, y - 46, FLOOR + 5), "brass", rot=(0, 90, 0), seg=10)]
    at_wall(0, o)


def windows_night():
    o = []
    for i in range(3):
        x = (i - 1) * 68
        o += [box((44, 1, 62), (x, HX - 1.5, FLOOR + 26), "night_sky", r=0), box((50, 3, 3), (x, HX - 2, FLOOR + 24), "wood_dark", r=0.4), box((50, 3, 3), (x, HX - 2, FLOOR + 88), "wood_dark", r=0.4)]
        o += [box((2.4, 3, 64), (x + dx, HX - 2, FLOOR + 25), "wood_dark", r=0.3) for dx in (-23.5, 0, 23.5)] + [box((46, 2, 1.2), (x, HX - 2, FLOOR + 26 + k * 21), "wood_dark", r=0.2) for k in (1, 2)]
        for _ in range(70):
            h = rnd.uniform(0, 1) ** 2 * 34
            o.append(box((rnd.uniform(0.4, 1.1), 0.3, rnd.uniform(0.5, 1.3)), (x + rnd.uniform(-21, 21), HX - 2.2, FLOOR + 27 + h), rnd.choice(["city_a", "city_b", "city_a"]), r=0))
        for sx in (-1, 1):
            o += [cyl(2.2, 72, (x + sx * (27 + 3.2 * k), HX - 6 - (k % 2) * 1.5, FLOOR + 18), "curtain", seg=12) for k in range(3)]
    at_wall(1, o)


def bookcase():
    o = [box((150, 10, 88), (0, HX - 4, FLOOR), "wood_dark", r=0.4)]
    for lvl in range(6):
        z = FLOOR + 6 + lvl * 13
        o.append(box((146, 0.6, 12), (0, HX - 9.2, z), "ink", r=0))
        x = -71
        while x < 71:
            w, h = rnd.uniform(0.9, 2.4), rnd.uniform(7.5, 11)
            if rnd.random() < 0.9:
                o.append(box((w, 5, h), (x + w / 2, HX - 11, z), rnd.choice(["book_a", "book_b", "book_c", "book_d", "leather_brown"]), r=0.1))
            x += w + 0.12
        o.append(box((148, 8, 1), (0, HX - 11, z - 1), "wood_dark", r=0.2))
    at_wall(3, o)


def paintings():
    o = []
    for i, (w, h, m) in enumerate(((42, 34, "paint_a"), (52, 40, "paint_b"), (42, 34, "paint_c"))):
        x = (i - 1) * 78
        o += [box((w + 8, 2.4, h + 8), (x, HY - 3, FLOOR + 40 - 4), "gold", r=0.9), box((w, 2.8, h), (x, HY - 3.1, FLOOR + 40), m, r=0), cyl(1.1, 22, (x - 11, HY - 9, FLOOR + 40 + h + 8), "brass", rot=(0, 90, 0), seg=12), box((20, 1, 0.5), (x, HY - 9, FLOOR + 40 + h + 6.6), "lamp", r=0)]
    at_wall(2, o)


def chairs():
    for i in range(6):
        a = math.radians(30 + 60 * i)
        o = [box((26, 24, 4), (0, 50, FLOOR + 10), "leather_club", r=1.8), box((27, 6, 27), (0, 62, FLOOR + 12), "leather_club", rot=(-8, 0, 0), r=2.4)]
        for sx in (-1, 1):
            o += [box((5, 24, 12), (sx * 13, 50, FLOOR + 10), "leather_club", r=2.2)] + [cyl(1.1, 10, (sx * 11, 50 + dy, FLOOR), "wood_dark", seg=10) for dy in (-9, 10)]
            o += [ball(0.5, (sx * (2 + 3.6 * k), 58.6, FLOOR + 37), "brass", seg=8) for k in range(4)]
        root = bpy.data.objects.new("chair", None)
        bpy.context.scene.collection.objects.link(root)
        for b in o:
            kit.box_uv(b)
            b.parent = root
        root.rotation_euler.z = a


def main(width, samples):
    kit.SPEC.update({
        "wall_paint": {"color": "#2b3d33", "smooth": 0.2, "tex": "stone", "meters": 60, "normal": 0.1}, "bar_glow": {"color": "#ffc070", "smooth": 0.3, "emit": "#ffa347", "power": 9},
        "bar_top": {"color": "#2a1a12", "smooth": 0.85}, "glass_amber": {"color": "#b8640f", "smooth": 0.95, "emit": "#8a4300", "power": 0.35}, "glass_green": {"color": "#1f6b38", "smooth": 0.95, "emit": "#0c4a20", "power": 0.35},
        "glass_clear": {"color": "#c9d6dc", "smooth": 0.95}, "glass_red": {"color": "#7a1418", "smooth": 0.95, "emit": "#5a0508", "power": 0.35}, "night_sky": {"color": "#0a1024", "smooth": 0.9, "emit": "#101c44", "power": 0.7},
        "city_a": {"color": "#ffcf8a", "smooth": 0.2, "emit": "#ffb45a", "power": 7}, "city_b": {"color": "#9fc0ff", "smooth": 0.2, "emit": "#6f9dff", "power": 6}, "curtain": {"color": "#5a1414", "smooth": 0.25},
        "book_a": {"color": "#6d1f1c", "smooth": 0.3}, "book_b": {"color": "#23402f", "smooth": 0.3}, "book_c": {"color": "#26324f", "smooth": 0.3}, "book_d": {"color": "#a98b52", "smooth": 0.3},
        "paint_a": {"color": "#5d6b48", "smooth": 0.4}, "paint_b": {"color": "#7a4a2a", "smooth": 0.4}, "paint_c": {"color": "#3f566b", "smooth": 0.4}, "leather_club": {"color": "#4a1512", "smooth": 0.5, "tex": "stone", "meters": 9, "normal": 0.3},
        "ceiling": {"color": "#3a2c22", "smooth": 0.1}})
    s = preview.setup(width, width // 2, samples)
    kit.SPEC["wood_dark"] = {**kit.SPEC["wood_dark"], "meters": 40}
    s.world.node_tree.nodes["Background"].inputs[1].default_value = 0
    for o in (box((2 * HX, 2 * HY, 1), (0, 0, FLOOR - 1), "wood_dark", r=0), box((230, 180, 0.5), (0, 0, FLOOR), "curtain", r=0.2), box((2 * HX, 2 * HY, 1), (0, 0, TOP), "ceiling", r=0)):
        kit.box_uv(o)
    for i in range(-2, 3):
        box((6, 2 * HY, 7), (i * 60, 0, TOP - 7), "wood_dark", r=0.6)
        box((2 * HX, 6, 7), (0, i * 48, TOP - 7), "wood_dark", r=0.6)
    for side in range(4):
        frame_wall(side)
    back_bar(), windows_night(), bookcase(), paintings(), chairs()
    for x, y in ((-95, 70), (95, 70), (-95, -70), (95, -70), (0, 78), (0, -84)):
        for o in (cyl(7, 6, (x, y, 46), "brass", r2=2.5, seg=24), cyl(6.4, 0.4, (x, y, 46.2), "lamp", seg=24), cyl(0.3, 34, (x, y, 52), "brass", seg=8)):
            pass
        preview.light("POINT", (x, y, 42), 52000, (1, 0.72, 0.42), 5)
    preview.light("SPOT", (0, 0, 60), 90000, (1, 0.84, 0.6), 6, (0, 0, 0))
    cam = bpy.data.cameras.new("pano")
    cam.type, cam.panorama_type = "PANO", "EQUIRECTANGULAR"
    cam.clip_end = 3000
    obj = bpy.data.objects.new("pano", cam)
    obj.location = (0, 0, 6)
    obj.rotation_euler = (math.radians(90), 0, 0)
    s.collection.objects.link(obj)
    s.camera = obj
    out = kit.ART / "Environment/room.hdr"
    s.render.image_settings.file_format = "HDR"
    preview.render(out)
    img = bpy.data.images.load(str(out))
    px = np.array(img.pixels[:]).reshape(img.size[1], img.size[0], -1)[::-1, :, :3]
    print("ortalama", px.mean(), "en parlak", px.max())
    from PIL import Image
    Image.fromarray((np.clip(px * 1.4, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(sys.argv[3] if len(sys.argv) > 3 else "/tmp/room.png")


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 2048, int(sys.argv[2]) if len(sys.argv) > 2 else 96)
