"""Blender (bpy) için küçük modelleme takımı: şekiller, kutu UV, malzeme ve FBX çıktısı."""
import json
import math
import pathlib

import bpy  # bmesh ve mathutils bundan sonra bulunur
import bmesh
from mathutils import Matrix, Vector

ROOT = pathlib.Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Showdown/Art"
SPEC = {k: v for k, v in json.loads((ROOT / "Tools/Art/materials.json").read_text()).items() if k[0] != "_"}


def reset():
    _toon_lights.clear()
    bpy.ops.wm.read_factory_settings(use_empty=True)


def linear(hex_color):
    rgb = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb]


def material(name):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    s = SPEC[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    if "shade" in s:
        return toon_nodes(mat, s)
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    base = (*linear(s["color"]), 1)
    bsdf.inputs["Base Color"].default_value = base
    bsdf.inputs["Metallic"].default_value = s.get("metal", 0)
    bsdf.inputs["Roughness"].default_value = max(0.05, 1 - s["smooth"])
    if "emit" in s:
        bsdf.inputs["Emission Color"].default_value = (*linear(s["emit"]), 1)
        bsdf.inputs["Emission Strength"].default_value = s["power"]
    if "tex" in s:
        img = nodes.new("ShaderNodeTexImage")
        img.image = bpy.data.images.load(str(ART / f"Textures/{s['tex']}.png"), check_existing=True)
        mix = nodes.new("ShaderNodeMix")
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1
        mix.inputs["B"].default_value = base
        links.new(img.outputs["Color"], mix.inputs["A"])
        links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        nrm = nodes.new("ShaderNodeTexImage")
        nrm.image = bpy.data.images.load(str(ART / f"Textures/{s['tex']}_n.png"), check_existing=True)
        nrm.image.colorspace_settings.name = "Non-Color"
        nmap = nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = s["normal"]
        links.new(nrm.outputs["Color"], nmap.inputs["Color"])
        links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


TOON = json.loads((ROOT / "Tools/Art/look.json").read_text())["toon"]
_toon_lights = []


def toon_nodes(mat, s):
    """Assets/Showdown/Art/Shaders/Toon.shader ile aynı hesap: iki ton, ışık yönü kameraya göre."""
    n, l = mat.node_tree.nodes, mat.node_tree.links
    n.clear()
    geo, light, dot, hide, add, step, mix, emit, out = (n.new("ShaderNode" + k) for k in (
        "NewGeometry", "CombineXYZ", "VectorMath", "VertexColor", "Math", "MapRange", "Mix", "Emission", "OutputMaterial"))
    dot.operation = "DOT_PRODUCT"
    l.new(geo.outputs["Normal"], dot.inputs[0])
    l.new(light.outputs[0], dot.inputs[1])
    # ton = N.L + (açıklık - 1) * gölge
    add.operation = "MULTIPLY_ADD"
    sep = n.new("ShaderNodeSeparateColor")
    l.new(hide.outputs["Color"], sep.inputs[0])
    l.new(sep.outputs[0], add.inputs[0])
    add.inputs[1].default_value = TOON["crease"]
    shift = n.new("ShaderNodeMath")
    shift.inputs[1].default_value = -TOON["crease"]
    l.new(dot.outputs["Value"], shift.inputs[0])
    l.new(shift.outputs[0], add.inputs[2])
    step.inputs["From Min"].default_value = TOON["edge"] - TOON["soft"]
    step.inputs["From Max"].default_value = TOON["edge"] + TOON["soft"]
    l.new(add.outputs[0], step.inputs["Value"])
    mix.data_type = "RGBA"
    l.new(step.outputs[0], mix.inputs["Factor"])
    mix.inputs["A"].default_value = (*linear(s["shade"]), 1)
    mix.inputs["B"].default_value = (*linear(s["color"]), 1)
    l.new(mix.outputs["Result"], emit.inputs["Color"])
    emit.inputs["Strength"].default_value = TOON["level"]
    l.new(emit.outputs[0], out.inputs["Surface"])
    mat.use_backface_culling = True
    # Cycles arka yüzleri gizlemez; ters kontur kabuğu için elle saydamlaştır.
    clear, cull = n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeMixShader")
    l.new(geo.outputs["Backfacing"], cull.inputs["Fac"])
    l.new(emit.outputs[0], cull.inputs[1])
    l.new(clear.outputs[0], cull.inputs[2])
    l.new(cull.outputs[0], out.inputs["Surface"])
    _toon_lights.append(light)
    return mat


def aim_toon(camera, sun):
    """camera: Blender kamera nesnesi, sun: güneşe doğru birim vektör."""
    m = camera.matrix_world.to_3x3()
    right, up, back = m.col[0], m.col[1], m.col[2]
    k = TOON["from_view"]
    d = (Vector(sun) * TOON["sun"] + right * k[0] + up * k[1] + back * k[2]).normalized()
    for node in _toon_lights:
        for i in range(3):
            node.inputs[i].default_value = d[i]


def box_uv(obj):
    """Metre cinsinden kutu izdüşümü; doku ölçeği malzemenin 'meters' değerinden gelir."""
    me = obj.data
    uv = (me.uv_layers.active or me.uv_layers.new(name="UVMap")).data
    m = obj.matrix_world
    sizes = [SPEC.get(s.name if s else "", {}).get("meters", 1) for s in me.materials] or [1]
    for p in me.polygons:
        n = (m.to_3x3() @ p.normal)
        axis = max(range(3), key=lambda i: abs(n[i]))
        size = sizes[min(p.material_index, len(sizes) - 1)]
        for li in p.loop_indices:
            c = m @ me.vertices[me.loops[li].vertex_index].co
            u, v = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[axis]
            uv[li].uv = (u / size, v / size)


def finish(bm, name, mat, smooth=None):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    me.materials.append(material(mat))
    if smooth is not None:
        for p in me.polygons:
            p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(smooth))
    return obj


def place(bm, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    mat = Matrix.Translation(loc)
    for i, axis in enumerate("XYZ"):
        mat = mat @ Matrix.Rotation(math.radians(rot[i]), 4, axis)
    bmesh.ops.transform(bm, matrix=mat @ Matrix.Diagonal((*scale, 1)), verts=bm.verts)


def bevel(bm, width, segments=2, angle=30):
    edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle)]
    if width > 0:
        bmesh.ops.bevel(bm, geom=edges, offset=width, segments=segments, profile=0.5, affect="EDGES", clamp_overlap=True)


def box(size, loc, mat, rot=(0, 0, 0), r=0.02, name="box"):
    """loc: taban merkezinin konumu."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    place(bm, (0, 0, 0.5))
    place(bm, scale=size)
    bevel(bm, min(r, min(size) * 0.45))
    place(bm, loc, rot)
    return finish(bm, name, mat, 35)


def cyl(r1, h, loc, mat, r2=None, rot=(0, 0, 0), seg=24, r=0.0, name="cyl"):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r1 if r2 is None else r2, depth=h)
    place(bm, (0, 0, h / 2))
    bevel(bm, r, 2, 40)
    place(bm, loc, rot)
    return finish(bm, name, mat, 40)


def ball(radii, loc, mat, rot=(0, 0, 0), seg=24, name="ball"):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(8, seg // 2), radius=1)
    radii = radii if isinstance(radii, (tuple, list)) else (radii,) * 3
    place(bm, loc, rot, radii)
    return finish(bm, name, mat, 180)


def ring(major, minor, loc, mat, rot=(0, 0, 0), seg=48, arc=360, name="ring"):
    bm = bmesh.new()
    n = max(3, int(seg * arc / 360))
    closed = arc >= 360
    rows = []
    for i in range(n if closed else n + 1):
        a = math.radians(arc * i / n)
        rows.append([bm.verts.new(((major + minor * math.cos(b)) * math.cos(a), (major + minor * math.cos(b)) * math.sin(a), minor * math.sin(b)))
                     for b in (2 * math.pi * k / 10 for k in range(10))])
    for i in range(n):
        a, b = rows[i], rows[(i + 1) % len(rows)]
        for k in range(10):
            bm.faces.new((a[k], b[k], b[(k + 1) % 10], a[(k + 1) % 10]))
    if not closed:
        bm.faces.new(reversed(rows[0]))
        bm.faces.new(rows[-1])
    place(bm, loc, rot)
    return finish(bm, name, mat, 60)


def extrude(points, depth, loc, mat, rot=(0, 0, 0), r=0.02, segments=2, name="shape", smooth=35):
    """XY düzlemindeki (saat yönü tersi) çokgeni +Z yönünde kalınlaştırır."""
    bm = bmesh.new()
    face = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in points])
    face.normal_update()
    if face.normal.z < 0:
        face.normal_flip()
    top = bmesh.ops.extrude_face_region(bm, geom=[face])
    bmesh.ops.translate(bm, vec=(0, 0, depth), verts=[v for v in top["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.reverse_faces(bm, faces=[face])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel(bm, r, segments, 50)
    place(bm, loc, rot)
    return finish(bm, name, mat, smooth)


def rounded_rect(hx, hy, radius, seg=10):
    pts = []
    for cx, cy, start in ((hx, hy, 0), (-hx, hy, 90), (-hx, -hy, 180), (hx, -hy, 270)):
        sx, sy = math.copysign(hx - radius, cx), math.copysign(hy - radius, cy)
        pts += [(sx + radius * math.cos(math.radians(start + 90 * i / seg)), sy + radius * math.sin(math.radians(start + 90 * i / seg))) for i in range(seg + 1)]
    return pts


def sweep(profile, hx, hy, radius, mat, seg=10, name="rim"):
    """(dışa kayma, yükseklik) profilini yuvarlak köşeli dikdörtgen boyunca gezdirir."""
    bm = bmesh.new()
    rows = [[bm.verts.new((x, y, z)) for x, y in rounded_rect(hx + out, hy + out, radius + out, seg)] for out, z in profile]
    n = len(rows[0])
    for a, b in zip(rows, rows[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, name, mat, 40)


def suit_points(suit, size):
    if suit == "diamond":
        return [(0.62 * size, 0), (0, size * 0.85), (-0.62 * size, 0), (0, -size * 0.85)]
    if suit == "club":
        pts = [(0.4, -0.95), (0.14, -0.35)]
        for cx, cy, a0, a1 in ((0.45, -0.18, -150, 100), (0, 0.45, -30, 210), (-0.45, -0.18, 80, 330)):
            pts += [(cx + 0.42 * math.cos(math.radians(a0 + (a1 - a0) * i / 14)), cy + 0.42 * math.sin(math.radians(a0 + (a1 - a0) * i / 14))) for i in range(15)]
        return [(x * size, y * size) for x, y in pts + [(-0.14, -0.35), (-0.4, -0.95)]]
    heart = []
    for i in range(48):
        t = 2 * math.pi * i / 48 + math.pi / 48
        heart.append((16 * math.sin(t) ** 3 / 18, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 18))
    if suit == "heart":
        return [(x * size, y * size) for x, y in reversed(heart)]
    body = [(x * 0.92, -y * 0.92 + 0.1) for x, y in heart]
    cut = min(range(len(body)), key=lambda i: abs(body[i][0]) + abs(body[i][1] + 0.35))
    body = body[cut + 1:] + body[:cut]
    body = [p for p in body if not (abs(p[0]) < 0.12 and p[1] < 0)]
    stem = [(0.1, -0.3), (0.36, -0.95), (-0.36, -0.95), (-0.1, -0.3)]
    stem = stem if body[-1][0] > 0 else stem[::-1]
    return [(x * size, y * size) for x, y in body + stem]


def join(objs, name, origin=(0, 0, 0), uv=True):
    objs = [o for o in objs if o]
    if uv:
        for o in objs:
            box_uv(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = obj.data.name = name
    obj.data.transform(Matrix.Translation(-Vector(origin)))
    obj.location = origin
    return obj


def blob(objs, mat, voxel=0.03, tris=2500, rough=0.0, name="blob"):
    """Şekilleri tek organik yüzeyde birleştirir (ağaç, saç)."""
    obj = join(objs, name, uv=False)
    obj.data.materials.clear()
    m = obj.modifiers.new("r", "REMESH")
    m.mode, m.voxel_size, m.use_smooth_shade = "VOXEL", voxel, True
    s = obj.modifiers.new("s", "SMOOTH")
    s.factor, s.iterations = 0.6, 3
    if rough:
        tex = bpy.data.textures.new("n", "CLOUDS")
        tex.noise_scale = 0.07
        d = obj.modifiers.new("d", "DISPLACE")
        d.texture, d.strength, d.mid_level = tex, rough, 0.5
    dec = obj.modifiers.new("dec", "DECIMATE")
    bpy.context.view_layer.update()
    ev = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    count = sum(len(p.vertices) - 2 for p in ev.data.polygons)
    dec.ratio = min(1, tris / max(1, count))
    bpy.context.view_layer.objects.active = obj
    for mod in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.data.materials.append(material(mat))
    for p in obj.data.polygons:
        p.use_smooth = True
        p.material_index = 0
    return obj


def export(objs, name):
    """FBX yazar; Unity uzayındaki sınırları ve üçgen sayısını döndürür."""
    objs = objs if isinstance(objs, list) else [objs]
    bpy.ops.object.select_all(action="DESELECT")
    lo, hi, tris = Vector((1e9,) * 3), Vector((-1e9,) * 3), 0
    for o in objs:
        o.select_set(True)
        for v in o.data.vertices:
            c = o.matrix_world @ v.co
            u = Vector((-c.x, c.z, -c.y))
            lo, hi = Vector(map(min, lo, u)), Vector(map(max, hi, u))
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
    # Dokular Unity'de .mat dosyalarından gelir; FBX'e yalnızca malzeme adları yazılır.
    for mat in bpy.data.materials:
        for node in [n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE"]:
            mat.node_tree.nodes.remove(node)
    out = ROOT / "Assets/Showdown/Resources/Models"
    out.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(out / f"{name}.fbx"), use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="OFF", use_tspace=False, colors_type="LINEAR", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    return {"size": [round(x, 3) for x in hi - lo], "tris": tris}
