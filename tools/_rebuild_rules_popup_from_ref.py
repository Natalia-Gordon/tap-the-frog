"""Rebuild jump_rules_popup.png from the clean reference art the user provided."""
from __future__ import annotations

import math
import random
from collections import deque
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
REF = Path(
    r"C:\Users\Natalia-2024\.cursor\projects\b-Source-Repos-Natalia-Gordon-Games-tap-the-frog"
    r"\assets\c__Users_Natalia-2024_AppData_Roaming_Cursor_User_workspaceStorage_"
    r"f4a49e9a3749b915426aa7abae630637_images_jump-the-frog-popup-1f15ddd3-8773-40d3-95fd-ce6ae4a17516.jpg"
)
# Fallback to docs source if the Cursor asset path is missing.
DOCS_FALLBACKS = [
    ROOT / "docs" / "jump-the-frog-popup.jfif",
    ROOT / "docs" / "jump-the-frog-popup.png",
    ROOT / "docs" / "jump-the-frog-popup.jpg",
]
OUTS = [
    ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_popup.png",
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_popup.png",
]
CTA_OUTS = [
    ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_cta.png",
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_cta.png",
]

CREAM = (248, 232, 196, 255)
RIM = (72, 42, 18, 255)
RIM2 = (105, 65, 34, 255)


def is_checker_or_page(r: int, g: int, b: int, a: int = 255) -> bool:
    if a < 8:
        return True
    chroma = max(r, g, b) - min(r, g, b)
    luma = (r + g + b) / 3.0
    # Checkerboard light/dark gray squares + near-white page.
    if chroma <= 18 and luma >= 200:
        return True
    if chroma <= 22 and 140 <= luma <= 190:
        return True
    if chroma <= 16 and luma <= 120:
        return True
    return False


def is_parchment(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and r >= 200 and g >= 175 and 130 <= b <= 230 and (r - b) >= 12


def is_wood(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and r > 130 and r > g + 12 and g > b and b < 140 and g > 45


def is_rim(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and max(r, g, b) <= 120 and r >= g - 15


def is_lily(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and g > 85 and g > r + 5 and g > b + 8


def is_blue(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and b >= 160 and b > r + 25 and (max(r, g, b) - min(r, g, b)) >= 40


def is_cta_green(r: int, g: int, b: int, a: int = 255) -> bool:
    if a < 40:
        return False
    if g > 100 and g >= r - 5 and g > b + 15:
        return True
    if g > 140 and g > r and g > b:
        return True
    if 40 < g < 130 and g > r + 8 and g > b + 8 and b < 100:
        return True
    return False


def is_white_label(r: int, g: int, b: int, a: int = 255) -> bool:
    return a > 40 and r > 220 and g > 220 and b > 210 and max(r, g, b) - min(r, g, b) < 35


def flood_clear(px, w: int, h: int, predicate) -> int:
    q: deque[tuple[int, int]] = deque()
    seen = [[False] * w for _ in range(h)]
    cleared = 0
    for x in range(w):
        for y in (0, h - 1):
            if predicate(*px[x, y]):
                q.append((x, y))
                seen[y][x] = True
    for y in range(h):
        for x in (0, w - 1):
            if not seen[y][x] and predicate(*px[x, y]):
                q.append((x, y))
                seen[y][x] = True
    while q:
        x, y = q.popleft()
        px[x, y] = (0, 0, 0, 0)
        cleared += 1
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or seen[ny][nx]:
                continue
            if predicate(*px[nx, ny]):
                seen[ny][nx] = True
                q.append((nx, ny))
    return cleared


def crop_alpha(im: Image.Image, pad: int = 2) -> Image.Image:
    bbox = im.getbbox()
    if not bbox:
        return im
    x0, y0, x1, y1 = bbox
    x0 = max(0, x0 - pad)
    y0 = max(0, y0 - pad)
    x1 = min(im.width, x1 + pad)
    y1 = min(im.height, y1 + pad)
    return im.crop((x0, y0, x1, y1))


def main() -> None:
    src = REF if REF.exists() else next((p for p in DOCS_FALLBACKS if p.exists()), None)
    if src is None:
        raise SystemExit("No popup reference found")
    print(f"source={src}")

    im = Image.open(src).convert("RGBA")
    # Upscale slightly if reference is small JPEG — keep native if already large.
    w0, h0 = im.size
    if max(w0, h0) < 900:
        scale = 941 / w0
        im = im.resize((int(w0 * scale), int(h0 * scale)), Image.LANCZOS)
        print(f"upscaled to {im.size}")
    w, h = im.size
    px = im.load()

    cleared_bg = flood_clear(px, w, h, is_checker_or_page)
    print(f"cleared_backdrop={cleared_bg}")

    # Drop tiny gray speck islands outside art.
    visited = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] < 40:
                continue
            q: deque[tuple[int, int]] = deque([(x, y)])
            visited[y][x] = True
            cells = [(x, y)]
            art_n = 0
            while q:
                cx, cy = q.popleft()
                r, g, b, a = px[cx, cy]
                if (
                    is_parchment(r, g, b, a)
                    or is_wood(r, g, b, a)
                    or is_lily(r, g, b, a)
                    or is_blue(r, g, b, a)
                    or is_rim(r, g, b, a)
                    or is_cta_green(r, g, b, a)
                ):
                    art_n += 1
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            n = len(cells)
            if n < 120 or (n < 2500 and art_n / max(1, n) < 0.35):
                for cx, cy in cells:
                    px[cx, cy] = (0, 0, 0, 0)

    # Locate CTA (green capsule at bottom) and crop it for jump_rules_cta.png
    greens = [
        (x, y)
        for y in range(int(h * 0.55), h)
        for x in range(int(w * 0.15), int(w * 0.85))
        if is_cta_green(*px[x, y])
    ]
    if greens:
        xs = [p[0] for p in greens]
        ys = [p[1] for p in greens]
        # Expand bbox a bit for leaves / white stroke.
        x0, x1 = max(0, min(xs) - 18), min(w - 1, max(xs) + 18)
        y0, y1 = max(0, min(ys) - 14), min(h - 1, max(ys) + 14)
        print(f"cta_bbox=({x0},{y0})-({x1},{y1})")

        cta = Image.new("RGBA", (x1 - x0 + 1, y1 - y0 + 1), (0, 0, 0, 0))
        cpx = cta.load()
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                r, g, b, a = px[x, y]
                # Keep green button + white rim + leaf greens in this bbox; drop cream.
                if is_parchment(r, g, b, a) or is_rim(r, g, b, a) or is_wood(r, g, b, a):
                    continue
                if is_cta_green(r, g, b, a) or is_white_label(r, g, b, a) or is_lily(r, g, b, a):
                    # Leaf greens near button only (bottom band).
                    if is_lily(r, g, b, a) and y < y0 + (y1 - y0) * 0.25:
                        continue
                    cpx[x - x0, y - y0] = (r, g, b, 255)
                elif a > 40 and g > 90 and r < 200 and b < 180:
                    # soft green/leaf midtones
                    cpx[x - x0, y - y0] = (r, g, b, 255)

        cta = crop_alpha(cta, pad=1)
        for dest in CTA_OUTS:
            dest.parent.mkdir(parents=True, exist_ok=True)
            cta.save(dest, optimize=True)
            print(f"saved_cta {dest} {cta.size}")

        # Erase CTA from popup and refill parchment under it.
        rng = random.Random(21)
        creams = [
            px[x, y][:3]
            for y in range(max(0, y0 - 70), max(1, y0 - 10))
            for x in range(x0, x1, 2)
            if is_parchment(*px[x, y])
        ]
        if not creams:
            creams = [CREAM[:3]]

        def cream_at(x: int, y: int):
            base = creams[(x * 131 + y * 97) % len(creams)]
            n = rng.randint(-2, 2)
            return (
                max(0, min(255, base[0] + n)),
                max(0, min(255, base[1] + n)),
                max(0, min(255, base[2] + max(-2, n - 1))),
                255,
            )

        erased = 0
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                r, g, b, a = px[x, y]
                if a < 40:
                    continue
                if is_cta_green(r, g, b, a) or is_white_label(r, g, b, a):
                    px[x, y] = cream_at(x, y)
                    erased += 1
                elif is_lily(r, g, b, a) and y > y0 + 8 and x0 + 20 < x < x1 - 20:
                    # leaf sprigs attached to CTA
                    px[x, y] = cream_at(x, y)
                    erased += 1
        print(f"erased_cta_pixels={erased}")

        # Rebuild continuous bottom rim under button band (slight bulge).
        band0, band1 = x0 - 20, x1 + 20
        band0, band1 = max(40, band0), min(w - 41, band1)

        def target_bottom(x: int) -> int:
            t = (x - band0) / max(1, band1 - band0)
            depth = math.sin(math.pi * max(0.0, min(1.0, t)))
            # Keep near original bottom of parchment around the CTA top.
            base = y0 + int((y1 - y0) * 0.22)
            return int(round(base + depth * 10))

        for x in range(band0, band1 + 1):
            by = min(h - 2, target_bottom(x))
            for y in range(y0 - 2, by - 1):
                r, g, b, a = px[x, y]
                if a < 40 or is_cta_green(r, g, b, a) or is_white_label(r, g, b, a):
                    px[x, y] = cream_at(x, y)
            px[x, by - 1] = RIM2
            px[x, by] = RIM
            for y in range(by + 1, h):
                r, g, b, a = px[x, y]
                # Keep corner lily/blue outside center band.
                if a > 0 and not is_lily(r, g, b, a) and not is_blue(r, g, b, a):
                    if band0 + 30 < x < band1 - 30:
                        px[x, y] = (0, 0, 0, 0)

    # Fill enclosed interior holes with cream.
    exterior = [[False] * w for _ in range(h)]
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if px[x, y][3] < 40:
                exterior[y][x] = True
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if not exterior[y][x] and px[x, y][3] < 40:
                exterior[y][x] = True
                q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not exterior[ny][nx] and px[nx, ny][3] < 40:
                exterior[ny][nx] = True
                q.append((nx, ny))
    holes = 0
    for y in range(h):
        for x in range(w):
            if not exterior[y][x] and px[x, y][3] < 40:
                px[x, y] = CREAM
                holes += 1
            elif px[x, y][3] > 0 and is_parchment(*px[x, y]):
                r, g, b, _ = px[x, y]
                px[x, y] = (r, g, b, 255)
    print(f"filled_holes={holes}")

    # Smooth continuous brown side rims (2px), keep lily corners.
    left_edge, right_edge = {}, {}
    for y in range(h):
        cols = [x for x in range(w) if is_parchment(*px[x, y]) or is_rim(*px[x, y])]
        if not cols or max(cols) - min(cols) < w * 0.35:
            continue
        left_edge[y] = min(cols)
        right_edge[y] = max(cols)

    def smooth(edge: dict[int, int], radius: int = 6) -> dict[int, int]:
        ys = sorted(edge)
        out = {}
        for i, y in enumerate(ys):
            vals = [
                edge[ys[j]]
                for j in range(max(0, i - radius), min(len(ys), i + radius + 1))
            ]
            out[y] = int(round(sum(vals) / len(vals)))
        return out

    left_s, right_s = smooth(left_edge), smooth(right_edge)
    for y, L in left_s.items():
        if sum(1 for x in range(max(0, L - 2), min(w, L + 10)) if is_lily(*px[x, y])) >= 5:
            continue
        for dx in (0, 1):
            x = L + dx
            if 0 <= x < w and not is_blue(*px[x, y]):
                px[x, y] = RIM if dx == 0 else RIM2
        for x in range(0, L):
            r, g, b, a = px[x, y]
            if a > 0 and not is_lily(r, g, b, a) and not is_blue(r, g, b, a):
                px[x, y] = (0, 0, 0, 0)

    for y, R in right_s.items():
        if sum(1 for x in range(max(0, R - 10), min(w, R + 3)) if is_lily(*px[x, y])) >= 5:
            continue
        for dx in (0, 1):
            x = R - dx
            if 0 <= x < w and not is_blue(*px[x, y]):
                px[x, y] = RIM if dx == 0 else RIM2
        for x in range(R + 1, w):
            r, g, b, a = px[x, y]
            if a > 0 and not is_lily(r, g, b, a) and not is_blue(r, g, b, a):
                px[x, y] = (0, 0, 0, 0)

    # Clean wood plank top: no cream above rim.
    for x in range(int(w * 0.18), int(w * 0.82)):
        top = None
        for y in range(0, int(h * 0.25)):
            if is_wood(*px[x, y]) or is_rim(*px[x, y]):
                top = y
                break
        if top is None:
            continue
        for y in range(0, top):
            r, g, b, a = px[x, y]
            if a > 0 and not is_blue(r, g, b, a) and not is_lily(r, g, b, a):
                px[x, y] = (0, 0, 0, 0)
        if is_parchment(*px[x, top]) or (px[x, top][0] > 180 and px[x, top][3] > 40):
            px[x, top] = RIM

    im = crop_alpha(im, pad=2)
    for dest in OUTS:
        dest.parent.mkdir(parents=True, exist_ok=True)
        im.save(dest, optimize=True)
        print(f"saved_popup {dest} {im.size}")

    # Debug composite
    dbg = Image.new("RGBA", im.size, (30, 120, 180, 255))
    dbg.alpha_composite(im)
    dbg.save(ROOT / "tools" / "_debug_popup_on_dark.png")
    print("debug tools/_debug_popup_on_dark.png")


if __name__ == "__main__":
    main()
