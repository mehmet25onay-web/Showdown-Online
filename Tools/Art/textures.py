"""Döşenebilir (tileable) yüzey dokularını üretir: albedo + normal.

Kullanım: python Tools/Art/textures.py
Çıktı:    Assets/Showdown/Art/Textures
"""
import pathlib
import numpy as np
from PIL import Image

OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Showdown/Art/Textures"
N = 1024
Y, X = np.mgrid[0:N, 0:N] / N


def noise(seed, sx, sy=None, power=1.0):
    """Periyodik gauss gürültüsü, 0-1 aralığında. sx, sy: yaklaşık özellik sıklığı."""
    sy = sy or sx
    rng = np.random.default_rng(seed)
    f = np.fft.fft2(rng.standard_normal((N, N)))
    fx, fy = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N)
    f *= np.exp(-((fx / sx) ** 2 + (fy / sy) ** 2))
    v = np.real(np.fft.ifft2(f))
    v = (v - v.mean()) / (v.std() * 5) + 0.5
    return np.clip(v, 0, 1) ** power


def fbm(seed, base, octaves=5, stretch=1.0):
    total, amp, norm = 0, 1.0, 0
    for o in range(octaves):
        total = total + amp * noise(seed + o, base * 2 ** o, base * 2 ** o * stretch)
        norm += amp
        amp *= 0.55
    v = total / norm
    return (v - v.min()) / (v.max() - v.min())


def normal_map(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def lerp(a, b, t):
    return np.asarray(a) + (np.asarray(b) - np.asarray(a)) * t[..., None]


def save(name, arr, size=N):
    img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB")
    if size != N:
        img = img.resize((size, size), Image.LANCZOS)
    img.save(OUT / f"{name}.png", optimize=True)


def bricks(cols, rows, gap):
    """Tuğla deseni: 0 derz, 1 tuğla; ayrıca tuğla başına rastgele ton."""
    r = np.floor(Y * rows).astype(int)
    x = (X * cols + (r % 2) * 0.5) % cols
    c = np.floor(x).astype(int)
    fx, fy = x - c, Y * rows - r
    edge = np.minimum(np.minimum(fx, 1 - fx) / rows * cols * (rows / cols) ** 2, np.minimum(fy, 1 - fy))
    tone = np.random.default_rng(5).random((rows, cols))[r % rows, c % cols]
    return np.clip(edge / gap - 0.4, 0, 1), tone, fy


def main():
    OUT.mkdir(parents=True, exist_ok=True)

    grain = fbm(10, 3, 6, stretch=22)
    pores = noise(30, 6, 300)
    ring = 0.5 + 0.5 * np.sin((Y * 14 + grain * 3.0) * 2 * np.pi)
    wood = np.clip(0.55 * grain + 0.3 * ring + 0.15 * pores, 0, 1)
    save("wood", lerp((0.13, 0.055, 0.03), (0.46, 0.235, 0.125), wood))
    save("wood_n", normal_map(wood * 0.5 + pores * 0.5, 3.0))

    fuzz = noise(50, 330)
    blotch = fbm(60, 3, 4)
    felt = np.clip(0.62 + 0.55 * (fuzz - 0.5) + 0.35 * (blotch - 0.5), 0, 1)
    save("felt", np.dstack([felt] * 3) * 0.75 + 0.25)
    save("felt_n", normal_map(fuzz, 1.6))

    mask, tone, _ = bricks(6, 14, 0.09)
    rough = fbm(80, 24, 4)
    brick = lerp((0.36, 0.09, 0.065), (0.62, 0.19, 0.13), np.clip(tone * 0.7 + rough * 0.4 - 0.05, 0, 1))
    save("brick", brick * mask[..., None] + np.array((0.33, 0.29, 0.26)) * (1 - mask[..., None]) * (0.8 + 0.3 * rough[..., None]), 512)
    save("brick_n", normal_map(mask + rough * 0.25, 4.0), 512)

    mask, tone, fy = bricks(10, 12, 0.07)
    tile = np.clip(0.45 + 0.4 * tone + 0.25 * rough - 0.25 * fy, 0, 1) * (0.35 + 0.65 * mask)
    save("roof", np.dstack([tile] * 3), 512)
    save("roof_n", normal_map(mask * 0.6 + fy * 0.9, 4.0), 512)

    stone = fbm(100, 10, 6)
    save("stone", np.dstack([0.72 + 0.28 * stone] * 3), 512)
    save("stone_n", normal_map(stone, 5.0), 512)

    fur = np.clip(0.6 * noise(120, 150, 16) + 0.4 * noise(121, 260, 30), 0, 1)
    fur = (fur - fur.min()) / (fur.max() - fur.min())
    save("fur", np.dstack([0.45 + 0.55 * fur] * 3), 512)
    save("fur_n", normal_map(fur, 6.0), 512)

    weave = 0.5 + 0.25 * np.sin(X * 2 * np.pi * 128) + 0.25 * np.sin(Y * 2 * np.pi * 128)
    save("cloth", np.dstack([0.82 + 0.18 * weave * (0.7 + 0.3 * blotch)] * 3), 512)
    save("cloth_n", normal_map(weave, 1.2), 512)


if __name__ == "__main__":
    main()
