"""Üretilen FBX'leri geri yükleyip önizleme render'ı alır (Cycles, CPU).

Kullanım: python Tools/Art/preview.py sheet cikti.png Model1 Model2 ...
          python Tools/Art/preview.py scene cikti.png [kamera]
"""
import math
import sys

import bpy
from mathutils import Matrix, Vector

import kit

RES = kit.ROOT / "Assets/Showdown/Resources"
done = set()


def setup(w, h, samples):
    kit.reset()
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples = samples
    s.render.threads_mode, s.render.threads = "FIXED", 4
    s.cycles.use_denoising = True
    s.cycles.max_bounces = 5
    s.render.resolution_x, s.render.resolution_y = w, h
    s.view_settings.view_transform = "AgX"
    s.world = bpy.data.worlds.new("w")
    s.world.use_nodes = True
    return s


def load(name, loc=(0, 0, 0), yaw=0.0, scale=1.0):
    key = f"src_{name}"
    col = bpy.data.collections.get(key)
    if not col:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(RES / f"Models/{name}.fbx"))
        for m in bpy.data.materials:
            if not m.name.startswith("fbx_") and m.name not in done:
                m.name = f"fbx_{m.name.split('.')[0]}.{name}"
        col = bpy.data.collections.new(key)
        for o in set(bpy.data.objects) - before:
            for c in list(o.users_collection):
                c.objects.unlink(o)
            col.objects.link(o)
            for i, m in enumerate(o.data.materials):
                o.data.materials[i] = kit.material(m.name[4:].split(".")[0])
                done.add(o.data.materials[i].name)
    inst = bpy.data.objects.new(name, None)
    inst.instance_type, inst.instance_collection = "COLLECTION", col
    inst.matrix_world = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(scale, 4)
    bpy.context.scene.collection.objects.link(inst)
    return inst


def light(kind, loc, power, color=(1, 1, 1), size=1.0, target=(0, 0, 0)):
    d = bpy.data.lights.new("l", kind)
    d.energy, d.color = power, color
    if kind == "AREA":
        d.size = size
    elif kind != "SUN":
        d.shadow_soft_size = size
    if kind == "SPOT":
        d.spot_size, d.spot_blend = math.radians(100), 0.8
    o = bpy.data.objects.new("l", d)
    o.matrix_world = Matrix.Translation(loc) @ (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    bpy.context.scene.collection.objects.link(o)


def camera(loc, target, fov=50):
    c = bpy.data.cameras.new("c")
    c.angle = math.radians(fov)
    c.clip_end = 2000
    o = bpy.data.objects.new("c", c)
    o.matrix_world = Matrix.Translation(loc) @ (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.camera = o


def render(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def sheet(path, names, spacing=3.6):
    s = setup(1500, 560 if len(names) <= 6 else 900, 24)
    s.world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.36, 0.4, 1)
    s.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    pawn = names[0].startswith("Pawn")
    spacing = 1.9 if pawn else spacing
    cols = min(len(names), 6)
    for i, n in enumerate(names):
        load(n, ((i % cols - (cols - 1) / 2) * spacing, (i // cols) * spacing * 1.6, 0), yaw=(18 if not pawn else 0))
    kit.box((80, 80, 0.1), (0, 0, -0.1), "felt_brown")
    light("AREA", (-6, -9, 11), 1500, (1, 0.9, 0.75), 5)
    light("AREA", (9, -3, 6), 400, (0.7, 0.8, 1), 4)
    if pawn:
        camera((0, -9.5, 2.0), (0, 0, 1.05), 62)
    else:
        camera((0, -17, 9 if len(names) > 6 else 6.5), (0, 1.5 if len(names) > 6 else 0, 1.6), 62)
    render(path)


if __name__ == "__main__":
    if sys.argv[1] == "sheet":
        sheet(sys.argv[2], sys.argv[3:])
