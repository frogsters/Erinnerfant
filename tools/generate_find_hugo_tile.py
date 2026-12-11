"""Builds the illustrated "Finde Hugo" tile of the games menu (issue #28).

Lays a few bundled comic portrait cards and warm card backs on the wood table background, so the tile shows the game
at a glance. Run from the repository root: python3 tools/generate_find_hugo_tile.py
"""
from PIL import Image, ImageDraw, ImageFont

SIZE = 512
CARD_W, CARD_H = 132, 172
BACK = (230, 81, 0)
BACK_INNER = (255, 183, 77)
FACE = (255, 248, 225)
EDGE = (93, 64, 55)
FOUND = (46, 125, 50)


def font(size):
    for name in ("DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def face_card(portrait, name, found=False):
    card = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(card)
    draw.rounded_rectangle((0, 0, CARD_W - 1, CARD_H - 1), 14, fill=FACE, outline=FOUND if found else EDGE, width=6 if found else 2)
    photo = Image.open(portrait).convert("RGB").resize((CARD_W - 16, CARD_W - 16))
    card.paste(photo, (8, 8))
    label = font(22)
    width = draw.textlength(name, font=label)
    draw.text(((CARD_W - width) / 2, CARD_W - 2), name, fill=(0, 0, 0), font=label)
    return card


def back_card():
    card = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(card)
    draw.rounded_rectangle((0, 0, CARD_W - 1, CARD_H - 1), 14, fill=BACK, outline=EDGE, width=2)
    draw.rounded_rectangle((10, 10, CARD_W - 11, CARD_H - 11), 10, outline=BACK_INNER, width=4)
    mark = font(80)
    width = draw.textlength("?", font=mark)
    draw.text(((CARD_W - width) / 2, 34), "?", fill=(255, 255, 255), font=mark)
    return card


def main():
    table = Image.open("Resources/Raw/games/bg_wood_table.jpg").convert("RGB")
    side = min(table.size)
    tile = table.crop((0, (table.height - side) // 2, side, (table.height - side) // 2 + side)).resize((SIZE, SIZE))
    cards = [
        (face_card("Resources/Raw/contacts/contact_hugo.png", "Hugo", found=True), (40, 60), -8),
        (back_card(), (190, 40), 4),
        (face_card("Resources/Raw/contacts/contact_frieda.png", "Frieda"), (340, 70), 9),
        (back_card(), (60, 280), 6),
        (face_card("Resources/Raw/contacts/contact_otto.png", "Otto"), (200, 270), -5),
        (back_card(), (345, 290), -7),
    ]
    for card, (x, y), angle in cards:
        rotated = card.rotate(angle, expand=True, resample=Image.BICUBIC)
        shadow = Image.new("RGBA", rotated.size, (0, 0, 0, 0))
        shadow.putalpha(rotated.getchannel("A").point(lambda a: int(a * 0.35)))
        tile.paste((0, 0, 0), (x + 6, y + 8), shadow)
        tile.paste(rotated, (x, y), rotated)
    tile.save("Resources/Raw/games/tile_find_hugo.jpg", quality=86, optimize=True)


if __name__ == "__main__":
    main()
