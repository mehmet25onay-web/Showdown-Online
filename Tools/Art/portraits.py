"""Arayüzdeki yuvarlak portreler ve J, Q, K kartlarındaki büstler: 3D karakterlerin çekimi.

    python Tools/Art/portraits.py [Ad,Ad...]
"""
import sys

from PIL import Image, ImageDraw

import kit
from characters import CHARACTERS, SCALE
from lineup import shoot

SIZE, FINE = 384, 3
BUSTS = kit.ROOT / "Tools/Art/busts"  # render2d.js kartlara koyar
# Zemin rengi, hedef yükseklik, çerçeve boyu
LOOKS = {"Rocker": ("#e0a33c", 1.5, 1.72), "Hawaii": ("#ff9db4", 1.62, 1.95), "Dede": ("#7fb3e6", 1.45, 1.66),
         "Tuggo": ("#f2b04e", 1.53, 1.76), "Pilot": ("#8ed0c6", 1.5, 1.66), "Profesor": ("#a9cf7c", 1.53, 1.74)}


def backdrop(color):
    """Düz zemin üstünde dönen ışın dilimleri; çizgi roman kapağı gibi."""
    n = SIZE * FINE
    rgb = [int(color[i:i + 2], 16) for i in (1, 3, 5)]
    img = Image.new("RGB", (n, n), color)
    d = ImageDraw.Draw(img)
    for k in range(12):
        d.pieslice((-n, -n, 2 * n, 2 * n), k * 30 + 4, k * 30 + 18, fill=tuple(min(255, int(c + (255 - c) * 0.28)) for c in rgb))
    return img


def portrait(name):
    color, middle, height = LOOKS[name]
    kit.reset()
    bust = shoot(CHARACTERS[name](), f"/tmp/portrait_{name}", angle=20, pitch=3, size=(SIZE * 2, SIZE * 2), samples=10, target=(0, -0.05, middle * SCALE), height=height * SCALE)
    BUSTS.mkdir(exist_ok=True)
    bust.save(BUSTS / f"{name}.png", optimize=True)
    n = SIZE * FINE
    img = backdrop(color)
    bust = bust.resize((n, n), Image.LANCZOS)
    img.paste(bust, (0, 0), bust)
    d = ImageDraw.Draw(img)
    d.ellipse((0, 0, n - 1, n - 1), outline="#1a1013", width=n // 36)
    mask = Image.new("L", (n, n), 0)
    ImageDraw.Draw(mask).ellipse((1, 1, n - 2, n - 2), fill=255)
    # Saydam köşelerde koyu renk kalsın ki küçültülürken beyaz kenar oluşmasın.
    out = Image.composite(img, Image.new("RGB", (n, n), "#1a1013"), mask).convert("RGBA")
    out.putalpha(mask)
    out.resize((SIZE, SIZE), Image.LANCZOS).save(kit.ROOT / f"Assets/Showdown/Resources/Portraits/{name}.png", optimize=True)


if __name__ == "__main__":
    for name in sys.argv[1].split(",") if len(sys.argv) > 1 else CHARACTERS:
        portrait(name)
