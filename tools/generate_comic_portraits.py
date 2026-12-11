#!/usr/bin/env python3
"""Draws the bundled comic contact portraits of clearly fictional characters (issue #34).

The portraits fill in for contact-based games when the address book has too few contact photos. They are drawn with
simple shapes and bold outlines, so they never look like real people. Run from the repository root:

    python3 tools/generate_comic_portraits.py

Requires Pillow. The output is deterministic: the same script always draws the same PNGs.
"""
from pathlib import Path

from PIL import Image, ImageDraw

SCALE = 2
SIZE = 512
OUT = Path("Resources/Raw/contacts")
INK = (43, 38, 36)
W = 12

SKIN = {
    "light": (250, 214, 186),
    "rosy": (244, 196, 170),
    "tan": (222, 170, 128),
    "brown": (168, 112, 76),
    "dark": (122, 80, 56),
}

# name, background, skin, hair style, hair color, extras
CHARACTERS = [
    ("hugo", (126, 196, 224), "rosy", "bald", (230, 230, 228), {"glasses": "round", "mustache": True, "shirt": (64, 110, 170), "bow": (214, 64, 64)}),
    ("frieda", (246, 190, 120), "light", "bun", (196, 196, 204), {"glasses": "cat", "shirt": (186, 74, 112), "earrings": (250, 210, 80)}),
    ("otto", (164, 212, 140), "tan", "cap", (120, 84, 60), {"cap": (98, 108, 86), "beard": True, "shirt": (176, 120, 70)}),
    ("klara", (238, 168, 182), "brown", "curly", (56, 40, 34), {"shirt": (60, 150, 140), "earrings": (240, 240, 250)}),
    ("bruno", (250, 212, 112), "light", "short", (176, 92, 48), {"beard": True, "shirt": (70, 120, 80), "freckles": True}),
    ("grete", (176, 170, 232), "rosy", "long", (236, 186, 92), {"hat": (232, 120, 96), "shirt": (246, 232, 176)}),
    ("franz", (232, 140, 110), "dark", "short", (40, 36, 34), {"glasses": "square", "shirt": (238, 214, 96), "scarf": (70, 90, 170)}),
    ("berta", (140, 200, 196), "tan", "bob", (150, 60, 70), {"shirt": (250, 170, 70), "scarf": (214, 70, 90)}),
    ("emil", (204, 220, 120), "light", "beanie", (220, 170, 120), {"beanie": (200, 60, 60), "shirt": (60, 70, 110), "freckles": True}),
    ("lotte", (250, 200, 160), "brown", "pigtails", (24, 22, 22), {"glasses": "round", "shirt": (120, 90, 180), "bow": (250, 120, 160)}),
]


def s(*values):
    return [v * SCALE for v in values]


def darker(color, amount=0.82):
    return tuple(int(c * amount) for c in color)


def lighter(color, amount=0.35):
    return tuple(int(c + (255 - c) * amount) for c in color)


def ellipse(d, cx, cy, rx, ry, fill, outline=INK, width=W):
    d.ellipse(s(cx - rx, cy - ry, cx + rx, cy + ry), fill=fill, outline=outline, width=width * SCALE if outline else 0)


def portrait(name, background, skin_key, hair, hair_color, extras):
    img = Image.new("RGB", (SIZE * SCALE, SIZE * SCALE), background)
    d = ImageDraw.Draw(img)
    skin = SKIN[skin_key]
    cx, cy, rx, ry = 256, 236, 132, 150
    ellipse(d, 256, 256, 236, 236, lighter(background), outline=None)

    shirt = extras["shirt"]
    d.rounded_rectangle(s(76, 400, 436, 640), radius=130 * SCALE, fill=shirt, outline=INK, width=W * SCALE)
    d.rectangle(s(220, 350, 292, 420), fill=skin, outline=INK, width=W * SCALE)
    d.polygon(s(204, 404, 256, 452, 308, 404), fill=lighter(shirt, 0.5), outline=INK, width=W * SCALE)
    if "scarf" in extras:
        sc = extras["scarf"]
        d.rounded_rectangle(s(176, 388, 336, 440), radius=26 * SCALE, fill=sc, outline=INK, width=W * SCALE)
        d.rounded_rectangle(s(286, 420, 328, 510), radius=16 * SCALE, fill=darker(sc), outline=INK, width=W * SCALE)
    if "bow" in extras and hair not in ("pigtails",):
        b = extras["bow"]
        d.polygon(s(256, 420, 212, 398, 212, 444), fill=b, outline=INK, width=W * SCALE // 2 * 2)
        d.polygon(s(256, 420, 300, 398, 300, 444), fill=b, outline=INK, width=W * SCALE // 2 * 2)
        ellipse(d, 256, 420, 12, 12, darker(b), width=8)

    if hair == "long":
        d.rounded_rectangle(s(cx - rx - 26, cy - 90, cx + rx + 26, cy + 190), radius=90 * SCALE, fill=hair_color, outline=INK, width=W * SCALE)
    if hair == "bun":
        ellipse(d, cx, cy - ry - 22, 62, 54, hair_color)
    if hair == "pigtails":
        ellipse(d, cx - rx - 30, cy + 10, 50, 70, hair_color)
        ellipse(d, cx + rx + 30, cy + 10, 50, 70, hair_color)
        b = extras["bow"]
        for x in (cx - rx - 12, cx + rx + 12):
            ellipse(d, x, cy - 52, 24, 16, b, width=8)
    if hair == "bob":
        d.rounded_rectangle(s(cx - rx - 22, cy - ry - 16, cx + rx + 22, cy + 70), radius=120 * SCALE, fill=hair_color, outline=INK, width=W * SCALE)

    for side in (-1, 1):
        ellipse(d, cx + side * (rx - 4), cy + 14, 26, 36, skin)
        if "earrings" in extras:
            ellipse(d, cx + side * (rx - 4), cy + 56, 11, 11, extras["earrings"], width=6)
    ellipse(d, cx, cy, rx, ry, skin)

    if hair in ("short", "bun", "bob", "long", "pigtails"):
        d.chord(s(cx - rx - 8, cy - ry - 12, cx + rx + 8, cy + ry - 40), 186, 354, fill=hair_color, outline=INK, width=W * SCALE)
        if hair == "short":
            for x in range(cx - 96, cx + 97, 48):
                ellipse(d, x, cy - 96, 30, 22, hair_color, outline=None)
    if hair == "curly":
        for i, (x, y) in enumerate([(-120, -40), (-112, -100), (-70, -140), (-14, -158), (44, -152), (96, -124), (124, -70), (128, -20), (-60, -96), (0, -110), (60, -100)]):
            ellipse(d, cx + x, cy + y, 46, 44, hair_color, width=W if i < 8 else 0, outline=INK if i < 8 else None)
    if hair == "bald":
        for side in (-1, 1):
            ellipse(d, cx + side * (rx - 18), cy - 34, 34, 46, hair_color)
        d.arc(s(cx - 70, cy - 150, cx - 20, cy - 110), 200, 320, fill=lighter(skin, 0.6), width=8 * SCALE)

    if extras.get("beard"):
        d.chord(s(cx - rx + 2, cy - 60, cx + rx - 2, cy + ry + 30), 0, 180, fill=hair_color, outline=INK, width=W * SCALE)

    blush = lighter((236, 120, 120), 0.25)
    for side in (-1, 1):
        ellipse(d, cx + side * 74, cy + 46, 26, 16, blush, outline=None)
        ex, ey = cx + side * 52, cy - 6
        ellipse(d, ex, ey, 24, 28, (255, 255, 255), width=8)
        ellipse(d, ex + 4, ey + 4, 12, 14, INK, outline=None)
        ellipse(d, ex + 8, ey - 2, 4, 4, (255, 255, 255), outline=None)
        brow = darker(hair_color, 0.6) if hair_color[0] < 200 else (130, 120, 110)
        d.arc(s(ex - 30, ey - 64, ex + 30, ey - 24), 200, 340, fill=brow, width=10 * SCALE)
    if extras.get("freckles"):
        for side in (-1, 1):
            for dx, dy in ((0, 0), (16, 8), (-14, 10), (6, 20)):
                ellipse(d, cx + side * 70 + dx, cy + 40 + dy, 4, 4, darker(skin, 0.7), outline=None)

    d.arc(s(cx - 18, cy + 10, cx + 18, cy + 54), 20, 160, fill=darker(skin, 0.7), width=9 * SCALE)
    if extras.get("mustache"):
        for side in (-1, 1):
            ellipse(d, cx + side * 32, cy + 68, 38, 18, hair_color, width=8)
    if extras.get("beard"):
        d.chord(s(cx - 44, cy + 56, cx + 44, cy + 116), 0, 180, fill=(170, 60, 70), outline=INK, width=8 * SCALE)
    else:
        d.chord(s(cx - 50, cy + 52, cx + 50, cy + 120), 0, 180, fill=(170, 60, 70), outline=INK, width=8 * SCALE)
        d.chord(s(cx - 26, cy + 92, cx + 26, cy + 118), 0, 180, fill=(236, 120, 120))

    glasses = extras.get("glasses")
    if glasses:
        for side in (-1, 1):
            ex, ey = cx + side * 52, cy - 6
            if glasses == "square":
                d.rounded_rectangle(s(ex - 42, ey - 36, ex + 42, ey + 36), radius=12 * SCALE, outline=INK, width=10 * SCALE)
            elif glasses == "cat":
                d.rounded_rectangle(s(ex - 44, ey - 34, ex + 44, ey + 34), radius=30 * SCALE, outline=(150, 40, 90), width=10 * SCALE)
            else:
                d.ellipse(s(ex - 42, ey - 42, ex + 42, ey + 42), outline=INK, width=10 * SCALE)
        d.arc(s(cx - 14, cy - 22, cx + 14, cy + 2), 200, 340, fill=INK, width=8 * SCALE)

    if "cap" in extras:
        c = extras["cap"]
        d.chord(s(cx - rx - 10, cy - ry - 30, cx + rx + 10, cy + 40), 180, 360, fill=c, outline=INK, width=W * SCALE)
        d.rounded_rectangle(s(cx - rx - 20, cy - 70, cx + rx + 60, cy - 40), radius=14 * SCALE, fill=darker(c), outline=INK, width=W * SCALE)
    if "beanie" in extras:
        c = extras["beanie"]
        ellipse(d, cx, cy - ry - 34, 30, 30, (250, 250, 250))
        d.chord(s(cx - rx - 10, cy - ry - 20, cx + rx + 10, cy + 60), 180, 360, fill=c, outline=INK, width=W * SCALE)
        d.rounded_rectangle(s(cx - rx - 16, cy - 76, cx + rx + 16, cy - 30), radius=20 * SCALE, fill=lighter(c, 0.25), outline=INK, width=W * SCALE)
    if "hat" in extras:
        c = extras["hat"]
        ellipse(d, cx, cy - 86, rx + 86, 40, c)
        d.chord(s(cx - 100, cy - ry - 70, cx + 100, cy - 40), 180, 360, fill=c, outline=INK, width=W * SCALE)
        d.rectangle(s(cx - 98, cy - 110, cx + 98, cy - 88), fill=(250, 240, 200), outline=INK, width=8 * SCALE)

    return img.resize((SIZE, SIZE), Image.LANCZOS)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, background, skin, hair, hair_color, extras in CHARACTERS:
        image = portrait(name, background, skin, hair, hair_color, extras).quantize(colors=96, method=Image.Quantize.MEDIANCUT)
        image.save(OUT / f"contact_{name}.png", optimize=True)
        print(f"wrote {OUT / f'contact_{name}.png'}")


if __name__ == "__main__":
    main()
