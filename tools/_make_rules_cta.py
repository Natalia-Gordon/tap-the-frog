"""Flatten rules-popup bottom + bake a clean professional green Start CTA."""
from __future__ import annotations

import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
POP_OUTS = [
    ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_popup.png",
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_popup.png",
]
CTA_OUTS = [
    ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_cta.png",
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_cta.png",
]


def is_cream(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and r >= 200 and g >= 175 and 130 <= b <= 230 and (r - b) >= 12


def is_greenish(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and g > 85 and g > r + 5 and g > b + 5


def flatten_popup_bottom(im: Image.Image) -> Image.Image:
    """Remove leftover CTA/leaf junk; continuous cream + brown rim under the button."""
    w, h = im.size
    px = im.load()
    rng = random.Random(9)

    creams = [
        px[x, y][:3]
        for y in range(430, 480)
        for x in range(280, 660, 2)
        if is_cream(*px[x, y])
    ]
    if not creams:
        creams = [(248, 232, 196)]

    def cream_at(x: int, y: int):
        base = creams[(x * 131 + y * 97) % len(creams)]
        n = rng.randint(-2, 2)
        return (
            max(0, min(255, base[0] + n)),
            max(0, min(255, base[1] + n)),
            max(0, min(255, base[2] + max(-2, n - 1))),
            255,
        )

    # Typical side bottom rim (away from center cutout).
    side_by = []
    for x in list(range(120, 220)) + list(range(720, 820)):
        for y in range(h - 1, -1, -1):
            if px[x, y][3] > 200:
                side_by.append(y)
                break
    target_by = int(round(sum(side_by) / len(side_by))) if side_by else 502
    print(f"target_bottom_y={target_by}")

    RIM = (72, 42, 18, 255)
    RIM2 = (105, 68, 36, 255)

    x0, x1 = 240, 700
    for x in range(x0, x1 + 1):
        t = (x - x0) / (x1 - x0)
        # slight soft bulge so button sits naturally
        by = int(round(target_by + math.sin(math.pi * t) * 4))
        for y in range(470, by):
            r, g, b, a = px[x, y]
            if a < 40 or is_greenish(r, g, b, a) or (a > 40 and max(r, g, b) < 90 and g >= r):
                px[x, y] = cream_at(x, y)
            elif a > 200 and r > 230 and g > 230 and b > 220:
                px[x, y] = cream_at(x, y)
        px[x, by - 1] = RIM2
        px[x, by] = RIM
        # clear hanging junk below rim (keep corner lily pads outside band)
        for y in range(by + 1, h):
            r, g, b, a = px[x, y]
            if a <= 0:
                continue
            # preserve blue splash / lily only near far sides
            if x0 + 50 < x < x1 - 50:
                px[x, y] = (0, 0, 0, 0)
            elif is_greenish(r, g, b, a) and abs(x - (w // 2)) < 180:
                px[x, y] = (0, 0, 0, 0)

    return im


def draw_leaf(draw: ImageDraw.ImageDraw, cx: float, cy: float, length: float, angle_deg: float, scale: float = 1.0):
    ang = math.radians(angle_deg)
    tip_x = cx + math.cos(ang) * length
    tip_y = cy + math.sin(ang) * length
    perp = ang + math.pi / 2
    w = 10 * scale
    left = (cx + math.cos(perp) * w, cy + math.sin(perp) * w)
    right = (cx - math.cos(perp) * w, cy - math.sin(perp) * w)
    tip = (tip_x, tip_y)
    draw.polygon([left, tip, right], fill=(58, 130, 28, 255))
    # vein
    mid = ((left[0] + tip[0]) * 0.5, (left[1] + tip[1]) * 0.5)
    draw.line([ (cx, cy), tip ], fill=(36, 90, 16, 255), width=max(1, int(2 * scale)))


def make_cta(width: int = 512, height: int = 148) -> Image.Image:
    """Professional glossy green capsule with tiny leaf accents — clean AA edges."""
    # Draw oversized then downscale for smooth AA
    s = 2
    W, H = width * s, height * s
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(im)

    pad = int(18 * s)
    # leaf accents behind capsule
    cy = H * 0.52
    draw_leaf(draw, pad + 8 * s, cy, 28 * s, 200, scale=s * 0.9)
    draw_leaf(draw, pad + 4 * s, cy + 4 * s, 24 * s, 230, scale=s * 0.85)
    draw_leaf(draw, pad + 10 * s, cy - 6 * s, 22 * s, 170, scale=s * 0.8)
    draw_leaf(draw, W - pad - 8 * s, cy, 28 * s, -20, scale=s * 0.9)
    draw_leaf(draw, W - pad - 4 * s, cy + 4 * s, 24 * s, 20, scale=s * 0.85)
    draw_leaf(draw, W - pad - 10 * s, cy - 6 * s, 22 * s, -50, scale=s * 0.8)

    # Capsule rect
    x0, y0 = pad + 10 * s, pad
    x1, y1 = W - pad - 10 * s, H - pad
    radius = (y1 - y0) // 2

    # Soft outer shadow
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([x0, y0 + 4 * s, x1, y1 + 4 * s], radius=radius, fill=(20, 60, 10, 70))
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=3 * s))
    im = Image.alpha_composite(im, shadow)
    draw = ImageDraw.Draw(im)

    # Dark green rim
    draw.rounded_rectangle([x0, y0, x1, y1], radius=radius, fill=(34, 110, 18, 255))
    # White stroke
    inset = int(3.5 * s)
    draw.rounded_rectangle(
        [x0 + inset, y0 + inset, x1 - inset, y1 - inset],
        radius=radius - inset,
        fill=(250, 255, 248, 255),
    )
    # Main body
    body = [x0 + inset * 2, y0 + inset * 2, x1 - inset * 2, y1 - inset * 2]
    br = max(4, radius - inset * 2)
    # gradient fill via strips
    body_im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body_im)
    bd.rounded_rectangle(body, radius=br, fill=(90, 190, 45, 255))
    # vertical gradient overlay
    gx0, gy0, gx1, gy1 = [int(v) for v in body]
    for y in range(gy0, gy1 + 1):
        t = (y - gy0) / max(1, gy1 - gy0)
        # light top -> rich mid -> deeper bottom
        if t < 0.45:
            u = t / 0.45
            r = int(130 + (95 - 130) * u)
            g = int(220 + (185 - 220) * u)
            b = int(70 + (48 - 70) * u)
        else:
            u = (t - 0.45) / 0.55
            r = int(95 + (52 - 95) * u)
            g = int(185 + (140 - 185) * u)
            b = int(48 + (28 - 48) * u)
        for x in range(gx0, gx1 + 1):
            pr, pg, pb, pa = body_im.getpixel((x, y))
            if pa > 0:
                body_im.putpixel((x, y), (r, g, b, 255))
    # Re-mask rounded body (gradient strips may square corners)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle(body, radius=br, fill=255)
    body_im.putalpha(mask)
    im = Image.alpha_composite(im, body_im)
    draw = ImageDraw.Draw(im)

    # Top gloss capsule
    gloss = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gy = gy0 + int((gy1 - gy0) * 0.12)
    gh = int((gy1 - gy0) * 0.34)
    gd.rounded_rectangle(
        [gx0 + 10 * s, gy, gx1 - 10 * s, gy + gh],
        radius=gh // 2,
        fill=(255, 255, 255, 70),
    )
    # specular dots
    gd.ellipse([gx0 + 22 * s, gy0 + 14 * s, gx0 + 38 * s, gy0 + 28 * s], fill=(255, 255, 255, 200))
    gd.ellipse([gx0 + 42 * s, gy0 + 18 * s, gx0 + 50 * s, gy0 + 26 * s], fill=(255, 255, 255, 160))
    gloss = gloss.filter(ImageFilter.GaussianBlur(radius=1.2 * s))
    im = Image.alpha_composite(im, gloss)

    # Tiny leaf marks on face (subtle)
    draw = ImageDraw.Draw(im)
    for ox, oy in ((0.28, 0.62), (0.55, 0.68), (0.72, 0.58)):
        fx = gx0 + (gx1 - gx0) * ox
        fy = gy0 + (gy1 - gy0) * oy
        draw.ellipse([fx - 3 * s, fy - 2 * s, fx + 5 * s, fy + 3 * s], fill=(40, 120, 20, 90))

    # Downscale for crisp AA
    im = im.resize((width, height), Image.LANCZOS)
    # Trim empty margins lightly
    bb = im.getbbox()
    if bb:
        im = im.crop(bb)
    return im


def main() -> None:
    pop = Image.open(POP_OUTS[0]).convert("RGBA")
    pop = flatten_popup_bottom(pop)
    for dest in POP_OUTS:
        dest.parent.mkdir(parents=True, exist_ok=True)
        pop.save(dest, optimize=True)
        print(f"saved_popup {dest}")

    cta = make_cta(512, 148)
    for dest in CTA_OUTS:
        dest.parent.mkdir(parents=True, exist_ok=True)
        cta.save(dest, optimize=True)
        print(f"saved_cta {dest} {cta.size}")

    bg = Image.new("RGBA", cta.size, (255, 0, 255, 255))
    bg.alpha_composite(cta)
    bg.save(ROOT / "tools" / "_debug_cta.png")

    crop = pop.crop((200, 450, 740, min(556, pop.size[1])))
    crop = crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST)
    dbg = Image.new("RGBA", crop.size, (0, 180, 255, 255))
    dbg.alpha_composite(crop)
    dbg.save(ROOT / "tools" / "_debug_popup_bottom.png")
    print("debug ok")


if __name__ == "__main__":
    main()
