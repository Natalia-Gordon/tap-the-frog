"""Build a clean kids glossy star icon with smooth rounded tips (no circle)."""
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import math
import os

out_dir = r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\_Project\Resources\Art"
stream_dir = r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\StreamingAssets"
os.makedirs(out_dir, exist_ok=True)
os.makedirs(stream_dir, exist_ok=True)

SRC, OUT = 512, 256


def rounded_star(cx, cy, outer, inner, n=5):
    """Symmetric star with circular tip caps and rounded valleys."""
    tip_r = outer * 0.12
    dense = []
    for i in range(n * 2):
        ang = -math.pi / 2 + i * math.pi / n
        is_tip = i % 2 == 0
        if is_tip:
            # circle cap centered slightly inward from tip
            tip_x = cx + math.cos(ang) * (outer - tip_r * 0.55)
            tip_y = cy + math.sin(ang) * (outer - tip_r * 0.55)
            # sweep outward-facing half-circle
            a0 = ang - math.pi / 2
            a1 = ang + math.pi / 2
            for s in range(0, 17):
                a = a0 + (a1 - a0) * (s / 16)
                dense.append((tip_x + math.cos(a) * tip_r, tip_y + math.sin(a) * tip_r))
        else:
            # rounded valley
            vx = cx + math.cos(ang) * inner
            vy = cy + math.sin(ang) * inner
            vr = outer * 0.045
            a0 = ang + math.pi / 2
            a1 = ang - math.pi / 2
            for s in range(0, 9):
                a = a0 + (a1 - a0) * (s / 8)
                dense.append((vx + math.cos(a) * vr, vy + math.sin(a) * vr))
    return dense


def make_star(filled=True):
    img = Image.new("RGBA", (SRC, SRC), (0, 0, 0, 0))
    cx = cy = SRC / 2
    pts = rounded_star(cx, cy, 205, 88)

    mask = Image.new("L", (SRC, SRC), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)

    outline_m = mask.filter(ImageFilter.MaxFilter(17))
    bevel_m = mask.filter(ImageFilter.MaxFilter(9))

    outline_c = (55, 32, 10, 255) if filled else (35, 50, 18, 220)
    bevel_c = (255, 168, 12, 255) if filled else (58, 80, 28, 210)
    face_top = (255, 232, 45, 255) if filled else (78, 105, 38, 200)
    face_bot = (255, 198, 10, 255) if filled else (62, 88, 30, 200)

    sh = Image.new("RGBA", (SRC, SRC), (0, 0, 0, 0))
    sp, mp = sh.load(), outline_m.load()
    for y in range(SRC):
        for x in range(SRC):
            if mp[x, y] > 0:
                sp[x, y] = (0, 0, 0, 55)
    sh = sh.filter(ImageFilter.GaussianBlur(5))
    shifted = Image.new("RGBA", (SRC, SRC), (0, 0, 0, 0))
    shifted.paste(sh, (0, 8), sh)
    img = Image.alpha_composite(img, shifted)

    def layer(m, color):
        lay = Image.new("RGBA", (SRC, SRC), color)
        lay.putalpha(m)
        return lay

    img = Image.alpha_composite(img, layer(outline_m, outline_c))
    img = Image.alpha_composite(img, layer(bevel_m, bevel_c))

    grad = Image.new("RGBA", (SRC, SRC), (0, 0, 0, 0))
    gp = grad.load()
    for y in range(SRC):
        t = y / (SRC - 1)
        r = int(face_top[0] * (1 - t) + face_bot[0] * t)
        g = int(face_top[1] * (1 - t) + face_bot[1] * t)
        b = int(face_top[2] * (1 - t) + face_bot[2] * t)
        for x in range(SRC):
            gp[x, y] = (r, g, b, 255)
    grad.putalpha(mask)
    img = Image.alpha_composite(img, grad)

    if filled:
        gloss = Image.new("RGBA", (SRC, SRC), (0, 0, 0, 0))
        gd = ImageDraw.Draw(gloss)
        gd.ellipse((cx - 34, 60, cx + 16, 125), fill=(255, 255, 240, 200))
        gd.ellipse((115, 155, 175, 210), fill=(255, 255, 245, 130))
        gloss = gloss.filter(ImageFilter.GaussianBlur(3))
        ch = list(gloss.split())
        ch[3] = ImageChops.multiply(ch[3], mask)
        gloss = Image.merge("RGBA", ch)
        img = Image.alpha_composite(img, gloss)

    return img.resize((OUT, OUT), Image.Resampling.LANCZOS)


star = make_star(True)
empty = make_star(False)
star.save(os.path.join(out_dir, "star.png"))
star.save(os.path.join(stream_dir, "star.png"))
empty.save(os.path.join(out_dir, "star_empty.png"))
empty.save(os.path.join(stream_dir, "star_empty.png"))

bg = Image.new("RGBA", (OUT, OUT), (255, 0, 255, 255))
bg.alpha_composite(star)
bg.convert("RGB").save(r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Builds\preview_star.png")
print("rounded-tip star saved")
