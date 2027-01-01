"""Çizgi film karakter takımı: düz boyalı şekiller, mürekkep kontur, yüzeye oturan çizgi ve yamalar.

Kontur gerçek geometridir: şeklin biraz şişirilmiş, yüzleri ters çevrilmiş kopyası. Bu yüzden
Unity'de ve önizlemede aynı görünür. Önde -Y, yukarıda +Z vardır.
"""
import math
import random

import bpy  # bmesh ve mathutils bundan sonra bulunur
import bmesh
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

import kit

INK = "toon_ink"


# ------------------------------------------------------------------ Şekiller

def spline(rows, t):
    """Satırlar arasında yumuşak (Catmull-Rom) geçiş; t 0-1."""
    x = min(t, 0.999999) * (len(rows) - 1)
    i = int(x)
    f = x - i
    a, b, c, d = (rows[max(0, min(len(rows) - 1, k))] for k in (i - 1, i, i + 1, i + 2))
    return [0.5 * (2 * q + (r - p) * f + (2 * p - 5 * q + 4 * r - s) * f * f + (3 * q - p - 3 * r + s) * f ** 3) for p, q, r, s in zip(a, b, c, d)]


def ring_points(cx, cy, rx, ry, power, seg):
    pts = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        c, s = math.cos(a), math.sin(a)
        pts.append((cx + rx * math.copysign(abs(c) ** (2 / power), c), cy + ry * math.copysign(abs(s) ** (2 / power), s)))
    return pts


def loft(sections, mat, top=0.1, bottom=0.1, zig=None, seg=48, rows=14, p=2.5, seed=1, name="loft"):
    """Üstten alta (z, cx, cy, rx, ry) kesitlerinden gövde. zig=(diş sayısı, boy, yana açılma): altı testere kürk."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    rings = []
    z, cx, cy, rx, ry = sections[0]
    for k in range(1, 6):
        a = math.radians(90 * k / 6)
        rings.append((z + top * math.cos(a), cx, cy, rx * math.sin(a), ry * math.sin(a)))
    rings += [spline(sections, k / rows) for k in range(rows + 1)]
    z, cx, cy, rx, ry = sections[-1]
    if not zig:
        for k in range(5, 0, -1):
            a = math.radians(90 * k / 6)
            rings.append((z - bottom * math.cos(a), cx, cy, rx * math.sin(a), ry * math.sin(a)))
    grid = [[bm.verts.new((x, y, r[0])) for x, y in ring_points(*r[1:], p, seg)] for r in rings]
    if zig:
        teeth, depth, flare = zig
        sizes = [rnd.uniform(0.55, 1.25) for _ in range(teeth)]
        for row, share in ((grid[-1], 1.0), (grid[-2], 0.35)):
            for i, v in enumerate(row):
                u = i * teeth / seg
                tip = (1 - abs(2 * (u % 1) - 1)) ** 1.15 * sizes[int(u) % teeth] * share
                out = Vector((v.co.x - cx, v.co.y - cy, 0))
                v.co += out.normalized() * (flare * tip) + Vector((0, 0, -depth * tip))
    for a, b in zip(grid, grid[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((a[i], b[i], b[j], a[j]))
    first, last = bm.verts.new((sections[0][1], sections[0][2], sections[0][0] + top)), None
    last = bm.verts.new((cx, cy, z + 0.06 if zig else z - bottom))
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((first, grid[0][i], grid[0][j]))
        bm.faces.new((last, grid[-1][j], grid[-1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit.finish(bm, name, mat, 62)


def lump(radii, loc, mat, rot=(0, 0, 0), p=2.5, detail=3, floor=None, name="lump"):
    """Köşeleri yumuşak küt şekil; p büyüdükçe kutuya yaklaşır."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1)
    for v in bm.verts:
        c = v.co
        v.co = c / (abs(c.x) ** p + abs(c.y) ** p + abs(c.z) ** p) ** (1 / p)
    kit.place(bm, loc, rot, radii if isinstance(radii, (tuple, list)) else (radii,) * 3)
    if floor is not None:
        for v in bm.verts:
            v.co.z = max(v.co.z, floor)
    return kit.finish(bm, name, mat, 180)


def horn(points, r0, mat, r1=0.008, flat=1.0, seg=10, rows=9, p=2.0, name="horn"):
    """Eğri boyunca incelen tutam: saç, sakal, diken. flat: kalınlık/genişlik oranı."""
    bm = bmesh.new()
    path = [Vector(spline(points, k / rows)) for k in range(rows + 1)]
    grid, side = [], None
    for k, c in enumerate(path):
        t = (path[min(rows, k + 1)] - path[max(0, k - 1)]).normalized()
        if side is None:
            side = t.cross(Vector((0, 1, 0)) if abs(t.y) < 0.8 else Vector((0, 0, 1))).normalized()
        side = (side - t * side.dot(t)).normalized()
        up = t.cross(side)
        f = k / rows
        r = r1 + (r0 - r1) * (1 - f ** 1.7) * min(1, 0.72 + f * 1.6)
        grid.append([bm.verts.new(c + side * x + up * y) for x, y in ring_points(0, 0, r, r * flat, p, seg)])
    for a, b in zip(grid, grid[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    bm.faces.new(grid[0][::-1])
    bm.faces.new(grid[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit.finish(bm, name, mat, 70)


def merge(objs, mat, voxel=0.028, tris=2600):
    return kit.blob(objs, mat, voxel, tris)


# ------------------------------------------------------------------ Mürekkep

def outline(obj, width=0.03):
    """Şeklin ters yüzlü, şişirilmiş kopyası. Kalınlık hafif oynar, elle çizilmiş gibi durur."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bm.normal_update()
    width *= 1.15
    shift = [v.normal * width * (1 + 0.38 * noise.noise(v.co * 3.1)) for v in bm.verts]
    for v, s in zip(bm.verts, shift):
        v.co += s
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return kit.finish(bm, "ink", INK, 180)


def solid(obj, width=0.03):
    return [obj, outline(obj, width)]


def solids(objs, width=0.03):
    return [x for o in objs for x in solid(o, width)]


class Surface:
    """Üzerine çizim yapılan yüzey. Çizimler bakış yönünde yüzeye izdüşürülür."""

    def __init__(self, *objs):
        verts, faces = [], []
        for o in objs:
            base = len(verts)
            verts += [v.co.copy() for v in o.data.vertices]
            faces += [[base + i for i in p.vertices] for p in o.data.polygons]
        self.tree = BVHTree.FromPolygons(verts, faces)

    def frame(self, angle, z, axis=(0, 0), pitch=0):
        """angle: 0 ön, 90 sağ (+X), 180 arka. pitch: artınca yukarıdan bakar."""
        a, e = math.radians(angle), math.radians(pitch)
        d = Vector((-math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), -math.sin(e)))
        right = Vector((math.cos(a), math.sin(a), 0))
        return Vector((axis[0], axis[1], z)) - d * 3, d, right, right.cross(d)

    def hit(self, frame, x, y, lift):
        o, d, r, u = frame
        start = o + r * x + u * y
        at, normal, *_ = self.tree.ray_cast(start, d)
        if at is None:
            at, normal, *_ = self.tree.find_nearest(start + d * 3)
        if normal.dot(d) > 0:
            normal = -normal
        return at + normal * lift

    def _mesh(self, frame, grids, lift):
        """grids: (malzeme, noktalar [satır][sütun], kapalı mı)"""
        out = []
        for mat, grid, closed in grids:
            bm = bmesh.new()
            rows = [[bm.verts.new(self.hit(frame, x, y, lift)) for x, y in row] for row in grid]
            n = len(rows[0])
            for a, b in zip(rows, rows[1:]):
                for i in range(n if closed else n - 1):
                    j = (i + 1) % n
                    try:
                        bm.faces.new((a[i], a[j], b[j], b[i]))
                    except ValueError:
                        pass
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
            bm.normal_update()
            bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.dot(frame[1]) > 0])
            out.append(kit.finish(bm, "patch", mat, 180))
        return out

    def patch(self, points, frame, mat, at=(0, 0), size=1.0, roll=0.0, ink=0.014, lift=0.007, rows=4):
        """Kapalı şekli (merkezinden her yeri görünen) yüzeye yapıştırır, çevresine kontur çeker."""
        c, s = math.cos(math.radians(roll)), math.sin(math.radians(roll))
        pts = [(at[0] + (x * c - y * s) * size, at[1] + (x * s + y * c) * size) for x, y in points]
        mx, my = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
        rings = [[(mx + (x - mx) * k / rows, my + (y - my) * k / rows) for x, y in pts] for k in range(rows + 1)]
        grids = [(mat, rings, True)]
        if ink:
            n = len(pts)
            area = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
            outer = []
            for i in range(n):
                ax, ay = pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]
                bx, by = pts[(i + 1) % n][0] - pts[i][0], pts[(i + 1) % n][1] - pts[i][1]
                la, lb = math.hypot(ax, ay) or 1, math.hypot(bx, by) or 1
                nx, ny = ay / la + by / lb, -ax / la - bx / lb
                k = ink / max(0.45, math.hypot(nx, ny) / 2) / 2 * (1 if area > 0 else -1)
                outer.append((pts[i][0] + nx * k, pts[i][1] + ny * k))
            grids.append((INK, [pts, outer], True))
        return self._mesh(frame, grids, lift)

    def stroke(self, points, frame, width=0.022, mat=INK, lift=0.009, taper=(0.15, 0.15), steps=14):
        """Uçları incelen fırça çizgisi."""
        mid = [spline(points, k / steps) for k in range(steps + 1)] if len(points) > 2 else \
            [[points[0][i] + (points[1][i] - points[0][i]) * k / steps for i in (0, 1)] for k in range(steps + 1)]
        left, right = [], []
        for k, (x, y) in enumerate(mid):
            (ax, ay), (bx, by) = mid[max(0, k - 1)], mid[min(steps, k + 1)]
            length = math.hypot(bx - ax, by - ay) or 1
            f = k / steps
            fat = taper[0] + (1 - taper[0]) * min(1, f * 3) if f < 0.5 else taper[1] + (1 - taper[1]) * min(1, (1 - f) * 3)
            w = width / 2 * fat
            nx, ny = -(by - ay) / length * w, (bx - ax) / length * w
            left.append((x + nx, y + ny))
            right.append((x - nx, y - ny))
        return self._mesh(frame, [(mat, [left, right], False)], lift)


# ------------------------------------------------------------------ Hazır şekiller (yamalar için)

def circle(n=28):
    return [(math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n)) for i in range(n)]


def star(k=5, inner=0.48, n=4):
    tips = [(math.cos(math.pi * (0.5 + i / k)) * (1 if i % 2 == 0 else inner), math.sin(math.pi * (0.5 + i / k)) * (1 if i % 2 == 0 else inner)) for i in range(2 * k)]
    return dense(tips, n)


def dense(points, n=4):
    """Köşeli şeklin kenarlarını böler; yüzeyin kavisine daha iyi oturur."""
    out = []
    for i, a in enumerate(points):
        b = points[(i + 1) % len(points)]
        out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    return out


def flower(petals=5, n=60):
    return [((0.66 + 0.34 * abs(math.cos(petals * a / 2)) ** 0.7) * math.cos(a), (0.66 + 0.34 * abs(math.cos(petals * a / 2)) ** 0.7) * math.sin(a)) for a in (2 * math.pi * i / n for i in range(n))]


# ------------------------------------------------------------------ Boyalı gölge

def bake_shadow(objs, rays=20, reach=0.45):
    """Girintileri (çene altı, kol içi) köşe rengine yazar; gölgelendirici oraları gölge tonuna çeker."""
    paint = [o for o in objs if o.data.materials[0].name != INK]
    verts, faces = [], []
    for o in paint:
        base = len(verts)
        verts += [v.co.copy() for v in o.data.vertices]
        faces += [[base + i for i in p.vertices] for p in o.data.polygons]
    tree = BVHTree.FromPolygons(verts, faces)
    dirs = [Vector((math.sqrt(1 - z * z) * math.cos(i * 2.39996), math.sqrt(1 - z * z) * math.sin(i * 2.39996), z)) for i, z in ((i, (i + 0.5) / rays) for i in range(rays))]
    for o in objs:
        me = o.data
        open_ = [1.0] * len(me.vertices)
        if o in paint:
            for v in me.vertices:
                turn = Vector((0, 0, 1)).rotation_difference(v.normal)
                start = v.co + v.normal * 0.02
                blocked = sum(1 - h[3] / reach for h in (tree.ray_cast(start, turn @ d, reach) for d in dirs) if h[0] is not None)
                open_[v.index] = max(0.0, 1 - blocked / rays * 1.6)
            near = [[] for _ in me.vertices]
            for e in me.edges:
                near[e.vertices[0]].append(e.vertices[1])
                near[e.vertices[1]].append(e.vertices[0])
            for _ in range(3):
                open_ = [(open_[i] + sum(open_[j] for j in near[i])) / (1 + len(near[i])) for i in range(len(open_))]
        col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for i, a in enumerate(open_):
            col.data[i].color = (a, a, a, 1)
