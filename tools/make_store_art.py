"""Draw the app icon and the Play Store feature graphic from the Klasik theme colours.

Outputs:
  Assets/Textures/AppIcon.png      1024x1024 (Unity app icon)
  docs/store/icon-512.png          512x512   (Play listing icon)
  docs/store/feature-graphic.png   1024x500  (Play feature graphic)

Font: LiberationSans (SIL Open Font License) from the project's TextMesh Pro folder.
Usage:  python tools/make_store_art.py  (needs Pillow)
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = os.path.join(ROOT, "Assets", "TextMesh Pro", "Fonts", "LiberationSans.ttf")

# Klasik theme (Wordys' own palette, not Wordle's).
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
    s = size * SS
    img = background(s, s)
    d = ImageDraw.Draw(img)

    # Two small tiles behind, one big green tile in front: a guess row at a glance.
    small = int(s * 0.30)
    r_small = int(small * 0.18)
    tile(d, (int(s * 0.10), int(s * 0.10), int(s * 0.10) + small, int(s * 0.10) + small), YELLOW, r_small)
    tile(d, (int(s * 0.60), int(s * 0.60), int(s * 0.60) + small, int(s * 0.60) + small), GREY, r_small)

    big = int(s * 0.58)
    x0 = (s - big) // 2
    tile(d, (x0, x0, x0 + big, x0 + big), GREEN, int(big * 0.16))
    letter(d, (s // 2, s // 2 - int(big * 0.02)), "W", int(big * 0.72))
    return img.resize((size, size), Image.LANCZOS)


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
