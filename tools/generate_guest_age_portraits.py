#!/usr/bin/env python3
"""Draws the comic portraits of the guest age buttons on the "Wer spielt?" screen (issue #115).

The portraits use the drawing code and style of the comic contact portraits of "Finde Hugo"
(tools/generate_comic_portraits.py), but show four new, unnamed figures, one per guest age range.
Run from the repository root:

    python3 tools/generate_guest_age_portraits.py

Requires Pillow. The output is deterministic: the same script always draws the same PNGs.
"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from generate_comic_portraits import portrait  # noqa: E402

OUT = Path("Resources/Raw/age")

# file name, background, skin, hair style, hair color, extras
PORTRAITS = [
    ("guest_age_children", (250, 206, 120), "light", "beanie", (190, 120, 60), {"beanie": (60, 150, 170), "shirt": (226, 86, 72), "freckles": True}),
    ("guest_age_adults", (150, 206, 170), "tan", "long", (70, 46, 34), {"shirt": (70, 96, 160), "earrings": (240, 200, 90)}),
    ("guest_age_60_79", (150, 190, 230), "rosy", "short", (150, 150, 156), {"glasses": "square", "shirt": (92, 132, 84)}),
    ("guest_age_80_plus", (214, 186, 226), "light", "bun", (240, 240, 238), {"glasses": "round", "shirt": (150, 96, 140), "scarf": (96, 130, 176)}),
]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, background, skin, hair, hair_color, extras in PORTRAITS:
        image = portrait(name, background, skin, hair, hair_color, extras).quantize(colors=96, method=Image.Quantize.MEDIANCUT)
        image.save(OUT / f"{name}.png", optimize=True)
        print(f"wrote {OUT / f'{name}.png'}")


if __name__ == "__main__":
    main()
