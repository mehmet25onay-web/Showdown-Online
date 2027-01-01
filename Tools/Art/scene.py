"""Oyunun C# kodunun kurduğu sahneyi (Tools/Headless "kare" dökümü) Blender'da render eder.

Işık değerleri Unity sahnesiyle aynı dosyadan (look.json) gelir ve boya hesabı Toon.shader ile aynıdır.
Yine de Unity'nin kendi görüntüsü değildir; yerleşim ve renk kontrolü içindir.

    python Tools/Art/scene.py dokum.json cikti.png [genişlik] [örnek]
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

import kit

RES = kit.ROOT / "Assets/Showdown/Resources"
LOOK = json.loads((Path(__file__).parent / "look.json").read_text())
# Unity (x, y, z) -> Blender (-x, -z, y)
SWAP = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def b3(v):
    return Vector((-v[0], -v[2], v[1]))


def load_model(name, cache={}):
    """FBX parçalarını, kendi eksen takımlarında (Unity yerel) ağ olarak döndürür."""
    if name in cache:
        return cache[name]
    before = set(bpy.data.objects)
    known = set(bpy.data.materials)
    bpy.ops.import_scene.fbx(filepath=str(RES / f"Models/{name}.fbx"))
    fresh = [o for o in bpy.data.objects if o not in before]
    for m in set(bpy.data.materials) - known:
        m.name = "fbx_" + m.name
    parts = {}
    for o in fresh:
        if o.type != "MESH":
            continue
        for i, m in enumerate(o.data.materials):
            o.data.materials[i] = kit.material(m.name.removeprefix("fbx_").split(".")[0])
        rest = o.matrix_world.copy()
        rest.translation = (0, 0, 0)
        parts[o.name.split(".")[0]] = (o.data, rest)
    for o in fresh:
        bpy.context.scene.collection.objects.unlink(o)
    cache[name] = parts
    return parts


def base_material(node, cache={}):
    """Resources/Base malzemeleri: kodun çalışırken doku ya da renk verdikleri."""
    key = json.dumps([node["mat"], node["tex"], node["color"]])
    if key in cache:
        return cache[key]
    if node["mat"] != "Glow":
        spec = dict(kit.SPEC[node["mat"]])
        if node["mat"] == "Paint":
            spec["color"] = "#%02x%02x%02x" % tuple(int(c * 255) for c in node["color"][:3])
            spec["shade"] = "#%02x%02x%02x" % tuple(int(c * s * 255) for c, s in zip(node["color"], LOOK["toon"]["paint_shade"]))
        cache[key] = kit.toon_material(node["mat"], spec, node["tex"] or None)
        return cache[key]
    mat = cache[key] = bpy.data.materials.new("glow")
    mat.use_nodes = True
    n, l = mat.node_tree.nodes, mat.node_tree.links
    n.clear()
    emit, clear, mix, out = (n.new("ShaderNode" + k) for k in ("Emission", "BsdfTransparent", "MixShader", "OutputMaterial"))
    emit.inputs["Color"].default_value = (*kit.linear("#%02x%02x%02x" % tuple(int(c * 255) for c in node["color"][:3])), 1)
    mix.inputs["Fac"].default_value = node["color"][3]
    l.new(clear.outputs[0], mix.inputs[1])
    l.new(emit.outputs[0], mix.inputs[2])
    l.new(mix.outputs[0], out.inputs["Surface"])
    return mat


def room():
    """Oda resmi yalnızca arka planda görünür, hiçbir şeyi aydınlatmaz."""
    w = bpy.data.worlds.new("w")
    bpy.context.scene.world = w
    w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    coord, mapping, env, path = (n.new("ShaderNode" + k) for k in ("TexCoord", "Mapping", "TexEnvironment", "LightPath"))
    env.image = bpy.data.images.load(str(kit.ART / "Environment/room.png"))
    mapping.inputs["Rotation"].default_value[2] = math.pi
    l.new(coord.outputs["Generated"], mapping.inputs["Vector"])
    l.new(mapping.outputs["Vector"], env.inputs["Vector"])
    back = next(x for x in n if x.type == "BACKGROUND")
    l.new(env.outputs["Color"], back.inputs["Color"])
    l.new(path.outputs["Is Camera Ray"], back.inputs["Strength"])


def build(data):
    skipped = set()
    for node in data["nodes"]:
        m = Matrix([node["m"][0:4], node["m"][4:8], node["m"][8:12], [0, 0, 0, 1]])
        if "model" in node:
            parts = load_model(node["model"])
            items = parts.values() if node["model"] == node["part"] else [parts[node["part"]]] if node["part"] in parts else []
            if not items:
                skipped.add((node["model"], node["part"]))
            for mesh, rest in items:
                o = bpy.data.objects.new(node["model"], mesh)
                o.matrix_world = SWAP @ m @ SWAP.inverted() @ rest
                bpy.context.scene.collection.objects.link(o)
        else:
            v = np.array(node["v"]).reshape(-1, 3)
            t = np.array(node["t"]).reshape(-1, 3)
            me = bpy.data.meshes.new(node["mesh"])
            # Eksen değişimi el yönünü çevirir, bu yüzden köşe sırası da çevrilir.
            me.from_pydata([tuple(SWAP @ m @ Vector(p)) for p in v], [], [tuple(int(i) for i in f[::-1]) for f in t])
            uv = me.uv_layers.new()
            for loop in me.loops:
                uv.data[loop.index].uv = node["uv"][loop.vertex_index * 2:loop.vertex_index * 2 + 2]
            mat = base_material(node)
            mat.use_backface_culling = node["mat"] != "Glow"
            me.materials.append(mat)
            o = bpy.data.objects.new(node["mesh"], me)
            if node["mat"] == "Glow":
                o.visible_shadow = False
            bpy.context.scene.collection.objects.link(o)
    if skipped:
        print("bulunamayan parça:", skipped)


def tonemap(img, flat=False):
    """Hafif ışıma ve köşe karartması; renkler çizildiği gibi kalır. flat: yalnızca sRGB'ye çevirir."""
    p = LOOK["post"]
    glow = np.maximum(img - p["bloom_threshold"], 0)
    for size in () if flat else (4, 12, 36):
        k = np.exp(-np.arange(-size * 2, size * 2 + 1) ** 2 / (2 * size ** 2))
        k /= k.sum()
        b = np.apply_along_axis(lambda r: np.convolve(r, k, "same"), 0, np.minimum(glow, 20))
        b = np.apply_along_axis(lambda r: np.convolve(r, k, "same"), 1, b)
        img = img + b * p["bloom"] / 3
    x = np.clip(img, 0, 1)
    if flat:
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - 0.055)
    h, w = x.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.hypot((xx / w - 0.5) * 2 * p["vignette"] * 1.5, (yy / h - 0.5) * 2 * p["vignette"] * 1.5)
    x = x * (np.clip(1 - d ** 2, 0, 1) ** 1.2)[..., None]
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - 0.055)


def main(src, dst, width=960, samples=24):
    kit.reset()
    data = json.loads(Path(src).read_text())
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples, s.cycles.use_denoising = samples, False
    s.cycles.max_bounces, s.cycles.transparent_max_bounces = 0, 24
    s.render.resolution_x, s.render.resolution_y = width, width * 9 // 16
    build(data)
    room()
    c = data["camera"]
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    f, u = b3(c["fwd"]).normalized(), b3(c["up"]).normalized()
    r = f.cross(u)
    cam.matrix_world = Matrix(((r.x, u.x, -f.x, 0), (r.y, u.y, -f.y, 0), (r.z, u.z, -f.z, 0), (0, 0, 0, 1)))
    cam.matrix_world.translation = b3(c["pos"])
    cam.data.sensor_fit, cam.data.angle = "VERTICAL", math.radians(c["fov"])
    cam.data.clip_end = 500
    s.collection.objects.link(cam)
    s.camera = cam
    rx, ry = math.radians(LOOK["sun"]["euler"][0]), math.radians(LOOK["sun"]["euler"][1])
    kit.aim_toon(cam, -b3((math.sin(ry) * math.cos(rx), -math.sin(rx), math.cos(ry) * math.cos(rx))))
    s.render.image_settings.file_format = "OPEN_EXR"
    exr = str(Path(dst).with_suffix(".exr"))
    s.render.filepath = exr
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(exr)
    im.colorspace_settings.name = "Non-Color"
    px = np.empty(im.size[0] * im.size[1] * 4, np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(im.size[1], im.size[0], 4)[::-1, :, :3].astype(float)
    from PIL import Image
    Image.fromarray((np.clip(tonemap(px), 0, 1) * 255 + 0.5).astype("uint8")).save(dst)
    Path(exr).unlink()


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], *map(int, sys.argv[3:5]))
