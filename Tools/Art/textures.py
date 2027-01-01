"""Elle çizilmiş gibi duran, döşenebilir yüzey çizimleri. Beyaz yer malzemenin kendi rengidir.

Kullanım: python Tools/Art/textures.py
Çıktı:    Assets/Showdown/Art/Textures
"""
import math
import pathlib
import random

from PIL import Image, ImageDraw

OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Showdown/Art/Textures"
FINE = 2
TONE, DEEP = (222, 200, 206), (150, 112, 124)


class Sheet:
    """Kenardan taşan çizgi karşı kenardan devam eder. Ölçüler 0-1, y aşağı."""

    def __init__(self, size=1024, seed=1):
        self.n, self.size = size * FINE, size
        self.img = Image.new("RGB", (self.n, self.n), "white")
        self.d, self.rnd = ImageDraw.Draw(self.img), random.Random(seed)

    def fill(self, points, color):
        xs, ys = [p[0] for p in points], [p[1] for p in points]
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if min(xs) + dx < 1 and max(xs) + dx > 0 and min(ys) + dy < 1 and max(ys) + dy > 0:
                    self.d.polygon([((x + dx) * self.n, (y + dy) * self.n) for x, y in points], fill=color)

    def stroke(self, points, width, color, ends=(0.1, 0.1), wobble=0.25):
        """Uçları incelen fırça çizgisi."""
        left, right, last = [], [], len(points) - 1
        seed = self.rnd.random() * 9
        for i, (x, y) in enumerate(points):
            (ax, ay), (bx, by) = points[max(0, i - 1)], points[min(last, i + 1)]
            length = math.hypot(bx - ax, by - ay) or 1
            f = i / last
            w = width / 2 * min(1, ends[0] + f * 4, ends[1] + (1 - f) * 4) * (1 + wobble * math.sin(seed + f * 7))
            nx, ny = -(by - ay) / length * w, (bx - ax) / length * w
            left.append((x + nx, y + ny))
            right.append((x - nx, y - ny))
        self.fill(left + right[::-1], color)

    def save(self, name):
        self.img.resize((self.size, self.size), Image.LANCZOS).quantize(64, dither=Image.Dither.NONE).convert("RGB").save(OUT / f"{name}.png", optimize=True)


def wood():
    """Damarlar x boyunca; birkaç budak."""
    s = Sheet(seed=3)
    knots = [(0.24, 0.3), (0.72, 0.78), (0.62, 0.14)]

    def bend(x, y):
        # Damar çizgileri budağın çevresinden dolaşır.
        for kx, ky in knots:
            dx, dy = (x - kx + 0.5) % 1 - 0.5, (y - ky + 0.5) % 1 - 0.5
            y += math.copysign(0.045, dy) * math.exp(-(dx / 0.075) ** 2 - (dy / 0.07) ** 2)
        return y

    for i in range(26):
        y, x, length = (i + s.rnd.uniform(0.2, 0.8)) / 26, s.rnd.random(), s.rnd.uniform(0.25, 0.8)
        pts = [(x + length * k / 30, y + 0.006 * math.sin(k / 30 * length * 9 + i)) for k in range(31)]
        s.stroke([(a, bend(a, b)) for a, b in pts], s.rnd.choice((0.005, 0.008, 0.013)), DEEP if i % 4 == 0 else TONE)
    for kx, ky in knots:
        for r, color in ((0.034, DEEP), (0.018, DEEP)):
            s.stroke([(kx + r * 1.5 * math.cos(a / 24 * 6.5), ky + r * 0.8 * math.sin(a / 24 * 6.5)) for a in range(25)], 0.006, color)
    s.save("wood")


def suit(kind, x, y, r, roll):
    """Kit'teki deste şekillerinin çizim hâli."""
    if kind == 0:  # kupa
        pts = [(16 * math.sin(t) ** 3 / 17, -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17) for t in (2 * math.pi * i / 40 for i in range(40))]
        shapes = [pts]
    elif kind == 1:  # karo
        shapes = [[(0, -1.05), (0.75, 0), (0, 1.05), (-0.75, 0)]]
    elif kind == 2:  # maça
        pts = [(16 * math.sin(t) ** 3 / 17, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17 - 0.15) for t in (2 * math.pi * i / 40 for i in range(40))]
        shapes = [pts, [(-0.1, 0.2), (0.1, 0.2), (0.36, 1.0), (-0.36, 1.0)]]
    else:  # sinek
        shapes = [[(cx + 0.46 * math.cos(a), cy + 0.46 * math.sin(a)) for a in (2 * math.pi * i / 24 for i in range(24))] for cx, cy in ((0, -0.5), (-0.48, 0.15), (0.48, 0.15))]
        shapes.append([(-0.12, -0.2), (0.12, -0.2), (0.36, 1.0), (-0.36, 1.0)])
    c, k = math.cos(roll), math.sin(roll)
    return [[(x + r * (a * c - b * k), y + r * (a * k + b * c)) for a, b in p] for p in shapes]


def felt():
    """Çuha: tonu hafifçe koyu deste işaretleri ve tek tük tüy çizgileri."""
    s = Sheet(seed=5)
    for i in range(4):
        for j in range(4):
            for p in suit((i + j * 2 + j // 2) % 4, (i + 0.5 * (j % 2) + 0.25) / 4, (j + 0.5) / 4, 0.045, (-0.3, 0.25)[(i + j) % 2]):
                s.fill(p, (232, 226, 232))
    for _ in range(46):
        x, y, a = s.rnd.random(), s.rnd.random(), s.rnd.uniform(-0.5, 0.5)
        s.stroke([(x + 0.018 * k / 6 * math.cos(a), y + 0.018 * k / 6 * math.sin(a) + 0.003 * math.sin(k / 2)) for k in range(7)], 0.0035, (205, 192, 206))
    s.save("felt")


def brick():
    """Çizgi roman tuğlası: her tuğla değil, öbek öbek birkaçı çizilir."""
    s = Sheet(seed=8)
    cols, rows, gap = 4, 8, 0.012
    for j in range(rows):
        for i in range(cols):
            x0, y0 = (i + 0.5 * (j % 2)) / cols + gap, j / rows + gap
            w, h = 1 / cols - 2 * gap, 1 / rows - 2 * gap
            clump = math.sin(i * 2.1 + j * 1.3) + math.sin(j * 2.2 - i * 0.7)
            if clump > 0.75:
                s.fill([(x0, y0), (x0 + w, y0), (x0 + w, y0 + h), (x0, y0 + h)], TONE)
            if clump > 0.1:
                s.stroke([(x0 + 0.01, y0 + h), (x0 + w / 2, y0 + h + 0.003), (x0 + w - 0.01, y0 + h), (x0 + w, y0 + h / 2), (x0 + w - 0.004, y0 + 0.02)], 0.014, DEEP, wobble=0.15)
            elif clump > -0.5:
                s.stroke([(x0 + 0.03, y0 + h), (x0 + w / 2, y0 + h - 0.003), (x0 + w - 0.05, y0 + h)], 0.011, DEEP)
    s.save("brick")


def roof():
    """Yuvarlak uçlu kiremit sıraları."""
    s = Sheet(seed=9)
    cols, rows = 5, 6
    for j in range(rows):
        for i in range(cols):
            cx, top, r = (i + 0.5 * (j % 2) + 0.5) / cols, j / rows, 0.5 / cols
            arc = [(cx + r * math.cos(a), top + 0.055 + 0.108 * max(0, math.sin(a)) ** 0.75) for a in (math.pi * k / 20 for k in range(21))]
            if s.rnd.random() < 0.3:
                s.fill([(cx - r, top)] + arc[::-1] + [(cx + r, top)], TONE)
            s.stroke(arc, 0.016, DEEP, ends=(0.5, 0.5), wobble=0.12)
    s.save("roof")


def stone():
    """Seyrek çatlak ve çentikler."""
    s = Sheet(seed=12)
    for _ in range(7):
        x, y, a, pts = s.rnd.random(), s.rnd.random(), s.rnd.uniform(0, 6.3), []
        for _k in range(5):
            pts.append((x, y))
            a += s.rnd.uniform(-0.9, 0.9)
            x, y = x + 0.045 * math.cos(a), y + 0.045 * math.sin(a)
        s.stroke(pts, 0.011, DEEP, ends=(0.8, 0.05))
    for _ in range(14):
        x, y = s.rnd.random(), s.rnd.random()
        s.stroke([(x + 0.016 * math.cos(k / 2), y + 0.01 * math.sin(k / 2)) for k in range(5)], 0.009, TONE)
    s.save("stone")


def leaf():
    """Yaprak öbekleri: küçük kıvrık fırça darbeleri."""
    s = Sheet(seed=15)
    for j in range(6):
        for i in range(6):
            x, y, r = (i + 0.5 * (j % 2) + s.rnd.uniform(0.3, 0.6)) / 6, (j + s.rnd.uniform(0.3, 0.6)) / 6, s.rnd.uniform(0.03, 0.05)
            if (i * 7 + j * 3) % 5 < 3:
                s.stroke([(x + r * math.cos(a), y + r * 0.8 * math.sin(a)) for a in (0.3 + 2.5 * k / 10 for k in range(11))], 0.018, (178, 196, 176))
    s.save("leaf")


def pages():
    """Destenin yanı: üst üste kart kenarları."""
    s = Sheet(256, seed=18)
    for j in range(12):
        y = (j + 0.5) / 12
        s.stroke([(k / 8 - 0.02, y + 0.008 * math.sin(k + j)) for k in range(10)], 0.018, DEEP if j % 3 == 0 else TONE, ends=(1, 1))
    s.save("pages")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for draw in (wood, felt, brick, roof, stone, leaf, pages):
        draw()
