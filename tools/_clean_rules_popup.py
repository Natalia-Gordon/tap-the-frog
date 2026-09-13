"""Clean jump_rules_popup exterior: transparent outside the window, no speckles."""
from __future__ import annotations

from collections import deque
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_rules_popup.png"
OUTS = [
    SRC,
    ROOT / "Assets" / "StreamingAssets" / "jump_rules_popup.png",
]


def is_solid_art(r: int, g: int, b: int) -> bool:
    chroma = max(r, g, b) - min(r, g, b)
    luma = (r + g + b) / 3.0
    # Warm parchment cream
    if r >= 200 and g >= 175 and 130 <= b <= 230 and (r - b) >= 12:
        return True
    # Wood plank
    if r > g + 8 and g >= b - 10 and chroma >= 16 and 35 <= luma <= 185 and r > 85:
        return True
    # Lily / leaf greens
    if g > r + 12 and g > b + 8 and chroma >= 20 and luma <= 215:
        return True
    # Bright cyan water splash (not muddy gray-blue fringe)
    if b >= 170 and b > r + 28 and chroma >= 45 and (g > r + 20 or b > g + 15):
        return True
    # Dark ink / rim
    if max(r, g, b) <= 100 and chroma <= 45:
        return True
    return False


def is_muddy_fringe(r: int, g: int, b: int) -> bool:
    """JPEG / matte fringe: pale, dark, or dull gray-blue dots & lines."""
    chroma = max(r, g, b) - min(r, g, b)
    luma = (r + g + b) / 3.0
    if chroma <= 28 and (luma >= 175 or luma <= 95):
        return True
    # Dull blue-gray (edge junk like 173,195,206)
    if chroma <= 42 and 110 <= luma <= 200 and abs(g - b) <= 30 and b >= r and b - r <= 45:
        return True
    # Muddy tan/gray not cream enough
    if chroma <= 35 and 140 <= luma <= 210 and (r - b) < 12:
        return True
    return False


def flood_exterior(px, w: int, h: int) -> list[list[bool]]:
    exterior = [[False] * w for _ in range(h)]
    q: deque[tuple[int, int]] = deque()
    for x in range(w):
        for y in (0, h - 1):
            if px[x, y][3] < 40:
                exterior[y][x] = True
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if exterior[y][x]:
                continue
            if px[x, y][3] < 40:
                exterior[y][x] = True
                q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or exterior[ny][nx]:
                continue
            if px[nx, ny][3] < 40:
                exterior[ny][nx] = True
                q.append((nx, ny))
    return exterior


def touches_clear(px, w, h, x, y, rad: int = 1) -> bool:
    for dy in range(-rad, rad + 1):
        for dx in range(-rad, rad + 1):
            if dx == 0 and dy == 0:
                continue
            nx, ny = x + dx, y + dy
            if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 40:
                return True
    return False


def main() -> None:
    im = Image.open(SRC).convert("RGBA")
    w, h = im.size
    px = im.load()
    removed = 0

    # Always clear a 1px image-border crumb (never part of the window).
    for x in range(w):
        for y in (0, h - 1):
            if px[x, y][3] > 0:
                px[x, y] = (0, 0, 0, 0)
                removed += 1
    for y in range(h):
        for x in (0, w - 1):
            if px[x, y][3] > 0:
                px[x, y] = (0, 0, 0, 0)
                removed += 1

    # Shave muddy / non-art fringe next to transparency.
    for rad in (2, 1):
        for _ in range(10):
            kill: list[tuple[int, int]] = []
            for y in range(h):
                for x in range(w):
                    r, g, b, a = px[x, y]
                    if a < 8:
                        continue
                    if is_solid_art(r, g, b) and not is_muddy_fringe(r, g, b):
                        continue
                    if not touches_clear(px, w, h, x, y, rad):
                        continue
                    # Keep solid art unless muddy; kill everything else on the edge.
                    if is_muddy_fringe(r, g, b) or not is_solid_art(r, g, b):
                        kill.append((x, y))
            if not kill:
                break
            for x, y in kill:
                px[x, y] = (0, 0, 0, 0)
                removed += 1

    # Drop tiny islands (stray colored dots).
    visited = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] < 40:
                continue
            q: deque[tuple[int, int]] = deque([(x, y)])
            visited[y][x] = True
            cells = [(x, y)]
            solid_n = 0
            while q:
                cx, cy = q.popleft()
                if is_solid_art(*px[cx, cy][:3]):
                    solid_n += 1
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            n = len(cells)
            if n < 100 or (n < 1800 and solid_n / max(1, n) < 0.45):
                for cx, cy in cells:
                    px[cx, cy] = (0, 0, 0, 0)
                    removed += 1

    # Full opacity on body — no soft halo.
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if 0 < a < 255:
                px[x, y] = (r, g, b, 255)

    for dest in OUTS:
        dest.parent.mkdir(parents=True, exist_ok=True)
        im.save(dest, optimize=True)
        print(f"saved {dest}")

    border = sum(
        1
        for x in range(w)
        for y in (0, h - 1)
        if px[x, y][3] > 0
    ) + sum(
        1
        for y in range(h)
        for x in (0, w - 1)
        if px[x, y][3] > 0
    )
    # leftover muddy near exterior
    muddy_left = 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 0 and is_muddy_fringe(r, g, b) and touches_clear(px, w, h, x, y, 1):
                muddy_left += 1
    print(f"removed={removed} border_opaque={border} muddy_edge_left={muddy_left}")

    bg = Image.new("RGBA", (w, h), (18, 36, 14, 255))
    bg.alpha_composite(im)
    bg.save(ROOT / "tools" / "_debug_popup_on_dark.png")


if __name__ == "__main__":
    main()
