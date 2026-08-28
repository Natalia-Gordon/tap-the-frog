"""Cartoon lake card background — mountains, deep water, 3D lily pads (924x752 = card preview)."""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_frog_landscape.png"

# Exact 2x of in-card preview window (462 x 376)
W, H = 924, 752
WATER_TOP = int(H * 0.545)


def lerp(a, b, t):
    return a + (b - a) * max(0.0, min(1.0, t))


def lerp3(c1, c2, t):
    return tuple(int(lerp(c1[i], c2[i], t)) for i in range(3))


def mountain_height(x, base, s1, s2, s3, ph=0.0):
    return (
        base
        - abs(math.sin(x * 0.007 + ph) ** 1.35) * s1
        - abs(math.sin(x * 0.017 + ph * 1.3) ** 1.2) * s2
        - abs(math.cos(x * 0.031 + ph * 0.8) ** 1.1) * s3
    )


def draw_sky(px):
    for y in range(WATER_TOP):
        t = y / max(1, WATER_TOP - 1)
        c = lerp3((186, 228, 252), (132, 198, 240), t ** 0.85)
        for x in range(W):
            px[x, y] = c


def draw_mountains(img):
    layers = [
        # (base_y_frac, s1, s2, s3, phase, fill, highlight)
        (0.30, 52, 28, 14, 0.0, (168, 142, 118), (198, 176, 148)),
        (0.36, 68, 38, 18, 1.2, (212, 168, 72), (242, 204, 98)),
        (0.44, 82, 44, 22, 2.4, (228, 148, 48), (252, 188, 72)),
        (0.50, 58, 32, 16, 3.6, (196, 118, 38), (224, 152, 58)),
    ]
    draw = ImageDraw.Draw(img)
    for base_f, s1, s2, s3, ph, fill, hi in layers:
        base = int(H * base_f)
        pts = []
        for x in range(-10, W + 10, 4):
            y = int(mountain_height(x, base, s1, s2, s3, ph))
            pts.append((x, y))
        pts += [(W + 20, WATER_TOP + 8), (-20, WATER_TOP + 8)]
        draw.polygon(pts, fill=fill)
        crest = []
        for x in range(-10, W + 10, 5):
            y = int(mountain_height(x, base, s1, s2, s3, ph)) - 6
            crest.append((x, y))
        if len(crest) > 2:
            draw.line(crest, fill=hi, width=max(6, int(W / 140)))


def draw_shore(img):
    draw = ImageDraw.Draw(img)
    y0 = WATER_TOP - 6
    for i in range(10):
        c = lerp3((148, 98, 48), (188, 128, 62), i / 9)
        draw.rectangle((0, y0 + i, W, y0 + i + 2), fill=c)


def draw_water(img):
    px = img.load()
    shallow = (58, 168, 228)
    mid = (28, 118, 198)
    deep = (8, 58, 128)

    for y in range(WATER_TOP, H):
        t = (y - WATER_TOP) / max(1, H - WATER_TOP - 1)
        base = lerp3(shallow, mid, t ** 0.55)
        base = lerp3(base, deep, t ** 1.8)

        for x in range(W):
            # Depth variation + gentle ripples
            dx = math.sin(x * 0.045 + y * 0.022) * 6 + math.sin(x * 0.018 - y * 0.011) * 4
            depth = t + dx * 0.004
            c = lerp3(shallow, deep, max(0, min(1, depth)))

            # Caustic shimmer near surface
            if t < 0.35:
                shimmer = math.sin(x * 0.09 + y * 0.06) * math.cos(x * 0.04 - y * 0.03)
                if shimmer > 0.55:
                    c = lerp3(c, (120, 210, 245), (shimmer - 0.55) * 0.9)

            px[x, y] = tuple(int(v) for v in c)

    # Mountain reflection band
    for y in range(WATER_TOP, WATER_TOP + int(H * 0.11)):
        t = (y - WATER_TOP) / max(1, int(H * 0.11))
        alpha = (1 - t) * 0.28
        for x in range(W):
            r, g, b = px[x, y]
            ref = lerp3((212, 168, 72), (28, 118, 198), t)
            px[x, y] = lerp3((r, g, b), ref, alpha)


def water_color_at(px, x, y):
    x = max(0, min(W - 1, int(x)))
    y = max(WATER_TOP, min(H - 1, int(y)))
    return px[x, y]


def draw_lily_pad_3d(img, cx, cy, rx, ry, notch_side=1, tilt=0.12):
    """Flat pad with rim, radial shading, notch, shadow — reads 3D on water."""
    # Drop shadow on water
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sd.ellipse((cx - rx + 10, cy - ry + 16, cx + rx + 10, cy + ry + 16), fill=(0, 40, 80, 100))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=7))
    base = img.convert("RGBA")
    base = Image.alpha_composite(base, sh)

    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = layer.load()

    rim = (34, 88, 22)
    dark = (42, 102, 26)
    mid = (62, 138, 34)
    light = (118, 198, 58)
    gloss = (170, 232, 96)

    rx_i, ry_i = int(rx), int(ry)
    for y in range(cy - ry_i - 2, cy + ry_i + 3):
        for x in range(cx - rx_i - 2, cx + rx_i + 3):
            if x < 0 or y < 0 or x >= W or y >= H:
                continue
            nx = (x - cx) / rx
            ny = (y - cy) / (ry * (1 - tilt * nx))
            d = nx * nx + ny * ny
            if d > 1.05:
                continue

            angle = math.atan2(ny, nx)
            if notch_side > 0 and nx > 0.05 and abs(angle) < 0.62:
                continue
            if notch_side < 0 and nx < -0.05 and abs(angle) > 2.5:
                continue

            t = math.sqrt(max(0, d))
            shade = max(0, min(1, (1 - t * 0.85) - max(0, -nx * 0.32 + ny * 0.12) * 0.28))

            if t > 0.88:
                r, g, b = rim
            elif shade > 0.72:
                r, g, b = lerp3(mid, light, (shade - 0.72) / 0.28)
            elif shade > 0.35:
                r, g, b = lerp3(dark, mid, (shade - 0.35) / 0.37)
            else:
                r, g, b = lerp3(rim, dark, shade / 0.35)

            hx, hy = -0.35, -0.42
            hd = (nx - hx) ** 2 + (ny - hy) ** 2
            if hd < 0.08:
                r, g, b = lerp3((r, g, b), gloss, (0.08 - hd) / 0.08 * 0.75)
            if 0.78 < t <= 1.0:
                r, g, b = lerp3((r, g, b), rim, (t - 0.78) / 0.22)

            alpha = 255 if t <= 0.98 else int(255 * (1.05 - t) / 0.07)
            px[x, y] = (r, g, b, max(0, alpha))

    # Ripples
    ripple = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ripple)
    for i, a in enumerate((75, 48, 28)):
        rd.ellipse(
            (cx - rx - 6 - i * 5, cy - ry - 3 - i * 3, cx + rx + 6 + i * 5, cy + ry + 3 + i * 3),
            outline=(170, 225, 252, a),
            width=2,
        )

    composed = Image.alpha_composite(base, layer)
    composed = Image.alpha_composite(composed, ripple)
    img.paste(composed.convert("RGB"))


def round_corners(img, radius):
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle((0, 0, W - 1, H - 1), radius=radius, fill=255)
    bg = Image.new("RGB", (W, H), (24, 72, 120))
    img.putalpha(mask)
    bg.paste(img, (0, 0), mask)
    return bg.convert("RGB")


def main():
    img = Image.new("RGB", (W, H), (160, 210, 245))
    px = img.load()
    draw_sky(px)
    draw_mountains(img)
    draw_shore(img)
    draw_water(img)

    # Side pads + hero pad (frog sits on center pad)
    draw_lily_pad_3d(img, int(W * 0.19), int(H * 0.84), 58, 20, notch_side=1, tilt=0.1)
    draw_lily_pad_3d(img, int(W * 0.81), int(H * 0.86), 52, 18, notch_side=-1, tilt=0.08)
    draw_lily_pad_3d(img, int(W * 0.53), int(H * 0.805), 98, 32, notch_side=1, tilt=0.14)

    img = round_corners(img, radius=28)

    OUT.parent.mkdir(parents=True, exist_ok=True)
    img.save(OUT, optimize=True)
    print(f"Saved {OUT} ({W}x{H})")


if __name__ == "__main__":
    main()
