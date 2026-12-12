#!/usr/bin/env python3
"""Generates the illustrated games menu tile of the "Durchgerüttelt" (issue #35). The animal sound clips in
Resources/Raw/games/sounds/ are real recordings, see THIRD_PARTY_NOTICES.md.
Run from the repository root: python3 tools/generate_dice_quiz_assets.py"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

TILE = Path("Resources/Raw/games/tile_dice_quiz.jpg")


def main():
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
