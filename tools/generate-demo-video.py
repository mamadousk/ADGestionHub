#!/usr/bin/env python3
"""Render the landing page motion-design film (H.264 MP4, no audio).

Every frame is drawn with Pillow from the palette and the real demo screenshots,
then encoded with ffmpeg. Re-run this file to regenerate the film:

    python3 tools/generate-demo-video.py

Output: wwwroot/media/decouverte.mp4 (16:9, ~24 s, < 3 MB, silent).
The film has no text so it needs no translation; the landing page supplies the
bilingual captions around it.
"""
from __future__ import annotations

import math
import shutil
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
DEMO = ROOT / "wwwroot" / "images" / "demo"
OUT = ROOT / "wwwroot" / "media" / "decouverte.mp4"
FONT_DIR = Path("/usr/share/fonts/truetype/dejavu")

W, H = 1280, 720
FPS = 30

INK = (24, 25, 29)
CHARCOAL = (47, 48, 53)
ACCENT = (248, 121, 65)
ACCENT_DARK = (158, 62, 20)
PEACH = (249, 176, 149)
CANVAS = (253, 252, 252)
ALT = (246, 245, 247)
BORDER = (230, 228, 230)
GREEN = (16, 122, 87)
AMBER = (158, 100, 11)


def font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    name = "DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf"
    return ImageFont.truetype(str(FONT_DIR / name), size)


# --------------------------------------------------------------------------- helpers
def ease_out(t: float) -> float:
    t = max(0.0, min(1.0, t))
    return 1 - (1 - t) ** 3


def ease_in_out(t: float) -> float:
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def lerp(a: float, b: float, t: float) -> float:
    return a + (b - a) * t


def lerp_color(c1, c2, t: float):
    return tuple(int(round(lerp(c1[i], c2[i], t))) for i in range(3))


def scene_progress(t: float, start: float, end: float) -> float:
    if t <= start:
        return 0.0
    if t >= end:
        return 1.0
    return (t - start) / (end - start)


def shadow(size, radius: int, blur: int = 26, alpha: int = 46) -> Image.Image:
    """Soft drop shadow layer the size of `size`."""
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    pad = blur * 2
    draw.rounded_rectangle(
        (pad, pad, size[0] - pad, size[1] - pad), radius=radius, fill=(47, 48, 53, alpha)
    )
    return layer.filter(ImageFilter.GaussianBlur(blur))


def paste_rounded(base: Image.Image, card: Image.Image, xy, radius: int, blur: int = 22, alpha: int = 42):
    sh = shadow(card.size, radius, blur, alpha)
    base.alpha_composite(sh, (int(xy[0] - blur * 2), int(xy[1] - blur * 2 + 10)))
    mask = Image.new("L", card.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, card.size[0], card.size[1]), radius=radius, fill=255)
    base.paste(card, (int(xy[0]), int(xy[1])), mask)


def backdrop() -> Image.Image:
    """Off-white canvas with a faint dotted grid and a soft accent wash."""
    img = Image.new("RGB", (W, H), CANVAS)
    draw = ImageDraw.Draw(img)
    for x in range(0, W, 32):
        for y in range(0, H, 32):
            draw.point((x, y), fill=(236, 234, 236))
    wash = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(wash).ellipse((-260, 300, 620, 1080), fill=(249, 176, 149, 34))
    img = Image.alpha_composite(img.convert("RGBA"), wash)
    wash = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(wash).ellipse((840, -320, 1560, 340), fill=(248, 121, 65, 26))
    return Image.alpha_composite(img, wash)


def screenshot(name: str, width: int) -> Image.Image:
    img = Image.open(DEMO / name).convert("RGB")
    ratio = width / img.width
    return img.resize((width, int(round(img.height * ratio))), Image.LANCZOS)


def content_crop(img: Image.Image, left_ratio: float = 0.203) -> Image.Image:
    """Keep the app's content column (the screenshot sidebar is mostly empty)."""
    return img.crop((int(img.width * left_ratio), 0, img.width, img.height))


def screen_card(name: str, width: int, chrome: bool = True, crop: bool = True,
                keep: float = 1.0) -> Image.Image:
    """A screenshot in a rounded window, with a browser chrome bar.

    `keep` limits the visible height of the content (1.0 = the whole page).
    """
    shot = Image.open(DEMO / name).convert("RGB")
    if crop:
        shot = content_crop(shot)
    if keep < 1.0:
        shot = shot.crop((0, 0, shot.width, int(shot.height * keep)))
    ratio = width / shot.width
    shot = shot.resize((width, int(round(shot.height * ratio))), Image.LANCZOS)
    bar = 34 if chrome else 0
    card = Image.new("RGB", (shot.width, shot.height + bar), (255, 255, 255))
    if chrome:
        ImageDraw.Draw(card).rectangle((0, 0, shot.width, bar), fill="#F6F5F7")
        d = ImageDraw.Draw(card)
        d.line((0, bar, shot.width, bar), fill="#E6E4E6")
        for i, color in enumerate(((255, 95, 86), (255, 189, 46), (39, 201, 63))):
            d.ellipse((14 + i * 18, 12, 24 + i * 18, 22), fill=color)
        d.rounded_rectangle((86, 8, shot.width - 90, bar - 8), radius=9, fill="#FFFFFF", outline="#E6E4E6")
        d.text((100, 13), "adgestionhub.app", font=font(11, False), fill=(120, 118, 122))
    card.paste(shot, (0, bar))
    return card


def phone_card(name: str, width: int) -> Image.Image:
    shot = screenshot(name, width)
    bezel = 9
    outer = Image.new("RGB", (shot.width + bezel * 2, shot.height + bezel * 2), INK)
    mask = Image.new("L", shot.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, shot.width, shot.height), radius=26, fill=255)
    outer.paste(shot, (bezel, bezel), mask)
    return outer


def badge(draw: ImageDraw.ImageDraw, xy, text: str, fg=ACCENT_DARK, bg=(253, 242, 236), border=PEACH):
    f = font(19)
    box = draw.textbbox((0, 0), text, font=f)
    w = box[2] - box[0] + 34
    h = 38
    x, y = xy
    draw.rounded_rectangle((x, y, x + w, y + h), radius=19, fill=bg, outline=border)
    draw.text((x + 17, y + h / 2 - (box[3] - box[1]) / 2 - 2), text, font=f, fill=fg)
    return w


def metric(g: Image.Image, xy, label: str, value: str, unit: str, pop: float):
    """KPI card that scales and settles in."""
    x, y = xy
    card = Image.new("RGB", (250, 108), (255, 255, 255))
    d = ImageDraw.Draw(card)
    d.rounded_rectangle((0, 0, 249, 107), radius=16, fill=(255, 255, 255), outline=BORDER)
    d.ellipse((18, 20, 30, 32), fill=ACCENT)
    d.text((40, 17), label, font=font(15, False), fill=(88, 90, 99))
    d.text((18, 46), value, font=font(31), fill=INK)
    d.text((18 + d.textlength(value, font=font(31)) + 6, 60), unit, font=font(14), fill=ACCENT_DARK)
    d.text((18, 84), "Données de démonstration", font=font(11, False), fill=(177, 177, 177))
    scale = 0.86 + 0.14 * ease_out(pop)
    if pop <= 0:
        return
    if scale < 0.999:
        card = card.resize((int(250 * scale), int(108 * scale)), Image.LANCZOS)
    g.alpha_composite(card.convert("RGBA"), (int(x + (250 - card.width) / 2), int(y + (108 - card.height) / 2)))


def crossfade(g: Image.Image, card: Image.Image, xy, opacity: float, radius: int):
    if opacity <= 0:
        return
    mask = Image.new("L", card.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, card.size[0], card.size[1]), radius=radius, fill=int(255 * min(1, opacity)))
    g.paste(card, (int(xy[0]), int(xy[1])), mask)


# --------------------------------------------------------------------------- scenes
# The film carries no written words: every screen already contains its own labels,
# and keeping the overlay text out means one video serves both French and English.

def token(g: Image.Image, xy, size: float, opacity: float = 1.0):
    """The brand mark used as a quiet watermark."""
    if opacity <= 0 or size < 8:
        return
    mark = Image.open(ROOT / "wwwroot" / "images" / "brand" / "mark.png").convert("RGBA")
    mark = mark.resize((int(size), int(size)), Image.LANCZOS)
    if opacity < 1:
        alpha = mark.getchannel("A").point(lambda v: int(v * opacity))
        mark.putalpha(alpha)
    g.alpha_composite(mark, (int(xy[0]), int(xy[1])))


def shadowed_screen(g: Image.Image, name: str, width: int, xy, opacity: float, drift: float = 0.0):
    card = screen_card(name, width)
    if opacity <= 0:
        return
    x, y = int(xy[0]), int(xy[1] + drift)
    sh = shadow(card.size, 16, 30, 44)
    if opacity < 1:
        sh.putalpha(sh.getchannel("A").point(lambda v: int(v * opacity)))
    g.alpha_composite(sh, (x - 60, y - 50))
    crossfade(g, card, (x, y), opacity, 16)


def scene_open(t: float) -> Image.Image:
    """0.0–5.4s: the dashboard wakes up, then the three numbers land below it."""
    g = backdrop()
    token(g, (56, 40), 40, 0.9)

    p_in = ease_out(scene_progress(t, 0.0, 1.0))
    zoom = ease_out(scene_progress(t, 0.0, 1.6))
    card = screen_card("tableau-de-bord.webp", 900, keep=0.58)
    drift = -10 * math.sin(t * 0.9) * p_in
    # Slow push-in: the window grows and settles upward.
    scale = 0.94 + 0.06 * zoom
    if scale < 0.999:
        card = card.resize((int(card.width * scale), int(card.height * scale)), Image.LANCZOS)
    # Keep the window above the KPI strip so the numbers never cover the interface.
    x = (W - card.width) / 2
    y = lerp(96, 74, p_in) + drift
    sh = shadow(card.size, 18, 34, 40)
    sh.putalpha(sh.getchannel("A").point(lambda v: int(v * p_in)))
    g.alpha_composite(sh, (int(x) - 68, int(y) - 58))
    crossfade(g, card, (x, y), p_in, 18)

    kpis = (
        ("244 000", "CDF", "Ventes"),
        ("214 000", "CDF", "Encaissé"),
        ("30 000", "CDF", "À recevoir"),
    )
    for i, (value, unit, label) in enumerate(kpis):
        pop = ease_out(scene_progress(t, 1.25 + i * 0.3, 1.75 + i * 0.3))
        if pop <= 0:
            continue
        card_w, card_h = 252, 104
        k = Image.new("RGB", (card_w, card_h), (255, 255, 255))
        d = ImageDraw.Draw(k)
        d.rounded_rectangle((0, 0, card_w - 1, card_h - 1), radius=16, fill=(255, 255, 255), outline=BORDER)
        d.ellipse((18, 18, 30, 30), fill=ACCENT)
        d.text((38, 14), label, font=font(17, False), fill=(88, 90, 99))
        f = font(32)
        d.text((18, 40), value, font=f, fill=INK)
        d.text((20 + d.textlength(value, font=f), 54), unit, font=font(15), fill=ACCENT_DARK)
        scale = 0.9 + 0.1 * pop
        if scale < 0.999:
            k = k.resize((int(card_w * scale), int(card_h * scale)), Image.LANCZOS)
        g.alpha_composite(k.convert("RGBA"),
                          (int(120 + i * 280 + (card_w - k.width) / 2), int(598 + (card_h - k.height) / 2)))

    # A pointer sweeps over the chart, then rests.
    cur = ease_in_out(scene_progress(t, 2.9, 4.5))
    if 0 < cur < 1:
        cx, cy = lerp(520, 1010, cur), lerp(380, 348, math.sin(cur * math.pi))
        d = ImageDraw.Draw(g)
        d.ellipse((cx - 12, cy - 12, cx + 12, cy + 12), fill=(255, 255, 255, 242), outline=CHARCOAL, width=2)
        d.ellipse((cx - 3.5, cy - 3.5, cx + 3.5, cy + 3.5), fill=CHARCOAL)
    return g.convert("RGB")


def kpi_chip(g: Image.Image, xy, label: str, value: str, unit: str, accent=ACCENT_DARK,
             fill=(253, 242, 236), border=PEACH, opacity: float = 1.0):
    chip = Image.new("RGB", (250, 94), (255, 255, 255))
    d = ImageDraw.Draw(chip)
    d.rounded_rectangle((0, 0, 249, 93), radius=16, fill=fill, outline=border)
    d.text((18, 14), label, font=font(16, False), fill=(88, 90, 99))
    f = font(30)
    d.text((18, 38), value, font=f, fill=accent)
    d.text((20 + d.textlength(value, font=f), 51), unit, font=font(15), fill=(88, 90, 99))
    crossfade(g, chip, (xy[0] + (1 - opacity) * 36, xy[1]), opacity, 16)


def scene_sale(t: float) -> Image.Image:
    """5.4–10.2s: a sale is recorded, the receipt shows what is paid and what remains."""
    g = backdrop()
    token(g, (72, 62), 44, 0.85)
    p = ease_out(scene_progress(t, 0.0, 0.9))
    shadowed_screen(g, "vente.webp", 820, (110, 168 + (1 - p) * 56), p, -5 * math.sin(t))
    # The document zooms on the totals, then the two amounts settle beside it.
    zoom = ease_out(scene_progress(t, 1.2, 2.0))
    chip_in = ease_out(scene_progress(t, 1.8, 2.4))
    if chip_in > 0:
        kpi_chip(g, (938, 214), "Déjà réglé", "18 000", "CDF", ACCENT_DARK, (253, 242, 236), PEACH, chip_in)
    chip2 = ease_out(scene_progress(t, 2.35, 2.95))
    if chip2 > 0:
        kpi_chip(g, (938, 330), "Reste à régler", "30 000", "CDF", GREEN, (240, 247, 243), (187, 217, 203), chip2)
    # A check mark confirms the recorded payment.
    check = ease_out(scene_progress(t, 3.1, 3.7))
    if check > 0:
        d = ImageDraw.Draw(g)
        cx, cy, r = 1063, 470, 26 * (0.7 + 0.3 * check)
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(240, 247, 243), outline=(187, 217, 203), width=2)
        w = 3 + int(2 * check)
        d.line((cx - 10, cy, cx - 3, cy + 8), fill=GREEN, width=w)
        d.line((cx - 3, cy + 8, cx + 11, cy - 8), fill=GREEN, width=w)
    return g.convert("RGB")


def scene_stock(t: float) -> Image.Image:
    """10.2–14.6s: stock updates by itself."""
    g = backdrop()
    token(g, (72, 62), 44, 0.85)
    p = ease_out(scene_progress(t, 0.0, 0.9))
    shadowed_screen(g, "stock.webp", 820, (110, 168 + (1 - p) * 56), p, 5 * math.sin(t))
    # The page already states 10 units left: the card shows the same figure while the
    # gauge drains 12 → 10, which is what the sale of two cans did.
    left = lerp(12, 10, ease_in_out(scene_progress(t, 1.4, 2.3)))
    op = ease_out(scene_progress(t, 1.1, 1.7))
    if op > 0:
        card = Image.new("RGB", (250, 152), (255, 255, 255))
        d = ImageDraw.Draw(card)
        d.rounded_rectangle((0, 0, 249, 151), radius=18, fill=(255, 255, 255), outline=BORDER)
        d.ellipse((18, 20, 30, 32), fill=ACCENT)
        d.text((38, 16), "Bidon de peinture", font=font(15, False), fill=(88, 90, 99))
        f = font(56)
        d.text((20, 42), "10", font=f, fill=ACCENT_DARK)
        d.text((24 + d.textlength("10", font=f), 70), "en stock", font=font(15, False), fill=(88, 90, 99))
        d.rounded_rectangle((20, 122, 230, 129), radius=4, fill=ALT)
        d.rounded_rectangle((20, 122, 20 + int(210 * (left / 12)), 129), radius=4, fill=ACCENT)
        crossfade(g, card, (938 + (1 - op) * 36, 240), op, 18)
    # A quiet pulse marks the stock movement once the gauge settles.
    pulse = scene_progress(t, 2.4, 3.3)
    if op > 0 and 0 < pulse < 1:
        dd = ImageDraw.Draw(g)
        grow = int(14 * pulse)
        dd.rounded_rectangle((936 - grow, 238 - grow, 1190 + grow, 394 + grow), radius=20 + grow,
                             outline=lerp_color(PEACH, CANVAS, pulse), width=3)
    return g.convert("RGB")


def scene_collect(t: float) -> Image.Image:
    """14.6–18.8s: who owes what, without a notebook."""
    g = backdrop()
    token(g, (72, 62), 44, 0.85)
    p = ease_out(scene_progress(t, 0.0, 0.9))
    shadowed_screen(g, "creances.webp", 820, (110, 168 + (1 - p) * 56), p, -4 * math.sin(t))
    rows = (("Créances clients", "30 000", "CDF", AMBER), ("Encaissé", "214 000", "CDF", GREEN),
            ("Dépenses", "35 000", "CDF", CHARCOAL))
    for i, (label, value, unit, color) in enumerate(rows):
        row_op = ease_out(scene_progress(t, 1.1 + i * 0.28, 1.6 + i * 0.28))
        if row_op <= 0:
            continue
        row = Image.new("RGB", (250, 68), (255, 255, 255))
        d = ImageDraw.Draw(row)
        d.rounded_rectangle((0, 0, 249, 67), radius=14, fill=(255, 255, 255), outline=BORDER)
        d.rounded_rectangle((0, 0, 5, 67), radius=3, fill=color)
        d.text((18, 12), label, font=font(15, False), fill=(88, 90, 99))
        f = font(23)
        d.text((18, 34), value, font=f, fill=INK)
        d.text((20 + d.textlength(value, font=f), 40), unit, font=font(13), fill=(88, 90, 99))
        crossfade(g, row, (938 + (1 - row_op) * 36, 236 + i * 84), row_op, 14)
    return g.convert("RGB")


def scene_phone(t: float) -> Image.Image:
    """18.8–22.6s: the same business, in the pocket."""
    g = backdrop()
    token(g, (72, 62), 44, 0.85)
    p = ease_out(scene_progress(t, 0.0, 1.1))
    desk = ease_out(scene_progress(t, 0.3, 1.2))
    shadowed_screen(g, "tableau-de-bord.webp", 700, (108, 330), desk * 0.97, 0)
    phone = phone_card("tableau-de-bord-mobile.webp", 286)
    if p > 0:
        px, py = 868, lerp(740, 104, p) - 6 * math.sin(t * 1.1) * p
        sh = shadow(phone.size, 30, 28, 58)
        sh.putalpha(sh.getchannel("A").point(lambda v: int(v * p)))
        g.alpha_composite(sh, (int(px) - 56, int(py) - 46))
        crossfade(g, phone, (px, py), p, 30)
    return g.convert("RGB")


def scene_close(t: float) -> Image.Image:
    """22.6–26.0s: end card — the two screens settle behind a translucent veil, brand signs off."""
    g = backdrop()
    settle = ease_in_out(scene_progress(t, 0.0, 1.2))
    desk = screen_card("tableau-de-bord.webp", 640)
    dx = int(lerp(120, 40, settle))
    dy = int(lerp(330, 250, settle))
    crossfade(g, desk, (dx, dy), 0.5, 16)

    phone = phone_card("tableau-de-bord-mobile.webp", 250)
    px = int(lerp(770, 700, settle))
    py = int(lerp(270, 150, settle))
    crossfade(g, phone, (px, py), 0.55, 26)

    # A near-opaque veil keeps the screens as texture and gives the logo its own space.
    fade = ease_in_out(scene_progress(t, 0.5, 1.5))
    veil = Image.new("RGBA", (W, H), (253, 252, 252, int(250 * fade)))
    g = Image.alpha_composite(g, veil)

    logo_p = ease_out(scene_progress(t, 1.0, 1.8))
    if logo_p > 0:
        logo = Image.open(ROOT / "wwwroot" / "images" / "brand" / "logo.webp").convert("RGBA")
        width = int(500 * (0.95 + 0.05 * logo_p))
        logo = logo.resize((width, int(round(logo.height * width / logo.width))), Image.LANCZOS)
        logo.putalpha(logo.getchannel("A").point(lambda v: int(v * logo_p)))
        lx, ly = (W - logo.width) / 2, 300 - logo.height / 2
        g.alpha_composite(logo, (int(lx), int(ly)))

        # A single accent rule under the mark, growing from the centre.
        rule = ease_in_out(scene_progress(t, 1.4, 2.1))
        if rule > 0:
            half = 90 * rule
            d = ImageDraw.Draw(g)
            d.rounded_rectangle((W / 2 - half, ly + logo.height + 28, W / 2 + half, ly + logo.height + 32),
                                radius=2, fill=ACCENT)
    return g.convert("RGB")


SCENES = (
    (scene_open, 0.0, 5.4),
    (scene_sale, 5.4, 10.2),
    (scene_stock, 10.2, 14.6),
    (scene_collect, 14.6, 18.8),
    (scene_phone, 18.8, 22.6),
    (scene_close, 22.6, 26.0),
)


def render(t: float) -> Image.Image:
    for builder, start, end in SCENES:
        if start <= t < end:
            local = t - start
            frame = builder(local)
            # Soft 0.35 s crossfade at every scene change.
            fade = 0.35
            if local < fade and builder is not SCENES[0][0]:
                previous = None
                for i, (b, s, e) in enumerate(SCENES):
                    if b is builder:
                        previous = SCENES[i - 1][0]
                if previous:
                    blend = ease_in_out(local / fade)
                    before = previous((SCENES[0][2] if previous is SCENES[0][0] else 0) + 0.0)
                    return Image.blend(before, frame, blend)
            return frame
    return SCENES[-1][0](SCENES[-1][2] - SCENES[-1][1])


def main() -> None:
    OUT.parent.mkdir(parents=True, exist_ok=True)
    total = int(SCENES[-1][2] * FPS)
    with tempfile.TemporaryDirectory() as tmp:
        for i in range(total):
            render(i / FPS).save(Path(tmp) / f"f{i:05d}.png")
        ffmpeg = shutil.which("ffmpeg")
        if ffmpeg is None:
            import imageio_ffmpeg

            ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
        subprocess.run(
            [
                ffmpeg, "-y", "-loglevel", "error",
                "-framerate", str(FPS), "-i", str(Path(tmp) / "f%05d.png"),
                "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p",
                "-crf", "30", "-preset", "slow", "-g", "60", "-movflags", "+faststart",
                "-an", str(OUT),
            ],
            check=True,
        )
    size = OUT.stat().st_size
    print(f"{OUT.relative_to(ROOT)} : {size / 1024:.0f} Ko, {SCENES[-1][2]:.0f} s")


if __name__ == "__main__":
    main()
