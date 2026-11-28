"""Generate the Wordys app icons and Play feature graphic with Pillow."""
import json
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
RES = ROOT / "Assets/Resources"
THEME = json.loads((RES / "Themes/klasik.json").read_text(encoding="utf-8"))
GREEN = ImageColor.getrgb(THEME["colors"]["tileCorrect"])
AMBER = ImageColor.getrgb(THEME["colors"]["tileWrongPlace"])
INK = (12, 30, 26)
CREAM = (246, 245, 232)
FONT = RES / "Fonts/Baloo2-ExtraBold.ttf"
SCALE = 3


def mix(a, b, amount):
    return tuple(round(x + (y - x) * amount) for x, y in zip(a, b))


def ribbon(image, x, y, width):
    """Draw four folded faces on a 100-unit grid. The gold tip marks the final stroke."""
    draw = ImageDraw.Draw(image)
    def face(points, color):
        draw.polygon([(round(x + u * width / 100), round(y + v * width / 100))
                      for u, v in points], fill=color)

    face([(0, 0), (20, 0), (37, 63), (17, 63)], mix(GREEN, CREAM, .74))
    face([(17, 63), (37, 63), (60, 12), (40, 12)], mix(GREEN, INK, .13))
    face([(40, 12), (60, 12), (81, 63), (61, 63)], mix(GREEN, CREAM, .43))
    face([(61, 63), (81, 63), (100, 0), (80, 0)], GREEN)
    face([(76.98, 10), (96.98, 10), (100, 0), (80, 0)], AMBER)


def icon():
    side = 1024 * SCALE
    image = Image.new("RGB", (side, side), INK)
    width = side * .73
    ribbon(image, (side - width) / 2, (side - width * .63) / 2, width)
    return image.resize((1024, 1024), Image.Resampling.LANCZOS)


def feature():
    w, h = 1024 * SCALE, 500 * SCALE
    image = Image.new("RGB", (w, h), CREAM)
    draw = ImageDraw.Draw(image)
    # The sloping edge repeats the angle of the final ribbon fold.
    draw.polygon([(654*SCALE, 0), (w, 0), (w, h), (503*SCALE, h)], fill=INK)
    ribbon(image, 638*SCALE, 162*SCALE, 277*SCALE)
    font = ImageFont.truetype(str(FONT), 128 * SCALE)
    left, top, right, bottom = draw.textbbox((0, 0), "Wordys", font=font)
    draw.text((64*SCALE-left, (h-top-bottom)/2), "Wordys", font=font, fill=INK)
    return image.resize((1024, 500), Image.Resampling.LANCZOS)


if __name__ == "__main__":
    app_icon = icon()
    app_icon.save(ROOT / "Assets/Textures/AppIcon.png")
    store = ROOT / "docs/store"
    app_icon.resize((512, 512), Image.Resampling.LANCZOS).save(store / "icon-512.png")
    feature().save(store / "feature-graphic.png")
