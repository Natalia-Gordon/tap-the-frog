"""Rebuild jump_rules_popup.png from committed original:
1) erase baked CTA
2) complete a continuous parchment bottom under the button (no side stripes/holes)
"""
from __future__ import annotations

import math
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ORIG = ROOT / "tools" / "_popup_orig.png"
OUTS = [
    ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_popup.png",
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_popup.png",
]


def is_cta_green(r: int, g: int, b: int, a: int) -> bool:
    if a < 40:
        return False
    if g > 90 and g >= r - 5 and g > b + 15:
        return True
    if g > 140 and g > r and g > b:
        return True
    if 40 < g < 120 and g > r + 8 and g > b + 8:
        return True
    return False


def is_white_label(r: int, g: int, b: int, a: int) -> bool:
    if a < 40:
        return False
    return r > 220 and g > 220 and b > 210 and max(r, g, b) - min(r, g, b) < 30


def is_cream(r: int, g: int, b: int, a: int) -> bool:
    if a < 200:
        return False
    return r > 215 and g > 195 and 150 < b < 220 and (r - b) > 20


def is_leaf_brown(r: int, g: int, b: int, a: int) -> bool:
    if a < 40:
        return False
    if max(r, g, b) < 70:
        return False
    if 90 < g < 180 and 70 < r < 170 and b < g - 10 and g >= r - 20:
        return True
    if 60 < r < 150 and 40 < g < 120 and b < 90 and r > b + 15 and abs(r - g) < 45:
        return True
    return False


def main() -> None:
    im = Image.open(ORIG).convert("RGBA")
    w, h = im.size
    px = im.load()

    cx = w / 2 + (-0.0027) * w
    cy = h / 2 - (-0.412) * h
    bw = 0.36 * w
    bh = 0.176 * h
    x0 = max(0, int(cx - bw / 2) - 12)
    x1 = min(w - 1, int(cx + bw / 2) + 12)
    y0 = max(0, int(cy - bh / 2) - 12)
    y1 = min(h - 1, int(cy + bh / 2) + 12)
    print(f"erase_bbox=({x0},{y0})-({x1},{y1})")

    creams: list[tuple[int, int, int]] = []
    for y in range(max(0, y0 - 60), max(1, y0 - 8)):
        for x in range(x0, x1 + 1, 2):
            r, g, b, a = px[x, y]
            if is_cream(r, g, b, a):
                creams.append((r, g, b))
    for y in range(y0, min(y1, y0 + 40)):
        for x in list(range(max(0, x0 - 50), x0 - 5)) + list(range(x1 + 5, min(w, x1 + 50))):
            r, g, b, a = px[x, y]
            if is_cream(r, g, b, a):
                creams.append((r, g, b))
    print(f"cream_samples={len(creams)}")
    rng = random.Random(11)

    def cream_at(x: int, y: int) -> tuple[int, int, int, int]:
        base = creams[(x * 131 + y * 97) % len(creams)]
        n = rng.randint(-3, 3)
        return (
            max(0, min(255, base[0] + n)),
            max(0, min(255, base[1] + n)),
            max(0, min(255, base[2] + max(-2, n - 1))),
            255,
        )

    rims = [(65, 40, 22), (100, 72, 42), (80, 55, 30), (90, 62, 36)]
    for x in list(range(160, 250)) + list(range(690, 780)):
        for y in range(496, 504):
            r, g, b, a = px[x, y]
            if a > 200 and r < 120 and g < 90:
                rims.append((r, g, b))

    def rim_at(x: int, y: int, shade: int = 0) -> tuple[int, int, int, int]:
        base = rims[(x * 17 + y) % len(rims)]
        return (
            max(0, min(255, base[0] + shade)),
            max(0, min(255, base[1] + shade)),
            max(0, min(255, base[2] + shade)),
            255,
        )

    erased = 0
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            r, g, b, a = px[x, y]
            if is_cta_green(r, g, b, a) or is_white_label(r, g, b, a) or is_leaf_brown(r, g, b, a):
                px[x, y] = cream_at(x, y)
                erased += 1

    # Continuous bottom under the button: slight downward bulge, then clear below.
    # Neighboring parchment rim sits ~y=501.
    band0, band1 = 250, 690

    def target_bottom(x: int) -> int:
        t = (x - band0) / (band1 - band0)
        # sin peak at center — deep enough that leaf-wing alphas sit on cream
        depth = math.sin(math.pi * max(0.0, min(1.0, t)))
        return int(round(501 + depth * 34))  # ~535 under button center

    filled = 0
    cleared = 0
    for x in range(band0, band1 + 1):
        by = target_bottom(x)
        # ensure cream from ~470 down to rim
        for y in range(470, by - 1):
            r, g, b, a = px[x, y]
            if a < 40 or is_cta_green(r, g, b, a) or is_white_label(r, g, b, a) or is_leaf_brown(r, g, b, a):
                px[x, y] = cream_at(x, y)
                filled += 1
            elif a > 200 and r < 130 and g < 100 and b < 80 and y < by - 2:
                # stray dark from old leaf outline inside fill → cream
                px[x, y] = cream_at(x, y)
                filled += 1
        px[x, by - 1] = rim_at(x, by - 1, 16)
        px[x, by] = rim_at(x, by, 0)
        filled += 2
        # clear hanging lobe / holes below the new rim (keep lily pads outside band)
        for y in range(by + 1, h):
            if px[x, y][3] > 0:
                px[x, y] = (0, 0, 0, 0)
                cleared += 1

    for dest in OUTS:
        dest.parent.mkdir(parents=True, exist_ok=True)
        im.save(dest, optimize=True)
        print(f"saved {dest}")

    empty = sum(
        1 for x in range(300, 640) for y in range(470, 512) if px[x, y][3] < 40
    )
    print(f"erased={erased} filled={filled} cleared={cleared} empty_in_body={empty}")

    crop = im.crop((200, 430, 740, 530))
    crop = crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST)
    bg = Image.new("RGBA", crop.size, (255, 0, 255, 255))
    bg.alpha_composite(crop)
    debug = ROOT / "tools" / "_debug_popup_bottom.png"
    bg.save(debug)
    print(f"debug {debug}")


if __name__ == "__main__":
    main()
