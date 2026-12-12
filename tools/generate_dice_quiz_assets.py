#!/usr/bin/env python3
"""Generates the compact assets of the "Durchgerüttelt" (issue #35): six short animal sound clips (mono, 16 kHz,
16 bit) and the illustrated games menu tile. Run from the repository root: python3 tools/generate_dice_quiz_assets.py"""
import math
import random
import struct
import wave
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

RATE = 16000
SOUNDS = Path("Resources/Raw/games/sounds")
TILE = Path("Resources/Raw/games/tile_dice_quiz.jpg")


def envelope(i, n, attack=0.05, release=0.25):
    t = i / n
    if t < attack:
        return t / attack
    if t > 1 - release:
        return max(0.0, (1 - t) / release)
    return 1.0


def write(name, samples):
    SOUNDS.mkdir(parents=True, exist_ok=True)
    peak = max(1e-6, max(abs(s) for s in samples))
    with wave.open(str(SOUNDS / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(32000 * 0.85 * s / peak)) for s in samples))


def tone(seconds, freq_at, harmonics=((1, 1.0),), vibrato=0.0, noise=0.0, attack=0.05, release=0.25, seed=1):
    rnd = random.Random(seed)
    n = int(RATE * seconds)
    phase = 0.0
    out = []
    for i in range(n):
        t = i / RATE
        f = freq_at(t / seconds) * (1 + vibrato * math.sin(2 * math.pi * 6 * t))
        phase += 2 * math.pi * f / RATE
        s = sum(a * math.sin(k * phase) for k, a in harmonics)
        s += noise * (rnd.random() * 2 - 1)
        out.append(s * envelope(i, n, attack, release))
    return out


def silence(seconds):
    return [0.0] * int(RATE * seconds)


def main():
    # Elephant: a warm, rising trumpet.
    write("elephant", tone(0.9, lambda p: 260 + 120 * math.sin(math.pi * p), ((1, 1), (2, 0.6), (3, 0.45), (5, 0.25)), vibrato=0.02, noise=0.05))
    # Bird: two quick chirps.
    chirp = tone(0.16, lambda p: 2600 + 1400 * p, ((1, 1),), attack=0.1, release=0.4)
    write("bird", chirp + silence(0.08) + chirp + silence(0.06) + tone(0.22, lambda p: 3600 - 900 * p, ((1, 1),), attack=0.1, release=0.4))
    # Bee: a soft buzzing hum.
    write("bee", tone(0.9, lambda p: 220 + 10 * math.sin(14 * p), ((1, 1), (2, 0.7), (3, 0.5), (4, 0.35), (6, 0.2)), vibrato=0.04, attack=0.15, release=0.3))
    # Dog: two short barks.
    bark = tone(0.18, lambda p: 520 - 260 * p, ((1, 1), (2, 0.5), (3, 0.3)), noise=0.35, attack=0.02, release=0.5, seed=3)
    write("dog", bark + silence(0.12) + bark)
    # Cat: a gentle meow, rising then falling.
    write("cat", tone(0.75, lambda p: 520 + 380 * math.sin(math.pi * min(1, p * 1.2)), ((1, 1), (2, 0.4), (3, 0.2)), vibrato=0.015, attack=0.15, release=0.35))
    # Horse: a whinny, a falling vibrato.
    write("horse", tone(0.95, lambda p: 900 - 500 * p, ((1, 1), (2, 0.5), (3, 0.25)), vibrato=0.08, noise=0.06, attack=0.05, release=0.35, seed=5))

    # Tile: a warm table with two friendly dice and a question bubble.
    w, h = 640, 400
    img = Image.new("RGB", (w, h), (240, 196, 120))
    d = ImageDraw.Draw(img)
    for y in range(h):
        c = int(232 - 40 * y / h)
        d.line([(0, y), (w, y)], fill=(c, int(c * 0.78), int(c * 0.5)))
    def die(cx, cy, s, face, angle):
        layer = Image.new("RGBA", (s + 40, s + 40), (0, 0, 0, 0))
        ld = ImageDraw.Draw(layer)
        ld.rounded_rectangle([20, 20, 20 + s, 20 + s], radius=s // 5, fill=(255, 252, 245), outline=(93, 64, 55), width=6)
        pos = {1: [(1, 1)], 3: [(0, 0), (1, 1), (2, 2)], 5: [(0, 0), (2, 0), (1, 1), (0, 2), (2, 2)]}[face]
        r = s // 11
        for cxx, cyy in pos:
            px = 20 + s * (0.25 + 0.25 * cxx)
            py = 20 + s * (0.25 + 0.25 * cyy)
            ld.ellipse([px - r, py - r, px + r, py + r], fill=(38, 50, 56))
        layer = layer.rotate(angle, resample=Image.BICUBIC, expand=True)
        shadow = Image.new("RGBA", layer.size, (0, 0, 0, 0))
        shadow.paste((60, 30, 10, 90), mask=layer.split()[3])
        shadow = shadow.filter(ImageFilter.GaussianBlur(8))
        img.paste(shadow, (cx - layer.width // 2 + 10, cy - layer.height // 2 + 14), shadow)
        img.paste(layer, (cx - layer.width // 2, cy - layer.height // 2), layer)
    die(230, 240, 150, 5, 12)
    die(410, 260, 130, 3, -15)
    d = ImageDraw.Draw(img)
    d.ellipse([440, 40, 600, 160], fill=(255, 255, 255), outline=(93, 64, 55), width=5)
    d.polygon([(470, 145), (450, 190), (510, 155)], fill=(255, 255, 255))
    d.text((505, 62), "?", fill=(239, 108, 0), font_size=80) if hasattr(d, "text") else None
    img.save(TILE, "JPEG", quality=78, optimize=True, progressive=True)


if __name__ == "__main__":
    main()
