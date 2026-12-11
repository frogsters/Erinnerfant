#!/usr/bin/env python3
"""Prepares the bundled placeholder scenes of the photo pool (issue #34).

The ten scenes fill in for missing own photos in the picture puzzle and every other photo game. The three original
puzzle photos stay as they are; the seven new scenes were generated as 1024 x 1024 images from the prompts below and
are normalized here to square 1024 px progressive JPEGs, so the APK stays small. Run from the repository root:

    python3 tools/prepare_placeholder_photos.py <folder with puzzle_<name>.src.jpg files>

Requires Pillow. The output is deterministic for the same sources.
"""
import sys
from pathlib import Path

from PIL import Image

SIDE = 1024
QUALITY = 72
OUT = Path("Resources/Raw/games")

STYLE = ("Warm, bright, cheerful, highly detailed photographic scene, sharp focus everywhere, rich distinct colors and "
         "many recognizable details across the whole image so it works well as a jigsaw puzzle for seniors, no people "
         "in close-up, no text, no logos, no watermark, square composition.")

PROMPTS = {
    "sunflowers": "A sunny field of tall sunflowers in front of an old Austrian farmhouse with a red tiled roof and green shutters, blue summer sky with white clouds, a wooden fence and a bicycle with a basket.",
    "vineyard": "An autumn vineyard on terraced hills above the Danube river in the Wachau valley, golden and red leaves, ripe grapes, a small baroque church tower, a winding path and a wooden bench.",
    "harbor": "A small sunny fishing harbor with colorful wooden boats in blue, red and yellow, a white lighthouse, seagulls, stacked lobster baskets and pastel houses along the quay.",
    "winter": "A snowy alpine winter village at golden afternoon light, wooden chalets with glowing windows, a church with an onion dome, a horse-drawn sleigh, snow-covered fir trees and a frozen pond.",
    "balloons": "Many colorful hot air balloons floating over a green rolling countryside with a lake, patchwork fields and a small village, clear morning sky.",
    "orchard": "An apple orchard at harvest time, trees full of red and yellow apples, a wooden ladder leaning on a tree, woven baskets filled with apples, a red wheelbarrow and wildflowers in the grass.",
    "kitchen": "A cozy farmhouse kitchen table by a sunny window, a Gugelhupf cake, a coffee pot and cups with flower pattern, a vase of tulips, a checked tablecloth, a sleeping tabby cat on a chair and geraniums on the windowsill.",
}


def normalize(source: Path, target: Path) -> None:
    image = Image.open(source).convert("RGB")
    side = min(image.size)
    left, top = (image.width - side) // 2, (image.height - side) // 2
    image = image.crop((left, top, left + side, top + side)).resize((SIDE, SIDE), Image.LANCZOS)
    image.save(target, "JPEG", quality=QUALITY, optimize=True, progressive=True)


def main() -> None:
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    sources = Path(sys.argv[1])
    OUT.mkdir(parents=True, exist_ok=True)
    for name in PROMPTS:
        target = OUT / f"puzzle_{name}.jpg"
        normalize(sources / f"puzzle_{name}.src.jpg", target)
        print(f"wrote {target} ({target.stat().st_size // 1024} KiB)")


if __name__ == "__main__":
    main()
