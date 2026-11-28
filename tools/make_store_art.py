"""Draw the app icon and the Play Store feature graphic from the Klasik theme colours.

Outputs:
  Assets/Textures/AppIcon.png      1024x1024 (Unity app icon)
  docs/store/icon-512.png          512x512   (Play listing icon)
  docs/store/feature-graphic.png   1024x500  (Play feature graphic)

Fonts: Baloo 2 ExtraBold for the icon and LiberationSans for the feature graphic.
Usage:  python tools/make_store_art.py  (needs Pillow)
"""
import json
import os
from PIL import Image, ImageColor, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = os.path.join(ROOT, "Assets", "TextMesh Pro", "Fonts", "LiberationSans.ttf")

# Feature graphic palette.
BG = (20, 24, 36)
BG_TOP = (30, 36, 56)
GREEN = (31, 181, 127)
YELLOW = (245, 165, 36)
GREY = (75, 85, 112)
WHITE = (255, 255, 255)
SS = 4  # supersampling for smooth edges


def shade(color, k):
    return tuple(max(0, min(255, int(c * k))) for c in color)


def tile(draw, box, color, radius):
    """Kabarık 3D tile: darker bottom edge, face on top with a lighter upper half."""
    x0, y0, x1, y1 = box
    edge = int((y1 - y0) * 0.09)
    draw.rounded_rectangle((x0, y0 + edge, x1, y1), radius=radius, fill=shade(color, 0.62))
    draw.rounded_rectangle((x0, y0, x1, y1 - edge), radius=radius, fill=color)
    hi = int((y1 - y0 - edge) * 0.45)
    draw.rounded_rectangle((x0 + 2, y0 + 2, x1 - 2, y0 + hi), radius=radius, fill=shade(color, 1.08))
    draw.rectangle((x0 + radius, y0 + hi - radius, x1 - radius, y0 + hi), fill=shade(color, 1.08))


def background(w, h):
    img = Image.new("RGB", (w, h), BG)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(BG_TOP, BG)))
    return img


def letter(draw, center, text, size, color=WHITE):
    font = ImageFont.truetype(FONT, size)
    # A stroke in the same colour makes the regular face bold.
    draw.text(center, text, font=font, fill=color, anchor="mm", stroke_width=max(1, size // 22), stroke_fill=color)


def icon(size):
    with open(os.path.join(ROOT, "Assets", "Resources", "Themes", "klasik.json"), encoding="utf-8") as source:
        theme = json.load(source)
    side = size * SS
    top = ImageColor.getrgb(theme["background"]["top"])
    bottom = ImageColor.getrgb(theme["background"]["bottom"])
    img = Image.new("RGB", (side, side))
    draw = ImageDraw.Draw(img)
    for y in range(side):
        t = y / (side - 1)
        draw.line((0, y, side, y), fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))

    # A lifted amber tile breaks the grid while keeping the silhouette compact.
    positions = [(0.16, 0.17, "tileCorrect"), (0.51, 0.12, "tileWrongPlace"),
                 (0.16, 0.52, "tileCorrect"), (0.51, 0.52, "tileAbsent")]
    width = round(side * 0.33)
    radius = round(width * 0.22)
    rim = max(1, round(side * 0.003))
    for x, y, role in positions:
        left, top_y = round(x * side), round(y * side)
        right, base = left + width, top_y + width
        face = ImageColor.getrgb(theme["colors"][role])
        draw.rounded_rectangle((left, top_y, right, base), radius, fill=shade(face, 0.51),
                               outline=bottom, width=rim)
        draw.rounded_rectangle((left + rim, top_y + rim, right - rim, base - width // 9),
                               radius - rim, fill=face)
        draw.line((left + radius, top_y + rim, right - radius, top_y + rim),
                  fill=tuple(round(v + (255 - v) * 0.30) for v in face), width=rim)

    font_path = os.path.join(ROOT, "Assets", "Resources", "Fonts", "Baloo2-ExtraBold.ttf")
    font = ImageFont.truetype(font_path, round(side * 0.64))
    l, t, r, b = draw.textbbox((0, 0), "W", font=font)
    x = (side - l - r) / 2
    y = side * 0.49 - (t + b) / 2
    draw.text((x, y + side * 0.012), "W", font=font, fill=bottom,
              stroke_width=round(side * 0.010), stroke_fill=bottom)
    draw.text((x, y), "W", font=font, fill=theme["colors"]["tileText"],
              stroke_width=round(side * 0.006), stroke_fill=bottom)
    return img.resize((size, size), Image.Resampling.LANCZOS)


def feature_graphic():
    w, h = 1024 * SS, 500 * SS
    img = background(w, h)
    d = ImageDraw.Draw(img)

    word = "WORDYS"
    colors = [GREEN, YELLOW, GREY, GREEN, GREEN, YELLOW]
    size = int(h * 0.26)
    gap = int(size * 0.12)
    total = len(word) * size + (len(word) - 1) * gap
    x = (w - total) // 2
    y = (h - size) // 2
    for ch, color in zip(word, colors):
        tile(d, (x, y, x + size, y + size), color, int(size * 0.14))
        letter(d, (x + size // 2, y + size // 2 - int(size * 0.03)), ch, int(size * 0.62))
        x += size + gap
    return img.resize((1024, 500), Image.LANCZOS)


def main():
    os.makedirs(os.path.join(ROOT, "Assets", "Textures"), exist_ok=True)
    os.makedirs(os.path.join(ROOT, "docs", "store"), exist_ok=True)
    icon(1024).save(os.path.join(ROOT, "Assets", "Textures", "AppIcon.png"))
    icon(512).save(os.path.join(ROOT, "docs", "store", "icon-512.png"))
    feature_graphic().save(os.path.join(ROOT, "docs", "store", "feature-graphic.png"))
    print("ok")


if __name__ == "__main__":
    main()
