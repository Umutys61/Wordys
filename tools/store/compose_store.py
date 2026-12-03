"""Compose Play store visuals from AI background art + real game screenshots.

Real screenshots are pasted pixel-for-pixel (only scaled); captions and the logo are drawn here,
so Turkish letters stay correct. Usage:
  python tools/store/compose_store.py
Outputs go to Builds/StoreDraft/ (not in git) for review.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
FONTS = ROOT / "Assets/Resources/Fonts"
AI = ROOT / "docs/store/ai"
SHOTS = ROOT / "Builds/StoreShots"
OUT = ROOT / "Builds/StoreDraft"

GREEN, AMBER, GREY = (21, 110, 74), (150, 98, 20), (52, 53, 60)
EDGE = {GREEN: (46, 204, 140), AMBER: (245, 176, 60), GREY: (90, 92, 100)}


def font(name, size):
    return ImageFont.truetype(str(FONTS / name), size)


def rounded_mask(size, radius):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius, fill=255)
    return m


def cover(img, size):
    """Scale to cover size, centre crop."""
    s = max(size[0] / img.width, size[1] / img.height)
    img = img.resize((round(img.width * s), round(img.height * s)), Image.LANCZOS)
    x, y = (img.width - size[0]) // 2, (img.height - size[1]) // 2
    return img.crop((x, y, x + size[0], y + size[1]))


def centered(draw, y, text, f, fill, width, margin=60):
    while draw.textlength(text, font=f) > width - 2 * margin and f.size > 30:
        f = ImageFont.truetype(f.path, f.size - 2)
    w = draw.textlength(text, font=f)
    draw.text(((width - w) / 2, y), text, font=f, fill=fill)


def screen(shot_name, title, subtitle, out_name, bg_name="bg-screens-1.png"):
    W, H = 1080, 1920
    canvas = cover(Image.open(AI / bg_name).convert("RGB"), (W, H)).convert("RGBA")
    d = ImageDraw.Draw(canvas)
    centered(d, 70, title, font("Baloo2-ExtraBold.ttf", 92), (255, 255, 255), W)
    centered(d, 190, subtitle, font("Baloo2-Medium.ttf", 50), (205, 214, 210), W)

    # Phone: real screenshot inside a dark bezel.
    shot = Image.open(SHOTS / shot_name).convert("RGB")
    sh = 1500
    sw = round(shot.width * sh / shot.height)
    shot = shot.resize((sw, sh), Image.LANCZOS)
    bez = 18
    pw, ph = sw + bez * 2, sh + bez * 2
    px, py = (W - pw) // 2, 330

    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((px + 10, py + 30, px + pw + 10, py + ph + 30), 80, fill=(0, 0, 0, 170))
    canvas = Image.alpha_composite(canvas, shadow.filter(ImageFilter.GaussianBlur(30)))

    body = Image.new("RGBA", (pw, ph), (24, 24, 28, 255))
    ImageDraw.Draw(body).rounded_rectangle((0, 0, pw - 1, ph - 1), 78, outline=(70, 72, 80, 255), width=3)
    body.paste(shot, (bez, bez), rounded_mask((sw, sh), 62))
    canvas.paste(body, (px, py), rounded_mask((pw, ph), 78))

    OUT.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(OUT / out_name)


def tile(size, color, letter, f):
    t = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(t)
    r = size // 5
    d.rounded_rectangle((0, 0, size - 1, size - 1), r, fill=color + (255,), outline=EDGE[color] + (255,), width=max(3, size // 28))
    bbox = d.textbbox((0, 0), letter, font=f, anchor="mm")
    d.text((size / 2, size / 2 + (bbox[1] + bbox[3]) / -2 + 0), letter, font=f, fill=(240, 244, 242, 255), anchor="mm")
    return t


def feature(tagline, out_name, art="feature-art-1.png"):
    W, H = 1024, 500
    canvas = cover(Image.open(AI / art).convert("RGB"), (W, H)).convert("RGBA")
    word, colors = "WORDYS", [GREEN, AMBER, GREEN, GREY, GREEN, AMBER]
    size, gap = 74, 10
    f = font("Baloo2-ExtraBold.ttf", 56)
    x0, y0 = 60, 170
    for i, (ch, c) in enumerate(zip(word, colors)):
        canvas.alpha_composite(tile(size, c, ch, f), (x0 + i * (size + gap), y0))
    d = ImageDraw.Draw(canvas)
    d.text((x0 + 2, y0 + size + 22), tagline, font=font("Baloo2-ExtraBold.ttf", 46), fill=(235, 240, 238))
    OUT.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(OUT / out_name)


# (shot number in Builds/StoreShots, TR title, TR subtitle, EN title, EN subtitle) — store order.
# Play takes at most 8 phone screenshots; "5_weekly" (weekly quests) is shot but left out for Word Chain.
CAPTIONS = [
    ("1_game", "Gizli kelimeyi bul", "6 tahmin, renkli ipuçları, bol kelime keyfi",
     "Find the Hidden Word", "Six guesses, colorful clues, endless word fun"),
    ("9_chain", "Kelime Zinciri'nde yarış", "Son harften devam et, bilgisayarı yen",
     "Play Word Chain", "Continue from the last letter and beat the computer"),
    ("2_daily", "Her gün yeni kelime", "Serini sürdür, sonucunu arkadaşlarınla paylaş",
     "A New Word Daily", "Keep your streak and share your results"),
    ("3_journey", "Kelime yolculuğuna çık", "Seviyeleri geç, bölüm sandıklarını aç",
     "Your Word Journey", "Complete levels and unlock chapter chests"),
    ("4_meaning", "Her kelime bir keşif", "Anlamları öğren, kendi sözlüğünü oluştur",
     "Discover New Words", "Learn meanings and build your own dictionary"),
    ("6_themes", "Tarzını sen seç", "12 farklı temayla oyununu kişiselleştir",
     "Play Your Way", "Make the game yours with 12 themes"),
    ("7_free_play", "Zorluğunu sen seç", "Açtığın uzunluklarda sınırsız oyun",
     "Choose Your Challenge", "Unlimited games in every length you unlock"),
    ("8_hints", "Takıldığında ipucu al", "Harf göster, harf ele, tahminini güçlendir",
     "A Little Help", "Reveal or eliminate letters to keep going"),
]


def shot_file(lang, key):
    return next(p.name for p in SHOTS.glob(f"*_{lang}_{key}.png"))


if __name__ == "__main__":
    for i, (key, tr_t, tr_s, en_t, en_s) in enumerate(CAPTIONS, 1):
        screen(shot_file("tr", key), tr_t, tr_s, f"tr_{i:02d}.png")
        screen(shot_file("en", key), en_t, en_s, f"en_{i:02d}.png")
    feature("Kelime Bulmaca", "feature_tr.png")
    feature("Word Puzzle", "feature_en.png")
    print("ok:", sorted(p.name for p in OUT.iterdir()))
