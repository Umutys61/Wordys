"""Render the Wordys app icons and Play feature graphic with Pillow."""
import json
import math
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
RES = ROOT / "Assets/Resources"
THEME = json.loads((RES / "Themes/klasik.json").read_text(encoding="utf-8"))
GREEN = ImageColor.getrgb(THEME["colors"]["tileCorrect"])
GOLD = ImageColor.getrgb(THEME["colors"]["tileWrongPlace"])
INK = ImageColor.getrgb(THEME["background"]["bottom"])
PAPER = (255, 250, 226)
FONT = RES / "Fonts/Baloo2-ExtraBold.ttf"


def blend(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def backdrop(w, h, center):
    # A soft pool of light behind the tile, falling off into the Classic background.
    miniature = Image.new("RGB", (256, round(256 * h / w)))
    mw, mh = miniature.size
    miniature.putdata([
        blend(INK, (25, 75, 61), math.exp(-5 * (((x / mw - center) * w / h) ** 2 + (y / mh - .43) ** 2)))
        for y in range(mh) for x in range(mw)
    ])
    return miniature.resize((w, h), Image.Resampling.BICUBIC)


def stone():
    art = Image.new("RGBA", (800, 800))
    d = ImageDraw.Draw(art)
    d.rounded_rectangle((94, 99, 706, 725), 135, fill=(7, 78, 59))
    d.rounded_rectangle((94, 82, 706, 701), 135, fill=blend(GREEN, PAPER, .63))
    mask = Image.new("L", art.size)
    ImageDraw.Draw(mask).rounded_rectangle((99, 88, 701, 690), 130, fill=255)
    face = Image.new("RGB", (1, 800))
    face.putdata([blend(blend(GREEN, PAPER, .48), blend(GREEN, INK, .20), y / 799) for y in range(800)])
    art.paste(face.resize(art.size), (0, 0), mask)
    font = ImageFont.truetype(str(FONT), 545)
    l, t, r, b = d.textbbox((0, 0), "W", font=font)
    xy = (400 - (l + r) / 2, 392 - (t + b) / 2)
    d.text((xy[0], xy[1] + 10), "W", font=font, fill=(20, 106, 77))
    d.text(xy, "W", font=font, fill=PAPER)
    return art.rotate(10, Image.Resampling.BICUBIC, expand=True)


def place_stone(canvas, center, side):
    tile = stone().resize((side, side), Image.Resampling.LANCZOS)
    x, y = (round(c - side / 2) for c in center)
    shade = Image.new("L", canvas.size)
    shade.paste(tile.getchannel("A"), (x, y + side // 32))
    canvas.paste(INK, mask=shade.filter(ImageFilter.GaussianBlur(side / 38)))
    canvas.paste(tile, (x, y), tile)


def sparkle(draw, x, y, radius):
    points = []
    for i in range(8):
        angle = i * math.pi / 4
        length = radius if i % 2 == 0 else radius * .28
        points.append((x + length * math.cos(angle), y + length * math.sin(angle)))
    draw.polygon(points, fill=GOLD)


def icon():
    image = backdrop(1024, 1024, .5)
    place_stone(image, (500, 530), 1060)
    sparkle(ImageDraw.Draw(image), 809, 170, 57)
    return image


def feature():
    # Work at double size to keep the diagonal lines and type smooth.
    image = backdrop(2048, 1000, .75)
    d = ImageDraw.Draw(image)
    for radius in (390, 455, 520, 585, 650):
        d.ellipse((1530-radius, 492-radius, 1530+radius, 492+radius),
                  outline=(31, 57, 50), width=2)
    font = ImageFont.truetype(str(FONT), 276)
    d.text((140, 478), "Wordys", anchor="lm", font=font, fill=PAPER)
    for i, color in enumerate((GREEN, GOLD, ImageColor.getrgb(THEME["colors"]["tileAbsent"]))):
        x = 158 + i * 43
        d.rounded_rectangle((x, 652, x + 28, 680), 8, fill=color)
    place_stone(image, (1510, 498), 860)
    sparkle(d, 1814, 186, 45)
    sparkle(d, 1174, 778, 21)
    return image.resize((1024, 500), Image.Resampling.LANCZOS)


if __name__ == "__main__":
    app_icon = icon()
    app_icon.save(ROOT / "Assets/Textures/AppIcon.png")
    store = ROOT / "docs/store"
    app_icon.resize((512, 512), Image.Resampling.LANCZOS).save(store / "icon-512.png")
    feature().save(store / "feature-graphic.png")

