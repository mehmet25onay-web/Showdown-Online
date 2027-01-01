"""Karakterleri yan yana, oyundaki çizgi film boyasıyla çizer.

    python Tools/Art/lineup.py çıktı.png [açı] [Ad,Ad...] [yükseklik] [örnek]
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

import kit
import scene
from characters import CHARACTERS


def shoot(objs, dst, angle=25, pitch=8, size=(480, 600), samples=12, target=(0, 0, 1.08), height=2.6, clear=False):
    """Zaten kurulmuş parçaları çizer; clear ise arka plan saydam kalır."""
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples, s.cycles.use_denoising, s.cycles.max_bounces, s.cycles.transparent_max_bounces = samples, False, 0, 24
    s.cycles.filter_width = 1.2
    s.render.resolution_x, s.render.resolution_y = size
    s.render.film_transparent = True
    a, e = math.radians(angle), math.radians(pitch)
    back = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    right = Vector((math.cos(a), math.sin(a), 0))
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.matrix_world = Matrix((right, back.cross(right), back)).transposed().to_4x4()
    fov = math.radians(24)
    cam.matrix_world.translation = Vector(target) + back * (height / 2 / math.tan(fov / 2))
    cam.data.sensor_fit, cam.data.angle = "VERTICAL", fov
    s.collection.objects.link(cam)
    s.camera = cam
    kit.aim_toon(cam, (right * -0.4 + back * 0.5 + Vector((0, 0, 0.8))).normalized())
    s.render.image_settings.file_format = "OPEN_EXR"
    s.render.image_settings.color_mode = "RGBA"
    exr = str(Path(dst).with_suffix(".exr"))
    s.render.filepath = exr
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(exr)
    im.colorspace_settings.name = "Non-Color"
    px = np.empty(size[0] * size[1] * 4, np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(size[1], size[0], 4)[::-1].astype(float)
    Path(exr).unlink()
    alpha = np.clip(px[..., 3:], 0, 1)
    rgb = scene.tonemap(px[..., :3] / np.maximum(alpha, 1e-4), flat=True)
    from PIL import Image
    return Image.fromarray((np.clip(np.concatenate([rgb, alpha], -1), 0, 1) * 255 + 0.5).astype("uint8"), "RGBA")


if __name__ == "__main__":
    from PIL import Image
    dst = sys.argv[1]
    angle = float(sys.argv[2]) if len(sys.argv) > 2 else 25
    names = sys.argv[3].split(",") if len(sys.argv) > 3 else list(CHARACTERS)
    h = int(sys.argv[4]) if len(sys.argv) > 4 else 600
    shots = []
    for name in names:
        kit.reset()
        objs = CHARACTERS[name]()
        print("@@", name, sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons))
        shots.append(shoot(objs, dst, angle, size=(h * 4 // 5, h), samples=int(sys.argv[5]) if len(sys.argv) > 5 else 12))
    sheet = Image.new("RGB", (sum(i.width for i in shots), h), "#d9d2c4")
    x = 0
    for i in shots:
        sheet.paste(i, (x, 0), i)
        x += i.width
    sheet.save(dst)
